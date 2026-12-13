using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.Loader;

namespace Hexalith.FrontComposer.Mcp.Invocation;

/// <summary>
/// Resolves runtime command and projection <see cref="Type"/> definitions across explicitly
/// configured manifest assemblies, the current <see cref="AppDomain"/>, and loaded
/// <see cref="AssemblyLoadContext"/> instances without retaining strong references to
/// collectible contexts or assemblies.
/// </summary>
internal static class McpRuntimeTypeResolver
{
    /// <summary>
    /// Resolves <paramref name="typeName"/> or throws a fail-closed
    /// <see cref="FrontComposerMcpException"/> with <see cref="FrontComposerMcpFailureCategory.UnsupportedSchema"/>.
    /// </summary>
    /// <param name="typeName">The full or assembly-qualified runtime type name to resolve.</param>
    /// <param name="manifestAssemblies">Explicitly configured manifest assemblies searched before ambient discovery.</param>
    /// <returns>The resolved runtime <see cref="Type"/>.</returns>
    internal static Type ResolveOrThrow(string? typeName, IEnumerable<Assembly>? manifestAssemblies)
        => TryResolve(typeName, manifestAssemblies, out Type? resolvedType)
            ? resolvedType
            : throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.UnsupportedSchema);

    /// <summary>
    /// Attempts to resolve <paramref name="typeName"/> using the precedence order:
    /// <see cref="Type.GetType(string, bool, bool)"/>, <paramref name="manifestAssemblies"/>,
    /// <see cref="AppDomain.CurrentDomain"/> assemblies, and loaded <see cref="AssemblyLoadContext.All"/> contexts.
    /// </summary>
    /// <param name="typeName">The full or assembly-qualified runtime type name to resolve.</param>
    /// <param name="manifestAssemblies">Explicitly configured manifest assemblies searched before ambient discovery.</param>
    /// <param name="resolvedType">When this method returns <see langword="true"/>, the resolved runtime type.</param>
    /// <returns><see langword="true"/> if the type was resolved; otherwise <see langword="false"/>.</returns>
    internal static bool TryResolve(
        string? typeName,
        IEnumerable<Assembly>? manifestAssemblies,
        [NotNullWhen(true)] out Type? resolvedType)
        => TryResolve(
            typeName,
            manifestAssemblies,
            static () => AppDomain.CurrentDomain.GetAssemblies(),
            static () => AssemblyLoadContext.All,
            out resolvedType);

    /// <summary>
    /// Attempts to resolve <paramref name="typeName"/> using explicit assembly and load-context providers.
    /// </summary>
    /// <param name="typeName">The full or assembly-qualified runtime type name to resolve.</param>
    /// <param name="manifestAssemblies">Explicitly configured manifest assemblies searched before ambient discovery.</param>
    /// <param name="appDomainAssembliesProvider">Supplies assemblies currently known to the process <see cref="AppDomain"/>.</param>
    /// <param name="loadContextsProvider">Supplies loaded <see cref="AssemblyLoadContext"/> instances to inspect.</param>
    /// <param name="resolvedType">When this method returns <see langword="true"/>, the resolved runtime type.</param>
    /// <returns><see langword="true"/> if the type was resolved; otherwise <see langword="false"/>.</returns>
    internal static bool TryResolve(
        string? typeName,
        IEnumerable<Assembly>? manifestAssemblies,
        Func<IEnumerable<Assembly>> appDomainAssembliesProvider,
        Func<IEnumerable<AssemblyLoadContext>> loadContextsProvider,
        [NotNullWhen(true)] out Type? resolvedType)
    {
        ArgumentNullException.ThrowIfNull(appDomainAssembliesProvider);
        ArgumentNullException.ThrowIfNull(loadContextsProvider);

        if (string.IsNullOrWhiteSpace(typeName))
        {
            resolvedType = null;
            return false;
        }

        Type? direct = TryGetTypeDirect(typeName);
        if (direct is not null)
        {
            resolvedType = direct;
            return true;
        }

        // Keep visited assembly references strictly scoped to this call so collectible
        // AssemblyLoadContext instances and their assemblies remain unloadable.
        HashSet<Assembly> visited = [];

        Type? fromManifests = TryResolveFromAssemblies(manifestAssemblies, typeName, visited);
        if (fromManifests is not null)
        {
            resolvedType = fromManifests;
            return true;
        }

        Type? fromAppDomain = TryResolveFromAssembliesProvider(appDomainAssembliesProvider, typeName, visited);
        if (fromAppDomain is not null)
        {
            resolvedType = fromAppDomain;
            return true;
        }

        Type? fromLoadContexts = TryResolveFromLoadContextsProvider(loadContextsProvider, typeName, visited);
        if (fromLoadContexts is not null)
        {
            resolvedType = fromLoadContexts;
            return true;
        }

        resolvedType = null;
        return false;
    }

    private static Type? TryGetTypeDirect(string typeName)
    {
        try
        {
            return Type.GetType(typeName, throwOnError: false, ignoreCase: false);
        }
        catch (Exception ex) when (IsRecoverableResolutionFailure(ex))
        {
            return null;
        }
    }

    private static Type? TryResolveFromAssembliesProvider(
        Func<IEnumerable<Assembly>> assembliesProvider,
        string typeName,
        HashSet<Assembly> visited)
    {
        IEnumerable<Assembly>? assemblies;
        try
        {
            assemblies = assembliesProvider();
        }
        catch (Exception ex) when (IsTransientLoadFailure(ex))
        {
            return null;
        }

        return TryResolveFromAssemblies(assemblies, typeName, visited);
    }

    private static Type? TryResolveFromLoadContextsProvider(
        Func<IEnumerable<AssemblyLoadContext>> loadContextsProvider,
        string typeName,
        HashSet<Assembly> visited)
    {
        IEnumerable<AssemblyLoadContext>? loadContexts;
        try
        {
            loadContexts = loadContextsProvider();
        }
        catch (Exception ex) when (IsTransientLoadFailure(ex))
        {
            return null;
        }

        if (loadContexts is null)
        {
            return null;
        }

        IEnumerator<AssemblyLoadContext>? contextEnumerator;
        try
        {
            contextEnumerator = loadContexts.GetEnumerator();
        }
        catch (Exception ex) when (IsTransientLoadFailure(ex))
        {
            return null;
        }

        using (contextEnumerator)
        {
            while (TryMoveNext(contextEnumerator))
            {
                AssemblyLoadContext? loadContext;
                try
                {
                    loadContext = contextEnumerator.Current;
                }
                catch (Exception ex) when (IsTransientLoadFailure(ex))
                {
                    continue;
                }

                if (loadContext is null)
                {
                    continue;
                }

                IEnumerable<Assembly>? assemblies;
                try
                {
                    assemblies = loadContext.Assemblies;
                }
                catch (Exception ex) when (IsTransientLoadFailure(ex))
                {
                    continue;
                }

                Type? hit = TryResolveFromAssemblies(assemblies, typeName, visited);
                if (hit is not null)
                {
                    return hit;
                }
            }
        }

        return null;
    }

    private static Type? TryResolveFromAssemblies(
        IEnumerable<Assembly>? assemblies,
        string typeName,
        HashSet<Assembly> visited)
    {
        if (assemblies is null)
        {
            return null;
        }

        IEnumerator<Assembly>? enumerator;
        try
        {
            enumerator = assemblies.GetEnumerator();
        }
        catch (Exception ex) when (IsTransientLoadFailure(ex))
        {
            return null;
        }

        using (enumerator)
        {
            while (TryMoveNext(enumerator))
            {
                Assembly? assembly;
                try
                {
                    assembly = enumerator.Current;
                }
                catch (Exception ex) when (IsTransientLoadFailure(ex))
                {
                    continue;
                }

                Type? hit = TryProbeAssembly(assembly, typeName, visited);
                if (hit is not null)
                {
                    return hit;
                }
            }
        }

        return null;
    }

    private static Type? TryProbeAssembly(
        Assembly? assembly,
        string typeName,
        HashSet<Assembly> visited)
    {
        if (assembly is null || !visited.Add(assembly))
        {
            return null;
        }

        try
        {
            return assembly.GetType(typeName, throwOnError: false, ignoreCase: false);
        }
        catch (Exception ex) when (IsRecoverableResolutionFailure(ex))
        {
            return null;
        }
    }

    private static bool TryMoveNext<T>(IEnumerator<T> enumerator)
    {
        try
        {
            return enumerator.MoveNext();
        }
        catch (Exception ex) when (IsTransientLoadFailure(ex))
        {
            return false;
        }
    }

    private static bool IsTransientLoadFailure(Exception exception)
        => exception is InvalidOperationException
            or FileLoadException
            or BadImageFormatException;

    private static bool IsRecoverableResolutionFailure(Exception exception)
        => IsTransientLoadFailure(exception)
            || exception is FileNotFoundException
                or ArgumentException;
}
