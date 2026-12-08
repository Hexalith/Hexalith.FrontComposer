using System.Threading.Tasks.Sources;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Test <see cref="IValueTaskSource{TResult}"/> backed by <see cref="ManualResetValueTaskSourceCore{TResult}"/>
/// for deterministic synchronous and asynchronous <see cref="ValueTask{TResult}"/> tests.
/// </summary>
/// <typeparam name="T">The result type produced by the value task source.</typeparam>
internal sealed class ManualValueTaskSource<T> : IValueTaskSource<T>
{
    private ManualResetValueTaskSourceCore<T> _core = new()
    {
        RunContinuationsAsynchronously = true,
    };

    private int _getResultCallCount;

    /// <summary>Gets the number of times <see cref="GetResult(short)"/> was invoked.</summary>
    internal int GetResultCallCount => Volatile.Read(ref _getResultCallCount);

    /// <summary>Creates a <see cref="ValueTask{TResult}"/> bound to the current source version.</summary>
    /// <returns>A <see cref="ValueTask{TResult}"/> backed by this source.</returns>
    internal ValueTask<T> AsValueTask()
        => new(this, _core.Version);

    /// <summary>Completes the source with the supplied result.</summary>
    /// <param name="result">The completion result.</param>
    internal void SetResult(T result)
        => _core.SetResult(result);

    /// <summary>Faults or cancels the source with the supplied exception.</summary>
    /// <param name="exception">The completion exception.</param>
    internal void SetException(Exception exception)
        => _core.SetException(exception);

    /// <inheritdoc />
    public T GetResult(short token)
    {
        _ = Interlocked.Increment(ref _getResultCallCount);
        return _core.GetResult(token);
    }

    /// <inheritdoc />
    public ValueTaskSourceStatus GetStatus(short token)
        => _core.GetStatus(token);

    /// <inheritdoc />
    public void OnCompleted(Action<object?> continuation, object? state, short token, ValueTaskSourceOnCompletedFlags flags)
        => _core.OnCompleted(continuation, state, token, flags);
}
