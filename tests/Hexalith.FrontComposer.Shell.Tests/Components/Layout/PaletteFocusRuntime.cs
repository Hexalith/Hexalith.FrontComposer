using Microsoft.JSInterop;

namespace Hexalith.FrontComposer.Shell.Tests.Components.Layout;

/// <summary>Overrides just the palette focus module import and forwards other JS interop to bUnit.</summary>
/// <param name="fallback">The bUnit runtime for all other interop.</param>
/// <param name="focus">The controlled focus module.</param>
internal sealed class PaletteFocusRuntime(IJSRuntime fallback, IJSObjectReference focus) : IJSRuntime
{
    private const string FocusModulePath = "./_content/Hexalith.FrontComposer.Shell/js/fc-focus.js";

    /// <inheritdoc />
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
        if (identifier == "import" && args is [FocusModulePath])
        {
            return ValueTask.FromResult((TValue)focus);
        }

        try
        {
            return fallback.InvokeAsync<TValue>(identifier, args);
        }
        catch (Exception exception) when (exception is JSException or InvalidOperationException or OperationCanceledException)
        {
            return ValueTask.FromException<TValue>(exception);
        }
    }

    /// <inheritdoc />
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        if (identifier == "import" && args is [FocusModulePath])
        {
            return ValueTask.FromResult((TValue)focus);
        }

        try
        {
            return fallback.InvokeAsync<TValue>(identifier, cancellationToken, args);
        }
        catch (Exception exception) when (exception is JSException or InvalidOperationException or OperationCanceledException)
        {
            return ValueTask.FromException<TValue>(exception);
        }
    }
}
