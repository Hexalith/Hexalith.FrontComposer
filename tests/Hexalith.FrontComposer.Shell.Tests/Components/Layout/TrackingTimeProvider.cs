namespace Hexalith.FrontComposer.Shell.Tests.Components.Layout;

/// <summary>Wraps a <see cref="TimeProvider"/> to observe live timers, disposals, and fired callbacks.</summary>
/// <param name="inner">The underlying controllable time provider.</param>
internal sealed class TrackingTimeProvider(TimeProvider inner) : TimeProvider
{
    private int _activeTimers;
    private int _disposedTimers;
    private int _firedCallbacks;

    /// <summary>Gets the number of currently active, undisposed timers.</summary>
    public int ActiveTimers => Volatile.Read(ref _activeTimers);

    /// <summary>Gets the number of timers that have been disposed.</summary>
    public int DisposedTimers => Volatile.Read(ref _disposedTimers);

    /// <summary>Gets the number of timer callbacks that have executed.</summary>
    public int FiredCallbacks => Volatile.Read(ref _firedCallbacks);

    /// <inheritdoc />
    public override TimeZoneInfo LocalTimeZone => inner.LocalTimeZone;

    /// <inheritdoc />
    public override long TimestampFrequency => inner.TimestampFrequency;

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => inner.GetUtcNow();

    /// <inheritdoc />
    public override long GetTimestamp() => inner.GetTimestamp();

    /// <inheritdoc />
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        ArgumentNullException.ThrowIfNull(callback);
        _ = Interlocked.Increment(ref _activeTimers);
        ITimer timer = inner.CreateTimer(
            callbackState =>
            {
                _ = Interlocked.Increment(ref _firedCallbacks);
                callback(callbackState);
            },
            state,
            dueTime,
            period);
        return new TrackingTimer(timer, OnTimerDisposed);
    }

    private void OnTimerDisposed()
    {
        _ = Interlocked.Decrement(ref _activeTimers);
        _ = Interlocked.Increment(ref _disposedTimers);
    }
}
