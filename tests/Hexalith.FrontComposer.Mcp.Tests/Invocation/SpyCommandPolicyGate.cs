namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Configurable <see cref="IFrontComposerMcpCommandPolicyGate"/> for multi-seam spy tests.
/// </summary>
internal sealed class SpyCommandPolicyGate : IFrontComposerMcpCommandPolicyGate
{
    private Func<string, FrontComposerMcpAgentContext, CancellationToken, ValueTask<bool>> _evaluator =
        (_, _, _) => ValueTask.FromResult(false);

    /// <summary>Gets or sets a simple allow/deny decision for policy evaluations.</summary>
    internal bool AllowAll
    {
        set => _evaluator = (_, _, _) => ValueTask.FromResult(value);
    }

    /// <summary>Configures a custom policy evaluation delegate.</summary>
    /// <param name="evaluator">Delegate evaluated for each policy-bearing command descriptor.</param>
    internal void SetEvaluator(Func<string, FrontComposerMcpAgentContext, CancellationToken, ValueTask<bool>> evaluator)
    {
        ArgumentNullException.ThrowIfNull(evaluator);
        _evaluator = evaluator;
    }

    /// <inheritdoc />
    public ValueTask<bool> EvaluateAsync(
        string policyName,
        FrontComposerMcpAgentContext context,
        CancellationToken cancellationToken)
        => _evaluator(policyName, context, cancellationToken);
}
