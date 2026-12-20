using System.Collections.Immutable;

using Counter.Specimens;

using Hexalith.FrontComposer.Shell.State.DataGridNavigation;

namespace Counter.Web;

/// <summary>Gated Test loader for fixed pending and capped query results.</summary>
internal sealed class AccessibilitySpecimenPageLoader(AccessibilitySpecimenState scenarios) : IProjectionPageLoader
{
    /// <inheritdoc />
    public Task<ProjectionPageResult> LoadPageAsync(string projectionTypeFqn, int skip, int take,
        IImmutableDictionary<string, string> filters, string? sortColumn, bool sortDescending,
        string? searchQuery, CancellationToken cancellationToken)
    {
        if (projectionTypeFqn == "Counter.Specimens.Domain.SpecimenStatusProjection" && scenarios.Page is not null)
        {
            return Task.FromResult(AccessibilitySpecimenState.ReadBadgePage());
        }

        if (projectionTypeFqn == "Counter.Domain.CounterProjection")
        {
            if (string.Equals(searchQuery?.Trim(), "no-match-ae", StringComparison.Ordinal))
            {
                return Task.FromResult(new ProjectionPageResult([], 0, null));
            }

            if (scenarios.Page is { } page)
            {
                return page.WaitAsync(cancellationToken);
            }
        }

        return new NullProjectionPageLoader().LoadPageAsync(projectionTypeFqn, skip, take, filters, sortColumn, sortDescending, searchQuery, cancellationToken);
    }
}
