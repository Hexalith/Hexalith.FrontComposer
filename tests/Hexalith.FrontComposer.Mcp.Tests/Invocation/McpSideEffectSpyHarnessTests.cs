using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;

using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Contracts.Schema;
using Hexalith.FrontComposer.Mcp.Invocation;
using Hexalith.FrontComposer.Mcp.Rendering;

using Microsoft.AspNetCore.Http;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Multi-seam zero-side-effect regression suite (DW-1322) proving that every rejected MCP command
/// invocation, projection read, and lifecycle status lookup leaves EventStore dispatch, query
/// execution, lifecycle state/tracking, SignalR notifications/subscriptions, projection rendering,
/// token relay, auth redirect, outbound HTTP, storage, and server-side ULID seams completely untouched.
/// </summary>
public sealed class McpSideEffectSpyHarnessTests
{
    private const string NeverIssuedCanonicalUlid = "01JZ0R5K9N8W4Y7V3Q2P6C1A0Z";

    /// <summary>
    /// Positive control verifying that an authorized command invocation actually triggers the
    /// expected command dispatch, lifecycle state, and ULID allocation seams while leaving
    /// unrelated seams untouched.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Fact]
    public async Task PositiveControlAuthorizedCommandObservesDispatchLifecycleAndIdentitySeamsAsync()
    {
        using McpSideEffectSpyHarness harness = new();

        FrontComposerMcpResult result = await harness.CommandInvoker.InvokeAsync(
            McpSideEffectSpyHarness.PayInvoiceToolName,
            ParseArguments("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse(result.Category.ToString());
        harness.CommandService.DispatchCount.ShouldBe(1);
        SpyPayInvoiceCommand dispatched = harness.CommandService.DispatchedCommands.ShouldHaveSingleItem()
            .ShouldBeOfType<SpyPayInvoiceCommand>();
        dispatched.Amount.ShouldBe(42);
        dispatched.TenantId.ShouldBe(McpSideEffectSpyHarness.TenantA);
        dispatched.UserId.ShouldBe(McpSideEffectSpyHarness.AgentA);
        FrontComposerMcpUlid.IsCanonical(dispatched.MessageId).ShouldBeTrue();
        FrontComposerMcpUlid.IsCanonical(dispatched.CorrelationId).ShouldBeTrue();

        harness.UlidFactory.AllocationCount.ShouldBe(2);
        harness.LifecycleStateService.SubscribeCount.ShouldBe(1);
        harness.LifecycleStateService.TransitionCount.ShouldBeGreaterThanOrEqualTo(2);

        // Unrelated seams stay at zero even during a successful command dispatch.
        harness.QueryService.QueryCount.ShouldBe(0);
        harness.ProjectionRenderer.RenderCount.ShouldBe(0);
        harness.ProjectionChangeNotifier.TotalCallCount.ShouldBe(0);
        harness.ProjectionSubscription.TotalCallCount.ShouldBe(0);
        harness.TokenRelayAuthenticationService.TotalCallCount.ShouldBe(0);
        harness.AuthRedirector.RedirectCount.ShouldBe(0);
        harness.HttpClientFactory.TotalCallCount.ShouldBe(0);
        harness.StorageService.TotalCallCount.ShouldBe(0);
        harness.CommandLifecycleTracker.TotalCallCount.ShouldBe(0);
        harness.LifecycleBridgeRegistry.EnsureCount.ShouldBe(0);
    }

    /// <summary>
    /// Positive control verifying that an authorized projection read observes query execution and
    /// projection rendering while leaving command, lifecycle, SignalR, token-relay, and storage seams untouched.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Fact]
    public async Task PositiveControlAuthorizedProjectionReadObservesQueryAndRendererSeamsAsync()
    {
        using McpSideEffectSpyHarness harness = new();

        FrontComposerMcpResult result = await harness.ProjectionReader.ReadAsync(
            McpSideEffectSpyHarness.InvoiceProjectionUri,
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse(result.Category.ToString());
        result.Text.ShouldContain("INV-100");
        harness.QueryService.QueryCount.ShouldBe(1);
        harness.ProjectionRenderer.RenderCount.ShouldBe(1);
        harness.QueryService.CapturedRequests.ShouldHaveSingleItem().TenantId.ShouldBe(McpSideEffectSpyHarness.TenantA);

        harness.CommandService.DispatchCount.ShouldBe(0);
        harness.LifecycleStateService.TotalCallCount.ShouldBe(0);
        harness.ProjectionChangeNotifier.TotalCallCount.ShouldBe(0);
        harness.ProjectionSubscription.TotalCallCount.ShouldBe(0);
        harness.TokenRelayAuthenticationService.TotalCallCount.ShouldBe(0);
        harness.AuthRedirector.RedirectCount.ShouldBe(0);
        harness.HttpClientFactory.TotalCallCount.ShouldBe(0);
        harness.StorageService.TotalCallCount.ShouldBe(0);
        harness.UlidFactory.AllocationCount.ShouldBe(0);
    }

    /// <summary>
    /// Positive control verifying that an authorized lifecycle status read returns the owner's
    /// recorded snapshot without triggering any new side effects.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Fact]
    public async Task PositiveControlAuthorizedLifecycleReadReturnsSnapshotWithZeroNewSideEffectsAsync()
    {
        using McpSideEffectSpyHarness harness = new();
        string correlationId = await SeedOwnedCommandAsync(harness);
        harness.ResetCounters();

        FrontComposerMcpResult snapshot = await harness.LifecycleTracker.ReadAsync(
            ParseArguments($$"""{"correlationId":"{{correlationId}}"}"""),
            TestContext.Current.CancellationToken);

        snapshot.IsError.ShouldBeFalse(snapshot.Category.ToString());
        snapshot.StructuredContent!["correlationId"]!.GetValue<string>().ShouldBe(correlationId);
        snapshot.StructuredContent!["state"]!.GetValue<string>().ShouldBe("Confirmed");
        harness.AssertZeroSideEffects();
    }

    /// <summary>
    /// Meta-control proving that <see cref="McpSideEffectSpyHarness.AssertZeroSideEffects"/> fails
    /// loudly when any individual monitored seam records an invocation.
    /// </summary>
    /// <param name="seamName">Identifier of the monitored seam to trip.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Theory]
    [InlineData("CommandService")]
    [InlineData("QueryService")]
    [InlineData("LifecycleStateService")]
    [InlineData("CommandLifecycleTracker")]
    [InlineData("LifecycleBridgeRegistry")]
    [InlineData("ProjectionChangeNotifier")]
    [InlineData("ProjectionSubscription")]
    [InlineData("ProjectionRenderer")]
    [InlineData("TokenRelayAuthenticationService")]
    [InlineData("AuthRedirector")]
    [InlineData("HttpClientFactory")]
    [InlineData("StorageService")]
    [InlineData("UlidFactory")]
    public async Task AssertZeroSideEffectsFailsWhenAnyMonitoredSeamIsInvokedAsync(string seamName)
    {
        using McpSideEffectSpyHarness harness = new();
        CancellationToken ct = TestContext.Current.CancellationToken;

        switch (seamName)
        {
            case "CommandService":
                _ = await harness.CommandService.DispatchAsync(new SpyPayInvoiceCommand(), ct);
                break;
            case "QueryService":
                _ = await harness.QueryService.QueryAsync<SpyInvoiceProjection>(
                    QueryRequest.Create(new ProjectionQuery(typeof(SpyInvoiceProjection).FullName!), McpSideEffectSpyHarness.TenantA),
                    ct);
                break;
            case "LifecycleStateService":
                harness.LifecycleStateService.Transition(NeverIssuedCanonicalUlid, CommandLifecycleState.Submitting);
                break;
            case "CommandLifecycleTracker":
                harness.CommandLifecycleTracker.Transition(NeverIssuedCanonicalUlid, CommandLifecycleState.Submitting);
                break;
            case "LifecycleBridgeRegistry":
                harness.LifecycleBridgeRegistry.Ensure<SpyLifecycleStateService>();
                break;
            case "ProjectionChangeNotifier":
                harness.ProjectionChangeNotifier.NotifyChanged(typeof(SpyInvoiceProjection).FullName!);
                break;
            case "ProjectionSubscription":
                await harness.ProjectionSubscription.SubscribeAsync(
                    typeof(SpyInvoiceProjection).FullName!,
                    McpSideEffectSpyHarness.TenantA,
                    ct);
                break;
            case "ProjectionRenderer":
                _ = harness.ProjectionRenderer.Render(
                    new McpProjectionRenderRequest(
                        new Contracts.Mcp.McpResourceDescriptor(
                            McpSideEffectSpyHarness.InvoiceProjectionUri,
                            "InvoiceProjection",
                            typeof(SpyInvoiceProjection).FullName!,
                            "Billing",
                            "Invoices",
                            null,
                            []),
                        [],
                        0,
                        IsTruncated: false,
                        RequestId: NeverIssuedCanonicalUlid),
                    new FrontComposerMcpOptions(),
                    ct);
                break;
            case "TokenRelayAuthenticationService":
                _ = await harness.TokenRelayAuthenticationService.AuthenticateAsync(new DefaultHttpContext(), scheme: null);
                break;
            case "AuthRedirector":
                await harness.AuthRedirector.RedirectAsync(returnUrl: "/mcp", ct);
                break;
            case "HttpClientFactory":
                using (HttpClient client = harness.HttpClientFactory.CreateClient("eventstore"))
                {
                    _ = client;
                }

                break;
            case "StorageService":
                await harness.StorageService.SetAsync("k", "v", ct);
                break;
            case "UlidFactory":
                _ = harness.UlidFactory.NewUlid();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(seamName), seamName, "Unknown seam.");
        }

        _ = Should.Throw<ShouldAssertException>(() => harness.AssertZeroSideEffects());
    }

    /// <summary>
    /// Verifies that unknown, case-variant, empty, control-character, cross-tenant hidden, and
    /// policy-denied command invocations produce zero side effects across every monitored seam.
    /// </summary>
    /// <param name="toolName">The tool name submitted to the command invoker.</param>
    /// <param name="argumentsJson">The JSON arguments payload.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Theory]
    [InlineData("Billing.NonExistentCommand.Execute", """{"Amount":42}""")]
    [InlineData("billing.payinvoicecommand.execute", """{"Amount":42}""")]
    [InlineData("", """{"Amount":42}""")]
    [InlineData("   ", """{"Amount":42}""")]
    [InlineData("Billing.Pay\u0001Invoice.Execute", """{"Amount":42}""")]
    [InlineData(McpSideEffectSpyHarness.CatalogToolName, """{"Label":"CrossTenant"}""")]
    [InlineData(McpSideEffectSpyHarness.RestrictedToolName, """{"Amount":42}""")]
    public async Task RejectedCommandAdmissionProducesZeroSideEffectsAcrossAllSeamsAsync(
        string toolName,
        string argumentsJson)
    {
        using McpSideEffectSpyHarness harness = new();
        harness.CommandPolicyGate.AllowAll = false;

        FrontComposerMcpResult result = await harness.CommandInvoker.InvokeAsync(
            toolName,
            ParseArguments(argumentsJson),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        harness.AssertZeroSideEffects();
    }

    /// <summary>
    /// Verifies that spoofing any server-controlled derivable parameter is rejected before ULID
    /// allocation, command construction, dispatch, or any other side effect.
    /// </summary>
    /// <param name="spoofedField">Derivable field name injected into caller arguments.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Theory]
    [InlineData("TenantId")]
    [InlineData("tenantid")]
    [InlineData("UserId")]
    [InlineData("MessageId")]
    [InlineData("CommandId")]
    [InlineData("CorrelationId")]
    public async Task RejectedCommandSpoofedDerivableParameterProducesZeroSideEffectsAsync(string spoofedField)
    {
        using McpSideEffectSpyHarness harness = new();

        FrontComposerMcpResult result = await harness.CommandInvoker.InvokeAsync(
            McpSideEffectSpyHarness.PayInvoiceToolName,
            ParseArguments($$"""{"Amount":42,"{{spoofedField}}":"attacker-injected"}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.ValidationFailed);
        harness.AssertZeroSideEffects();
    }

    /// <summary>
    /// Verifies that duplicate raw JSON-RPC properties (exact ordinal, Unicode-escaped,
    /// case-variant, and <c>params</c>-level duplicates) produce zero side effects across all seams.
    /// </summary>
    /// <param name="rawParamsJson">Raw JSON-RPC <c>params</c> object containing duplicate keys.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Theory]
    [InlineData("""{"name":"Billing.PayInvoiceCommand.Execute","arguments":{"Amount":10,"Amount":20}}""")]
    [InlineData("""{"name":"Billing.PayInvoiceCommand.Execute","arguments":{"Amount":10,"\u0041mount":20}}""")]
    [InlineData("""{"name":"Billing.PayInvoiceCommand.Execute","arguments":{"Amount":10,"amount":20}}""")]
    [InlineData("""{"name":"Billing.PayInvoiceCommand.Execute","arguments":{"Amount":10},"arguments":{"Amount":20}}""")]
    [InlineData("""{"name":"Billing.PayInvoiceCommand.Execute","arguments":{"Amount":10},"_meta":{"tag":"a","tag":"b"}}""")]
    public async Task RejectedCommandDuplicateRawJsonPropertiesProduceZeroSideEffectsAsync(string rawParamsJson)
    {
        using McpSideEffectSpyHarness harness = new();
        JsonNode? rawParameters = JsonNode.Parse(rawParamsJson);

        FrontComposerMcpResult result = await harness.CommandInvoker.InvokeAsync(
            McpSideEffectSpyHarness.PayInvoiceToolName,
            ParseArguments("""{"Amount":10}"""),
            rawParameters,
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.ValidationFailed);
        harness.AssertZeroSideEffects();
    }

    /// <summary>
    /// Verifies that invalid argument shapes (wrong type, missing required field, unknown property,
    /// nested object/array, oversized payload) produce zero side effects across all seams.
    /// </summary>
    /// <param name="argumentsJson">Malformed or invalid JSON arguments payload.</param>
    /// <param name="maxArgumentBytes">Maximum allowed argument byte size for the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Theory]
    [InlineData("""{"Amount":"not-an-integer"}""", 65536)]
    [InlineData("""{"Amount":12.5}""", 65536)]
    [InlineData("""{}""", 65536)]
    [InlineData("""{"Amount":null}""", 65536)]
    [InlineData("""{"Amount":42,"UnknownProperty":"extra"}""", 65536)]
    [InlineData("""{"Amount":42,"Memo":{"nested":true}}""", 65536)]
    [InlineData("""{"Amount":42,"Memo":["a","b"]}""", 65536)]
    [InlineData("""{"Amount":42,"Memo":"oversized-argument-payload"}""", 16)]
    public async Task RejectedCommandInvalidArgumentsProduceZeroSideEffectsAsync(
        string argumentsJson,
        int maxArgumentBytes)
    {
        using McpSideEffectSpyHarness harness = new(
            configureOptions: options => options.MaxArgumentBytes = maxArgumentBytes);

        FrontComposerMcpResult result = await harness.CommandInvoker.InvokeAsync(
            McpSideEffectSpyHarness.PayInvoiceToolName,
            ParseArguments(argumentsJson),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.ValidationFailed);
        harness.AssertZeroSideEffects();
    }

    /// <summary>
    /// Verifies that post-construction contract validation rejection (violating <c>[Range(1, 100)]</c>)
    /// produces zero downstream side effects across EventStore, query, lifecycle, SignalR, renderer,
    /// token relay, outbound HTTP, and storage seams while emitting the DN17 handle pair.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Fact]
    public async Task RejectedCommandOutOfRangeContractProducesZeroDownstreamSideEffectsAsync()
    {
        using McpSideEffectSpyHarness harness = new();

        FrontComposerMcpResult result = await harness.CommandInvoker.InvokeAsync(
            McpSideEffectSpyHarness.PayInvoiceToolName,
            ParseArguments("""{"Amount":500}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.ValidationFailed);
        harness.AssertZeroSideEffects(includeUlidAllocations: false);
        harness.UlidFactory.AllocationCount.ShouldBe(2);
    }

    /// <summary>
    /// Verifies that missing or invalid agent contexts on command invocation fail closed with zero
    /// side effects across all seams.
    /// </summary>
    /// <param name="contextScenario">Invalid agent-context scenario identifier.</param>
    /// <param name="expectedCategory">Expected sanitized MCP failure category.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Theory]
    [InlineData("unauthenticated", FrontComposerMcpFailureCategory.AuthFailed)]
    [InlineData("blank-tenant", FrontComposerMcpFailureCategory.AuthFailed)]
    [InlineData("blank-user", FrontComposerMcpFailureCategory.AuthFailed)]
    [InlineData("throw-auth", FrontComposerMcpFailureCategory.AuthFailed)]
    [InlineData("throw-tenant", FrontComposerMcpFailureCategory.TenantMissing)]
    public async Task RejectedCommandInvalidAgentContextProducesZeroSideEffectsAsync(
        string contextScenario,
        FrontComposerMcpFailureCategory expectedCategory)
    {
        using McpSideEffectSpyHarness harness = new();
        ConfigureInvalidContext(harness.AgentContextAccessor, contextScenario);

        FrontComposerMcpResult result = await harness.CommandInvoker.InvokeAsync(
            McpSideEffectSpyHarness.PayInvoiceToolName,
            ParseArguments("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(expectedCategory);
        harness.AssertZeroSideEffects();
    }

    /// <summary>
    /// Verifies that every schema negotiation rejection on command invocation (schema mismatch,
    /// unknown baseline, unsupported algorithm, and integrity mismatch) produces zero side effects
    /// across all seams.
    /// </summary>
    /// <param name="schemaScenario">Schema failure scenario to configure.</param>
    /// <param name="expectedCategory">Expected sanitized schema failure category.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Theory]
    [InlineData("mismatch", FrontComposerMcpFailureCategory.SchemaMismatch)]
    [InlineData("unknown-baseline", FrontComposerMcpFailureCategory.UnknownSchemaBaseline)]
    [InlineData("unsupported-algorithm", FrontComposerMcpFailureCategory.UnsupportedSchemaAlgorithm)]
    [InlineData("integrity-mismatch", FrontComposerMcpFailureCategory.SchemaIntegrityMismatch)]
    public async Task RejectedCommandSchemaNegotiationProducesZeroSideEffectsAsync(
        string schemaScenario,
        FrontComposerMcpFailureCategory expectedCategory)
    {
        SchemaFingerprint? serverFingerprint = string.Equals(schemaScenario, "unknown-baseline", StringComparison.Ordinal)
            ? null
            : McpSideEffectSpyHarness.CreateFingerprint("server-command-current");

        using McpSideEffectSpyHarness harness = new(commandServerFingerprint: serverFingerprint);
        ConfigureSchemaFailure(harness, schemaScenario);

        FrontComposerMcpResult result = await harness.CommandInvoker.InvokeAsync(
            McpSideEffectSpyHarness.PayInvoiceToolName,
            ParseArguments("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(expectedCategory);
        harness.AssertZeroSideEffects();
    }

    /// <summary>
    /// Verifies that every schema negotiation rejection on projection read (schema mismatch,
    /// unknown baseline, unsupported algorithm, and integrity mismatch) produces zero side effects
    /// across all seams.
    /// </summary>
    /// <param name="schemaScenario">Schema failure scenario to configure.</param>
    /// <param name="expectedCategory">Expected sanitized schema failure category.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Theory]
    [InlineData("mismatch", FrontComposerMcpFailureCategory.SchemaMismatch)]
    [InlineData("unknown-baseline", FrontComposerMcpFailureCategory.UnknownSchemaBaseline)]
    [InlineData("unsupported-algorithm", FrontComposerMcpFailureCategory.UnsupportedSchemaAlgorithm)]
    [InlineData("integrity-mismatch", FrontComposerMcpFailureCategory.SchemaIntegrityMismatch)]
    public async Task RejectedProjectionReadSchemaNegotiationProducesZeroSideEffectsAsync(
        string schemaScenario,
        FrontComposerMcpFailureCategory expectedCategory)
    {
        SchemaFingerprint? serverFingerprint = string.Equals(schemaScenario, "unknown-baseline", StringComparison.Ordinal)
            ? null
            : McpSideEffectSpyHarness.CreateFingerprint("server-resource-current");

        using McpSideEffectSpyHarness harness = new(resourceServerFingerprint: serverFingerprint);
        ConfigureSchemaFailure(harness, schemaScenario);

        FrontComposerMcpResult result = await harness.ProjectionReader.ReadAsync(
            McpSideEffectSpyHarness.InvoiceProjectionUri,
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(expectedCategory);
        harness.AssertZeroSideEffects();
    }

    /// <summary>
    /// Verifies that unknown, hidden/cross-tenant, and malformed projection resource URIs produce
    /// zero side effects across all seams.
    /// </summary>
    /// <param name="uri">Projection URI passed to the reader.</param>
    /// <param name="tenantId">Tenant context executing the read.</param>
    /// <param name="expectedCategory">Expected failure category.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Theory]
    [InlineData("frontcomposer://Billing/projections/DoesNotExist", McpSideEffectSpyHarness.TenantA, FrontComposerMcpFailureCategory.UnknownResource)]
    [InlineData(McpSideEffectSpyHarness.InvoiceProjectionUri, McpSideEffectSpyHarness.TenantB, FrontComposerMcpFailureCategory.UnknownResource)]
    [InlineData("", McpSideEffectSpyHarness.TenantA, FrontComposerMcpFailureCategory.MalformedRequest)]
    [InlineData("   ", McpSideEffectSpyHarness.TenantA, FrontComposerMcpFailureCategory.MalformedRequest)]
    [InlineData("not-a-valid-uri", McpSideEffectSpyHarness.TenantA, FrontComposerMcpFailureCategory.MalformedRequest)]
    [InlineData("https://example.com/Billing/projections/InvoiceProjection", McpSideEffectSpyHarness.TenantA, FrontComposerMcpFailureCategory.MalformedRequest)]
    [InlineData("frontcomposer://Billing/projections/Invoice\u0001Projection", McpSideEffectSpyHarness.TenantA, FrontComposerMcpFailureCategory.MalformedRequest)]
    public async Task RejectedProjectionReadUnknownHiddenOrMalformedUriProducesZeroSideEffectsAsync(
        string uri,
        string tenantId,
        FrontComposerMcpFailureCategory expectedCategory)
    {
        using McpSideEffectSpyHarness harness = new();
        harness.AgentContextAccessor.SetAuthenticated(tenantId, McpSideEffectSpyHarness.AgentA);

        FrontComposerMcpResult result = await harness.ProjectionReader.ReadAsync(
            uri,
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(expectedCategory);
        harness.AssertZeroSideEffects();
    }

    /// <summary>
    /// Verifies that descriptor or catalog epoch drift during projection lookup rejects the read
    /// as stale with zero side effects across all seams.
    /// </summary>
    /// <param name="postDescriptorEpoch">Descriptor epoch returned on the post-lookup sample.</param>
    /// <param name="postCatalogEpoch">Catalog epoch returned on the post-lookup sample.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Theory]
    [InlineData(2, 1)]
    [InlineData(1, 2)]
    public async Task RejectedProjectionReadStaleDescriptorProducesZeroSideEffectsAsync(
        int postDescriptorEpoch,
        int postCatalogEpoch)
    {
        using McpSideEffectSpyHarness harness = new();
        harness.DescriptorEpochProvider.Enqueue(
            new McpDescriptorEpochs(1, 1),
            new McpDescriptorEpochs(postDescriptorEpoch, postCatalogEpoch));

        FrontComposerMcpResult result = await harness.ProjectionReader.ReadAsync(
            McpSideEffectSpyHarness.InvoiceProjectionUri,
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.StaleDescriptor);
        harness.AssertZeroSideEffects();
    }

    /// <summary>
    /// Verifies that missing or invalid agent contexts on projection read fail closed with zero
    /// side effects across all seams.
    /// </summary>
    /// <param name="contextScenario">Invalid agent-context scenario identifier.</param>
    /// <param name="expectedCategory">Expected failure category.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Theory]
    [InlineData("unauthenticated", FrontComposerMcpFailureCategory.AuthFailed)]
    [InlineData("blank-tenant", FrontComposerMcpFailureCategory.TenantMissing)]
    [InlineData("blank-user", FrontComposerMcpFailureCategory.AuthFailed)]
    [InlineData("throw-auth", FrontComposerMcpFailureCategory.AuthFailed)]
    [InlineData("throw-tenant", FrontComposerMcpFailureCategory.TenantMissing)]
    public async Task RejectedProjectionReadInvalidAgentContextProducesZeroSideEffectsAsync(
        string contextScenario,
        FrontComposerMcpFailureCategory expectedCategory)
    {
        using McpSideEffectSpyHarness harness = new();
        ConfigureInvalidContext(harness.AgentContextAccessor, contextScenario);

        FrontComposerMcpResult result = await harness.ProjectionReader.ReadAsync(
            McpSideEffectSpyHarness.InvoiceProjectionUri,
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(expectedCategory);
        harness.AssertZeroSideEffects();
    }

    /// <summary>
    /// Verifies that visibility revocation between query execution and projection rendering blocks
    /// rendering and leaves command, lifecycle, SignalR, token-relay, HTTP, storage, and ULID seams untouched.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Fact]
    public async Task RejectedProjectionReadPreRenderRevocationSkipsRendererAndOtherSideEffectsAsync()
    {
        using McpSideEffectSpyHarness harness = new(
            resourceVisibility: (callNumber, _, _, _) => ValueTask.FromResult(callNumber < 3));

        FrontComposerMcpResult result = await harness.ProjectionReader.ReadAsync(
            McpSideEffectSpyHarness.InvoiceProjectionUri,
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownResource);
        harness.QueryService.QueryCount.ShouldBe(1);
        harness.ProjectionRenderer.RenderCount.ShouldBe(0);
        harness.CommandService.DispatchCount.ShouldBe(0);
        harness.LifecycleStateService.TotalCallCount.ShouldBe(0);
        harness.CommandLifecycleTracker.TotalCallCount.ShouldBe(0);
        harness.LifecycleBridgeRegistry.EnsureCount.ShouldBe(0);
        harness.ProjectionChangeNotifier.TotalCallCount.ShouldBe(0);
        harness.ProjectionSubscription.TotalCallCount.ShouldBe(0);
        harness.TokenRelayAuthenticationService.TotalCallCount.ShouldBe(0);
        harness.AuthRedirector.RedirectCount.ShouldBe(0);
        harness.HttpClientFactory.TotalCallCount.ShouldBe(0);
        harness.StorageService.TotalCallCount.ShouldBe(0);
        harness.UlidFactory.AllocationCount.ShouldBe(0);
    }

    /// <summary>
    /// Verifies that rejected lifecycle status reads (unknown handle, cross-tenant handle,
    /// cross-user handle, malformed/non-canonical/confusable ULID, invalid argument shape, and
    /// duplicate raw JSON properties) produce zero side effects across all seams.
    /// </summary>
    /// <param name="scenario">Lifecycle rejection scenario identifier.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Theory]
    [InlineData("unknown-handle")]
    [InlineData("cross-tenant")]
    [InlineData("cross-user")]
    [InlineData("malformed-ulid")]
    [InlineData("lowercase-ulid")]
    [InlineData("overflow-ulid")]
    [InlineData("unicode-confusable-ulid")]
    [InlineData("missing-arguments")]
    [InlineData("extra-argument")]
    [InlineData("duplicate-raw-json")]
    public async Task RejectedLifecycleStatusReadProducesZeroSideEffectsAcrossAllSeamsAsync(string scenario)
    {
        using McpSideEffectSpyHarness harness = new();
        string ownedCorrelationId = await SeedOwnedCommandAsync(harness);
        harness.ResetCounters();

        Dictionary<string, JsonElement>? arguments;
        JsonNode? rawParameters = null;
        switch (scenario)
        {
            case "unknown-handle":
                arguments = ParseArguments($$"""{"correlationId":"{{NeverIssuedCanonicalUlid}}"}""");
                break;
            case "cross-tenant":
                harness.AgentContextAccessor.SetAuthenticated(McpSideEffectSpyHarness.TenantB, McpSideEffectSpyHarness.AgentA);
                arguments = ParseArguments($$"""{"correlationId":"{{ownedCorrelationId}}"}""");
                break;
            case "cross-user":
                harness.AgentContextAccessor.SetAuthenticated(McpSideEffectSpyHarness.TenantA, McpSideEffectSpyHarness.AgentB);
                arguments = ParseArguments($$"""{"correlationId":"{{ownedCorrelationId}}"}""");
                break;
            case "malformed-ulid":
                arguments = ParseArguments("""{"correlationId":"not-a-ulid"}""");
                break;
            case "lowercase-ulid":
                arguments = ParseArguments($$"""{"correlationId":"{{ownedCorrelationId.ToLowerInvariant()}}"}""");
                break;
            case "overflow-ulid":
                arguments = ParseArguments("""{"correlationId":"80000000000000000000000000"}""");
                break;
            case "unicode-confusable-ulid":
                arguments = ParseArguments($$"""{"correlationId":"０{{ownedCorrelationId}}"}""");
                break;
            case "missing-arguments":
                arguments = null;
                break;
            case "extra-argument":
                arguments = ParseArguments($$"""{"correlationId":"{{ownedCorrelationId}}","extra":"forbidden"}""");
                break;
            case "duplicate-raw-json":
                arguments = ParseArguments($$"""{"correlationId":"{{ownedCorrelationId}}"}""");
                rawParameters = JsonNode.Parse(
                    $$$"""{"name":"frontcomposer.lifecycle.subscribe","arguments":{"correlationId":"{{{ownedCorrelationId}}}","correlationId":"{{{NeverIssuedCanonicalUlid}}}"}}""");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(scenario), scenario, "Unknown lifecycle scenario.");
        }

        FrontComposerMcpResult result = await harness.LifecycleTracker.ReadAsync(
            arguments,
            rawParameters,
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        harness.AssertZeroSideEffects();
    }

    /// <summary>
    /// Verifies that missing or invalid agent contexts on lifecycle status reads fail closed as
    /// hidden-unknown with zero side effects across all seams.
    /// </summary>
    /// <param name="contextScenario">Invalid agent-context scenario identifier.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Theory]
    [InlineData("unauthenticated")]
    [InlineData("blank-tenant")]
    [InlineData("blank-user")]
    [InlineData("throw-auth")]
    [InlineData("throw-tenant")]
    public async Task RejectedLifecycleStatusReadInvalidContextProducesZeroSideEffectsAsync(string contextScenario)
    {
        using McpSideEffectSpyHarness harness = new();
        string ownedCorrelationId = await SeedOwnedCommandAsync(harness);
        harness.ResetCounters();
        ConfigureInvalidContext(harness.AgentContextAccessor, contextScenario);

        FrontComposerMcpResult result = await harness.LifecycleTracker.ReadAsync(
            ParseArguments($$"""{"correlationId":"{{ownedCorrelationId}}"}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        harness.AssertZeroSideEffects();
    }

    private static async Task<string> SeedOwnedCommandAsync(McpSideEffectSpyHarness harness)
    {
        FrontComposerMcpResult ack = await harness.CommandInvoker.InvokeAsync(
            McpSideEffectSpyHarness.PayInvoiceToolName,
            ParseArguments("""{"Amount":25}"""),
            TestContext.Current.CancellationToken).ConfigureAwait(false);
        ack.IsError.ShouldBeFalse(ack.Category.ToString());
        return ack.StructuredContent!["correlationId"]!.GetValue<string>();
    }

    private static Dictionary<string, JsonElement> ParseArguments(string json)
        => JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json)!;

    private static void ConfigureInvalidContext(SpyAgentContextAccessor accessor, string scenario)
    {
        switch (scenario)
        {
            case "unauthenticated":
                accessor.SetContextFactory(() => new FrontComposerMcpAgentContext(
                    McpSideEffectSpyHarness.TenantA,
                    McpSideEffectSpyHarness.AgentA,
                    new ClaimsPrincipal(new ClaimsIdentity())));
                break;
            case "blank-tenant":
                accessor.SetContextFactory(() => new FrontComposerMcpAgentContext(
                    "   ",
                    McpSideEffectSpyHarness.AgentA,
                    new ClaimsPrincipal(new ClaimsIdentity("FrontComposerMcpTest"))));
                break;
            case "blank-user":
                accessor.SetContextFactory(() => new FrontComposerMcpAgentContext(
                    McpSideEffectSpyHarness.TenantA,
                    string.Empty,
                    new ClaimsPrincipal(new ClaimsIdentity("FrontComposerMcpTest"))));
                break;
            case "throw-auth":
                accessor.SetContextFactory(() => throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.AuthFailed));
                break;
            case "throw-tenant":
                accessor.SetContextFactory(() => throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.TenantMissing));
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(scenario), scenario, "Unknown context scenario.");
        }
    }

    private static void ConfigureSchemaFailure(McpSideEffectSpyHarness harness, string scenario)
    {
        switch (scenario)
        {
            case "mismatch":
                harness.AgentContextAccessor.ClientFingerprintHint = McpSideEffectSpyHarness.CreateFingerprint("stale-client");
                break;
            case "unknown-baseline":
                harness.AgentContextAccessor.ClientFingerprintHint = McpSideEffectSpyHarness.CreateFingerprint("missing-baseline");
                break;
            case "unsupported-algorithm":
                harness.AgentContextAccessor.ClientFingerprintHint = new SchemaFingerprint(
                    "frontcomposer.schema.sha512.future",
                    new string('a', 64));
                break;
            case "integrity-mismatch":
                harness.AgentContextAccessor.ClientFingerprintHint = McpSideEffectSpyHarness.CreateFingerprint("client-trigger");
                harness.SchemaBaselineProvider.ResolutionFault = new FrontComposerMcpException(
                    FrontComposerMcpFailureCategory.SchemaIntegrityMismatch);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(scenario), scenario, "Unknown schema scenario.");
        }
    }
}
