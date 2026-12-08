using Hexalith.FrontComposer.Contracts.Lifecycle;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Lifecycle bridge registry spy covering <see cref="ILifecycleBridgeRegistry"/>.
/// </summary>
internal sealed class SpyLifecycleBridgeRegistry : ILifecycleBridgeRegistry
{
    private int _ensureCount;

    /// <summary>Gets the number of <see cref="Ensure{TBridge}"/> invocations observed.</summary>
    internal int EnsureCount => Volatile.Read(ref _ensureCount);

    /// <summary>Resets the recorded invocation count.</summary>
    internal void Reset() => Interlocked.Exchange(ref _ensureCount, 0);

    /// <inheritdoc />
    public void Ensure<TBridge>()
        where TBridge : class, IDisposable
        => _ = Interlocked.Increment(ref _ensureCount);
}
