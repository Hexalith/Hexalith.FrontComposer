using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Contracts.Schema;
using Hexalith.FrontComposer.Contracts.Storage;
using Hexalith.FrontComposer.Mcp.Extensions;
using Hexalith.FrontComposer.Mcp.Invocation;
using Hexalith.FrontComposer.Mcp.Rendering;
using Hexalith.FrontComposer.Mcp.Schema;

using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Reusable multi-seam side-effect spy harness wiring <see cref="FrontComposerMcpServiceCollectionExtensions.AddFrontComposerMcp"/>
/// together with spies across every EventStore, query, lifecycle, SignalR, renderer, token-relay,
/// outbound HTTP, storage, and ULID-allocation seam so rejected MCP calls can be proved side-effect free.
/// </summary>
internal sealed class McpSideEffectSpyHarness : IDisposable
{
    internal const string PayInvoiceToolName = "Billing.PayInvoiceCommand.Execute";
    internal const string RestrictedToolName = "Billing.RestrictedCommand.Execute";
    internal const string CatalogToolName = "Catalog.LabelProductCommand.Execute";
    internal const string InvoiceProjectionUri = "frontcomposer://Billing/projections/InvoiceProjection";
    internal const string TenantA = "tenant-a";
    internal const string TenantB = "tenant-b";
    internal const string AgentA = "agent-a";
    internal const string AgentB = "agent-b";

    private readonly ServiceProvider _rootProvider;
    private readonly IServiceScope _scope;

    /// <summary>
    /// Initializes a new multi-seam side-effect spy harness with full MCP DI wiring.
    /// </summary>
    /// <param name="commandServerFingerprint">Optional schema fingerprint stamped on command descriptors.</param>
    /// <param name="resourceServerFingerprint">Optional schema fingerprint stamped on the projection resource descriptor.</param>
    /// <param name="tenantToolVisibility">Optional custom tenant tool gate predicate; defaults to Billing=tenant-a, Catalog=tenant-b.</param>
    /// <param name="resourceVisibility">Optional custom resource visibility predicate; defaults to tenant-a allowed.</param>
    /// <param name="configureOptions">Optional callback to adjust <see cref="FrontComposerMcpOptions"/>.</param>
    internal McpSideEffectSpyHarness(
        SchemaFingerprint? commandServerFingerprint = null,
        SchemaFingerprint? resourceServerFingerprint = null,
        Func<McpCommandDescriptor, FrontComposerMcpAgentContext, CancellationToken, ValueTask<bool>>? tenantToolVisibility = null,
        Func<int, McpResourceDescriptor, FrontComposerMcpAgentContext, CancellationToken, ValueTask<bool>>? resourceVisibility = null,
        Action<FrontComposerMcpOptions>? configureOptions = null)
    {
        CommandService = new SpyCommandService();
        QueryService = new SpyQueryService();
        LifecycleStateService = new SpyLifecycleStateService();
        CommandLifecycleTracker = new SpyCommandLifecycleTracker();
        LifecycleBridgeRegistry = new SpyLifecycleBridgeRegistry();
        ProjectionChangeNotifier = new SpyProjectionChangeNotifier();
        ProjectionSubscription = new SpyProjectionSubscription();
        ProjectionRenderer = new SpyProjectionRenderer();
        TokenRelayAuthenticationService = new SpyTokenRelayAuthenticationService();
        AuthRedirector = new SpyAuthRedirector();
        HttpClientFactory = new SpyHttpClientFactory();
        StorageService = new SpyStorageService();
        UlidFactory = new SpyUlidFactory();
        AgentContextAccessor = new SpyAgentContextAccessor();
        CommandPolicyGate = new SpyCommandPolicyGate();
        DescriptorEpochProvider = new SpyDescriptorEpochProvider();
        SchemaBaselineProvider = new SpySchemaBaselineProvider();

        TenantToolGate = new DelegateMcpTenantToolGate(
            tenantToolVisibility ?? DefaultTenantToolVisibility);
        ResourceVisibilityGate = new DelegateMcpResourceVisibilityGate(
            resourceVisibility ?? DefaultResourceVisibility);

        ServiceCollection services = [];
        _ = services.AddLogging();

        // Register all side-effect seam spies before AddFrontComposerMcp so TryAdd* calls preserve them.
        _ = services.AddSingleton<ICommandService>(CommandService);
        _ = services.AddSingleton<ICommandServiceWithLifecycle>(CommandService);
        _ = services.AddSingleton<ICommandServiceWithLifecycleObservations>(CommandService);
        _ = services.AddSingleton<IQueryService>(QueryService);
        _ = services.AddSingleton<ILifecycleStateService>(LifecycleStateService);
        _ = services.AddSingleton<ICommandLifecycleTracker>(CommandLifecycleTracker);
        _ = services.AddSingleton<ILifecycleBridgeRegistry>(LifecycleBridgeRegistry);
        _ = services.AddSingleton<IProjectionChangeNotifier>(ProjectionChangeNotifier);
        _ = services.AddSingleton<IProjectionChangeNotifierWithTenant>(ProjectionChangeNotifier);
        _ = services.AddSingleton<IProjectionChangeDetailNotifier>(ProjectionChangeNotifier);
        _ = services.AddSingleton<IProjectionSubscription>(ProjectionSubscription);
        _ = services.AddSingleton<IProjectionScopedSubscription>(ProjectionSubscription);
        _ = services.AddSingleton<IFrontComposerMcpProjectionRenderer>(ProjectionRenderer);
        _ = services.AddSingleton<IAuthenticationService>(TokenRelayAuthenticationService);
        _ = services.AddSingleton<IAuthRedirector>(AuthRedirector);
        _ = services.AddSingleton<IHttpClientFactory>(HttpClientFactory);
        _ = services.AddSingleton<IStorageService>(StorageService);
        _ = services.AddSingleton<IUlidFactory>(UlidFactory);

        // Register MCP admission/context/schema/epoch collaborators.
        _ = services.AddSingleton<IFrontComposerMcpTenantToolGate>(TenantToolGate);
        _ = services.AddSingleton<IFrontComposerMcpResourceVisibilityGate>(ResourceVisibilityGate);
        _ = services.AddSingleton<IFrontComposerMcpCommandPolicyGate>(CommandPolicyGate);
        _ = services.AddSingleton<IFrontComposerMcpAgentContextAccessor>(AgentContextAccessor);
        _ = services.AddSingleton<IFrontComposerMcpDescriptorEpochProvider>(DescriptorEpochProvider);
        _ = services.AddSingleton<ISchemaBaselineProvider>(SchemaBaselineProvider);

        _ = services.AddFrontComposerMcp(options =>
        {
            options.Manifests.Add(BuildCommandManifest(commandServerFingerprint));
            options.Manifests.Add(BuildResourceManifest(resourceServerFingerprint));
            configureOptions?.Invoke(options);
        });

        _rootProvider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
        });
        _scope = _rootProvider.CreateScope();
        AgentContextAccessor.RequestServices = _scope.ServiceProvider;
    }

    /// <summary>Gets the EventStore / command dispatch seam spy.</summary>
    internal SpyCommandService CommandService { get; }

    /// <summary>Gets the query service seam spy.</summary>
    internal SpyQueryService QueryService { get; }

    /// <summary>Gets the lifecycle state service seam spy.</summary>
    internal SpyLifecycleStateService LifecycleStateService { get; }

    /// <summary>Gets the companion command lifecycle tracker seam spy.</summary>
    internal SpyCommandLifecycleTracker CommandLifecycleTracker { get; }

    /// <summary>Gets the lifecycle bridge registry seam spy.</summary>
    internal SpyLifecycleBridgeRegistry LifecycleBridgeRegistry { get; }

    /// <summary>Gets the SignalR projection change notifier seam spy.</summary>
    internal SpyProjectionChangeNotifier ProjectionChangeNotifier { get; }

    /// <summary>Gets the SignalR projection subscription seam spy.</summary>
    internal SpyProjectionSubscription ProjectionSubscription { get; }

    /// <summary>Gets the projection renderer seam spy.</summary>
    internal SpyProjectionRenderer ProjectionRenderer { get; }

    /// <summary>Gets the ASP.NET Core token-relay and authentication service seam spy.</summary>
    internal SpyTokenRelayAuthenticationService TokenRelayAuthenticationService { get; }

    /// <summary>Gets the auth redirector seam spy.</summary>
    internal SpyAuthRedirector AuthRedirector { get; }

    /// <summary>Gets the outbound HTTP client factory seam spy.</summary>
    internal SpyHttpClientFactory HttpClientFactory { get; }

    /// <summary>Gets the persistent storage service seam spy.</summary>
    internal SpyStorageService StorageService { get; }

    /// <summary>Gets the ULID identity allocation seam spy.</summary>
    internal SpyUlidFactory UlidFactory { get; }

    /// <summary>Gets the configurable agent context accessor.</summary>
    internal SpyAgentContextAccessor AgentContextAccessor { get; }

    /// <summary>Gets the tenant tool admission gate.</summary>
    internal DelegateMcpTenantToolGate TenantToolGate { get; }

    /// <summary>Gets the resource visibility gate.</summary>
    internal DelegateMcpResourceVisibilityGate ResourceVisibilityGate { get; }

    /// <summary>Gets the configurable command policy gate.</summary>
    internal SpyCommandPolicyGate CommandPolicyGate { get; }

    /// <summary>Gets the configurable descriptor epoch provider.</summary>
    internal SpyDescriptorEpochProvider DescriptorEpochProvider { get; }

    /// <summary>Gets the configurable schema baseline provider.</summary>
    internal SpySchemaBaselineProvider SchemaBaselineProvider { get; }

    /// <summary>Gets the scoped service provider for the active test request scope.</summary>
    internal IServiceProvider Services => _scope.ServiceProvider;

    /// <summary>Gets the DI-resolved <see cref="FrontComposerMcpCommandInvoker"/>.</summary>
    internal FrontComposerMcpCommandInvoker CommandInvoker
        => _scope.ServiceProvider.GetRequiredService<FrontComposerMcpCommandInvoker>();

    /// <summary>Gets the DI-resolved <see cref="FrontComposerMcpProjectionReader"/>.</summary>
    internal FrontComposerMcpProjectionReader ProjectionReader
        => _scope.ServiceProvider.GetRequiredService<FrontComposerMcpProjectionReader>();

    /// <summary>Gets the DI-resolved <see cref="FrontComposerMcpLifecycleTracker"/>.</summary>
    internal FrontComposerMcpLifecycleTracker LifecycleTracker
        => _scope.ServiceProvider.GetRequiredService<FrontComposerMcpLifecycleTracker>();

    /// <summary>Gets the DI-resolved <see cref="FrontComposerMcpLifecycleStore"/>.</summary>
    internal FrontComposerMcpLifecycleStore LifecycleStore
        => _scope.ServiceProvider.GetRequiredService<FrontComposerMcpLifecycleStore>();

    /// <summary>Resets all side-effect spy counters without discarding seeded lifecycle entries.</summary>
    internal void ResetCounters()
    {
        CommandService.Reset();
        QueryService.Reset();
        LifecycleStateService.ResetCounters();
        CommandLifecycleTracker.Reset();
        LifecycleBridgeRegistry.Reset();
        ProjectionChangeNotifier.Reset();
        ProjectionSubscription.Reset();
        ProjectionRenderer.Reset();
        TokenRelayAuthenticationService.Reset();
        AuthRedirector.Reset();
        HttpClientFactory.Reset();
        StorageService.Reset();
        UlidFactory.ResetCounter();
    }

    /// <summary>
    /// Asserts that every monitored side-effect seam recorded zero invocations.
    /// </summary>
    /// <param name="includeUlidAllocations">
    /// Whether to also assert zero <see cref="IUlidFactory"/> allocations (true for all rejections
    /// prior to post-construction DataAnnotations validation; false when testing DN17 post-injection
    /// contract validation rejections).
    /// </param>
    internal void AssertZeroSideEffects(bool includeUlidAllocations = true)
    {
        CommandService.DispatchCount.ShouldBe(0, "Rejected MCP call must not dispatch to EventStore/ICommandService.");
        QueryService.QueryCount.ShouldBe(0, "Rejected MCP call must not execute IQueryService.");
        LifecycleStateService.TotalCallCount.ShouldBe(0, "Rejected MCP call must not touch ILifecycleStateService.");
        CommandLifecycleTracker.TotalCallCount.ShouldBe(0, "Rejected MCP call must not touch ICommandLifecycleTracker.");
        LifecycleBridgeRegistry.EnsureCount.ShouldBe(0, "Rejected MCP call must not activate ILifecycleBridgeRegistry.");
        ProjectionChangeNotifier.TotalCallCount.ShouldBe(0, "Rejected MCP call must not invoke SignalR projection notifiers.");
        ProjectionSubscription.TotalCallCount.ShouldBe(0, "Rejected MCP call must not mutate SignalR projection subscriptions.");
        ProjectionRenderer.RenderCount.ShouldBe(0, "Rejected MCP call must not render projection documents.");
        TokenRelayAuthenticationService.TotalCallCount.ShouldBe(0, "Rejected MCP call must not invoke token-relay authentication.");
        AuthRedirector.RedirectCount.ShouldBe(0, "Rejected MCP call must not trigger IAuthRedirector.");
        HttpClientFactory.TotalCallCount.ShouldBe(0, "Rejected MCP call must not create outbound HTTP clients or send HTTP traffic.");
        StorageService.TotalCallCount.ShouldBe(0, "Rejected MCP call must not read or write IStorageService.");

        if (includeUlidAllocations)
        {
            UlidFactory.AllocationCount.ShouldBe(0, "Rejected MCP call must not allocate server-side ULIDs.");
        }
    }

    /// <summary>Creates a deterministic SHA-256 canonical JSON schema fingerprint for tests.</summary>
    /// <param name="tag">Distinct seed tag padded into a 64-character lowercase hex digest.</param>
    /// <returns>A valid <see cref="SchemaFingerprint"/>.</returns>
    internal static SchemaFingerprint CreateFingerprint(string tag)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tag);
        char[] hex = new char[64];
        for (int i = 0; i < hex.Length; i++)
        {
            int nibble = (tag[i % tag.Length] + (i * 7)) & 0x0F;
            hex[i] = nibble < 10 ? (char)('0' + nibble) : (char)('a' + (nibble - 10));
        }

        return new SchemaFingerprint(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string(hex));
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _scope.Dispose();
        _rootProvider.Dispose();
    }

    private static ValueTask<bool> DefaultTenantToolVisibility(
        McpCommandDescriptor descriptor,
        FrontComposerMcpAgentContext context,
        CancellationToken cancellationToken)
        => ValueTask.FromResult(descriptor.BoundedContext switch
        {
            "Billing" => string.Equals(context.TenantId, TenantA, StringComparison.Ordinal),
            "Catalog" => string.Equals(context.TenantId, TenantB, StringComparison.Ordinal),
            _ => false,
        });

    private static ValueTask<bool> DefaultResourceVisibility(
        int invocationNumber,
        McpResourceDescriptor descriptor,
        FrontComposerMcpAgentContext context,
        CancellationToken cancellationToken)
        => ValueTask.FromResult(string.Equals(context.TenantId, TenantA, StringComparison.Ordinal));

    private static McpManifest BuildCommandManifest(SchemaFingerprint? commandServerFingerprint)
        => new(
            "frontcomposer.mcp.v1",
            [
                new McpCommandDescriptor(
                    PayInvoiceToolName,
                    typeof(SpyPayInvoiceCommand).FullName!,
                    "Billing",
                    "Pay invoice",
                    "Pays an invoice.",
                    null,
                    [
                        new McpParameterDescriptor("Amount", "Int32", "integer", true, false, "Amount", null, [], false),
                        new McpParameterDescriptor("Memo", "String", "string", false, true, "Memo", null, [], false),
                    ],
                    ["TenantId", "UserId", "MessageId", "CommandId", "CorrelationId"],
                    Fingerprint: commandServerFingerprint),
                new McpCommandDescriptor(
                    RestrictedToolName,
                    typeof(SpyRestrictedCommand).FullName!,
                    "Billing",
                    "Restricted billing command",
                    "Requires explicit authorization policy.",
                    "RestrictedPolicy",
                    [
                        new McpParameterDescriptor("Amount", "Int32", "integer", true, false, "Amount", null, [], false),
                    ],
                    ["TenantId", "UserId", "MessageId", "CorrelationId"],
                    Fingerprint: commandServerFingerprint),
                new McpCommandDescriptor(
                    CatalogToolName,
                    typeof(SpyCatalogCommand).FullName!,
                    "Catalog",
                    "Label catalog product",
                    "Labels a product in tenant-b catalog.",
                    null,
                    [
                        new McpParameterDescriptor("Label", "String", "string", true, false, "Label", null, [], false),
                    ],
                    ["TenantId", "UserId", "MessageId", "CorrelationId"],
                    Fingerprint: commandServerFingerprint),
            ],
            []);

    private static McpManifest BuildResourceManifest(SchemaFingerprint? resourceServerFingerprint)
        => new(
            "frontcomposer.mcp.v1",
            [],
            [
                new McpResourceDescriptor(
                    InvoiceProjectionUri,
                    "InvoiceProjection",
                    typeof(SpyInvoiceProjection).FullName!,
                    "Billing",
                    "Invoices",
                    "Billing invoice projection.",
                    [
                        new McpParameterDescriptor("Number", "String", "string", true, false, "Number", null, [], false),
                        new McpParameterDescriptor("Amount", "Int32", "integer", true, false, "Amount", null, [], false),
                    ],
                    RenderStrategy: McpProjectionRenderStrategy.Default,
                    Fingerprint: resourceServerFingerprint),
            ]);
}
