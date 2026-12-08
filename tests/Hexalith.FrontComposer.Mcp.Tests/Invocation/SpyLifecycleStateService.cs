using System.Globalization;

using Hexalith.FrontComposer.Contracts.Lifecycle;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Lifecycle state service spy recording subscriptions, transitions, and reads while faithfully
/// delivering transitions to subscribers so positive-control command acknowledgements work end-to-end.
/// </summary>
internal sealed class SpyLifecycleStateService : ILifecycleStateService
{
    private static readonly DateTimeOffset FixedTimestampUtc = DateTimeOffset.Parse(
        "2026-12-08T12:00:00Z",
        CultureInfo.InvariantCulture);

    private readonly object _gate = new();
    private readonly Dictionary<string, List<Action<CommandLifecycleTransition>>> _subscribers = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CommandLifecycleState> _states = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string?> _messages = new(StringComparer.Ordinal);
    private int _subscribeCount;
    private int _transitionCount;
    private int _readCount;

    /// <summary>Gets the number of <see cref="Subscribe"/> calls observed.</summary>
    internal int SubscribeCount => Volatile.Read(ref _subscribeCount);

    /// <summary>Gets the number of <see cref="Transition(string, CommandLifecycleState, string?)"/> calls observed.</summary>
    internal int TransitionCount => Volatile.Read(ref _transitionCount);

    /// <summary>Gets the number of state/message/active-id read calls observed.</summary>
    internal int ReadCount => Volatile.Read(ref _readCount);

    /// <summary>Gets the total number of lifecycle service calls observed.</summary>
    internal int TotalCallCount => SubscribeCount + TransitionCount + ReadCount;

    /// <summary>Resets all invocation counters without clearing existing tracked correlation state.</summary>
    internal void ResetCounters()
    {
        Interlocked.Exchange(ref _subscribeCount, 0);
        Interlocked.Exchange(ref _transitionCount, 0);
        Interlocked.Exchange(ref _readCount, 0);
    }

    /// <inheritdoc />
    public IDisposable Subscribe(string correlationId, Action<CommandLifecycleTransition> onTransition)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(correlationId);
        ArgumentNullException.ThrowIfNull(onTransition);
        _ = Interlocked.Increment(ref _subscribeCount);

        lock (_gate)
        {
            if (!_subscribers.TryGetValue(correlationId, out List<Action<CommandLifecycleTransition>>? callbacks))
            {
                callbacks = [];
                _subscribers[correlationId] = callbacks;
            }

            callbacks.Add(onTransition);
        }

        return new SpyCallbackDisposable(() =>
        {
            lock (_gate)
            {
                if (_subscribers.TryGetValue(correlationId, out List<Action<CommandLifecycleTransition>>? callbacks))
                {
                    _ = callbacks.Remove(onTransition);
                }
            }
        });
    }

    /// <inheritdoc />
    public CommandLifecycleState GetState(string correlationId)
    {
        _ = Interlocked.Increment(ref _readCount);
        lock (_gate)
        {
            return _states.GetValueOrDefault(correlationId, CommandLifecycleState.Idle);
        }
    }

    /// <inheritdoc />
    public string? GetMessageId(string correlationId)
    {
        _ = Interlocked.Increment(ref _readCount);
        lock (_gate)
        {
            return _messages.GetValueOrDefault(correlationId);
        }
    }

    /// <inheritdoc />
    public IEnumerable<string> GetActiveCorrelationIds()
    {
        _ = Interlocked.Increment(ref _readCount);
        lock (_gate)
        {
            return _states.Keys.ToArray();
        }
    }

    /// <inheritdoc />
    public void Transition(string correlationId, CommandLifecycleState newState, string? messageId = null)
        => Transition(correlationId, newState, messageId, idempotencyResolved: false);

    /// <inheritdoc />
    public void Transition(
        string correlationId,
        CommandLifecycleState newState,
        string? messageId,
        bool idempotencyResolved)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(correlationId);
        _ = Interlocked.Increment(ref _transitionCount);

        Action<CommandLifecycleTransition>[] snapshot;
        CommandLifecycleTransition transition;
        lock (_gate)
        {
            CommandLifecycleState previous = _states.GetValueOrDefault(correlationId, CommandLifecycleState.Idle);
            _states[correlationId] = newState;
            if (!string.IsNullOrWhiteSpace(messageId))
            {
                _messages[correlationId] = messageId;
            }

            transition = new CommandLifecycleTransition(
                correlationId,
                previous,
                newState,
                messageId,
                FixedTimestampUtc,
                FixedTimestampUtc,
                idempotencyResolved);
            snapshot = _subscribers.TryGetValue(correlationId, out List<Action<CommandLifecycleTransition>>? callbacks)
                ? [.. callbacks]
                : [];
        }

        foreach (Action<CommandLifecycleTransition> callback in snapshot)
        {
            callback(transition);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_gate)
        {
            _subscribers.Clear();
            _states.Clear();
            _messages.Clear();
        }
    }
}
