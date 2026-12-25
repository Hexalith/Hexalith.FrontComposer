#pragma warning disable CA2007
using System.Collections.Immutable;

using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.State.DataGridNavigation;
using Hexalith.FrontComposer.Shell.State.Navigation;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.State.DataGridNavigation;

/// <summary>
/// Story 4-4 T4.4 / D3 / D4 / D6 / D7 — PURE reducer tests for <see cref="LoadedPageReducers"/>
/// and <see cref="VirtualizationViewStateReducers"/>. None of these tests assert on chained
/// dispatches: reducers never dispatch (persistence effects do).
/// </summary>
public sealed class LoadPageReducerTests {
    [Fact]
    public async Task EvictedOutOfRangeEmptyPageIsRestoredByCurrentUnchangedRead()
    {
        LoadedPageReducers reducers = MakeReducers(maxCachedPages: 1);
        LoadedPageState state = new() { ScopeGeneration = 3 };
        state = reducers.ReduceLoadPageSucceeded(state,
            new LoadPageSucceededAction(ViewKey, 10, [], 5, 0) { OriginScopeGeneration = 3 });
        state = reducers.ReduceLoadPageSucceeded(state,
            new LoadPageSucceededAction(ViewKey, 0, ["row"], 5, 0) { OriginScopeGeneration = 3 });
        state.PagesByKey.ShouldNotContainKey((ViewKey, 10));
        state = LoadedPageReducers.ReduceMarkProjectionStale(state,
            new MarkProjectionStaleAction(ViewKey, 10, 3, string.Empty, null));
        TaskCompletionSource<object> completion = new();
        state = LoadedPageReducers.ReduceLoadPage(state,
            MakeLoadPage(ViewKey, 10, completion) with { OriginScopeGeneration = 3 });
        LoadPageNotModifiedAction unchanged = new(ViewKey, 10, [], completion)
            { OriginScopeGeneration = 3, TotalCount = 5 };

        LoadedPageState restored = LoadedPageReducers.ReduceLoadPageNotModified(state, unchanged);

        restored.PagesByKey[(ViewKey, 10)].ShouldBeEmpty();
        restored.TotalCountByKey[ViewKey].ShouldBe(5);
        restored.StalePages.ShouldNotContain((ViewKey, 10));
        restored.SuccessfulReadSequenceByPage.ShouldContainKey((ViewKey, 10));
        restored.PendingCompletionsByKey.ShouldNotContainKey((ViewKey, 10));
        ((IReadOnlyList<object>)await completion.Task).ShouldBeEmpty();
        LoadedPageReducers.ReduceLoadPageNotModified(restored, unchanged).ShouldBeSameAs(restored);
    }

    [Fact]
    public async Task EvictedInRangeEmptyPageDoesNotBecomeFreshWithoutRowEvidence()
    {
        LoadedPageState state = new() { ScopeGeneration = 3 };
        TaskCompletionSource<object> completion = new();
        state = LoadedPageReducers.ReduceLoadPage(state,
            MakeLoadPage(ViewKey, 0, completion) with { OriginScopeGeneration = 3 });
        LoadPageNotModifiedAction unchanged = new(ViewKey, 0, [], completion)
            { OriginScopeGeneration = 3, TotalCount = 5 };

        LoadedPageState unresolved = LoadedPageReducers.ReduceLoadPageNotModified(state, unchanged);

        unresolved.PagesByKey.ShouldNotContainKey((ViewKey, 0));
        unresolved.StalePages.ShouldContain((ViewKey, 0));
        unresolved.SuccessfulReadSequenceByPage.ShouldNotContainKey((ViewKey, 0));
        unresolved.PendingCompletionsByKey.ShouldNotContainKey((ViewKey, 0));
        _ = await Should.ThrowAsync<InvalidOperationException>(async () => await completion.Task);
    }

    [Fact]
    public void RestoringOutOfRangeEmptyPageKeepsAnotherFailedOffsetAvailableForRetry()
    {
        LoadedPageResult failed = new(1, string.Empty, 0, true, false, 20, 20)
            { ErrorMessage = "Am30QueryFailed" };
        LoadedPageState state = new() {
            ScopeGeneration = 2,
            ResultsByPage = ImmutableDictionary<(string ViewKey, int Skip), LoadedPageResult>.Empty
                .Add((ViewKey, 20), failed),
            FailureByKey = ImmutableDictionary<string, string>.Empty.Add(ViewKey, "Am30QueryFailed"),
        };

        LoadedPageState restored = LoadedPageReducers.ReduceLoadPageNotModified(state,
            new LoadPageNotModifiedAction(ViewKey, 10, []) { OriginScopeGeneration = 2, TotalCount = 5 });

        restored.PagesByKey[(ViewKey, 10)].ShouldBeEmpty();
        restored.ResultsByPage[(ViewKey, 20)].ShouldBe(failed);
        restored.FailureByKey[ViewKey].ShouldBe("Am30QueryFailed");
    }

    [Fact]
    public void GenuineReadSequenceSurvivesCriteriaInvalidationAndAdvancesForMatchingUnchangedReadsOnly()
    {
        LoadedPageReducers reducers = MakeReducers();
        LoadedPageState state = new() { ScopeGeneration = 2 };
        state = reducers.ReduceLoadPageSucceeded(state, new LoadPageSucceededAction(ViewKey, 0, ["cached"], 1, 0)
            { OriginScopeGeneration = 2, RequestIdentity = "a", RequestGeneration = 1 });
        state.SuccessfulReadSequenceByView[ViewKey].ShouldBe(1);
        state = reducers.ReduceLoadPageSucceeded(state, new LoadPageSucceededAction("other", 0, ["other"], 1, 0)
            { OriginScopeGeneration = 2 });
        TaskCompletionSource<object> pending = new();
        state = LoadedPageReducers.ReduceLoadPage(state, MakeLoadPage(ViewKey, 0, pending)
            with { RequestIdentity = "b", RequestGeneration = 2 });
        state.ResultsByPage.Keys.ShouldNotContain(key => key.ViewKey == ViewKey);
        state.SuccessfulReadSequenceByView[ViewKey].ShouldBe(1);
        LoadPageNotModifiedAction matching = new(ViewKey, 0, ["cached"], pending)
            { OriginScopeGeneration = 2, RequestIdentity = "b", RequestGeneration = 2, TotalCount = 1 };
        LoadedPageReducers.ReduceLoadPageNotModified(state, matching with { RequestGeneration = 1 }).ShouldBeSameAs(state);
        LoadedPageReducers.ReduceLoadPageNotModified(state, matching with { OriginScopeGeneration = 1 }).ShouldBeSameAs(state);
        state = LoadedPageReducers.ReduceLoadPageNotModified(state, matching);
        state.SuccessfulReadSequenceByView[ViewKey].ShouldBe(2);
        state.SuccessfulReadSequenceByView["other"].ShouldBe(1);
        LoadedPageReducers.ReduceLoadPageNotModified(state, matching).ShouldBeSameAs(state);
        LoadedPageReducers.ReduceScopeChanged(state, new ScopeChangedAction()).SuccessfulReadSequenceByView.ShouldBeEmpty();
    }

    [Fact]
    public void ReduceFallbackSuccess_PriorScopeGeneration_DoesNotRefillPage() {
        LoadedPageReducers reducers = MakeReducers();
        LoadedPageState cleared = LoadedPageReducers.ReduceScopeChanged(new LoadedPageState(), new ScopeChangedAction());
        LoadPageSucceededAction old = new("view", 0, ["old"], 1, 0) { OriginScopeGeneration = 0 };
        reducers.ReduceLoadPageSucceeded(cleared, old).ShouldBeSameAs(cleared);

        LoadPageSucceededAction current = new("view", 0, ["current"], 1, 0) {
            OriginScopeGeneration = cleared.ScopeGeneration,
        };
        LoadedPageState populated = reducers.ReduceLoadPageSucceeded(cleared, current);
        populated.PagesByKey[("view", 0)].Single().ShouldBe("current");
    }

    [Fact]
    public void FailedBackgroundLaneStaysStaleUntilItsOwnReadRecovers()
    {
        LoadedPageReducers reducers = MakeReducers();
        LoadedPageState initial = new() { ScopeGeneration = 3,
            ActiveRequestIdentityByView = ImmutableDictionary<string, string>.Empty.Add(ViewKey, "request"),
            ActiveRequestGenerationByView = ImmutableDictionary<string, long>.Empty.Add(ViewKey, 4),
            PagesByKey = ImmutableDictionary<(string ViewKey, int Skip), IReadOnlyList<object>>.Empty.Add((ViewKey, 0), ["cached"]),
        };
        MarkProjectionStaleAction failure = new(ViewKey, 0, 3, "request", 4);
        LoadedPageState stale = LoadedPageReducers.ReduceMarkProjectionStale(initial, failure);
        stale.StalePages.ShouldContain((ViewKey, 0));
        stale.PagesByKey[(ViewKey, 0)].Single().ShouldBe("cached");
        LoadedPageState unrelated = reducers.ReduceLoadPageSucceeded(stale,
            new LoadPageSucceededAction(ViewKey, 500, ["other page"], 501, 0) { OriginScopeGeneration = 3, RequestIdentity = "request", RequestGeneration = 4 });
        unrelated.StalePages.ShouldContain((ViewKey, 0));
        LoadedPageReducers.ReduceMarkProjectionStale(unrelated, failure with { OriginScopeGeneration = 2 }).ShouldBeSameAs(unrelated);
        LoadedPageReducers.ReduceMarkProjectionStale(unrelated, failure with { RequestGeneration = 3 }).ShouldBeSameAs(unrelated);
        LoadedPageState recovered = reducers.ReduceLoadPageSucceeded(unrelated,
            new LoadPageSucceededAction(ViewKey, 0, ["fresh"], 501, 0) { OriginScopeGeneration = 3, RequestIdentity = "request", RequestGeneration = 4 });
        recovered.StalePages.ShouldBeEmpty();
        LoadedPageState notModified = LoadedPageReducers.ReduceLoadPageNotModified(stale,
            new LoadPageNotModifiedAction(ViewKey, 0, ["cached"]) { OriginScopeGeneration = 3, RequestIdentity = "request", RequestGeneration = 4 });
        notModified.StalePages.ShouldBeEmpty();
    }

    private const string ViewKey = "acme:OrdersProjection";

    private static LoadedPageReducers MakeReducers(int maxCachedPages = 200) {
        IOptionsMonitor<FcShellOptions> monitor = Substitute.For<IOptionsMonitor<FcShellOptions>>();
        monitor.CurrentValue.Returns(new FcShellOptions { MaxCachedPages = maxCachedPages });
        return new LoadedPageReducers(monitor, NullLogger<LoadedPageReducers>.Instance);
    }

    private static LoadPageAction MakeLoadPage(string viewKey, int skip, TaskCompletionSource<object> tcs) =>
        new(viewKey, skip, take: 20, ImmutableDictionary<string, string>.Empty, null, false, null, tcs, CancellationToken.None);

    [Theory]
    [InlineData("2147483647:x", null, 1)]
    [InlineData("-1:02147483647:x", null, 1)]
    [InlineData("99:x", null, 1)]
    [InlineData("-1:02:x", null, 1)]
    [InlineData("-1:0-1:", null, 1)]
    [InlineData("2:Id11:x", null, 42)]
    [InlineData("-1:02147483647:x", true, 42)]
    [InlineData("-1:01:x", false, 1)]
    public void StandalonePageInfersFilterOnlyFromCompleteRequestParts(
        string identity, bool? isFiltered, int expectedUnfilteredTotal)
    {
        // With no registered request, the identity is the fallback for an omitted filter flag.
        LoadedPageState state = new() {
            UnfilteredTotalCountByKey = ImmutableDictionary<string, int>.Empty.Add(ViewKey, 42),
        };
        LoadPageSucceededAction action = new(ViewKey, 0, ["row"], 1, 0) {
            RequestIdentity = identity,
            IsFiltered = isFiltered,
        };

        LoadedPageState result = MakeReducers().ReduceLoadPageSucceeded(state, action);

        result.PagesByKey[(ViewKey, 0)].Single().ShouldBe("row");
        result.TotalCountByKey[ViewKey].ShouldBe(1);
        result.UnfilteredTotalCountByKey[ViewKey].ShouldBe(expectedUnfilteredTotal);
    }

    [Theory]
    [InlineData("2147483647:x")]
    [InlineData("-1:02147483647:x")]
    public void UnchangedReadRestoresMissingPageDespiteOversizedIdentityPart(string identity)
    {
        LoadedPageState state = new() { ScopeGeneration = 3 };
        LoadPageNotModifiedAction action = new(ViewKey, 0, ["cached"]) {
            OriginScopeGeneration = 3,
            RequestIdentity = identity,
            TotalCount = 1,
        };

        LoadedPageState restored = LoadedPageReducers.ReduceLoadPageNotModified(state, action);

        restored.PagesByKey[(ViewKey, 0)].Single().ShouldBe("cached");
        restored.UnfilteredTotalCountByKey[ViewKey].ShouldBe(1);
    }

    [Fact]
    public async Task ReduceLoadPageSucceeded_HappyPath_WritesPageTotalElapsedAndResolvesTcs() {
        LoadedPageReducers reducers = MakeReducers();
        TaskCompletionSource<object> tcs = new();

        LoadedPageState mid = LoadedPageReducers.ReduceLoadPage(new LoadedPageState(), MakeLoadPage(ViewKey, 0, tcs));

        IReadOnlyList<object> items = new object[] { 1, 2, 3 };
        LoadedPageState after = reducers.ReduceLoadPageSucceeded(
            mid,
            new LoadPageSucceededAction(ViewKey, 0, items, totalCount: 42, elapsedMs: 17));

        after.PagesByKey[(ViewKey, 0)].ShouldBe(items);
        after.TotalCountByKey[ViewKey].ShouldBe(42);
        after.LastElapsedMsByKey[ViewKey].ShouldBe(17L);
        after.PendingCompletionsByKey.ContainsKey((ViewKey, 0)).ShouldBeFalse();
        object resolved = await tcs.Task;
        resolved.ShouldBe(items);
    }

    [Fact]
    public async Task ReduceLoadPageFailed_ResolvesTcsWithException_AndRemovesEntry() {
        LoadedPageReducers reducers = MakeReducers();
        TaskCompletionSource<object> tcs = new();
        LoadedPageState mid = LoadedPageReducers.ReduceLoadPage(new LoadedPageState(), MakeLoadPage(ViewKey, 0, tcs));

        LoadedPageState after = LoadedPageReducers.ReduceLoadPageFailed(
            mid, new LoadPageFailedAction(ViewKey, 0, "boom"));

        after.PendingCompletionsByKey.ContainsKey((ViewKey, 0)).ShouldBeFalse();
        InvalidOperationException ex = await Should.ThrowAsync<InvalidOperationException>(async () => await tcs.Task);
        ex.Message.ShouldBe("boom");
        _ = reducers;
    }

    [Fact]
    public async Task ReduceLoadPageCancelled_ResolvesTcsAsCanceled_AndRemovesEntry() {
        TaskCompletionSource<object> tcs = new();
        LoadedPageState mid = LoadedPageReducers.ReduceLoadPage(new LoadedPageState(), MakeLoadPage(ViewKey, 0, tcs));

        LoadedPageState after = LoadedPageReducers.ReduceLoadPageCancelled(
            mid, new LoadPageCancelledAction(ViewKey, 0));

        after.PendingCompletionsByKey.ContainsKey((ViewKey, 0)).ShouldBeFalse();
        _ = await Should.ThrowAsync<TaskCanceledException>(async () => await tcs.Task);
    }

    [Fact]
    public async Task ReduceClearPendingPages_SweepsAllEntriesForViewKey() {
        TaskCompletionSource<object> tcs0 = new();
        TaskCompletionSource<object> tcs20 = new();
        TaskCompletionSource<object> tcsOther = new();

        var mid = new LoadedPageState();
        mid = LoadedPageReducers.ReduceLoadPage(mid, MakeLoadPage(ViewKey, 0, tcs0));
        mid = LoadedPageReducers.ReduceLoadPage(mid, MakeLoadPage(ViewKey, 20, tcs20));
        mid = LoadedPageReducers.ReduceLoadPage(mid, MakeLoadPage("other:Proj", 0, tcsOther));

        LoadedPageState after = LoadedPageReducers.ReduceClearPendingPages(
            mid, new ClearPendingPagesAction(ViewKey));

        after.PendingCompletionsByKey.Count.ShouldBe(1);
        after.PendingCompletionsByKey.ContainsKey(("other:Proj", 0)).ShouldBeTrue();
        _ = await Should.ThrowAsync<TaskCanceledException>(async () => await tcs0.Task);
        _ = await Should.ThrowAsync<TaskCanceledException>(async () => await tcs20.Task);
        tcsOther.Task.IsCompleted.ShouldBeFalse();
    }

    [Fact]
    public void ReleasedGenerationCannotClearReplacementPendingPage()
    {
        var owners = Hexalith.FrontComposer.Shell.Services.DataGridViewOwnership.For(NSubstitute.Substitute.For<Fluxor.IDispatcher>());
        long first = owners.Register(ViewKey);
        owners.Release(ViewKey).ShouldBeTrue();
        ClearPendingPagesAction oldCleanup = new(ViewKey) { StillFinalOwner = () => owners.CanDispose(ViewKey, first) };

        long replacement = owners.Register(ViewKey);
        TaskCompletionSource<object> pending = new();
        LoadedPageState state = LoadedPageReducers.ReduceLoadPage(new LoadedPageState(), MakeLoadPage(ViewKey, 0, pending));
        LoadedPageReducers.ReduceClearPendingPages(state, oldCleanup).ShouldBeSameAs(state);
        pending.Task.IsCompleted.ShouldBeFalse();
        owners.Release(ViewKey).ShouldBeTrue();
        LoadedPageReducers.ReduceClearPendingPages(state,
            new ClearPendingPagesAction(ViewKey) { StillFinalOwner = () => owners.CanDispose(ViewKey, replacement) })
            .PendingCompletionsByKey.ShouldBeEmpty();
    }

    [Fact]
    public void ColumnVisibilityChangedReducer_UpdatesHiddenCsv_NoChainedDispatch() {
        DataGridNavigationState state = new(ImmutableDictionary<string, GridViewSnapshot>.Empty, Cap: 50);

        DataGridNavigationState afterHide = VirtualizationViewStateReducers.ReduceColumnVisibilityChanged(
            state, new ColumnVisibilityChangedAction(ViewKey, "Created", isVisible: false));

        afterHide.ViewStates[ViewKey].Filters[VirtualizationReservedKeys.HiddenColumnsKey].ShouldBe("Created");

        DataGridNavigationState afterAddSecond = VirtualizationViewStateReducers.ReduceColumnVisibilityChanged(
            afterHide, new ColumnVisibilityChangedAction(ViewKey, "Priority", isVisible: false));
        afterAddSecond.ViewStates[ViewKey].Filters[VirtualizationReservedKeys.HiddenColumnsKey].ShouldBe("Created,Priority");

        DataGridNavigationState afterReveal = VirtualizationViewStateReducers.ReduceColumnVisibilityChanged(
            afterAddSecond, new ColumnVisibilityChangedAction(ViewKey, "Created", isVisible: true));
        afterReveal.ViewStates[ViewKey].Filters[VirtualizationReservedKeys.HiddenColumnsKey].ShouldBe("Priority");

        DataGridNavigationState afterRemoveLast = VirtualizationViewStateReducers.ReduceColumnVisibilityChanged(
            afterReveal, new ColumnVisibilityChangedAction(ViewKey, "Priority", isVisible: true));
        afterRemoveLast.ViewStates[ViewKey].Filters[VirtualizationReservedKeys.HiddenColumnsKey].ShouldBe(string.Empty);
    }

    [Fact]
    public void LaneLatch_DoesNotOscillate_OnSecondaryLoadPageDispatches() {
        TaskCompletionSource<object> first = new();
        TaskCompletionSource<object> second = new();
        var state = new LoadedPageState();

        // First dispatch latches server-side lane.
        state = LoadedPageReducers.ReduceLoadPage(state, MakeLoadPage(ViewKey, 0, first));
        state.LaneByKey[ViewKey].ShouldBe(VirtualizationLane.ServerSide);

        // Subsequent dispatches preserve the initial latch.
        state = LoadedPageReducers.ReduceLoadPage(state, MakeLoadPage(ViewKey, 20, second));
        state.LaneByKey[ViewKey].ShouldBe(VirtualizationLane.ServerSide);
        state.LaneByKey.Count.ShouldBe(1);
    }
}
