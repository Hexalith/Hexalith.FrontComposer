using System.Globalization;
using System.Reflection;
using System.Reflection.Emit;

using Hexalith.FrontComposer.Shell.State.CommandPalette;

using NUlid;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.State.CommandPalette;

public sealed class ProjectionTypeResolverTests
{
    [Fact]
    public void ConstructorRejectsInvalidArguments()
    {
        _ = Should.Throw<ArgumentNullException>(() => new ProjectionTypeLookupCache(null!, 8));
        _ = Should.Throw<ArgumentOutOfRangeException>(() => new ProjectionTypeLookupCache(static _ => null, 0));
        _ = Should.Throw<ArgumentOutOfRangeException>(() => new ProjectionTypeLookupCache(static _ => null, -5));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    public void ResolveNullOrWhitespaceReturnsNullWithoutScanning(string? typeName)
    {
        int scanCount = 0;
        var cache = new ProjectionTypeLookupCache(
            _ =>
            {
                Interlocked.Increment(ref scanCount);
                return typeof(string);
            },
            maxNegativeEntries: 16);

        cache.Resolve(typeName).ShouldBeNull();
        scanCount.ShouldBe(0);
        cache.NegativeCacheCount.ShouldBe(0);
        ProjectionTypeResolver.Resolve(typeName).ShouldBeNull();
    }

    [Fact]
    public void ResolvePositiveHitCachesResultWithoutRescanning()
    {
        int scanCount = 0;
        var cache = new ProjectionTypeLookupCache(
            typeName =>
            {
                _ = Interlocked.Increment(ref scanCount);
                return string.Equals(typeName, "Known.Projection", StringComparison.Ordinal)
                    ? typeof(string)
                    : null;
            },
            maxNegativeEntries: 16);

        cache.Resolve("Known.Projection").ShouldBe(typeof(string));
        cache.Resolve("Known.Projection").ShouldBe(typeof(string));

        // Positive entries stay cached across assembly loads.
        cache.NotifyAssemblyLoaded();
        cache.Resolve("Known.Projection").ShouldBe(typeof(string));

        scanCount.ShouldBe(1);
        cache.NegativeCacheCount.ShouldBe(0);
    }

    [Fact]
    public void ResolveRepeatedMissHitsNegativeCacheWithoutRescanning()
    {
        int scanCount = 0;
        var cache = new ProjectionTypeLookupCache(
            _ =>
            {
                Interlocked.Increment(ref scanCount);
                return null;
            },
            maxNegativeEntries: 16);

        cache.Resolve("Missing.Projection").ShouldBeNull();
        cache.Resolve("Missing.Projection").ShouldBeNull();
        cache.Resolve("Missing.Projection").ShouldBeNull();

        scanCount.ShouldBe(1);
        cache.NegativeCacheCount.ShouldBe(1);
    }

    [Fact]
    public void NotifyAssemblyLoadedInvalidatesNegativeCacheAndResolvesNewlyAvailableType()
    {
        int scanCount = 0;
        bool pluginLoaded = false;
        var cache = new ProjectionTypeLookupCache(
            typeName =>
            {
                _ = Interlocked.Increment(ref scanCount);
                return pluginLoaded && string.Equals(typeName, "Plugin.LazyProjection", StringComparison.Ordinal)
                    ? typeof(int)
                    : null;
            },
            maxNegativeEntries: 16);

        cache.Resolve("Plugin.LazyProjection").ShouldBeNull();
        cache.Resolve("Plugin.LazyProjection").ShouldBeNull();
        scanCount.ShouldBe(1);
        cache.NegativeCacheCount.ShouldBe(1);

        pluginLoaded = true;
        cache.NotifyAssemblyLoaded();
        cache.NegativeCacheCount.ShouldBe(0);

        cache.Resolve("Plugin.LazyProjection").ShouldBe(typeof(int));
        cache.Resolve("Plugin.LazyProjection").ShouldBe(typeof(int));
        scanCount.ShouldBe(2);
        cache.NegativeCacheCount.ShouldBe(0);
    }

    [Fact]
    public void AssemblyLoadDuringActiveScanDoesNotCacheStaleMiss()
    {
        int scanCount = 0;
        ProjectionTypeLookupCache? cache = null;
        cache = new ProjectionTypeLookupCache(
            _ =>
            {
                int currentScan = Interlocked.Increment(ref scanCount);
                if (currentScan == 1)
                {
                    // Simulate an assembly loading while the first scan was inspecting a stale snapshot.
                    cache!.NotifyAssemblyLoaded();
                    return null;
                }

                return typeof(decimal);
            },
            maxNegativeEntries: 16);

        cache.Resolve("Racy.LazyProjection").ShouldBeNull();
        cache.NegativeCacheCount.ShouldBe(0);
        scanCount.ShouldBe(1);

        // Next lookup must rescan and resolve the newly loaded type immediately.
        cache.Resolve("Racy.LazyProjection").ShouldBe(typeof(decimal));
        scanCount.ShouldBe(2);
    }

    [Fact]
    public void NegativeCacheEnforcesUpperBoundWithFifoEviction()
    {
        int scanCount = 0;
        var cache = new ProjectionTypeLookupCache(
            _ =>
            {
                Interlocked.Increment(ref scanCount);
                return null;
            },
            maxNegativeEntries: 4);

        for (int i = 0; i < 4; i++)
        {
            cache.Resolve(string.Create(CultureInfo.InvariantCulture, $"Missing.Type.{i}")).ShouldBeNull();
        }

        scanCount.ShouldBe(4);
        cache.NegativeCacheCount.ShouldBe(4);

        // Existing entry hits negative cache without rescanning.
        cache.Resolve("Missing.Type.0").ShouldBeNull();
        scanCount.ShouldBe(4);

        // 5th distinct miss evicts oldest ("Missing.Type.0") and keeps count bounded at 4.
        cache.Resolve("Missing.Type.4").ShouldBeNull();
        scanCount.ShouldBe(5);
        cache.NegativeCacheCount.ShouldBe(4);

        // Entries 1..4 remain cached.
        for (int i = 1; i <= 4; i++)
        {
            cache.Resolve(string.Create(CultureInfo.InvariantCulture, $"Missing.Type.{i}")).ShouldBeNull();
        }

        scanCount.ShouldBe(5);

        // Entry 0 was evicted, so resolving it triggers a fresh scan and keeps count at 4.
        cache.Resolve("Missing.Type.0").ShouldBeNull();
        scanCount.ShouldBe(6);
        cache.NegativeCacheCount.ShouldBe(4);
    }

    [Fact]
    public void NegativeCacheRemainsBoundedUnderHighCardinalityMissBurst()
    {
        var cache = new ProjectionTypeLookupCache(
            static _ => null,
            ProjectionTypeResolver.MaxNegativeCacheEntries);

        int burstCount = ProjectionTypeResolver.MaxNegativeCacheEntries * 4;
        for (int i = 0; i < burstCount; i++)
        {
            cache.Resolve(string.Create(CultureInfo.InvariantCulture, $"Unknown.Burst.Type.{i}")).ShouldBeNull();
        }

        cache.NegativeCacheCount.ShouldBe(ProjectionTypeResolver.MaxNegativeCacheEntries);
    }

    [Fact]
    public async Task ConcurrentLookupsAndAssemblyLoadNotificationsRemainThreadSafeAndBounded()
    {
        const int maxNegativeEntries = 32;
        int dynamicAvailable = 0;
        var cache = new ProjectionTypeLookupCache(
            typeName =>
            {
                if (string.Equals(typeName, "Known.Concurrent", StringComparison.Ordinal))
                {
                    return typeof(string);
                }

                if (Volatile.Read(ref dynamicAvailable) != 0
                    && string.Equals(typeName, "Dynamic.Concurrent", StringComparison.Ordinal))
                {
                    return typeof(long);
                }

                return null;
            },
            maxNegativeEntries);

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Task[] workers = new Task[8];
        for (int workerIndex = 0; workerIndex < workers.Length; workerIndex++)
        {
            int capturedWorker = workerIndex;
            workers[workerIndex] = Task.Run(
                () =>
                {
                    for (int iteration = 0; iteration < 250; iteration++)
                    {
                        cache.Resolve("Known.Concurrent").ShouldBe(typeof(string));
                        _ = cache.Resolve(string.Create(CultureInfo.InvariantCulture, $"Missing.Shared.{iteration % 16}"));
                        _ = cache.Resolve(string.Create(CultureInfo.InvariantCulture, $"Missing.Unique.{capturedWorker}.{iteration}"));
                        _ = cache.Resolve("Dynamic.Concurrent");

                        if (iteration % 25 == 0)
                        {
                            cache.NotifyAssemblyLoaded();
                        }

                        cache.NegativeCacheCount.ShouldBeLessThanOrEqualTo(maxNegativeEntries);
                    }
                },
                cancellationToken);
        }

        await Task.WhenAll(workers);

        cache.NegativeCacheCount.ShouldBeLessThanOrEqualTo(maxNegativeEntries);

        _ = Interlocked.Exchange(ref dynamicAvailable, 1);
        cache.NotifyAssemblyLoaded();
        cache.Resolve("Dynamic.Concurrent").ShouldBe(typeof(long));
    }

    [Fact]
    public void StaticResolverResolvesKnownTypeAndInvalidatesMissOnRealAssemblyLoad()
    {
        ProjectionTypeResolver.Resolve(typeof(string).FullName).ShouldBe(typeof(string));

        string suffix = Ulid.NewUlid().ToString();
        string dynamicTypeName = $"Hexalith.FrontComposer.Shell.Tests.Dynamic.LateLoadedProjection{suffix}";

        // First lookup misses and records a negative entry for the current AppDomain generation.
        ProjectionTypeResolver.Resolve(dynamicTypeName).ShouldBeNull();
        long generationBeforeLoad = ProjectionTypeResolver.AssemblyLoadGeneration;

        // Emit and load a real runtime assembly defining the previously missing type.
        var assemblyName = new AssemblyName($"HexalithFrontComposerLateLoadTest{suffix}");
        var persistedAssembly = new PersistedAssemblyBuilder(assemblyName, typeof(object).Assembly);
        ModuleBuilder moduleBuilder = persistedAssembly.DefineDynamicModule(assemblyName.Name!);
        TypeBuilder typeBuilder = moduleBuilder.DefineType(
            dynamicTypeName,
            TypeAttributes.Public | TypeAttributes.Class | TypeAttributes.Sealed);
        _ = typeBuilder.CreateType();

        using var peStream = new MemoryStream();
        persistedAssembly.Save(peStream);
        Assembly loadedAssembly = Assembly.Load(peStream.ToArray());

        loadedAssembly.ShouldNotBeNull();
        ProjectionTypeResolver.AssemblyLoadGeneration.ShouldBeGreaterThan(generationBeforeLoad);

        Type? resolved = ProjectionTypeResolver.Resolve(dynamicTypeName);
        resolved.ShouldNotBeNull();
        resolved.FullName.ShouldBe(dynamicTypeName);
        resolved.Assembly.ShouldBe(loadedAssembly);
    }
}
