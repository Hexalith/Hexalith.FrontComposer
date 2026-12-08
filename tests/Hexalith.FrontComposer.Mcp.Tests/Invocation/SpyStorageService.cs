using Hexalith.FrontComposer.Contracts.Storage;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Storage seam spy covering <see cref="IStorageService"/> reads, writes, removals, and flushes.
/// </summary>
internal sealed class SpyStorageService : IStorageService
{
    private int _getCount;
    private int _getKeysCount;
    private int _setCount;
    private int _removeCount;
    private int _flushCount;

    /// <summary>Gets the number of <see cref="GetAsync{T}"/> calls observed.</summary>
    internal int GetCount => Volatile.Read(ref _getCount);

    /// <summary>Gets the number of <see cref="GetKeysAsync"/> calls observed.</summary>
    internal int GetKeysCount => Volatile.Read(ref _getKeysCount);

    /// <summary>Gets the number of <see cref="SetAsync{T}"/> calls observed.</summary>
    internal int SetCount => Volatile.Read(ref _setCount);

    /// <summary>Gets the number of <see cref="RemoveAsync"/> calls observed.</summary>
    internal int RemoveCount => Volatile.Read(ref _removeCount);

    /// <summary>Gets the number of <see cref="FlushAsync"/> calls observed.</summary>
    internal int FlushCount => Volatile.Read(ref _flushCount);

    /// <summary>Gets the total number of storage operations observed.</summary>
    internal int TotalCallCount => GetCount + GetKeysCount + SetCount + RemoveCount + FlushCount;

    /// <summary>Resets all recorded storage operation counters.</summary>
    internal void Reset()
    {
        Interlocked.Exchange(ref _getCount, 0);
        Interlocked.Exchange(ref _getKeysCount, 0);
        Interlocked.Exchange(ref _setCount, 0);
        Interlocked.Exchange(ref _removeCount, 0);
        Interlocked.Exchange(ref _flushCount, 0);
    }

    /// <inheritdoc />
    public Task FlushAsync(CancellationToken cancellationToken = default)
    {
        _ = Interlocked.Increment(ref _flushCount);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        _ = Interlocked.Increment(ref _getCount);
        return Task.FromResult<T?>(default);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> GetKeysAsync(string prefix, CancellationToken cancellationToken = default)
    {
        _ = Interlocked.Increment(ref _getKeysCount);
        return Task.FromResult<IReadOnlyList<string>>([]);
    }

    /// <inheritdoc />
    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        _ = Interlocked.Increment(ref _removeCount);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task SetAsync<T>(string key, T value, CancellationToken cancellationToken = default)
    {
        _ = Interlocked.Increment(ref _setCount);
        return Task.CompletedTask;
    }
}
