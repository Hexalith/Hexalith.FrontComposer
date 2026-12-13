// ATDD RED PHASE — Story 3-2 Task 10.4 (D5, D6; AC3, AC4, AC5)
// Fails at compile until Task 5 (FcLayoutBreakpointWatcher component) lands.

using Bunit;

using Fluxor;

using Hexalith.FrontComposer.Shell.Components.Layout;
using Hexalith.FrontComposer.Shell.State.Navigation;
using Hexalith.FrontComposer.Shell.Tests.Infrastructure.Telemetry;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Components.Layout;

/// <summary>
/// Story 3-2 Task 10.4 — watcher lifecycle tests.
/// D5 (headless + import on first render + DisposeAsync), D6 (JS module dedup + composed tier).
/// </summary>
public sealed class FcLayoutBreakpointWatcherTests : LayoutComponentTestBase {
    private const string ModulePath = "./_content/Hexalith.FrontComposer.Shell/js/fc-layout-breakpoints.js";

    private readonly CapturingLogger<FcLayoutBreakpointWatcher> _logger = new();

    public FcLayoutBreakpointWatcherTests()
    {
        Services.Replace(ServiceDescriptor.Singleton<ILogger<FcLayoutBreakpointWatcher>>(_logger));
        EnsureStoreInitialized();
    }

    [Fact]
    public void ImportsModuleOnFirstRender() {
        BunitJSModuleInterop module = JSInterop.SetupModule(ModulePath);
        _ = module.SetupModule("subscribe", _ => true);
        _ = module.SetupVoid("unsubscribe", _ => true).SetVoidResult();

        IRenderedComponent<FcLayoutBreakpointWatcher> cut = Render<FcLayoutBreakpointWatcher>();

        cut.WaitForAssertion(() =>
            JSInterop.Invocations["import"].ShouldNotBeEmpty("Module must be imported on first render (D5)"));
    }

    [Fact]
    public async Task DispatchesInitialTierOnSubscribe() {
        BunitJSModuleInterop module = JSInterop.SetupModule(ModulePath);
        _ = module.SetupModule("subscribe", _ => true);
        _ = module.SetupVoid("unsubscribe", _ => true).SetVoidResult();

        IRenderedComponent<FcLayoutBreakpointWatcher> cut = Render<FcLayoutBreakpointWatcher>();
        IState<FrontComposerNavigationState> state = Services.GetRequiredService<IState<FrontComposerNavigationState>>();

        // Simulate the JS module's initial subscribe emission: "browser is currently at Tablet".
        await cut.Instance.OnViewportTierChangedAsync((int)ViewportTier.Tablet);

        cut.WaitForAssertion(() =>
            state.Value.CurrentViewport.ShouldBe(ViewportTier.Tablet));
    }

    [Fact]
    public async Task DispatchesOnSubsequentChange() {
        BunitJSModuleInterop module = JSInterop.SetupModule(ModulePath);
        _ = module.SetupModule("subscribe", _ => true);
        _ = module.SetupVoid("unsubscribe", _ => true).SetVoidResult();

        IRenderedComponent<FcLayoutBreakpointWatcher> cut = Render<FcLayoutBreakpointWatcher>();
        IState<FrontComposerNavigationState> state = Services.GetRequiredService<IState<FrontComposerNavigationState>>();

        await cut.Instance.OnViewportTierChangedAsync((int)ViewportTier.Desktop);
        state.Value.CurrentViewport.ShouldBe(ViewportTier.Desktop);

        await cut.Instance.OnViewportTierChangedAsync((int)ViewportTier.Phone);
        cut.WaitForAssertion(() => state.Value.CurrentViewport.ShouldBe(ViewportTier.Phone));
    }

    [Fact]
    public async Task DuplicateTierDoesNotRenotifyState() {
        // F9 — renamed from "DedupesWhenComposedTierUnchanged". This test asserts the downstream
        // invariant (same-tier dispatch produces no StateChanged via Fluxor's value-equality
        // short-circuit), NOT the dedup-at-the-JS-boundary contract in D6. The JS-side dedup
        // requires a separate JS unit test (tracked as a follow-up — no Vitest/Jest framework
        // is currently configured for the .js modules).
        BunitJSModuleInterop module = JSInterop.SetupModule(ModulePath);
        _ = module.SetupModule("subscribe", _ => true);
        _ = module.SetupVoid("unsubscribe", _ => true).SetVoidResult();

        IRenderedComponent<FcLayoutBreakpointWatcher> cut = Render<FcLayoutBreakpointWatcher>();
        IState<FrontComposerNavigationState> state = Services.GetRequiredService<IState<FrontComposerNavigationState>>();

        int changeCount = 0;
        state.StateChanged += (_, _) => Interlocked.Increment(ref changeCount);

        await cut.Instance.OnViewportTierChangedAsync((int)ViewportTier.CompactDesktop);
        int afterFirst = Volatile.Read(ref changeCount);
        await cut.Instance.OnViewportTierChangedAsync((int)ViewportTier.CompactDesktop);
        int afterSecond = Volatile.Read(ref changeCount);

        afterSecond.ShouldBe(afterFirst,
            "Dispatching the same tier twice must not re-notify subscribers (Fluxor value-equality short-circuit).");
    }

    [Fact]
    public async Task DispatchesCorrectTierOnDoubleBoundarySkip() {
        // Story 3-2 party-mode finding (Dr. Quinn) — fast resize from Desktop (>1366) to Tablet
        // (<1024) produces a single OnViewportTierChangedAsync(1) call (composed int ladder
        // collapses both crossings). No intermediate CompactDesktop action should fire.
        BunitJSModuleInterop module = JSInterop.SetupModule(ModulePath);
        _ = module.SetupModule("subscribe", _ => true);
        _ = module.SetupVoid("unsubscribe", _ => true).SetVoidResult();

        IRenderedComponent<FcLayoutBreakpointWatcher> cut = Render<FcLayoutBreakpointWatcher>();
        IState<FrontComposerNavigationState> state = Services.GetRequiredService<IState<FrontComposerNavigationState>>();

        // Start at Desktop (feature default), then jump directly to Tablet.
        state.Value.CurrentViewport.ShouldBe(ViewportTier.Desktop);
        await cut.Instance.OnViewportTierChangedAsync((int)ViewportTier.Tablet);

        cut.WaitForAssertion(() => state.Value.CurrentViewport.ShouldBe(ViewportTier.Tablet,
                "Skip-tier jump must land on the reported tier, not the intermediate CompactDesktop."));
    }

    [Fact]
    public async Task InvalidTierIsIgnored() {
        BunitJSModuleInterop module = JSInterop.SetupModule(ModulePath);
        _ = module.SetupModule("subscribe", _ => true);
        _ = module.SetupVoid("unsubscribe", _ => true).SetVoidResult();

        IRenderedComponent<FcLayoutBreakpointWatcher> cut = Render<FcLayoutBreakpointWatcher>();
        IState<FrontComposerNavigationState> state = Services.GetRequiredService<IState<FrontComposerNavigationState>>();

        await cut.Instance.OnViewportTierChangedAsync(999);

        state.Value.CurrentViewport.ShouldBe(ViewportTier.Desktop,
            "Unknown breakpoint tiers must be ignored so the feature-default Desktop state remains intact.");
    }

    [Fact]
    public async Task DisposesCleanly() {
        BunitJSModuleInterop module = JSInterop.SetupModule(ModulePath);
        _ = module.SetupModule("subscribe", _ => true);
        _ = module.SetupVoid("unsubscribe", _ => true).SetVoidResult();

        IRenderedComponent<FcLayoutBreakpointWatcher> cut = Render<FcLayoutBreakpointWatcher>();
        cut.WaitForAssertion(() => JSInterop.Invocations["import"].ShouldNotBeEmpty());

        await cut.Instance.DisposeAsync();

        // F8 — scope the invocation check to THIS module. LayoutComponentTestBase mocks
        // fc-beforeunload.js and fc-prefers-color-scheme.js too (both with their own `unsubscribe`
        // identifier), so a global scan was a false-positive surface. The module's own Invocations
        // list is the authoritative source for per-module call history in bUnit.
        module.Invocations
            .Any(inv => inv.Identifier.Equals("unsubscribe", StringComparison.Ordinal))
            .ShouldBeTrue("DisposeAsync MUST invoke unsubscribe on fc-layout-breakpoints.js (D5 lifecycle)");
    }

    [Fact]
    public async Task InvalidTiersUpToLimitLogWarningsWithoutDispatching()
    {
        BunitJSModuleInterop module = JSInterop.SetupModule(ModulePath);
        _ = module.SetupModule("subscribe", _ => true);
        _ = module.SetupVoid("unsubscribe", _ => true).SetVoidResult();

        IRenderedComponent<FcLayoutBreakpointWatcher> cut = Render<FcLayoutBreakpointWatcher>();
        IState<FrontComposerNavigationState> state = Services.GetRequiredService<IState<FrontComposerNavigationState>>();
        int stateChanges = 0;
        state.StateChanged += (_, _) => Interlocked.Increment(ref stateChanges);

        int[] invalidTiers = [-1, 4, 99, 256, int.MaxValue];
        invalidTiers.Length.ShouldBe(FcLayoutBreakpointWatcher.MaxInvalidTierWarnings);

        foreach (int invalidTier in invalidTiers)
        {
            await cut.Instance.OnViewportTierChangedAsync(invalidTier);
        }

        state.Value.CurrentViewport.ShouldBe(ViewportTier.Desktop);
        Volatile.Read(ref stateChanges).ShouldBe(0);
        List<CapturedLogEntry> unknownTierWarnings = [.. _logger.Entries
            .Where(static entry => entry.Level == LogLevel.Warning
                && string.Equals(entry.EventId.Name, "LayoutUnknownViewportTier", StringComparison.Ordinal))];
        unknownTierWarnings.Count.ShouldBe(FcLayoutBreakpointWatcher.MaxInvalidTierWarnings);
    }

    [Fact]
    public async Task InvalidTiersBeyondLimitAreSuppressedWithoutDispatching()
    {
        BunitJSModuleInterop module = JSInterop.SetupModule(ModulePath);
        _ = module.SetupModule("subscribe", _ => true);
        _ = module.SetupVoid("unsubscribe", _ => true).SetVoidResult();

        IRenderedComponent<FcLayoutBreakpointWatcher> cut = Render<FcLayoutBreakpointWatcher>();
        IState<FrontComposerNavigationState> state = Services.GetRequiredService<IState<FrontComposerNavigationState>>();
        int stateChanges = 0;
        state.StateChanged += (_, _) => Interlocked.Increment(ref stateChanges);

        int[] invalidBurst =
        [
            -100, -1, 4, 42, 255,
            256, 999, 999, 999, int.MinValue,
            int.MaxValue, -5, 10, 11, 12,
            13, 14, 15, 16, 17,
        ];

        foreach (int invalidTier in invalidBurst)
        {
            await cut.Instance.OnViewportTierChangedAsync(invalidTier);
        }

        state.Value.CurrentViewport.ShouldBe(ViewportTier.Desktop);
        Volatile.Read(ref stateChanges).ShouldBe(0);
        int warningCount = _logger.Entries.Count(static entry => entry.Level == LogLevel.Warning
            && string.Equals(entry.EventId.Name, "LayoutUnknownViewportTier", StringComparison.Ordinal));
        warningCount.ShouldBe(FcLayoutBreakpointWatcher.MaxInvalidTierWarnings);
    }

    [Fact]
    public async Task ValidTierStillDispatchesAfterInvalidTierBreakerTrips()
    {
        BunitJSModuleInterop module = JSInterop.SetupModule(ModulePath);
        _ = module.SetupModule("subscribe", _ => true);
        _ = module.SetupVoid("unsubscribe", _ => true).SetVoidResult();

        IRenderedComponent<FcLayoutBreakpointWatcher> cut = Render<FcLayoutBreakpointWatcher>();
        IState<FrontComposerNavigationState> state = Services.GetRequiredService<IState<FrontComposerNavigationState>>();

        for (int i = 0; i < FcLayoutBreakpointWatcher.MaxInvalidTierWarnings + 5; i++)
        {
            await cut.Instance.OnViewportTierChangedAsync(100 + i);
        }

        state.Value.CurrentViewport.ShouldBe(ViewportTier.Desktop);

        await cut.Instance.OnViewportTierChangedAsync((int)ViewportTier.Tablet);
        cut.WaitForAssertion(() => state.Value.CurrentViewport.ShouldBe(ViewportTier.Tablet));

        await cut.Instance.OnViewportTierChangedAsync((int)ViewportTier.Phone);
        cut.WaitForAssertion(() => state.Value.CurrentViewport.ShouldBe(ViewportTier.Phone));

        // Subsequent invalid tiers after valid transitions must remain suppressed (no bypass by alternating valid/invalid).
        await cut.Instance.OnViewportTierChangedAsync(-1);
        await cut.Instance.OnViewportTierChangedAsync(999);

        state.Value.CurrentViewport.ShouldBe(ViewportTier.Phone);
        int warningCount = _logger.Entries.Count(static entry => entry.Level == LogLevel.Warning
            && string.Equals(entry.EventId.Name, "LayoutUnknownViewportTier", StringComparison.Ordinal));
        warningCount.ShouldBe(FcLayoutBreakpointWatcher.MaxInvalidTierWarnings);
    }

    [Fact]
    public async Task DisposedWatcherIgnoresSubsequentTierCallbacks()
    {
        BunitJSModuleInterop module = JSInterop.SetupModule(ModulePath);
        _ = module.SetupModule("subscribe", _ => true);
        _ = module.SetupVoid("unsubscribe", _ => true).SetVoidResult();

        IRenderedComponent<FcLayoutBreakpointWatcher> cut = Render<FcLayoutBreakpointWatcher>();
        IState<FrontComposerNavigationState> state = Services.GetRequiredService<IState<FrontComposerNavigationState>>();

        await cut.Instance.DisposeAsync();
        await cut.Instance.OnViewportTierChangedAsync((int)ViewportTier.Phone);
        await cut.Instance.OnViewportTierChangedAsync(999);

        state.Value.CurrentViewport.ShouldBe(ViewportTier.Desktop);
        _logger.Entries.ShouldBeEmpty();
    }

    [Fact]
    public async Task SeparateWatcherInstancesTrackInvalidTierBudgetIndependently()
    {
        BunitJSModuleInterop module = JSInterop.SetupModule(ModulePath);
        _ = module.SetupModule("subscribe", _ => true);
        _ = module.SetupVoid("unsubscribe", _ => true).SetVoidResult();

        IRenderedComponent<FcLayoutBreakpointWatcher> firstCut = Render<FcLayoutBreakpointWatcher>();
        IRenderedComponent<FcLayoutBreakpointWatcher> secondCut = Render<FcLayoutBreakpointWatcher>();

        for (int i = 0; i < FcLayoutBreakpointWatcher.MaxInvalidTierWarnings + 3; i++)
        {
            await firstCut.Instance.OnViewportTierChangedAsync(200 + i);
        }

        await secondCut.Instance.OnViewportTierChangedAsync(-1);

        int warningCount = _logger.Entries.Count(static entry => entry.Level == LogLevel.Warning
            && string.Equals(entry.EventId.Name, "LayoutUnknownViewportTier", StringComparison.Ordinal));
        warningCount.ShouldBe(FcLayoutBreakpointWatcher.MaxInvalidTierWarnings + 1);
    }
}
