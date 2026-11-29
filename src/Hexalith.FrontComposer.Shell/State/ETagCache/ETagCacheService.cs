using System.Collections.Concurrent;

using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.Storage;
using Hexalith.FrontComposer.Shell.Infrastructure.Telemetry;
using Hexalith.FrontComposer.Shell.Services;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hexalith.FrontComposer.Shell.State.ETagCache;

/// <summary>
/// Story 5-2 T2 — default <see cref="IETagCache"/> implementation. Persists
/// <see cref="ETagCacheEntry"/> values through <see cref="IStorageService"/> with framework
/// allowlist enforcement on the discriminator and global per-cache LRU eviction by
/// <see cref="FcShellOptions.MaxETagCacheEntries"/>.
/// </summary>
/// <remarks>
/// <para>
/// Read paths are non-throwing per AC3: storage failures, serialisation failures, and entries
/// with mismatched <see cref="ETagCacheEntry.FormatVersion"/> /
/// <see cref="ETagCacheEntry.PayloadVersion"/> are logged and degrade to a cache miss while
/// best-effort removing the offending entry.
/// </para>
/// <para>
/// Write paths are fire-and-forget: <see cref="IStorageService.SetAsync"/> already enqueues
/// to a drain channel. Story 3-1's <c>FrontComposerShell.FlushAsync</c> drains pending
/// writes via <see cref="IStorageService.FlushAsync"/>; Story 5-2 adds no second unload hook.
/// </para>
/// <para>
/// LRU bookkeeping uses an in-memory <see cref="ConcurrentDictionary{TKey,TValue}"/> of last
/// access ticks per known key. Eviction picks the oldest entry by the in-memory map; the
/// underlying storage write is enqueued through the same fire-and-forget channel so the
/// browser localStorage view stays in sync.
/// </para>
/// </remarks>
public sealed class ETagCacheService : IETagCache, IDisposable {
    private const int MaxLruSeedReadAttempts = 3;

    private readonly IStorageService _storage;
    private readonly IOptionsMonitor<FcShellOptions> _options;
    private readonly TimeProvider _time;
    private readonly ILogger<ETagCacheService> _logger;
    private readonly ConcurrentDictionary<string, long> _lru = new(System.StringComparer.Ordinal);
    private readonly SemaphoreSlim _lruSeedGate = new(1, 1);
    private readonly ConcurrentDictionary<string, int> _lruSeedReadFailures = new(StringComparer.Ordinal);
    private readonly object _lruSeedStateSync = new();
    private Queue<string>? _pendingLruSeedReads;
    private int _lruSeeded;
    private int _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="ETagCacheService"/> class.
    /// </summary>
    public ETagCacheService(
        IStorageService storage,
        IOptionsMonitor<FcShellOptions> options,
        TimeProvider time,
        ILogger<ETagCacheService> logger) {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(logger);
        _storage = storage;
        _options = options;
        _time = time;
        _logger = logger;
    }

    /// <summary>Gets the number of entries currently tracked in the in-memory LRU map.</summary>
    internal int TrackedKeyCount => _lru.Count;

    /// <summary>
    /// Stops new persisted-LRU seed work. The managed single-flight semaphore intentionally remains
    /// undisposed so an owner and queued waiters can finish safely during concurrent scope teardown.
    /// </summary>
    public void Dispose() {
        // Marking disposed is the whole contract: EnsurePersistedLruSeededAsync checks _disposed
        // before and after the gate, so no new seed work starts once this returns.
        _ = Interlocked.Exchange(ref _disposed, 1);
    }

    /// <inheritdoc />
    public bool TryBuildKey(string? tenantId, string? userId, string? discriminator, out string key) {
        key = string.Empty;
        if (string.IsNullOrWhiteSpace(tenantId)
            || string.IsNullOrWhiteSpace(userId)
            || string.IsNullOrWhiteSpace(discriminator)) {
            return false;
        }

        if (!ETagCacheDiscriminator.IsAllowlisted(discriminator)) {
            return false;
        }

        if (_options.CurrentValue.MaxETagCacheEntries <= 0) {
            return false;
        }

        try {
            key = StorageKeys.BuildKey(tenantId, userId, "etag", discriminator!);
            return true;
        }
        catch (System.ArgumentException) {
            // Defence-in-depth / fail-closed — StorageKeys canonicalization URL-encodes colons
            // rather than rejecting them, but its Unicode NFC normalization still throws
            // ArgumentException for identifiers that are not valid Unicode (e.g. an unpaired
            // surrogate) even though they passed the non-blank guard above. Fail closed rather
            // than cache under a partially built key.
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<ETagCacheEntry?> TryGetAsync(
        string key,
        int expectedPayloadVersion,
        CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(key);

        if (_options.CurrentValue.MaxETagCacheEntries <= 0 || IsQuarantined(key)) {
            return null;
        }

        ETagCacheEntry? entry;
        try {
            entry = await _storage.GetAsync<ETagCacheEntry>(key, cancellationToken).ConfigureAwait(false);
        }
        catch (System.OperationCanceledException) {
            throw;
        }
        catch (System.Exception ex) {
            FrontComposerHotPathLog.ETagStorageReadFailed(
                _logger,
                ex,
                key);
            return null;
        }

        if (IsQuarantined(key)) {
            return null;
        }

        if (entry is null) {
            _ = _lru.TryRemove(key, out _);
            return null;
        }

        if (entry.FormatVersion != ETagCacheEntry.CurrentFormatVersion
            || entry.PayloadVersion < expectedPayloadVersion
            || string.IsNullOrWhiteSpace(entry.ETag)
            || string.IsNullOrEmpty(entry.Payload)) {
            FrontComposerHotPathLog.ETagIncompatibleEntry(
                _logger,
                key,
                entry.FormatVersion,
                entry.PayloadVersion,
                expectedPayloadVersion);
            try {
                await _storage.RemoveAsync(key, cancellationToken).ConfigureAwait(false);
            }
            catch (System.OperationCanceledException) {
                throw;
            }
            catch (System.Exception ex) {
                FrontComposerHotPathLog.ETagRemoveIncompatibleFailed(
                    _logger,
                    ex,
                    key);
            }

            _ = _lru.TryRemove(key, out _);
            return null;
        }

        return TryTrackAccess(key, _time.GetUtcNow().UtcTicks) ? entry : null;
    }

    /// <inheritdoc />
    public async Task SetAsync(string key, ETagCacheEntry entry, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(key);
        ArgumentNullException.ThrowIfNull(entry);

        int cap = _options.CurrentValue.MaxETagCacheEntries;
        if (cap <= 0) {
            return;
        }

        long nowTicks = _time.GetUtcNow().UtcTicks;
        ETagCacheEntry stamped = entry with {
            CachedAtUtcTicks = entry.CachedAtUtcTicks <= 0 ? nowTicks : entry.CachedAtUtcTicks,
            LastAccessedUtcTicks = nowTicks,
            FormatVersion = entry.FormatVersion <= 0 ? ETagCacheEntry.CurrentFormatVersion : entry.FormatVersion,
        };

        await EnsurePersistedLruSeededAsync(cancellationToken).ConfigureAwait(false);
        if (TryTrackAccess(key, nowTicks)) {
            await EvictIfOverCapAsync(cap, cancellationToken).ConfigureAwait(false);
        }

        try {
            await _storage.SetAsync(key, stamped, cancellationToken).ConfigureAwait(false);
        }
        catch (System.OperationCanceledException) {
            throw;
        }
        catch (System.Exception ex) {
            FrontComposerTelemetry.SetQueryCacheWriteFailure(ex.GetType().Name);
            FrontComposerHotPathLog.ETagStorageWriteFailed(
                _logger,
                ex,
                key);
            return;
        }

        if (_lruSeedReadFailures.ContainsKey(key)) {
            bool restored;
            lock (_lruSeedStateSync) {
                // A successful write supersedes an active seed read and lifts any quarantine.
                _ = _lruSeedReadFailures.TryRemove(key, out _);
                restored = _lru.TryAdd(key, nowTicks);
            }

            if (restored) {
                await EvictIfOverCapAsync(cap, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <inheritdoc />
    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(key);
        _ = _lru.TryRemove(key, out _);
        try {
            await _storage.RemoveAsync(key, cancellationToken).ConfigureAwait(false);
        }
        catch (System.OperationCanceledException) {
            throw;
        }
        catch (System.Exception ex) {
            FrontComposerHotPathLog.ETagStorageRemoveFailed(
                _logger,
                ex,
                key);
        }
    }

    /// <inheritdoc />
    public async Task RemoveByProjectionTypeAsync(
        string tenantId,
        string userId,
        string projectionType,
        CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(projectionType);

        // P1 — build the prefix directly from validated tenant/user. The previous
        // probe-key-and-IndexOf-":etag:" trick collapsed when userId/tenantId itself contained
        // the substring "etag" (e.g., userId == "etag" produced a tenant-only prefix and bled
        // across users in the same tenant). The probe also no-op'd silently on TryBuildKey
        // failure (cap=0, allowlist tightening, colon segments), losing the schema-mismatch
        // invalidation entirely.
        if (string.IsNullOrWhiteSpace(tenantId)
            || string.IsNullOrWhiteSpace(userId)) {
            // P14 — log a sanitized warning so a silent no-op cannot mask a stale-cache window.
            // Raw identifiers are not logged; we only signal that invalidation was skipped.
            FrontComposerHotPathLog.ETagFamilyInvalidationSegmentInvalid(_logger);
            return;
        }

        if (_options.CurrentValue.MaxETagCacheEntries <= 0) {
            // Cache disabled; nothing to invalidate.
            return;
        }

        string tenantUserPrefix;
        try {
            tenantUserPrefix = StorageKeys.BuildKey(tenantId, userId, "etag") + ":";
        }
        catch (System.ArgumentException) {
            // P14 / fail-closed — StorageKeys canonicalization NFC-normalizes the identity, which
            // throws ArgumentException for identifiers that pass the non-blank guard above but are
            // not valid Unicode (e.g. an unpaired surrogate). Mirror TryBuildKey's fail-closed catch
            // and skip invalidation with a sanitized warning rather than faulting the caller (an
            // uncaught throw out of this Fluxor effect path could drop the Blazor circuit).
            FrontComposerHotPathLog.ETagFamilyInvalidationCanonicalizationInvalid(_logger);
            return;
        }

        await RemoveByProjectionTypeCoreAsync(
            tenantUserPrefix,
            projectionType,
            cancellationToken).ConfigureAwait(false);
    }

    private async Task RemoveByProjectionTypeCoreAsync(
        string tenantUserPrefix,
        string projectionType,
        CancellationToken cancellationToken) {
        // DN2 — family invalidation. Read each tracked entry, match by stored discriminator,
        // and remove. We seed the LRU lazily so the first call after boot covers persisted
        // entries written by previous sessions.
        await EnsurePersistedLruSeededAsync(cancellationToken).ConfigureAwait(false);

        // Pre-built match-anchors for both lane shapes built by ETagCacheDiscriminator.
        string projectionPageAnchor = $"{ETagCacheDiscriminator.ProjectionPageLanePrefix}:{projectionType}:";
        string actionQueueCountAnchor = $"{ETagCacheDiscriminator.ActionQueueCountLanePrefix}:{projectionType}";

        // Snapshot to avoid mutating-during-enumeration. The work is bounded by MaxETagCacheEntries.
        string[] keys = [.. _lru.Keys];
        foreach (string key in keys) {
            cancellationToken.ThrowIfCancellationRequested();
            if (!key.StartsWith(tenantUserPrefix, StringComparison.Ordinal) || IsQuarantined(key)) {
                continue;
            }

            ETagCacheEntry? entry;
            try {
                entry = await _storage.GetAsync<ETagCacheEntry>(key, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) {
                throw;
            }
            catch (Exception ex) {
                FrontComposerHotPathLog.ETagFamilyInvalidationReadFailed(
                    _logger,
                    ex,
                    key);
                continue;
            }

            if (entry is null || string.IsNullOrEmpty(entry.Discriminator)) {
                continue;
            }

            bool matches = entry.Discriminator.StartsWith(projectionPageAnchor, StringComparison.Ordinal)
                || string.Equals(entry.Discriminator, actionQueueCountAnchor, StringComparison.Ordinal);
            if (!matches) {
                continue;
            }

            await RemoveAsync(key, cancellationToken).ConfigureAwait(false);
        }
    }

    private bool IsQuarantined(string key)
        => _lruSeedReadFailures.TryGetValue(key, out int failedReads) && failedReads >= MaxLruSeedReadAttempts;

    private bool TryTrackAccess(string key, long ticks) {
        lock (_lruSeedStateSync) {
            if (IsQuarantined(key)) {
                return false;
            }

            _lru[key] = ticks;
            return true;
        }
    }

    private async Task EnsurePersistedLruSeededAsync(CancellationToken cancellationToken) {
        if (Volatile.Read(ref _lruSeeded) != 0 || Volatile.Read(ref _disposed) != 0) {
            return;
        }

        await _lruSeedGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try {
            // Re-check after the gate is acquired: Dispose may have completed while this caller
            // waited, and seeding must not start afterwards.
            if (Volatile.Read(ref _lruSeeded) != 0 || Volatile.Read(ref _disposed) != 0) {
                return;
            }

            bool seeded = await TrySeedPersistedLruAsync(cancellationToken).ConfigureAwait(false);
            Volatile.Write(ref _lruSeeded, seeded ? 1 : 0);
        }
        catch (OperationCanceledException) {
            Volatile.Write(ref _lruSeeded, 0);
            throw;
        }
        finally {
            // The gate is deliberately never disposed, so releasing it is always safe.
            _ = _lruSeedGate.Release();
        }
    }

    private async Task<bool> TrySeedPersistedLruAsync(CancellationToken cancellationToken) {
        if (_pendingLruSeedReads is null) {
            IReadOnlyList<string> keys;
            try {
                keys = await _storage.GetKeysAsync(string.Empty, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) {
                throw;
            }
            catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
                FrontComposerHotPathLog.ETagLruEnumerationFailed(_logger, ex.GetType().Name);
                return false;
            }

            _pendingLruSeedReads = new();
            foreach (string key in keys) {
                if (key.Contains(":etag:", StringComparison.Ordinal) && _lruSeedReadFailures.TryAdd(key, 0)) {
                    _pendingLruSeedReads.Enqueue(key);
                }
            }
        }

        // The seed gate owns the queue. Attempt each pending key once per caller and leave
        // the current key at the head if cancellation interrupts its read.
        Queue<string> pendingReads = _pendingLruSeedReads;
        for (int remaining = pendingReads.Count; remaining > 0; remaining--) {
            cancellationToken.ThrowIfCancellationRequested();
            string key = pendingReads.Peek();
            if (!_lruSeedReadFailures.TryGetValue(key, out int failedReads)) {
                _ = pendingReads.Dequeue();
                continue;
            }

            bool retry = false;
            try {
                ETagCacheEntry? entry = await _storage.GetAsync<ETagCacheEntry>(key, cancellationToken).ConfigureAwait(false);
                if (entry is not null) {
                    long ticks = entry.LastAccessedUtcTicks > 0
                        ? entry.LastAccessedUtcTicks
                        : entry.CachedAtUtcTicks;
                    _ = _lru.TryAdd(key, ticks > 0 ? ticks : _time.GetUtcNow().UtcTicks);
                }

                _ = _lruSeedReadFailures.TryRemove(key, out _);
            }
            catch (Exception ex) when ((ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
                && !ExceptionGuard.IsFatal(ex)) {
                int nextFailedRead = failedReads + 1;
                lock (_lruSeedStateSync) {
                    if (_lruSeedReadFailures.TryUpdate(key, nextFailedRead, failedReads)) {
                        retry = nextFailedRead < MaxLruSeedReadAttempts;
                        if (!retry) {
                            _ = _lru.TryRemove(key, out _);
                        }
                    }
                }

                FrontComposerHotPathLog.ETagLruTimestampSeedFailed(_logger, key, ex.GetType().Name);
            }

            _ = pendingReads.Dequeue();
            if (retry) {
                pendingReads.Enqueue(key);
            }
        }

        if (pendingReads.Count != 0) {
            return false;
        }

        // The queue can be released while the failed-key quarantine remains active.
        _pendingLruSeedReads = null;
        return true;
    }

    private async Task EvictIfOverCapAsync(int cap, CancellationToken cancellationToken) {
        while (_lru.Count > cap) {
            string? oldestKey = null;
            long oldestTicks = long.MaxValue;
            foreach (KeyValuePair<string, long> kvp in _lru) {
                if (kvp.Value < oldestTicks) {
                    oldestTicks = kvp.Value;
                    oldestKey = kvp.Key;
                }
            }

            if (oldestKey is null || !_lru.TryRemove(oldestKey, out _)) {
                return;
            }

            try {
                await _storage.RemoveAsync(oldestKey, cancellationToken).ConfigureAwait(false);
            }
            catch (System.OperationCanceledException) {
                throw;
            }
            catch (System.Exception ex) {
                FrontComposerHotPathLog.ETagLruEvictionRemoveFailed(
                    _logger,
                    ex,
                    oldestKey);
            }
        }
    }

}
