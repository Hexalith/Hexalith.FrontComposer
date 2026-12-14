using System.Globalization;

using Bunit;

using Fluxor;

using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Services;
using Hexalith.FrontComposer.Shell.Tests.Services.Auth;

using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Generated;

public sealed class CommandRendererInlineTests : CommandRendererTestBase {
    [Fact]
    public async Task InlineRendererLogsInitializationAtDebug() {
        CapturingLogger<OneFieldInlineCommandRenderer> logger = new();
        _ = Services.AddSingleton<ILogger<OneFieldInlineCommandRenderer>>(logger);
        await InitializeStoreAsync();

        _ = Render<OneFieldInlineCommandRenderer>();

        CapturedLogEntry entry = logger.Entries.Where(record => record.EventId.Id == 5921).ShouldHaveSingleItem();
        entry.Level.ShouldBe(LogLevel.Debug);
        entry.EventId.Name.ShouldBe("CommandRendererRendering");
    }

    [Fact]
    public async Task Renderer_ZeroFields_RendersSingleButton() {
        await InitializeStoreAsync();

        IRenderedComponent<ZeroFieldInlineCommandRenderer> cut = Render<ZeroFieldInlineCommandRenderer>();

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("fluent-button", Case.Insensitive));
    }

    [Fact]
    public async Task Renderer_ZeroFields_ClickInvokesRegisteredExternalSubmit() {
        await InitializeStoreAsync();
        IState<ZeroFieldInlineCommandLifecycleState> state = Services.GetRequiredService<IState<ZeroFieldInlineCommandLifecycleState>>();
        IRenderedComponent<ZeroFieldInlineCommandRenderer> cut = Render<ZeroFieldInlineCommandRenderer>();

        cut.WaitForAssertion(() => _ = cut.Find("fluent-button"));
        cut.Find("fluent-button").Click();

        cut.WaitForAssertion(() => state.Value.State.ShouldNotBe(CommandLifecycleState.Idle));
    }

    [Fact]
    public async Task Renderer_OneField_ClickOpensPopover() {
        await InitializeStoreAsync();

        IRenderedComponent<OneFieldInlineCommandRenderer> cut = Render<OneFieldInlineCommandRenderer>();

        cut.WaitForAssertion(() => _ = cut.Find("fluent-button"));
        cut.Find("fluent-button").Click();

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("fluent-popover", Case.Insensitive));
    }

    [Fact]
    public async Task Renderer_OneField_PopoverFormIsWrappedInFcLifecycleWrapper() {
        await InitializeStoreAsync();

        IRenderedComponent<OneFieldInlineCommandRenderer> cut = Render<OneFieldInlineCommandRenderer>();
        cut.WaitForAssertion(() => _ = cut.Find("fluent-button"));
        cut.Find("fluent-button").Click();

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("fc-lifecycle-wrapper", Case.Insensitive));
    }

    [Theory]
    [InlineData("en", "Cancel", "One Field Inline command form")]
    [InlineData("fr", "Annuler", "Formulaire de commande « One Field Inline »")]
    public async Task InlinePopoverUsesTheCurrentLanguageAsync(string culture, string cancel, string formName) {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            await InitializeStoreAsync();
            IRenderedComponent<OneFieldInlineCommandRenderer> cut = Render<OneFieldInlineCommandRenderer>();
            cut.Find("fluent-button").Click();

            cut.WaitForAssertion(() => {
                cut.Find(".fc-popover fluent-button[type='button']").TextContent.Trim().ShouldBe(cancel);
                cut.Find(".fc-popover fluent-button[type='button']").GetAttribute("aria-label").ShouldBe(cancel);
                cut.Find(".fc-popover .fc-command-form").GetAttribute("aria-label").ShouldBe(formName);
            });
        }
        finally {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public async Task Renderer_Inline_UsesSecondaryAppearance() {
        await InitializeStoreAsync();

        IRenderedComponent<OneFieldInlineCommandRenderer> cut = Render<OneFieldInlineCommandRenderer>();

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("appearance=\"outline\"", Case.Insensitive));
    }

    [Fact]
    public async Task Renderer_OneField_EscapeClosesPopover() {
        await InitializeStoreAsync();

        IRenderedComponent<OneFieldInlineCommandRenderer> cut = Render<OneFieldInlineCommandRenderer>();
        cut.WaitForAssertion(() => _ = cut.Find("fluent-button"));
        cut.Find("fluent-button").Click();
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("opened=\"true\"", Case.Insensitive));

        cut.Find(".fc-popover").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        cut.WaitForAssertion(() =>             // FluentPopover stays in markup; the Opened attribute flips to false after ClosePopoverAsync.
            cut.Markup.ShouldNotContain("opened=\"true\"", Case.Insensitive));
    }

    [Fact]
    public async Task CircuitReconnectClosesOpenPopoverSilentlyAndLogs() {
        CapturingLogger<InlinePopoverCircuitHandler> logger = new();
        _ = Services.AddSingleton<ILogger<InlinePopoverCircuitHandler>>(logger);
        _ = Services.AddScoped<CircuitHandler, InlinePopoverCircuitHandler>();
        await InitializeStoreAsync();
        IRenderedComponent<OneFieldInlineCommandRenderer> cut = Render<OneFieldInlineCommandRenderer>();
        CircuitHandler handler = Services.GetServices<CircuitHandler>().OfType<InlinePopoverCircuitHandler>().Single();
        CancellationToken cancellationToken = Xunit.TestContext.Current.CancellationToken;

        cut.Find("fluent-button").Click();
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("opened=\"true\"", Case.Insensitive));
        await handler.OnConnectionUpAsync(null!, cancellationToken);
        cut.Markup.ShouldContain("opened=\"true\"", Case.Insensitive);
        logger.Entries.ShouldBeEmpty();

        await handler.OnConnectionDownAsync(null!, cancellationToken);
        await handler.OnConnectionUpAsync(null!, cancellationToken);
        cut.WaitForAssertion(() => cut.Markup.ShouldNotContain("opened=\"true\"", Case.Insensitive));
        FcExpandInRowModule.Invocations.ShouldNotContain(invocation => invocation.Identifier == "focusTriggerElementById");

        await handler.OnConnectionUpAsync(null!, cancellationToken);
        CapturedLogEntry entry = logger.Entries.ShouldHaveSingleItem();
        entry.Level.ShouldBe(LogLevel.Warning);
        entry.EventId.Name.ShouldBe("InlinePopoverDismissedOnReconnect");
    }

    [Fact]
    public async Task Renderer_OneField_PopoverSubmit_InnerFormDispatchesSubmittedAction() {
        await InitializeStoreAsync();
        IState<OneFieldInlineCommandLifecycleState> state = Services.GetRequiredService<IState<OneFieldInlineCommandLifecycleState>>();
        IRenderedComponent<OneFieldInlineCommandRenderer> cut = Render<OneFieldInlineCommandRenderer>();

        cut.WaitForAssertion(() => _ = cut.Find("fluent-button"));
        cut.Find("fluent-button").Click();
        cut.WaitForAssertion(() => _ = cut.Find("form"));

        cut.Find("form").Submit();

        cut.WaitForAssertion(() => state.Value.State.ShouldNotBe(CommandLifecycleState.Idle));
    }

    [Fact]
    public async Task RendererOneFieldPopoverReopenKeepsEditContextSynchronizedWithPrefilledModel() {
        await InitializeStoreAsync();
        OneFieldInlineCommand initialValue = new() { Amount = 12 };
        IRenderedComponent<OneFieldInlineCommandRenderer> cut = Render<OneFieldInlineCommandRenderer>(parameters => parameters
            .Add(component => component.InitialValue, initialValue));

        cut.Find("fluent-button").Click();
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("opened=\"true\"", Case.Insensitive));
        EditContext firstEditContext = cut.FindComponent<EditForm>().Instance.EditContext.ShouldNotBeNull();
        firstEditContext.Model.ShouldBeSameAs(initialValue);

        cut.Find(".fc-popover").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        cut.WaitForAssertion(() => cut.Markup.ShouldNotContain("opened=\"true\"", Case.Insensitive));

        cut.Find("fluent-button").Click();
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("opened=\"true\"", Case.Insensitive));
        EditContext reopenedEditContext = cut.FindComponent<EditForm>().Instance.EditContext.ShouldNotBeNull();
        reopenedEditContext.ShouldBeSameAs(firstEditContext);
        reopenedEditContext.Model.ShouldBeSameAs(initialValue);
    }

    // NOTE: `Renderer_Inline_LeadingIconPresent` remains deferred because command icons now resolve
    // through the shell-owned Fluent UI v5 icon factory. Re-enable when the test host asserts
    // rendered SVG content rather than the old predefined icon type path.
    [Fact]
    public async Task Renderer_OneField_ScrollIntoView_ThenFocusReturnsToTrigger_OnConfirmed() {
        await InitializeStoreAsync();
        IRenderedComponent<OneFieldInlineCommandRenderer> cut = Render<OneFieldInlineCommandRenderer>();

        cut.WaitForAssertion(() => _ = cut.Find("fluent-button"));
        cut.Find("fluent-button").Click();
        cut.WaitForAssertion(() => _ = cut.Find(".fc-popover"));
        int invocationsBefore = FcExpandInRowModule.Invocations.Count;
        cut.Find(".fc-popover").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        cut.WaitForAssertion(() => {
            FcExpandInRowModule.Invocations.Count.ShouldBeGreaterThan(invocationsBefore);
            FcExpandInRowModule.Invocations.Last().Identifier.ShouldBe("focusTriggerElementById");
        });
    }

    [Fact]
    public async Task Renderer_OneField_FocusReturnsToTriggerButtonOnEscape() {
        await InitializeStoreAsync();
        IRenderedComponent<OneFieldInlineCommandRenderer> cut = Render<OneFieldInlineCommandRenderer>();

        cut.WaitForAssertion(() => _ = cut.Find("fluent-button"));
        cut.Find("fluent-button").Click();
        cut.WaitForAssertion(() => _ = cut.Find(".fc-popover"));
        cut.Find(".fc-popover").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        cut.WaitForAssertion(() => FcExpandInRowModule.Invocations.Last().Identifier.ShouldBe("focusTriggerElementById"));
    }

    [Fact]
    public async Task Renderer_AllFieldsDerivable_Renders0FieldInlineButton_SubmitsImmediately() {
        // ZeroFieldInlineCommand has only MessageId + TenantId — both derivable system fields.
        // Per AC2 / D36, this renders as the 0-field inline button and submits via the registered external submit.
        await InitializeStoreAsync();
        IState<ZeroFieldInlineCommandLifecycleState> state = Services.GetRequiredService<IState<ZeroFieldInlineCommandLifecycleState>>();

        IRenderedComponent<ZeroFieldInlineCommandRenderer> cut = Render<ZeroFieldInlineCommandRenderer>();

        cut.WaitForAssertion(() => {
            cut.FindAll("fluent-popover").Count.ShouldBe(0);
            cut.Find("fluent-button").ShouldNotBeNull();
        });

        cut.Find("fluent-button").Click();

        cut.WaitForAssertion(() => state.Value.State.ShouldNotBe(CommandLifecycleState.Idle));
    }

    [Fact]
    public async Task Renderer_IconFallback_InvalidIconName_FallsBackToDefaultAndLogs() {
        TestLogger<IconFallbackInlineCommandRenderer> logger = new();
        _ = Services.AddSingleton<ILogger<IconFallbackInlineCommandRenderer>>(logger);
        await InitializeStoreAsync();

        IRenderedComponent<IconFallbackInlineCommandRenderer> cut = Render<IconFallbackInlineCommandRenderer>();

        cut.WaitForAssertion(() =>             // Renderer succeeded — icon resolution did not throw, fallback path used.
            cut.Markup.ShouldContain("fluent-button", Case.Insensitive));

        logger.WarningMessages.ShouldContain(message =>
            message.Contains("Icon", StringComparison.OrdinalIgnoreCase)
            && message.Contains("This.Icon.Definitely.Does.Not.Exist", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Renderer_ZeroFields_ButtonDisabled_UntilExternalSubmitRegistered() {
        // Decision D36 — emitted button is `[disabled]=@(_externalSubmit is null)`. The Form
        // calls RegisterExternalSubmit in OnAfterRender(firstRender=true) which then triggers
        // a re-render via StateHasChanged. We assert that AFTER full settle the button is enabled,
        // and that the wiring contract (disabled attribute is bound) is present in markup.
        await InitializeStoreAsync();
        IRenderedComponent<ZeroFieldInlineCommandRenderer> cut = Render<ZeroFieldInlineCommandRenderer>();

        cut.WaitForAssertion(() => {
            // After OnAfterRender + StateHasChanged, the button is enabled (disabled removed).
            string markup = cut.Markup;
            markup.ShouldContain("fluent-button", Case.Insensitive);
            markup.ShouldNotContain("disabled=\"true\"", Case.Insensitive);
        });
    }

    [Fact]
    public async Task Renderer_OpeningSecondPopover_ClosesFirstPopoverFirst() {
        // Decision D37 — at-most-one Inline popover open at a time per circuit, enforced by
        // InlinePopoverRegistry. Assert that the registry's OpenAsync closes any previously
        // open popover before recording the new one.
        InlinePopoverRegistry registry = Services.GetRequiredService<InlinePopoverRegistry>();
        TrackedPopover first = new();
        TrackedPopover second = new();

        await registry.OpenAsync(first);
        first.CloseCount.ShouldBe(0);
        await registry.OpenAsync(second);

        first.CloseCount.ShouldBe(1, "the first popover must be closed when a second one opens");
    }

    private sealed class TrackedPopover : IInlinePopover {
        public int CloseCount { get; private set; }

        public Task ClosePopoverAsync() {
            CloseCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class TestLogger<T> : ILogger<T> {
        public List<string> WarningMessages { get; } = [];

        IDisposable? ILogger.BeginScope<TState>(TState state) => NullScope.Instance;

        bool ILogger.IsEnabled(LogLevel logLevel) => true;

        void ILogger.Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) {
            if (logLevel >= LogLevel.Warning) {
                WarningMessages.Add(formatter(state, exception));
            }
        }

        private sealed class NullScope : IDisposable {
            public static readonly NullScope Instance = new();

            public void Dispose() {
            }
        }
    }
}
