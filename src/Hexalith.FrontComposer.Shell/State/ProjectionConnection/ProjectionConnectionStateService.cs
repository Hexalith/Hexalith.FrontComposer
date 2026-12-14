using System.Diagnostics;

using Hexalith.FrontComposer.Shell.Infrastructure.Telemetry;
using Hexalith.FrontComposer.Shell.Options;
using Hexalith.FrontComposer.Shell.Services;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hexalith.FrontComposer.Shell.State.ProjectionConnection;

/// <summary>Scoped per-circuit projection connection state service.</summary>
/// <remarks>
/// Story 11.15 (M19 cluster 5): the handler-list / current-and-replay / fault-isolation /
/// idempotent-unsubscribe mechanics are delegated to the shared <see cref="SnapshotPublisher{T}"/>
/// primitive. This service retains its distinct semantics: reconnect-attempt accumulation (P6),
/// logical-state dedup (P9), rate-limited transition logging with configurable buckets + F16 eviction,
/// telemetry, sensitive-value bounding, and the F07 dispose flush.
/// </remarks>
/// <param name="timeProvider">The circuit clock and timer provider.</param>
/// <param name="logger">The connection state logger.</param>
/// <param name="shellOptions">The shell options, or <see langword="null"/> to use the default window.</param>
[method: ActivatorUtilitiesConstructor]
public sealed class ProjectionConnectionStateService(
    TimeProvider timeProvider,
    ILogger<ProjectionConnectionStateService> logger,
    IOptions<FcShellOptions>? shellOptions = null) : IProjectionConnectionState, IDisposable, IAsyncDisposable {
    /// <summary>F16 — cap on distinct bucket keys to prevent unbounded growth under churning
    /// failure categories. When the cap is hit, the oldest bucket is evicted (its suppressed
    /// count is preserved on the next visible log via the closing flush).</summary>
    private const int MaxLogBuckets = 16;

    /// <summary>Serializes suppression accounting, expiry scheduling, and the disposal flush.</summary>
    private readonly object _logSync = new();
    private readonly Dictionary<string, ConnectionLogBucket> _logBuckets = new(StringComparer.Ordinal);
    private readonly TimeSpan _logWindow = GetLogWindow(shellOptions);
    private readonly SnapshotPublisher<ProjectionConnectionSnapshot> _publisher = new(
        new ProjectionConnectionSnapshot(
            ProjectionConnectionStatus.Connected,
            timeProvider.GetUtcNow(),
            ReconnectAttempt: 0,
            LastFailureCategory: null),
        ex => FrontComposerHotPathLog.ProjectionStateSubscriberFailed(logger, ex.GetType().Name));

    // Disposal writes under both locks so admission and accounting can read under their respective locks.
    private bool _disposed;
    private ITimer? _logExpiryTimer;

    /// <summary>Initializes a projection connection state service with the default log suppression window.</summary>
    /// <param name="timeProvider">The circuit clock and timer provider.</param>
    /// <param name="logger">The connection state logger.</param>
    public ProjectionConnectionStateService(TimeProvider timeProvider, ILogger<ProjectionConnectionStateService> logger)
        : this(timeProvider, logger, shellOptions: null) {
    }

    /// <inheritdoc />
    public ProjectionConnectionSnapshot Current => _publisher.Current;

    /// <inheritdoc />
    public IDisposable Subscribe(Action<ProjectionConnectionSnapshot> handler, bool replay = true)
        => _publisher.Subscribe(handler, replay);

    /// <inheritdoc />
    public void SetBrowserOffline(bool offline)
        => _publisher.Apply(current => _disposed || current.BrowserOffline == offline ? null : current with {
            BrowserOffline = offline,
            BrowserOfflineEpisode = current.BrowserOfflineEpisode + (offline ? 1 : 0),
        });

    /// <inheritdoc />
    public void Apply(ProjectionConnectionTransition transition) {
        ArgumentNullException.ThrowIfNull(transition);

        // P6 / P9 — reconnect-attempt accumulation and logical-state dedup run under the
        // publisher lock. The delivery reservation preserves advance order while the owner logs.
        _publisher.Apply(
            current => {
                if (_disposed) {
                    return null;
                }

                // The transition's attempt is a lower bound. Consecutive Reconnecting events
                // without a Connected transition increment from the current value.
                int attempt = transition.Status switch {
                    ProjectionConnectionStatus.Connected => 0,
                    ProjectionConnectionStatus.Reconnecting when current.Status is ProjectionConnectionStatus.Reconnecting
                        => Math.Max(current.ReconnectAttempt + 1, Math.Max(1, transition.ReconnectAttempt)),
                    _ => Math.Max(0, transition.ReconnectAttempt),
                };

                ProjectionConnectionSnapshot candidate = new(
                    transition.Status,
                    timeProvider.GetUtcNow(),
                    attempt,
                    BoundCategory(transition.FailureCategory)) {
                    Epoch = current.Status == ProjectionConnectionStatus.Connected
                        && transition.Status != ProjectionConnectionStatus.Connected
                            ? current.Epoch + 1
                            : current.Epoch,
                    BrowserOffline = current.BrowserOffline,
                    BrowserOfflineEpisode = current.BrowserOfflineEpisode,
                };

                // LastTransitionAt is excluded from deduplication because it always differs.
                return IsSameLogicalState(current, candidate) ? null : candidate;
            },
            ReportTransition);
    }

    private void ReportTransition(ProjectionConnectionSnapshot snapshot, Action deliver) {
        if (AccountForTransition(snapshot) is not { } accounting) {
            // Snapshot admission happened before disposal and still owns its ordered delivery.
            deliver();
            return;
        }

        using Activity? activity = FrontComposerTelemetry.StartProjectionConnectionTransition(
            snapshot.Status.ToString(),
            snapshot.LastFailureCategory,
            snapshot.ReconnectAttempt,
            accounting.SuppressedCount);
        if (accounting.EmitLog) {
            LogConnectionChange(snapshot, accounting.SuppressedCount);
        }

        deliver();
    }

    private static bool IsSameLogicalState(ProjectionConnectionSnapshot a, ProjectionConnectionSnapshot b)
        => a.Status == b.Status
            && a.ReconnectAttempt == b.ReconnectAttempt
            && string.Equals(a.LastFailureCategory, b.LastFailureCategory, StringComparison.Ordinal);

    private static TimeSpan GetLogWindow(IOptions<FcShellOptions>? shellOptions) {
        int windowMs = shellOptions?.Value.ProjectionConnectionLogWindowMs ?? FcShellOptions.DefaultProjectionConnectionLogWindowMs;
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(windowMs, nameof(FcShellOptions.ProjectionConnectionLogWindowMs));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(
            windowMs,
            FcShellOptions.MaxProjectionConnectionLogWindowMs,
            nameof(FcShellOptions.ProjectionConnectionLogWindowMs));
        return TimeSpan.FromMilliseconds(windowMs);
    }

    private (int SuppressedCount, bool EmitLog)? AccountForTransition(ProjectionConnectionSnapshot snapshot) {
        bool flush = snapshot.Status is ProjectionConnectionStatus.Connected or ProjectionConnectionStatus.Disconnected;
        long now = flush ? default : timeProvider.GetTimestamp();
        lock (_logSync) {
            if (_disposed) {
                return null;
            }

            if (flush) {
                return (DrainLogBuckets(), true);
            }

            string key = string.Concat(snapshot.Status, "|", snapshot.LastFailureCategory ?? "none");
            if (!_logBuckets.TryGetValue(key, out ConnectionLogBucket? bucket)
                || timeProvider.GetElapsedTime(bucket.WindowStartedAt, now) >= _logWindow) {
                int suppressed = bucket?.SuppressedCount ?? 0;
                // F16 — evict the oldest bucket when the cap is hit so churning failure
                // categories cannot grow the dictionary unbounded. The evicted bucket's
                // suppressed count is folded into the about-to-emit window so operators
                // never lose the suppression signal.
                if (bucket is null && _logBuckets.Count >= MaxLogBuckets) {
                    KeyValuePair<string, ConnectionLogBucket> oldest = default;
                    foreach (KeyValuePair<string, ConnectionLogBucket> entry in _logBuckets) {
                        if (oldest.Key is null || entry.Value.WindowStartedAt < oldest.Value.WindowStartedAt) {
                            oldest = entry;
                        }
                    }

                    if (oldest.Key is not null) {
                        suppressed += oldest.Value.SuppressedCount;
                        _ = _logBuckets.Remove(oldest.Key);
                    }
                }

                _logBuckets[key] = new ConnectionLogBucket(now);
                if (suppressed > 0) {
                    ScheduleLogExpiry(now);
                }

                return (suppressed, true);
            }

            bucket.LastSuppressed = snapshot;
            bucket.SuppressedCount++;
            if (bucket.SuppressedCount == 1 || _logExpiryTimer is null) {
                ScheduleLogExpiry(now);
            }

            return (bucket.SuppressedCount, false);
        }
    }

    // Called under _logSync. Only buckets with pending counts need a wake-up.
    private void ScheduleLogExpiry(long now) {
        TimeSpan? earliest = null;
        foreach (ConnectionLogBucket bucket in _logBuckets.Values) {
            if (bucket.SuppressedCount > 0) {
                TimeSpan remaining = _logWindow - timeProvider.GetElapsedTime(bucket.WindowStartedAt, now);
                if (earliest is null || remaining < earliest.Value) {
                    earliest = remaining;
                }
            }
        }

        if (earliest is not { } delay) {
            StopLogExpiry();
            return;
        }

        // A provider can invoke a zero-delay callback inline. Keep reporting outside the lock.
        TimeSpan dueTime = delay < TimeSpan.FromMilliseconds(1) ? TimeSpan.FromMilliseconds(1) : delay;
        try {
            if (_logExpiryTimer is null) {
                _logExpiryTimer = timeProvider.CreateTimer(
                    static state => ((ProjectionConnectionStateService)state!).ReportExpiredLogBuckets(),
                    this,
                    dueTime,
                    Timeout.InfiniteTimeSpan);
            }
            else if (!_logExpiryTimer.Change(dueTime, Timeout.InfiniteTimeSpan)) {
                StopLogExpiry();
            }
        }
        catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
            // Keep pending counts available to the next suppression or flush.
            StopLogExpiry();
        }
    }

    private void ReportExpiredLogBuckets() {
        List<(ProjectionConnectionSnapshot Snapshot, int Count)>? expired = null;
        lock (_logSync) {
            if (_disposed || _logExpiryTimer is null) {
                return;
            }

            long now = timeProvider.GetTimestamp();
            foreach ((string key, ConnectionLogBucket bucket) in _logBuckets) {
                if (bucket.LastSuppressed is { } snapshot
                    && timeProvider.GetElapsedTime(bucket.WindowStartedAt, now) >= _logWindow) {
                    (expired ??= []).Add((snapshot, bucket.SuppressedCount));
                    // Dictionary removal preserves its active enumerator on .NET.
                    _ = _logBuckets.Remove(key);
                }
            }

            ScheduleLogExpiry(now);
        }

        if (expired is not null) {
            foreach ((ProjectionConnectionSnapshot snapshot, int count) in expired) {
                try {
                    if (logger.IsEnabled(LogLevel.Information)) {
                        string status = snapshot.Status.ToString();
                        FrontComposerLog.ProjectionConnectionSuppressionExpired(
                            logger,
                            status,
                            snapshot.ReconnectAttempt,
                            snapshot.LastFailureCategory ?? "none",
                            count);
                    }
                }
                catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
                    // A logging provider failure on the timer thread must not stop the circuit
                    // or prevent reporting the other drained buckets.
                }
            }
        }
    }

    private void LogConnectionChange(ProjectionConnectionSnapshot snapshot, int suppressedCount) {
        if (logger.IsEnabled(LogLevel.Information)) {
            string status = snapshot.Status.ToString();
            FrontComposerLog.ProjectionConnectionChanged(
                logger,
                status,
                snapshot.ReconnectAttempt,
                snapshot.LastFailureCategory ?? "none",
                suppressedCount);
        }
    }

    // Called under _logSync. A queued callback rechecks the active buckets after taking the lock.
    private void StopLogExpiry() {
        ITimer? timer = _logExpiryTimer;
        _logExpiryTimer = null;
        try {
            timer?.Dispose();
        }
        catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
            // A cleanup fault must leave suppression reporting and snapshot delivery intact.
        }
    }

    /// <summary>F07 — flush the suppression-count totals on circuit/process teardown so
    /// operators never see a "1 reconnect log, then silence" pattern when the host disposes
    /// before the next visible Connected/Disconnected transition.</summary>
    public void Dispose() {
        // Seal snapshot admission and drain the suppression already recorded.
        (ProjectionConnectionSnapshot Current, int Suppressed) flush = _publisher.ReadCurrent(current => {
            lock (_logSync) {
                if (_disposed) {
                    return (current, 0);
                }

                _disposed = true;
                return (current, DrainLogBuckets());
            }
        });

        if (flush.Suppressed > 0) {
            LogConnectionChange(flush.Current, flush.Suppressed);
        }
    }

    public ValueTask DisposeAsync() {
        Dispose();
        return ValueTask.CompletedTask;
    }

    // Called under _logSync. The loop avoids an enumerator allocation on the transition path (F15).
    private int DrainLogBuckets() {
        StopLogExpiry();
        int suppressed = 0;
        foreach (ConnectionLogBucket bucket in _logBuckets.Values) {
            suppressed += bucket.SuppressedCount;
        }

        _logBuckets.Clear();
        return suppressed;
    }

    private static string? BoundCategory(string? value) {
        if (string.IsNullOrWhiteSpace(value)) {
            return null;
        }

        ReadOnlySpan<char> span = value.AsSpan().Trim();
        Span<char> buffer = stackalloc char[Math.Min(span.Length, 48)];
        int written = 0;
        foreach (char ch in span) {
            if (written >= buffer.Length) {
                break;
            }

            buffer[written++] = char.IsLetterOrDigit(ch) || ch is '-' or '_' ? ch : '_';
        }

        return new string(buffer[..written]);
    }

    private sealed class ConnectionLogBucket(long windowStartedAt) {
        public long WindowStartedAt { get; } = windowStartedAt;
        public int SuppressedCount { get; set; }
        public ProjectionConnectionSnapshot? LastSuppressed { get; set; }
    }
}
