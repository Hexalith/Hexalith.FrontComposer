using System.Collections.Concurrent;

namespace Hexalith.FrontComposer.Shell.State.CommandPalette;

/// <summary>
/// Thread-safe positive and bounded negative lookup cache for projection type names,
/// invalidating cached misses whenever the observed assembly-load generation advances.
/// </summary>
internal sealed class ProjectionTypeLookupCache
{
    private readonly Func<string, Type?> _resolveCore;
    private readonly int _maxNegativeEntries;
    private readonly ConcurrentDictionary<string, Type> _positiveCache = new(StringComparer.Ordinal);
    private readonly HashSet<string> _negativeCache = new(StringComparer.Ordinal);
    private readonly Queue<string> _negativeCacheOrder = new();
    private readonly Lock _negativeCacheSync = new();
    private long _assemblyLoadGeneration;
    private long _negativeCacheGeneration;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProjectionTypeLookupCache"/> class.
    /// </summary>
    /// <param name="resolveCore">Delegate invoked to resolve a type name on cache miss.</param>
    /// <param name="maxNegativeEntries">Maximum number of distinct misses cached per generation.</param>
    public ProjectionTypeLookupCache(Func<string, Type?> resolveCore, int maxNegativeEntries)
    {
        ArgumentNullException.ThrowIfNull(resolveCore);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxNegativeEntries);

        _resolveCore = resolveCore;
        _maxNegativeEntries = maxNegativeEntries;
    }

    /// <summary>
    /// Gets the current assembly-load generation observed by this cache.
    /// </summary>
    public long AssemblyLoadGeneration => Volatile.Read(ref _assemblyLoadGeneration);

    /// <summary>
    /// Gets the number of active negative-lookup entries cached for the current assembly-load
    /// generation.
    /// </summary>
    public int NegativeCacheCount
    {
        get
        {
            lock (_negativeCacheSync)
            {
                return _negativeCacheGeneration < Volatile.Read(ref _assemblyLoadGeneration)
                    ? 0
                    : _negativeCache.Count;
            }
        }
    }

    /// <summary>
    /// Advances the assembly-load generation without acquiring locks so it can be called safely
    /// from <see cref="AppDomain.AssemblyLoad"/> callbacks.
    /// </summary>
    public void NotifyAssemblyLoaded() => _ = Interlocked.Increment(ref _assemblyLoadGeneration);

    /// <summary>
    /// Resolves a projection type name using the positive cache, generation-scoped negative cache,
    /// and underlying resolver delegate.
    /// </summary>
    /// <param name="typeName">The fully qualified projection type name.</param>
    /// <returns>The resolved runtime type when available; otherwise <see langword="null"/>.</returns>
    public Type? Resolve(string? typeName)
    {
        if (string.IsNullOrWhiteSpace(typeName))
        {
            return null;
        }

        if (_positiveCache.TryGetValue(typeName, out Type? cached))
        {
            return cached;
        }

        if (TryGetCachedMiss(typeName, out long scanGeneration))
        {
            return null;
        }

        Type? resolved = _resolveCore(typeName);
        if (resolved is not null)
        {
            // Pass-5 P9 — atomic add preserves the first writer's result under concurrent resolves.
            _ = _positiveCache.TryAdd(typeName, resolved);
            return resolved;
        }

        // Only cache the miss if no assembly loaded since before the scan started.
        if (Volatile.Read(ref _assemblyLoadGeneration) == scanGeneration)
        {
            RecordMiss(typeName, scanGeneration);
        }

        return null;
    }

    private bool TryGetCachedMiss(string typeName, out long scanGeneration)
    {
        lock (_negativeCacheSync)
        {
            long latestGeneration = Volatile.Read(ref _assemblyLoadGeneration);
            if (_negativeCacheGeneration < latestGeneration)
            {
                _negativeCache.Clear();
                _negativeCacheOrder.Clear();
                _negativeCacheGeneration = latestGeneration;
            }

            scanGeneration = latestGeneration;
            return _negativeCache.Contains(typeName);
        }
    }

    private void RecordMiss(string typeName, long scanGeneration)
    {
        lock (_negativeCacheSync)
        {
            if (Volatile.Read(ref _assemblyLoadGeneration) != scanGeneration || _positiveCache.ContainsKey(typeName))
            {
                return;
            }

            if (_negativeCacheGeneration < scanGeneration)
            {
                _negativeCache.Clear();
                _negativeCacheOrder.Clear();
                _negativeCacheGeneration = scanGeneration;
            }

            if (_negativeCache.Contains(typeName))
            {
                return;
            }

            while (_negativeCache.Count >= _maxNegativeEntries && _negativeCacheOrder.Count > 0)
            {
                string oldest = _negativeCacheOrder.Dequeue();
                _ = _negativeCache.Remove(oldest);
            }

            if (_negativeCache.Add(typeName))
            {
                _negativeCacheOrder.Enqueue(typeName);
            }
        }
    }
}
