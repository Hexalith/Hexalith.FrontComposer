using System.Collections.Immutable;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace Hexalith.FrontComposer.Shell.Components.Lifecycle;

/// <summary>A one-use attempt to reload, retaining only this restart's explicit guard approvals.</summary>
/// <param name="navigation">The manager issuing the reload.</param>
/// <param name="sourceUri">The original location, including any fragment.</param>
/// <param name="targetUri">The exact reload target, with the original query and no fragment.</param>
/// <param name="scope">The navigation scope shared by the wrapper and its guard.</param>
/// <param name="correlationId">The command being restarted.</param>
/// <param name="ownerRevisions">The matching guard profiles when Start over was selected.</param>
/// <param name="approvals">The form instances and edit revisions already approved for this restart.</param>
internal sealed class LifecycleRestartRequest(
    NavigationManager navigation,
    string sourceUri,
    string targetUri,
    LifecycleRestartNavigation scope,
    string correlationId,
    ImmutableDictionary<string, int> ownerRevisions,
    ImmutableDictionary<string, int> approvals)
{
    private readonly HashSet<string> _consumedApprovals = new(StringComparer.Ordinal);
    private bool _ownerConsumed;
    private string? _vetoingGuard;

    /// <summary>Gets the opaque identifier forwarded by Blazor's navigation pipeline.</summary>
    internal string Id { get; } = Guid.NewGuid().ToString("N");

    /// <summary>Gets the destination of this attempt.</summary>
    internal string TargetUri { get; } = targetUri;

    /// <summary>Checks whether the location-changing callback belongs to this exact reload.</summary>
    /// <param name="candidateNavigation">The manager that delivered the callback.</param>
    /// <param name="context">The navigation callback.</param>
    /// <returns>Whether the manager, locations, and marker all match.</returns>
    internal bool Matches(NavigationManager candidateNavigation, LocationChangingContext context)
        => ReferenceEquals(navigation, candidateNavigation)
            && IsAtSource()
            && !context.IsNavigationIntercepted
            && string.Equals(TargetUri, context.TargetLocation, StringComparison.Ordinal)
            && string.Equals(Id, context.HistoryEntryState, StringComparison.Ordinal);

    /// <summary>Consumes the owning form's or an explicitly approved form's allowance for this attempt.</summary>
    /// <param name="guardScope">The scope supplied by this guard.</param>
    /// <param name="wrapperScope">The scope supplied by the guard's containing wrapper, if any.</param>
    /// <param name="guardCorrelation">The guard's current command correlation.</param>
    /// <param name="guardId">The form guard identity.</param>
    /// <param name="revision">The form guard edit revision.</param>
    /// <returns>Whether this guard may yield without prompting.</returns>
    internal bool TryConsume(LifecycleRestartNavigation guardScope, LifecycleRestartNavigation? wrapperScope,
        string guardCorrelation, string guardId, int revision)
    {
        lock (_consumedApprovals)
        {
            if (_vetoingGuard is not null)
            {
                return false;
            }

            if (!_ownerConsumed
                && (ReferenceEquals(scope, guardScope) || ReferenceEquals(scope, wrapperScope))
                && !string.IsNullOrWhiteSpace(guardCorrelation)
                && string.Equals(correlationId, guardCorrelation, StringComparison.Ordinal)
                && ownerRevisions.TryGetValue(guardId, out int ownerRevision)
                && ownerRevision == revision)
            {
                _ownerConsumed = true;
                return true;
            }

            return approvals.TryGetValue(guardId, out int approvedRevision)
                && approvedRevision == revision
                && _consumedApprovals.Add(guardId);
        }
    }

    /// <summary>Transfers the stopped attempt to the guard that first vetoed it.</summary>
    /// <param name="guardId">The form guard identity.</param>
    /// <returns>Whether this guard owns the confirmation.</returns>
    internal bool TryVeto(string guardId)
    {
        lock (_consumedApprovals)
        {
            if (_vetoingGuard is not null)
            {
                return false;
            }

            _vetoingGuard = guardId;
            return true;
        }
    }

    /// <summary>Creates a fresh attempt with one additional form approval.</summary>
    /// <param name="guardId">The confirming form guard identity.</param>
    /// <param name="revision">The form's edit revision at confirmation.</param>
    /// <returns>The new attempt, or null if the requested continuation is stale.</returns>
    internal LifecycleRestartRequest? WithApproval(string guardId, int revision)
        => string.Equals(_vetoingGuard, guardId, StringComparison.Ordinal) && IsAtSource()
            ? new(navigation, sourceUri, TargetUri, scope, correlationId, ownerRevisions, approvals.SetItem(guardId, revision))
            : null;

    private bool IsAtSource() => string.Equals(navigation.Uri, sourceUri, StringComparison.Ordinal);
}
