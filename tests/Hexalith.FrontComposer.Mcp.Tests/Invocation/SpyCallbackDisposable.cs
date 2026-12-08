namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Minimal disposable callback handle used by test spy subscriptions.
/// </summary>
/// <param name="onDispose">Action invoked once when the handle is disposed.</param>
internal sealed class SpyCallbackDisposable(Action onDispose) : IDisposable
{
    private int _disposed;

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0)
        {
            onDispose();
        }
    }
}
