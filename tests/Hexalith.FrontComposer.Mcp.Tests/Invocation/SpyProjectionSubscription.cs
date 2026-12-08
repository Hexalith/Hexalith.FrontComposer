using Hexalith.FrontComposer.Contracts.Communication;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// SignalR projection hub subscription spy covering <see cref="IProjectionSubscription"/>
/// and <see cref="IProjectionScopedSubscription"/>.
/// </summary>
internal sealed class SpyProjectionSubscription : IProjectionScopedSubscription
{
    private int _subscribeCount;
    private int _unsubscribeCount;

    /// <summary>Gets the number of subscription calls observed.</summary>
    internal int SubscribeCount => Volatile.Read(ref _subscribeCount);

    /// <summary>Gets the number of unsubscription calls observed.</summary>
    internal int UnsubscribeCount => Volatile.Read(ref _unsubscribeCount);

    /// <summary>Gets the total number of subscription operations observed.</summary>
    internal int TotalCallCount => SubscribeCount + UnsubscribeCount;

    /// <summary>Resets recorded subscription counts.</summary>
    internal void Reset()
    {
        Interlocked.Exchange(ref _subscribeCount, 0);
        Interlocked.Exchange(ref _unsubscribeCount, 0);
    }

    /// <inheritdoc />
    public Task SubscribeAsync(string projectionType, string tenantId, CancellationToken cancellationToken = default)
    {
        _ = Interlocked.Increment(ref _subscribeCount);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task UnsubscribeAsync(string projectionType, string tenantId, CancellationToken cancellationToken = default)
    {
        _ = Interlocked.Increment(ref _unsubscribeCount);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task SubscribeAsync(
        string projectionType,
        string tenantId,
        string? scope,
        CancellationToken cancellationToken = default)
    {
        _ = Interlocked.Increment(ref _subscribeCount);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task UnsubscribeAsync(
        string projectionType,
        string tenantId,
        string? scope,
        CancellationToken cancellationToken = default)
    {
        _ = Interlocked.Increment(ref _unsubscribeCount);
        return Task.CompletedTask;
    }
}
