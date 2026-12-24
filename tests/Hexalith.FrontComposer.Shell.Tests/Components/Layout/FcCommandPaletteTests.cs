// Story 3-4 Task 10.7 / 10.7b (D11 / D15 / D17 — AC2 / AC5).
#pragma warning disable CA2007
using Bunit;
using System.Reflection;
using System.Collections.Concurrent;

using Fluxor;

using Hexalith.FrontComposer.Shell.Components.Layout;
using Hexalith.FrontComposer.Shell.Services;
using Hexalith.FrontComposer.Shell.State.CommandPalette;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.JSInterop;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Components.Layout;

public sealed class FcCommandPaletteTests : LayoutComponentTestBase {
    public FcCommandPaletteTests() => System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo("en");

    [Theory]
    [InlineData(true, "none")]
    [InlineData(false, "none")]
    [InlineData(true, "query")]
    [InlineData(true, "selection")]
    public async Task DialogClosesOnlyAfterSuccessfulRenderedConfirmation(bool success, string laterInput)
    {
        EnsureStoreInitialized();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        NavigationManager navigation = Services.GetRequiredService<NavigationManager>();
        NavigationFailureNotifier failure = Services.GetRequiredService<NavigationFailureNotifier>();
        using IRenderedComponent<FcRouteFocus> focus = Render<FcRouteFocus>(parameters => parameters.Add(owner => owner.RouteKey, navigation.Uri));
        dispatcher.Dispatch(new PaletteOpenedAction("open"));
        dispatcher.Dispatch(new PaletteResultsComputedAction(string.Empty,
            [new PaletteResult(PaletteResultCategory.Recent, "Counter", "", "/counter", null, 1, false)]));
        IDialogInstance dialog = CreateRegisteredDialogInstance();
        IRenderedComponent<FcCommandPalette> cut = Render<FcCommandPalette>(parameters => parameters.Add(palette => palette.Dialog, dialog));
        await cut.InvokeAsync(() => cut.Find("[data-testid='fc-palette-option']").Click());
        dialog.Result.IsCompleted.ShouldBeFalse();
        if (laterInput == "query")
            await cut.InvokeAsync(() => cut.FindComponent<FluentTextInput>().Instance.ValueChanged.InvokeAsync("later query"));
        else if (laterInput == "selection")
            await cut.InvokeAsync(() => cut.Find("[data-testid='fc-palette-root']").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" }));
        dialog.Result.IsCompleted.ShouldBeFalse();
        if (success) failure.ConfirmRoute(navigation.Uri);
        else failure.ReportFailure();
        cut.WaitForAssertion(() => dialog.Result.IsCompleted.ShouldBe(success));
    }

    [Fact]
    public void RendersDialogBodyWithSearchAndResultRoot() {
        EnsureStoreInitialized();
        int invocationsBefore = KeyboardModule.Invocations.Count;
        IRenderedComponent<FcCommandPalette> cut = Render<FcCommandPalette>();

        cut.Markup.ShouldContain("data-testid=\"fc-palette-root\"");
        cut.Markup.ShouldContain("data-testid=\"fc-palette-search\"");
        cut.Markup.ShouldContain("Command palette");
        // Story 13.6 D3 — Fluent's dialog is the single named dialog; the palette root only
        // declares the label that fc-keyboard.js forwards to that host, and the search input
        // carries autofocus so Fluent focuses it while opening.
        AngleSharp.Dom.IElement root = cut.Find("[data-testid='fc-palette-root']");
        root.HasAttribute("role").ShouldBeFalse();
        root.HasAttribute("aria-label").ShouldBeFalse();
        root.GetAttribute("data-fc-dialog-label").ShouldBe("Command palette");
        cut.Find("[data-testid='fc-palette-search']").HasAttribute("autofocus").ShouldBeTrue();

        // Pass-5 P17 — previous Any-predicate had a closure-over-outer-collection bug
        // (`Count > invocationsBefore` evaluated identically for every item). Compare count
        // once, then search the invocation list independently.
        cut.WaitForAssertion(() => {
            KeyboardModule.Invocations.Count.ShouldBeGreaterThan(invocationsBefore);
            KeyboardModule.Invocations.Any(i => i.Identifier == "focusElement").ShouldBeTrue();
        });
    }

    /// <summary>A pending first render must not refocus a palette that has been disposed.</summary>
    [Fact]
    public async Task DisposalWhileInstallingFocusContainmentPreventsSearchFocusAsync()
    {
        HeldPaletteFocusModule focus = new();
        _ = Services.AddSingleton<IJSRuntime>(new PaletteFocusRuntime(JSInterop.JSRuntime, focus));

        Task firstRender;
        try
        {
            IRenderedComponent<AwaitableCommandPalette> cut = Render<AwaitableCommandPalette>();
            firstRender = cut.Instance.FirstRender;
            focus.ContainmentCalls.ShouldBe(1);
            KeyboardModule.VerifyInvoke("registerPaletteKeyFilter", 1);
            firstRender.IsCompleted.ShouldBeFalse();

            await DisposeComponentsAsync();
            // Disposing through the renderer must have run the palette teardown before release.
            KeyboardModule.VerifyInvoke("unregisterPaletteKeyFilter", 1);
            firstRender.IsCompleted.ShouldBeFalse();
        }
        finally
        {
            _ = focus.Containment.TrySetResult();
        }

        await firstRender.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        KeyboardModule.VerifyNotInvoke("focusElement");
    }

    /// <summary>Disposing while importing the keyboard module must dispose the late module and skip setup.</summary>
    [Fact]
    public async Task DisposalWhileImportingKeyboardModuleDisposesModuleAndSkipsSetupAsync()
    {
        TaskCompletionSource<IJSObjectReference> keyboardImport = new(TaskCreationOptions.RunContinuationsAsynchronously);
        HeldPaletteKeyboardModule keyboard = new();
        HeldPaletteFocusModule focus = new();
        HeldPaletteInteropRuntime runtime = new(
            JSInterop.JSRuntime,
            keyboardImport: keyboardImport.Task,
            focusImport: Task.FromResult<IJSObjectReference>(focus));
        _ = Services.AddSingleton<IJSRuntime>(runtime);

        Task firstRender;
        try
        {
            IRenderedComponent<AwaitableCommandPalette> cut = Render<AwaitableCommandPalette>();
            firstRender = cut.Instance.FirstRender;
            runtime.KeyboardImportCalls.ShouldBe(1);
            firstRender.IsCompleted.ShouldBeFalse();

            await DisposeComponentsAsync();
            firstRender.IsCompleted.ShouldBeFalse();
        }
        finally
        {
            _ = keyboardImport.TrySetResult(keyboard);
        }

        await firstRender.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        keyboard.DisposeCalls.ShouldBe(1);
        keyboard.RegisterCalls.ShouldBe(0);
        keyboard.FocusCalls.ShouldBe(0);
        focus.ContainmentCalls.ShouldBe(0);
        runtime.DirectFocusCalls.ShouldBe(0);
    }

    /// <summary>Disposing while registering the palette key filter must skip containment and entry focus.</summary>
    [Fact]
    public async Task DisposalWhileRegisteringPaletteKeyFilterSkipsContainmentAndFocusAsync()
    {
        HeldPaletteKeyboardModule keyboard = new(holdRegistration: true);
        HeldPaletteFocusModule focus = new();
        HeldPaletteInteropRuntime runtime = new(
            JSInterop.JSRuntime,
            keyboardImport: Task.FromResult<IJSObjectReference>(keyboard),
            focusImport: Task.FromResult<IJSObjectReference>(focus));
        _ = Services.AddSingleton<IJSRuntime>(runtime);

        Task firstRender;
        try
        {
            IRenderedComponent<AwaitableCommandPalette> cut = Render<AwaitableCommandPalette>();
            firstRender = cut.Instance.FirstRender;
            keyboard.RegisterCalls.ShouldBe(1);
            firstRender.IsCompleted.ShouldBeFalse();

            await DisposeComponentsAsync();
            keyboard.UnregisterCalls.ShouldBe(1);
            firstRender.IsCompleted.ShouldBeFalse();
        }
        finally
        {
            _ = keyboard.Registration.TrySetResult();
        }

        await firstRender.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        focus.ContainmentCalls.ShouldBe(0);
        keyboard.FocusCalls.ShouldBe(0);
        runtime.DirectFocusCalls.ShouldBe(0);
    }

    /// <summary>Disposing while importing the focus module must dispose it without invoking containment.</summary>
    [Fact]
    public async Task DisposalWhileImportingFocusModuleSkipsContainmentAndDisposesModuleAsync()
    {
        HeldPaletteKeyboardModule keyboard = new();
        TaskCompletionSource<IJSObjectReference> focusImport = new(TaskCreationOptions.RunContinuationsAsynchronously);
        HeldPaletteFocusModule focus = new();
        HeldPaletteInteropRuntime runtime = new(
            JSInterop.JSRuntime,
            keyboardImport: Task.FromResult<IJSObjectReference>(keyboard),
            focusImport: focusImport.Task);
        _ = Services.AddSingleton<IJSRuntime>(runtime);

        Task firstRender;
        try
        {
            IRenderedComponent<AwaitableCommandPalette> cut = Render<AwaitableCommandPalette>();
            firstRender = cut.Instance.FirstRender;
            runtime.FocusImportCalls.ShouldBe(1);
            keyboard.RegisterCalls.ShouldBe(1);
            firstRender.IsCompleted.ShouldBeFalse();

            await DisposeComponentsAsync();
            keyboard.UnregisterCalls.ShouldBe(1);
            firstRender.IsCompleted.ShouldBeFalse();
        }
        finally
        {
            _ = focusImport.TrySetResult(focus);
        }

        await firstRender.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        focus.ContainmentCalls.ShouldBe(0);
        focus.DisposeCalls.ShouldBeGreaterThanOrEqualTo(1);
        keyboard.FocusCalls.ShouldBe(0);
        runtime.DirectFocusCalls.ShouldBe(0);
    }

    /// <summary>Disposing during focusElement failure must not fall through to ElementReference.FocusAsync.</summary>
    [Fact]
    public async Task DisposalWhileFocusingSearchDoesNotFallBackToElementFocusAsync()
    {
        HeldPaletteKeyboardModule keyboard = new(holdFocus: true, throwOnFocus: true);
        HeldPaletteFocusModule focus = new();
        _ = focus.Containment.TrySetResult();
        HeldPaletteInteropRuntime runtime = new(
            JSInterop.JSRuntime,
            keyboardImport: Task.FromResult<IJSObjectReference>(keyboard),
            focusImport: Task.FromResult<IJSObjectReference>(focus));
        _ = Services.AddSingleton<IJSRuntime>(runtime);

        Task firstRender;
        try
        {
            IRenderedComponent<AwaitableCommandPalette> cut = Render<AwaitableCommandPalette>();
            firstRender = cut.Instance.FirstRender;
            keyboard.FocusCalls.ShouldBe(1);
            firstRender.IsCompleted.ShouldBeFalse();

            await DisposeComponentsAsync();
            firstRender.IsCompleted.ShouldBeFalse();
        }
        finally
        {
            _ = keyboard.Focus.TrySetResult();
        }

        await firstRender.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        runtime.DirectFocusCalls.ShouldBe(0);
    }

    [Fact]
    public void AriaLiveRegion_RendersStatusRoleAndPoliteAtomic() {
        EnsureStoreInitialized();
        IRenderedComponent<FcCommandPalette> cut = Render<FcCommandPalette>();

        // The aria-live region exists and is rendered with role="status" + aria-live="polite".
        cut.Markup.ShouldContain("role=\"status\"");
        cut.Markup.ShouldContain("aria-live=\"polite\"");
        cut.Markup.ShouldContain("aria-atomic=\"true\"");
    }

    [Theory]
    [InlineData("en", "Close the palette to use this shortcut.")]
    [InlineData("fr", "Fermez la palette pour utiliser ce raccourci.")]
    public async Task EnterOnInformationalShortcutAnnouncesWithoutNavigatingOrClosing(string culture, string expected)
    {
        System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(culture);
        EnsureStoreInitialized();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        IState<FrontComposerCommandPaletteState> state = Services.GetRequiredService<IState<FrontComposerCommandPaletteState>>();
        NavigationManager navigation = Services.GetRequiredService<NavigationManager>();
        string originalUri = navigation.Uri;
        dispatcher.Dispatch(new PaletteOpenedAction("open"));
        dispatcher.Dispatch(new PaletteResultsComputedAction(string.Empty,
            [new PaletteResult(PaletteResultCategory.Shortcut, "Ctrl+K", "", null, null, 1, false)]));
        IDialogInstance dialog = CreateRegisteredDialogInstance();
        IRenderedComponent<FcCommandPalette> cut = Render<FcCommandPalette>(parameters => parameters.Add(palette => palette.Dialog, dialog));
        cut.Find("[data-testid='fc-palette-live']").TextContent.ShouldBeEmpty();

        Task PressEnter() => cut.InvokeAsync(() =>
            cut.Find("[data-testid='fc-palette-root']").KeyDown(new KeyboardEventArgs { Key = "Enter" }));
        await PressEnter();
        cut.WaitForAssertion(() => cut.Find("[data-testid='fc-palette-live']").TextContent.ShouldBe(expected));

        ConcurrentQueue<string> announcements = new();
        cut.OnMarkupUpdated += (_, _) => announcements.Enqueue(cut.Find("[data-testid='fc-palette-live']").TextContent);
        await PressEnter();
        cut.WaitForAssertion(() => {
            announcements.ShouldContain(string.Empty);
            cut.Find("[data-testid='fc-palette-live']").TextContent.ShouldBe(expected);
            state.Value.InformationalShortcutVersion.ShouldBe(2);
        });

        state.Value.IsOpen.ShouldBeTrue();
        navigation.Uri.ShouldBe(originalUri);
        dialog.Result.IsCompleted.ShouldBeFalse();
    }

    [Fact]
    public void SearchInput_WiresResultsAccessibilityAttributes() {
        // Pass-5 P1 — `aria-expanded` is now dynamic: reflects listbox-popup visibility per the
        // WAI-ARIA combobox pattern (true when Results populated, false when empty).
        EnsureStoreInitialized();
        IRenderedComponent<FcCommandPalette> cut = Render<FcCommandPalette>();

        cut.Markup.ShouldContain("data-fc-palette-controls=\"fc-palette-results\"");
        cut.Markup.ShouldContain("data-fc-palette-expanded=\"false\"");
        cut.FindComponent<FluentTextInput>().Instance.AriaLabel.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task DeniedActivation_KeepsDialogQueryEditableAndReusesExistingDenialHeading() {
        EnsureStoreInitialized();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new PaletteOpenedAction("open"));
        IDialogInstance dialog = CreateRegisteredDialogInstance();
        IRenderedComponent<FcCommandPalette> cut = Render<FcCommandPalette>(parameters => parameters.Add(palette => palette.Dialog, dialog));

        dispatcher.Dispatch(new PaletteActivationDeniedAction(PaletteActivationDenialKind.Permission));
        cut.WaitForAssertion(() => {
            cut.Find("[data-testid='fc-palette-denied-heading']").TextContent.ShouldBe("Permission required");
            cut.Find("[data-testid='fc-palette-search']").ShouldNotBeNull();
            FocusModule.Invocations.Count(call => call.Identifier == "focusOverlayEntry" && Equals(call.Arguments[0], "fc-palette-denied-heading")).ShouldBe(1);
        });

        await cut.InvokeAsync(() => cut.FindComponent<FluentTextInput>().Instance.ValueChanged.InvokeAsync("retry"));
        IState<FrontComposerCommandPaletteState> state = Services.GetRequiredService<IState<FrontComposerCommandPaletteState>>();
        state.Value.IsOpen.ShouldBeTrue();
        state.Value.Query.ShouldBe("retry");
        state.Value.ActivationDenial.ShouldBeNull();
        dialog.Result.IsCompleted.ShouldBeFalse();
    }

    [Fact]
    public async Task FailedRenderedActivationKeepsTheOpenEditableQueryAndItsEntryFocus()
    {
        FakeTimeProvider time = new();
        Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(time));
        EnsureStoreInitialized();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        IState<FrontComposerCommandPaletteState> state = Services.GetRequiredService<IState<FrontComposerCommandPaletteState>>();
        dispatcher.Dispatch(new PaletteOpenedAction("open"));
        IRenderedComponent<FcCommandPalette> cut = Render<FcCommandPalette>();
        await cut.InvokeAsync(() => cut.FindComponent<FluentTextInput>().Instance.ValueChanged.InvokeAsync("missing"));
        // Freeze the 150 ms query debounce and the 250 ms empty-result live region. Otherwise the
        // scorer can replace this injected match with an empty set and overwrite AM-23.
        dispatcher.Dispatch(new PaletteResultsComputedAction(
            "missing", [new PaletteResult(PaletteResultCategory.Recent, "Missing", "", "/missing/page", null, 1, false)]));
        cut.WaitForElement("[data-testid='fc-palette-option']");

        int entryFocusBeforeActivation = KeyboardModule.Invocations.Count(invocation => invocation.Identifier == "focusElement");
        entryFocusBeforeActivation.ShouldBeGreaterThan(0);
        await cut.InvokeAsync(() => cut.Find("[data-testid='fc-palette-option']").Click());
        Services.GetRequiredService<NavigationFailureNotifier>().ReportFailure();

        cut.WaitForAssertion(() =>
        {
            state.Value.IsOpen.ShouldBeTrue();
            state.Value.Query.ShouldBe("missing");
            cut.Find("[data-testid='fc-palette-search']").GetAttribute("value").ShouldBe("missing");
            // The modal makes the shell status inert, so AM-23 speaks through the palette-owned region.
            cut.Find("[data-testid='fc-palette-live']").TextContent.ShouldContain("Could not open");
        });
        // Failure leaves the search entry focused: nothing moves focus after activation.
        KeyboardModule.Invocations.Count(invocation => invocation.Identifier == "focusElement").ShouldBe(entryFocusBeforeActivation);
        FocusModule.Invocations.Any(invocation => invocation.Identifier == "focusOverlayEntry").ShouldBeFalse();
        FocusModule.Invocations.Any(invocation => invocation.Identifier == "restoreOverlayOrigin").ShouldBeFalse();
    }

    [Fact]
    public void SearchInput_AriaExpandedTrue_WhenResultsPopulated() {
        // Pass-5 P1 companion — verifies the true branch of the dynamic aria-expanded.
        EnsureStoreInitialized();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new PaletteOpenedAction("open-1"));
        dispatcher.Dispatch(new PaletteResultsComputedAction(
            string.Empty,
            [new PaletteResult(
                PaletteResultCategory.Projection,
                "Counter",
                "Counter",
                "/counter/counter-view",
                null,
                100,
                false,
                typeof(CounterProjectionStub))]));

        IRenderedComponent<FcCommandPalette> cut = Render<FcCommandPalette>();

        cut.Markup.ShouldContain("data-fc-palette-expanded=\"true\"");
    }

    [Fact]
    public void LiveRegion_DoesNotAnnouncePositiveResultCount() {
        EnsureStoreInitialized();
        IRenderedComponent<FcCommandPalette> cut = Render<FcCommandPalette>();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();

        dispatcher.Dispatch(new PaletteOpenedAction("open-1"));
        dispatcher.Dispatch(new PaletteResultsComputedAction(
            string.Empty,
            [new PaletteResult(
                PaletteResultCategory.Projection,
                "Counter",
                "Counter",
                "/counter/counter-view",
                null,
                100,
                false,
                typeof(CounterProjectionStub))]));

        cut.WaitForAssertion(() =>
            cut.Find("[data-testid='fc-palette-live']").TextContent.ShouldBe(string.Empty));
    }

    [Fact]
    public async Task ZeroResults_AnnouncesOnceAtTrailing250Milliseconds() {
        FakeTimeProvider time = new();
        TrackingTimeProvider trackingTime = new(time);
        Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(trackingTime));
        EnsureStoreInitialized();
        IRenderedComponent<FcCommandPalette> cut = Render<FcCommandPalette>();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();

        dispatcher.Dispatch(new PaletteOpenedAction("open-1"));
        async Task QueryAsync(string query) =>
            await cut.InvokeAsync(() => cut.FindComponent<FluentTextInput>().Instance.ValueChanged.InvokeAsync(query));
        string? Completion() => cut.Find("[data-testid='fc-palette-root']").GetAttribute("data-fc-search-completed");
        string Status() => cut.Find("[data-testid='fc-palette-live']").TextContent;

        await QueryAsync("zzx");
        dispatcher.Dispatch(new PaletteResultsComputedAction("zzz", []));
        Completion().ShouldBeNull();
        dispatcher.Dispatch(new PaletteResultsComputedAction("zzx", []));
        cut.WaitForAssertion(() => Completion().ShouldBe("1"));
        time.Advance(TimeSpan.FromMilliseconds(249));
        Status().ShouldBeEmpty();
        time.Advance(TimeSpan.FromMilliseconds(1));
        cut.WaitForAssertion(() => Status().ShouldBe("No commands or pages match."));

        await QueryAsync("ZZX ");
        Completion().ShouldBeNull();
        dispatcher.Dispatch(new PaletteResultsComputedAction("ZZX ", []));
        cut.WaitForAssertion(() => Completion().ShouldBe("2"));
        time.Advance(TimeSpan.FromMilliseconds(250));
        Status().ShouldBeEmpty();

        await QueryAsync("zzz");
        dispatcher.Dispatch(new PaletteResultsComputedAction("zzz", []));
        cut.WaitForAssertion(() => Completion().ShouldBe("3"));
        time.Advance(TimeSpan.FromMilliseconds(249));
        await QueryAsync("counter");
        dispatcher.Dispatch(new PaletteResultsComputedAction("counter",
            [new PaletteResult(PaletteResultCategory.Projection, "Counter", "Counter", "/counter", null, 100, false, typeof(CounterProjectionStub))]));
        cut.WaitForAssertion(() => Completion().ShouldBe("4"));
        time.Advance(TimeSpan.FromMilliseconds(2)); // Past the zero deadline, before the next search debounce.
        cut.Find(".fc-palette-option-label").TextContent.Trim().ShouldBe("Counter");
        Status().ShouldBeEmpty();

        await QueryAsync("still-empty");
        dispatcher.Dispatch(new PaletteResultsComputedAction("still-empty", []));
        cut.WaitForAssertion(() => Completion().ShouldBe("5"));
        time.Advance(TimeSpan.FromMilliseconds(249));
        trackingTime.ActiveTimers.ShouldBeGreaterThanOrEqualTo(1);
        int firedBeforeDispose = trackingTime.FiredCallbacks;
        int disposedBeforeTeardown = trackingTime.DisposedTimers;
        int rendersAfterDispose = 0;
        cut.OnMarkupUpdated += (_, _) => rendersAfterDispose++;
        await DisposeComponentsAsync();
        trackingTime.DisposedTimers.ShouldBeGreaterThan(disposedBeforeTeardown);
        time.Advance(TimeSpan.FromMilliseconds(1));
        time.Advance(TimeSpan.FromMilliseconds(500));
        trackingTime.FiredCallbacks.ShouldBe(firedBeforeDispose);
        rendersAfterDispose.ShouldBe(0);
        KeyboardModule.VerifyInvoke("unregisterPaletteKeyFilter", 1);
    }

    [Fact]
    public void ZeroResults_NewQuerySupersedesPendingStatusAndGetsItsOwnTrailingWindow() {
        FakeTimeProvider time = new();
        Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(time));
        EnsureStoreInitialized();
        IRenderedComponent<FcCommandPalette> cut = Render<FcCommandPalette>();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        string? Completion() => cut.Find("[data-testid='fc-palette-root']").GetAttribute("data-fc-search-completed");

        const string noMatches = "No commands or pages match.";
        string Status() => cut.Find("[data-testid='fc-palette-live']").TextContent;
        ConcurrentQueue<string> writes = new();
        string previous = string.Empty;
        cut.OnMarkupUpdated += (_, _) => {
            string current = Status();
            if (current != previous) {
                writes.Enqueue(current);
                previous = current;
            }
        };

        void CompleteQuery(string query, string revision) {
            dispatcher.Dispatch(new PaletteQueryChangedAction($"query-{revision}", query));
            cut.WaitForAssertion(() => {
                Completion().ShouldBeNull();
                Status().ShouldBeEmpty();
            });
            dispatcher.Dispatch(new PaletteResultsComputedAction(query, []));
            cut.WaitForAssertion(() => {
                Completion().ShouldBe(revision);
                Status().ShouldBeEmpty();
            });
        }

        dispatcher.Dispatch(new PaletteOpenedAction("open-1"));
        cut.WaitForAssertion(() => Completion().ShouldBe("0"));
        CompleteQuery("first", "1");
        time.Advance(TimeSpan.FromMilliseconds(100));

        CompleteQuery("second", "2");
        time.Advance(TimeSpan.FromMilliseconds(249));
        Status().ShouldBeEmpty();
        writes.ShouldBeEmpty();
        time.Advance(TimeSpan.FromMilliseconds(1));
        cut.WaitForAssertion(() => {
            Status().ShouldBe(noMatches);
            writes.ToArray().ShouldBe(new[] { noMatches });
        });

        CompleteQuery("third", "3");
        time.Advance(TimeSpan.FromMilliseconds(249));
        Status().ShouldBeEmpty();
        writes.ToArray().ShouldBe(new[] { noMatches, string.Empty });
        time.Advance(TimeSpan.FromMilliseconds(1));
        cut.WaitForAssertion(() => {
            Status().ShouldBe(noMatches);
            writes.ToArray().ShouldBe(new[] { noMatches, string.Empty, noMatches });
        });
    }

    [Fact]
    public async Task SamePageActivation_RestoresCapturedOriginOnDispose() {
        // Pass-5 P16 — record the focus-invocation baseline BEFORE the activation so the
        // assertion can prove the same-page Enter keypress specifically triggered the fallback
        // (not an unrelated earlier restoreOverlayOrigin invocation).
        EnsureStoreInitialized();
        NavigationManager navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/counter/counter-view");

        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new PaletteOpenedAction("open-1"));
        dispatcher.Dispatch(new PaletteResultsComputedAction(
            string.Empty,
            [new PaletteResult(
                PaletteResultCategory.Projection,
                "Counter",
                "Counter",
                "/counter/counter-view",
                null,
                100,
                false,
                typeof(CounterProjectionStub))]));

        IRenderedComponent<FcCommandPalette> cut = Render<FcCommandPalette>();
        int focusInvocationsBefore = FocusModule.Invocations.Count(i => i.Identifier == "restoreOverlayOrigin");

        await cut.InvokeAsync(() =>
            cut.Find("[data-testid='fc-palette-root']").KeyDown(new KeyboardEventArgs { Key = "Enter" }));
        await cut.Instance.DisposeAsync();

        FocusModule.Invocations.Count(i => i.Identifier == "restoreOverlayOrigin").ShouldBeGreaterThan(focusInvocationsBefore);
    }

    [Fact]
    public async Task SameGeneratedCommandPageActivation_RestoresCapturedOrigin() {
        EnsureStoreInitialized();
        NavigationManager navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/commands/Counter/ConfigureCounterCommand");

        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new PaletteOpenedAction("open-1"));
        dispatcher.Dispatch(new PaletteResultsComputedAction(
            string.Empty,
            [new PaletteResult(
                PaletteResultCategory.Command,
                "Configure Counter",
                "Counter",
                null,
                "Counter.Domain.ConfigureCounterCommand",
                100,
                false)]));

        IRenderedComponent<FcCommandPalette> cut = Render<FcCommandPalette>();
        int focusInvocationsBefore = FocusModule.Invocations.Count(i => i.Identifier == "restoreOverlayOrigin");

        await cut.InvokeAsync(() =>
            cut.Find("[data-testid='fc-palette-root']").KeyDown(new KeyboardEventArgs { Key = "Enter" }));
        await cut.Instance.DisposeAsync();

        FocusModule.Invocations.Count(i => i.Identifier == "restoreOverlayOrigin").ShouldBeGreaterThan(focusInvocationsBefore);
    }

    [Fact]
    public async Task DifferentPageActivation_DoesNotRestoreOrigin() {
        // Pass-5 P16 — complements SamePageActivation to prove the fallback is scoped to
        // same-page activations; a navigation to a different URL must NOT trigger restoreOverlayOrigin.
        EnsureStoreInitialized();
        NavigationManager navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/");

        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new PaletteOpenedAction("open-1"));
        dispatcher.Dispatch(new PaletteResultsComputedAction(
            string.Empty,
            [new PaletteResult(
                PaletteResultCategory.Projection,
                "Counter",
                "Counter",
                "/counter/counter-view",
                null,
                100,
                false,
                typeof(CounterProjectionStub))]));

        IRenderedComponent<FcCommandPalette> cut = Render<FcCommandPalette>();
        int focusInvocationsBefore = FocusModule.Invocations.Count(i => i.Identifier == "restoreOverlayOrigin");

        await cut.InvokeAsync(() =>
            cut.Find("[data-testid='fc-palette-root']").KeyDown(new KeyboardEventArgs { Key = "Enter" }));
        await cut.Instance.DisposeAsync();

        FocusModule.Invocations.Count(i => i.Identifier == "restoreOverlayOrigin").ShouldBe(focusInvocationsBefore);
        FocusModule.Invocations.Count(i => i.Identifier == "preserveRouteFocusAfterOverlay"
            && Equals(i.Arguments[0], "http://localhost/")).ShouldBe(1);
    }

    [Fact]
    public void SearchInput_RendersAsAriaCombobox() {
        // Native semantics belong on FluentTextInput's shadow input; bUnit pins the
        // localized label and synchronization registration. Browser tests prove the real owner.
        EnsureStoreInitialized();
        IRenderedComponent<FcCommandPalette> cut = Render<FcCommandPalette>();

        cut.Find("[data-testid='fc-palette-search']").HasAttribute("role").ShouldBeFalse();
        cut.FindComponent<FluentTextInput>().Instance.AriaLabel.ShouldBe("Search projections, commands, recent… (type ? for shortcuts)");
        KeyboardModule.Invocations.Any(i => i.Identifier == "registerPaletteKeyFilter").ShouldBeTrue();
        cut.FindComponent<Microsoft.FluentUI.AspNetCore.Components.FluentTextInput>()
            .Instance.Immediate.ShouldBeTrue("palette search must publish each typed query without waiting for blur");
    }

    [Fact]
    public async Task ArrowKeys_MoveSelection_AndTrackAriaActiveDescendant() {
        // Story 2.7 Task 1 (AC1) — DEFAULT-LANE proof that ArrowDown/ArrowUp in the RENDERED palette
        // advance selection and its native-synchronization state. The browser test proves the
        // actual focused input relationship. Previously this end-to-end path
        // (rendered keydown → reducer → activedescendant) was only exercised in the EXCLUDED
        // e2e-palette lane; the reducer clamp logic alone was the only default-lane coverage.
        EnsureStoreInitialized();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        dispatcher.Dispatch(new PaletteOpenedAction("open-1"));
        dispatcher.Dispatch(new PaletteResultsComputedAction(
            string.Empty,
            [
                new PaletteResult(
                    PaletteResultCategory.Projection, "Counter", "Counter", "/counter/counter-view", null, 120, false, typeof(CounterProjectionStub)),
                new PaletteResult(
                    PaletteResultCategory.Projection, "Orders", "Orders", "/orders/orders-view", null, 100, false, typeof(CounterProjectionStub)),
            ]));

        IRenderedComponent<FcCommandPalette> cut = Render<FcCommandPalette>();

        // Initial selection sits on flat index 0.
        cut.Markup.ShouldContain("data-fc-palette-active-descendant=\"fc-palette-result-0\"");
        KeyboardEventArgs[] editingArrows = [
            new() { Key = "ArrowDown", ShiftKey = true },
            new() { Key = "ArrowDown", CtrlKey = true },
            new() { Key = "ArrowDown", AltKey = true },
            new() { Key = "ArrowDown", MetaKey = true },
        ];
        IState<FrontComposerCommandPaletteState> state =
            Services.GetRequiredService<IState<FrontComposerCommandPaletteState>>();
        foreach (KeyboardEventArgs editingArrow in editingArrows) {
            await cut.InvokeAsync(() => cut.Find("[data-testid='fc-palette-root']").KeyDown(editingArrow));
            state.Value.SelectedIndex.ShouldBe(0);
        }

        await cut.InvokeAsync(() =>
            cut.Find("[data-testid='fc-palette-root']").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" }));
        cut.WaitForAssertion(() =>
            cut.Markup.ShouldContain("data-fc-palette-active-descendant=\"fc-palette-result-1\""));

        await cut.InvokeAsync(() =>
            cut.Find("[data-testid='fc-palette-root']").KeyDown(new KeyboardEventArgs { Key = "ArrowUp" }));
        cut.WaitForAssertion(() =>
            cut.Markup.ShouldContain("data-fc-palette-active-descendant=\"fc-palette-result-0\""));
    }

    [Fact]
    public async Task Escape_DispatchesPaletteClosed_ClosingThePalette() {
        // Story 2.7 Task 1 (AC1) — DEFAULT-LANE proof that Escape in the rendered palette dispatches
        // PaletteClosedAction (IsOpen → false). Previously only the excluded e2e-palette lane proved
        // the rendered Escape path.
        EnsureStoreInitialized();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        IState<FrontComposerCommandPaletteState> state =
            Services.GetRequiredService<IState<FrontComposerCommandPaletteState>>();
        dispatcher.Dispatch(new PaletteOpenedAction("open-1"));
        dispatcher.Dispatch(new PaletteResultsComputedAction(
            string.Empty,
            [new PaletteResult(
                PaletteResultCategory.Projection, "Counter", "Counter", "/counter/counter-view", null, 100, false, typeof(CounterProjectionStub))]));

        state.Value.IsOpen.ShouldBeTrue();

        IRenderedComponent<FcCommandPalette> cut = Render<FcCommandPalette>();
        await cut.InvokeAsync(() =>
            cut.Find("[data-testid='fc-palette-root']").KeyDown(new KeyboardEventArgs { Key = "Escape" }));

        cut.WaitForAssertion(() => state.Value.IsOpen.ShouldBeFalse());
    }

    [Fact]
    public async Task Enter_ActivatesSelectedProjection_NavigatingToItsRoute() {
        // Story 2.7 Task 1 (AC1) — DEFAULT-LANE proof that Enter in the RENDERED palette activates the
        // selected projection through the REAL effect (PaletteResultActivatedAction → NavigationManager
        // .NavigateTo(RouteUrl)). AC1 names Enter activation explicitly; the rendered keydown→dispatch→
        // navigate path was previously proven ONLY in the EXCLUDED e2e-palette lane (Arrow/Escape got
        // default-lane pins, Enter did not). Mirrors the Escape pin's rendered-keydown approach.
        EnsureStoreInitialized();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        NavigationManager navigation = Services.GetRequiredService<NavigationManager>();
        dispatcher.Dispatch(new PaletteOpenedAction("open-1"));
        dispatcher.Dispatch(new PaletteResultsComputedAction(
            string.Empty,
            [new PaletteResult(
                PaletteResultCategory.Projection, "Counter", "Counter", "/counter/counter-view", null, 100, false, typeof(CounterProjectionStub))]));

        IRenderedComponent<FcCommandPalette> cut = Render<FcCommandPalette>();
        await cut.InvokeAsync(() =>
            cut.Find("[data-testid='fc-palette-root']").KeyDown(new KeyboardEventArgs { Key = "Enter" }));

        cut.WaitForAssertion(() => navigation.Uri.ShouldEndWith("/counter/counter-view"));
    }

    [Fact]
    public async Task ResultClick_ActivatesProjectionThroughRenderedChildBoundary() {
        EnsureStoreInitialized();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();
        NavigationManager navigation = Services.GetRequiredService<NavigationManager>();
        dispatcher.Dispatch(new PaletteOpenedAction("open-1"));
        dispatcher.Dispatch(new PaletteResultsComputedAction(
            string.Empty,
            [new PaletteResult(
                PaletteResultCategory.Projection, "Counter", "Counter", "/counter/counter-view", null, 100, false, typeof(CounterProjectionStub))]));

        IRenderedComponent<FcCommandPalette> cut = Render<FcCommandPalette>();
        await cut.InvokeAsync(() => cut.Find("[data-testid='fc-palette-option']").Click());

        cut.WaitForAssertion(() => navigation.Uri.ShouldEndWith("/counter/counter-view"));
    }

    private sealed class CounterProjectionStub { }
    private IDialogInstance CreateRegisteredDialogInstance() {
        IDialogService dialogService = Services.GetRequiredService<IDialogService>();
        ConstructorInfo constructor = typeof(DialogInstance).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            [typeof(IDialogService), typeof(Type), typeof(DialogOptions)],
            modifiers: null) ?? throw new InvalidOperationException("Fluent UI DialogInstance constructor was not found.");

        var dialog = (IDialogInstance)constructor.Invoke(
            [dialogService, typeof(FcCommandPalette), new DialogOptions()]);

        FieldInfo itemsField = typeof(DialogService).BaseType?.GetField(
            "_list",
            BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Fluent UI dialog registry was not found.");

        var items =
            (ConcurrentDictionary<string, IDialogInstance>)itemsField.GetValue(dialogService)!;
        items.TryAdd(dialog.Id, dialog).ShouldBeTrue();
        return dialog;
    }
}
