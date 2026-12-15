using Fluxor;

using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.State.Density;
using Hexalith.FrontComposer.Shell.State.Navigation;
using Hexalith.FrontComposer.Shell.State.Theme;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;

#pragma warning disable CA2007

namespace Hexalith.FrontComposer.Shell.Components.Layout;

/// <summary>
/// Settings modal content (Story 3-3 D13 / D14 / D15 / D17; AC2, AC4, AC5). Hosts the density radio,
/// the embedded <see cref="FcThemeToggle"/>, a live preview panel, and Restore defaults / Done footer actions.
/// Opened via <see cref="Microsoft.FluentUI.AspNetCore.Components.IDialogService.ShowDialogAsync{TContent}"/>
/// from <see cref="FcSettingsButton"/> or the <c>Ctrl+,</c> inline handler on
/// <see cref="FrontComposerShell"/>.
/// </summary>
/// <remarks>
/// No "Apply" / "Cancel" buttons — changes take effect immediately per epic AC §126. Done closes
/// the dialog without re-applying values. The
/// <see cref="SelectedDensity"/> setter resolves the new effective density via
/// <see cref="DensityPrecedence.Resolve(DensityLevel?, DensityLevel?, DensitySurface, ViewportTier)"/>
/// BEFORE dispatching — reducers stay pure (ADR-039).
/// </remarks>
public partial class FcSettingsDialog : Fluxor.Blazor.Web.Components.FluxorComponent, IAsyncDisposable {
    private const string FocusModulePath = "./_content/Hexalith.FrontComposer.Shell/js/fc-focus.js";
    private IJSObjectReference? _focusModule;
    private string? _openedRoute;

    [Inject] private IJSRuntime JS { get; set; } = default!;

    [Inject] private NavigationManager Navigation { get; set; } = default!;

    /// <inheritdoc />
    protected override void OnInitialized() {
        base.OnInitialized();
        _openedRoute = new Uri(Navigation.Uri).AbsolutePath;
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender) {
        if (!firstRender) {
            return;
        }

        try {
            _focusModule = await JS.InvokeAsync<IJSObjectReference>("import", FocusModulePath);
            await _focusModule.InvokeVoidAsync("focusOverlayEntry", "fc-settings-heading", true);
            await _focusModule.InvokeVoidAsync("containDialogFocus", "fc-settings-dialog");
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or OperationCanceledException or InvalidOperationException) {
            // Fluent keeps its own modal focus containment if entry focus interop is unavailable.
        }
    }

    /// <inheritdoc />
    public new async ValueTask DisposeAsync() {
        if (_focusModule is not null) {
            try {
                bool routeChanged = _openedRoute is not null
                    && !string.Equals(_openedRoute, new Uri(Navigation.Uri).AbsolutePath, StringComparison.OrdinalIgnoreCase);
                await _focusModule.InvokeVoidAsync("restoreOverlayOrigin", routeChanged);
            }
            catch (Exception ex) when (ex is JSException or JSDisconnectedException or OperationCanceledException) {
                // Circuit teardown can interrupt focus restoration.
            }
            finally {
                try {
                    await _focusModule.DisposeAsync();
                }
                catch (Exception ex) when (ex is JSException or JSDisconnectedException or OperationCanceledException) {
                    // The browser circuit can end before disposal.
                }
            }
        }

        await base.DisposeAsync();
        GC.SuppressFinalize(this);
    }
    /// <summary>
    /// Gets or sets the dialog instance cascaded by <see cref="Microsoft.FluentUI.AspNetCore.Components.IDialogService"/>.
    /// Null when the component is rendered standalone (tests).
    /// </summary>
    [CascadingParameter]
    public Microsoft.FluentUI.AspNetCore.Components.IDialogInstance? Dialog { get; set; }

    /// <summary>Injected Fluxor state subscription — re-renders on density preference changes.</summary>
    [Inject] private IState<FrontComposerDensityState> DensityState { get; set; } = default!;

    /// <summary>Injected Fluxor navigation state — consulted for the current viewport tier on every recompute.</summary>
    [Inject] private IState<FrontComposerNavigationState> NavState { get; set; } = default!;

    /// <summary>Injected shell options — supplies the deployment-default density to the resolver.</summary>
    [Inject] private IOptions<FcShellOptions> Options { get; set; } = default!;

    /// <summary>Injected Fluxor dispatcher.</summary>
    [Inject] private IDispatcher Dispatcher { get; set; } = default!;

    /// <summary>Injected ULID factory — shared with Story 3-1 <see cref="FcThemeToggle"/>.</summary>
    [Inject] private IUlidFactory UlidFactory { get; set; } = default!;

    /// <summary>
    /// Gets or sets the density value bound to the radio group. The getter prefers the user's
    /// explicit preference and falls back to the resolved effective density when no preference
    /// has been recorded. The setter runs the pre-resolver (D3) and dispatches
    /// <see cref="UserPreferenceChangedAction"/> carrying the resolved effective density.
    /// </summary>
    public DensityLevel SelectedDensity {
        get => DensityState.Value.UserPreference ?? DensityState.Value.EffectiveDensity;
        set {
            if (DensityState.Value.UserPreference == value) {
                return;
            }

            DensityLevel newEffective = DensityPrecedence.Resolve(
                userPreference: value,
                deploymentDefault: Options.Value.Theming.DefaultDensity,
                surface: DensitySurface.Default,
                tier: NavState.Value.CurrentViewport);

            Dispatcher.Dispatch(new UserPreferenceChangedAction(UlidFactory.NewUlid(), value, newEffective));
        }
    }

    /// <summary>
    /// Gets whether the current viewport is forcing <see cref="DensityLevel.Comfortable"/> and the
    /// user's preferred density would otherwise differ (ADR-040). Used to toggle the inline
    /// <c>FluentMessageBar Info</c> note and the preview panel's "preview only" badge.
    /// </summary>
    public bool IsForcedByViewport {
        get {
            FrontComposerDensityState density = DensityState.Value;
            if (NavState.Value.CurrentViewport > ViewportTier.Tablet) {
                return false;
            }

            DensityLevel unforcedChoice = DensityPrecedence.Resolve(
                userPreference: density.UserPreference,
                deploymentDefault: Options.Value.Theming.DefaultDensity,
                surface: DensitySurface.Default,
                tier: ViewportTier.Desktop);

            return unforcedChoice != density.EffectiveDensity;
        }
    }

    /// <summary>
    /// Dispatches <see cref="UserPreferenceClearedAction"/> + <see cref="ThemeChangedAction"/> with
    /// <see cref="ThemeValue.System"/> so both axes revert together (Story 3-3 D13).
    /// </summary>
    /// <returns>A completed task — dispatch is synchronous.</returns>
    private Task RestoreDefaultsAsync() {
        DensityLevel newEffective = DensityPrecedence.Resolve(
            userPreference: null,
            deploymentDefault: Options.Value.Theming.DefaultDensity,
            surface: DensitySurface.Default,
            tier: NavState.Value.CurrentViewport);

        Dispatcher.Dispatch(new UserPreferenceClearedAction(UlidFactory.NewUlid(), newEffective));
        Dispatcher.Dispatch(new ThemeChangedAction(UlidFactory.NewUlid(), ThemeValue.System));
        return Task.CompletedTask;
    }

    /// <summary>
    /// Closes the settings dialog. Preferences are already persisted through the live controls.
    /// </summary>
    /// <returns>The dialog close task when hosted by Fluent UI; otherwise a completed task for standalone tests.</returns>
    private Task CloseAsync()
        => Dialog?.CloseAsync() ?? Task.CompletedTask;
}
