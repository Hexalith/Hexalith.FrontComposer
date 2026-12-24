using System.Collections.Immutable;
using System.Reflection;

using Bunit;

using Counter.Domain;

using Fluxor;

using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Components.DataGrid;
using Hexalith.FrontComposer.Shell.Services;
using Hexalith.FrontComposer.Shell.Services.Announcements;
using Hexalith.FrontComposer.Shell.State.DataGridNavigation;
using Hexalith.FrontComposer.Shell.State.ExpandedRow;

using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Generated;

/// <summary>Rendered coverage for the generated StatusOverview hidden group.</summary>
public sealed class StatusOverviewAnnouncementTests : GeneratedComponentTestBase
{
    public StatusOverviewAnnouncementTests() : base(typeof(CounterProjection).Assembly)
    {
    }

    [Fact]
    public async Task MeasuredStatusRowsRemountTheVirtualizerWithTheirActualHeight()
    {
        Services.AddSingleton(Substitute.For<IEmptyStateCtaResolver>());
        Services.AddFluxor(options => options.ScanTypes(typeof(StatusOverviewAnnouncementProjectionFeature),
            typeof(StatusOverviewAnnouncementProjectionReducers)));
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new StatusOverviewAnnouncementProjectionLoadedAction("initial", Rows(true))
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<StatusOverviewAnnouncementProjectionView> cut = Render<StatusOverviewAnnouncementProjectionView>();
        var firstGrid = cut.Find("table.fc-projection-grid[data-fc-grid-item-size]");
        float defaultHeight = float.Parse(firstGrid.GetAttribute("data-fc-grid-item-size")!, System.Globalization.CultureInfo.InvariantCulture);
        string instanceId = (string)typeof(StatusOverviewAnnouncementProjectionView)
            .GetField("_gridInstanceId", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(cut.Instance)!;

        await cut.InvokeAsync(() => cut.Instance.HandleRowMetricsAsync(instanceId, 88, defaultHeight));
        cut.WaitForAssertion(() => cut.Find("table.fc-projection-grid").GetAttribute("data-fc-grid-item-size").ShouldBe("88"));
        ReferenceEquals(firstGrid, cut.Find("table.fc-projection-grid")).ShouldBeFalse();

        await cut.InvokeAsync(() => cut.Instance.HandleRowMetricsAsync(instanceId, 4097, defaultHeight));
        cut.WaitForAssertion(() => cut.Find("table.fc-projection-grid").GetAttribute("data-fc-grid-item-size").ShouldBe("4097"));
    }

    [Fact]
    public async Task DistinctStatusesWithTheSameDisplayLabelDispatchDistinctKeys()
    {
        Services.AddSingleton(Substitute.For<IEmptyStateCtaResolver>());
        Services.AddFluxor(options => options.ScanTypes(typeof(StatusOverviewAnnouncementProjectionFeature),
            typeof(StatusOverviewAnnouncementProjectionReducers)));
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        IRenderedComponent<StatusOverviewAnnouncementProjectionView> cut = Render<StatusOverviewAnnouncementProjectionView>();
        List<object> expandedKeys = [];
        dispatcher.ActionDispatched += (_, args) => {
            if (args.Action is ExpandRowAction expand) {
                expandedKeys.Add(expand.ItemKey);
            }
        };

        MethodInfo click = typeof(StatusOverviewAnnouncementProjectionView)
            .GetMethod("HandleStatusOverviewRowClickAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        Type rowType = click.GetParameters()[0].ParameterType;
        foreach (StatusOverviewAnnouncementState status in new[] { StatusOverviewAnnouncementState.Open, StatusOverviewAnnouncementState.Closed }) {
            object row = Activator.CreateInstance(rowType, status, "Shared display label", 1, (long)status, Array.Empty<StatusOverviewAnnouncementProjection>())!;
            await cut.InvokeAsync(() => (Task)click.Invoke(cut.Instance, [row])!);
        }

        expandedKeys.ShouldBe(["0", "1"]);
    }

    [Fact]
    public async Task ExpandedStatusShowsEveryLoadedRecordInItsGroup()
    {
        Services.AddSingleton(Substitute.For<IEmptyStateCtaResolver>());
        Services.AddFluxor(options => options.ScanTypes(typeof(StatusOverviewAnnouncementProjectionFeature),
            typeof(StatusOverviewAnnouncementProjectionReducers)));
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new StatusOverviewAnnouncementProjectionLoadedAction("initial",
            [new() { Id = "first-ticket", Status = StatusOverviewAnnouncementState.Open },
             new() { Id = "second-ticket", Status = StatusOverviewAnnouncementState.Open },
             new() { Id = "other-ticket", Status = StatusOverviewAnnouncementState.Closed }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        IRenderedComponent<StatusOverviewAnnouncementProjectionView> cut = Render<StatusOverviewAnnouncementProjectionView>();
        ExpandedRowFeature expansion = Services.GetRequiredService<ExpandedRowFeature>();
        await cut.InvokeAsync(() => expansion.RestoreState(new ExpandedRowState {
            ExpandedByViewKey = ImmutableDictionary<string, ExpandedRowEntry>.Empty
                .Add(EphemeralKey(cut), new ExpandedRowEntry("0", DateTimeOffset.UtcNow)),
        }));

        string details = cut.Find(".fc-expand-in-row-detail").TextContent;
        details.ShouldContain("2 in current results");
        details.ShouldContain("first-ticket");
        details.ShouldContain("second-ticket");
        details.ShouldNotContain("other-ticket");
    }

    [Fact]
    public async Task StatusGroupsHonorTheUnfilteredCapButUseAllRowsForFiltering()
    {
        Services.Configure<Hexalith.FrontComposer.Shell.Options.FcShellOptions>(options =>
        {
            options.VirtualizationServerSideThreshold = 250;
            options.MaxUnfilteredItems = 500;
        });
        Services.AddSingleton(Substitute.For<IEmptyStateCtaResolver>());
        Services.AddFluxor(options => options.ScanTypes(typeof(StatusOverviewAnnouncementProjectionFeature),
            typeof(StatusOverviewAnnouncementProjectionReducers)));
        await InitializeStoreAsync();
        StatusOverviewAnnouncementProjection[] rows = [.. Enumerable.Range(1, 501)
            .Select(i => new StatusOverviewAnnouncementProjection
            {
                Id = $"ticket-{i}",
                Status = i == 501 ? StatusOverviewAnnouncementState.Closed : StatusOverviewAnnouncementState.Open,
            })];
        Services.GetRequiredService<IDispatcher>().Dispatch(new StatusOverviewAnnouncementProjectionLoadedAction("initial", rows)
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<StatusOverviewAnnouncementProjectionView> cut = Render<StatusOverviewAnnouncementProjectionView>();
        Type group = typeof(StatusOverviewAnnouncementProjectionView)
            .GetMethod("HandleStatusOverviewRowClickAsync", BindingFlags.Instance | BindingFlags.NonPublic)!.GetParameters()[0].ParameterType;
        MethodInfo fill = typeof(GeneratedComponentTestBase).GetMethod(nameof(FillGridViewportAsync), BindingFlags.Static | BindingFlags.NonPublic)!
            .MakeGenericMethod(group);
        await ((Task)fill.Invoke(null, [cut])!).ConfigureAwait(true);
        cut.Find("[data-testid='fc-max-items-cap-notice']").TextContent.ShouldContain("500");
        cut.FindAll("tbody tr.fluent-data-grid-row").ShouldHaveSingleItem().TextContent.ShouldContain("Open");

        string viewKey = "Tickets:" + typeof(StatusOverviewAnnouncementProjection).FullName;
        GridViewSnapshot filter = new(0, ImmutableDictionary<string, string>.Empty.Add("Status", "Closed"),
            null, false, null, null, DateTimeOffset.UtcNow);
        DataGridNavigationState nav = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
        await cut.InvokeAsync(() => Services.GetRequiredService<DataGridNavigationFeature>().RestoreState(
            nav with { ViewStates = nav.ViewStates.SetItem(viewKey, filter) }));
        await ((Task)fill.Invoke(null, [cut])!).ConfigureAwait(true);
        cut.FindAll("[data-testid='fc-max-items-cap-notice']").ShouldBeEmpty();
        cut.FindAll("tbody tr.fluent-data-grid-row").ShouldHaveSingleItem().TextContent.ShouldContain("Closed");
    }

    [Fact]
    public async Task ExpandedStatusPagesThroughLoadedDetails()
    {
        Services.AddSingleton(Substitute.For<IEmptyStateCtaResolver>());
        Services.AddFluxor(options => options.ScanTypes(typeof(StatusOverviewAnnouncementProjectionFeature),
            typeof(StatusOverviewAnnouncementProjectionReducers)));
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        StatusOverviewAnnouncementProjection[] rows = [.. Enumerable.Range(1, 21)
            .Select(index => new StatusOverviewAnnouncementProjection { Id = $"ticket-{index:D2}", Status = StatusOverviewAnnouncementState.Open })];
        dispatcher.Dispatch(new StatusOverviewAnnouncementProjectionLoadedAction("pages", rows)
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        IRenderedComponent<StatusOverviewAnnouncementProjectionView> cut = Render<StatusOverviewAnnouncementProjectionView>();
        ExpandedRowFeature expansion = Services.GetRequiredService<ExpandedRowFeature>();
        await cut.InvokeAsync(() => expansion.RestoreState(new ExpandedRowState {
            ExpandedByViewKey = ImmutableDictionary<string, ExpandedRowEntry>.Empty
                .Add(EphemeralKey(cut), new ExpandedRowEntry("0", DateTimeOffset.UtcNow)),
        }));

        cut.Find(".fc-expand-in-row-detail").TextContent.ShouldContain("21 in current results");
        cut.Find(".fc-expand-in-row-detail").TextContent.ShouldNotContain("ticket-21");
        cut.FindAll(".fc-expand-in-row-detail fluent-button").Single(button => button.TextContent.Contains("Next page", StringComparison.Ordinal)).Click();
        string secondPage = cut.Find(".fc-expand-in-row-detail").TextContent;
        secondPage.ShouldContain("Page 2 of 2");
        secondPage.ShouldContain("ticket-21");
        secondPage.ShouldNotContain("ticket-01");
    }

    [Fact]
    public async Task RemovedStatusGroupWithoutExcludingFilterHasNoClearFilterBanner()
    {
        Services.AddSingleton(Substitute.For<IEmptyStateCtaResolver>());
        Services.AddFluxor(options => options.ScanTypes(typeof(StatusOverviewAnnouncementProjectionFeature),
            typeof(StatusOverviewAnnouncementProjectionReducers)));
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new StatusOverviewAnnouncementProjectionLoadedAction("initial", Rows(true))
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<StatusOverviewAnnouncementProjectionView> cut = Render<StatusOverviewAnnouncementProjectionView>();
        ExpandedRowFeature expansion = Services.GetRequiredService<ExpandedRowFeature>();
        await cut.InvokeAsync(() => expansion.RestoreState(new ExpandedRowState {
            ExpandedByViewKey = ImmutableDictionary<string, ExpandedRowEntry>.Empty
                .Add(EphemeralKey(cut), new ExpandedRowEntry(StatusOverviewAnnouncementState.Open.ToString("D"), DateTimeOffset.UtcNow)),
        }));
        cut.Find(".fc-expand-in-row-detail").GetAttribute("aria-label").ShouldBe("Details for Open");
        cut.Find(".fc-expand-in-row-detail").TextContent.ShouldContain("open");
        await cut.InvokeAsync(() => dispatcher.Dispatch(new StatusOverviewAnnouncementProjectionLoadedAction("deleted", Rows(false))
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        cut.Find("[data-testid='fc-expanded-row-hidden-banner']").TextContent.ShouldContain("not in the current results");
        cut.FindAll("[data-testid='fc-expanded-row-hidden-banner-clear']").ShouldBeEmpty();
        cut.FindComponent<FcExpandedRowHiddenBanner>().Instance.IsHiddenByFilter.ShouldBeFalse();
    }

    [Fact]
    public async Task PersistedExpansionMountedUnderStatusFilterUsesCurrentSourceEvidence()
    {
        _ = JSInterop.SetupModule("./_content/Hexalith.FrontComposer.Shell/js/fc-focus.js")
            .Setup<bool>("focusFirstButtonWithin", _ => true).SetResult(true);
        Services.AddSingleton(Substitute.For<IEmptyStateCtaResolver>());
        Services.AddFluxor(options => options.ScanTypes(typeof(StatusOverviewAnnouncementProjectionFeature),
            typeof(StatusOverviewAnnouncementProjectionReducers)));
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        GridViewSnapshot filtered = new(0, ImmutableDictionary<string, string>.Empty.Add("Status", "  Closed  "),
            null, false, null, null, DateTimeOffset.UtcNow);
        string viewKey = "Tickets:" + typeof(StatusOverviewAnnouncementProjection).FullName;
        DataGridNavigationFeature navigation = Services.GetRequiredService<DataGridNavigationFeature>();
        DataGridNavigationState current = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
        navigation.RestoreState(current with { ViewStates = current.ViewStates.SetItem(viewKey, filtered) });
        dispatcher.Dispatch(new StatusOverviewAnnouncementProjectionLoadedAction("filtered-result", Rows(true))
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<StatusOverviewAnnouncementProjectionView> cut = Render<StatusOverviewAnnouncementProjectionView>();
        ExpandedRowFeature expansion = Services.GetRequiredService<ExpandedRowFeature>();
        await cut.InvokeAsync(() => expansion.RestoreState(new ExpandedRowState {
            ExpandedByViewKey = ImmutableDictionary<string, ExpandedRowEntry>.Empty
                .Add(EphemeralKey(cut), new ExpandedRowEntry(StatusOverviewAnnouncementState.Open.ToString("D"), DateTimeOffset.UtcNow)),
        }));
        cut.WaitForAssertion(() => cut.Find("[data-testid='fc-expanded-row-hidden-banner']")
            .TextContent.ShouldContain("Clear filter"));
        _ = JSInterop.VerifyInvoke("focusFirstButtonWithin", 1);
        cut.FindAll("[role='status']").Count.ShouldBe(1);
        await cut.InvokeAsync(() => expansion.RestoreState(new ExpandedRowState()));
        List<string> writes = [];
        using IDisposable speech = Services.GetRequiredService<ISurfaceAnnouncementCoordinator>().Subscribe("projection:" + viewKey, text =>
        {
            if (text.Length != 0) { writes.Add(text); }
        });
        Type group = typeof(StatusOverviewAnnouncementProjectionView)
            .GetMethod("HandleStatusOverviewRowClickAsync", BindingFlags.Instance | BindingFlags.NonPublic)!.GetParameters()[0].ParameterType;
        MethodInfo fill = typeof(GeneratedComponentTestBase).GetMethod(nameof(FillGridViewportAsync), BindingFlags.Static | BindingFlags.NonPublic)!
            .MakeGenericMethod(group);
        await ((Task)fill.Invoke(null, [cut])!).ConfigureAwait(true);
        cut.FindAll("tbody tr.fluent-data-grid-row").ShouldHaveSingleItem().TextContent.ShouldContain("Closed");
        writes.ShouldBeEmpty();
        await cut.InvokeAsync(() => navigation.RestoreState(current with
        {
            ViewStates = current.ViewStates.SetItem(viewKey, new GridViewSnapshot(0,
                ImmutableDictionary<string, string>.Empty.Add("Status", "Closed"), null, false, null, null, DateTimeOffset.UtcNow)),
        }));
        await ((Task)fill.Invoke(null, [cut])!).ConfigureAwait(true);
        cut.FindAll("tbody tr.fluent-data-grid-row").ShouldHaveSingleItem().TextContent.ShouldContain("Closed");
        writes.ShouldBeEmpty();

        foreach (string value in new[] { "  Unavailable  ", "Unavailable" })
        {
            await cut.InvokeAsync(() => navigation.RestoreState(current with
            {
                ViewStates = current.ViewStates.SetItem(viewKey, filtered with { Filters = filtered.Filters.SetItem("Status", value) }),
            }));
            cut.Find("[data-testid='fc-filter-empty-state']").TextContent.ShouldContain("match the current filters");
            writes.ShouldHaveSingleItem().ShouldContain("match these filters");
        }
    }

    [Fact]
    public async Task ChangedStatusFilterWithDeletedGroupKeepsNeutralReason()
    {
        Services.AddSingleton(Substitute.For<IEmptyStateCtaResolver>());
        Services.AddFluxor(options => options.ScanTypes(typeof(StatusOverviewAnnouncementProjectionFeature),
            typeof(StatusOverviewAnnouncementProjectionReducers)));
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new StatusOverviewAnnouncementProjectionLoadedAction("initial", Rows(true))
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<StatusOverviewAnnouncementProjectionView> cut = Render<StatusOverviewAnnouncementProjectionView>();
        ExpandedRowFeature expansion = Services.GetRequiredService<ExpandedRowFeature>();
        await cut.InvokeAsync(() => expansion.RestoreState(new ExpandedRowState {
            ExpandedByViewKey = ImmutableDictionary<string, ExpandedRowEntry>.Empty
                .Add(EphemeralKey(cut), new ExpandedRowEntry(StatusOverviewAnnouncementState.Open.ToString("D"), DateTimeOffset.UtcNow)),
        }));
        DataGridNavigationFeature navigation = Services.GetRequiredService<DataGridNavigationFeature>();
        DataGridNavigationState current = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
        string viewKey = "Tickets:" + typeof(StatusOverviewAnnouncementProjection).FullName;
        await cut.InvokeAsync(() => navigation.RestoreState(current with {
            ViewStates = current.ViewStates.SetItem(viewKey, new GridViewSnapshot(0,
                ImmutableDictionary<string, string>.Empty.Add("Status", "Closed"),
                null, false, null, null, DateTimeOffset.UtcNow)),
        }));
        await cut.InvokeAsync(() => dispatcher.Dispatch(new StatusOverviewAnnouncementProjectionLoadedAction("deleted", Rows(false))
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        cut.WaitForAssertion(() => cut.Find("[data-testid='fc-expanded-row-hidden-banner']")
            .TextContent.ShouldContain("not in the current results"));
        cut.FindAll("[data-testid='fc-expanded-row-hidden-banner-clear']").ShouldBeEmpty();
    }

    [Theory]
    [InlineData("__search", true)]
    [InlineData("__search", false)]
    [InlineData("Id", true)]
    [InlineData("Id", false)]
    public async Task ChangedSearchOrColumnFilterCannotProveMissingGroupWasFiltered(string filterKey, bool changeFilter)
    {
        Services.AddSingleton(Substitute.For<IEmptyStateCtaResolver>());
        Services.AddFluxor(options => options.ScanTypes(typeof(StatusOverviewAnnouncementProjectionFeature),
            typeof(StatusOverviewAnnouncementProjectionReducers)));
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        GridViewSnapshot initialFilter = new(0, changeFilter
            ? ImmutableDictionary<string, string>.Empty
            : ImmutableDictionary<string, string>.Empty.Add(filterKey, "open"),
            null, false, null, null, DateTimeOffset.UtcNow);
        string viewKey = "Tickets:" + typeof(StatusOverviewAnnouncementProjection).FullName;
        DataGridNavigationFeature navigation = Services.GetRequiredService<DataGridNavigationFeature>();
        DataGridNavigationState current = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
        navigation.RestoreState(current with { ViewStates = current.ViewStates.SetItem(viewKey, initialFilter) });
        dispatcher.Dispatch(new StatusOverviewAnnouncementProjectionLoadedAction("initial", changeFilter ? Rows(true) : RowsOpenOnly())
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<StatusOverviewAnnouncementProjectionView> cut = Render<StatusOverviewAnnouncementProjectionView>();
        ExpandedRowFeature expansion = Services.GetRequiredService<ExpandedRowFeature>();
        await cut.InvokeAsync(() => expansion.RestoreState(new ExpandedRowState {
            ExpandedByViewKey = ImmutableDictionary<string, ExpandedRowEntry>.Empty
                .Add(EphemeralKey(cut), new ExpandedRowEntry(StatusOverviewAnnouncementState.Open.ToString("D"), DateTimeOffset.UtcNow)),
        }));
        cut.FindAll("[data-testid='fc-expanded-row-hidden-banner']").ShouldBeEmpty();
        if (changeFilter)
        {
            current = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
            GridViewSnapshot search = initialFilter with {
                Filters = initialFilter.Filters.SetItem(filterKey, "closed"),
            };
            await cut.InvokeAsync(() => navigation.RestoreState(current with {
                ViewStates = current.ViewStates.SetItem(viewKey, search),
            }));
        }
        await cut.InvokeAsync(() => dispatcher.Dispatch(new StatusOverviewAnnouncementProjectionLoadedAction("next-result", Rows(false))
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        cut.WaitForAssertion(() => cut.Find("[data-testid='fc-expanded-row-hidden-banner']")
            .TextContent.ShouldContain("not in the current results"));
        cut.FindAll("[data-testid='fc-expanded-row-hidden-banner-clear']").ShouldBeEmpty();
    }

    [Fact]
    public async Task CompletedFiltersHideExpandedStatusAndSecondResultSpeaksThroughOneSharedNode()
    {
        _ = JSInterop.SetupModule("./_content/Hexalith.FrontComposer.Shell/js/fc-focus.js")
            .Setup<bool>("focusFirstButtonWithin", _ => true).SetResult(true);
        Services.AddSingleton(Substitute.For<IEmptyStateCtaResolver>());
        Services.AddFluxor(options => options.ScanTypes(typeof(StatusOverviewAnnouncementProjectionFeature),
            typeof(StatusOverviewAnnouncementProjectionReducers)));
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new StatusOverviewAnnouncementProjectionLoadedAction("initial", Rows(true)) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<StatusOverviewAnnouncementProjectionView> first = Render<StatusOverviewAnnouncementProjectionView>();
        IRenderedComponent<StatusOverviewAnnouncementProjectionView> second = Render<StatusOverviewAnnouncementProjectionView>();
        ExpandedRowFeature expansion = Services.GetRequiredService<ExpandedRowFeature>();
        string firstKey = EphemeralKey(first);
        string secondKey = EphemeralKey(second);
        await first.InvokeAsync(() => expansion.RestoreState(new ExpandedRowState {
            ExpandedByViewKey = ImmutableDictionary<string, ExpandedRowEntry>.Empty
                .Add(firstKey, new ExpandedRowEntry(StatusOverviewAnnouncementState.Open.ToString("D"), DateTimeOffset.UtcNow))
                .Add(secondKey, new ExpandedRowEntry(StatusOverviewAnnouncementState.Open.ToString("D"), DateTimeOffset.UtcNow)),
        }));
        DataGridNavigationFeature navigation = Services.GetRequiredService<DataGridNavigationFeature>();
        DataGridNavigationState current = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
        string viewKey = "Tickets:" + typeof(StatusOverviewAnnouncementProjection).FullName;
        GridViewSnapshot filtered = new(0, ImmutableDictionary<string, string>.Empty.Add("Status", "Closed"),
            null, false, null, null, DateTimeOffset.UtcNow);
        await first.InvokeAsync(() => navigation.RestoreState(current with {
            ViewStates = current.ViewStates.SetItem(viewKey, filtered),
        }));
        first.FindAll("[data-testid='fc-expanded-row-hidden-banner']").ShouldBeEmpty();

        await first.InvokeAsync(() => dispatcher.Dispatch(new StatusOverviewAnnouncementProjectionLoadedAction("filter-1", Rows(true)) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        first.WaitForAssertion(() => {
            first.Find("[data-testid='fc-expanded-row-hidden-banner']").TextContent.ShouldContain("Clear filter");
            second.Find("[data-testid='fc-expanded-row-hidden-banner']").TextContent.ShouldContain("Clear filter");
            (first.FindAll("[role='status']").Count + second.FindAll("[role='status']").Count).ShouldBe(1);
        });
        _ = JSInterop.VerifyInvoke("focusFirstButtonWithin", 1);
        string firstResult = first.FindComponent<FcExpandedRowHiddenBanner>().Instance.ResultIdentity.ShouldNotBeNull();

        await first.InvokeAsync(() => dispatcher.Dispatch(new StatusOverviewAnnouncementProjectionLoadedAction("filter-2", Rows(true)) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        first.WaitForAssertion(() => {
            first.FindComponent<FcExpandedRowHiddenBanner>().Instance.ResultIdentity.ShouldNotBe(firstResult);
            (first.FindAll("[role='status']").Count + second.FindAll("[role='status']").Count).ShouldBe(1);
            string message = first.FindAll("[data-testid='fc-surface-status']")
                .Concat(second.FindAll("[data-testid='fc-surface-status']"))
                .Single().TextContent;
            message.ShouldContain("The expanded row is hidden by the current filters");
        });
        _ = JSInterop.VerifyInvoke("focusFirstButtonWithin", 1);
    }

    private static string EphemeralKey(IRenderedComponent<StatusOverviewAnnouncementProjectionView> view)
        => (string)typeof(StatusOverviewAnnouncementProjectionView)
            .GetField("_ephemeralViewKey", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(view.Instance)!;

    private static IReadOnlyList<StatusOverviewAnnouncementProjection> Rows(bool includeOpen)
        => includeOpen
            ? [new() { Id = "open", Status = StatusOverviewAnnouncementState.Open },
               new() { Id = "closed", Status = StatusOverviewAnnouncementState.Closed }]
            : [new() { Id = "closed", Status = StatusOverviewAnnouncementState.Closed }];

    private static IReadOnlyList<StatusOverviewAnnouncementProjection> RowsOpenOnly()
        => [new() { Id = "open", Status = StatusOverviewAnnouncementState.Open }];
}
