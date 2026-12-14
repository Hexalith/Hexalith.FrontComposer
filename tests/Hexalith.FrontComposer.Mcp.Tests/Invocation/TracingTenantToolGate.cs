using Hexalith.FrontComposer.Contracts.Mcp;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Instrumented <see cref="IFrontComposerMcpTenantToolGate"/> that records the exact ordered trace
/// of descriptor visibility evaluations and supports optional fault injection on a bounded context.
/// </summary>
/// <param name="boundedContextOwners">Map of bounded context names to owning tenant identifiers.</param>
internal sealed class TracingTenantToolGate(IReadOnlyDictionary<string, string> boundedContextOwners)
    : IFrontComposerMcpTenantToolGate
{
    private readonly List<string> _trace = [];

    /// <summary>Gets or sets an optional bounded context whose evaluation throws an exception.</summary>
    internal string? ThrowingBoundedContext { get; set; }

    /// <summary>Returns an immutable snapshot of all recorded gate evaluations in call order.</summary>
    /// <returns>Ordered evaluation trace entries.</returns>
    internal IReadOnlyList<string> SnapshotTrace() => [.. _trace];

    /// <summary>Clears the recorded evaluation trace.</summary>
    internal void ResetTrace() => _trace.Clear();

    /// <inheritdoc />
    public ValueTask<bool> IsVisibleAsync(
        McpCommandDescriptor descriptor,
        FrontComposerMcpAgentContext context,
        CancellationToken cancellationToken)
    {
        if (ThrowingBoundedContext is not null
            && string.Equals(descriptor.BoundedContext, ThrowingBoundedContext, StringComparison.Ordinal))
        {
            _trace.Add($"{descriptor.ProtocolName}|{descriptor.BoundedContext}|throw");
            throw new InvalidOperationException($"Simulated tenant gate fault for {descriptor.BoundedContext} ({context.TenantId}).");
        }

        bool allowed = boundedContextOwners.TryGetValue(descriptor.BoundedContext, out string? ownerTenant)
            && string.Equals(ownerTenant, context.TenantId, StringComparison.Ordinal);
        _trace.Add($"{descriptor.ProtocolName}|{descriptor.BoundedContext}|{(allowed ? "allow" : "deny")}");
        return ValueTask.FromResult(allowed);
    }
}
