using System.Collections.Immutable;
using System.Runtime.CompilerServices;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace Hexalith.FrontComposer.Shell.Components.Lifecycle;

/// <summary>Scopes an explicit Start over navigation to the owning form.</summary>
internal sealed class LifecycleRestartNavigation
{
    /// <summary>Identifies the scope a form guard provides to a nested lifecycle wrapper.</summary>
    internal const string GuardScope = "FcLifecycleRestartGuard";

    /// <summary>Identifies the scope a lifecycle wrapper provides to a nested form guard.</summary>
    internal const string WrapperScope = "FcLifecycleRestartWrapper";

    private static readonly AsyncLocal<LifecycleRestartRequest?> CurrentRequest = new();
    private static readonly ConditionalWeakTable<NavigationManager, LifecycleRestartRequest> BlockedRequests = new();
    private readonly HashSet<LifecycleRestartNavigation> _descendantGuards = [];
    private string? _guardId;
    private int _editRevision;

    /// <summary>Gets the correlation reported by an ancestor guard.</summary>
    internal string? GuardCorrelationId { get; private set; }

    /// <summary>Gets the current form revision, which changes when its binding or edits change.</summary>
    internal int EditRevision => Volatile.Read(ref _editRevision);

    /// <summary>Identifies the form guard supplying this scope.</summary>
    /// <param name="guardId">The guard instance identifier.</param>
    /// <param name="correlationId">The operation currently owned by this guard.</param>
    internal void BindGuard(string guardId, string correlationId)
    {
        _guardId = guardId;
        GuardCorrelationId = correlationId;
    }

    /// <summary>Invalidates any previous consent from this guard when its form changes.</summary>
    internal void AdvanceEditRevision() => Interlocked.Increment(ref _editRevision);

    /// <summary>Attaches the live guard profile to a containing wrapper scope.</summary>
    /// <param name="guard">The descendant guard's scope.</param>
    internal void AttachGuard(LifecycleRestartNavigation guard)
    {
        lock (_descendantGuards)
        {
            _ = _descendantGuards.Add(guard);
        }
    }

    /// <summary>Detaches a descendant guard that has left the wrapper scope.</summary>
    /// <param name="guard">The descendant guard's scope.</param>
    internal void DetachGuard(LifecycleRestartNavigation guard)
    {
        lock (_descendantGuards)
        {
            _ = _descendantGuards.Remove(guard);
        }
    }

    /// <summary>Starts a forced reload and marks only its execution context as eligible for bypass.</summary>
    /// <param name="navigation">The current component's navigation manager.</param>
    /// <param name="correlationId">The running operation whose form is being restarted.</param>
    internal void Reload(NavigationManager navigation, string correlationId)
    {
        string source = navigation.Uri;
        lock (BlockedRequests)
        {
            _ = BlockedRequests.Remove(navigation);
        }

        Navigate(navigation, new(navigation, source, GetReloadTarget(source), this, correlationId,
            SnapshotOwnerRevisions(correlationId), ImmutableDictionary<string, int>.Empty));
    }

    /// <summary>Recognizes framework restart attempts and invalidates a blocked restart on later observed navigation.</summary>
    /// <param name="navigation">The guard's navigation manager.</param>
    /// <param name="context">The location-changing callback.</param>
    /// <returns>The originating attempt, if the callback carries the exact active restart.</returns>
    internal static LifecycleRestartRequest? Observe(NavigationManager navigation, LocationChangingContext context)
    {
        LifecycleRestartRequest? request = CurrentRequest.Value;
        if (request?.Matches(navigation, context) != true)
        {
            request = null;
        }

        lock (BlockedRequests)
        {
            if (context.CancellationToken.IsCancellationRequested)
            {
                return null;
            }

            if (BlockedRequests.TryGetValue(navigation, out LifecycleRestartRequest? blocked) && !ReferenceEquals(blocked, request))
            {
                _ = BlockedRequests.Remove(navigation);
            }
        }

        return request;
    }

    /// <summary>Remembers a vetoed restart for the guard that must ask for confirmation.</summary>
    /// <param name="navigation">The guard's navigation manager.</param>
    /// <param name="request">The exact request the guard is stopping.</param>
    /// <param name="guardId">The identity of the guard offering a choice.</param>
    /// <param name="cancellationToken">The callback's cancellation token before this guard vetoes.</param>
    /// <returns>Whether this guard owns the confirmation.</returns>
    internal static bool Hold(NavigationManager navigation, LifecycleRestartRequest request, string guardId, CancellationToken cancellationToken)
    {
        lock (BlockedRequests)
        {
            if (cancellationToken.IsCancellationRequested || !request.TryVeto(guardId))
            {
                return false;
            }

            BlockedRequests.AddOrUpdate(navigation, request);
            return true;
        }
    }

    /// <summary>Consumes the exact blocked attempt and reissues the reload with the consenting form's approval.</summary>
    /// <param name="navigation">The guard's navigation manager.</param>
    /// <param name="pending">The attempt shown on the confirmation prompt.</param>
    /// <param name="guardId">The consenting form guard identity.</param>
    /// <param name="revision">The consenting form's edit revision.</param>
    internal static void Continue(NavigationManager navigation, LifecycleRestartRequest pending, string guardId, int revision)
    {
        if (Dismiss(navigation, pending) && pending.WithApproval(guardId, revision) is { } continuation)
        {
            Navigate(navigation, continuation);
        }
    }

    /// <summary>Invalidates a pending restart without removing a newer request.</summary>
    /// <param name="navigation">The guard's navigation manager.</param>
    /// <param name="pending">The request to invalidate.</param>
    /// <returns>Whether the exact pending request was removed.</returns>
    internal static bool Dismiss(NavigationManager navigation, LifecycleRestartRequest pending)
    {
        lock (BlockedRequests)
        {
            return BlockedRequests.TryGetValue(navigation, out LifecycleRestartRequest? blocked)
                && ReferenceEquals(blocked, pending)
                && BlockedRequests.Remove(navigation);
        }
    }

    private static void Navigate(NavigationManager navigation, LifecycleRestartRequest request)
    {
        LifecycleRestartRequest? previous = CurrentRequest.Value;
        CurrentRequest.Value = request;
        try
        {
            // Blazor forwards the state to location-changing handlers but does not store
            // it in browser history for this forced document reload.
            navigation.NavigateTo(request.TargetUri, new NavigationOptions
            {
                ForceLoad = true,
                HistoryEntryState = request.Id,
            });
        }
        finally
        {
            // Async navigation continuations inherit the request, but independent navigation
            // cannot replay it even if an earlier handler ended the original callback chain.
            CurrentRequest.Value = previous;
        }
    }

    private ImmutableDictionary<string, int> SnapshotOwnerRevisions(string correlationId)
    {
        if (string.IsNullOrWhiteSpace(correlationId))
        {
            return ImmutableDictionary<string, int>.Empty;
        }

        var matches = ImmutableDictionary.CreateBuilder<string, int>(StringComparer.Ordinal);
        AddMatch(this);
        lock (_descendantGuards)
        {
            foreach (LifecycleRestartNavigation guard in _descendantGuards)
            {
                AddMatch(guard);
            }
        }

        return matches.ToImmutable();

        void AddMatch(LifecycleRestartNavigation guard)
        {
            if (guard._guardId is { } id && string.Equals(guard.GuardCorrelationId, correlationId, StringComparison.Ordinal))
            {
                matches.Add(id, guard.EditRevision);
            }
        }
    }

    // Drop the fragment to prevent the browser treating the reload as a same-document navigation.
    private static string GetReloadTarget(string uri)
    {
        int fragmentStart = uri.IndexOf('#', StringComparison.Ordinal);
        return fragmentStart < 0 ? uri : uri[..fragmentStart];
    }
}
