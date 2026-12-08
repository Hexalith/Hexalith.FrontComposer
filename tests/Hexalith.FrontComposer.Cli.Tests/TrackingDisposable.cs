namespace Hexalith.FrontComposer.Cli.Tests;

/// <summary>
/// Test double that counts <see cref="Dispose"/> calls and optionally invokes a custom callback.
/// </summary>
/// <param name="onDispose">Optional action executed on each <see cref="Dispose"/> invocation.</param>
internal sealed class TrackingDisposable(Action? onDispose = null) : IDisposable
{
    private int _disposeCount;

    /// <summary>
    /// Gets the number of times <see cref="Dispose"/> has been called.
    /// </summary>
    public int DisposeCount => Volatile.Read(ref _disposeCount);

    /// <summary>
    /// Increments <see cref="DisposeCount"/> and invokes the optional callback.
    /// </summary>
    public void Dispose()
    {
        _ = Interlocked.Increment(ref _disposeCount);
        onDispose?.Invoke();
    }
}
