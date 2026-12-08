using Hexalith.FrontComposer.Contracts.Communication;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// SignalR projection notification spy covering <see cref="IProjectionChangeNotifier"/>,
/// <see cref="IProjectionChangeNotifierWithTenant"/>, and <see cref="IProjectionChangeDetailNotifier"/>.
/// </summary>
internal sealed class SpyProjectionChangeNotifier : IProjectionChangeNotifierWithTenant, IProjectionChangeDetailNotifier
{
    private Action<string>? _projectionChanged;
    private Action<string, string>? _projectionChangedForTenant;
    private Func<ProjectionChangedDetail, Task>? _projectionChangedDetail;
    private int _notifyChangedCount;
    private int _notifyChangedForTenantCount;
    private int _notifyDetailCount;
    private int _subscriptionCount;

    /// <summary>Gets the number of <see cref="NotifyChanged(string)"/> calls observed.</summary>
    internal int NotifyChangedCount => Volatile.Read(ref _notifyChangedCount);

    /// <summary>Gets the number of <see cref="NotifyChanged(string, string)"/> calls observed.</summary>
    internal int NotifyChangedForTenantCount => Volatile.Read(ref _notifyChangedForTenantCount);

    /// <summary>Gets the number of <see cref="NotifyDetailAsync"/> calls observed.</summary>
    internal int NotifyDetailCount => Volatile.Read(ref _notifyDetailCount);

    /// <summary>Gets the number of SignalR event listener registrations observed.</summary>
    internal int SubscriptionCount => Volatile.Read(ref _subscriptionCount);

    /// <summary>Gets the total number of notification and subscription operations observed.</summary>
    internal int TotalCallCount => NotifyChangedCount + NotifyChangedForTenantCount + NotifyDetailCount + SubscriptionCount;

    /// <summary>Resets all recorded SignalR notification and subscription counters.</summary>
    internal void Reset()
    {
        Interlocked.Exchange(ref _notifyChangedCount, 0);
        Interlocked.Exchange(ref _notifyChangedForTenantCount, 0);
        Interlocked.Exchange(ref _notifyDetailCount, 0);
        Interlocked.Exchange(ref _subscriptionCount, 0);
    }

    /// <inheritdoc />
    public event Action<string>? ProjectionChanged
    {
        add
        {
            _ = Interlocked.Increment(ref _subscriptionCount);
            _projectionChanged += value;
        }
        remove => _projectionChanged -= value;
    }

    /// <inheritdoc />
    public event Action<string, string>? ProjectionChangedForTenant
    {
        add
        {
            _ = Interlocked.Increment(ref _subscriptionCount);
            _projectionChangedForTenant += value;
        }
        remove => _projectionChangedForTenant -= value;
    }

    /// <inheritdoc />
    public event Func<ProjectionChangedDetail, Task>? ProjectionChangedDetail
    {
        add
        {
            _ = Interlocked.Increment(ref _subscriptionCount);
            _projectionChangedDetail += value;
        }
        remove => _projectionChangedDetail -= value;
    }

    /// <inheritdoc />
    public void NotifyChanged(string projectionType)
    {
        _ = Interlocked.Increment(ref _notifyChangedCount);
        _projectionChanged?.Invoke(projectionType);
    }

    /// <inheritdoc />
    public void NotifyChanged(string projectionType, string tenantId)
    {
        _ = Interlocked.Increment(ref _notifyChangedForTenantCount);
        _projectionChangedForTenant?.Invoke(projectionType, tenantId);
    }

    /// <inheritdoc />
    public Task NotifyDetailAsync(ProjectionChangedDetail detail, CancellationToken cancellationToken = default)
    {
        _ = Interlocked.Increment(ref _notifyDetailCount);
        Func<ProjectionChangedDetail, Task>? handlers = _projectionChangedDetail;
        return handlers is null ? Task.CompletedTask : handlers(detail);
    }
}
