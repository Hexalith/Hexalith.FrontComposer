using Hexalith.FrontComposer.Shell.Services;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Services;

/// <summary>Verifies that interop cancellation is benign during expand-in-row module disposal.</summary>
public sealed class ExpandInRowJSModuleCancellationTests
{
    /// <summary>Both disposal callers complete when JavaScript cancels the shared disposal.</summary>
    [Fact]
    public async Task DisposeCompletesWhenJavaScriptObjectDisposalIsCanceled()
    {
        ExpandInRowTestRuntime js = new();
        js.ImportCompletion.SetResult();
        js.InvocationCompletion.SetResult();
        ExpandInRowJSModule sut = new(js);
        await sut.InitializeAsync(default).ConfigureAwait(true);

        Task firstDisposal = sut.DisposeAsync().AsTask();
        Task repeatedDisposal = sut.DisposeAsync().AsTask();
        js.DisposalCompletion.SetCanceled(TestContext.Current.CancellationToken);

        await Task.WhenAll(firstDisposal, repeatedDisposal)
            .WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken)
            .ConfigureAwait(true);

        js.DisposalCalls.ShouldBe(1);
    }
}
