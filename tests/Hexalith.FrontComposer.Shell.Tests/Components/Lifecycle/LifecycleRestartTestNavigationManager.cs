using Microsoft.AspNetCore.Components;

namespace Hexalith.FrontComposer.Shell.Tests.Components.Lifecycle;

/// <summary>Runs registered location-changing handlers before deciding whether a request may navigate.</summary>
internal sealed class LifecycleRestartTestNavigationManager : NavigationManager
{
    /// <summary>Initializes a stable current route for the reload action.</summary>
    /// <param name="initialLocation">The location after the base URL.</param>
    internal LifecycleRestartTestNavigationManager(string initialLocation)
        => Initialize("https://localhost/", "https://localhost/" + initialLocation);

    /// <summary>Gets or sets whether to notify the handlers from an asynchronous continuation.</summary>
    internal bool DelayNotification { get; set; }

    /// <summary>Gets the target and reload mode requested by the caller.</summary>
    internal (string Uri, bool ForceLoad)? LastRequest { get; private set; }

    /// <summary>Gets the history entry state supplied with the latest request.</summary>
    internal string? LastState { get; private set; }

    /// <summary>Gets the final decision for the latest request.</summary>
    internal Task<bool>? LastDecision { get; private set; }

    /// <inheritdoc />
    protected override void NavigateToCore(string uri, bool forceLoad)
        => NavigateToCore(uri, new NavigationOptions { ForceLoad = forceLoad });

    /// <inheritdoc />
    protected override void NavigateToCore(string uri, NavigationOptions options)
    {
        LastRequest = (uri, options.ForceLoad);
        LastState = options.HistoryEntryState;
        LastDecision = DelayNotification
            ? NotifyAfterYieldAsync(uri, options.HistoryEntryState)
            : NotifyLocationChangingAsync(ToAbsoluteUri(uri).AbsoluteUri, options.HistoryEntryState, false).AsTask();
    }

    private async Task<bool> NotifyAfterYieldAsync(string uri, string? state)
    {
        await Task.Yield();
        return await NotifyLocationChangingAsync(ToAbsoluteUri(uri).AbsoluteUri, state, false).ConfigureAwait(true);
    }

    /// <inheritdoc />
    protected override void SetNavigationLockState(bool value)
    {
    }
}
