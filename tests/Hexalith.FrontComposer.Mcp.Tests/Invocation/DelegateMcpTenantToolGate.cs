using Hexalith.FrontComposer.Contracts.Mcp;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Test <see cref="IFrontComposerMcpTenantToolGate"/> backed by a caller-supplied delegate
/// that records invocations without NSubstitute proxy overhead on <see cref="ValueTask{TResult}"/>.
/// </summary>
/// <param name="handler">The delegate invoked for each visibility evaluation.</param>
internal sealed class DelegateMcpTenantToolGate(
    Func<McpCommandDescriptor, FrontComposerMcpAgentContext, CancellationToken, ValueTask<bool>> handler)
    : IFrontComposerMcpTenantToolGate
{
    private int _invocationCount;

    /// <summary>Gets the number of times <see cref="IsVisibleAsync"/> was invoked.</summary>
    internal int InvocationCount => Volatile.Read(ref _invocationCount);

    /// <inheritdoc />
    public ValueTask<bool> IsVisibleAsync(
        McpCommandDescriptor descriptor,
        FrontComposerMcpAgentContext context,
        CancellationToken cancellationToken)
    {
        _ = Interlocked.Increment(ref _invocationCount);
        return handler(descriptor, context, cancellationToken);
    }
}
