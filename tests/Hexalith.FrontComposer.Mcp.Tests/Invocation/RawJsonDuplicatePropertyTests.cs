using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Mcp.Extensions;
using Hexalith.FrontComposer.Mcp.Invocation;
using Hexalith.FrontComposer.Mcp.Tests.Governance;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Regression tests for D14 / DW-1321 raw-JSON duplicate-property detection across protocol
/// parameters, lifecycle tool calls, and the mapped HTTP JSON-RPC envelope boundary.
/// </summary>
public sealed class RawJsonDuplicatePropertyTests
{
    private const string CommandToolName = "Billing.DuplicateGuardCommand.Execute";
    private const string LifecycleToolName = "frontcomposer.lifecycle.subscribe";
    private const string AgentApiKey = "dw1321-test-agent-key-01";
    private const string TenantId = "tenant-dw1321";
    private const string UserId = "agent-dw1321";

    /// <summary>
    /// Verifies that raw JSON-RPC parameter duplicate detection catches exact-ordinal,
    /// Unicode-escaped, case-variant, and nested duplicate property names.
    /// </summary>
    /// <param name="rawParamsJson">The raw JSON-RPC <c>params</c> object.</param>
    /// <param name="expectedDuplicate">Whether duplicate properties should be detected.</param>
    [Theory]
    [InlineData("""{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":1,"Amount":2}}""", true)]
    [InlineData("""{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":1,"\u0041mount":2}}""", true)]
    [InlineData("""{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":1,"amount":2}}""", true)]
    [InlineData("""{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":1},"arguments":{"Amount":2}}""", true)]
    [InlineData("""{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":1},"Arguments":{"Amount":2}}""", true)]
    [InlineData("""{"name":"Billing.Other.Execute","name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":1}}""", true)]
    [InlineData("""{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":1},"_meta":{"progressToken":"a","progressToken":"b"}}""", true)]
    [InlineData("""{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":1},"_meta":{"items":[{"k":1,"K":2}]}}""", true)]
    [InlineData("""{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":1}}""", false)]
    [InlineData("""{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":1},"_meta":{"progressToken":"a"}}""", false)]
    public void HasDuplicatePropertiesDetectsExactEscapedCaseVariantAndNestedDuplicates(
        string rawParamsJson,
        bool expectedDuplicate)
    {
        JsonNode? rawParameters = JsonNode.Parse(rawParamsJson);

        McpRawJsonDuplicatePropertyValidator.HasDuplicateProperties(rawParameters).ShouldBe(expectedDuplicate);
    }

    /// <summary>
    /// Verifies that null raw parameters return false for direct programmatic callers.
    /// </summary>
    [Fact]
    public void HasDuplicatePropertiesReturnsFalseForNullParameters()
    {
        McpRawJsonDuplicatePropertyValidator.HasDuplicateProperties(null).ShouldBeFalse();
    }

    /// <summary>
    /// Verifies that HTTP envelope inspection detects top-level JSON-RPC duplicates (including
    /// batch arrays and BOM-prefixed payloads) while leaving <c>params</c> duplicates for tool admission.
    /// </summary>
    /// <param name="rawJson">The raw JSON-RPC request body.</param>
    /// <param name="withUtf8Bom">Whether to prepend a UTF-8 BOM.</param>
    /// <param name="expectedDuplicate">Whether a top-level envelope duplicate should be detected.</param>
    [Theory]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"A","arguments":{"Amount":1}},"params":{"name":"A","arguments":{"Amount":2}}}""", false, true)]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"A","arguments":{"Amount":1}},"\u0070arams":{"name":"A","arguments":{"Amount":2}}}""", false, true)]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"A","arguments":{"Amount":1}},"Params":{"name":"A","arguments":{"Amount":2}}}""", false, true)]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":"tools/list","method":"tools/call","params":{"name":"A","arguments":{"Amount":1}}}""", false, true)]
    [InlineData("""[{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"A"},"params":{"name":"B"}}]""", false, true)]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"A"},"params":{"name":"B"}}""", true, true)]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"A","arguments":{"Amount":1},"arguments":{"Amount":2}}}""", false, true)]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"A","arguments":{"Amount":1},"Arguments":{"Amount":2}}}""", false, true)]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"A","arguments":{"Amount":1,"Amount":2}}}""", false, false)]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"A","arguments":{"Amount":1}}}""", true, false)]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":""", false, false)]
    public void HasDuplicateEnvelopePropertiesEvaluatesRootEnvelopeOnly(
        string rawJson,
        bool withUtf8Bom,
        bool expectedDuplicate)
    {
        byte[] payload = Encoding.UTF8.GetBytes(rawJson);
        if (withUtf8Bom)
        {
            payload = [0xEF, 0xBB, 0xBF, .. payload];
        }

        McpRawJsonDuplicatePropertyValidator.HasDuplicateEnvelopeProperties(payload).ShouldBe(expectedDuplicate);
    }

    /// <summary>
    /// Verifies that duplicate keys in the JSON-RPC <c>params</c> object itself fail closed as
    /// <see cref="FrontComposerMcpFailureCategory.ValidationFailed"/> rather than escaping as
    /// <see cref="FrontComposerMcpFailureCategory.DownstreamFailed"/>.
    /// </summary>
    /// <param name="rawParamsJson">The malformed JSON-RPC <c>params</c> object.</param>
    [Theory]
    [InlineData("""{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":1},"arguments":{"Amount":2}}""")]
    [InlineData("""{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":1},"\u0061rguments":{"Amount":2}}""")]
    [InlineData("""{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":1},"Arguments":{"Amount":2}}""")]
    [InlineData("""{"name":"Billing.Other.Execute","name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":1}}""")]
    [InlineData("""{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":42},"_meta":{"progressToken":"a","progressToken":"b"}}""")]
    public async Task CallToolHandlerRejectsDuplicateParamsPropertiesAsValidationFailedAsync(string rawParamsJson)
    {
        RecordingCommandService dispatcher = new();
        McpAuditLoggerProvider logs = new();
        await using ServiceProvider provider = BuildHandlerServices(dispatcher, logs);
        using IServiceScope scope = provider.CreateScope();
        RequestContext<CallToolRequestParams> request = BuildRawRequest(scope.ServiceProvider, rawParamsJson);

        CallToolResult result = await InvokeCallToolHandlerAsync(request, TestContext.Current.CancellationToken).ConfigureAwait(true);

        result.IsError.GetValueOrDefault().ShouldBeTrue();
        result.Content.Single().ShouldBeOfType<TextContentBlock>().Text.ShouldBe("Request failed.");
        result.StructuredContent.ShouldBeNull();
        dispatcher.DispatchCount.ShouldBe(0);
        provider.GetRequiredService<IUlidFactory>().ShouldBeOfType<CountingUlidFactory>().Count.ShouldBe(0);
        logs.Entries.ShouldContain(entry => entry.Contains("MCP command invocation failed with category ValidationFailed.", StringComparison.Ordinal));
        logs.Entries.ShouldNotContain(entry => entry.Contains("DownstreamFailed", StringComparison.Ordinal));
        logs.Entries.ShouldNotContain(entry => entry.Contains("ArgumentException", StringComparison.Ordinal));
    }

    /// <summary>
    /// Verifies that the lifecycle tool rejects exact-ordinal, Unicode-escaped, case-variant,
    /// and params-level duplicate properties with the hidden-unknown envelope instead of
    /// returning the snapshot for the last-wins handle.
    /// </summary>
    /// <param name="argumentsTemplate">JSON arguments template with <c>{HANDLE}</c> placeholder.</param>
    /// <param name="duplicateParamsArguments">Whether to duplicate the <c>arguments</c> property on <c>params</c>.</param>
    [Theory]
    [InlineData("""{"correlationId":"01JZ0R5K9N8W4Y7V3Q2P6C1A00","correlationId":"{HANDLE}"}""", false)]
    [InlineData("""{"correlationId":"01JZ0R5K9N8W4Y7V3Q2P6C1A00","\u0063orrelationId":"{HANDLE}"}""", false)]
    [InlineData("""{"correlationId":"01JZ0R5K9N8W4Y7V3Q2P6C1A00","CorrelationId":"{HANDLE}"}""", false)]
    [InlineData("""{"correlationId":"{HANDLE}"}""", true)]
    public async Task LifecycleToolRejectsDuplicateRawJsonPropertiesAsHiddenUnknownAsync(
        string argumentsTemplate,
        bool duplicateParamsArguments)
    {
        ArgumentNullException.ThrowIfNull(argumentsTemplate);
        RecordingCommandService dispatcher = new();
        await using ServiceProvider provider = BuildHandlerServices(dispatcher, logs: null);
        using IServiceScope scope = provider.CreateScope();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        CallToolResult acknowledgement = await InvokeCallToolHandlerAsync(
            BuildRawRequest(
                scope.ServiceProvider,
                $$$"""{"name":"{{{CommandToolName}}}","arguments":{"Amount":42}}"""),
            cancellationToken).ConfigureAwait(true);
        acknowledgement.IsError.GetValueOrDefault().ShouldBeFalse();
        string correlationId = acknowledgement.StructuredContent.ShouldNotBeNull()
            .GetProperty("correlationId").GetString().ShouldNotBeNull();

        string argumentsJson = argumentsTemplate.Replace("{HANDLE}", correlationId, StringComparison.Ordinal);
        string rawParamsJson = duplicateParamsArguments
            ? $$"""{"name":"{{LifecycleToolName}}","arguments":{"correlationId":"01JZ0R5K9N8W4Y7V3Q2P6C1A00"},"arguments":{{argumentsJson}}}"""
            : $$"""{"name":"{{LifecycleToolName}}","arguments":{{argumentsJson}}}""";

        CallToolResult duplicateRead = await InvokeCallToolHandlerAsync(
            BuildRawRequest(scope.ServiceProvider, rawParamsJson),
            cancellationToken).ConfigureAwait(true);

        duplicateRead.IsError.GetValueOrDefault().ShouldBeTrue();
        duplicateRead.Content.Single().ShouldBeOfType<TextContentBlock>().Text.ShouldBe("Request failed.");
        JsonElement structured = duplicateRead.StructuredContent.ShouldNotBeNull();
        structured.GetProperty("category").GetString().ShouldBe("unknown_tool");
        structured.GetRawText().ShouldNotContain(correlationId);

        // Control: a clean single-key lifecycle request for the exact same handle succeeds.
        CallToolResult cleanRead = await InvokeCallToolHandlerAsync(
            BuildRawRequest(
                scope.ServiceProvider,
                $$$"""{"name":"{{{LifecycleToolName}}}","arguments":{"correlationId":"{{{correlationId}}}"}}"""),
            cancellationToken).ConfigureAwait(true);
        cleanRead.IsError.GetValueOrDefault().ShouldBeFalse();
        cleanRead.StructuredContent.ShouldNotBeNull().GetProperty("correlationId").GetString().ShouldBe(correlationId);
    }

    /// <summary>
    /// Verifies over a real loopback HTTP <see cref="FrontComposerMcpEndpointRouteBuilderExtensions.MapFrontComposerMcp"/>
    /// host that raw HTTP POST payloads with duplicate keys at the JSON-RPC envelope, <c>params</c>,
    /// <c>params.arguments</c>, and lifecycle arguments are all rejected fail-closed while valid calls succeed.
    /// </summary>
    [Fact]
    public async Task MappedHttpHostRejectsRawWireDuplicatePropertiesAtAllLevelsAsync()
    {
        McpAuditLoggerProvider logs = new();
        RecordingCommandService dispatcher = new();
        await using WebApplication app = BuildHttpApp(dispatcher, logs);
        string address = await McpHttpTestHost.StartAsync(app, TestContext.Current.CancellationToken).ConfigureAwait(true);
        using HttpClient client = new();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        // 1. Anonymous caller sending duplicate envelope keys must still get 401 before body inspection.
        const string duplicateEnvelopeBody =
            """{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":1}},"params":{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":2}}}""";
        (HttpStatusCode anonStatus, _) = await PostRawMcpAsync(client, address, apiKey: null, duplicateEnvelopeBody, cancellationToken).ConfigureAwait(true);
        anonStatus.ShouldBe(HttpStatusCode.Unauthorized);

        // 2. Authenticated top-level JSON-RPC envelope and params-level duplicates (exact, escaped, case-variant, method, batch).
        string[] duplicateEnvelopes =
        [
            duplicateEnvelopeBody,
            """{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":1}},"\u0070arams":{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":2}}}""",
            """{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":1}},"Params":{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":2}}}""",
            """{"jsonrpc":"2.0","id":4,"method":"tools/list","method":"tools/call","params":{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":99}}}""",
            """[{"jsonrpc":"2.0","id":5,"method":"tools/call","params":{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":1}},"params":{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":2}}}]""",
            """{"jsonrpc":"2.0","id":6,"method":"tools/call","params":{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":1},"arguments":{"Amount":2}}}""",
            """{"jsonrpc":"2.0","id":7,"method":"tools/call","params":{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":1},"Arguments":{"Amount":2}}}""",
        ];

        foreach (string body in duplicateEnvelopes)
        {
            (HttpStatusCode status, string responseText) = await PostRawMcpAsync(client, address, AgentApiKey, body, cancellationToken).ConfigureAwait(true);
            status.ShouldBe(HttpStatusCode.BadRequest);
            using JsonDocument errorDoc = JsonDocument.Parse(responseText);
            errorDoc.RootElement.GetProperty("jsonrpc").GetString().ShouldBe("2.0");
            errorDoc.RootElement.GetProperty("error").GetProperty("code").GetInt32().ShouldBe(-32600);
            errorDoc.RootElement.GetProperty("error").GetProperty("message").GetString().ShouldBe("Invalid Request");
            responseText.ShouldNotContain("Amount", Case.Insensitive);
            responseText.ShouldNotContain("params", Case.Insensitive);
            responseText.ShouldNotContain(TenantId, Case.Insensitive);
            responseText.ShouldNotContain(UserId, Case.Insensitive);
        }

        // 3. Authenticated params.arguments duplicates (exact, escaped, case-variant) reach FrontComposer validation.
        string[] duplicateArgumentEnvelopes =
        [
            """{"jsonrpc":"2.0","id":10,"method":"tools/call","params":{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":1,"Amount":2}}}""",
            """{"jsonrpc":"2.0","id":11,"method":"tools/call","params":{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":1,"\u0041mount":2}}}""",
            """{"jsonrpc":"2.0","id":12,"method":"tools/call","params":{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":1,"amount":2}}}""",
        ];

        foreach (string body in duplicateArgumentEnvelopes)
        {
            (HttpStatusCode status, string responseText) = await PostRawMcpAsync(client, address, AgentApiKey, body, cancellationToken).ConfigureAwait(true);
            status.ShouldBe(HttpStatusCode.OK);
            CallToolResult toolResult = ParseCallToolResult(responseText);
            toolResult.IsError.GetValueOrDefault().ShouldBeTrue();
            toolResult.Content.Single().ShouldBeOfType<TextContentBlock>().Text.ShouldBe("Request failed.");
            toolResult.StructuredContent.ShouldBeNull();
            responseText.ShouldNotContain("Amount", Case.Insensitive);
            responseText.ShouldNotContain(TenantId, Case.Insensitive);
            responseText.ShouldNotContain(UserId, Case.Insensitive);
        }

        dispatcher.DispatchCount.ShouldBe(0, "none of the duplicate-key calls may dispatch.");

        // 4. Control: valid raw HTTP tools/call succeeds and dispatches once.
        const string validCallBody =
            """{"jsonrpc":"2.0","id":20,"method":"tools/call","params":{"name":"Billing.DuplicateGuardCommand.Execute","arguments":{"Amount":77}}}""";
        (HttpStatusCode validStatus, string validResponseText) = await PostRawMcpAsync(client, address, AgentApiKey, validCallBody, cancellationToken).ConfigureAwait(true);
        validStatus.ShouldBe(HttpStatusCode.OK);
        CallToolResult acknowledged = ParseCallToolResult(validResponseText);
        acknowledged.IsError.GetValueOrDefault().ShouldBeFalse();
        string correlationId = acknowledged.StructuredContent.ShouldNotBeNull()
            .GetProperty("correlationId").GetString().ShouldNotBeNull();
        dispatcher.DispatchCount.ShouldBe(1);
        dispatcher.LastDispatched.ShouldBeOfType<DuplicateGuardCommand>().Amount.ShouldBe(77);

        // 5. Raw HTTP lifecycle read with duplicate correlationId must fail closed as unknown_tool.
        string duplicateLifecycleBody = $$$$"""
            {"jsonrpc":"2.0","id":21,"method":"tools/call","params":{"name":"{{{{LifecycleToolName}}}}","arguments":{"correlationId":"01JZ0R5K9N8W4Y7V3Q2P6C1A00","correlationId":"{{{{correlationId}}}}"}}}
            """;
        (HttpStatusCode dupLifecycleStatus, string dupLifecycleText) = await PostRawMcpAsync(client, address, AgentApiKey, duplicateLifecycleBody, cancellationToken).ConfigureAwait(true);
        dupLifecycleStatus.ShouldBe(HttpStatusCode.OK);
        CallToolResult dupLifecycleResult = ParseCallToolResult(dupLifecycleText);
        dupLifecycleResult.IsError.GetValueOrDefault().ShouldBeTrue();
        dupLifecycleResult.StructuredContent.ShouldNotBeNull().GetProperty("category").GetString().ShouldBe("unknown_tool");
        dupLifecycleText.ShouldNotContain(correlationId);

        // 6. Control: clean raw HTTP lifecycle read returns the snapshot.
        string validLifecycleBody = $$$$"""
            {"jsonrpc":"2.0","id":22,"method":"tools/call","params":{"name":"{{{{LifecycleToolName}}}}","arguments":{"correlationId":"{{{{correlationId}}}}"}}}
            """;
        (HttpStatusCode validLifecycleStatus, string validLifecycleText) = await PostRawMcpAsync(client, address, AgentApiKey, validLifecycleBody, cancellationToken).ConfigureAwait(true);
        validLifecycleStatus.ShouldBe(HttpStatusCode.OK);
        CallToolResult validLifecycleResult = ParseCallToolResult(validLifecycleText);
        validLifecycleResult.IsError.GetValueOrDefault().ShouldBeFalse();
        validLifecycleResult.StructuredContent.ShouldNotBeNull().GetProperty("correlationId").GetString().ShouldBe(correlationId);

        await app.StopAsync(cancellationToken).ConfigureAwait(true);

        logs.Entries.Count(entry => entry.Contains("MCP command invocation failed with category ValidationFailed.", StringComparison.Ordinal))
            .ShouldBe(duplicateArgumentEnvelopes.Length);
        logs.Entries.ShouldNotContain(entry => entry.Contains("DownstreamFailed", StringComparison.Ordinal));
    }

    private static WebApplication BuildHttpApp(RecordingCommandService dispatcher, McpAuditLoggerProvider logs)
    {
        WebApplicationBuilder builder = McpHttpTestHost.CreateBuilder("Production", logs);
        _ = builder.Services.AddSingleton<IFrontComposerMcpTenantToolGate>(new SingleTenantToolGate());
        _ = builder.Services.AddSingleton<ICommandService>(dispatcher);
        _ = builder.Services.AddSingleton<ICommandServiceWithLifecycle>(dispatcher);
        _ = builder.Services.AddSingleton(CreateLifecycleStateService());
        _ = builder.Services.AddAuthentication(FrontComposerMcpAuthenticationDefaults.ApiKeyScheme).AddFrontComposerMcpApiKey();
        _ = builder.Services.AddAuthorization();
        _ = builder.Services.AddFrontComposerMcp(options =>
        {
            options.ApiKeys[AgentApiKey] = new FrontComposerMcpApiKeyIdentity(TenantId, UserId);
            options.Manifests.Add(CreateManifest());
            options.ManifestAssemblies.Add(typeof(DuplicateGuardCommand).Assembly);
        });

        WebApplication app = builder.Build();
        _ = app.UseAuthentication();
        _ = app.UseAuthorization();
        _ = app.MapFrontComposerMcp();
        return app;
    }

    private static ServiceProvider BuildHandlerServices(
        RecordingCommandService dispatcher,
        McpAuditLoggerProvider? logs)
    {
        ServiceCollection services = new();
        _ = services.AddLogging(logging =>
        {
            _ = logging.SetMinimumLevel(LogLevel.Trace);
            if (logs is not null)
            {
                _ = logging.AddProvider(logs);
            }
        });
        _ = services.AddSingleton<IFrontComposerMcpTenantToolGate, AllowAllMcpTenantToolGate>();
        _ = services.AddSingleton<IFrontComposerMcpResourceVisibilityGate, AllowAllResourceVisibilityGate>();
        _ = services.AddScoped<IFrontComposerMcpAgentContextAccessor>(_ => new StaticAgentContextAccessor());
        _ = services.AddSingleton<ICommandService>(dispatcher);
        _ = services.AddSingleton<ICommandServiceWithLifecycle>(dispatcher);
        _ = services.AddSingleton(CreateLifecycleStateService());
        _ = services.AddSingleton<IUlidFactory>(new CountingUlidFactory());
        _ = services.AddFrontComposerMcp(options =>
        {
            options.Manifests.Add(CreateManifest());
            options.ManifestAssemblies.Add(typeof(DuplicateGuardCommand).Assembly);
        });
        return services.BuildServiceProvider();
    }

    private static async Task<(HttpStatusCode Status, string Body)> PostRawMcpAsync(
        HttpClient client,
        string address,
        string? apiKey,
        string rawJsonBody,
        CancellationToken cancellationToken)
    {
        using StringContent content = new(rawJsonBody, Encoding.UTF8, "application/json");
        using HttpRequestMessage request = new(HttpMethod.Post, address + "/mcp") { Content = content };
        request.Headers.Accept.ParseAdd("application/json, text/event-stream");
        request.Headers.TryAddWithoutValidation("MCP-Protocol-Version", "2025-03-26").ShouldBeTrue();
        if (apiKey is not null)
        {
            request.Headers.TryAddWithoutValidation(McpHttpTestHost.ApiKeyHeaderName, apiKey).ShouldBeTrue();
        }

        using HttpResponseMessage response = await client.SendAsync(request, cancellationToken).ConfigureAwait(true);
        string body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(true);
        return (response.StatusCode, body);
    }

    private static CallToolResult ParseCallToolResult(string responseBody)
    {
        string jsonPayload = ExtractJsonRpcPayload(responseBody);
        JsonRpcResponse rpcResponse = JsonSerializer.Deserialize<JsonRpcMessage>(jsonPayload, McpJsonUtilities.ProtocolOptions)
            .ShouldBeOfType<JsonRpcResponse>($"Expected JsonRpcResponse but got: {jsonPayload}");
        return rpcResponse.Result.Deserialize<CallToolResult>(McpJsonUtilities.ProtocolOptions).ShouldNotBeNull();
    }

    private static string ExtractJsonRpcPayload(string responseBody)
    {
        string trimmed = responseBody.Trim();
        if (trimmed.StartsWith('{'))
        {
            return trimmed;
        }

        foreach (string line in trimmed.Split('\n'))
        {
            string candidate = line.Trim();
            if (candidate.StartsWith("data:", StringComparison.Ordinal))
            {
                string data = candidate["data:".Length..].Trim();
                if (data.StartsWith('{'))
                {
                    return data;
                }
            }
        }

        throw new InvalidOperationException("No JSON-RPC payload was found in the MCP HTTP response.");
    }

    private static RequestContext<CallToolRequestParams> BuildRawRequest(IServiceProvider services, string rawParamsJson)
    {
        string json = $$"""{"jsonrpc":"2.0","id":"dw1321","method":"tools/call","params":{{rawParamsJson}}}""";
        JsonRpcRequest request = JsonSerializer.Deserialize<JsonRpcMessage>(json, McpJsonUtilities.ProtocolOptions)
            .ShouldBeOfType<JsonRpcRequest>();
        CallToolRequestParams parameters = request.Params.Deserialize<CallToolRequestParams>(McpJsonUtilities.ProtocolOptions)
            .ShouldNotBeNull();
        return new RequestContext<CallToolRequestParams>(Substitute.For<McpServer>(), request, parameters)
        {
            Services = services,
        };
    }

    private static ValueTask<CallToolResult> InvokeCallToolHandlerAsync(
        RequestContext<CallToolRequestParams> request,
        CancellationToken cancellationToken)
    {
        McpServerOptions options = request.Services!.GetRequiredService<IOptions<McpServerOptions>>().Value;
        McpRequestHandler<CallToolRequestParams, CallToolResult> handler =
            options.Handlers.CallToolHandler.ShouldNotBeNull();
        return handler(request, cancellationToken);
    }

    private static McpManifest CreateManifest()
        => new(
            "frontcomposer.mcp.v1",
            [
                new McpCommandDescriptor(
                    CommandToolName,
                    typeof(DuplicateGuardCommand).FullName!,
                    "Billing",
                    "Duplicate guard command",
                    "Test command for duplicate JSON property rejection.",
                    null,
                    [
                        new McpParameterDescriptor("Amount", "Int32", "number", true, false, "Amount", null, [], false),
                    ],
                    ["TenantId", "UserId", "MessageId", "CommandId", "CorrelationId"]),
            ],
            []);

    /// <summary>
    /// Test command used by <see cref="RawJsonDuplicatePropertyTests"/>.
    /// </summary>
    public sealed class DuplicateGuardCommand
    {
        /// <summary>Gets or sets the server-injected message identifier.</summary>
        public string MessageId { get; set; } = string.Empty;

        /// <summary>Gets or sets the server-injected command identifier.</summary>
        public string CommandId { get; set; } = string.Empty;

        /// <summary>Gets or sets the server-injected correlation identifier.</summary>
        public string CorrelationId { get; set; } = string.Empty;

        /// <summary>Gets or sets the server-injected tenant identifier.</summary>
        public string TenantId { get; set; } = string.Empty;

        /// <summary>Gets or sets the server-injected user identifier.</summary>
        public string UserId { get; set; } = string.Empty;

        /// <summary>Gets or sets the command amount parameter.</summary>
        public int Amount { get; set; }
    }

    private sealed class SingleTenantToolGate : IFrontComposerMcpTenantToolGate
    {
        public ValueTask<bool> IsVisibleAsync(
            McpCommandDescriptor descriptor,
            FrontComposerMcpAgentContext context,
            CancellationToken cancellationToken)
            => ValueTask.FromResult(string.Equals(context.TenantId, TenantId, StringComparison.Ordinal));
    }

    private sealed class StaticAgentContextAccessor : IFrontComposerMcpAgentContextAccessor
    {
        public FrontComposerMcpAgentContext GetContext()
            => new(
                TenantId,
                UserId,
                new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, UserId)], "Test")));
    }

    private sealed class CountingUlidFactory : IUlidFactory
    {
        private static readonly string[] Handles =
        [
            "01JZ0R5K9N8W4Y7V3Q2P6C1A0C",
            "01JZ0R5K9N8W4Y7V3Q2P6C1A0D",
            "01JZ0R5K9N8W4Y7V3Q2P6C1A0E",
            "01JZ0R5K9N8W4Y7V3Q2P6C1A0F",
        ];

        public int Count { get; private set; }

        public string NewUlid()
        {
            string value = Handles[Count % Handles.Length];
            Count++;
            return value;
        }
    }

    private sealed class RecordingCommandService : ICommandServiceWithLifecycle
    {
        public object? LastDispatched { get; private set; }

        public int DispatchCount { get; private set; }

        public Task<CommandResult> DispatchAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default)
            where TCommand : class
            => DispatchAsync(command, null, cancellationToken);

        public Task<CommandResult> DispatchAsync<TCommand>(
            TCommand command,
            Action<CommandLifecycleState, string?>? onLifecycleChange,
            CancellationToken cancellationToken = default)
            where TCommand : class
        {
            LastDispatched = command;
            DispatchCount++;
            string messageId = command.GetType().GetProperty("MessageId")?.GetValue(command) as string ?? "01JZ0R5K9N8W4Y7V3Q2P6C1A0C";
            string correlationId = command.GetType().GetProperty("CorrelationId")?.GetValue(command) as string ?? "01JZ0R5K9N8W4Y7V3Q2P6C1A0D";
            onLifecycleChange?.Invoke(CommandLifecycleState.Confirmed, messageId);
            return Task.FromResult(new CommandResult(messageId, "Accepted", correlationId, RetryAfter: TimeSpan.FromMilliseconds(250)));
        }
    }

    private static ILifecycleStateService CreateLifecycleStateService()
    {
        ILifecycleStateService service = Substitute.For<ILifecycleStateService>();
        _ = service.Subscribe(Arg.Any<string>(), Arg.Any<Action<CommandLifecycleTransition>>())
            .Returns(_ => Substitute.For<IDisposable>());
        return service;
    }
}
