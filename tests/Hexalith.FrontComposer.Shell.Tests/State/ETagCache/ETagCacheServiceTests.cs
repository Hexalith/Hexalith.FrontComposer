using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.Storage;
using Hexalith.FrontComposer.Shell.State.ETagCache;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.State.ETagCache;

/// <summary>
/// Story 5-2 T2 / T3 — fail-closed key construction, LRU eviction, format / payload version
/// diagnostic miss, and storage-failure-as-miss for the bounded ETag cache.
/// </summary>
public class ETagCacheServiceTests {
    [Fact]
    public void TryBuildKey_AcceptsValidTriple() {
        ETagCacheService cache = NewCache(out _);

        bool ok = cache.TryBuildKey("acme", "alice", "projection-page:Foo:s0-t25", out string key);

        ok.ShouldBeTrue();
        key.ShouldBe("acme:alice:etag:projection-page:Foo:s0-t25");
    }

    [Theory]
    [InlineData(null, "alice", "projection-page:Foo:s0-t25")]
    [InlineData("", "alice", "projection-page:Foo:s0-t25")]
    [InlineData("acme", null, "projection-page:Foo:s0-t25")]
    [InlineData("acme", "alice", null)]
    [InlineData("acme", "alice", "user-input:hostile")]
    public void TryBuildKey_RejectsInvalidIdentitiesOrDiscriminators(string? tenantId, string? userId, string? discriminator) {
        ETagCacheService cache = NewCache(out _);

        cache.TryBuildKey(tenantId, userId, discriminator, out _).ShouldBeFalse();
    }

    [Fact]
    public void TryBuildKey_CanonicalizesTenantAndUserSegments() {
        ETagCacheService cache = NewCache(out _);

        bool ok = cache.TryBuildKey(" ac:me ", " ALICE:OPS@Example.COM ", "projection-page:Foo:s0-t25", out string key);

        ok.ShouldBeTrue();
        key.ShouldBe("ac%3Ame:alice%3Aops%40example.com:etag:projection-page:Foo:s0-t25");
    }

    [Fact]
    public void TryBuildKey_ReturnsFalseWhenCacheDisabledByOption() {
        ETagCacheService cache = NewCache(out _, maxEntries: 0);

        cache.TryBuildKey("acme", "alice", "projection-page:Foo:s0-t25", out _).ShouldBeFalse();
    }

    [Fact]
    public async Task SetThenGet_RoundTripsEntryAndUpdatesLru() {
        ETagCacheService cache = NewCache(out _);
        const string key = "acme:alice:etag:projection-page:Foo:s0-t25";

        await cache.SetAsync(key, NewEntry(eTag: "\"v1\""), CancellationToken.None);
        ETagCacheEntry? loaded = await cache.TryGetAsync(key, expectedPayloadVersion: 1, CancellationToken.None);

        loaded.ShouldNotBeNull();
        loaded!.ETag.ShouldBe("\"v1\"");
        cache.TrackedKeyCount.ShouldBe(1);
    }

    [Fact]
    public async Task TryGet_TreatsMismatchedFormatVersionAsDiagnosticMiss() {
        ETagCacheService cache = NewCache(out InMemoryStorageService storage);
        const string key = "acme:alice:etag:projection-page:Foo:s0-t25";
        ETagCacheEntry forwardVersion = NewEntry(eTag: "\"v1\"") with { FormatVersion = ETagCacheEntry.CurrentFormatVersion + 5 };

        // Bypass SetAsync (which re-stamps FormatVersion) by writing directly through the storage.
        await storage.SetAsync(key, forwardVersion, CancellationToken.None);

        ETagCacheEntry? loaded = await cache.TryGetAsync(key, expectedPayloadVersion: 1, CancellationToken.None);

        loaded.ShouldBeNull();
    }

    [Fact]
    public async Task TryGet_TreatsLowerPayloadVersionAsDiagnosticMiss() {
        ETagCacheService cache = NewCache(out _);
        const string key = "acme:alice:etag:projection-page:Foo:s0-t25";
        await cache.SetAsync(key, NewEntry(eTag: "\"v1\"") with { PayloadVersion = 1 }, CancellationToken.None);

        ETagCacheEntry? loaded = await cache.TryGetAsync(key, expectedPayloadVersion: 5, CancellationToken.None);

        loaded.ShouldBeNull();
    }

    [Fact]
    public async Task SetAsync_EvictsOldestWhenOverCap() {
        ETagCacheService cache = NewCache(out _, maxEntries: 2);

        await cache.SetAsync("acme:alice:etag:projection-page:Foo:s0-t25", NewEntry(eTag: "\"a\""), CancellationToken.None);
        await cache.SetAsync("acme:alice:etag:projection-page:Foo:s25-t25", NewEntry(eTag: "\"b\""), CancellationToken.None);
        await cache.SetAsync("acme:alice:etag:projection-page:Foo:s50-t25", NewEntry(eTag: "\"c\""), CancellationToken.None);

        cache.TrackedKeyCount.ShouldBe(2);
    }

    [Fact]
    public async Task SetAsync_SeedsPersistedEntriesBeforeEnforcingCap() {
        InMemoryStorageService storage = new();
        await storage.SetAsync(
            "acme:alice:etag:projection-page:Foo:s0-t25",
            NewEntry(eTag: "\"a\"") with { CachedAtUtcTicks = 1, LastAccessedUtcTicks = 1 },
            CancellationToken.None);
        await storage.SetAsync(
            "acme:alice:etag:projection-page:Foo:s25-t25",
            NewEntry(eTag: "\"b\"") with { CachedAtUtcTicks = 2, LastAccessedUtcTicks = 2 },
            CancellationToken.None);

        ETagCacheService cache = new(
            storage,
            new TestOptionsMonitor(new FcShellOptions { MaxETagCacheEntries = 2 }),
            TimeProvider.System,
            NullLogger<ETagCacheService>.Instance);

        await cache.SetAsync(
            "acme:alice:etag:projection-page:Foo:s50-t25",
            NewEntry(eTag: "\"c\""),
            CancellationToken.None);

        cache.TrackedKeyCount.ShouldBe(2);
        ETagCacheEntry? oldest = await storage.GetAsync<ETagCacheEntry>(
            "acme:alice:etag:projection-page:Foo:s0-t25",
            CancellationToken.None);
        oldest.ShouldBeNull();
    }

    [Fact]
    public async Task SetAsync_WhenInitialSeedEnumerationFails_RetriesSeedingOnNextWrite() {
        FailingKeysStorage storage = new(failuresBeforeSuccess: 1);
        await storage.SetAsync(
            "acme:alice:etag:projection-page:Foo:s0-t25",
            NewEntry(eTag: "\"a\"") with { CachedAtUtcTicks = 1, LastAccessedUtcTicks = 1 },
            CancellationToken.None);
        ETagCacheService cache = new(
            storage,
            new TestOptionsMonitor(new FcShellOptions { MaxETagCacheEntries = 2 }),
            TimeProvider.System,
            NullLogger<ETagCacheService>.Instance);

        await cache.SetAsync(
            "acme:alice:etag:projection-page:Foo:s25-t25",
            NewEntry(eTag: "\"b\"") with { CachedAtUtcTicks = 2, LastAccessedUtcTicks = 2 },
            CancellationToken.None);
        await cache.SetAsync(
            "acme:alice:etag:projection-page:Foo:s50-t25",
            NewEntry(eTag: "\"c\"") with { CachedAtUtcTicks = 3, LastAccessedUtcTicks = 3 },
            CancellationToken.None);

        storage.GetKeysCalls.ShouldBe(2);
        ETagCacheEntry? oldest = await storage.GetAsync<ETagCacheEntry>(
            "acme:alice:etag:projection-page:Foo:s0-t25",
            CancellationToken.None);
        oldest.ShouldBeNull();
        cache.TrackedKeyCount.ShouldBe(2);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SetAsync_WhenOnePersistedKeyReadFails_StillSeedsRemainingKeys(bool storageCancels) {
        // H-F5 — a single corrupt/failing persisted entry must not strand the keys enumerated
        // after it outside LRU accounting; seeding skips the bad key but still tracks the rest.
        const string failingKey = "acme:alice:etag:projection-page:Foo:s0-t25";
        PartiallyFailingStorage storage = new(
            failingKey,
            createReadFailure: storageCancels ? static _ => new OperationCanceledException("storage timeout") : null);
        await storage.SetAsync(
            failingKey,
            NewEntry(eTag: "\"a\"") with { CachedAtUtcTicks = 1, LastAccessedUtcTicks = 1 },
            CancellationToken.None);
        await storage.SetAsync(
            "acme:alice:etag:projection-page:Foo:s1-t25",
            NewEntry(eTag: "\"b\"") with { CachedAtUtcTicks = 2, LastAccessedUtcTicks = 2 },
            CancellationToken.None);
        ETagCacheService cache = new(
            storage,
            new TestOptionsMonitor(new FcShellOptions { MaxETagCacheEntries = 10 }),
            TimeProvider.System,
            NullLogger<ETagCacheService>.Instance);

        await cache.SetAsync(
            "acme:alice:etag:projection-page:Foo:s2-t25",
            NewEntry(eTag: "\"c\"") with { CachedAtUtcTicks = 3, LastAccessedUtcTicks = 3 },
            CancellationToken.None);

        // s1 (readable persisted, enumerated after the failing s0) + s2 (just written) are tracked;
        // only the failing s0 is skipped. Before the fix the failing s0 aborted the whole seed pass.
        cache.TrackedKeyCount.ShouldBe(2);
    }

    [Fact]
    public async Task PersistentlyUnreadableSeedKeyStopsRetryingAfterThreeFailures()
    {
        const string unreadable = "acme:alice:etag:projection-page:Foo:s0-t25";
        const string readable = "acme:alice:etag:projection-page:Foo:s1-t25";
        const string otherUser = "acme:bob:etag:projection-page:Foo:s0-t25";
        const string newKey = "acme:bob:etag:projection-page:Foo:s1-t25";
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        PartiallyFailingStorage storage = new(unreadable);
        await storage.SetAsync(unreadable, NewEntry(eTag: "\"unreadable\""), cancellationToken);
        await storage.SetAsync(readable, NewEntry(eTag: "\"readable\""), cancellationToken);
        await storage.SetAsync(otherUser, NewEntry(eTag: "\"other-user\""), cancellationToken);
        using ETagCacheService cache = new(
            storage,
            new TestOptionsMonitor(new FcShellOptions { MaxETagCacheEntries = 10 }),
            TimeProvider.System,
            NullLogger<ETagCacheService>.Instance);

        for (int write = 0; write < 5; write++)
        {
            await cache.SetAsync(newKey, NewEntry(eTag: "\"new\""), cancellationToken);
        }

        storage.GetReadCalls(readable).ShouldBe(1);
        await cache.RemoveByProjectionTypeAsync("acme", "alice", "Foo", cancellationToken);

        storage.GetKeysCalls.ShouldBe(1);
        storage.GetReadCalls(unreadable).ShouldBe(3);
        (await storage.GetAsync<ETagCacheEntry>(readable, cancellationToken)).ShouldBeNull();
        (await storage.GetAsync<ETagCacheEntry>(otherUser, cancellationToken)).ShouldNotBeNull();

        storage.AllowFailingKeyReads();
        (await cache.TryGetAsync(unreadable, 1, cancellationToken)).ShouldBeNull();
        storage.GetReadCalls(unreadable).ShouldBe(3);
        (await storage.GetAsync<ETagCacheEntry>(unreadable, cancellationToken)).ShouldNotBeNull();

        storage.RejectRepairWrites = true;
        await cache.SetAsync(unreadable, NewEntry(eTag: "\"failed-repair\""), cancellationToken);
        (await cache.TryGetAsync(unreadable, 1, cancellationToken)).ShouldBeNull();

        storage.RejectRepairWrites = false;
        await cache.SetAsync(unreadable, NewEntry(eTag: "\"repaired\""), cancellationToken);
        ETagCacheEntry? repaired = await cache.TryGetAsync(unreadable, 1, cancellationToken);
        repaired.ShouldNotBeNull();
        repaired.ETag.ShouldBe("\"repaired\"");
    }

    [Fact]
    public async Task FamilyInvalidationRetriesAnUnreadableSeedKeyThatRecovers()
    {
        const string persisted = "acme:alice:etag:projection-page:Foo:s0-t25";
        const string newKey = "acme:bob:etag:projection-page:Foo:s0-t25";
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        PartiallyFailingStorage storage = new(persisted, failuresBeforeSuccess: 1);
        await storage.SetAsync(persisted, NewEntry(eTag: "\"existing\""), cancellationToken);
        using ETagCacheService cache = new(
            storage,
            new TestOptionsMonitor(new FcShellOptions { MaxETagCacheEntries = 10 }),
            TimeProvider.System,
            NullLogger<ETagCacheService>.Instance);

        await cache.SetAsync(newKey, NewEntry(eTag: "\"new\""), cancellationToken);
        storage.GetReadCalls(persisted).ShouldBe(1);

        await cache.RemoveByProjectionTypeAsync("acme", "alice", "Foo", cancellationToken);

        storage.GetKeysCalls.ShouldBe(1);
        (await storage.GetAsync<ETagCacheEntry>(persisted, cancellationToken)).ShouldBeNull();
        (await storage.GetAsync<ETagCacheEntry>(newKey, cancellationToken)).ShouldNotBeNull();
    }

    [Fact]
    public async Task CallerCancellationLeavesTheSeedAttemptPending()
    {
        const string persisted = "acme:alice:etag:projection-page:Foo:s0-t25";
        const string newKey = "acme:bob:etag:projection-page:Foo:s0-t25";
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        using CancellationTokenSource caller = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        PartiallyFailingStorage storage = new(
            persisted,
            failuresBeforeSuccess: 3,
            createReadFailure: token =>
            {
                if (token == caller.Token)
                {
                    caller.Cancel();
                }

                return new OperationCanceledException(token);
            });
        await storage.SetAsync(persisted, NewEntry(eTag: "\"existing\""), cancellationToken);
        using ETagCacheService cache = new(
            storage,
            new TestOptionsMonitor(new FcShellOptions { MaxETagCacheEntries = 10 }),
            TimeProvider.System,
            NullLogger<ETagCacheService>.Instance);

        await Should.ThrowAsync<OperationCanceledException>(
            () => cache.SetAsync(newKey, NewEntry(eTag: "\"cancelled\""), caller.Token));

        for (int write = 0; write < 3; write++)
        {
            await cache.SetAsync(newKey, NewEntry(eTag: "\"new\""), cancellationToken);
        }

        storage.GetKeysCalls.ShouldBe(1);
        storage.GetReadCalls(persisted).ShouldBe(4);
        (await cache.TryGetAsync(persisted, 1, cancellationToken)).ShouldNotBeNull();
    }

    [Fact]
    public async Task RemoveByProjectionTypeAsync_UsesCanonicalTenantUserPrefix() {
        ETagCacheService cache = NewCache(out InMemoryStorageService storage);
        cache.TryBuildKey(" ac:me ", " ALICE@Example.COM ", "projection-page:Foo:s0-t25", out string key).ShouldBeTrue();
        await cache.SetAsync(key, NewEntry(eTag: "\"v1\""), CancellationToken.None);

        await cache.RemoveByProjectionTypeAsync(" ac:me ", " ALICE@Example.COM ", "Foo", CancellationToken.None);

        ETagCacheEntry? loaded = await storage.GetAsync<ETagCacheEntry>(key, CancellationToken.None);
        loaded.ShouldBeNull();
    }

    [Fact]
    public async Task RemoveByProjectionTypeAsync_WhenIdentityFailsCanonicalization_SkipsWithoutThrowing() {
        // F2 — a non-blank identifier that is not valid Unicode (an unpaired surrogate) passes the
        // IsNullOrWhiteSpace guard but throws ArgumentException inside StorageKeys canonicalization
        // (NFC normalization). Family invalidation must degrade to a logged skip, mirroring
        // TryBuildKey's fail-closed catch, rather than faulting the caller.
        ETagCacheService cache = NewCache(out _);

        await Should.NotThrowAsync(() => cache.RemoveByProjectionTypeAsync(
            "acme\uD800", "alice", "Foo", CancellationToken.None));
    }

    [Fact]
    public void TryBuildKey_RejectsMalformedPrefixedDiscriminator() {
        ETagCacheService cache = NewCache(out _);

        cache.TryBuildKey("acme", "alice", "projection-page:Foo/Bar:s0-t25", out _).ShouldBeFalse();
    }

    [Fact]
    public async Task TryGet_ReturnsNullOnStorageReadFailure() {
        ThrowingStorage throwing = new();
        ETagCacheService cache = new(
            throwing,
            new TestOptionsMonitor(new FcShellOptions { MaxETagCacheEntries = 200 }),
            TimeProvider.System,
            NullLogger<ETagCacheService>.Instance);

        ETagCacheEntry? loaded = await cache.TryGetAsync("acme:alice:etag:projection-page:Foo:s0-t25", 1, CancellationToken.None);

        loaded.ShouldBeNull();
    }

    [Fact]
    public void Dispose_IsIdempotent() {
        // The service is registered as a scoped IDisposable; a container that disposes twice (or a
        // caller that disposes an already-disposed scope) must not see ObjectDisposedException from
        // the single-flight gate.
        ETagCacheService cache = NewCache(out _);

        Should.NotThrow(cache.Dispose);
        Should.NotThrow(cache.Dispose);
        Should.NotThrow(cache.Dispose);
    }

    [Fact]
    public async Task SetAsync_AfterDispose_DegradesToAnUnseededCacheInsteadOfThrowing() {
        // Story 11.21 CA1001/CA2213 — Dispose() releases the seeding gate. A write that races scope
        // teardown must still complete against storage and must not wait on (or dispose-fault) that
        // gate; the persisted-LRU seed is simply skipped.
        FailingKeysStorage storage = new(failuresBeforeSuccess: 0);
        ETagCacheService cache = new(
            storage,
            new TestOptionsMonitor(new FcShellOptions { MaxETagCacheEntries = 200 }),
            TimeProvider.System,
            NullLogger<ETagCacheService>.Instance);
        const string key = "acme:alice:etag:projection-page:Foo:s0-t25";

        cache.Dispose();

        await Should.NotThrowAsync(() => cache.SetAsync(key, NewEntry(eTag: "\"v1\""), CancellationToken.None));

        // Unseeded: the persisted-key enumeration that seeding performs was never attempted.
        storage.GetKeysCalls.ShouldBe(0);

        // The write itself still landed and the in-memory LRU still tracks it.
        cache.TrackedKeyCount.ShouldBe(1);
        (await storage.GetAsync<ETagCacheEntry>(key, CancellationToken.None)).ShouldNotBeNull();

        // Non-vacuous control: the same first write on a live instance does seed from storage.
        FailingKeysStorage liveStorage = new(failuresBeforeSuccess: 0);
        using ETagCacheService live = new(
            liveStorage,
            new TestOptionsMonitor(new FcShellOptions { MaxETagCacheEntries = 200 }),
            TimeProvider.System,
            NullLogger<ETagCacheService>.Instance);
        await live.SetAsync(key, NewEntry(eTag: "\"v1\""), CancellationToken.None);
        liveStorage.GetKeysCalls.ShouldBe(1);
    }

    [Fact]
    public async Task Dispose_DuringSeedOwnerAndQueuedWaiter_AllCallersSettle() {
        ContendedSeedStorage storage = new();
        ETagCacheService cache = new(
            storage,
            new TestOptionsMonitor(new FcShellOptions { MaxETagCacheEntries = 200 }),
            TimeProvider.System,
            NullLogger<ETagCacheService>.Instance);
        Task owner = cache.SetAsync(
            "acme:alice:etag:projection-page:Foo:s0-t25",
            NewEntry(eTag: "\"a\""),
            CancellationToken.None);
        await storage.SeedStarted.WaitAsync(TestContext.Current.CancellationToken);
        Task waiter = cache.SetAsync(
            "acme:alice:etag:projection-page:Foo:s25-t25",
            NewEntry(eTag: "\"b\""),
            CancellationToken.None);

        cache.Dispose();
        storage.ReleaseSeed();

        await Task.WhenAll(owner, waiter).WaitAsync(TestContext.Current.CancellationToken);
        cache.TrackedKeyCount.ShouldBe(2);
    }

    private static ETagCacheService NewCache(out InMemoryStorageService storage, int maxEntries = 200) {
        storage = new InMemoryStorageService();
        TestOptionsMonitor monitor = new(new FcShellOptions { MaxETagCacheEntries = maxEntries });
        return new ETagCacheService(storage, monitor, TimeProvider.System, NullLogger<ETagCacheService>.Instance);
    }

    private static ETagCacheEntry NewEntry(string eTag) => new(
        ETag: eTag,
        Payload: "{\"payload\":[]}",
        CachedAtUtcTicks: 1,
        LastAccessedUtcTicks: 1,
        FormatVersion: ETagCacheEntry.CurrentFormatVersion,
        PayloadVersion: 1,
        Discriminator: "projection-page:Foo:s0-t25");

    private sealed class TestOptionsMonitor(FcShellOptions value) : IOptionsMonitor<FcShellOptions> {
        public FcShellOptions CurrentValue => value;
        public FcShellOptions Get(string? name) => value;
        public IDisposable? OnChange(System.Action<FcShellOptions, string?> listener) => null;
    }

    private sealed class ThrowingStorage : IStorageService {
        public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
            => throw new System.InvalidOperationException("storage unavailable");

        public Task SetAsync<T>(string key, T value, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<System.Collections.Generic.IReadOnlyList<string>> GetKeysAsync(string prefix, CancellationToken cancellationToken = default)
            => Task.FromResult<System.Collections.Generic.IReadOnlyList<string>>(System.Array.Empty<string>());

        public Task FlushAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FailingKeysStorage(int failuresBeforeSuccess) : IStorageService {
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, object> _store = new(System.StringComparer.Ordinal);
        private int _remainingFailures = failuresBeforeSuccess;
        private int _getKeysCalls;

        public int GetKeysCalls => System.Threading.Volatile.Read(ref _getKeysCalls);

        public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) {
            if (_store.TryGetValue(key, out object? value)) {
                return Task.FromResult((T?)value);
            }

            return Task.FromResult<T?>(default);
        }

        public Task SetAsync<T>(string key, T value, CancellationToken cancellationToken = default) {
            _store[key] = value!;
            return Task.CompletedTask;
        }

        public Task RemoveAsync(string key, CancellationToken cancellationToken = default) {
            _ = _store.TryRemove(key, out _);
            return Task.CompletedTask;
        }

        public Task<System.Collections.Generic.IReadOnlyList<string>> GetKeysAsync(string prefix, CancellationToken cancellationToken = default) {
            _ = System.Threading.Interlocked.Increment(ref _getKeysCalls);
            if (System.Threading.Interlocked.Decrement(ref _remainingFailures) >= 0) {
                throw new System.InvalidOperationException("enumeration unavailable");
            }

            System.Collections.Generic.IReadOnlyList<string> keys = _store.Keys
                .Where(key => key.StartsWith(prefix, System.StringComparison.Ordinal))
                .ToArray();
            return Task.FromResult(keys);
        }

        public Task FlushAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class PartiallyFailingStorage(
        string failingKey,
        int failuresBeforeSuccess = int.MaxValue,
        Func<CancellationToken, Exception>? createReadFailure = null) : IStorageService {
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, object> _store = new(StringComparer.Ordinal);
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> _readCalls = new(StringComparer.Ordinal);
        private int _remainingFailures = failuresBeforeSuccess;
        private int _getKeysCalls;

        public int GetKeysCalls => Volatile.Read(ref _getKeysCalls);

        public bool RejectRepairWrites { get; set; }

        public int GetReadCalls(string key) => _readCalls.GetValueOrDefault(key);

        public void AllowFailingKeyReads() => Volatile.Write(ref _remainingFailures, 0);

        public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) {
            _ = _readCalls.AddOrUpdate(key, 1, static (_, count) => count + 1);
            if (string.Equals(key, failingKey, StringComparison.Ordinal) && Interlocked.Decrement(ref _remainingFailures) >= 0) {
                throw createReadFailure?.Invoke(cancellationToken) ?? new InvalidOperationException("unreadable entry");
            }

            return _store.TryGetValue(key, out object? value)
                ? Task.FromResult((T?)value)
                : Task.FromResult<T?>(default);
        }

        public Task SetAsync<T>(string key, T value, CancellationToken cancellationToken = default) {
            if (RejectRepairWrites && string.Equals(key, failingKey, StringComparison.Ordinal)) {
                throw new InvalidOperationException("write unavailable");
            }

            _store[key] = value!;
            return Task.CompletedTask;
        }

        public Task RemoveAsync(string key, CancellationToken cancellationToken = default) {
            _ = _store.TryRemove(key, out _);
            return Task.CompletedTask;
        }

        public Task<System.Collections.Generic.IReadOnlyList<string>> GetKeysAsync(string prefix, CancellationToken cancellationToken = default) {
            _ = Interlocked.Increment(ref _getKeysCalls);

            // Enumerate in ordinal order so the failing key is returned before the readable ones,
            // deterministically pinning the "keep seeding after a failure" behavior.
            System.Collections.Generic.IReadOnlyList<string> keys = _store.Keys
                .Where(key => key.StartsWith(prefix, System.StringComparison.Ordinal))
                .OrderBy(key => key, System.StringComparer.Ordinal)
                .ToArray();
            return Task.FromResult(keys);
        }

        public Task FlushAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class ContendedSeedStorage : IStorageService {
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, object> _store = new(System.StringComparer.Ordinal);
        private readonly TaskCompletionSource _seedRelease = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _seedStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task SeedStarted => _seedStarted.Task;

        public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
            => _store.TryGetValue(key, out object? value)
                ? Task.FromResult((T?)value)
                : Task.FromResult<T?>(default);

        public Task SetAsync<T>(string key, T value, CancellationToken cancellationToken = default) {
            _store[key] = value!;
            return Task.CompletedTask;
        }

        public Task RemoveAsync(string key, CancellationToken cancellationToken = default) {
            _ = _store.TryRemove(key, out _);
            return Task.CompletedTask;
        }

        public async Task<System.Collections.Generic.IReadOnlyList<string>> GetKeysAsync(
            string prefix,
            CancellationToken cancellationToken = default) {
            _ = _seedStarted.TrySetResult();
            await _seedRelease.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            return _store.Keys
                .Where(key => key.StartsWith(prefix, System.StringComparison.Ordinal))
                .ToArray();
        }

        public Task FlushAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void ReleaseSeed() => _ = _seedRelease.TrySetResult();
    }
}
