using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace Hexalith.FrontComposer.Shell.State.CommandPalette;

/// <summary>
/// Resolves projection type names emitted by the registry into runtime <see cref="Type"/>
/// instances for the optional badge-count contract.
/// </summary>
internal static class ProjectionTypeResolver
{
    /// <summary>
    /// Maximum number of distinct unresolved type names cached for the current assembly-load
    /// generation before oldest entries are evicted.
    /// </summary>
    internal const int MaxNegativeCacheEntries = 512;

    private static readonly ProjectionTypeLookupCache _cache = new(ResolveCore, MaxNegativeCacheEntries);

    static ProjectionTypeResolver()
    {
        // Invalidate cached misses whenever a new assembly enters the AppDomain so plug-in,
        // lazy-loaded, or hot-reloaded adopter assemblies become visible without a restart.
        AppDomain.CurrentDomain.AssemblyLoad += static (_, _) => _cache.NotifyAssemblyLoaded();
    }

    /// <summary>
    /// Gets the current assembly-load generation observed by the resolver.
    /// </summary>
    internal static long AssemblyLoadGeneration => _cache.AssemblyLoadGeneration;

    /// <summary>
    /// Gets the number of active negative-lookup entries cached for the current assembly-load
    /// generation.
    /// </summary>
    internal static int NegativeCacheCount => _cache.NegativeCacheCount;

    /// <summary>
    /// Advances the assembly-load generation, invalidating cached negative lookups.
    /// </summary>
    internal static void NotifyAssemblyLoaded() => _cache.NotifyAssemblyLoaded();

    /// <summary>
    /// Resolves a projection type name by scanning the already-loaded application assemblies.
    /// </summary>
    /// <param name="typeName">The fully qualified projection type name.</param>
    /// <returns>The resolved runtime type when available; otherwise <see langword="null"/>.</returns>
    public static Type? Resolve(string? typeName) => _cache.Resolve(typeName);

    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2057:Unrecognized value passed to the parameter 'typeName' of method 'System.Type.GetType(String, Boolean)'. It's not possible to guarantee the availability of the target type.",
        Justification = "Badge lookup is optional and fail-open. The registry emits source-generated projection type names for app-owned types; unresolved names simply produce null and suppress the badge.")]
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2026:Members attributed with 'RequiresUnreferencedCodeAttribute' require dynamic access otherwise can break functionality when trimming application code.",
        Justification = "Scanning loaded assemblies is only used for the optional badge contract. If trimming removes a projection type, the palette intentionally degrades to no badge rather than failing.")]
    private static Type? ResolveCore(string typeName) {
        Type? resolved = null;
        try {
            resolved = Type.GetType(typeName, throwOnError: false);
        }
        catch (TypeLoadException) { }
        catch (FileLoadException) { }
        catch (BadImageFormatException) { }

        if (resolved is not null) {
            return resolved;
        }

        // Pass-5 P8 — snapshot to avoid enumerator-modified exceptions when an assembly loads
        // concurrently during the scan (hot-reload, lazy MEF, dynamic plugin load).
        Assembly[] snapshot = AppDomain.CurrentDomain.GetAssemblies();
        foreach (Assembly assembly in snapshot) {
            try {
                resolved = assembly.GetType(typeName, throwOnError: false, ignoreCase: false);
            }
            catch (TypeLoadException) { continue; }
            catch (FileLoadException) { continue; }
            catch (BadImageFormatException) { continue; }
            catch (NotSupportedException) { continue; } // Dynamic assemblies don't support GetType.

            if (resolved is not null) {
                return resolved;
            }
        }

        return null;
    }
}
