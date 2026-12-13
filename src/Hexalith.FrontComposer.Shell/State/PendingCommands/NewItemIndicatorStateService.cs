using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Infrastructure.Telemetry;
using Hexalith.FrontComposer.Shell.Services;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Hexalith.FrontComposer.Shell.State.PendingCommands;

/// <inheritdoc />
public sealed class NewItemIndicatorStateService : INewItemIndicatorStateService
{
    private static readonly TimeSpan DefaultLifetime = TimeSpan.FromSeconds(10);
    private readonly object _gate = new();
    private readonly Dictionary<(string ViewKey, string EntityKey), TrackedEntry> _entries = [];
    private readonly TimeProvider _time;
    private readonly IUserContextAccessor? _userContext;
    private readonly ILogger<NewItemIndicatorStateService> _logger;
    private readonly SnapshotPublisher<IReadOnlyList<string>> _publisher;
    private (string Tenant, string User)? _scopeSnapshot;
    private long _generationCounter;
    private long _publicationCounter;
    private bool _disposed;

    public NewItemIndicatorStateService(TimeProvider? time = null)
        : this(time, userContext: null, logger: null)
    {
    }

    public NewItemIndicatorStateService(
        TimeProvider? time,
        IUserContextAccessor? userContext,
        ILogger<NewItemIndicatorStateService>? logger)
    {
        _time = time ?? TimeProvider.System;
        _userContext = userContext;
        _logger = logger ?? NullLogger<NewItemIndicatorStateService>.Instance;
        _publisher = new SnapshotPublisher<IReadOnlyList<string>>(
            Array.Empty<string>(),
            static _ => { });
    }

    /// <inheritdoc />
    public IDisposable Subscribe(string viewKey, Action handler)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(viewKey);
        ArgumentNullException.ThrowIfNull(handler);

        lock (_gate)
        {
            if (_disposed)
            {
                return System.Reactive.Disposables.Disposable.Empty;
            }

            return _publisher.Subscribe(
                affectedViewKeys =>
                {
                    for (int index = 0; index < affectedViewKeys.Count; index++)
                    {
                        if (string.Equals(affectedViewKeys[index], viewKey, StringComparison.Ordinal))
                        {
                            handler();
                            return;
                        }
                    }
                },
                replay: false);
        }
    }

    /// <inheritdoc />
    public void Add(NewItemIndicatorEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentException.ThrowIfNullOrWhiteSpace(entry.ViewKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(entry.EntityKey);

        List<ITimer> timers = [];
        HashSet<string> affectedViewKeys = new(StringComparer.Ordinal);
        bool scopeBoundaryChanged = false;
        bool suppressed = false;
        ITimer? uninstalledTimer = null;
        try
        {
            lock (_gate)
            {
                if (_disposed)
                {
                    return;
                }

                bool scopeValid = TryReadScope(out (string Tenant, string User)? currentScope);
                if (!ApplyScopeBoundaryLocked(
                    currentScope,
                    scopeValid,
                    timers,
                    affectedViewKeys,
                    ref scopeBoundaryChanged))
                {
                    return;
                }

                (string ViewKey, string EntityKey) key = (entry.ViewKey, entry.EntityKey);
                if (_entries.ContainsKey(key))
                {
                    suppressed = true;
                }
                else
                {
                    long generation = ++_generationCounter;
                    uninstalledTimer = _time.CreateTimer(
                        static state =>
                        {
                            var context = (TimerState)state!;
                            context.Owner.OnTimerFired(
                                context.ViewKey,
                                context.EntityKey,
                                context.Generation);
                        },
                        new TimerState(this, entry.ViewKey, entry.EntityKey, generation),
                        DefaultLifetime,
                        Timeout.InfiniteTimeSpan);
                    // A provider can do work or reenter before it schedules the timer. Measure
                    // from the returned timer so the snapshot never cuts short its lifetime.
                    long timerStartedAt = _time.GetTimestamp();

                    // A custom time provider can reenter during creation. Do not revive a disposed
                    // service, publish into a different scope, or displace a reentrant winner.
                    if (!_disposed && _scopeSnapshot == currentScope)
                    {
                        // Sequence acceptance after any reentrant timer creation, not when it starts.
                        long publicationOrder = _publicationCounter + 1;
                        suppressed = !_entries.TryAdd(key, new TrackedEntry(entry, uninstalledTimer, generation, publicationOrder, timerStartedAt));
                        if (!suppressed)
                        {
                            _publicationCounter = publicationOrder;
                            uninstalledTimer = null;
                            _ = affectedViewKeys.Add(entry.ViewKey);
                        }
                    }
                }
            }
        }
        finally
        {
            if (uninstalledTimer is not null)
            {
                timers.Add(uninstalledTimer);
            }

            // A timer creation failure must not strand timers or notifications from a scope change.
            CompleteMutation(
                timers,
                affectedViewKeys,
                scopeBoundaryChanged,
                scopeBoundaryChanged ? "TenantOrUserTransition" : null);
        }

        if (suppressed)
        {
            FrontComposerHotPathLog.NewItemIndicatorSuppressed(
                _logger,
                entry.MessageId,
                entry.ViewKey,
                entry.EntityKey);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<NewItemIndicatorEntry> Snapshot(string viewKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(viewKey);
        return ReadScoped<IReadOnlyList<NewItemIndicatorEntry>>([], () =>
        {
            long snapshotTime = _time.GetTimestamp();
            // Hide expired entries immediately on read. Timer delivery still owns removal,
            // duplicate suppression, disposal, and the change notification.
            return [.. _entries.Values
                .Where(tracked => string.Equals(tracked.Entry.ViewKey, viewKey, StringComparison.Ordinal)
                    && _time.GetElapsedTime(tracked.TimerStartedAt, snapshotTime) < DefaultLifetime)
                .OrderBy(static tracked => tracked.PublicationOrder)
                .Select(static tracked => tracked.Entry)];
        });
    }

    /// <summary>Checks ownership of the exact entry even when it is hidden pending timer cleanup.</summary>
    internal bool IsTracking(NewItemIndicatorEntry entry) => ReadScoped(false, () =>
        _entries.TryGetValue((entry.ViewKey, entry.EntityKey), out TrackedEntry? tracked) && tracked.Entry == entry);

    /// <inheritdoc />
    public void DismissForFilterChange(string viewKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(viewKey);

        List<ITimer> timers = [];
        HashSet<string> affectedViewKeys = new(StringComparer.Ordinal);
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            foreach (KeyValuePair<(string ViewKey, string EntityKey), TrackedEntry> item in _entries.ToArray())
            {
                if (string.Equals(item.Key.ViewKey, viewKey, StringComparison.Ordinal)
                    && _entries.Remove(item.Key))
                {
                    timers.Add(item.Value.Timer);
                    _ = affectedViewKeys.Add(viewKey);
                }
            }
        }

        CompleteMutation(timers, affectedViewKeys);
    }

    /// <inheritdoc />
    public void DismissMaterialized(string viewKey, string entityKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(viewKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(entityKey);

        List<ITimer> timers = [];
        HashSet<string> affectedViewKeys = new(StringComparer.Ordinal);
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            if (_entries.Remove((viewKey, entityKey), out TrackedEntry? existing))
            {
                timers.Add(existing.Timer);
                _ = affectedViewKeys.Add(viewKey);
            }
        }

        CompleteMutation(timers, affectedViewKeys);
    }

    /// <inheritdoc />
    public void Clear(string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        List<ITimer> timers = [];
        HashSet<string> affectedViewKeys = new(StringComparer.Ordinal);
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            ClearEntriesLocked(timers, affectedViewKeys);
        }

        CompleteMutation(timers, affectedViewKeys, clearReason: reason);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        List<ITimer> timers = [];
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            timers.AddRange(_entries.Values.Select(static tracked => tracked.Timer));
            _entries.Clear();
            _scopeSnapshot = null;
        }

        foreach (ITimer timer in timers)
        {
            DisposeTimer(timer);
        }
    }

    private TResult ReadScoped<TResult>(TResult unavailable, Func<TResult> readLocked)
    {
        List<ITimer> timers = [];
        HashSet<string> affectedViewKeys = new(StringComparer.Ordinal);
        bool scopeBoundaryChanged = false;
        TResult result;
        lock (_gate)
        {
            if (_disposed)
            {
                return unavailable;
            }

            bool scopeValid = TryReadScope(out (string Tenant, string User)? currentScope);
            result = ApplyScopeBoundaryLocked(
                currentScope,
                scopeValid,
                timers,
                affectedViewKeys,
                ref scopeBoundaryChanged) ? readLocked() : unavailable;
        }

        CompleteMutation(
            timers,
            affectedViewKeys,
            scopeBoundaryChanged,
            scopeBoundaryChanged ? "TenantOrUserTransition" : null);
        return result;
    }

    private bool ApplyScopeBoundaryLocked(
        (string Tenant, string User)? currentScope,
        bool scopeValid,
        List<ITimer> timers,
        HashSet<string> affectedViewKeys,
        ref bool scopeBoundaryChanged)
    {
        if (_userContext is null)
        {
            return true;
        }

        if (!scopeValid || currentScope is null)
        {
            scopeBoundaryChanged |= _scopeSnapshot is not null || _entries.Count > 0;
            _scopeSnapshot = null;
            ClearEntriesLocked(timers, affectedViewKeys);
            return false;
        }

        if (_scopeSnapshot is null)
        {
            _scopeSnapshot = currentScope;
            return true;
        }

        bool changed = !string.Equals(
                _scopeSnapshot.Value.Tenant,
                currentScope.Value.Tenant,
                StringComparison.Ordinal)
            || !string.Equals(
                _scopeSnapshot.Value.User,
                currentScope.Value.User,
                StringComparison.Ordinal);
        if (!changed)
        {
            return true;
        }

        _scopeSnapshot = currentScope;
        scopeBoundaryChanged = true;
        ClearEntriesLocked(timers, affectedViewKeys);
        return true;
    }

    private void ClearEntriesLocked(List<ITimer> timers, HashSet<string> affectedViewKeys)
    {
        foreach (TrackedEntry tracked in _entries.Values)
        {
            timers.Add(tracked.Timer);
            _ = affectedViewKeys.Add(tracked.Entry.ViewKey);
        }

        _entries.Clear();
    }

    private void CompleteMutation(
        List<ITimer> timers,
        HashSet<string> affectedViewKeys,
        bool scopeBoundaryChanged = false,
        string? clearReason = null)
    {
        foreach (ITimer timer in timers)
        {
            DisposeTimer(timer);
        }

        if (scopeBoundaryChanged)
        {
            FrontComposerHotPathLog.NewItemScopeTransition(_logger);
        }

        if (clearReason is not null)
        {
            FrontComposerHotPathLog.NewItemStateCleared(_logger, clearReason);
        }

        if (affectedViewKeys.Count > 0)
        {
            _publisher.Publish([.. affectedViewKeys]);
        }
    }

    private void OnTimerFired(string viewKey, string entityKey, long generation)
    {
        ITimer firedTimer;
        lock (_gate)
        {
            if (_disposed
                || !_entries.TryGetValue((viewKey, entityKey), out TrackedEntry? tracked)
                || tracked.Generation != generation)
            {
                return;
            }

            _ = _entries.Remove((viewKey, entityKey));
            firedTimer = tracked.Timer;
        }

        try
        {
            _publisher.Publish([viewKey]);
        }
        finally
        {
            // A timer can wrap synchronous disposal in DisposeAsync. Queue the call off the callback stack.
            _ = Task.Run(() => firedTimer.DisposeAsync().AsTask()).ContinueWith(
                static disposal => { _ = disposal.Exception; },
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
        }
    }

    private bool TryReadScope(out (string Tenant, string User)? scope)
    {
        scope = null;
        if (_userContext is null)
        {
            return true;
        }

        try
        {
            string? tenant = _userContext.TenantId;
            string? user = _userContext.UserId;
            if (string.IsNullOrWhiteSpace(tenant) || string.IsNullOrWhiteSpace(user))
            {
                return false;
            }

            scope = (tenant, user);
            return true;
        }
        catch (Exception exception) when (!ExceptionGuard.IsFatal(exception))
        {
            return false;
        }
    }

    private static void DisposeTimer(ITimer timer)
    {
        try
        {
            timer.Dispose();
        }
        catch (Exception exception) when (!ExceptionGuard.IsFatal(exception))
        {
            // State mutation has already committed; a nonfatal cleanup fault must not suppress
            // remaining timer disposal or the mutation's required logging and notification.
        }
    }

    private sealed record TrackedEntry(
        NewItemIndicatorEntry Entry,
        ITimer Timer,
        long Generation,
        long PublicationOrder,
        long TimerStartedAt);

    private sealed record TimerState(
        NewItemIndicatorStateService Owner,
        string ViewKey,
        string EntityKey,
        long Generation);
}
