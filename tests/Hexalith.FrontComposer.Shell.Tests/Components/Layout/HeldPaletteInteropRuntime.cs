using Microsoft.JSInterop;

namespace Hexalith.FrontComposer.Shell.Tests.Components.Layout;

/// <summary>Overrides palette JS module imports and counts direct element focus fallbacks.</summary>
/// <param name="fallback">The bUnit JS runtime for all non-overridden calls.</param>
/// <param name="keyboardImport">Optional held or immediate import task for <c>fc-keyboard.js</c>.</param>
/// <param name="focusImport">Optional held or immediate import task for <c>fc-focus.js</c>.</param>
internal sealed class HeldPaletteInteropRuntime(
    IJSRuntime fallback,
    Task<IJSObjectReference>? keyboardImport = null,
    Task<IJSObjectReference>? focusImport = null) : IJSRuntime
{
    private const string FocusModulePath = "./_content/Hexalith.FrontComposer.Shell/js/fc-focus.js";
    private const string KeyboardModulePath = "./_content/Hexalith.FrontComposer.Shell/js/fc-keyboard.js";

    /// <summary>Gets the number of direct Blazor <c>ElementReference.FocusAsync</c> calls observed.</summary>
    public int DirectFocusCalls { get; private set; }

    /// <summary>Gets the number of <c>fc-keyboard.js</c> import calls observed.</summary>
    public int KeyboardImportCalls { get; private set; }

    /// <summary>Gets the number of <c>fc-focus.js</c> import calls observed.</summary>
    public int FocusImportCalls { get; private set; }

    /// <inheritdoc />
    public async ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
        if (identifier == "Blazor._internal.domWrapper.focus")
        {
            DirectFocusCalls++;
            return default!;
        }

        if (identifier == "import" && args is [KeyboardModulePath] && keyboardImport is not null)
        {
            KeyboardImportCalls++;
            IJSObjectReference module = await keyboardImport.ConfigureAwait(false);
            return (TValue)module;
        }

        if (identifier == "import" && args is [FocusModulePath] && focusImport is not null)
        {
            FocusImportCalls++;
            if (FocusImportCalls == 1)
            {
                IJSObjectReference module = await focusImport.ConfigureAwait(false);
                return (TValue)module;
            }
        }

        try
        {
            return await fallback.InvokeAsync<TValue>(identifier, args).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is JSException or InvalidOperationException or OperationCanceledException)
        {
            throw;
        }
    }

    /// <inheritdoc />
    public async ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        if (identifier == "Blazor._internal.domWrapper.focus")
        {
            DirectFocusCalls++;
            return default!;
        }

        if (identifier == "import" && args is [KeyboardModulePath] && keyboardImport is not null)
        {
            KeyboardImportCalls++;
            IJSObjectReference module = await keyboardImport.WaitAsync(cancellationToken).ConfigureAwait(false);
            return (TValue)module;
        }

        if (identifier == "import" && args is [FocusModulePath] && focusImport is not null)
        {
            FocusImportCalls++;
            if (FocusImportCalls == 1)
            {
                IJSObjectReference module = await focusImport.WaitAsync(cancellationToken).ConfigureAwait(false);
                return (TValue)module;
            }
        }

        try
        {
            return await fallback.InvokeAsync<TValue>(identifier, cancellationToken, args).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is JSException or InvalidOperationException or OperationCanceledException)
        {
            throw;
        }
    }
}
