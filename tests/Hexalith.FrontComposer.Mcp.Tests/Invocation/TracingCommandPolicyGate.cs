namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Instrumented <see cref="IFrontComposerMcpCommandPolicyGate"/> that records the exact ordered
/// trace of policy evaluations and supports optional policy allowance or fault injection.
/// </summary>
internal sealed class TracingCommandPolicyGate : IFrontComposerMcpCommandPolicyGate
{
    private readonly List<string> _trace = [];

    /// <summary>Gets or sets a value indicating whether non-faulting policies are allowed.</summary>
    internal bool AllowAll { get; set; }

    /// <summary>Gets or sets an optional policy name whose evaluation throws an exception.</summary>
    internal string? ThrowingPolicyName { get; set; }

    /// <summary>Returns an immutable snapshot of all recorded policy evaluations in call order.</summary>
    /// <returns>Ordered policy evaluation trace entries.</returns>
    internal IReadOnlyList<string> SnapshotTrace() => [.. _trace];

    /// <summary>Clears the recorded evaluation trace.</summary>
    internal void ResetTrace() => _trace.Clear();

    /// <inheritdoc />
    public ValueTask<bool> EvaluateAsync(
        string policyName,
        FrontComposerMcpAgentContext context,
        CancellationToken cancellationToken)
    {
        if (ThrowingPolicyName is not null
            && string.Equals(policyName, ThrowingPolicyName, StringComparison.Ordinal))
        {
            _trace.Add($"{policyName}|throw");
            throw new InvalidOperationException($"Simulated policy gate fault for {policyName} ({context.TenantId}).");
        }

        bool allowed = AllowAll;
        _trace.Add($"{policyName}|{(allowed ? "allow" : "deny")}");
        return ValueTask.FromResult(allowed);
    }
}
