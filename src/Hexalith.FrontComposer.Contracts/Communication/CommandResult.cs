using System.Text.Json;
using System.Text.Json.Serialization;

namespace Hexalith.FrontComposer.Contracts.Communication;

/// <summary>
/// Result of a command dispatch operation.
/// </summary>
/// <param name="MessageId">Non-empty ULID string generated on command dispatch.</param>
/// <param name="Status"><see cref="CommandResultStatus.Accepted"/> (command queued) or <see cref="CommandResultStatus.Rejected"/> (domain validation failed).</param>
/// <param name="CorrelationId">Optional server correlation identifier returned by EventStore.</param>
/// <param name="Location">Optional status-resource location returned by EventStore.</param>
/// <param name="RetryAfter">Optional server retry hint returned by EventStore.</param>
public record CommandResult(
    [property: JsonPropertyName("messageId"), JsonRequired]
    string MessageId,
    [property: JsonPropertyName("status"), JsonRequired]
    string Status,
    [property: JsonPropertyName("correlationId")]
    string? CorrelationId = null,
    [property: JsonPropertyName("location")]
    Uri? Location = null,
    [property: JsonPropertyName("retryAfter")]
    TimeSpan? RetryAfter = null) : IJsonOnDeserialized
{
    void IJsonOnDeserialized.OnDeserialized()
    {
        if (MessageId is null || Status is null)
        {
            throw new JsonException("The 'messageId' and 'status' properties must be non-null strings.");
        }
    }
}
