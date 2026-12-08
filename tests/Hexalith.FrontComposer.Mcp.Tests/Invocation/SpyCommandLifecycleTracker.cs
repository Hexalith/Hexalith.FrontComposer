using Hexalith.FrontComposer.Contracts.Lifecycle;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Companion lifecycle tracker spy covering <see cref="ICommandLifecycleTracker"/>.
/// </summary>
internal sealed class SpyCommandLifecycleTracker : ICommandLifecycleTracker
{
    private int _getActiveCount;
    private int _getStateCount;
    private int _transitionCount;

    /// <summary>Gets the number of <see cref="GetActiveCommandIds"/> calls observed.</summary>
    internal int GetActiveCommandIdsCount => Volatile.Read(ref _getActiveCount);

    /// <summary>Gets the number of <see cref="GetState"/> calls observed.</summary>
    internal int GetStateCount => Volatile.Read(ref _getStateCount);

    /// <summary>Gets the number of <see cref="Transition"/> calls observed.</summary>
    internal int TransitionCount => Volatile.Read(ref _transitionCount);

    /// <summary>Gets the total number of calls observed across all tracker methods.</summary>
    internal int TotalCallCount => GetActiveCommandIdsCount + GetStateCount + TransitionCount;

    /// <summary>Resets all invocation counters.</summary>
    internal void Reset()
    {
        Interlocked.Exchange(ref _getActiveCount, 0);
        Interlocked.Exchange(ref _getStateCount, 0);
        Interlocked.Exchange(ref _transitionCount, 0);
    }

    /// <inheritdoc />
    public IReadOnlyList<string> GetActiveCommandIds()
    {
        _ = Interlocked.Increment(ref _getActiveCount);
        return [];
    }

    /// <inheritdoc />
    public CommandLifecycleState GetState(string commandId)
    {
        _ = Interlocked.Increment(ref _getStateCount);
        return CommandLifecycleState.Idle;
    }

    /// <inheritdoc />
    public void Transition(string commandId, CommandLifecycleState newState)
        => _ = Interlocked.Increment(ref _transitionCount);
}
