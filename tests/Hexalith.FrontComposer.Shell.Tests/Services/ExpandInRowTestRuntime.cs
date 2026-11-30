using Microsoft.JSInterop;

namespace Hexalith.FrontComposer.Shell.Tests.Services;

/// <summary>Provides independently controlled import, invocation, and disposal steps.</summary>
internal sealed class ExpandInRowTestRuntime : IJSRuntime, IJSObjectReference {
    private int _importCalls;
    private int _invocationCalls;
    private int _disposalCalls;

    /// <summary>Gets the interop import gate.</summary>
    public TaskCompletionSource ImportCompletion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Gets the initialization invocation gate.</summary>
    public TaskCompletionSource InvocationCompletion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Gets the module disposal gate.</summary>
    public TaskCompletionSource DisposalCompletion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Gets the number of module imports.</summary>
    public int ImportCalls => Volatile.Read(ref _importCalls);

    /// <summary>Gets the number of module initialization calls.</summary>
    public int InvocationCalls => Volatile.Read(ref _invocationCalls);

    /// <summary>Gets the number of module disposal calls.</summary>
    public int DisposalCalls => Volatile.Read(ref _disposalCalls);

    /// <inheritdoc />
    public async ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) {
        switch (identifier) {
            case "import":
                Interlocked.Increment(ref _importCalls);
                await ImportCompletion.Task.ConfigureAwait(false);
                return (TValue)(object)this;
            case "initializeExpandInRow":
                Interlocked.Increment(ref _invocationCalls);
                await InvocationCompletion.Task.ConfigureAwait(false);
                return default!;
            default:
                throw new InvalidOperationException($"Unexpected interop call: {identifier}.");
        }
    }

    /// <inheritdoc />
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
        => throw new NotSupportedException("This fixture exercises interop calls without a cancellation token.");

    /// <inheritdoc />
    public ValueTask DisposeAsync() {
        Interlocked.Increment(ref _disposalCalls);
        return new ValueTask(DisposalCompletion.Task);
    }
}
