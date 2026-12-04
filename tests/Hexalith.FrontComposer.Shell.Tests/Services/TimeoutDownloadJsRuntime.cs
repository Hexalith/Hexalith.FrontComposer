using Microsoft.JSInterop;

namespace Hexalith.FrontComposer.Shell.Tests.Services;

internal sealed class TimeoutDownloadJsRuntime(
    Func<Exception>? transferFailure = null,
    Exception? disposalFailure = null,
    bool cleanupTimesOut = true) : IJSRuntime, IJSObjectReference
{
    public int CleanupAttempts { get; private set; }

    public int DisposalAttempts { get; private set; }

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

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        if (identifier == "cancelDownload")
        {
            CleanupAttempts++;
            return cleanupTimesOut
                ? ValueTask.FromException<TValue>(new TaskCanceledException("interop timeout"))
                : ValueTask.FromResult(default(TValue)!);
        }

        return identifier switch
        {
            "import" => ValueTask.FromResult((TValue)(object)this),
            "downloadStream" when transferFailure is not null => ValueTask.FromException<TValue>(transferFailure()),
            _ => ValueTask.FromResult(default(TValue)!),
        };
    }

    public ValueTask DisposeAsync()
    {
        DisposalAttempts++;
        return disposalFailure is null ? ValueTask.CompletedTask : ValueTask.FromException(disposalFailure);
    }
}
