using System.Globalization;

using Fluxor;

using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Resources;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;

namespace Hexalith.FrontComposer.Shell.Components.DataGrid;

/// <summary>
/// Story 4-3 T1.5 / D17 / AC3 — outline button dispatching <see cref="FiltersResetAction"/>.
/// </summary>
public partial class FcFilterResetButton : ComponentBase, IDisposable {
    private readonly string _controlId = "fc-reset-" + Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture);
    private string _ariaLabel = string.Empty;
    private bool _disposed;

    /// <summary>Stable per-view key.</summary>
    [Parameter]
    [EditorRequired]
    public string ViewKey { get; set; } = string.Empty;

    /// <summary>Number of currently active filters; interpolated into the aria-label.</summary>
    [Parameter]
    public int ActiveFilterCount { get; set; }

    /// <summary>Whether any filter is active (controls the disabled state).</summary>
    [Parameter]
    [EditorRequired]
    public bool HasActiveFilters { get; set; }

    [Inject]
    private IDispatcher Dispatcher { get; set; } = default!;

    [Inject]
    private IStringLocalizer<FcShellResources> Localizer { get; set; } = default!;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    /// <inheritdoc />
    protected override void OnParametersSet() => _ariaLabel = Localizer[
            "FilterResetButtonAriaLabelTemplate",
            ActiveFilterCount.ToString(CultureInfo.CurrentCulture)].Value;

    /// <inheritdoc />
    void IDisposable.Dispose()
    {
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    private async Task OnResetClickedAsync() {
        string viewKey = ViewKey;
        IJSObjectReference? focus = null;
        try {
            focus = await JS.InvokeAsync<IJSObjectReference>(
                "import", "./_content/Hexalith.FrontComposer.Shell/js/fc-focus.js").ConfigureAwait(true);
            if (!_disposed)
            {
                await focus.InvokeVoidAsync("captureGridRecovery", _controlId, viewKey, _controlId).ConfigureAwait(true);
            }
        }
        catch (JSDisconnectedException) { }
        catch (JSException) { }
        catch (InvalidOperationException) { }
        catch (OperationCanceledException) { }

        try {
            // A scope switch can dispose this button while interop is pending and reuse the same view key.
            if (_disposed || ViewKey != viewKey || !HasActiveFilters) return;
            Dispatcher.Dispatch(new FiltersResetAction(viewKey));
            if (focus is not null) {
                try {
                    await focus.InvokeVoidAsync("focusGridAfterFilterReset", viewKey, _controlId).ConfigureAwait(true);
                }
                catch (JSDisconnectedException) { }
                catch (JSException) { }
                catch (InvalidOperationException) { }
                catch (OperationCanceledException) { }
            }
        }
        finally {
            if (focus is not null) {
                try {
                    await focus.DisposeAsync().ConfigureAwait(true);
                }
                catch (JSDisconnectedException) { }
                catch (JSException) { }
                catch (InvalidOperationException) { }
                catch (OperationCanceledException) { }
            }
        }
    }
}
