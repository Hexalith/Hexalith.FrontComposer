using Microsoft.JSInterop;

namespace Hexalith.FrontComposer.Shell.Tests.Components.Layout;

/// <summary>Holds distinct focus-module imports across renders and disposal.</summary>
internal sealed class HeldRouteFocusRuntime : IJSRuntime
{
    /// <summary>Gets the first pending import controlled by the test.</summary>
    public TaskCompletionSource<IJSObjectReference> Import { get; } = new();

    /// <summary>Gets the distinct result for the second import attempt.</summary>
    public TaskCompletionSource<IJSObjectReference> SecondImport { get; } = new();

    /// <summary>Gets the number of import requests made by the component.</summary>
    public int ImportAttempts { get; private set; }

    /// <inheritdoc />
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Blazor", "BL0016", Justification = "Test-only JS fake forwarding; faults and cancellation must propagate unchanged so the component or service caller handles them under test.")]
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
        try
        {
            return InvokeAsync<TValue>(identifier, CancellationToken.None, args);
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException or OperationCanceledException)
        {
            return ValueTask.FromException<TValue>(ex);
        }
    }

    /// <inheritdoc />
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        ImportAttempts++;
        Task<IJSObjectReference> result = ImportAttempts == 1 ? Import.Task : SecondImport.Task;
        return new((Task<TValue>)(object)result.WaitAsync(cancellationToken));
    }
}
