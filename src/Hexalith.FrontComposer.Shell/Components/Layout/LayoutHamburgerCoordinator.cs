using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Hexalith.FrontComposer.Shell.Components.Layout;

/// <summary>
/// Coordinates access to the shared <see cref="FluentLayoutHamburger"/> instance rendered by
/// <see cref="FrontComposerShell"/> so sibling layout components can request the navigation drawer
/// on responsive tiers without reaching through the DOM.
/// </summary>
/// <remarks>
/// The coordinator is an instance-per-shell field cascaded as a fixed value. <see cref="FcHamburgerToggle"/>
/// registers its drawer as the rendered viewport changes and unregisters on disposal.
/// </remarks>
internal class LayoutHamburgerCoordinator {
    private FluentLayoutHamburger? _hamburger;

    /// <summary>
    /// Registers the hamburger currently rendered by <see cref="FcHamburgerToggle"/>.
    /// </summary>
    /// <param name="hamburger">The layout hamburger currently rendered by the shell, or <see langword="null"/> to clear.</param>
    internal void Register(FluentLayoutHamburger? hamburger)
        => _hamburger = hamburger;

    /// <summary>
    /// Opens the navigation drawer when the hamburger is available.
    /// </summary>
    /// <returns>A completed task if no hamburger is registered; otherwise the drawer open task.</returns>
    internal virtual Task ShowAsync() {
        FluentLayoutHamburger? hamburger = _hamburger;
        return hamburger is null ? Task.CompletedTask : hamburger.ShowAsync();
    }

    /// <summary>Closes an open navigation drawer.</summary>
    internal virtual async Task HideAsync() {
        if (_hamburger is not { } hamburger) {
            return;
        }

        try {
            await hamburger.HideAsync().ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is JSDisconnectedException or ObjectDisposedException or OperationCanceledException) {
            // The browser or the component has already disconnected.
        }
    }
}
