namespace Hexalith.FrontComposer.Shell.Services.Authorization;

/// <summary>Reports the result of comparing command policies with the frozen catalog.</summary>
/// <param name="CatalogIsEmpty">Whether the catalog contains zero configured policy names.</param>
/// <param name="PolicyCount">The number of distinct policy names absent from the catalog.</param>
/// <param name="RejectedPolicies">The missing policy names to report for a strict rejection.</param>
internal readonly record struct FrontComposerAuthorizationPolicyCatalogResult(
    bool CatalogIsEmpty,
    int PolicyCount,
    string? RejectedPolicies)
{
    /// <summary>Rejects missing policies when the configured catalog requires it.</summary>
    internal void ThrowIfRejected()
    {
        if (RejectedPolicies is not null)
        {
            throw new InvalidOperationException(
                "FrontComposer command authorization policy catalog is missing entries for generated command policies: " + RejectedPolicies);
        }
    }
}
