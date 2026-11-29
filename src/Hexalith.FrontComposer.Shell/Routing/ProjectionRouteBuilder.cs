using System.Diagnostics.CodeAnalysis;

namespace Hexalith.FrontComposer.Shell.Routing;

/// <summary>Pure helpers for canonical projection routes and display labels.</summary>
internal static class ProjectionRouteBuilder {
    /// <summary>
    /// Builds <c>/{bounded-context-lowercase}/{simple-projection-type-kebab}</c>.
    /// </summary>
    /// <param name="boundedContext">The bounded-context name.</param>
    /// <param name="projectionFqn">The fully qualified or simple projection type name.</param>
    /// <returns>The canonical projection route.</returns>
    /// <exception cref="ArgumentException">An argument is invalid or would produce a non-internal route.</exception>
    public static string BuildRoute(string boundedContext, string projectionFqn) {
        ArgumentException.ThrowIfNullOrEmpty(boundedContext);
        ArgumentException.ThrowIfNullOrEmpty(projectionFqn);

        string label = ProjectionLabel(projectionFqn);
        string slug = string.IsNullOrWhiteSpace(label) ? label : CommandRouteBuilder.KebabCase(label);
        string context = boundedContext.ToLowerInvariant();
        string route = $"/{context}/{slug}";
        if (!CommandRouteBuilder.IsInternalRoute(route)) {
            string parameter = CommandRouteBuilder.IsInternalRoute($"/{context}/")
                ? nameof(projectionFqn)
                : nameof(boundedContext);
            throw new ArgumentException("Projection routes must be internal navigation targets.", parameter);
        }

        return route;
    }

    /// <summary>Attempts to build an internal route for a projection from a registered manifest.</summary>
    /// <param name="boundedContext">The bounded-context name.</param>
    /// <param name="projectionFqn">The fully qualified or simple projection type name.</param>
    /// <param name="route">The canonical route when the arguments can produce a safe target.</param>
    /// <returns>Whether the route was built successfully.</returns>
    internal static bool TryBuildRoute(string boundedContext, string projectionFqn, [NotNullWhen(true)] out string? route) {
        try {
            route = BuildRoute(boundedContext, projectionFqn);
            return true;
        }
        catch (ArgumentException) {
            route = null;
            return false;
        }
    }

    /// <summary>Returns the projection's simple type name with its original casing.</summary>
    /// <param name="projectionFqn">The fully qualified or simple projection type name.</param>
    /// <returns>The segment after the final namespace separator.</returns>
    public static string ProjectionLabel(string projectionFqn) {
        ArgumentException.ThrowIfNullOrEmpty(projectionFqn);
        int lastDot = projectionFqn.LastIndexOf('.');
        return lastDot < 0 ? projectionFqn : projectionFqn[(lastDot + 1)..];
    }
}
