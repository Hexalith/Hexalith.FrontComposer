using Microsoft.JSInterop;

namespace Hexalith.FrontComposer.Shell.Tests.Components.Layout;

/// <summary>Holds the palette containment invocation without a bUnit interop timeout.</summary>
internal sealed class HeldPaletteFocusModule : IJSObjectReference
{
    /// <summary>Gets the test-controlled release signal for the containment invocation.</summary>
    public TaskCompletionSource Containment { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Gets the number of containment calls for the palette root.</summary>
    public int ContainmentCalls { get; private set; }

    /// <summary>Gets the number of <see cref="DisposeAsync"/> invocations.</summary>
    public int DisposeCalls { get; private set; }

    /// <inheritdoc />
    public async ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
        if (identifier == "containDialogFocus" && args is ["fc-palette-root"])
        {
            ContainmentCalls++;
            await Containment.Task.ConfigureAwait(false);
        }

        return default!;
    }

    /// <inheritdoc />
    public async ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        if (identifier == "containDialogFocus" && args is ["fc-palette-root"])
        {
            ContainmentCalls++;
            await Containment.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        }

        return default!;
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        DisposeCalls++;
        return ValueTask.CompletedTask;
    }
}
