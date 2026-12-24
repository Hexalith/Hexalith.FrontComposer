using System.Collections.Immutable;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

using AngleSharp.Html.Dom;

using Bunit;

using Counter.Domain;
using Counter.Web;
using Counter.Web.Components.Pages;
using Counter.Web.Components.Replacements;
using Counter.Web.Components.Slots;
using Counter.Web.Components.Templates;

using Fluxor;

using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.DevMode;
using Hexalith.FrontComposer.Contracts.Diagnostics;
using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Contracts.Registration;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Contracts.Storage;
using Hexalith.FrontComposer.Shell.Components.Rendering;
using Hexalith.FrontComposer.Shell.Extensions;
using Hexalith.FrontComposer.Shell.Services;
using Hexalith.FrontComposer.Shell.Services.Customization;
using Hexalith.FrontComposer.Shell.Services.ProjectionSlots;
using Hexalith.FrontComposer.Shell.Services.ProjectionTemplates;
using Hexalith.FrontComposer.Shell.Services.ProjectionViewOverrides;
using Hexalith.FrontComposer.Shell.State.DataGridNavigation;
using Hexalith.FrontComposer.Shell.State.Density;
using Hexalith.FrontComposer.Shell.State.ExpandedRow;
using Hexalith.FrontComposer.Shell.State.PendingCommands;
using Hexalith.FrontComposer.Shell.State.Navigation;
using Hexalith.FrontComposer.Shell.Infrastructure.Tenancy;
using Hexalith.FrontComposer.Shell.Tests.Infrastructure.Tenancy;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Microsoft.FluentUI.AspNetCore.Components;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Generated;

public sealed class CounterStoryVerificationTests : GeneratedComponentTestBase {
    [Theory]
    [InlineData("tenant")]
    [InlineData("user")]
    [InlineData("generation")]
    public async Task ReadProofDropsHeldPriorScopeQueryBeforeDispatchAndProofMutation(string changedScope)
    {
        TaskCompletionSource<QueryResult<CounterProjection>> held = new(TaskCreationOptions.RunContinuationsAsynchronously);
        IQueryService query = Substitute.For<IQueryService>();
        query.QueryAsync<CounterProjection>(Arg.Any<QueryRequest>(), Arg.Any<CancellationToken>())
            .Returns(_ => held.Task);
        Services.Replace(ServiceDescriptor.Singleton(query));
        Services.AddScoped<CounterCommandProjectionCatchUpChannel>();
        await InitializeStoreAsync();
        IRenderedComponent<CounterPage> cut = Render<CounterPage>();
        TestTenantContextAccessor tenant = (TestTenantContextAccessor)Services.GetRequiredService<IFrontComposerTenantContextAccessor>();
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        IState<LoadedPageState> pageState = Services.GetRequiredService<IState<LoadedPageState>>();
        long origin = pageState.Value.ScopeGeneration;
        TenantContextSnapshot captured = tenant.TryGetContext().Context.ShouldNotBeNull();
        MethodInfo read = typeof(CounterPage).GetMethod("ReadProjectionForProofAsync", BindingFlags.Instance | BindingFlags.NonPublic)
            .ShouldNotBeNull();
        ValueTask<Hexalith.FrontComposer.Shell.State.ProjectionConnection.ProjectionFallbackLaneRefreshOutcome> pending = default;
        await cut.InvokeAsync(() => {
            pending = (ValueTask<Hexalith.FrontComposer.Shell.State.ProjectionConnection.ProjectionFallbackLaneRefreshOutcome>)
                read.Invoke(cut.Instance, [25, captured, origin, CancellationToken.None])!;
        });

        if (changedScope == "tenant")
        {
            tenant.TenantId = "tenant-b";
        }
        else if (changedScope == "user")
        {
            tenant.UserId = "user-b";
            pageState.Value.ScopeGeneration.ShouldBe(origin);
        }
        else
        {
            await cut.InvokeAsync(() => pages.RestoreState(pageState.Value with { ScopeGeneration = origin + 1 }));
        }
        held.SetResult(new QueryResult<CounterProjection>([new CounterProjection { Id = "old-tenant-row", Count = 7 }], 1, null));
        (await pending.ConfigureAwait(true)).ShouldBe(Hexalith.FrontComposer.Shell.State.ProjectionConnection.ProjectionFallbackLaneRefreshOutcome.Skipped);
        pageState.Value.PagesByKey.ShouldBeEmpty();
        typeof(CounterPage).GetField("_readProofRowId", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(cut.Instance).ShouldBeNull();
        cut.Markup.ShouldNotContain("old-tenant-row");
    }

    [Fact]
    public async Task ReadProofCurrentFullScopePublishesMatchingPage()
    {
        IQueryService query = Substitute.For<IQueryService>();
        query.QueryAsync<CounterProjection>(Arg.Any<QueryRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new QueryResult<CounterProjection>(
                [new CounterProjection { Id = "current-row", Count = 7 }], 1, null)));
        Services.Replace(ServiceDescriptor.Singleton(query));
        Services.AddScoped<CounterCommandProjectionCatchUpChannel>();
        await InitializeStoreAsync();
        IRenderedComponent<CounterPage> cut = Render<CounterPage>();
        TestTenantContextAccessor tenant = (TestTenantContextAccessor)Services.GetRequiredService<IFrontComposerTenantContextAccessor>();
        IState<LoadedPageState> pageState = Services.GetRequiredService<IState<LoadedPageState>>();
        TenantContextSnapshot captured = tenant.TryGetContext().Context.ShouldNotBeNull();
        MethodInfo read = typeof(CounterPage).GetMethod("ReadProjectionForProofAsync", BindingFlags.Instance | BindingFlags.NonPublic)
            .ShouldNotBeNull();

        var pending = (ValueTask<Hexalith.FrontComposer.Shell.State.ProjectionConnection.ProjectionFallbackLaneRefreshOutcome>)
            read.Invoke(cut.Instance, [25, captured, pageState.Value.ScopeGeneration, CancellationToken.None])!;
        var outcome = await pending.ConfigureAwait(true);

        outcome.ShouldBe(Hexalith.FrontComposer.Shell.State.ProjectionConnection.ProjectionFallbackLaneRefreshOutcome.Changed);
        typeof(CounterPage).GetField("_readProofRowId", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(cut.Instance).ShouldBe("current-row");
    }

    [Fact]
    public async Task CounterPage_AfterScopeReset_CurrentTenantCanSeedAgain() {
        Services.AddScoped<CounterCommandProjectionCatchUpChannel>();
        await InitializeStoreAsync();
        TestTenantContextAccessor scope = (TestTenantContextAccessor)Services.GetRequiredService<IFrontComposerTenantContextAccessor>();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();

        IRenderedComponent<CounterPage> prior = Render<CounterPage>();
        prior.WaitForAssertion(() => Services.GetRequiredService<IState<CounterProjectionState>>()
            .Value.Items.ShouldNotBeNull().Single().Id.ShouldBe("counter-1"));
        const string oldCorrelation = "prior-scope-result";
        prior.Dispose();

        scope.TenantId = "tenant-b";
        dispatcher.Dispatch(new ScopeChangedAction());
        Services.GetRequiredService<IState<CounterProjectionState>>().Value.Items.ShouldBeNull();
        IRenderedComponent<CounterPage> current = Render<CounterPage>();
        current.WaitForAssertion(() => Services.GetRequiredService<IState<CounterProjectionState>>()
            .Value.Items.ShouldNotBeNull().Single().Id.ShouldBe("counter-1"));
        ActiveLoadCorrelation().ShouldNotBe(oldCorrelation);
        dispatcher.Dispatch(new CounterProjectionLoadedAction(oldCorrelation, [new CounterProjection { Id = "old-row" }]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        Services.GetRequiredService<IState<CounterProjectionState>>().Value.Items
            .ShouldNotBeNull().Single().Id.ShouldBe("counter-1");
    }

    private string ActiveLoadCorrelation() {
        CounterProjectionState state = Services.GetRequiredService<IState<CounterProjectionState>>().Value;
        object? value = typeof(CounterProjectionState)
            .GetProperty("ActiveCorrelationId", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?.GetValue(state);
        return value.ShouldBeOfType<string>();
    }

    [Fact]
    public async Task CounterCatchUp_DelayedPriorTenantCreate_IsDroppedAfterSwitch() {
        FakeTimeProvider clock = UseFakeTime(s_fixedNow);
        Services.AddScoped<CounterCommandProjectionCatchUpChannel>();
        await InitializeStoreAsync();
        TestTenantContextAccessor scope = (TestTenantContextAccessor)Services.GetRequiredService<IFrontComposerTenantContextAccessor>();
        IRenderedComponent<CounterCommandProjectionCatchUp> cut = Render<CounterCommandProjectionCatchUp>();
        CounterCommandProjectionCatchUpChannel channel = Services.GetRequiredService<CounterCommandProjectionCatchUpChannel>();
        Action<string?> confirmed = channel.Capture(new CreateCounterCommand {
            MessageId = "old-message", TenantId = "test-tenant", CounterId = "old-row", InitialValue = 3,
        }, "test-tenant", "test-user").ShouldNotBeNull();

        await cut.InvokeAsync(() => confirmed("old-correlation"));
        cut.WaitForAssertion(() => cut.Find("[data-testid='epic-9-catch-up']")
            .GetAttribute("data-create-started").ShouldBe("1"));
        scope.TenantId = "tenant-b";
        Services.GetRequiredService<IDispatcher>().Dispatch(new ScopeChangedAction());
        clock.Advance(TimeSpan.FromSeconds(5));
        cut.WaitForAssertion(() => cut.Find("[data-testid='epic-9-catch-up']")
            .GetAttribute("data-create-completed").ShouldBe("1"));

        IState<CounterProjectionState> state = Services.GetRequiredService<IState<CounterProjectionState>>();
        state.Value.Items.ShouldBeNull();
        state.Value.IsLoading.ShouldBeFalse();

        Action<string?> confirmedB = channel.Capture(new CreateCounterCommand {
            MessageId = "new-message", TenantId = "tenant-b", CounterId = "current-row", InitialValue = 4,
        }, "tenant-b", "test-user").ShouldNotBeNull();
        await cut.InvokeAsync(() => confirmedB("new-correlation"));
        cut.WaitForAssertion(() => cut.Find("[data-testid='epic-9-catch-up']")
            .GetAttribute("data-create-started").ShouldBe("2"));
        clock.Advance(TimeSpan.FromSeconds(5));
        cut.WaitForAssertion(() => cut.Find("[data-testid='epic-9-catch-up']")
            .GetAttribute("data-create-completed").ShouldBe("2"));
        state.Value.Items.ShouldNotBeNull().Single().Id.ShouldBe("current-row");
    }

    [Fact]
    public async Task CounterProjectionView_ThrowingTenantAccessor_BlocksSeededRows() {
        IFrontComposerTenantContextAccessor accessor = Substitute.For<IFrontComposerTenantContextAccessor>();
        accessor.TryGetContext(Arg.Any<string?>(), Arg.Any<string>())
            .Returns(_ => throw new InvalidOperationException("unavailable"));
        Services.Replace(ServiceDescriptor.Singleton(accessor));
        await InitializeStoreAsync();
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction(
            "seed", [new CounterProjection { Id = "old", Count = 10 }]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        cut.Find("[data-testid='fc-scope-blocked'] h1").TextContent.ShouldBe("Workspace unavailable");
        cut.Markup.ShouldNotContain("old");
    }

    [Theory]
    [InlineData(null, null, null)]
    [InlineData("test-tenant", "wrong-user", "user")]
    [InlineData("wrong-tenant", "test-user", "tenant")]
    public async Task CounterProjectionView_InvalidOrMismatchedScope_HidesSeededRows(
        string? renderTenant, string? renderUser, string? mismatch) {
        await InitializeStoreAsync();
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction(
            "seed", [new CounterProjection { Id = "prior-scope-row", Count = 10 }]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        TestTenantContextAccessor scope = (TestTenantContextAccessor)Services.GetRequiredService<IFrontComposerTenantContextAccessor>();
        if (mismatch is null) {
            scope.TenantId = null;
        }

        IRenderedComponent<CounterProjectionView> cut;
        if (renderTenant is null) {
            cut = Render<CounterProjectionView>();
        }
        else {
            RenderContext context = new(renderTenant, renderUser!, FcRenderMode.Server, DensityLevel.Comfortable, IsReadOnly: false);
            cut = Render<CascadingValue<RenderContext>>(parameters => parameters
                .Add(component => component.Value, context)
                .Add(component => component.IsFixed, true)
                .AddChildContent<CounterProjectionView>()).FindComponent<CounterProjectionView>();
        }

        cut.Find("[data-testid='fc-scope-blocked'] h1").TextContent.ShouldBe("Workspace unavailable");
        cut.Markup.ShouldNotContain("prior-scope-row");
    }

    [Fact]
    public void CounterProjectionReducer_LatePriorScopeResultIsDiscarded() {
        CounterProjectionState state = new(false, [new CounterProjection { Id = "prior", Count = 1 }], null);
        CounterProjectionState cleared = CounterProjectionReducers.OnCounterProjectionScopeChanged(state, new ScopeChangedAction());
        cleared.Items.ShouldBeNull();

        CounterProjectionState late = CounterProjectionReducers.OnCounterProjectionLoaded(
            cleared, new CounterProjectionLoadedAction("old", [new CounterProjection { Id = "prior", Count = 2 }]));
        late.ShouldBeSameAs(cleared);
        CounterProjectionReducers.OnCounterProjectionLoadFailed(cleared,
            new CounterProjectionLoadFailedAction("old", "prior failure")).ShouldBeSameAs(cleared);

        CounterProjectionState requested = CounterProjectionReducers.OnCounterProjectionLoadRequested(
            cleared, new CounterProjectionLoadRequestedAction("new") { OriginScopeGeneration = cleared.ScopeGeneration });
        CounterProjectionReducers.OnCounterProjectionLoadFailed(requested,
            new CounterProjectionLoadFailedAction("old", "prior failure")).ShouldBeSameAs(requested);
        CounterProjectionState current = CounterProjectionReducers.OnCounterProjectionLoaded(
            requested, new CounterProjectionLoadedAction("new", [new CounterProjection { Id = "current", Count = 3 }]) { OriginScopeGeneration = cleared.ScopeGeneration });
        current.Items.ShouldNotBeNull().Single().Id.ShouldBe("current");

        CounterProjectionState initial = CounterProjectionReducers.OnCounterProjectionLoadRequested(
            state, new CounterProjectionLoadRequestedAction("initial-request"));
        CounterProjectionReducers.OnCounterProjectionLoaded(initial,
            new CounterProjectionLoadedAction("direct-initial-result", [new CounterProjection { Id = "direct" }]))
            .Items.ShouldNotBeNull().Single().Id.ShouldBe("prior");
    }

    [Fact]
    public async Task GeneratedCommandReducer_ScopeChangeClearsAcceptedRejection() {
        await InitializeStoreAsync();
        IncrementCommandLifecycleState rejected = new(
            CommandLifecycleState.Rejected, "old-correlation", "old-message",
            "old-reason", "old-resolution", "old-code", "old-category", "old-action", "old-docs");
        Services.GetRequiredService<IncrementCommandLifecycleFeature>().RestoreState(rejected);
        IState<IncrementCommandLifecycleState> state = Services.GetRequiredService<IState<IncrementCommandLifecycleState>>();
        state.Value.RejectionReason.ShouldBe("old-reason");

        Services.GetRequiredService<IDispatcher>().Dispatch(new ScopeChangedAction());
        IncrementCommandLifecycleState current = state.Value;

        current.State.ShouldBe(CommandLifecycleState.Idle);
        current.CorrelationId.ShouldBeNull();
        current.MessageId.ShouldBeNull();
        current.RejectionReason.ShouldBeNull();
        current.RejectionResolution.ShouldBeNull();
        current.RejectionErrorCode.ShouldBeNull();
        current.RejectionReasonCategory.ShouldBeNull();
        current.RejectionSuggestedAction.ShouldBeNull();
        current.RejectionDocsCode.ShouldBeNull();
    }

    // GC-P5 — pin TimeProvider to a deterministic instant well outside the [RelativeTime]
    // 7-day window relative to LastUpdated = 2026-04-14 so the formatter falls back to absolute
    // date format regardless of the wall clock when the test runs.
    private static readonly DateTimeOffset s_fixedNow = new(2026, 5, 15, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset s_lastUpdated = new(2026, 4, 14, 0, 0, 0, TimeSpan.Zero);

    public CounterStoryVerificationTests()
        : base(typeof(CounterProjection).Assembly, typeof(StatusProjection).Assembly) {
        _ = Services.AddSingleton<IFeature<FrontComposerDensityState>, FrontComposerDensityFeature>();
    }

    [Fact]
    public async Task CounterPage_SeedState_RendersUnrelatedRow() {
        Services.AddScoped<CounterCommandProjectionCatchUpChannel>();
        Services.AddSingleton(Substitute.For<IEmptyStateCtaResolver>());
        await InitializeStoreAsync();

        IRenderedComponent<CounterPage> cut = Render<CounterPage>();

        await cut.WaitForAssertionAsync(() => {
            Services.GetRequiredService<IState<CounterProjectionState>>()
                .Value.Items.ShouldNotBeNull().Single().Id.ShouldBe("counter-1");
            cut.Find("[data-fc-datagrid=\"Counter:Counter.Domain.CounterProjection\"]");
            cut.Markup.ShouldNotContain("No counter data yet.");
        });
    }

    [Fact]
    public void CounterCatchUpChannel_SeparateCircuitScopesAndThrowingSubscriber_LiveDeliveriesContinue() {
        string program = File.ReadAllText(Path.Combine(
            Governance.TestRepository.RepositoryRoot(),
            "samples/Counter/Counter.Web/Program.cs"));
        program.ShouldContain("AddScoped<CounterCommandProjectionCatchUpChannel>()");
        program.ShouldNotContain("AddSingleton<CounterCommandProjectionCatchUpChannel>()");

        ServiceCollection services = [];
        _ = services.AddScoped<CounterCommandProjectionCatchUpChannel>();
        using ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions {
            ValidateScopes = true,
        });
        using IServiceScope staleCircuit = provider.CreateScope();
        using IServiceScope currentCircuit = provider.CreateScope();
        CounterCommandProjectionCatchUpChannel staleChannel =
            staleCircuit.ServiceProvider.GetRequiredService<CounterCommandProjectionCatchUpChannel>();
        CounterCommandProjectionCatchUpChannel currentChannel =
            currentCircuit.ServiceProvider.GetRequiredService<CounterCommandProjectionCatchUpChannel>();

        staleChannel.ShouldNotBeSameAs(currentChannel);
        staleChannel.CreateConfirmed += static (_, _, _, _) =>
            throw new InvalidOperationException("The stale circuit is no longer available.");
        int laterSameScopeNotifications = 0;
        staleChannel.CreateConfirmed += (_, _, _, _) => laterSameScopeNotifications++;
        int currentCircuitNotifications = 0;
        currentChannel.CreateConfirmed += (_, _, _, _) => currentCircuitNotifications++;

        Action<string?> publishToStaleCircuit = staleChannel.Capture(
            new CreateCounterCommand {
                MessageId = "stale-message",
                TenantId = "test-tenant",
                CounterId = "stale-counter",
                InitialValue = 1,
            },
            "test-tenant",
            "test-user").ShouldNotBeNull();
        Action<string?> publishToCurrentCircuit = currentChannel.Capture(
            new CreateCounterCommand {
                MessageId = "current-message",
                TenantId = "tenant-1",
                CounterId = "current-counter",
                InitialValue = 1,
            },
            "tenant-1",
            "user-1").ShouldNotBeNull();

        Should.NotThrow(() => publishToStaleCircuit("stale-correlation"));
        Should.NotThrow(() => publishToCurrentCircuit("current-correlation"));
        laterSameScopeNotifications.ShouldBe(1);
        currentCircuitNotifications.ShouldBe(1);
        staleChannel.PublishedCount.ShouldBe(1);
        currentChannel.PublishedCount.ShouldBe(1);
    }

    /// <summary>Verifies that subscriber isolation cannot absorb process-fatal causes.</summary>
    /// <param name="isUpdate">Whether to publish an update instead of a create confirmation.</param>
    /// <param name="wrapFailure">Whether the fatal cause is nested behind a nonfatal aggregate cause.</param>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void CounterCatchUpChannelPropagatesFatalSubscriberFailures(bool isUpdate, bool wrapFailure)
    {
        CounterCommandProjectionCatchUpChannel channel = new();
        var fatal = (OutOfMemoryException)RuntimeHelpers.GetUninitializedObject(typeof(OutOfMemoryException));
        Exception failure = wrapFailure
            ? new AggregateException(new InvalidOperationException("Ordinary cause"), new TargetInvocationException(fatal))
            : fatal;
        int laterNotifications = 0;
        Action<string?>? captured;
        if (isUpdate)
        {
            channel.UpdateConfirmed += (_, _, _, _) => throw failure;
            channel.UpdateConfirmed += (_, _, _, _) => laterNotifications++;
            captured = channel.Capture(
                new UpdateCounterCommand
                {
                    MessageId = "update-fatal-message",
                    TenantId = "test-tenant",
                    CounterId = "fatal-counter",
                    Amount = 1,
                },
                "test-tenant",
                "test-user");
        }
        else
        {
            channel.CreateConfirmed += (_, _, _, _) => throw failure;
            channel.CreateConfirmed += (_, _, _, _) => laterNotifications++;
            captured = channel.Capture(
                new CreateCounterCommand
                {
                    MessageId = "create-fatal-message",
                    TenantId = "test-tenant",
                    CounterId = "fatal-counter",
                    InitialValue = 1,
                },
                "test-tenant",
                "test-user");
        }

        Action<string?> publish = captured.ShouldNotBeNull();
        Exception? observed = Record.Exception(() => publish("fatal-correlation"));

        observed.ShouldBeSameAs(failure);
        laterNotifications.ShouldBe(0);
    }

    [Fact]
    public async Task CounterCommandProjectionCatchUp_CurrentCircuitCreate_MaterializesCreatedRow() {
        FakeTimeProvider clock = UseFakeTime(s_fixedNow);
        Services.AddScoped<CounterCommandProjectionCatchUpChannel>();
        await InitializeStoreAsync();
        IRenderedComponent<CounterCommandProjectionCatchUp> cut = Render<CounterCommandProjectionCatchUp>();
        CounterCommandProjectionCatchUpChannel channel =
            Services.GetRequiredService<CounterCommandProjectionCatchUpChannel>();
        IState<CounterProjectionState> state = Services.GetRequiredService<IState<CounterProjectionState>>();
        TaskCompletionSource created = new(TaskCreationOptions.RunContinuationsAsynchronously);
        void ObserveCreatedRow(object? _, EventArgs __) {
            if (state.Value.Items?.Any(row => row.Id == "counter-created" && row.Count == 42) is true) {
                created.TrySetResult();
            }
        }
        state.StateChanged += ObserveCreatedRow;
        Action<string?> publishConfirmed = channel.Capture(
            new CreateCounterCommand {
                MessageId = "create-message",
                TenantId = "test-tenant",
                CounterId = "counter-created",
                InitialValue = 42,
            },
            "test-tenant",
            "test-user").ShouldNotBeNull();

        try {
            await cut.InvokeAsync(() => publishConfirmed("create-correlation"));
            cut.WaitForAssertion(() => cut.Find("[data-testid='epic-9-catch-up']")
                .GetAttribute("data-create-started").ShouldBe("1"));
            clock.Advance(TimeSpan.FromSeconds(5));
            ObserveCreatedRow(null, EventArgs.Empty);
            await created.Task.WaitAsync(
                TimeSpan.FromSeconds(10),
                Xunit.TestContext.Current.CancellationToken);
            state.Value.Items.ShouldNotBeNull()
                .Single(row => row.Id == "counter-created")
                .Count.ShouldBe(42);
        }
        finally {
            state.StateChanged -= ObserveCreatedRow;
        }
    }

    [Fact]
    public async Task CounterCommandProjectionCatchUp_OverlappingCreates_MaterializeBothRows() {
        FakeTimeProvider clock = UseFakeTime(s_fixedNow);
        Services.AddScoped<CounterCommandProjectionCatchUpChannel>();
        await InitializeStoreAsync();
        IRenderedComponent<CounterCommandProjectionCatchUp> cut = Render<CounterCommandProjectionCatchUp>();
        CounterCommandProjectionCatchUpChannel channel = Services.GetRequiredService<CounterCommandProjectionCatchUpChannel>();
        Action<string?> first = channel.Capture(new CreateCounterCommand {
            MessageId = "first-message", TenantId = "test-tenant", CounterId = "first-row", InitialValue = 1,
        }, "test-tenant", "test-user").ShouldNotBeNull();
        Action<string?> second = channel.Capture(new CreateCounterCommand {
            MessageId = "second-message", TenantId = "test-tenant", CounterId = "second-row", InitialValue = 2,
        }, "test-tenant", "test-user").ShouldNotBeNull();

        await cut.InvokeAsync(() => {
            first("first-correlation");
            second("second-correlation");
        });
        cut.WaitForAssertion(() => cut.Find("[data-testid='epic-9-catch-up']")
            .GetAttribute("data-create-started").ShouldBe("2"));
        clock.Advance(TimeSpan.FromSeconds(5));
        cut.WaitForAssertion(() => cut.Find("[data-testid='epic-9-catch-up']")
            .GetAttribute("data-create-completed").ShouldBe("2"));
        IReadOnlyList<CounterProjection> rows = Services.GetRequiredService<IState<CounterProjectionState>>()
            .Value.Items.ShouldNotBeNull();
        rows.Count.ShouldBe(2);
        rows.ShouldContain(row => row.Id == "first-row" && row.Count == 1);
        rows.ShouldContain(row => row.Id == "second-row" && row.Count == 2);
    }

    [Fact]
    public async Task CounterProjectionState_LoadActions_UpdateFluxorStateAndRegistryManifest() {
        ServiceCollection services = [];
        _ = services.AddFluentUIComponents();
        services.Replace(ServiceDescriptor.Scoped<IThemeService>(_ => Substitute.For<IThemeService>()));
        _ = services.AddHexalithFrontComposer(o => o.ScanAssemblies(typeof(CounterProjection).Assembly));
        _ = services.AddHexalithDomain<CounterDomain>();
        services.Replace(ServiceDescriptor.Scoped<IStorageService, InMemoryStorageService>());

        using ServiceProvider provider = services.BuildServiceProvider();
        IStore store = provider.GetRequiredService<IStore>();
        await store.InitializeAsync();

        IFrontComposerRegistry registry = provider.GetRequiredService<IFrontComposerRegistry>();
        IState<CounterProjectionState> state = provider.GetRequiredService<IState<CounterProjectionState>>();
        IDispatcher dispatcher = provider.GetRequiredService<IDispatcher>();

        string correlationId = Guid.NewGuid().ToString();
        dispatcher.Dispatch(new CounterProjectionLoadRequestedAction(correlationId) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        SpinWait.SpinUntil(() => state.Value.IsLoading, TimeSpan.FromSeconds(1)).ShouldBeTrue();

        dispatcher.Dispatch(new CounterProjectionLoadedAction(
            correlationId,
            [
                new CounterProjection
                {
                    Id = "counter-1",
                    Count = 2,
                    LastUpdated = DateTimeOffset.UtcNow,
                },
            ]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        SpinWait.SpinUntil(
            () => !state.Value.IsLoading && state.Value.Items?.Count == 1,
            TimeSpan.FromSeconds(1)).ShouldBeTrue();

        DomainManifest counterManifest = registry.GetManifests().Single(m => m.BoundedContext == "Counter");
        counterManifest.Projections.ShouldContain(typeof(CounterProjection).FullName!);
        registry.GetManifests().Single(m => m.BoundedContext == "Default")
            .Commands.ShouldContain(typeof(IncrementCommand).FullName!);
    }

    [Fact]
    public async Task CounterProjectionView_LoadedState_RendersColumnsAndFormatting() {
        UseFakeTime(s_lastUpdated.AddDays(2));

        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();

        using CultureScope _ = new(CultureInfo.InvariantCulture);

        dispatcher.Dispatch(new CounterProjectionLoadedAction(
            "counter-level3-slot",
            [
                new CounterProjection
                {
                    Id = "counter-1",
                    Count = 1234,
                    LastUpdated = s_lastUpdated,
                },
            ]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        IRenderedComponent<CounterProjectionView> cut = await RenderVirtualizedAsync<CounterProjectionView, CounterProjection>();

        string? settledMarkup = null;
        await cut.WaitForAssertionAsync(() => {
            AssertGridLoadingHasSettled(cut);
            string markup = cut.Markup;
            string[] headers = FindColumnHeaderLabels(cut);
            int idHeader = Array.IndexOf(headers, "Id");
            int countHeader = Array.IndexOf(headers, "Count");
            int lastUpdatedHeader = Array.IndexOf(headers, "Last changed");
            idHeader.ShouldBeGreaterThanOrEqualTo(0);
            countHeader.ShouldBeGreaterThanOrEqualTo(0);
            lastUpdatedHeader.ShouldBeGreaterThanOrEqualTo(0);
            idHeader.ShouldBeLessThan(countHeader);
            countHeader.ShouldBeLessThan(lastUpdatedHeader);
            markup.ShouldContain("counter-1");
            markup.ShouldContain("1,234");
            cut.Find("td[col-index='3']").TextContent.ShouldBe("2d ago");
            settledMarkup = markup;
        });

        await Verify(NormalizeGridMarkup(settledMarkup.ShouldNotBeNull()));
    }

    [Fact]
    public async Task CounterProjectionView_NewItemIndicator_RerendersAutomaticallyForEveryMutation() {
        FakeTimeProvider time = UseFakeTime(s_fixedNow);

        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        INewItemIndicatorStateService indicators = Services.GetRequiredService<INewItemIndicatorStateService>();
        const string ViewKey = "Counter:Counter.Domain.CounterProjection";
        const string IndicatorSelector = "[data-testid=\"fc-new-item-indicator\"]";

        dispatcher.Dispatch(new CounterProjectionLoadedAction(
            "counter-nip-initial",
            [
                new CounterProjection
                {
                    Id = "counter-2",
                    Count = 2,
                    LastUpdated = s_lastUpdated,
                },
            ]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        await cut.WaitForAssertionAsync(() => cut.FindAll(IndicatorSelector).ShouldBeEmpty());

        indicators.Add(new NewItemIndicatorEntry(
            ViewKey,
            "counter-1",
            MessageId: "message-1",
            CreatedAt: time.GetUtcNow()));

        await cut.WaitForAssertionAsync(() => {
            AngleSharp.Dom.IElement indicator = cut.Find(IndicatorSelector);
            indicator.GetAttribute("role").ShouldBeNull();
            indicator.GetAttribute("aria-live").ShouldBeNull();
            indicator.TextContent.Trim().ShouldBe("Updated row: counter-1.");
        });

        await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadedAction(
            "counter-nip-materialized",
            [
                new CounterProjection
                {
                    Id = "counter-1",
                    Count = 1,
                    LastUpdated = s_lastUpdated,
                },
                new CounterProjection
                {
                    Id = "counter-2",
                    Count = 2,
                    LastUpdated = s_lastUpdated,
                },
            ]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));

        await cut.WaitForAssertionAsync(() => {
            cut.FindAll(IndicatorSelector).ShouldBeEmpty();
            indicators.Snapshot(ViewKey).ShouldBeEmpty();
        });

        indicators.Add(new NewItemIndicatorEntry(
            ViewKey,
            "counter-3",
            MessageId: "message-3",
            CreatedAt: time.GetUtcNow()));
        await cut.WaitForAssertionAsync(() => cut.FindAll(IndicatorSelector).Count.ShouldBe(1));

        indicators.DismissForFilterChange(ViewKey);
        await cut.WaitForAssertionAsync(() => cut.FindAll(IndicatorSelector).ShouldBeEmpty());

        indicators.Add(new NewItemIndicatorEntry(
            ViewKey,
            "counter-4",
            MessageId: "message-4",
            CreatedAt: time.GetUtcNow()));
        await cut.WaitForAssertionAsync(() => cut.FindAll(IndicatorSelector).Count.ShouldBe(1));

        time.Advance(TimeSpan.FromSeconds(10));
        await cut.WaitForAssertionAsync(() => cut.FindAll(IndicatorSelector).ShouldBeEmpty());

        indicators.Add(new NewItemIndicatorEntry(
            ViewKey,
            "counter-5",
            MessageId: "message-5",
            CreatedAt: time.GetUtcNow()));
        await cut.WaitForAssertionAsync(() => cut.FindAll(IndicatorSelector).Count.ShouldBe(1));

        indicators.Clear("generated-grid-test");
        await cut.WaitForAssertionAsync(() => cut.FindAll(IndicatorSelector).ShouldBeEmpty());

        indicators.Add(new NewItemIndicatorEntry(
            ViewKey,
            "counter-6",
            MessageId: "message-6",
            CreatedAt: time.GetUtcNow()));
        await cut.WaitForAssertionAsync(() => cut.FindAll(IndicatorSelector).Count.ShouldBe(1));

        IUserContextAccessor userContext = Services.GetRequiredService<IUserContextAccessor>();
        _ = userContext.UserId.Returns("other-user");
        indicators.Snapshot(ViewKey).ShouldBeEmpty();
        await cut.WaitForAssertionAsync(() => cut.FindAll(IndicatorSelector).ShouldBeEmpty());

        cut.Dispose();
        Should.NotThrow(() => indicators.Add(new NewItemIndicatorEntry(
            ViewKey,
            "counter-after-dispose",
            MessageId: "message-after-dispose",
            CreatedAt: time.GetUtcNow())));
    }

    [Fact]
    public async Task CounterProjectionView_Dispose_UnsubscribesIndicatorHandlerExactlyOnce() {
        UseFakeTime(s_fixedNow);
        RecordingNewItemIndicatorStateService indicators = new();
        Services.Replace(ServiceDescriptor.Scoped<INewItemIndicatorStateService>(_ => indicators));
        BunitJSModuleInterop scrollModule = JSInterop.SetupModule(
            "./_content/Hexalith.FrontComposer.Shell/js/fc-datagrid.js");
        var pendingJsCleanup = scrollModule.SetupVoid("disposeViewKey", _ => true);

        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new CounterProjectionLoadedAction(
            "counter-nip-disposal",
            [
                new CounterProjection
                {
                    Id = "counter-1",
                    Count = 1,
                    LastUpdated = s_lastUpdated,
                },
            ]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        await cut.WaitForAssertionAsync(() => indicators.SubscribeCount.ShouldBe(1));
        Action capturedHandler = indicators.ActiveHandler.ShouldNotBeNull();
        RecordingIndicatorSubscription subscription = indicators.Subscription.ShouldNotBeNull();
        List<object> cleanupActions = [];
        dispatcher.ActionDispatched += (_, args) => {
            if (args.Action is ClearPendingPagesAction or CollapseRowAction) {
                cleanupActions.Add(args.Action);
            }
        };

        CounterProjectionView view = cut.Instance;
        Task firstDisposal = view.DisposeAsync().AsTask();
        firstDisposal.IsCompleted.ShouldBeFalse();
        scrollModule.Invocations.Count(invocation => invocation.Identifier == "disposeViewKey").ShouldBe(1);

        Task overlappingDisposal = view.DisposeAsync().AsTask();
        Task secondOverlappingDisposal = view.DisposeAsync().AsTask();
        overlappingDisposal.IsCompletedSuccessfully.ShouldBeTrue();
        secondOverlappingDisposal.IsCompletedSuccessfully.ShouldBeTrue();

        pendingJsCleanup.SetVoidResult();
        await Task.WhenAll(firstDisposal, overlappingDisposal, secondOverlappingDisposal);
        await DisposeComponentsAsync();
        int renderCountAfterDispose = cut.RenderCount;

        subscription.DisposeCount.ShouldBe(1);
        cleanupActions.Count(action => action is ClearPendingPagesAction).ShouldBe(1);
        cleanupActions.Count(action => action is CollapseRowAction).ShouldBe(1);
        scrollModule.Invocations.Count(invocation => invocation.Identifier == "disposeViewKey").ShouldBe(1);
        indicators.ActiveHandler.ShouldBeNull();
        Should.NotThrow(capturedHandler);
        cut.RenderCount.ShouldBe(renderCountAfterDispose);
        subscription.DisposeCount.ShouldBe(1);
    }

    [Fact]
    public async Task CounterProjectionView_SelectedTemplate_RendersInsideGridEnvelopeAndUsesFieldRenderer() {
        UseFakeTime(s_fixedNow);

        Services.AddSingleton(new ProjectionTemplateAssemblySource(
        [
            new ProjectionTemplateDescriptor(
                ProjectionType: typeof(CounterProjection),
                Role: null,
                TemplateType: typeof(SelectedCounterTemplate),
                ContractVersion: ProjectionTemplateContractVersion.Current),
        ]));

        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();

        using CultureScope _ = new(CultureInfo.InvariantCulture);

        dispatcher.Dispatch(new CounterProjectionLoadedAction(
            Guid.NewGuid().ToString(),
            [
                new CounterProjection
                {
                    Id = "counter-1",
                    Count = 1234,
                    LastUpdated = s_lastUpdated,
                },
            ]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        IRenderedComponent<CounterProjectionView> cut = await RenderVirtualizedAsync<CounterProjectionView, CounterProjection>();

        await cut.WaitForAssertionAsync(() => {
            string markup = cut.Markup;
            markup.ShouldContain("data-fc-datagrid");
            markup.ShouldContain("fc-selected-template");
            markup.ShouldContain("sections:3");
            markup.ShouldContain("1,234");
            cut.FindComponents<FluentDataGrid<CounterProjection>>().ShouldBeEmpty();
        });
    }

    /// <summary>Verifies that a shared field and role resolve a slot only in its declaring projection.</summary>
    [Fact]
    public async Task CounterCountSlotStaysIsolatedFromSiblingStatusViewAsync()
    {
        UseFakeTime(s_fixedNow);
        _ = Services.AddSlotOverride<CounterProjection, int, CounterCountSlot>(row => row.Count);
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new CounterProjectionLoadedAction("counter-slot-isolation",
            [new CounterProjection { Id = "counter-1", Count = 42, LastUpdated = s_lastUpdated }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        dispatcher.Dispatch(new StatusCountProjectionLoadedAction("status-slot-isolation",
            [new StatusCountProjection { Id = "status-1", Count = 73 }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        IRenderedComponent<IComponent> cut = Render(builder =>
        {
            builder.OpenComponent<CounterProjectionView>(0);
            builder.CloseComponent();
            builder.OpenComponent<StatusCountProjectionView>(1);
            builder.CloseComponent();
        });
        await FillGridViewportAsync<CounterProjection>(cut);
        await FillGridViewportAsync<StatusCountProjection>(cut);
        IRenderedComponent<CounterProjectionView> counter = cut.FindComponent<CounterProjectionView>();
        IRenderedComponent<StatusCountProjectionView> status = cut.FindComponent<StatusCountProjectionView>();

        await cut.WaitForAssertionAsync(() =>
        {
            const string field = nameof(CounterProjection.Count);
            CounterCountSlot countSlot = counter.FindComponent<CounterCountSlot>().Instance;
            countSlot.Context.ProjectionRole.ShouldBeNull();
            countSlot.Context.Value.ShouldBe(42);

            IProjectionSlotRegistry registry = Services.GetRequiredService<IProjectionSlotRegistry>();
            registry.Resolve(typeof(CounterProjection), role: null, field)
                .ShouldNotBeNull().ComponentType.ShouldBe(typeof(CounterCountSlot));
            registry.Resolve(typeof(StatusCountProjection), role: null, field).ShouldBeNull();

            status.FindComponents<CounterCountSlot>().ShouldBeEmpty();
            status.FindComponents<FcFieldSlotHost<StatusCountProjection, int>>().ShouldBeEmpty();
            status.FindComponent<FluentDataGrid<StatusCountProjection>>()
                .FindAll("td, [role='gridcell']")
                .ShouldContain(cell => cell.TextContent.Trim() == "73");
        });
    }

    [Fact]
    public async Task CounterProjectionView_Level3Slot_ReplacesOneFieldAndLeavesAdjacentFieldsGenerated() {
        UseFakeTime(s_fixedNow);

        // GC-P4 — typed <TComponent> overload catches component-type mismatches at compile time.
        Services.AddSlotOverride<CounterProjection, int, CounterCountSlot>(field: x => x.Count);

        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();

        using CultureScope _ = new(CultureInfo.InvariantCulture);

        dispatcher.Dispatch(new CounterProjectionLoadedAction(
            Guid.NewGuid().ToString(),
            [
                new CounterProjection
                {
                    Id = "counter-1",
                    Count = 1234,
                    LastUpdated = s_lastUpdated,
                },
            ]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        IRenderedComponent<CounterProjectionView> cut = await RenderVirtualizedAsync<CounterProjectionView, CounterProjection>();

        await cut.WaitForAssertionAsync(() => {
            string markup = cut.Markup;

            markup.ShouldSatisfyAllConditions(
                // Slot replaces Count cell content.
                () => markup.ShouldContain("counter-count-slot"),
                () => AssertCountSlotLabelledByVisibleContent(cut),

                // GC-P3 — DataGrid envelope and adjacent generated rendering preserved.
                () => markup.ShouldContain("data-fc-datagrid"),

                // GC-P3 / GC-P8 — use the generated header positions to check the fields in the row.
                () =>
                {
                    var grid = (IHtmlTableElement)cut.Find("[data-fc-datagrid] table[role='grid']");
                    string[] headers = grid.Head.ShouldNotBeNull().Rows.ShouldHaveSingleItem().Cells
                        .Select(header => header.TextContent.Trim())
                        .ToArray();
                    int idColumn = Array.IndexOf(headers, "Id");
                    int lastChangedColumn = Array.IndexOf(headers, "Last changed");
                    headers.ShouldSatisfyAllConditions(
                        () => idColumn.ShouldBeGreaterThanOrEqualTo(0, "The generated grid must have an Id column."),
                        () => headers.ShouldContain("Count"),
                        () => lastChangedColumn.ShouldBeGreaterThanOrEqualTo(0, "The generated grid must have a Last changed column."),
                        () =>
                        {
                            // Without the Id column, this row cannot be selected.
                            if (idColumn < 0)
                            {
                                return;
                            }

                            var cells = grid.Bodies.SelectMany(body => body.Rows)
                                .Select(row => row.Cells)
                                .Where(rowCells => rowCells.Length > idColumn && rowCells[idColumn].TextContent.Trim() == "counter-1")
                                .ShouldHaveSingleItem();
                            if (lastChangedColumn < 0)
                            {
                                return;
                            }

                            lastChangedColumn.ShouldBeLessThan(cells.Length, "The Counter row must have a Last changed cell.");
                            cells[lastChangedColumn].TextContent.Trim().ShouldBe(s_lastUpdated.ToString("d", CultureInfo.InvariantCulture));
                        });
                });
        });

        // GC-P9 — visible-label invariant from Spec line 328 ("slot replacing a badge-like
        // field must preserve visible label text and equivalent accessible name"). Use a
        // DOM-anchored assertion rather than substring matching on the raw markup.
        AngleSharp.Dom.IElement labelElement = cut.Find(".counter-count-slot__label");
        labelElement.TextContent.Trim().ShouldBe("Count");

        // GC-P9 — exactly one slot rendered (one row × one slot field).
        cut.FindAll(".counter-count-slot").Count.ShouldBe(1);
    }

    /// <summary>Verifies that the Counter page forwards an explicit density choice to the field slot.</summary>
    [Fact]
    public async Task CounterPageUsesGeneratedCountAtExplicitCompactDensityAsync()
    {
        UseFakeTime(s_fixedNow);
        using CultureScope culture = new(CultureInfo.InvariantCulture);
        var environment = Substitute.For<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>();
        environment.EnvironmentName.Returns("Production");
        _ = Services.AddSingleton(environment);
        _ = Services.AddScoped<CounterCommandProjectionCatchUpChannel>();
        _ = Services.AddSlotOverride<CounterProjection, int, CounterCountSlot>(row => row.Count);
        _ = Services.AddViewOverride<CounterProjection, Counter.Web.Components.Replacements.CounterFullViewReplacement>();
        await InitializeStoreAsync();
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction(
            "compact-count", [new CounterProjection { Id = "counter-1", Count = 1234, LastUpdated = s_lastUpdated }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        var density = Services.GetRequiredService<IFeature<FrontComposerDensityState>>();
        density.RestoreState(new FrontComposerDensityState(UserPreference: null, EffectiveDensity: DensityLevel.Compact));
        IRenderedComponent<CounterPage> cut = Render<CounterPage>();
        const string count = "[aria-label='Count for counter-1']";
        cut.Find($"{count} .counter-count-slot__value").TextContent.ShouldBe("1,234");
        cut.Find($"{count} .counter-count-slot").HasAttribute("data-fc-counter-slot-mode").ShouldBeFalse();
        cut.Find($"{count} .counter-count-slot").HasAttribute("data-fc-counter-slot-read-only").ShouldBeFalse();

        await cut.InvokeAsync(() => density.RestoreState(new FrontComposerDensityState(DensityLevel.Compact, DensityLevel.Compact)));
        await cut.WaitForAssertionAsync(() =>
        {
            CounterCountSlot slot = cut.FindComponent<CounterCountSlot>().Instance;
            slot.Context.RenderContext.ShouldBe(new RenderContext(
                "test-tenant", "test-user", FcRenderMode.Server, DensityLevel.Compact, IsReadOnly: true));
            slot.Context.IsReadOnly.ShouldBeTrue();
            cut.FindAll($"{count} .counter-count-slot").ShouldBeEmpty();
            cut.Find(count).TextContent.Trim().ShouldBe("1,234");
        });

        await cut.InvokeAsync(() => density.RestoreState(new FrontComposerDensityState(DensityLevel.Compact, DensityLevel.Comfortable)));
        await cut.WaitForAssertionAsync(() =>
        {
            cut.Find($"{count} .counter-count-slot__value").TextContent.ShouldBe("1,234");
            AngleSharp.Dom.IElement group = cut.Find($"{count} .counter-count-slot");
            group.HasAttribute("data-fc-counter-slot-mode").ShouldBeFalse();
            group.HasAttribute("data-fc-counter-slot-read-only").ShouldBeFalse();
        });
    }

    /// <summary>Verifies that refreshing a Counter row and changing the scope's render policy reach its slot.</summary>
    [Fact]
    public async Task CounterProjectionViewPassesCurrentRenderContextAndParentToCountSlot()
    {
        UseFakeTime(s_fixedNow);
        using CultureScope culture = new(CultureInfo.GetCultureInfo("en-US"));
        _ = Services.AddSlotOverride<CounterProjection, int, CounterCountSlot>(row => row.Count);
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        CounterProjection first = new() { Id = "counter-1", Count = 1234, LastUpdated = s_lastUpdated };
        DispatchRow("first-slot-read", first);

        RenderContext original = new("test-tenant", "test-user", FcRenderMode.Server, DensityLevel.Comfortable, IsReadOnly: false);
        IRenderedComponent<CascadingValue<RenderContext>> cut = Render<CascadingValue<RenderContext>>(parameters => parameters
            .Add(cascade => cascade.Value, original)
            .AddChildContent<CounterProjectionView>());
        await FillGridViewportAsync<CounterProjection>(cut.FindComponent<CounterProjectionView>());

        await cut.WaitForAssertionAsync(() => AssertSlot(original, first, "1,234"));
        CounterCountSlot slot = cut.FindComponent<CounterCountSlot>().Instance;
        FieldSlotContext<CounterProjection, int> initial = slot.Context;

        RenderContext diagnosticPreview = original with { IsDevMode = true };
        await cut.InvokeAsync(() => cut.Render(parameters => parameters
            .Add(cascade => cascade.Value, diagnosticPreview)
            .AddChildContent<CounterProjectionView>()));
        await cut.WaitForAssertionAsync(() => AssertSlot(diagnosticPreview, first, "1,234"));

        RenderContext updated = diagnosticPreview with { Mode = FcRenderMode.Auto, IsReadOnly = true };
        await cut.InvokeAsync(() => cut.Render(parameters => parameters
            .Add(cascade => cascade.Value, updated)
            .AddChildContent<CounterProjectionView>()));
        await cut.WaitForAssertionAsync(() =>
        {
            cut.FindComponent<CounterCountSlot>().Instance.ShouldBeSameAs(slot);
            AssertSlot(updated, first, "1,234");
        });

        CounterProjection refreshed = new() { Id = first.Id, Count = 9876, LastUpdated = s_lastUpdated.AddDays(1) };
        await cut.InvokeAsync(() => DispatchRow("second-slot-read", refreshed));
        await cut.WaitForAssertionAsync(() =>
        {
            cut.FindComponent<CounterCountSlot>().Instance.ShouldBeSameAs(slot);
            AssertSlot(updated, refreshed, "9,876");
        });
        initial.RenderContext.ShouldBeSameAs(original);
        initial.Parent.ShouldBeSameAs(first);
        initial.Value.ShouldBe(1234);

        RenderContext diagnosticsOff = updated with { IsDevMode = false };
        await cut.InvokeAsync(() => cut.Render(parameters => parameters
            .Add(cascade => cascade.Value, diagnosticsOff)
            .AddChildContent<CounterProjectionView>()));
        await cut.WaitForAssertionAsync(() => AssertSlot(diagnosticsOff, refreshed, "9,876"));

        void DispatchRow(string correlationId, CounterProjection row)
            => dispatcher.Dispatch(new CounterProjectionLoadedAction(correlationId, [row])
            {
                ScopeTenantId = "test-tenant",
                ScopeUserId = "test-user",
            });

        void AssertSlot(RenderContext expected, CounterProjection parent, string count)
        {
            FieldSlotContext<CounterProjection, int> context = cut.FindComponents<CounterCountSlot>().ShouldHaveSingleItem().Instance.Context;
            context.RenderContext.ShouldBeSameAs(expected);
            context.IsReadOnly.ShouldBe(expected.IsReadOnly);
            context.IsDevMode.ShouldBe(expected.IsDevMode);
            context.Parent.ShouldBeSameAs(parent);
            context.Value.ShouldBe(parent.Count);
            cut.FindAll(".counter-count-slot__value").ShouldHaveSingleItem().TextContent.ShouldBe(count);
            AngleSharp.Dom.IElement group = cut.FindAll(".counter-count-slot").ShouldHaveSingleItem();
            group.GetAttribute("data-fc-counter-slot-mode").ShouldBe(expected.IsDevMode ? expected.Mode.ToString() : null);
            group.GetAttribute("data-fc-counter-slot-read-only").ShouldBe(expected.IsDevMode ? (expected.IsReadOnly ? "true" : "false") : null);
            group.OuterHtml.ShouldNotContain(expected.TenantId);
            group.OuterHtml.ShouldNotContain(expected.UserId);
        }
    }

    [Theory]
    [InlineData("en-US", "Current count", "fr-FR", "Compteur actuel", "fr-FR")]
    [InlineData("fr-FR", "Compteur actuel", "en-US", "Current count", "en-US")]
    [InlineData("de-DE", "Count", "fr-FR", "Compteur actuel", "fr-FR")]
    [InlineData("es-ES", "Count", "en-US", "Current count", "en-US")]
    [InlineData("en-US", "Current count", "fr-FR", "Compteur actuel", "de-DE")]
    public async Task CounterProjectionView_Level3Slot_UsesDomainCultureAndPreservesExplicitLabel(
        string cultureName,
        string expectedCountLabel,
        string nextUiCultureName,
        string nextCountLabel,
        string nextFormattingCultureName) {
        using CultureScope culture = new(CultureInfo.GetCultureInfo(cultureName));
        IStringLocalizer<CounterProjection> localizer = Substitute.For<IStringLocalizer<CounterProjection>>();
        localizer[nameof(CounterProjection.Count)].Returns(static _ => CultureInfo.CurrentUICulture.Name switch {
            "en-US" => new LocalizedString(nameof(CounterProjection.Count), "Current count"),
            "fr-FR" => new LocalizedString(nameof(CounterProjection.Count), "Compteur actuel"),
            "es-ES" => new LocalizedString(nameof(CounterProjection.Count), " "),
            _ => new LocalizedString(nameof(CounterProjection.Count), "Missing count key", resourceNotFound: true),
        });
        localizer[nameof(CounterProjection.LastUpdated)]
            .Returns(new LocalizedString(nameof(CounterProjection.LastUpdated), "Should not replace Last changed"));
        _ = Services.AddSingleton(localizer);
        _ = Services.AddSlotOverride<CounterProjection, int, CounterCountSlot>(row => row.Count);
        _ = Services.AddSlotOverride<CounterProjection, DateTimeOffset, CounterTimestampLabelSlot>(row => row.LastUpdated);

        await InitializeStoreAsync();
        const int count = 1234;
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction(
            "localized-fields", [new CounterProjection { Id = "counter-1", Count = count, LastUpdated = s_lastUpdated }]) {
            ScopeTenantId = "test-tenant",
            ScopeUserId = "test-user",
        });

        IRenderedComponent<CounterProjectionView> cut = await RenderVirtualizedAsync<CounterProjectionView, CounterProjection>();
        await cut.WaitForAssertionAsync(() => {
            cut.Find(".counter-count-slot__label").TextContent.ShouldBe(expectedCountLabel);
            cut.Find(".counter-count-slot__value").TextContent.ShouldBe(count.ToString("N0", CultureInfo.GetCultureInfo(cultureName)));
            cut.Find(".counter-timestamp-slot-label").TextContent.ShouldBe("Last changed");
            FindColumnHeaderLabels(cut).ShouldContain("Count");
        });
        CounterCountSlot countSlot = cut.FindComponent<CounterCountSlot>().Instance;
        CounterTimestampLabelSlot timestampSlot = cut.FindComponent<CounterTimestampLabelSlot>().Instance;
        CultureInfo nextFormattingCulture = CultureInfo.GetCultureInfo(nextFormattingCultureName);
        await cut.InvokeAsync(() => {
            using CultureScope nextCulture = new(nextFormattingCulture, CultureInfo.GetCultureInfo(nextUiCultureName));
            cut.Render();
        });

        await cut.WaitForAssertionAsync(() => {
            cut.FindComponent<CounterCountSlot>().Instance.ShouldBeSameAs(countSlot);
            cut.FindComponent<CounterTimestampLabelSlot>().Instance.ShouldBeSameAs(timestampSlot);
            cut.Find(".counter-count-slot__label").TextContent.ShouldBe(nextCountLabel);
            cut.Find(".counter-count-slot__value").TextContent.ShouldBe(count.ToString("N0", nextFormattingCulture));
            cut.Find(".counter-timestamp-slot-label").TextContent.ShouldBe("Last changed");
        });
        _ = localizer.DidNotReceive()[nameof(CounterProjection.LastUpdated)];
    }

    [Fact]
    public async Task CounterProjectionView_Level3Slot_InvalidComponent_LogsHfc1039_AndRendersGeneratedDefault() {
        // GC-P1 / AC15 — invalid-registration test fixture. Component lacks a Context parameter,
        // so IsCompatibleComponent rejects it and HFC1039 is logged. Resolve returns null and
        // FcFieldSlotHost falls back to RenderDefault, so the cell still shows the generated
        // value "1,234" and no "counter-count-slot" markup appears.
        UseFakeTime(s_fixedNow);

        ListLogger<ProjectionSlotRegistry> capturedLogger = new();
        Services.Replace(ServiceDescriptor.Singleton<ILogger<ProjectionSlotRegistry>>(capturedLogger));

        Services.AddSlotOverride<CounterProjection, int>(
            field: x => x.Count,
            componentType: typeof(InvalidSlotMissingContext));

        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();

        using CultureScope _ = new(CultureInfo.InvariantCulture);

        dispatcher.Dispatch(new CounterProjectionLoadedAction(
            "counter-invalid-slot",
            [
                new CounterProjection
                {
                    Id = "counter-1",
                    Count = 1234,
                    LastUpdated = s_lastUpdated,
                },
            ]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        IRenderedComponent<CounterProjectionView> cut = await RenderVirtualizedAsync<CounterProjectionView, CounterProjection>();

        await cut.WaitForAssertionAsync(() => {
            string markup = cut.Markup;

            markup.ShouldSatisfyAllConditions(
                // Slot was rejected — no slot markup visible.
                () => markup.ShouldNotContain("counter-count-slot"),
                () => markup.ShouldNotContain("INVALID-SLOT-RENDERED"),

                // Generated default still renders the field.
                () => markup.ShouldContain("1,234"),
                () => FindColumnHeaderLabels(cut).ShouldContain("Count"));
        });

        // HFC1039 fired through the support-safe generated event contract.
        capturedLogger.Entries.ShouldContain(e =>
            e.Level == LogLevel.Warning
            && e.EventId.Id == 5826
            && e.EventId.Name == "ProjectionSlotInvalidComponent"
            && e.Message.Contains("HFC1039", StringComparison.Ordinal)
            && e.Message.Contains("ExpectedProjectionTypeDigest=sha256:", StringComparison.Ordinal)
            && e.Message.Contains("ComponentTypeDigest=sha256:", StringComparison.Ordinal)
            && !e.Message.Contains(typeof(CounterProjection).FullName!, StringComparison.Ordinal)
            && !e.Message.Contains(typeof(InvalidSlotMissingContext).FullName!, StringComparison.Ordinal));
    }

    /// <summary>Verifies that a slot render failure preserves the generated Counter row.</summary>
    [Fact]
    public async Task CounterProjectionViewKeepsGeneratedRowWhenLevel3SlotFaults() {
        UseFakeTime(s_fixedNow);
        using CultureScope culture = new(CultureInfo.InvariantCulture);
        ListLogger<FcFieldSlotHost<CounterProjection, int>> slotLogger = new();
        Services.Replace(ServiceDescriptor.Singleton<ILogger<FcFieldSlotHost<CounterProjection, int>>>(slotLogger));
        _ = Services.AddSlotOverride<CounterProjection, int, ThrowingCounterCountSlot>(row => row.Count);

        await InitializeStoreAsync();
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction(
            "counter-throwing-slot",
            [new CounterProjection { Id = "counter-1", Count = 1234, LastUpdated = s_lastUpdated }]) {
            ScopeTenantId = "test-tenant",
            ScopeUserId = "test-user",
        });

        IRenderedComponent<CounterProjectionView> cut = await RenderVirtualizedAsync<CounterProjectionView, CounterProjection>();

        await cut.WaitForAssertionAsync(() => {
            string[] cells = cut.Find("[data-fc-datagrid] tbody tr[role='row']")
                .QuerySelectorAll("[role='gridcell']")
                .Take(3)
                .Select(cell => cell.TextContent.Trim())
                .ToArray();
            cells.ShouldBe(["counter-1", "1,234", "04/14/2026"]);
            slotLogger.Entries.ShouldContain(entry =>
                entry.Level == LogLevel.Warning
                && entry.EventId.Name == "FieldSlotRenderFailed"
                && entry.Message.Contains("HFC2115", StringComparison.Ordinal));
        });
    }

    [Fact]
    public async Task CounterProjectionView_Level2TemplateAndLevel3Slot_TemplateFieldRendererResolvesSlot() {
        // GC-P2 / AC10 / T6 spec line 122 — "tests proving a Level 2 template still renders a
        // Level 3 slot for one field and default generated delegates for adjacent fields".
        UseFakeTime(s_fixedNow);

        Services.AddSingleton(new ProjectionTemplateAssemblySource(
        [
            new ProjectionTemplateDescriptor(
                ProjectionType: typeof(CounterProjection),
                Role: null,
                TemplateType: typeof(SelectedCounterTemplate),
                ContractVersion: ProjectionTemplateContractVersion.Current),
        ]));

        Services.AddSlotOverride<CounterProjection, int, CounterCountSlot>(field: x => x.Count);

        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();

        using CultureScope _ = new(CultureInfo.InvariantCulture);

        dispatcher.Dispatch(new CounterProjectionLoadedAction(
            Guid.NewGuid().ToString(),
            [
                new CounterProjection
                {
                    Id = "counter-1",
                    Count = 1234,
                    LastUpdated = s_lastUpdated,
                },
            ]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        IRenderedComponent<CounterProjectionView> cut = await RenderVirtualizedAsync<CounterProjectionView, CounterProjection>();

        await cut.WaitForAssertionAsync(() => {
            string markup = cut.Markup;

            // Level 2 template owns the body — selected-template marker present, no FluentDataGrid.
            markup.ShouldContain("fc-selected-template");
            cut.FindComponents<FluentDataGrid<CounterProjection>>().ShouldBeEmpty();

            // Level 2 template's FieldRenderer invocation for "Count" resolves through the
            // Level 3 slot per spec line 281 ("the helper checks a Level 3 slot descriptor for
            // (projection, role, field) and falls back to ... generated default field renderer").
            markup.ShouldContain("counter-count-slot");
            AssertCountSlotLabelledByVisibleContent(cut);
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task CounterProjectionView_OverrideFault_PreservesLowerLevelContent(bool templateThrows, bool incompatible)
    {
        UseFakeTime(s_fixedNow);
        Services.AddSingleton(new ProjectionTemplateAssemblySource([
            new ProjectionTemplateDescriptor(typeof(CounterProjection), null,
                templateThrows ? typeof(ThrowingCounterTemplate) : typeof(SelectedCounterTemplate),
                incompatible ? 999 : ProjectionTemplateContractVersion.Current)]));
        Services.AddViewOverride<CounterProjection, ThrowingCounterReplacement>();
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new CounterProjectionLoadedAction("fallback-read-001",
            [new CounterProjection { Id = "synthetic-row-001", Count = 7319, LastUpdated = s_lastUpdated }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        IRenderedComponent<CounterProjectionView> cut = await RenderVirtualizedAsync<CounterProjectionView, CounterProjection>();
        await cut.WaitForAssertionAsync(() =>
        {
            cut.Markup.ShouldContain("data-fc-datagrid");
            if (templateThrows || incompatible)
            {
                IRenderedComponent<FluentDataGrid<CounterProjection>> grid =
                    cut.FindComponent<FluentDataGrid<CounterProjection>>();
                grid.FindAll("td, [role='gridcell']").ShouldContain(cell =>
                    string.Equals(cell.TextContent.Trim(), "synthetic-row-001", StringComparison.Ordinal));
            }
            else
            {
                cut.Find(".fc-selected-template").TextContent.ShouldContain(7319.ToString("N0", CultureInfo.CurrentCulture));
            }
            cut.Markup.ShouldNotContain("SensitiveTokenSentinel");
            cut.Markup.ShouldNotContain("data-fc-diagnostic");
        });
    }

    [Fact]
    public async Task Level4FaultLeavesSiblingProjectionUsable()
    {
        UseFakeTime(s_fixedNow);
        ListLogger<FcProjectionViewOverrideHost<CounterProjection>> logger = new();
        Services.Replace(ServiceDescriptor.Singleton<ILogger<FcProjectionViewOverrideHost<CounterProjection>>>(logger));
        Services.AddSingleton(new ProjectionTemplateAssemblySource([
            new ProjectionTemplateDescriptor(typeof(CounterProjection), null, typeof(SelectedCounterTemplate),
                ProjectionTemplateContractVersion.Current)]));
        Services.AddViewOverride<CounterProjection, ThrowingCounterReplacement>();
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new CounterProjectionLoadedAction("faulting-counter",
            [new CounterProjection { Id = "counter-1", Count = 42, LastUpdated = s_lastUpdated }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });
        dispatcher.Dispatch(new StatusProjectionLoadedAction("initial-status",
            [new StatusProjection { Name = "Status before update", IsEnabled = true }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        IRenderedComponent<IComponent> cut = Render(builder =>
        {
            builder.OpenComponent<CounterProjectionView>(0);
            builder.CloseComponent();
            builder.OpenComponent<StatusProjectionView>(1);
            builder.CloseComponent();
        });
        await FillGridViewportAsync<StatusProjection>(cut);
        IRenderedComponent<StatusProjectionView> sibling = cut.FindComponent<StatusProjectionView>();

        await cut.WaitForAssertionAsync(() =>
        {
            cut.Find(".fc-selected-template").TextContent.ShouldContain("42");
            sibling.Markup.ShouldContain("Status before update");
            logger.Entries.ShouldContain(entry =>
                entry.Level == LogLevel.Warning && entry.Message.Contains("HFC2121", StringComparison.Ordinal));
        });

        await cut.InvokeAsync(() => dispatcher.Dispatch(new StatusProjectionLoadedAction("updated-status",
            [new StatusProjection { Name = "Status after update", IsEnabled = false }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));
        await sibling.WaitForAssertionAsync(() =>
        {
            sibling.Markup.ShouldContain("Status after update");
            sibling.Markup.ShouldNotContain("Status before update");
        });
        cut.Find(".fc-selected-template").TextContent.ShouldContain("42");
    }

    [Fact]
    public async Task CounterProjectionView_Level4Replacement_WinsWhenLevel2TemplateAlsoRegistered() {
        UseFakeTime(s_fixedNow);

        Services.AddSingleton(new ProjectionTemplateAssemblySource(
        [
            new ProjectionTemplateDescriptor(
                ProjectionType: typeof(CounterProjection),
                Role: null,
                TemplateType: typeof(SelectedCounterTemplate),
                ContractVersion: ProjectionTemplateContractVersion.Current),
        ]));
        Services.AddViewOverride<CounterProjection, CounterFullViewReplacement>();

        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();

        using CultureScope _ = new(CultureInfo.InvariantCulture);

        dispatcher.Dispatch(new CounterProjectionLoadedAction(
            Guid.NewGuid().ToString(),
            [
                new CounterProjection
                {
                    Id = "counter-1",
                    Count = 1234,
                    LastUpdated = s_lastUpdated,
                },
            ]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        IRenderedComponent<CounterProjectionView> cut = await RenderVirtualizedAsync<CounterProjectionView, CounterProjection>();

        await cut.WaitForAssertionAsync(() => {
            string markup = cut.Markup;

            markup.ShouldContain("data-fc-datagrid");
            markup.ShouldContain("counter-full-view-heading");
            markup.ShouldNotContain("fc-selected-template");
            cut.FindComponents<FluentDataGrid<CounterProjection>>().ShouldBeEmpty();
            cut.FindAll("[role='status'], [aria-live='polite']").Count.ShouldBe(1);
        });
    }

    [Fact]
    public async Task CounterProjectionView_Level4Replacement_RendersInsideFrameworkEnvelope_AndUsesSafeFieldDelegates() {
        UseFakeTime(s_fixedNow);

        Services.AddViewOverride<CounterProjection, CounterFullViewReplacement>();
        Services.AddSlotOverride<CounterProjection, int, CounterCountSlot>(field: x => x.Count);

        Services.AddFluxor(options => options.ScanAssemblies(typeof(CounterProjection).Assembly)
            .ScanTypes(typeof(DataGridNavigationFeature), typeof(DataGridNavigationReducers), typeof(FilterEffects)));
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();

        using CultureScope _ = new(CultureInfo.InvariantCulture);

        dispatcher.Dispatch(new CounterProjectionLoadedAction(
            Guid.NewGuid().ToString(),
            [
                new CounterProjection
                {
                    Id = "counter-1",
                    Count = 1234,
                    LastUpdated = s_lastUpdated,
                },
            ]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        IRenderedComponent<CounterProjectionView> cut = await RenderVirtualizedAsync<CounterProjectionView, CounterProjection>();

        await cut.WaitForAssertionAsync(() => {
            string markup = cut.Markup;

            // Framework-owned envelope remains outside the replacement.
            markup.ShouldContain("data-fc-datagrid");
            markup.ShouldContain("counter-full-view-heading");

            // Level 4 wins over generated DataGrid body by default.
            cut.FindComponents<FluentDataGrid<CounterProjection>>().ShouldBeEmpty();

            // Lower-level rendering appears only through explicit safe delegates used by the
            // replacement. Count flows through the Level 3 slot; LastUpdated uses generated field rendering.
            markup.ShouldContain("counter-count-slot");
            AssertCountSlotLabelledByVisibleContent(cut);
            cut.Find("section[aria-labelledby='counter-full-view-heading']")
                .QuerySelectorAll("[aria-label='Last changed for counter-1']")
                .ShouldHaveSingleItem().TextContent.Trim().ShouldBe(s_lastUpdated.ToString("d", CultureInfo.InvariantCulture));
        });

        const string viewKey = "Counter:Counter.Domain.CounterProjection";
        string instanceKey = (string)typeof(CounterProjectionView)
            .GetField("_ephemeralViewKey", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(cut.Instance)!;
        ExpandedRowFeature expansion = Services.GetRequiredService<ExpandedRowFeature>();
        await cut.InvokeAsync(() => expansion.RestoreState(new ExpandedRowState
        {
            ExpandedByViewKey = ImmutableDictionary<string, ExpandedRowEntry>.Empty
                .Add(instanceKey, new ExpandedRowEntry("counter-1", s_fixedNow)),
        }));
        DataGridNavigationFeature navigation = Services.GetRequiredService<DataGridNavigationFeature>();
        DataGridNavigationState initial = Services.GetRequiredService<IState<DataGridNavigationState>>().Value;
        LoadedPageFeature pages = Services.GetRequiredService<LoadedPageFeature>();
        LoadedPageState initialPages = Services.GetRequiredService<IState<LoadedPageState>>().Value;
        GridViewSnapshot snapshot = new(0, ImmutableDictionary<string, string>.Empty.Add(ReservedFilterKeys.SearchKey, "none"),
            null, false, null, null, s_fixedNow);
        LoadedPageResult zero = new(1, "-1:04:none", 0, Failed: false, OperatorInitiated: true);
        await cut.InvokeAsync(() =>
        {
            navigation.RestoreState(initial with { ViewStates = initial.ViewStates.SetItem(viewKey, snapshot) });
            pages.RestoreState(initialPages with
            {
                ActiveRequestIdentityByView = initialPages.ActiveRequestIdentityByView.SetItem(viewKey, zero.RequestIdentity),
                LastResultByKey = initialPages.LastResultByKey.SetItem(viewKey, zero),
                LastSuccessfulPrimaryByView = initialPages.LastSuccessfulPrimaryByView.SetItem(viewKey, zero),
            });
        });
        ProjectionViewContext<CounterProjection> empty = cut.FindComponent<CounterFullViewReplacement>().Instance.Context;
        empty.Items.ShouldBeEmpty();
        cut.FindComponents<FluentCard>().ShouldBeEmpty();
        cut.Find("[data-testid='fc-filter-empty-state']").ShouldNotBeNull();
        Render(empty.SectionRenderer("Detail")).Markup.ShouldBeEmpty();
        empty.LifecycleState.ShouldBe("Empty");

        await cut.InvokeAsync(() => dispatcher.Dispatch(new FiltersResetAction(viewKey)));
        Services.GetRequiredService<IState<DataGridNavigationState>>().Value.ViewStates.ShouldNotContainKey(viewKey);
        Services.GetRequiredService<IState<LoadedPageState>>().Value.ActiveRequestIdentityByView[viewKey].ShouldBe(zero.RequestIdentity);
        cut.FindAll("[data-testid='fc-filter-empty-state']").ShouldBeEmpty();
        ProjectionViewContext<CounterProjection> restored = cut.FindComponent<CounterFullViewReplacement>().Instance.Context;
        restored.LifecycleState.ShouldBe("Loaded");
        cut.FindAll(".fc-projection-subtitle, .fc-row-count").ShouldHaveSingleItem().TextContent.ShouldContain("1 counter");
        restored.Items.ShouldHaveSingleItem().Id.ShouldBe("counter-1");
        cut.FindComponents<FluentCard>().ShouldHaveSingleItem();
        cut.Find("[aria-label='Last changed for counter-1']").ShouldNotBeNull();
        Render(restored.SectionRenderer("Detail")).Find(".fc-expand-in-row-detail").TextContent.ShouldContain("counter-1");
    }

    [Fact]
    public async Task Level4FieldRendererEmitsNothingForAnUnrecognizedField()
    {
        UseFakeTime(s_fixedNow);
        Services.AddViewOverride<CounterProjection, FieldRendererCounterReplacement>();
        await InitializeStoreAsync();
        using CultureScope _ = new(CultureInfo.InvariantCulture);
        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction("field-renderer",
            [new CounterProjection { Id = "counter-1", Count = 1234, LastUpdated = s_lastUpdated }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        IRenderedComponent<CounterProjectionView> cut = Render<CounterProjectionView>();
        await cut.WaitForAssertionAsync(() =>
        {
            cut.Find("[data-known-field]").TextContent.ShouldBe("1,234");
            var unknownFields = cut.FindAll("[data-requested-field]");
            unknownFields.Count.ShouldBe(3);
            foreach (var field in unknownFields)
            {
                field.InnerHtml.ShouldBeEmpty();
            }
            cut.FindComponents<FluentDataGrid<CounterProjection>>().ShouldBeEmpty();
        });
    }

    [Fact]
    public async Task Level4DefaultBodyUsesTheCurrentRenderSnapshot()
    {
        UseFakeTime(s_fixedNow);
        Services.AddViewOverride<CounterProjection, DefaultBodyCounterReplacement>();
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new CounterProjectionLoadedAction("first-read",
            [new CounterProjection { Id = "initial-row", Count = 10, LastUpdated = s_lastUpdated }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        IRenderedComponent<CounterProjectionView> cut = await RenderVirtualizedAsync<CounterProjectionView, CounterProjection>();
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldContain("initial-row"));
        ProjectionViewContext<CounterProjection> initial = cut.FindComponent<DefaultBodyCounterReplacement>().Instance.Context;

        await cut.InvokeAsync(() => dispatcher.Dispatch(new CounterProjectionLoadedAction("second-read",
            [new CounterProjection { Id = "updated-row", Count = 20, LastUpdated = s_lastUpdated }])
            { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" }));

        await cut.WaitForAssertionAsync(() =>
        {
            ProjectionViewContext<CounterProjection> current = cut.FindComponent<DefaultBodyCounterReplacement>().Instance.Context;
            current.ShouldNotBeSameAs(initial);
            current.DefaultBody.ShouldNotBeSameAs(initial.DefaultBody);
            current.Items.ShouldHaveSingleItem().Id.ShouldBe("updated-row");
            cut.Markup.ShouldContain("updated-row");
            cut.Markup.ShouldNotContain("initial-row");
        });
    }

    [Fact]
    public async Task CounterProjectionView_Level4InvalidComponent_LogsHfc1043_AndRendersGeneratedDefault() {
        UseFakeTime(s_fixedNow);

        ListLogger<ProjectionViewOverrideRegistry> capturedLogger = new();
        Services.Replace(ServiceDescriptor.Singleton<ILogger<ProjectionViewOverrideRegistry>>(capturedLogger));
        Services.AddSingleton(new ProjectionViewOverrideDescriptorSource([
            new ProjectionViewOverrideDescriptor(typeof(CounterProjection), null, typeof(InvalidViewMissingContext),
                ProjectionViewOverrideContractVersion.Current, nameof(InvalidViewMissingContext)),
        ]));

        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();

        using CultureScope _ = new(CultureInfo.InvariantCulture);

        dispatcher.Dispatch(new CounterProjectionLoadedAction(
            Guid.NewGuid().ToString(),
            [
                new CounterProjection
                {
                    Id = "counter-1",
                    Count = 1234,
                    LastUpdated = s_lastUpdated,
                },
            ]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        IRenderedComponent<CounterProjectionView> cut = await RenderVirtualizedAsync<CounterProjectionView, CounterProjection>();

        await cut.WaitForAssertionAsync(() => {
            string markup = cut.Markup;
            cut.FindComponents<FluentDataGrid<CounterProjection>>().ShouldNotBeEmpty();
            markup.ShouldContain("1,234");
            markup.ShouldNotContain("INVALID-VIEW-RENDERED");
        });

        capturedLogger.Entries.ShouldContain(e =>
            e.Level == LogLevel.Warning
            && e.EventId.Id == 5833
            && e.EventId.Name == "ProjectionViewOverrideInvalidComponent"
            && e.Message.Contains("HFC1043", StringComparison.Ordinal)
            && e.Message.Contains("ProjectionTypeDigest=sha256:", StringComparison.Ordinal)
            && e.Message.Contains("ComponentTypeDigest=sha256:", StringComparison.Ordinal)
            && !e.Message.Contains(typeof(CounterProjection).FullName!, StringComparison.Ordinal)
            && !e.Message.Contains(typeof(InvalidViewMissingContext).FullName!, StringComparison.Ordinal));
    }

    /// <summary>Verifies that a stale Level 3 Counter slot major contract version logs HFC1041, records a rejection, and falls back to the generated default cell.</summary>
    [Fact]
    public async Task CounterSlotStaleContractVersionLogsHfc1041RecordsRejectionAndFallsBackToGeneratedDefault()
    {
        UseFakeTime(s_fixedNow);

        ListLogger<ProjectionSlotRegistry> capturedLogger = new();
        CustomizationContractRejectionLog rejectionLog = new();
        Services.Replace(ServiceDescriptor.Singleton<ILogger<ProjectionSlotRegistry>>(capturedLogger));
        Services.AddSingleton<ICustomizationContractRejectionLog>(rejectionLog);
        Services.AddSingleton(new ProjectionSlotDescriptorSource([
            new ProjectionSlotDescriptor(
                ProjectionType: typeof(CounterProjection),
                FieldName: nameof(CounterProjection.Count),
                FieldType: typeof(int),
                Role: null,
                ComponentType: typeof(CounterCountSlot),
                ContractVersion: (ProjectionSlotContractVersion.Major + 1) * 1_000_000),
        ]));

        await InitializeStoreAsync();
        using CultureScope culture = new(CultureInfo.InvariantCulture);

        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction(
            "counter-stale-slot",
            [
                new CounterProjection
                {
                    Id = "counter-1",
                    Count = 1234,
                    LastUpdated = s_lastUpdated,
                },
            ])
        {
            ScopeTenantId = "test-tenant",
            ScopeUserId = "test-user",
        });

        IRenderedComponent<CounterProjectionView> cut = await RenderVirtualizedAsync<CounterProjectionView, CounterProjection>();

        await cut.WaitForAssertionAsync(() =>
        {
            string markup = cut.Markup;
            markup.ShouldNotContain("counter-count-slot");
            markup.ShouldContain("1,234");
            FindColumnHeaderLabels(cut).ShouldContain("Count");
        });

        capturedLogger.Entries.ShouldContain(entry =>
            entry.Level == LogLevel.Warning
            && entry.EventId.Name == "ProjectionSlotIncompatibleContractVersion"
            && entry.Message.Contains(FcDiagnosticIds.HFC1041_ProjectionSlotContractVersionMismatch, StringComparison.Ordinal)
            && entry.Message.Contains("Decision=MajorMismatch", StringComparison.Ordinal)
            && entry.Message.Contains("Expected=2.0.0", StringComparison.Ordinal)
            && entry.Message.Contains("Actual=1.0.0", StringComparison.Ordinal)
            && entry.Message.Contains("ProjectionTypeDigest=sha256:", StringComparison.Ordinal)
            && entry.Message.Contains("FieldDigest=sha256:", StringComparison.Ordinal)
            && !entry.Message.Contains(typeof(CounterProjection).FullName!, StringComparison.Ordinal)
            && !entry.Message.Contains(typeof(CounterCountSlot).FullName!, StringComparison.Ordinal));

        CustomizationContractRejection rejection = rejectionLog.Rejections.ShouldHaveSingleItem();
        rejection.Level.ShouldBe(CustomizationLevel.Level3);
        rejection.DiagnosticId.ShouldBe(FcDiagnosticIds.HFC1041_ProjectionSlotContractVersionMismatch);
        rejection.ProjectionTypeName.ShouldBe(typeof(CounterProjection).FullName);
        rejection.ComponentTypeName.ShouldBe(typeof(CounterCountSlot).FullName);
        rejection.FieldName.ShouldBe(nameof(CounterProjection.Count));
        rejection.Comparison.Decision.ShouldBe(CustomizationContractVersionDecision.MajorMismatch);
    }

    /// <summary>Verifies that a source-compatible Level 3 Counter slot minor contract drift logs HFC1041 without rejection and still renders the Counter slot.</summary>
    [Fact]
    public async Task CounterSlotMinorContractDriftLogsHfc1041AndRendersCounterCountSlot()
    {
        UseFakeTime(s_fixedNow);

        ListLogger<ProjectionSlotRegistry> capturedLogger = new();
        CustomizationContractRejectionLog rejectionLog = new();
        Services.Replace(ServiceDescriptor.Singleton<ILogger<ProjectionSlotRegistry>>(capturedLogger));
        Services.AddSingleton<ICustomizationContractRejectionLog>(rejectionLog);
        Services.AddSingleton(new ProjectionSlotDescriptorSource([
            new ProjectionSlotDescriptor(
                ProjectionType: typeof(CounterProjection),
                FieldName: nameof(CounterProjection.Count),
                FieldType: typeof(int),
                Role: null,
                ComponentType: typeof(CounterCountSlot),
                ContractVersion: ProjectionSlotContractVersion.Current + 1_000),
        ]));

        await InitializeStoreAsync();
        using CultureScope culture = new(CultureInfo.InvariantCulture);

        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction(
            "counter-minor-drift-slot",
            [
                new CounterProjection
                {
                    Id = "counter-1",
                    Count = 1234,
                    LastUpdated = s_lastUpdated,
                },
            ])
        {
            ScopeTenantId = "test-tenant",
            ScopeUserId = "test-user",
        });

        IRenderedComponent<CounterProjectionView> cut = await RenderVirtualizedAsync<CounterProjectionView, CounterProjection>();

        await cut.WaitForAssertionAsync(() =>
        {
            cut.Markup.ShouldContain("counter-count-slot");
            cut.Find(".counter-count-slot__value").TextContent.ShouldBe("1,234");
            AssertCountSlotLabelledByVisibleContent(cut);
        });

        rejectionLog.Rejections.ShouldBeEmpty();
        capturedLogger.Entries.ShouldContain(entry =>
            entry.Level == LogLevel.Information
            && entry.EventId.Name == "ProjectionSlotContractVersionDrift"
            && entry.Message.Contains(FcDiagnosticIds.HFC1041_ProjectionSlotContractVersionMismatch, StringComparison.Ordinal)
            && entry.Message.Contains("1.1.0", StringComparison.Ordinal)
            && entry.Message.Contains("1.0.0", StringComparison.Ordinal));
    }

    /// <summary>Verifies that a stale Level 2 Counter template major contract version logs HFC1035, records a rejection, and falls back to the generated DataGrid.</summary>
    [Fact]
    public async Task CounterTemplateStaleContractVersionLogsHfc1035RecordsRejectionAndFallsBackToGeneratedGrid()
    {
        UseFakeTime(s_fixedNow);

        ListLogger<ProjectionTemplateRegistry> capturedLogger = new();
        CustomizationContractRejectionLog rejectionLog = new();
        Services.Replace(ServiceDescriptor.Singleton<ILogger<ProjectionTemplateRegistry>>(capturedLogger));
        Services.AddSingleton<ICustomizationContractRejectionLog>(rejectionLog);
        Services.AddSingleton(new ProjectionTemplateAssemblySource([
            new ProjectionTemplateDescriptor(
                ProjectionType: typeof(CounterProjection),
                Role: null,
                TemplateType: typeof(CounterCardLayoutTemplate),
                ContractVersion: (ProjectionTemplateContractVersion.Major + 1) * 1_000_000),
        ]));

        await InitializeStoreAsync();
        using CultureScope culture = new(CultureInfo.InvariantCulture);

        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction(
            "counter-stale-template",
            [
                new CounterProjection
                {
                    Id = "counter-1",
                    Count = 1234,
                    LastUpdated = s_lastUpdated,
                },
            ])
        {
            ScopeTenantId = "test-tenant",
            ScopeUserId = "test-user",
        });

        IRenderedComponent<CounterProjectionView> cut = await RenderVirtualizedAsync<CounterProjectionView, CounterProjection>();

        await cut.WaitForAssertionAsync(() =>
        {
            cut.FindComponents<FluentDataGrid<CounterProjection>>().ShouldNotBeEmpty();
            cut.Markup.ShouldNotContain("counter-card-template");
            cut.Markup.ShouldContain("1,234");
        });

        capturedLogger.Entries.ShouldContain(entry =>
            entry.Level == LogLevel.Warning
            && entry.EventId.Name == "ProjectionTemplateIncompatibleContractVersion"
            && entry.Message.Contains(FcDiagnosticIds.HFC1035_ProjectionTemplateContractVersionMismatch, StringComparison.Ordinal)
            && entry.Message.Contains("Decision=MajorMismatch", StringComparison.Ordinal)
            && entry.Message.Contains("Expected=2.0.0", StringComparison.Ordinal)
            && entry.Message.Contains("Actual=1.0.0", StringComparison.Ordinal));

        CustomizationContractRejection rejection = rejectionLog.Rejections.ShouldHaveSingleItem();
        rejection.Level.ShouldBe(CustomizationLevel.Level2);
        rejection.DiagnosticId.ShouldBe(FcDiagnosticIds.HFC1035_ProjectionTemplateContractVersionMismatch);
        rejection.ProjectionTypeName.ShouldBe(typeof(CounterProjection).FullName);
        rejection.ComponentTypeName.ShouldBe(typeof(CounterCardLayoutTemplate).FullName);
        rejection.Comparison.Decision.ShouldBe(CustomizationContractVersionDecision.MajorMismatch);
    }

    /// <summary>Verifies that a source-compatible Level 2 Counter template minor contract drift logs HFC1036 without rejection and still renders the card template.</summary>
    [Fact]
    public async Task CounterTemplateMinorContractDriftLogsHfc1036AndRendersCounterCardLayoutTemplate()
    {
        UseFakeTime(s_fixedNow);

        ListLogger<ProjectionTemplateRegistry> capturedLogger = new();
        CustomizationContractRejectionLog rejectionLog = new();
        Services.Replace(ServiceDescriptor.Singleton<ILogger<ProjectionTemplateRegistry>>(capturedLogger));
        Services.AddSingleton<ICustomizationContractRejectionLog>(rejectionLog);
        Services.AddSingleton(new ProjectionTemplateAssemblySource([
            new ProjectionTemplateDescriptor(
                ProjectionType: typeof(CounterProjection),
                Role: null,
                TemplateType: typeof(CounterCardLayoutTemplate),
                ContractVersion: ProjectionTemplateContractVersion.Current + 1_000),
        ]));

        await InitializeStoreAsync();
        using CultureScope culture = new(CultureInfo.InvariantCulture);

        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction(
            "counter-minor-drift-template",
            [
                new CounterProjection
                {
                    Id = "counter-1",
                    Count = 1234,
                    LastUpdated = s_lastUpdated,
                },
            ])
        {
            ScopeTenantId = "test-tenant",
            ScopeUserId = "test-user",
        });

        IRenderedComponent<CounterProjectionView> cut = await RenderVirtualizedAsync<CounterProjectionView, CounterProjection>();

        await cut.WaitForAssertionAsync(() =>
        {
            cut.Markup.ShouldContain("counter-card-template");
            cut.FindComponents<FluentDataGrid<CounterProjection>>().ShouldBeEmpty();
            cut.Markup.ShouldContain("1,234");
        });

        rejectionLog.Rejections.ShouldBeEmpty();
        capturedLogger.Entries.ShouldContain(entry =>
            entry.Level == LogLevel.Information
            && entry.EventId.Name == "ProjectionTemplateContractVersionDrift"
            && entry.Message.Contains(FcDiagnosticIds.HFC1036_ProjectionTemplateContractVersionDrift, StringComparison.Ordinal)
            && entry.Message.Contains("1.1.0", StringComparison.Ordinal)
            && entry.Message.Contains("1.0.0", StringComparison.Ordinal));
    }

    /// <summary>Verifies that a stale Level 4 Counter view replacement major contract version logs HFC1045, records rejection diagnostics, and falls back to the generated DataGrid.</summary>
    [Fact]
    public async Task CounterViewOverrideStaleContractVersionLogsHfc1045RecordsRejectionAndFallsBackToGeneratedGrid()
    {
        UseFakeTime(s_fixedNow);

        ListLogger<ProjectionViewOverrideRegistry> capturedLogger = new();
        CustomizationContractRejectionLog rejectionLog = new();
        Services.Replace(ServiceDescriptor.Singleton<ILogger<ProjectionViewOverrideRegistry>>(capturedLogger));
        Services.AddSingleton<ICustomizationContractRejectionLog>(rejectionLog);
        Services.AddSingleton(new ProjectionViewOverrideDescriptorSource([
            new ProjectionViewOverrideDescriptor(
                ProjectionType: typeof(CounterProjection),
                Role: null,
                ComponentType: typeof(CounterFullViewReplacement),
                ContractVersion: (ProjectionViewOverrideContractVersion.Major + 1) * 1_000_000,
                RegistrationSource: nameof(CounterFullViewReplacement)),
        ]));

        await InitializeStoreAsync();
        using CultureScope culture = new(CultureInfo.InvariantCulture);

        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction(
            "counter-stale-view-override",
            [
                new CounterProjection
                {
                    Id = "counter-1",
                    Count = 1234,
                    LastUpdated = s_lastUpdated,
                },
            ])
        {
            ScopeTenantId = "test-tenant",
            ScopeUserId = "test-user",
        });

        IRenderedComponent<CounterProjectionView> cut = await RenderVirtualizedAsync<CounterProjectionView, CounterProjection>();

        await cut.WaitForAssertionAsync(() =>
        {
            cut.FindComponents<FluentDataGrid<CounterProjection>>().ShouldNotBeEmpty();
            cut.Markup.ShouldNotContain("counter-full-view-heading");
            cut.Markup.ShouldContain("1,234");
        });

        capturedLogger.Entries.ShouldContain(entry =>
            entry.Level == LogLevel.Warning
            && entry.EventId.Name == "ProjectionViewOverrideIncompatibleContractVersion"
            && entry.Message.Contains(FcDiagnosticIds.HFC1045_ProjectionViewOverrideContractVersionMismatch, StringComparison.Ordinal)
            && entry.Message.Contains("Decision=MajorMismatch", StringComparison.Ordinal)
            && entry.Message.Contains("Expected=2.0.0", StringComparison.Ordinal)
            && entry.Message.Contains("Actual=1.0.0", StringComparison.Ordinal)
            && entry.Message.Contains("ProjectionTypeDigest=sha256:", StringComparison.Ordinal)
            && !entry.Message.Contains(typeof(CounterProjection).FullName!, StringComparison.Ordinal)
            && !entry.Message.Contains(typeof(CounterFullViewReplacement).FullName!, StringComparison.Ordinal));

        CustomizationContractRejection rejection = rejectionLog.Rejections.ShouldHaveSingleItem();
        rejection.Level.ShouldBe(CustomizationLevel.Level4);
        rejection.DiagnosticId.ShouldBe(FcDiagnosticIds.HFC1045_ProjectionViewOverrideContractVersionMismatch);
        rejection.ProjectionTypeName.ShouldBe(typeof(CounterProjection).FullName);
        rejection.ComponentTypeName.ShouldBe(typeof(CounterFullViewReplacement).FullName);
        rejection.Comparison.Decision.ShouldBe(CustomizationContractVersionDecision.MajorMismatch);

        IProjectionViewOverrideDiagnostics diagnostics = Services.GetRequiredService<IProjectionViewOverrideRegistry>()
            .ShouldBeAssignableTo<IProjectionViewOverrideDiagnostics>()
            .ShouldNotBeNull();
        ProjectionViewOverrideRejection overrideRejection = diagnostics.RejectedDescriptors.ShouldHaveSingleItem();
        overrideRejection.DiagnosticId.ShouldBe(FcDiagnosticIds.HFC1045_ProjectionViewOverrideContractVersionMismatch);
        overrideRejection.Descriptor.ComponentType.ShouldBe(typeof(CounterFullViewReplacement));
    }

    /// <summary>Verifies that a source-compatible Level 4 Counter view replacement minor contract drift logs HFC1045 without rejection and still renders the replacement.</summary>
    [Fact]
    public async Task CounterViewOverrideMinorContractDriftLogsHfc1045AndRendersCounterFullViewReplacement()
    {
        UseFakeTime(s_fixedNow);

        ListLogger<ProjectionViewOverrideRegistry> capturedLogger = new();
        CustomizationContractRejectionLog rejectionLog = new();
        Services.Replace(ServiceDescriptor.Singleton<ILogger<ProjectionViewOverrideRegistry>>(capturedLogger));
        Services.AddSingleton<ICustomizationContractRejectionLog>(rejectionLog);
        Services.AddSingleton(new ProjectionViewOverrideDescriptorSource([
            new ProjectionViewOverrideDescriptor(
                ProjectionType: typeof(CounterProjection),
                Role: null,
                ComponentType: typeof(CounterFullViewReplacement),
                ContractVersion: ProjectionViewOverrideContractVersion.Current + 1_000,
                RegistrationSource: nameof(CounterFullViewReplacement)),
        ]));

        await InitializeStoreAsync();
        using CultureScope culture = new(CultureInfo.InvariantCulture);

        Services.GetRequiredService<IDispatcher>().Dispatch(new CounterProjectionLoadedAction(
            "counter-minor-drift-view-override",
            [
                new CounterProjection
                {
                    Id = "counter-1",
                    Count = 1234,
                    LastUpdated = s_lastUpdated,
                },
            ])
        {
            ScopeTenantId = "test-tenant",
            ScopeUserId = "test-user",
        });

        IRenderedComponent<CounterProjectionView> cut = await RenderVirtualizedAsync<CounterProjectionView, CounterProjection>();

        await cut.WaitForAssertionAsync(() =>
        {
            cut.Markup.ShouldContain("counter-full-view-heading");
            cut.FindComponents<FluentDataGrid<CounterProjection>>().ShouldBeEmpty();
            cut.Markup.ShouldContain("1,234");
        });

        rejectionLog.Rejections.ShouldBeEmpty();
        capturedLogger.Entries.ShouldContain(entry =>
            entry.Level == LogLevel.Information
            && entry.EventId.Name == "ProjectionViewOverrideContractVersionDrift"
            && entry.Message.Contains(FcDiagnosticIds.HFC1045_ProjectionViewOverrideContractVersionMismatch, StringComparison.Ordinal)
            && entry.Message.Contains("1.1.0", StringComparison.Ordinal)
            && entry.Message.Contains("1.0.0", StringComparison.Ordinal));
    }

    [Fact]
    public async Task StatusProjectionView_NullAndBooleanValues_RenderSnapshot() {
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();

        // Pin culture so the localized aria-labels in the snapshot are deterministic regardless of
        // the runner's OS locale (matches the sibling Counter snapshot tests).
        using CultureScope _ = new(CultureInfo.InvariantCulture);

        dispatcher.Dispatch(new StatusProjectionLoadedAction(
            "status-null-and-boolean-snapshot",
            [
                new StatusProjection { Name = null, IsEnabled = true },
                new StatusProjection { Name = "Beta", IsEnabled = false },
                new StatusProjection { Name = "Gamma", IsEnabled = null },
            ]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        IRenderedComponent<StatusProjectionView> cut = await RenderVirtualizedAsync<StatusProjectionView, StatusProjection>();

        string? settledMarkup = null;
        await cut.WaitForAssertionAsync(() => {
            AssertGridLoadingHasSettled(cut);
            string markup = cut.Markup;
            markup.ShouldContain("Yes");
            markup.ShouldContain("No");
            markup.ShouldContain("—");
            settledMarkup = markup;
        });

        await Verify(NormalizeGridMarkup(settledMarkup.ShouldNotBeNull()));
    }

    private FakeTimeProvider UseFakeTime(DateTimeOffset utcNow) {
        FakeTimeProvider fake = new(utcNow);
        Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(fake));
        return fake;
    }

    private static void AssertCountSlotLabelledByVisibleContent(IRenderedComponent<CounterProjectionView> cut)
    {
        AngleSharp.Dom.IElement slot = cut.Find(".counter-count-slot");
        string? labelId = slot.QuerySelector(".counter-count-slot__label").ShouldNotBeNull().Id;
        string? valueId = slot.QuerySelector(".counter-count-slot__value").ShouldNotBeNull().Id;
        labelId.ShouldNotBeNullOrWhiteSpace();
        valueId.ShouldNotBeNullOrWhiteSpace();
        slot.GetAttribute("aria-labelledby").ShouldBe($"{labelId} {valueId}");
    }

    private static string[] FindColumnHeaderLabels(IRenderedComponent<CounterProjectionView> cut)
        => cut.Find("[data-fc-datagrid]")
            .QuerySelectorAll("th[scope='col']:not([role]), thead tr > th:not([scope]):not([role]), [role='columnheader']")
            .Select(header => header.TextContent.Trim())
            .ToArray();

    private static void AssertGridLoadingHasSettled<TComponent>(IRenderedComponent<TComponent> cut)
        where TComponent : IComponent
    {
        AngleSharp.Dom.IElement grid = cut.Find("[data-fc-datagrid] table.fluent-data-grid");
        grid.GetAttribute("loading").ShouldNotBe("true");
        grid.ClassList.ShouldNotContain("loading");
    }

    private static string NormalizeGridMarkup(string markup) {
        string normalized = Regex.Replace(markup, "\\s+id=\"[^\"]+\"", string.Empty);
        normalized = Regex.Replace(normalized, "\\s+blazor:[^=]+=\"[^\"]*\"", string.Empty);
        normalized = Regex.Replace(normalized, "data-fc-stale-owner=\"[0-9a-f]{32}\"", "data-fc-stale-owner=\"{owner}\"");
        normalized = Regex.Replace(normalized, "data-fc-datagrid-instance=\"[0-9a-f]{32}\"", "data-fc-datagrid-instance=\"{instance}\"");
        // Blazor CSS-isolation scope ids (` b-xxxxxxxxxx`) are an SDK implementation detail: the
        // hash salt changes across .NET SDK feature-band bumps, so the same unchanged component
        // emits a different `b-...` token and breaks the snapshot. Scrub the scope token so the
        // snapshot stays stable across SDK upgrades.
        normalized = Regex.Replace(normalized, @" b-[0-9a-z]{10}\b", " b-{scope}");
        return normalized.Replace("\r\n", "\n").TrimEnd('\r', '\n') + "\n";
    }

    private sealed class CultureScope : IDisposable {
        private readonly CultureInfo _originalCulture;
        private readonly CultureInfo _originalUICulture;

        public CultureScope(CultureInfo culture, CultureInfo? uiCulture = null) {
            _originalCulture = CultureInfo.CurrentCulture;
            _originalUICulture = CultureInfo.CurrentUICulture;
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = uiCulture ?? culture;
        }

        public void Dispose() {
            CultureInfo.CurrentCulture = _originalCulture;
            CultureInfo.CurrentUICulture = _originalUICulture;
        }
    }

    private sealed class SelectedCounterTemplate : ComponentBase {
        [Parameter]
        public ProjectionTemplateContext<CounterProjection> Context { get; set; } = default!;

        protected override void BuildRenderTree(RenderTreeBuilder builder) {
            CounterProjection row = Context.Items[0];
            builder.OpenElement(0, "div");
            builder.AddAttribute(1, "class", "fc-selected-template");
            builder.AddContent(2, "sections:" + Context.Sections.Count.ToString(CultureInfo.InvariantCulture));
            builder.AddContent(3, Context.FieldRenderer(row, nameof(CounterProjection.Count)));
            builder.CloseElement();
        }
    }

    // GC-P1 — invalid Level 3 slot fixture: lacks the required [Parameter] Context property.
    // Triggers IsCompatibleComponent rejection → HFC1039 → fail-soft to default rendering.
    private sealed class InvalidSlotMissingContext : ComponentBase {
        protected override void BuildRenderTree(RenderTreeBuilder builder) {
            builder.OpenElement(0, "span");
            builder.AddAttribute(1, "class", "invalid-slot-marker");
            builder.AddContent(2, "INVALID-SLOT-RENDERED");
            builder.CloseElement();
        }
    }

    private sealed class ListLogger<T> : ILogger<T> {
        public List<(LogLevel Level, EventId EventId, string Message)> Entries { get; } = [];

        public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
            => Entries.Add((logLevel, eventId, formatter(state, exception)));

        private sealed class NullScope : IDisposable {
            public static readonly NullScope Instance = new();

            public void Dispose() {
            }
        }
    }

    private sealed class RecordingNewItemIndicatorStateService : INewItemIndicatorStateService {
        public Action? ActiveHandler { get; private set; }

        public RecordingIndicatorSubscription? Subscription { get; private set; }

        public int SubscribeCount { get; private set; }

        public IDisposable Subscribe(string viewKey, Action handler) {
            ArgumentException.ThrowIfNullOrWhiteSpace(viewKey);
            ArgumentNullException.ThrowIfNull(handler);
            SubscribeCount++;
            ActiveHandler = handler;
            Subscription = new RecordingIndicatorSubscription(this);
            return Subscription;
        }

        public void Add(NewItemIndicatorEntry entry) {
        }

        public IReadOnlyList<NewItemIndicatorEntry> Snapshot(string viewKey) => [];

        public void DismissForFilterChange(string viewKey) {
        }

        public void DismissMaterialized(string viewKey, string entityKey) {
        }

        public void Clear(string reason) {
        }

        public void Dispose() {
        }

        public void Release(RecordingIndicatorSubscription subscription) {
            if (ReferenceEquals(subscription, Subscription)) {
                ActiveHandler = null;
            }
        }
    }

    private sealed class RecordingIndicatorSubscription(RecordingNewItemIndicatorStateService owner) : IDisposable {
        public int DisposeCount { get; private set; }

        public void Dispose() {
            DisposeCount++;
            owner.Release(this);
        }
    }
}
