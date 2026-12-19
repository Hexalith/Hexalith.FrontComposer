using Microsoft.JSInterop;

namespace Hexalith.FrontComposer.Shell.Tests.Components.Layout;

/// <summary>Controls and records palette keyboard module invocations for disposal-race tests.</summary>
/// <param name="holdRegistration">When true, holds <c>registerPaletteKeyFilter</c> until <see cref="Registration"/> completes.</param>
/// <param name="holdFocus">When true, holds <c>focusElement</c> until <see cref="Focus"/> completes.</param>
/// <param name="throwOnFocus">When true, throws <see cref="JSException"/> after <see cref="Focus"/> completes.</param>
internal sealed class HeldPaletteKeyboardModule(
    bool holdRegistration = false,
    bool holdFocus = false,
    bool throwOnFocus = false) : IJSObjectReference
{
    /// <summary>Gets the release signal for <c>registerPaletteKeyFilter</c>.</summary>
    public TaskCompletionSource Registration { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Gets the release signal for <c>focusElement</c>.</summary>
    public TaskCompletionSource Focus { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Gets the number of <c>registerPaletteKeyFilter</c> invocations.</summary>
    public int RegisterCalls { get; private set; }

    /// <summary>Gets the number of <c>unregisterPaletteKeyFilter</c> invocations.</summary>
    public int UnregisterCalls { get; private set; }

    /// <summary>Gets the number of <c>focusElement</c> invocations.</summary>
    public int FocusCalls { get; private set; }

    /// <summary>Gets the number of <see cref="DisposeAsync"/> invocations.</summary>
    public int DisposeCalls { get; private set; }

    /// <inheritdoc />
    public async ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
        switch (identifier)
        {
            case "registerPaletteKeyFilter":
                RegisterCalls++;
                if (holdRegistration)
                {
                    await Registration.Task.ConfigureAwait(false);
                }

                break;

            case "unregisterPaletteKeyFilter":
                UnregisterCalls++;
                break;

            case "focusElement":
                FocusCalls++;
                if (holdFocus)
                {
                    await Focus.Task.ConfigureAwait(false);
                }

                if (throwOnFocus)
                {
                    throw new JSException("Simulated focusElement failure after disposal.");
                }

                break;

            default:
                break;
        }

        return default!;
    }

    /// <inheritdoc />
    public async ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        switch (identifier)
        {
            case "registerPaletteKeyFilter":
                RegisterCalls++;
                if (holdRegistration)
                {
                    await Registration.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
                }

                break;

            case "unregisterPaletteKeyFilter":
                UnregisterCalls++;
                break;

            case "focusElement":
                FocusCalls++;
                if (holdFocus)
                {
                    await Focus.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
                }

                if (throwOnFocus)
                {
                    throw new JSException("Simulated focusElement failure after disposal.");
                }

                break;

            default:
                break;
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
