using System.Buffers;
using System.Text.Json;
using System.Text.Json.Nodes;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Hexalith.FrontComposer.Mcp.Invocation;

/// <summary>
/// Detects duplicate JSON object property names (exact-ordinal, Unicode-escaped, and case-variant)
/// before last-wins deserialization can silently drop earlier values (D14 / DW-1321).
/// </summary>
internal static class McpRawJsonDuplicatePropertyValidator
{
    private const int DefaultMaxArgumentBytes = 32 * 1024;
    private const long MinEnvelopeInspectionBytes = 256L * 1024L;
    private const long MaxEnvelopeInspectionBytes = 16L * 1024L * 1024L;
    private const int ReadBufferSize = 8 * 1024;

    private static readonly byte[] InvalidRequestResponseBytes =
        """{"jsonrpc":"2.0","id":null,"error":{"code":-32600,"message":"Invalid Request"}}"""u8.ToArray();

    private static readonly JsonReaderOptions StrictJsonReaderOptions = new()
    {
        CommentHandling = JsonCommentHandling.Disallow,
        AllowTrailingCommas = false,
    };

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="rawParameters"/> or any nested object contains
    /// duplicate property names under either exact-ordinal or <see cref="StringComparer.OrdinalIgnoreCase"/>
    /// comparison.
    /// </summary>
    /// <param name="rawParameters">The raw JSON-RPC <c>params</c> node preserved on the protocol request.</param>
    /// <returns><see langword="true"/> if any duplicate property name is found; otherwise <see langword="false"/>.</returns>
    internal static bool HasDuplicateProperties(JsonNode? rawParameters)
    {
        if (rawParameters is null)
        {
            return false;
        }

        Stack<JsonNode> pending = new();
        pending.Push(rawParameters);

        while (pending.Count > 0)
        {
            JsonNode current = pending.Pop();
            if (current is JsonObject currentObject)
            {
                HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
                try
                {
                    foreach (KeyValuePair<string, JsonNode?> property in currentObject)
                    {
                        if (!seen.Add(property.Key))
                        {
                            return true;
                        }

                        if (property.Value is JsonObject or JsonArray)
                        {
                            pending.Push(property.Value);
                        }
                    }
                }
                catch (ArgumentException)
                {
                    // System.Text.Json throws ArgumentException when materializing a JsonObject
                    // backed by a JsonElement containing exact-ordinal duplicate property names
                    // (including Unicode-escaped equivalents such as "Amount" and "\u0041mount").
                    // Never propagate the exception message because it echoes the rejected key name.
                    return true;
                }
            }
            else if (current is JsonArray currentArray)
            {
                foreach (JsonNode? item in currentArray)
                {
                    if (item is JsonObject or JsonArray)
                    {
                        pending.Push(item);
                    }
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Inspects a raw UTF-8 JSON-RPC request payload (single object or batch array) and returns
    /// <see langword="true"/> when any top-level JSON-RPC message object or its direct <c>params</c>
    /// object declares duplicate property names. Nested <c>params.arguments</c> values are skipped so
    /// tool admission and command/lifecycle validation retain precedence and anti-oracle response parity.
    /// </summary>
    /// <param name="utf8Json">The raw UTF-8 JSON payload bytes.</param>
    /// <returns><see langword="true"/> if any envelope or <c>params</c> object has duplicate keys; otherwise <see langword="false"/>.</returns>
    internal static bool HasDuplicateEnvelopeProperties(ReadOnlySpan<byte> utf8Json)
    {
        if (utf8Json.Length >= 3 && utf8Json[0] == 0xEF && utf8Json[1] == 0xBB && utf8Json[2] == 0xBF)
        {
            utf8Json = utf8Json[3..];
        }

        if (utf8Json.IsEmpty)
        {
            return false;
        }

        try
        {
            Utf8JsonReader reader = new(utf8Json, StrictJsonReaderOptions);
            if (!reader.Read())
            {
                return false;
            }

            if (reader.TokenType == JsonTokenType.StartObject)
            {
                return ObjectHasDuplicateKeys(ref reader, inspectParamsObject: true);
            }

            if (reader.TokenType == JsonTokenType.StartArray)
            {
                while (reader.Read())
                {
                    if (reader.TokenType == JsonTokenType.EndArray)
                    {
                        return false;
                    }

                    if (reader.TokenType == JsonTokenType.StartObject)
                    {
                        if (ObjectHasDuplicateKeys(ref reader, inspectParamsObject: true))
                        {
                            return true;
                        }
                    }
                    else if (!reader.TrySkip())
                    {
                        return false;
                    }
                }
            }

            return false;
        }
        catch (JsonException)
        {
            // Leave malformed JSON syntax handling to the MCP SDK transport.
            return false;
        }
    }

    /// <summary>
    /// Buffers an authenticated HTTP POST request body up to the bounded inspection cap and rejects
    /// top-level JSON-RPC envelope duplicate properties with HTTP 400 and JSON-RPC <c>-32600</c>
    /// before the SDK deserializes <c>JsonRpcMessage</c>.
    /// </summary>
    /// <param name="context">The current HTTP context.</param>
    /// <returns><see langword="true"/> if the request may proceed to the MCP endpoint; otherwise <see langword="false"/>.</returns>
    internal static async ValueTask<bool> TryAcceptHttpEnvelopeAsync(HttpContext context)
    {
        IOptions<FrontComposerMcpOptions>? options = context.RequestServices.GetService<IOptions<FrontComposerMcpOptions>>();
        int maxArgumentBytes = options?.Value.MaxArgumentBytes ?? DefaultMaxArgumentBytes;
        long maxInspectBytes = Math.Clamp(
            (long)maxArgumentBytes * 4L,
            MinEnvelopeInspectionBytes,
            MaxEnvelopeInspectionBytes);

        context.Request.EnableBuffering();
        using MemoryStream buffer = new();
        byte[] rented = ArrayPool<byte>.Shared.Rent(ReadBufferSize);
        bool exceededLimit = false;
        try
        {
            while (true)
            {
                int remaining = (int)Math.Min(rented.Length, (maxInspectBytes + 1L) - buffer.Length);
                if (remaining <= 0)
                {
                    exceededLimit = true;
                    break;
                }

                int read = await context.Request.Body
                    .ReadAsync(rented.AsMemory(0, remaining), context.RequestAborted)
                    .ConfigureAwait(false);
                if (read == 0)
                {
                    break;
                }

                buffer.Write(rented, 0, read);
                if (buffer.Length > maxInspectBytes)
                {
                    exceededLimit = true;
                    break;
                }
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented);
            if (context.Request.Body.CanSeek)
            {
                context.Request.Body.Position = 0;
            }
        }

        if (exceededLimit || HasDuplicateEnvelopeProperties(buffer.GetBuffer().AsSpan(0, (int)buffer.Length)))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            context.Response.ContentType = "application/json; charset=utf-8";
            await context.Response.Body
                .WriteAsync(InvalidRequestResponseBytes, context.RequestAborted)
                .ConfigureAwait(false);
            return false;
        }

        return true;
    }

    private static bool ObjectHasDuplicateKeys(ref Utf8JsonReader reader, bool inspectParamsObject)
    {
        HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject)
            {
                return false;
            }

            if (reader.TokenType != JsonTokenType.PropertyName)
            {
                return false;
            }

            string? propertyName = reader.GetString();
            if (propertyName is null || !seen.Add(propertyName))
            {
                return true;
            }

            if (!reader.Read())
            {
                return false;
            }

            if (inspectParamsObject
                && string.Equals(propertyName, "params", StringComparison.OrdinalIgnoreCase)
                && reader.TokenType == JsonTokenType.StartObject)
            {
                if (ObjectHasDuplicateKeys(ref reader, inspectParamsObject: false))
                {
                    return true;
                }

                continue;
            }

            if (!reader.TrySkip())
            {
                return false;
            }
        }

        return false;
    }
}
