using Fluxor;
using Fluxor.Blazor.Web.Components;

using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Shell.State.Navigation;

using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;

namespace Hexalith.FrontComposer.Shell.Components.Layout;

/// <summary>
/// Always-visible navigation hamburger. Supersedes the earlier D9 "Desktop has no visible toggle"
/// decision (2026-06 UX request to match the Fluent reference shell). At <see cref="ViewportTier.Desktop"/>
/// it renders a subtle <c>FluentButton</c> whose click dispatches <see cref="SidebarToggledAction"/>,
/// flipping <c>SidebarCollapsed</c> — already wired to swap the 72px labeled rail with the 48px
/// icon-only rail and to persist via <c>NavigationEffects.HandleSidebarToggled</c>. At every
/// other tier it renders <c>FluentLayoutHamburger</c>, which opens the responsive navigation drawer.
/// </summary>
public partial class FcHamburgerToggle : FluxorComponent, IAsyncDisposable {
    // A null Fluent ChildContent falls back to the rail, duplicating its DOM in the closed drawer.
    private static readonly RenderFragment _emptyDrawer = _ => { };

    private FluentLayoutHamburger? _hamburger;
    private FluentLayoutHamburger? _registeredHamburger;

    /// <summary>Content shown in the responsive navigation drawer.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    [Inject] private IState<FrontComposerNavigationState> NavState { get; set; } = default!;

    [Inject] private IDispatcher Dispatcher { get; set; } = default!;

    [Inject] private IUlidFactory UlidFactory { get; set; } = default!;

    [CascadingParameter(Name = "FcDrawerNavigation")] private bool DrawerNavigation { get; set; }

    [CascadingParameter] private LayoutHamburgerCoordinator? HamburgerCoordinator { get; set; }

    /// <summary>
    /// Whether the Desktop sidebar-toggle button (vs. the responsive drawer hamburger) renders.
    /// Internal hook for the bUnit assertions in <c>FcHamburgerToggleTests</c>; the toggle itself is
    /// rendered at every viewport tier now, so visibility is proven by the presence of the
    /// <c>data-testid="fc-hamburger-toggle"</c> marker in both branches.
    /// </summary>
    internal bool IsDesktop => !DrawerNavigation && NavState.Value.CurrentViewport == ViewportTier.Desktop;

    /// <inheritdoc />
    protected override void OnAfterRender(bool firstRender) {
        base.OnAfterRender(firstRender);
        FluentLayoutHamburger? hamburger = IsDesktop ? null : _hamburger;
        if (!ReferenceEquals(_registeredHamburger, hamburger)) {
            _registeredHamburger = hamburger;
            HamburgerCoordinator?.Register(hamburger);
        }
    }

    /// <inheritdoc />
    public new async ValueTask DisposeAsync() {
        HamburgerCoordinator?.Register(null);
        await base.DisposeAsync().ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Desktop click handler — toggles <c>SidebarCollapsed</c> through the single-writer
    /// <see cref="SidebarToggledAction"/> (correlation id sourced from <see cref="IUlidFactory"/>, as
    /// the other shell controls do). The reducer flips the flag; the effect layer persists it.
    /// </summary>
    private void ToggleSidebar()
        => Dispatcher.Dispatch(new SidebarToggledAction(UlidFactory.NewUlid()));
}
