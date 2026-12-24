#pragma warning disable CA2007
#pragma warning disable xUnit1051
using System.Collections.Immutable;

using Fluxor;

using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Infrastructure.EventStore;
using Hexalith.FrontComposer.Shell.Resources;
using Hexalith.FrontComposer.Shell.State.DataGridNavigation;
using Hexalith.FrontComposer.Shell.State.Navigation;
using Hexalith.FrontComposer.Shell.Tests.Infrastructure.Telemetry;

using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.State.DataGridNavigation;

/// <summary>
/// Story 4-4 T4.5 / D3 — integration-flavoured tests for <see cref="LoadPageEffects"/> using a
/// substitute <see cref="IProjectionPageLoader"/>. Success, exception, and cancellation paths
/// each produce the expected terminal Fluxor action.
/// </summary>
public sealed class LoadPageEffectIntegrationTests {
    private const string ViewKey = "acme:OrdersProjection";

    private static LoadPageEffects MakeSut(
        IProjectionPageLoader loader,
        LoadedPageState? state = null,
        FcShellOptions? shellOptions = null,
        Microsoft.Extensions.Localization.IStringLocalizer<Hexalith.FrontComposer.Shell.Resources.FcShellResources>? localizer = null) {
        IState<LoadedPageState> iState = Substitute.For<IState<LoadedPageState>>();
        iState.Value.Returns(state ?? new LoadedPageState());
        IOptionsMonitor<FcShellOptions> options = Substitute.For<IOptionsMonitor<FcShellOptions>>();
        options.CurrentValue.Returns(shellOptions ?? new FcShellOptions());
        return new LoadPageEffects(iState, loader, NullLogger<LoadPageEffects>.Instance, options, new FakeTimeProvider(), localizer);
    }

    private static LoadPageAction MakeAction(TaskCompletionSource<object> tcs, CancellationToken ct = default) =>
        new(ViewKey, 0, 20, ImmutableDictionary<string, string>.Empty, null, false, null, tcs, ct);

    [Fact]
    public async Task HappyPath_DispatchesLoadPageSucceededWithLoaderItems() {
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        IReadOnlyList<object> items = new object[] { "a", "b" };
        loader.LoadPageAsync(
            Arg.Any<string>(),
            Arg.Any<int>(),
            Arg.Any<int>(),
            Arg.Any<IImmutableDictionary<string, string>>(),
            Arg.Any<string?>(),
            Arg.Any<bool>(),
            Arg.Any<string?>(),
            Arg.Any<CancellationToken>())
        .Returns(Task.FromResult(new ProjectionPageResult(items, TotalCount: 42, ETag: null)));

        LoadPageEffects sut = MakeSut(loader);
        RecordingDispatcher dispatcher = new();
        TaskCompletionSource<object> tcs = new();

        await sut.HandleLoadPageAsync(MakeAction(tcs), dispatcher);

        LoadPageSucceededAction succeeded = dispatcher.Single<LoadPageSucceededAction>();
        succeeded.ViewKey.ShouldBe(ViewKey);
        succeeded.Skip.ShouldBe(0);
        succeeded.Items.ShouldBe(items);
        succeeded.TotalCount.ShouldBe(42);
        succeeded.Take.ShouldBe(20);
    }

    [Theory]
    [InlineData(-1, false, false)]
    [InlineData(-1, false, true)]
    [InlineData(-1, true, false)]
    [InlineData(0, false, false)]
    [InlineData(12, true, false)]
    public async Task DirectPageLoadRejectsNegativeTotalsWithoutReplacingAcceptedState(int totalCount, bool isNotModified, bool filtered)
    {
        int skip = totalCount < 0 ? 9 : 0;
        const int take = 19;
        const int acceptedTotal = 12;
        const long scope = 7;
        const long generation = 2;
        const string localizedFailure = "Localized page load failure";
        IReadOnlyList<object> acceptedRows = ["accepted page"];
        IReadOnlyList<object> returnedRows = totalCount < 0 ? ["malformed provider response"] : isNotModified ? acceptedRows : [];
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<IImmutableDictionary<string, string>>(),
            Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ProjectionPageResult(returnedRows, totalCount, "validator", isNotModified)));
        IStringLocalizer<FcShellResources> localizer = Substitute.For<IStringLocalizer<FcShellResources>>();
        localizer["Am30QueryFailed"].Returns(new LocalizedString("Am30QueryFailed", localizedFailure));

        TaskCompletionSource<object> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        LoadPageAction request = new(ViewKey, skip, take, ImmutableDictionary<string, string>.Empty,
            null, false, filtered ? "match" : null, completion, TestContext.Current.CancellationToken)
        {
            RequestIdentity = "current criteria",
            RequestGeneration = generation,
            OriginScopeGeneration = scope,
        };

        IOptionsMonitor<FcShellOptions> options = Substitute.For<IOptionsMonitor<FcShellOptions>>();
        options.CurrentValue.Returns(new FcShellOptions { MaxUnfilteredItems = acceptedTotal });
        LoadedPageReducers reducers = new(options, NullLogger<LoadedPageReducers>.Instance);
        LoadPageAction previous = request with { Completion = new() };
        LoadedPageState state = LoadedPageReducers.ReduceLoadPage(new LoadedPageState { ScopeGeneration = scope }, previous);
        state = reducers.ReduceLoadPageSucceeded(state, new LoadPageSucceededAction(ViewKey, skip, acceptedRows, acceptedTotal, 0, previous.Completion)
        {
            RequestIdentity = previous.RequestIdentity,
            RequestGeneration = generation,
            OriginScopeGeneration = scope,
        });
        state = LoadedPageReducers.ReduceLoadPage(state, request);
        state = state with { StalePages = state.StalePages.Add((ViewKey, skip)) };
        long acceptedRead = state.SuccessfulReadSequenceByView[ViewKey];
        IState<LoadedPageState> stateReader = Substitute.For<IState<LoadedPageState>>();
        stateReader.Value.Returns(_ => state);
        CapturingLogger<LoadPageEffects> logger = new();
        LoadPageEffects effect = new(stateReader, loader, logger, options, new FakeTimeProvider(), localizer);
        RecordingDispatcher dispatcher = new();
        dispatcher.ActionDispatched += (_, args) => state = args.Action switch
        {
            LoadPageFailedAction failed => LoadedPageReducers.ReduceLoadPageFailed(state, failed),
            LoadPageNotModifiedAction unchanged => LoadedPageReducers.ReduceLoadPageNotModified(state, unchanged),
            LoadPageSucceededAction succeeded => reducers.ReduceLoadPageSucceeded(state, succeeded),
            _ => state,
        };

        await effect.HandleLoadPageAsync(request, dispatcher);

        _ = loader.Received(1).LoadPageAsync("OrdersProjection", skip, filtered ? take : acceptedTotal - skip,
            Arg.Any<IImmutableDictionary<string, string>>(), Arg.Any<string?>(), Arg.Any<bool>(),
            Arg.Any<string?>(), Arg.Any<CancellationToken>());
        state.PendingCompletionsByKey.ShouldBeEmpty();
        if (totalCount < 0)
        {
            state.TotalCountByKey[ViewKey].ShouldBe(acceptedTotal);
            state.SuccessfulReadSequenceByView[ViewKey].ShouldBe(acceptedRead);
            state.StalePages.ShouldContain((ViewKey, skip));
            state.PagesByKey[(ViewKey, skip)].ShouldBeSameAs(acceptedRows);
            LoadPageFailedAction failed = dispatcher.Single<LoadPageFailedAction>();
            failed.RequestIdentity.ShouldBe(request.RequestIdentity);
            failed.RequestGeneration.ShouldBe(generation);
            failed.OriginScopeGeneration.ShouldBe(scope);
            state.ResultsByPage[(ViewKey, skip)].Take.ShouldBe(take);
            state.FailureByKey[ViewKey].ShouldBe(localizedFailure);
            (await Should.ThrowAsync<InvalidDataException>(() => completion.Task)).Message.ShouldBe(localizedFailure);
            CapturedLogEntry warning = logger.Entries.ShouldHaveSingleItem();
            warning.EventId.Name.ShouldBe("ProjectionLoadNegativeCount");
            warning.Level.ShouldBe(LogLevel.Warning);
            warning.Message.ShouldNotContain(ViewKey);
            warning.Exception.ShouldBeNull();
            dispatcher.All<LoadPageSucceededAction>().ShouldBeEmpty();
            dispatcher.All<LoadPageNotModifiedAction>().ShouldBeEmpty();
        }
        else
        {
            state.TotalCountByKey[ViewKey].ShouldBe(totalCount);
            state.PagesByKey[(ViewKey, skip)].ShouldBe(returnedRows);
            (await completion.Task).ShouldBe(returnedRows);
            state.FailureByKey.ShouldBeEmpty();
            state.SuccessfulReadSequenceByView[ViewKey].ShouldBe(acceptedRead + 1);
            state.StalePages.ShouldNotContain((ViewKey, skip));
            logger.Entries.ShouldBeEmpty();
            if (isNotModified)
            {
                dispatcher.Single<LoadPageNotModifiedAction>().TotalCount.ShouldBe(totalCount);
            }
            else
            {
                dispatcher.Single<LoadPageSucceededAction>().TotalCount.ShouldBe(totalCount);
            }
        }
    }

    [Fact]
    public async Task MalformedProviderResultAfterScopeChangeIsCanceledWithoutPublishingFailure()
    {
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        TaskCompletionSource<ProjectionPageResult> provider = new(TaskCreationOptions.RunContinuationsAsynchronously);
        loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<IImmutableDictionary<string, string>>(),
            Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(provider.Task);
        TaskCompletionSource<object> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        LoadPageAction request = MakeAction(completion, TestContext.Current.CancellationToken) with { OriginScopeGeneration = 0 };
        LoadedPageState state = LoadedPageReducers.ReduceLoadPage(new LoadedPageState(), request);
        IState<LoadedPageState> stateReader = Substitute.For<IState<LoadedPageState>>();
        stateReader.Value.Returns(_ => state);
        IOptionsMonitor<FcShellOptions> options = Substitute.For<IOptionsMonitor<FcShellOptions>>();
        options.CurrentValue.Returns(new FcShellOptions());
        CapturingLogger<LoadPageEffects> logger = new();
        LoadPageEffects effect = new(stateReader, loader, logger, options);
        RecordingDispatcher dispatcher = new();

        Task operation = effect.HandleLoadPageAsync(request, dispatcher);
        state = LoadedPageReducers.ReduceScopeChanged(state, new ScopeChangedAction());
        provider.SetResult(new ProjectionPageResult(["retired-scope payload"], -1, null, IsNotModified: true));
        await operation;

        dispatcher.Single<LoadPageCancelledAction>().Completion.ShouldBeSameAs(completion);
        dispatcher.All<LoadPageFailedAction>().ShouldBeEmpty();
        logger.Entries.ShouldBeEmpty();
        state.PagesByKey.ShouldBeEmpty();
        state.PendingCompletionsByKey.ShouldBeEmpty();
        _ = await Should.ThrowAsync<TaskCanceledException>(() => completion.Task);
    }

    [Fact]
    public async Task NullItemsSuccessCarriesRequestedPageSizeIntoFailureReducer() {
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(),
            Arg.Any<IImmutableDictionary<string, string>>(), Arg.Any<string?>(), Arg.Any<bool>(),
            Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ProjectionPageResult(null!, 0, null)));
        TaskCompletionSource<object> completion = new();
        LoadPageAction request = new(ViewKey, 500, 37, ImmutableDictionary<string, string>.Empty,
            null, false, null, completion, CancellationToken.None);
        RecordingDispatcher dispatcher = new();

        await MakeSut(loader).HandleLoadPageAsync(request, dispatcher);
        LoadPageSucceededAction success = dispatcher.Single<LoadPageSucceededAction>();
        success.Take.ShouldBe(37);
        LoadedPageState registered = LoadedPageReducers.ReduceLoadPage(new LoadedPageState(), request);
        IOptionsMonitor<FcShellOptions> monitor = Substitute.For<IOptionsMonitor<FcShellOptions>>();
        monitor.CurrentValue.Returns(new FcShellOptions());
        LoadedPageReducers reducers = new(monitor, NullLogger<LoadedPageReducers>.Instance);
        LoadedPageState failed = reducers.ReduceLoadPageSucceeded(registered, success);
        failed.ResultsByPage[(ViewKey, 500)].Take.ShouldBe(37);
        _ = await Should.ThrowAsync<InvalidOperationException>(async () => await completion.Task);
    }

    [Theory]
    [InlineData(10_000, false, false)]
    [InlineData(10_000, false, true)]
    [InlineData(10_001, true, false)]
    [InlineData(10_001, true, true)]
    public async Task UnfilteredRequest_ClampsTakeAndReportedTotalToMaxUnfilteredItems(int sourceCount, bool capped, bool notModified) {
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        IReadOnlyList<object> items = new object[] { "tail" };
        loader.LoadPageAsync(
            Arg.Any<string>(),
            Arg.Any<int>(),
            Arg.Any<int>(),
            Arg.Any<IImmutableDictionary<string, string>>(),
            Arg.Any<string?>(),
            Arg.Any<bool>(),
            Arg.Any<string?>(),
            Arg.Any<CancellationToken>())
        .Returns(Task.FromResult(new ProjectionPageResult(items, TotalCount: sourceCount, ETag: null, IsNotModified: notModified)));

        LoadPageEffects sut = MakeSut(loader, shellOptions: new FcShellOptions { MaxUnfilteredItems = 10_000 });
        RecordingDispatcher dispatcher = new();
        TaskCompletionSource<object> tcs = new();
        LoadPageAction action = new(ViewKey, 9_990, 50, ImmutableDictionary<string, string>.Empty, null, false, null, tcs, CancellationToken.None);

        await sut.HandleLoadPageAsync(action, dispatcher);

        _ = loader.Received(1).LoadPageAsync(
            Arg.Any<string>(),
            Arg.Is<int>(x => x == 9_990),
            Arg.Is<int>(x => x == 10),
            Arg.Any<IImmutableDictionary<string, string>>(),
            Arg.Any<string?>(),
            Arg.Any<bool>(),
            Arg.Any<string?>(),
            Arg.Any<CancellationToken>());
        IOptionsMonitor<FcShellOptions> monitor = Substitute.For<IOptionsMonitor<FcShellOptions>>();
        monitor.CurrentValue.Returns(new FcShellOptions());
        LoadedPageReducers reducers = new(monitor, NullLogger<LoadedPageReducers>.Instance);
        var previous = new LoadedPageState { UnfilteredTotalCountByKey = ImmutableDictionary<string, int>.Empty.Add(ViewKey, 99) };
        var pending = LoadedPageReducers.ReduceLoadPage(previous, action);
        var accepted = notModified
            ? LoadedPageReducers.ReduceLoadPageNotModified(pending, dispatcher.Single<LoadPageNotModifiedAction>())
            : reducers.ReduceLoadPageSucceeded(pending, dispatcher.Single<LoadPageSucceededAction>());
        accepted.PagesByKey[(ViewKey, action.Skip)].ShouldBe(items);
        accepted.ResultsByPage[(ViewKey, action.Skip)].TotalCount.ShouldBe(10_000);
        accepted.TotalCountByKey[ViewKey].ShouldBe(10_000);
        accepted.UnfilteredTotalCountByKey.ContainsKey(ViewKey).ShouldBe(!capped);
        if (!capped) accepted.UnfilteredTotalCountByKey[ViewKey].ShouldBe(sourceCount);
    }

    [Fact]
    public async Task UnfilteredRequestPastCap_CompletesWithEmptyPageWithoutCallingLoader() {
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        LoadPageEffects sut = MakeSut(loader, shellOptions: new FcShellOptions { MaxUnfilteredItems = 100 });
        RecordingDispatcher dispatcher = new();
        TaskCompletionSource<object> tcs = new();
        LoadPageAction action = new(ViewKey, 100, 50, ImmutableDictionary<string, string>.Empty, null, false, null, tcs, CancellationToken.None);

        await sut.HandleLoadPageAsync(action, dispatcher);

        _ = loader.DidNotReceiveWithAnyArgs().LoadPageAsync(default!, default, default, default!, default, default, default, default);
        LoadPageSucceededAction succeeded = dispatcher.Single<LoadPageSucceededAction>();
        succeeded.Items.ShouldBeEmpty();
        succeeded.TotalCount.ShouldBe(100);
    }

    [Fact]
    public async Task ExceptionPath_DispatchesSafeLoadPageFailure() {
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        loader.LoadPageAsync(
            Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(),
            Arg.Any<IImmutableDictionary<string, string>>(),
            Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<string?>(),
            Arg.Any<CancellationToken>())
        .Returns<Task<ProjectionPageResult>>(_ => throw new InvalidOperationException("loader boom"));

        // Store state shows the TCS is registered, so the defensive finally does NOT fire
        // (since the primary catch block already dispatched the terminal action).
        var stateAfter = new LoadedPageState { PendingCompletionsByKey = ImmutableDictionary<(string ViewKey, int Skip), TaskCompletionSource<object>>.Empty };
        LoadPageEffects sut = MakeSut(loader, stateAfter);
        RecordingDispatcher dispatcher = new();
        TaskCompletionSource<object> tcs = new();

        await sut.HandleLoadPageAsync(MakeAction(tcs), dispatcher);

        LoadPageFailedAction failed = dispatcher.Single<LoadPageFailedAction>();
        failed.ErrorMessage.ShouldBe("Data could not be loaded.");
    }

    [Fact]
    public async Task SchemaMismatch_DispatchesSectionUpdatingCopy() {
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        loader.LoadPageAsync(
            Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(),
            Arg.Any<IImmutableDictionary<string, string>>(),
            Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<string?>(),
            Arg.Any<CancellationToken>())
        .Returns<Task<ProjectionPageResult>>(_ => throw new ProjectionSchemaMismatchException("OrdersProjection"));

        LoadPageEffects sut = MakeSut(loader, new LoadedPageState { PendingCompletionsByKey = ImmutableDictionary<(string ViewKey, int Skip), TaskCompletionSource<object>>.Empty });
        RecordingDispatcher dispatcher = new();
        TaskCompletionSource<object> tcs = new();

        await sut.HandleLoadPageAsync(MakeAction(tcs), dispatcher);

        LoadPageFailedAction failed = dispatcher.Single<LoadPageFailedAction>();
        failed.ErrorMessage.ShouldBe("This section is being updated");
    }

    [Fact]
    public async Task SchemaMismatch_DispatchesSectionUpdatingCopy_AndResolvesTcsViaReducer() {
        // Story 11.7 code review DN-2 — prove AC16 end-to-end by chaining the real effect
        // dispatch with the reducer:
        // ProjectionSchemaMismatchException → LoadPageFailedAction(SectionUpdatingText copy)
        // → reducer fails the pending TCS and removes the pending-completion entry.
        //
        // The SUT is wired with an empty `IState<LoadedPageState>` because the defensive
        // guarantee-terminal-dispatch finally clause in LoadPageEffects dispatches a SECOND
        // LoadPageFailedAction when the substituted state still reports the entry as pending.
        // The reducer assertion uses a real pending state populated separately.
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        loader.LoadPageAsync(
            Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(),
            Arg.Any<IImmutableDictionary<string, string>>(),
            Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<string?>(),
            Arg.Any<CancellationToken>())
        .Returns<Task<ProjectionPageResult>>(_ => throw new ProjectionSchemaMismatchException("OrdersProjection"));

        TaskCompletionSource<object> tcs = new();
        LoadPageAction loadPage = MakeAction(tcs);

        LoadPageEffects sut = MakeSut(loader, new LoadedPageState { PendingCompletionsByKey = ImmutableDictionary<(string ViewKey, int Skip), TaskCompletionSource<object>>.Empty });
        RecordingDispatcher dispatcher = new();
        await sut.HandleLoadPageAsync(loadPage, dispatcher);

        LoadPageFailedAction failed = dispatcher.Single<LoadPageFailedAction>();
        failed.ErrorMessage.ShouldBe("This section is being updated");
        failed.Completion.ShouldBeSameAs(tcs);

        // Drive the dispatched action through the reducer to prove AC16: pending entry
        // removed and the action-carried TCS resolved to InvalidOperationException carrying
        // the localized user-visible copy.
        LoadedPageState pendingState = LoadedPageReducers.ReduceLoadPage(new LoadedPageState(), loadPage);
        pendingState.PendingCompletionsByKey.ContainsKey((ViewKey, 0)).ShouldBeTrue();

        LoadedPageState afterFailure = LoadedPageReducers.ReduceLoadPageFailed(pendingState, failed);
        afterFailure.PendingCompletionsByKey.ContainsKey((ViewKey, 0)).ShouldBeFalse();
        InvalidOperationException tcsException = await Should.ThrowAsync<InvalidOperationException>(async () => await tcs.Task);
        tcsException.Message.ShouldBe("This section is being updated");
    }

    [Fact]
    public async Task CancellationPath_DispatchesLoadPageCancelled() {
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        TaskCompletionSource<ProjectionPageResult> loaderCompletion = new();
        loader.LoadPageAsync(
            Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(),
            Arg.Any<IImmutableDictionary<string, string>>(),
            Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<string?>(),
            Arg.Any<CancellationToken>())
        .Returns(loaderCompletion.Task);

        LoadPageEffects sut = MakeSut(loader);
        RecordingDispatcher dispatcher = new();
        using CancellationTokenSource cts = new();
        TaskCompletionSource<object> tcs = new();
        LoadPageAction action = MakeAction(tcs, cts.Token);

        Task effectTask = sut.HandleLoadPageAsync(action, dispatcher);
        cts.Cancel();
        loaderCompletion.TrySetCanceled(cts.Token);
        await effectTask;

        dispatcher.All<LoadPageCancelledAction>().ShouldNotBeEmpty();
    }
    [Theory]
    [InlineData(ReservedFilterKeys.StatusKey)]
    [InlineData(ReservedFilterKeys.SearchKey)]
    public async Task FilteredLoadsPastTheUnfilteredCapKeepRequestedTakeAndTotal(string filter)
    {
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<IImmutableDictionary<string, string>>(),
            Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ProjectionPageResult(["filtered"], 500, null)));
        LoadPageEffects sut = MakeSut(loader, shellOptions: new FcShellOptions { MaxUnfilteredItems = 100 });
        RecordingDispatcher dispatcher = new();
        LoadPageAction action = new(ViewKey, 110, 50,
            filter == ReservedFilterKeys.StatusKey ? ImmutableDictionary<string, string>.Empty.Add(filter, "active") : ImmutableDictionary<string, string>.Empty,
            null, false, filter == ReservedFilterKeys.SearchKey ? "find" : null, new(), CancellationToken.None);
        await sut.HandleLoadPageAsync(action, dispatcher);
        await loader.Received(1).LoadPageAsync(Arg.Any<string>(), 110, 50, Arg.Any<IImmutableDictionary<string, string>>(),
            Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
        dispatcher.Single<LoadPageSucceededAction>().TotalCount.ShouldBe(500);
    }

    [Theory]
    [InlineData("en", "Data could not be loaded.")]
    [InlineData("fr", "Les données n’ont pas pu être chargées.")]
    public async Task LocalizedFailureAndDefensiveFailureNeverExposeTransportText(string culture, string expected)
    {
        System.Globalization.CultureInfo.CurrentUICulture = new(culture);
        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
        Microsoft.Extensions.DependencyInjection.LoggingServiceCollectionExtensions.AddLogging(services);
        Microsoft.Extensions.DependencyInjection.LocalizationServiceCollectionExtensions.AddLocalization(services);
        using var provider = Microsoft.Extensions.DependencyInjection.ServiceCollectionContainerBuilderExtensions.BuildServiceProvider(services);
        var localizer = Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<Microsoft.Extensions.Localization.IStringLocalizer<Hexalith.FrontComposer.Shell.Resources.FcShellResources>>(provider);
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<IImmutableDictionary<string, string>>(),
            Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns<Task<ProjectionPageResult>>(_ => throw new InvalidOperationException("secret tenant payload"));
        TaskCompletionSource<object> completion = new();
        LoadedPageState registered = new() { PendingCompletionsByKey = new LoadedPageState().PendingCompletionsByKey.SetItem((ViewKey, 0), completion) };
        RecordingDispatcher dispatcher = new();
        await MakeSut(loader, registered, localizer: localizer).HandleLoadPageAsync(MakeAction(completion), dispatcher);
        dispatcher.All<LoadPageFailedAction>().Count.ShouldBe(2);
        dispatcher.All<LoadPageFailedAction>().ShouldAllBe(failure => failure.ErrorMessage == expected);
    }

    [Fact]
    public async Task FatalLoaderFailurePropagates()
    {
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<IImmutableDictionary<string, string>>(),
            Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns<Task<ProjectionPageResult>>(_ => throw (OutOfMemoryException)Activator.CreateInstance(typeof(OutOfMemoryException), "fatal")!);
        await Should.ThrowAsync<OutOfMemoryException>(() => MakeSut(loader).HandleLoadPageAsync(MakeAction(new()), new RecordingDispatcher()));
    }

}
