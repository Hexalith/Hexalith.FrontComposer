using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Hexalith.FrontComposer.Shell.Services;

/// <inheritdoc/>
public sealed class ExpandInRowJSModule : IExpandInRowJSModule, IAsyncDisposable {
    private const string ModulePath = "./_content/Hexalith.FrontComposer.Shell/js/fc-expandinrow.js";

    private readonly IJSRuntime _js;
    private readonly object _lifetimeGate = new();
    private Task<IJSObjectReference>? _moduleTask;
    private Task? _disposeTask;
    private TaskCompletionSource? _invocationsDrained;
    private int _activeInvocations;

    public ExpandInRowJSModule(IJSRuntime js) => _js = js ?? throw new ArgumentNullException(nameof(js));

    /// <inheritdoc/>
    public async Task InitializeAsync(ElementReference element) {
        Task<IJSObjectReference>? importTask = GetOrStartImport();
        if (importTask is null) {
            return;
        }

        IJSObjectReference module;
        try {
            module = await importTask.ConfigureAwait(false);
        }
        catch (InvalidOperationException) {
            // Prerender: JSInterop not yet available. Ignored per Decision D25.
            ClearFaultedImport(importTask);
            return;
        }
        catch (JSDisconnectedException) {
            // Circuit disconnected during init — module is lost with the circuit; benign.
            ClearFaultedImport(importTask);
            return;
        }
        catch (JSException) {
            // Module import path failed (404, module SyntaxError). Clear the cache so a
            // subsequent call can retry instead of permanently disabling expand-in-row.
            ClearFaultedImport(importTask);
            return;
        }
        catch (OperationCanceledException) {
            ClearFaultedImport(importTask);
            return;
        }

        lock (_lifetimeGate) {
            if (_disposeTask is not null) {
                return;
            }

            _activeInvocations++;
        }

        try {
            await module.InvokeVoidAsync("initializeExpandInRow", element).ConfigureAwait(false);
        }
        catch (JSDisconnectedException) {
            // Circuit tore down between import and invoke; benign.
        }
        catch (JSException) {
            // JS-side initialization failed (e.g. detached element). Story 2-2 AC3 treats
            // scroll stabilization as best-effort; swallow to avoid faulting the host component.
        }
        catch (OperationCanceledException) {
            // Ignored.
        }
        finally {
            lock (_lifetimeGate) {
                if (--_activeInvocations == 0) {
                    _invocationsDrained?.SetResult();
                }
            }
        }
    }

    /// <inheritdoc/>
    public ValueTask DisposeAsync() {
        Task disposeTask;
        TaskCompletionSource? readyToDispose = null;
        lock (_lifetimeGate) {
            if (_disposeTask is not null) {
                return new ValueTask(_disposeTask);
            }

            if (_moduleTask is null) {
                _disposeTask = Task.CompletedTask;
                return ValueTask.CompletedTask;
            }

            // Start cleanup only after admission is closed and accepted invocations finish.
            _invocationsDrained = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _disposeTask = disposeTask = DisposeModuleAsync(_moduleTask, _invocationsDrained.Task);
            _moduleTask = null;
            if (_activeInvocations == 0) {
                readyToDispose = _invocationsDrained;
            }
        }

        readyToDispose?.SetResult();
        return new ValueTask(disposeTask);
    }

    private static async Task DisposeModuleAsync(Task<IJSObjectReference> snapshot, Task invocationsDrained) {
        await invocationsDrained.ConfigureAwait(false);

        IJSObjectReference module;
        try {
            module = await snapshot.ConfigureAwait(false);
        }
        catch (InvalidOperationException) {
            // Prerender made interop unavailable before a module could be imported.
            return;
        }
        catch (JSDisconnectedException) {
            return;
        }
        catch (JSException) {
            return;
        }
        catch (OperationCanceledException) {
            return;
        }

        try {
            await module.DisposeAsync().ConfigureAwait(false);
        }
        catch (JSDisconnectedException) {
            // Circuit tore down before module dispose — benign.
        }
        catch (JSException) {
            // JS-side dispose failed; best-effort only.
        }
        catch (OperationCanceledException)
        {
            // JS-side disposal is best-effort during circuit teardown.
        }
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "BL0016", Justification = "InitializeAsync awaits the shared import task and handles circuit and JS failures while clearing the failed import for retry.")]
    private Task<IJSObjectReference>? GetOrStartImport() {
        lock (_lifetimeGate) {
            if (_disposeTask is not null) {
                return null;
            }

            try {
                _moduleTask ??= _js.InvokeAsync<IJSObjectReference>("import", ModulePath).AsTask();
                return _moduleTask;
            }
            catch (Exception ex) when (ex is JSException or InvalidOperationException or OperationCanceledException) {
                // Keep synchronous import failures on the same task-based recovery path.
                return Task.FromException<IJSObjectReference>(ex);
            }
        }
    }

    private void ClearFaultedImport(Task<IJSObjectReference> faulted) {
        lock (_lifetimeGate) {
            if (ReferenceEquals(_moduleTask, faulted)) {
                _moduleTask = null;
            }
        }
    }
}
