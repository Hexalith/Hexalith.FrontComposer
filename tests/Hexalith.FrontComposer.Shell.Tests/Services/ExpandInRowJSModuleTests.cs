using Hexalith.FrontComposer.Shell.Services;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Services;

public sealed class ExpandInRowJSModuleTests {
    [Fact]
    public async Task DisposeBeforeInitializationKeepsImportClosed() {
        ExpandInRowTestRuntime js = new();
        js.ImportCompletion.SetResult();
        js.InvocationCompletion.SetResult();
        js.DisposalCompletion.SetResult();
        ExpandInRowJSModule sut = new(js);

        await sut.DisposeAsync().ConfigureAwait(true);
        await sut.InitializeAsync(default).ConfigureAwait(true);
        await sut.DisposeAsync().ConfigureAwait(true);

        js.ImportCalls.ShouldBe(0);
        js.InvocationCalls.ShouldBe(0);
        js.DisposalCalls.ShouldBe(0);
    }

    [Fact]
    public async Task DisposeSealsPendingSharedImportAndDisposesItOnce() {
        ExpandInRowTestRuntime js = new();
        js.InvocationCompletion.SetResult();
        js.DisposalCompletion.SetResult();
        ExpandInRowJSModule sut = new(js);

        Task firstInitialization = sut.InitializeAsync(default);
        Task secondInitialization = sut.InitializeAsync(default);
        Task disposal = sut.DisposeAsync().AsTask();
        Task repeatDisposal = sut.DisposeAsync().AsTask();
        Task lateInitialization = sut.InitializeAsync(default);

        try {
            js.ImportCalls.ShouldBe(1);
            disposal.IsCompleted.ShouldBeFalse();
            repeatDisposal.IsCompleted.ShouldBeFalse();
            lateInitialization.IsCompletedSuccessfully.ShouldBeTrue();
        }
        finally {
            js.ImportCompletion.SetResult();
            await WaitForAsync(firstInitialization, secondInitialization, disposal, repeatDisposal, lateInitialization).ConfigureAwait(true);
        }

        await sut.InitializeAsync(default).ConfigureAwait(true);
        js.ImportCalls.ShouldBe(1);
        js.InvocationCalls.ShouldBe(0);
        js.DisposalCalls.ShouldBe(1);
    }

    /// <summary>Verifies that disposal tolerates prerender unavailability during a pending import.</summary>
    [Fact]
    public async Task DisposeToleratesPendingImportThatFailsDuringPrerender() {
        ExpandInRowTestRuntime js = new();
        js.InvocationCompletion.SetResult();
        js.DisposalCompletion.SetResult();
        ExpandInRowJSModule sut = new(js);

        Task initialization = sut.InitializeAsync(default);
        Task disposal = sut.DisposeAsync().AsTask();
        js.ImportCompletion.SetException(new InvalidOperationException("Interop is unavailable during prerendering."));

        await WaitForAsync(initialization, disposal).ConfigureAwait(true);
        await sut.DisposeAsync().ConfigureAwait(true);

        js.ImportCalls.ShouldBe(1);
        js.InvocationCalls.ShouldBe(0);
        js.DisposalCalls.ShouldBe(0);
    }

    [Fact]
    public async Task DisposeWaitsForAdmittedInvocationsBeforeReleasingTheModule() {
        ExpandInRowTestRuntime js = new();
        js.ImportCompletion.SetResult();
        js.DisposalCompletion.SetResult();
        ExpandInRowJSModule sut = new(js);

        Task firstInitialization = sut.InitializeAsync(default);
        Task secondInitialization = sut.InitializeAsync(default);
        Task disposal = sut.DisposeAsync().AsTask();
        Task lateInitialization = sut.InitializeAsync(default);

        try {
            js.ImportCalls.ShouldBe(1);
            js.InvocationCalls.ShouldBe(2);
            disposal.IsCompleted.ShouldBeFalse();
            js.DisposalCalls.ShouldBe(0);
            lateInitialization.IsCompletedSuccessfully.ShouldBeTrue();
        }
        finally {
            js.InvocationCompletion.SetResult();
            await WaitForAsync(firstInitialization, secondInitialization, disposal, lateInitialization).ConfigureAwait(true);
        }

        js.InvocationCalls.ShouldBe(2);
        js.DisposalCalls.ShouldBe(1);
    }

    private static Task WaitForAsync(params Task[] operations)
        => Task.WhenAll(operations).WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
}
