namespace Hexalith.FrontComposer.Shell.Tests.Components.Layout;

/// <summary>Tracks single-shot disposal of an <see cref="ITimer"/> created by <see cref="TrackingTimeProvider"/>.</summary>
/// <param name="inner">The underlying timer.</param>
/// <param name="onDisposed">Callback invoked once when the timer is disposed.</param>
internal sealed class TrackingTimer(ITimer inner, Action onDisposed) : ITimer
{
    private int _disposed;

    /// <inheritdoc />
    public bool Change(TimeSpan dueTime, TimeSpan period) => inner.Change(dueTime, period);

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0)
        {
            onDisposed();
        }

        inner.Dispose();
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0)
        {
            onDisposed();
        }

        return inner.DisposeAsync();
    }
}
