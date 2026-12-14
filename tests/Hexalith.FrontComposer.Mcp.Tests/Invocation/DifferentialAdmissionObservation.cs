namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Deterministic snapshot of every response, protocol wire, operational work-count, gate-trace,
/// and sanitized telemetry signal observed during a single MCP command invocation probe.
/// </summary>
/// <param name="ProbeLabel">Human-readable label identifying the probe bucket.</param>
/// <param name="Result">The <see cref="FrontComposerMcpResult"/> returned by the invoker.</param>
/// <param name="StructuredContentBytes">Exact UTF-8 JSON bytes of <see cref="FrontComposerMcpResult.StructuredContent"/>.</param>
/// <param name="ProtocolCallToolResultBytes">Exact UTF-8 JSON bytes of the mapped MCP protocol <c>CallToolResult</c>.</param>
/// <param name="TopLevelKeys">Sorted top-level JSON property names present in <see cref="FrontComposerMcpResult.StructuredContent"/>.</param>
/// <param name="ContextGetCount">Number of <see cref="IFrontComposerMcpAgentContextAccessor.GetContext"/> calls.</param>
/// <param name="ClientFingerprintHintReadCount">Number of <see cref="IFrontComposerMcpAgentContextAccessor.ClientFingerprintHint"/> reads.</param>
/// <param name="TenantGateTrace">Ordered trace of <see cref="IFrontComposerMcpTenantToolGate.IsVisibleAsync"/> evaluations.</param>
/// <param name="PolicyGateTrace">Ordered trace of <see cref="IFrontComposerMcpCommandPolicyGate.EvaluateAsync"/> evaluations.</param>
/// <param name="SchemaBaselineResolveCount">Number of <see cref="Schema.ISchemaBaselineProvider.TryResolve"/> calls.</param>
/// <param name="CommandConstructionCount">Number of <see cref="DifferentialProbeCommand"/> instantiations.</param>
/// <param name="CommandValidationCount">Number of <see cref="System.ComponentModel.DataAnnotations.IValidatableObject.Validate"/> invocations.</param>
/// <param name="UlidAllocationCount">Number of <see cref="Contracts.Lifecycle.IUlidFactory.NewUlid"/> allocations.</param>
/// <param name="CommandDispatchCount">Number of <see cref="Contracts.Communication.ICommandService"/> dispatch calls.</param>
/// <param name="LifecycleStateCallCount">Number of <see cref="Contracts.Lifecycle.ILifecycleStateService"/> calls.</param>
/// <param name="AdmissionLogSignatures">Normalized signatures of logs emitted by <see cref="Mcp.Invocation.FrontComposerMcpToolAdmissionService"/>.</param>
/// <param name="InvokerLogSignatures">Normalized signatures of logs emitted by <see cref="Mcp.Invocation.FrontComposerMcpCommandInvoker"/>.</param>
/// <param name="SchemaGateLogSignatures">Normalized signatures of logs emitted by <see cref="Mcp.Schema.SchemaNegotiationRuntimeGate"/>.</param>
/// <param name="AllFormattedLogMessages">All formatted log messages emitted across the three loggers for leakage assertions.</param>
internal sealed record DifferentialAdmissionObservation(
    string ProbeLabel,
    FrontComposerMcpResult Result,
    byte[] StructuredContentBytes,
    byte[] ProtocolCallToolResultBytes,
    string[] TopLevelKeys,
    int ContextGetCount,
    int ClientFingerprintHintReadCount,
    IReadOnlyList<string> TenantGateTrace,
    IReadOnlyList<string> PolicyGateTrace,
    int SchemaBaselineResolveCount,
    int CommandConstructionCount,
    int CommandValidationCount,
    int UlidAllocationCount,
    int CommandDispatchCount,
    int LifecycleStateCallCount,
    IReadOnlyList<string> AdmissionLogSignatures,
    IReadOnlyList<string> InvokerLogSignatures,
    IReadOnlyList<string> SchemaGateLogSignatures,
    IReadOnlyList<string> AllFormattedLogMessages);
