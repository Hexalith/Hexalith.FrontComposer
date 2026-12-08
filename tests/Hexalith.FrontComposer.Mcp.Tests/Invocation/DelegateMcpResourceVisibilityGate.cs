using Hexalith.FrontComposer.Contracts.Mcp;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Test <see cref="IFrontComposerMcpResourceVisibilityGate"/> backed by a caller-supplied delegate
/// that records invocations without NSubstitute proxy overhead on <see cref="ValueTask{TResult}"/>.
/// </summary>
/// <param name="handler">The delegate invoked for each visibility evaluation.</param>
internal sealed class DelegateMcpResourceVisibilityGate(
    Func<int, McpResourceDescriptor, FrontComposerMcpAgentContext, CancellationToken, ValueTask<bool>> handler)
    : IFrontComposerMcpResourceVisibilityGate
{
    private int _invocationCount;

    /// <summary>Gets the number of times <see cref="IsVisibleAsync"/> was invoked.</summary>
    internal int InvocationCount => Volatile.Read(ref _invocationCount);

    /// <inheritdoc />
    public ValueTask<bool> IsVisibleAsync(
        McpResourceDescriptor descriptor,
        FrontComposerMcpAgentContext context,
        CancellationToken cancellationToken)
    {
        int callNumber = Interlocked.Increment(ref _invocationCount);
        return handler(callNumber, descriptor, context, cancellationToken);
    }
}
