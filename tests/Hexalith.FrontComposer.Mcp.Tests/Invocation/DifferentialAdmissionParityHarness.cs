using System.Text.Json;
using System.Text.Json.Nodes;

using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Contracts.Schema;
using Hexalith.FrontComposer.Mcp.Extensions;
using Hexalith.FrontComposer.Mcp.Invocation;
using Hexalith.FrontComposer.Mcp.Schema;
using Hexalith.FrontComposer.Mcp.Tests.Logging;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using ModelContextProtocol.Protocol;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Deterministic differential admission safety parity harness (DW-1323) that wires the real
/// <see cref="FrontComposerMcpServiceCollectionExtensions.AddFrontComposerMcp"/> pipeline with
/// instrumented gate, accessor, schema, command-validator, ULID, dispatch, lifecycle, and logging
/// spies so denied/hidden/unknown/near-miss buckets can be proved indistinguishable without
/// wall-clock timing flakiness.
/// </summary>
internal sealed class DifferentialAdmissionParityHarness : IDisposable
{
    internal const string TenantA = "tenant-a";
    internal const string TenantB = "tenant-b";
    internal const string AgentA = "agent-a";
    internal const string RestrictedPolicy = "RestrictedPolicy";
    internal const string FaultingPolicy = "FaultingPolicy";
    internal const string FaultingContext = "FaultingContext";

    internal const string VisiblePayInvoiceTool = "Billing.PayInvoiceCommand.Execute";
    internal const string VisibleOverflowTool = "Visible.OrderAction009.Execute";
    internal const string VisibleFarOverflowTool = "Zeta.OverflowAction.Execute";
    internal const string PolicyHiddenFarTool = "Restricted.SecretAction007.Execute";
    internal const string CrossTenantFarTool = "ForeignTenant.PartnerAction007.Execute";
    internal const string ContextSensitiveFarTool = "Billing.tenant-a.SecretMarkerCommand.Execute";
    internal const string PolicyHiddenNearVisibleTool = "Billing.PayInvoiceCommandAdmin.Execute";
    internal const string CrossTenantNearVisibleTool = "Billing.PayInvoiceCommandPeer.Execute";
    internal const string ContextSensitiveNearVisibleTool = "Billing.PayInvoiceCommandLocal.Execute";
    internal const string FaultingTenantTool = "Faulting.TenantFaultCommand.Execute";
    internal const string FaultingPolicyTool = "Billing.PolicyFaultCommand.Execute";

    private static readonly HashSet<string> AllowedDurationBuckets = new(StringComparer.Ordinal)
    {
        "lt_10ms",
        "10_to_99ms",
        "100_to_999ms",
        "gte_1000ms",
    };

    private readonly ServiceProvider _rootProvider;
    private readonly IServiceScope _scope;

    /// <summary>
    /// Initializes a new differential admission parity harness with full MCP DI wiring and spies.
    /// </summary>
    /// <param name="includeFaultingDescriptors">Whether to include descriptors targeting faulting tenant/policy gates.</param>
    /// <param name="configureOptions">Optional callback to customize <see cref="FrontComposerMcpOptions"/>.</param>
    internal DifferentialAdmissionParityHarness(
        bool includeFaultingDescriptors = false,
        Action<FrontComposerMcpOptions>? configureOptions = null)
    {
        CommandService = new SpyCommandService();
        LifecycleStateService = new SpyLifecycleStateService();
        UlidFactory = new SpyUlidFactory();
        AgentContextAccessor = new InstrumentedAgentContextAccessor
        {
            TenantId = TenantA,
            UserId = AgentA,
        };
        TenantToolGate = new TracingTenantToolGate(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Billing"] = TenantA,
            ["Visible"] = TenantA,
            ["Catalog"] = TenantB,
            ["ForeignTenant"] = TenantB,
        });
        CommandPolicyGate = new TracingCommandPolicyGate
        {
            AllowAll = false,
        };
        SchemaBaselineProvider = new CountingSchemaBaselineProvider();
        AdmissionLogger = new CapturingLogger<FrontComposerMcpToolAdmissionService>();
        InvokerLogger = new CapturingLogger<FrontComposerMcpCommandInvoker>();
        SchemaGateLogger = new CapturingLogger<SchemaNegotiationRuntimeGate>();

        ServiceCollection services = [];
        _ = services.AddLogging();
        _ = services.AddSingleton<ICommandService>(CommandService);
        _ = services.AddSingleton<ICommandServiceWithLifecycle>(CommandService);
        _ = services.AddSingleton<ICommandServiceWithLifecycleObservations>(CommandService);
        _ = services.AddSingleton<ILifecycleStateService>(LifecycleStateService);
        _ = services.AddSingleton<IUlidFactory>(UlidFactory);
        _ = services.AddSingleton<IFrontComposerMcpAgentContextAccessor>(AgentContextAccessor);
        _ = services.AddSingleton<IFrontComposerMcpTenantToolGate>(TenantToolGate);
        _ = services.AddSingleton<IFrontComposerMcpCommandPolicyGate>(CommandPolicyGate);
        _ = services.AddSingleton<IFrontComposerMcpResourceVisibilityGate, AllowAllResourceVisibilityGate>();
        _ = services.AddSingleton<ISchemaBaselineProvider>(SchemaBaselineProvider);
        _ = services.AddSingleton<ILogger<FrontComposerMcpToolAdmissionService>>(AdmissionLogger);
        _ = services.AddSingleton<ILogger<FrontComposerMcpCommandInvoker>>(InvokerLogger);
        _ = services.AddSingleton<ILogger<SchemaNegotiationRuntimeGate>>(SchemaGateLogger);

        SchemaFingerprint serverFingerprint = McpSideEffectSpyHarness.CreateFingerprint("server-differential-v1");
        _ = services.AddFrontComposerMcp(options =>
        {
            options.Manifests.Add(BuildDifferentialManifest(serverFingerprint, includeFaultingDescriptors));
            configureOptions?.Invoke(options);
        });

        _rootProvider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
        });
        _scope = _rootProvider.CreateScope();
        AgentContextAccessor.RequestServices = _scope.ServiceProvider;
    }

    /// <summary>Gets the command dispatch seam spy.</summary>
    internal SpyCommandService CommandService { get; }

    /// <summary>Gets the lifecycle state seam spy.</summary>
    internal SpyLifecycleStateService LifecycleStateService { get; }

    /// <summary>Gets the ULID allocation seam spy.</summary>
    internal SpyUlidFactory UlidFactory { get; }

    /// <summary>Gets the instrumented agent context accessor.</summary>
    internal InstrumentedAgentContextAccessor AgentContextAccessor { get; }

    /// <summary>Gets the tracing tenant tool gate.</summary>
    internal TracingTenantToolGate TenantToolGate { get; }

    /// <summary>Gets the tracing command policy gate.</summary>
    internal TracingCommandPolicyGate CommandPolicyGate { get; }

    /// <summary>Gets the counting schema baseline provider.</summary>
    internal CountingSchemaBaselineProvider SchemaBaselineProvider { get; }

    /// <summary>Gets the captured logs from <see cref="FrontComposerMcpToolAdmissionService"/>.</summary>
    internal CapturingLogger<FrontComposerMcpToolAdmissionService> AdmissionLogger { get; }

    /// <summary>Gets the captured logs from <see cref="FrontComposerMcpCommandInvoker"/>.</summary>
    internal CapturingLogger<FrontComposerMcpCommandInvoker> InvokerLogger { get; }

    /// <summary>Gets the captured logs from <see cref="SchemaNegotiationRuntimeGate"/>.</summary>
    internal CapturingLogger<SchemaNegotiationRuntimeGate> SchemaGateLogger { get; }

    /// <summary>Gets the DI-resolved <see cref="FrontComposerMcpToolAdmissionService"/>.</summary>
    internal FrontComposerMcpToolAdmissionService AdmissionService
        => _scope.ServiceProvider.GetRequiredService<FrontComposerMcpToolAdmissionService>();

    /// <summary>Gets the DI-resolved <see cref="FrontComposerMcpCommandInvoker"/>.</summary>
    internal FrontComposerMcpCommandInvoker CommandInvoker
        => _scope.ServiceProvider.GetRequiredService<FrontComposerMcpCommandInvoker>();

    /// <summary>
    /// Resets all counters, gate traces, and captured log entries before executing a fresh probe.
    /// </summary>
    internal void ResetAllObservations()
    {
        CommandService.Reset();
        LifecycleStateService.ResetCounters();
        UlidFactory.ResetCounter();
        AgentContextAccessor.ResetCounters();
        TenantToolGate.ResetTrace();
        CommandPolicyGate.ResetTrace();
        SchemaBaselineProvider.ResetCount();
        AdmissionLogger.Entries.Clear();
        InvokerLogger.Entries.Clear();
        SchemaGateLogger.Entries.Clear();
    }

    /// <summary>
    /// Executes a command invocation through <see cref="FrontComposerMcpCommandInvoker"/> and
    /// captures every response byte, protocol wire byte, gate trace, work counter, and log signal.
    /// </summary>
    /// <param name="probeLabel">Label describing the bucket under test.</param>
    /// <param name="toolName">Tool name submitted to the command invoker.</param>
    /// <param name="arguments">Optional parsed arguments dictionary.</param>
    /// <param name="rawParameters">Optional raw JSON-RPC <c>params</c> node.</param>
    /// <param name="cancellationToken">Cancellation token for the invocation.</param>
    /// <returns>An immutable <see cref="DifferentialAdmissionObservation"/> snapshot.</returns>
    internal async Task<DifferentialAdmissionObservation> InvokeObservedAsync(
        string probeLabel,
        string toolName,
        IReadOnlyDictionary<string, JsonElement>? arguments = null,
        JsonNode? rawParameters = null,
        CancellationToken cancellationToken = default)
    {
        ResetAllObservations();
        DifferentialProbeCounters probeCounters = new();

        FrontComposerMcpResult result;
        using (DifferentialProbeCommand.BeginScope(probeCounters))
        {
            result = await CommandInvoker
                .InvokeAsync(toolName, arguments, rawParameters, cancellationToken)
                .ConfigureAwait(false);
        }

        byte[] structuredBytes = result.StructuredContent is null
            ? []
            : JsonSerializer.SerializeToUtf8Bytes(result.StructuredContent);
        CallToolResult protocolResult = FrontComposerMcpProtocolMapper.ToCallToolResult(result);
        byte[] protocolBytes = JsonSerializer.SerializeToUtf8Bytes(protocolResult);
        string[] topLevelKeys = result.StructuredContent is null
            ? []
            : [.. result.StructuredContent.Select(kvp => kvp.Key).Order(StringComparer.Ordinal)];

        IReadOnlyList<string> admissionSignatures = BuildLogSignatures(AdmissionLogger.Entries);
        IReadOnlyList<string> invokerSignatures = BuildLogSignatures(InvokerLogger.Entries);
        IReadOnlyList<string> schemaGateSignatures = BuildLogSignatures(SchemaGateLogger.Entries);
        IReadOnlyList<string> allMessages = [
            .. AdmissionLogger.Entries.Select(static e => e.Message),
            .. InvokerLogger.Entries.Select(static e => e.Message),
            .. SchemaGateLogger.Entries.Select(static e => e.Message),
        ];

        return new DifferentialAdmissionObservation(
            ProbeLabel: probeLabel,
            Result: result,
            StructuredContentBytes: structuredBytes,
            ProtocolCallToolResultBytes: protocolBytes,
            TopLevelKeys: topLevelKeys,
            ContextGetCount: AgentContextAccessor.GetContextCount,
            ClientFingerprintHintReadCount: AgentContextAccessor.ClientFingerprintHintReadCount,
            TenantGateTrace: TenantToolGate.SnapshotTrace(),
            PolicyGateTrace: CommandPolicyGate.SnapshotTrace(),
            SchemaBaselineResolveCount: SchemaBaselineProvider.TryResolveCount,
            CommandConstructionCount: probeCounters.ConstructionCount,
            CommandValidationCount: probeCounters.ValidationCount,
            UlidAllocationCount: UlidFactory.AllocationCount,
            CommandDispatchCount: CommandService.DispatchCount,
            LifecycleStateCallCount: LifecycleStateService.TotalCallCount,
            AdmissionLogSignatures: admissionSignatures,
            InvokerLogSignatures: invokerSignatures,
            SchemaGateLogSignatures: schemaGateSignatures,
            AllFormattedLogMessages: allMessages);
    }

    /// <summary>
    /// Asserts that a denied/hidden/unknown probe triggered zero schema, command-construction,
    /// contract-validation, ULID-allocation, command-dispatch, or lifecycle-tracking work.
    /// </summary>
    /// <param name="observation">Observation captured for the denied probe.</param>
    internal static void AssertZeroDownstreamWork(DifferentialAdmissionObservation observation)
    {
        ArgumentNullException.ThrowIfNull(observation);
        string label = observation.ProbeLabel;

        observation.ContextGetCount.ShouldBe(1, $"[{label}] Denied admission must read agent context exactly once.");
        observation.ClientFingerprintHintReadCount.ShouldBe(0, $"[{label}] Denied admission must not inspect ClientFingerprintHint.");
        observation.SchemaBaselineResolveCount.ShouldBe(0, $"[{label}] Denied admission must not resolve schema baselines.");
        observation.CommandConstructionCount.ShouldBe(0, $"[{label}] Denied admission must not construct command instances.");
        observation.CommandValidationCount.ShouldBe(0, $"[{label}] Denied admission must not invoke command validators.");
        observation.UlidAllocationCount.ShouldBe(0, $"[{label}] Denied admission must not allocate ULIDs.");
        observation.CommandDispatchCount.ShouldBe(0, $"[{label}] Denied admission must not dispatch commands.");
        observation.LifecycleStateCallCount.ShouldBe(0, $"[{label}] Denied admission must not invoke lifecycle state tracking.");
        observation.SchemaGateLogSignatures.ShouldBeEmpty($"[{label}] Denied admission must not emit schema negotiation logs.");
    }

    /// <summary>
    /// Asserts byte-for-byte structural, protocol wire, operational work-count, ordered gate-trace,
    /// and sanitized telemetry parity between <paramref name="baseline"/> and <paramref name="candidate"/>.
    /// </summary>
    /// <param name="baseline">Reference observation (typically an absent/never-registered probe).</param>
    /// <param name="candidate">Candidate observation from a hidden/cross-tenant/policy-hidden/near-miss bucket.</param>
    internal static void AssertByteAndWorkParity(
        DifferentialAdmissionObservation baseline,
        DifferentialAdmissionObservation candidate)
    {
        ArgumentNullException.ThrowIfNull(baseline);
        ArgumentNullException.ThrowIfNull(candidate);

        string context = $"[{candidate.ProbeLabel} vs {baseline.ProbeLabel}]";

        candidate.Result.IsError.ShouldBe(baseline.Result.IsError, $"{context} IsError diverged.");
        candidate.Result.Category.ShouldBe(baseline.Result.Category, $"{context} Failure category diverged.");
        candidate.Result.Text.ShouldBe(baseline.Result.Text, $"{context} Text message diverged.");
        candidate.TopLevelKeys.ShouldBe(baseline.TopLevelKeys, $"{context} StructuredContent top-level keys diverged.");
        candidate.TopLevelKeys.ShouldNotContain("requestedToolName", $"{context} requestedToolName must never be emitted.");
        candidate.StructuredContentBytes.ShouldBe(baseline.StructuredContentBytes, $"{context} StructuredContent UTF-8 bytes diverged.");
        candidate.ProtocolCallToolResultBytes.ShouldBe(baseline.ProtocolCallToolResultBytes, $"{context} CallToolResult wire UTF-8 bytes diverged.");

        candidate.ContextGetCount.ShouldBe(baseline.ContextGetCount, $"{context} GetContext call count diverged.");
        candidate.ClientFingerprintHintReadCount.ShouldBe(baseline.ClientFingerprintHintReadCount, $"{context} ClientFingerprintHint read count diverged.");
        candidate.TenantGateTrace.ShouldBe(baseline.TenantGateTrace, $"{context} Ordered TenantToolGate evaluation trace diverged.");
        candidate.PolicyGateTrace.ShouldBe(baseline.PolicyGateTrace, $"{context} Ordered CommandPolicyGate evaluation trace diverged.");
        candidate.SchemaBaselineResolveCount.ShouldBe(baseline.SchemaBaselineResolveCount, $"{context} SchemaBaselineProvider call count diverged.");
        candidate.CommandConstructionCount.ShouldBe(baseline.CommandConstructionCount, $"{context} Command construction count diverged.");
        candidate.CommandValidationCount.ShouldBe(baseline.CommandValidationCount, $"{context} Command validation count diverged.");
        candidate.UlidAllocationCount.ShouldBe(baseline.UlidAllocationCount, $"{context} ULID allocation count diverged.");
        candidate.CommandDispatchCount.ShouldBe(baseline.CommandDispatchCount, $"{context} Command dispatch count diverged.");
        candidate.LifecycleStateCallCount.ShouldBe(baseline.LifecycleStateCallCount, $"{context} Lifecycle state call count diverged.");

        candidate.AdmissionLogSignatures.ShouldBe(baseline.AdmissionLogSignatures, $"{context} Admission log signatures diverged.");
        candidate.InvokerLogSignatures.ShouldBe(baseline.InvokerLogSignatures, $"{context} Invoker log signatures diverged.");
        candidate.SchemaGateLogSignatures.ShouldBe(baseline.SchemaGateLogSignatures, $"{context} Schema gate log signatures diverged.");
    }

    /// <summary>
    /// Asserts that neither the serialized response nor any formatted log message leaks hidden
    /// descriptors, policy names, tenant/user identifiers, or schema error markers.
    /// </summary>
    /// <param name="observation">Observation to inspect.</param>
    /// <param name="forbiddenSubstrings">Substrings that must not appear in response or logs.</param>
    internal static void AssertNoSensitiveLeakage(
        DifferentialAdmissionObservation observation,
        params string[] forbiddenSubstrings)
    {
        ArgumentNullException.ThrowIfNull(observation);
        string responseJson = observation.Result.StructuredContent?.ToJsonString() ?? string.Empty;
        string wireJson = System.Text.Encoding.UTF8.GetString(observation.ProtocolCallToolResultBytes);

        foreach (string forbidden in forbiddenSubstrings)
        {
            responseJson.ShouldNotContain(forbidden, Case.Insensitive, $"[{observation.ProbeLabel}] StructuredContent leaked '{forbidden}'.");
            wireJson.ShouldNotContain(forbidden, Case.Insensitive, $"[{observation.ProbeLabel}] CallToolResult wire JSON leaked '{forbidden}'.");
            foreach (string logMessage in observation.AllFormattedLogMessages)
            {
                logMessage.ShouldNotContain(forbidden, Case.Insensitive, $"[{observation.ProbeLabel}] Log message leaked '{forbidden}'.");
            }
        }
    }

    /// <summary>Parses a JSON object literal into a dictionary of <see cref="JsonElement"/> arguments.</summary>
    /// <param name="json">JSON object text.</param>
    /// <returns>Parsed arguments dictionary.</returns>
    internal static Dictionary<string, JsonElement> ParseArguments(string json)
        => JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json)!;

    /// <inheritdoc />
    public void Dispose()
    {
        _scope.Dispose();
        _rootProvider.Dispose();
    }

    private static List<string> BuildLogSignatures(List<CapturedLogEntry> entries)
    {
        List<string> signatures = new(entries.Count);
        foreach (CapturedLogEntry entry in entries)
        {
            List<string> parts = [];
            foreach (KeyValuePair<string, object?> kvp in entry.State.OrderBy(static pair => pair.Key, StringComparer.Ordinal))
            {
                if (string.Equals(kvp.Key, "{OriginalFormat}", StringComparison.Ordinal))
                {
                    continue;
                }

                // DurationBucket is a coarse wall-clock bucket on EventId 8319 (McpOperationCompleted).
                // Validate that it belongs to the closed bounded set, then exclude it from exact
                // cross-call equality so CPU contention on CI runners cannot cause spurious flakes.
                if (string.Equals(kvp.Key, "DurationBucket", StringComparison.Ordinal))
                {
                    string bucket = kvp.Value?.ToString() ?? string.Empty;
                    AllowedDurationBuckets.ShouldContain(bucket, $"Unexpected DurationBucket '{bucket}'.");
                    parts.Add("DurationBucket=<bounded>");
                    continue;
                }

                parts.Add($"{kvp.Key}={kvp.Value}");
            }

            signatures.Add($"{entry.Level}|{entry.EventId.Id}|{entry.EventId.Name}|{string.Join(';', parts)}");
        }

        return signatures;
    }

    private static McpManifest BuildDifferentialManifest(
        SchemaFingerprint serverFingerprint,
        bool includeFaultingDescriptors)
    {
        string commandTypeName = typeof(DifferentialProbeCommand).FullName!;
        List<McpCommandDescriptor> commands =
        [
            CreateAmountCommand(
                VisiblePayInvoiceTool,
                commandTypeName,
                "Billing",
                "Pay invoice",
                "Pays a customer invoice.",
                authorizationPolicyName: null,
                serverFingerprint),
            CreateAmountCommand(
                PolicyHiddenNearVisibleTool,
                commandTypeName,
                "Billing",
                "Pay invoice admin",
                "Policy-restricted invoice command close to visible tool.",
                authorizationPolicyName: RestrictedPolicy,
                serverFingerprint),
            CreateAmountCommand(
                CrossTenantNearVisibleTool,
                commandTypeName,
                "ForeignTenant",
                "Pay invoice peer",
                "Cross-tenant invoice command close to visible tool.",
                authorizationPolicyName: null,
                serverFingerprint),
            CreateAmountCommand(
                ContextSensitiveNearVisibleTool,
                commandTypeName,
                "Billing",
                "Pay invoice for tenant-a only",
                "Context-sensitive invoice command close to visible tool.",
                authorizationPolicyName: null,
                serverFingerprint),
            CreateAmountCommand(
                ContextSensitiveFarTool,
                commandTypeName,
                "Billing",
                "Internal tenant-a marker command",
                "Contains agent-a secret metadata.",
                authorizationPolicyName: null,
                serverFingerprint),
        ];

        for (int i = 0; i < 10; i++)
        {
            commands.Add(CreateAmountCommand(
                $"Visible.OrderAction{i:D3}.Execute",
                commandTypeName,
                "Visible",
                $"Visible order action {i:D3}",
                "Visible differential harness command.",
                authorizationPolicyName: null,
                serverFingerprint));

            commands.Add(CreateAmountCommand(
                $"Restricted.SecretAction{i:D3}.Execute",
                commandTypeName,
                "Visible",
                $"Restricted secret action {i:D3}",
                "Policy-hidden differential harness command.",
                authorizationPolicyName: RestrictedPolicy,
                serverFingerprint));

            commands.Add(CreateLabelCommand(
                $"ForeignTenant.PartnerAction{i:D3}.Execute",
                commandTypeName,
                "ForeignTenant",
                $"Foreign tenant partner action {i:D3}",
                "Cross-tenant differential harness command.",
                authorizationPolicyName: null,
                serverFingerprint));
        }

        commands.Add(CreateAmountCommand(
            VisibleFarOverflowTool,
            commandTypeName,
            "Visible",
            "Zeta overflow action",
            "Far-named visible tool truncated when MaxVisibleToolListItems is small.",
            authorizationPolicyName: null,
            serverFingerprint));

        if (includeFaultingDescriptors)
        {
            commands.Add(CreateAmountCommand(
                FaultingTenantTool,
                commandTypeName,
                FaultingContext,
                "Faulting tenant command",
                "Command whose tenant gate throws.",
                authorizationPolicyName: null,
                serverFingerprint));
            commands.Add(CreateAmountCommand(
                FaultingPolicyTool,
                commandTypeName,
                "Billing",
                "Faulting policy command",
                "Command whose policy gate throws.",
                authorizationPolicyName: FaultingPolicy,
                serverFingerprint));
        }

        return new McpManifest("frontcomposer.mcp.v1", commands, []);
    }

    private static McpCommandDescriptor CreateAmountCommand(
        string protocolName,
        string commandTypeName,
        string boundedContext,
        string title,
        string description,
        string? authorizationPolicyName,
        SchemaFingerprint serverFingerprint)
        => new(
            protocolName,
            commandTypeName,
            boundedContext,
            title,
            description,
            authorizationPolicyName,
            [new McpParameterDescriptor("Amount", "Int32", "integer", true, false, "Amount", null, [], false)],
            ["TenantId", "UserId", "MessageId", "CommandId", "CorrelationId"],
            Fingerprint: serverFingerprint);

    private static McpCommandDescriptor CreateLabelCommand(
        string protocolName,
        string commandTypeName,
        string boundedContext,
        string title,
        string description,
        string? authorizationPolicyName,
        SchemaFingerprint serverFingerprint)
        => new(
            protocolName,
            commandTypeName,
            boundedContext,
            title,
            description,
            authorizationPolicyName,
            [new McpParameterDescriptor("Label", "String", "string", true, false, "Label", null, [], false)],
            ["TenantId", "UserId", "MessageId", "CommandId", "CorrelationId"],
            Fingerprint: serverFingerprint);
}
