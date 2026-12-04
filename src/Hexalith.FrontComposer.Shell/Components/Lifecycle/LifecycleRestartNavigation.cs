using Microsoft.AspNetCore.Components;

namespace Hexalith.FrontComposer.Shell.Components.Lifecycle;

/// <summary>Scopes an explicit Start over navigation to the owning form.</summary>
internal sealed class LifecycleRestartNavigation
{
    /// <summary>Identifies the scope a form guard provides to a nested lifecycle wrapper.</summary>
    internal const string GuardScope = "FcLifecycleRestartGuard";

    /// <summary>Identifies the scope a lifecycle wrapper provides to a nested form guard.</summary>
    internal const string WrapperScope = "FcLifecycleRestartWrapper";

    private static readonly AsyncLocal<LifecycleRestartRequest?> CurrentRequest = new();

    /// <summary>Gets or sets the correlation reported by an ancestor guard.</summary>
    internal string? GuardCorrelationId { get; set; }

    /// <summary>Starts a forced reload and marks only its execution context as eligible for bypass.</summary>
    /// <param name="navigation">The current component's navigation manager.</param>
    /// <param name="correlationId">The running operation whose form is being restarted.</param>
    internal void Reload(NavigationManager navigation, string correlationId)
    {
        LifecycleRestartRequest? previous = CurrentRequest.Value;
        LifecycleRestartRequest request = new(this, correlationId);
        CurrentRequest.Value = request;
        try
        {
            // Blazor forwards the state to location-changing handlers but does not store
            // it in browser history for this forced document reload.
            navigation.NavigateTo(GetReloadTarget(navigation.Uri), new NavigationOptions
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

    /// <summary>Gets the same route and query without a fragment that could cause same-document navigation.</summary>
    /// <param name="uri">The current absolute location.</param>
    /// <returns>The absolute URL to force reload.</returns>
    internal static string GetReloadTarget(string uri)
    {
        int fragmentStart = uri.IndexOf('#', StringComparison.Ordinal);
        return fragmentStart < 0 ? uri : uri[..fragmentStart];
    }

    /// <summary>Recognizes the owning command's restart once for the exact request.</summary>
    /// <param name="correlationId">The operation currently owned by this guard.</param>
    /// <param name="requestId">The identifier supplied by the navigation pipeline.</param>
    /// <returns>Whether the guard should yield to its wrapper.</returns>
    internal bool TryConsume(string correlationId, string? requestId)
        => CurrentRequest.Value?.TryConsume(this, correlationId, requestId) == true;
}
