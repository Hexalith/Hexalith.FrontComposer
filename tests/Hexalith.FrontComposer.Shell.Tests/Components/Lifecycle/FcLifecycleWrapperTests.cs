using AngleSharp.Dom;

using Bunit;

using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Components.Lifecycle;
using Hexalith.FrontComposer.Shell.Services.Lifecycle;
using Hexalith.FrontComposer.Shell.State.PendingCommands;
using Hexalith.FrontComposer.Shell.Resources;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Components.Lifecycle;

/// <summary>
/// Story 2-4 bUnit tests covering AC1 (Submitting live-region), AC6 (Confirmed auto-dismiss),
/// AC7 (Rejected no-dismiss), AC5 (action-prompt Start-over navigation), and CorrelationId
/// re-subscription (Task 2.5 D15 / OnParametersSet).
/// </summary>
public sealed class FcLifecycleWrapperTests : LifecycleWrapperTestBase {
    [Theory]
    [InlineData("en", true, "Tracking capacity was reached")]
    [InlineData("fr", true, "La capacité de suivi a été atteinte")]
    [InlineData("en", false, "Command needs review")]
    public async Task PendingCapacityEvictionKeepsDistinctFeedbackOnReplay(string locale, bool evict, string expected)
    {
        using CultureScope culture = new(locale);
        using LifecycleStateService lifecycle = new(
            Microsoft.Extensions.Options.Options.Create(new LifecycleOptions()), FakeTime);
        IUserContextAccessor user = Substitute.For<IUserContextAccessor>();
        user.TenantId.Returns("tenant-test");
        user.UserId.Returns("user-test");
        using PendingCommandStateService pending = new(
            Microsoft.Extensions.Options.Options.Create(new FcShellOptions
            {
                MaxPendingCommandEntries = 1,
            }), lifecycle, user, FakeTime);
        RegisterLifecycleService(lifecycle);
        const string correlationId = "01ARZ3NDEKTSV4RRFFQ69G5FAV";
        const string messageId = "01ARZ3NDEKTSV4RRFFQ69G5FAW";
        lifecycle.Transition(correlationId, CommandLifecycleState.Submitting);
        lifecycle.Transition(correlationId, CommandLifecycleState.Acknowledged, messageId);
        pending.Register(new PendingCommandRegistration(correlationId, messageId, "TestCommand"))
            .Status.ShouldBe(PendingCommandRegistrationStatus.Registered);
        var cut = Render<FcLifecycleWrapper>(parameters => parameters.Add(c => c.CorrelationId, correlationId));

        await cut.InvokeAsync(() =>
        {
            if (evict)
            {
                pending.Register(new PendingCommandRegistration("01ARZ3NDEKTSV4RRFFQ69G5FAX",
                    "01ARZ3NDEKTSV4RRFFQ69G5FAY", "TestCommand")).EvictedEntry.ShouldNotBeNull();
            }
            else
            {
                pending.ResolveTerminal(new PendingCommandTerminalObservation(messageId, PendingCommandTerminalOutcome.NeedsReview));
            }

            FakeTime.Advance(TimeSpan.FromMilliseconds(250));
        });

        cut.WaitForAssertion(() =>
        {
            cut.Find("[data-testid='fc-lifecycle-outcome']").TextContent.ShouldContain(expected);
            cut.Find("[data-testid='fc-surface-status']").TextContent.ShouldContain(expected);
        });
        var replay = Render<FcLifecycleWrapper>(parameters => parameters.Add(c => c.CorrelationId, correlationId));
        replay.WaitForAssertion(() => replay.Find("[data-testid='fc-lifecycle-outcome']").TextContent.ShouldContain(expected));
    }

    [Fact]
    public void Idle_state_renders_only_child_content_no_aria_live() {
        IRenderedComponent<FcLifecycleWrapper> cut = RenderWrapperWithStubService(commandId: "increment");

        cut.Markup.ShouldContain("fc-lifecycle-wrapper");
        cut.Find(".fc-lifecycle-wrapper").GetAttribute("data-testid").ShouldBe("fc-lifecycle-increment");
        cut.Find(".fc-lifecycle-wrapper").GetAttribute("data-lifecycle-state").ShouldBe("idle");
        cut.Markup.ShouldContain("child-content-marker");
        cut.FindAll("[data-testid='fc-surface-status']").Count.ShouldBe(1);
        cut.Find("[data-testid='fc-surface-status']").TextContent.ShouldBeEmpty();
        cut.FindAll("[role='alert']").ShouldBeEmpty();
    }

    [Fact]
    public void Submitting_state_renders_polite_aria_live_with_submitting_announcement() {
        (IRenderedComponent<FcLifecycleWrapper> cut, Action<CommandLifecycleTransition> push) = RenderWrapperWithLiveService();
        push(Transition(CommandLifecycleState.Idle, CommandLifecycleState.Submitting));
        FakeTime.Advance(TimeSpan.FromMilliseconds(250));

        cut.Find(".fc-lifecycle-wrapper").GetAttribute("data-lifecycle-state").ShouldBe("submitting");
        IElement region = cut.Find("[role='status']");
        region.GetAttribute("aria-live").ShouldBe("polite");
        region.TextContent.ShouldContain("Submitting", Case.Insensitive);
    }

    [Fact]
    public void Submitting_state_does_not_apply_pulse_class() {
        (IRenderedComponent<FcLifecycleWrapper> cut, Action<CommandLifecycleTransition> push) = RenderWrapperWithLiveService();
        push(Transition(CommandLifecycleState.Idle, CommandLifecycleState.Submitting));

        cut.Find(".fc-lifecycle-wrapper").GetAttribute("class")!.ShouldNotContain("fc-lifecycle-pulse");
    }

    [Theory]
    [InlineData(CommandLifecycleState.Acknowledged, "fc-acknowledged", "Réception de la commande confirmée")]
    [InlineData(CommandLifecycleState.Confirmed, "fc-confirmed", "Commande confirmée")]
    [InlineData(CommandLifecycleState.IdempotentConfirmed, "fc-idempotent", "Commande déjà confirmée")]
    [InlineData(CommandLifecycleState.Rejected, "fc-rejected", "Commande rejetée")]
    public void DefaultMessageBarTitlesUseTheActiveCulture(CommandLifecycleState state, string testId, string title) {
        using CultureScope culture = new("fr-CA");
        (IRenderedComponent<FcLifecycleWrapper> cut, Action<CommandLifecycleTransition> push, FakeTimeProvider time) =
            RenderWrapperWithFakeTime();

        push(TransitionAt(CommandLifecycleState.Syncing, state, time.GetUtcNow()));

        cut.WaitForAssertion(() => {
            string message = cut.Find($"[data-testid='{testId}']").TextContent;
            message.ShouldContain(title);
            if (state == CommandLifecycleState.Rejected) {
                message.ShouldContain("La commande a été rejetée. Vérifiez votre saisie et réessayez.");
            }
        });
    }

    [Fact]
    public void CustomLocalizerRetainsOverridesAndFallsBackToEmbeddedLifecycleCopy() {
        using CultureScope culture = new("fr");
        IStringLocalizer<FcShellResources> localizer = Substitute.For<IStringLocalizer<FcShellResources>>();
        localizer[Arg.Any<string>()].Returns(call => new LocalizedString(
            call.Arg<string>(), call.Arg<string>(), resourceNotFound: true));
        localizer["LifecycleAcknowledgedTitle"].Returns(new LocalizedString(
            "LifecycleAcknowledgedTitle", "Réception confirmée par le service"));
        Services.AddSingleton(localizer);
        (IRenderedComponent<FcLifecycleWrapper> cut, Action<CommandLifecycleTransition> push) = RenderWrapperWithLiveService();

        push(Transition(CommandLifecycleState.Submitting, CommandLifecycleState.Acknowledged));

        cut.WaitForAssertion(() => {
            string message = cut.Find("[data-testid='fc-acknowledged']").TextContent;
            message.ShouldContain("Réception confirmée par le service");
            message.ShouldContain("La commande a été acceptée et attend une confirmation.");
            cut.Find("[data-testid='fc-acknowledged-badge']").TextContent.ShouldBe("Accusé de réception");
        });
    }

    [Fact]
    public void SyncingRecoveryUsesTheActiveCulture() {
        using CultureScope culture = new("fr");
        (IRenderedComponent<FcLifecycleWrapper> cut, Action<CommandLifecycleTransition> push, FakeTimeProvider time) =
            RenderWrapperWithFakeTime();
        push(TransitionAt(CommandLifecycleState.Acknowledged, CommandLifecycleState.Syncing, time.GetUtcNow()));

        time.Advance(TimeSpan.FromMilliseconds(2_100));
        cut.WaitForAssertion(() => cut.Find(".fc-lifecycle-still-syncing").TextContent
            .ShouldBe("Synchronisation toujours en cours…"));

        time.Advance(TimeSpan.FromSeconds(8));
        cut.WaitForAssertion(() => {
            string prompt = cut.Find("[data-testid='fc-action-prompt']").TextContent;
            prompt.ShouldContain("Action requise");
            prompt.ShouldContain("Vous pouvez attendre ou recommencer sur une nouvelle page.");
            cut.Find("[data-testid='fc-refresh-action']").TextContent.Trim().ShouldBe("Recommencer");
        });
    }

    [Fact]
    public void Acknowledged_state_transitions_timer_phase_to_NoPulse() {
        (IRenderedComponent<FcLifecycleWrapper> cut, Action<CommandLifecycleTransition> push) = RenderWrapperWithLiveService();
        push(Transition(CommandLifecycleState.Submitting, CommandLifecycleState.Acknowledged));

        cut.Find(".fc-lifecycle-wrapper").GetAttribute("data-lifecycle-state").ShouldBe("acknowledged");
        IElement region = cut.Find("[data-testid='fc-surface-status']");
        region.GetAttribute("aria-live")!.ShouldBe("polite");
        region.GetAttribute("role")!.ShouldBe("status");
        cut.Markup.ShouldContain("Submission acknowledged");
        cut.FindAll("[data-testid='fc-acknowledged-badge']").Count.ShouldBe(1);
        cut.Find(".fc-lifecycle-wrapper").GetAttribute("class")!.ShouldNotContain("fc-lifecycle-pulse");
        cut.Markup.ShouldNotContain("Still syncing", Case.Insensitive);
        cut.FindAll("[data-testid='fc-action-prompt']").ShouldBeEmpty();
    }

    [Fact]
    public void Syncing_state_applies_pulse_class_once_phase_reaches_Pulse() {
        (IRenderedComponent<FcLifecycleWrapper> cut, Action<CommandLifecycleTransition> push, FakeTimeProvider time) = RenderWrapperWithFakeTime();
        DateTimeOffset anchor = time.GetUtcNow();
        push(TransitionAt(CommandLifecycleState.Acknowledged, CommandLifecycleState.Syncing, anchor));
        time.Advance(TimeSpan.FromMilliseconds(400));

        cut.WaitForAssertion(() => cut.Find(".fc-lifecycle-wrapper").GetAttribute("class")!.ShouldContain("fc-lifecycle-pulse"));
    }

    [Fact]
    public void Syncing_state_renders_still_syncing_badge_at_StillSyncing_phase() {
        (IRenderedComponent<FcLifecycleWrapper> cut, Action<CommandLifecycleTransition> push, FakeTimeProvider time) = RenderWrapperWithFakeTime();
        DateTimeOffset anchor = time.GetUtcNow();
        push(TransitionAt(CommandLifecycleState.Acknowledged, CommandLifecycleState.Syncing, anchor));
        time.Advance(TimeSpan.FromMilliseconds(2_100));

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Still syncing", Case.Insensitive));
    }

    [Fact]
    public void Syncing_state_renders_action_prompt_message_bar_at_ActionPrompt_phase() {
        (IRenderedComponent<FcLifecycleWrapper> cut, Action<CommandLifecycleTransition> push, FakeTimeProvider time) = RenderWrapperWithFakeTime();
        DateTimeOffset anchor = time.GetUtcNow();
        push(TransitionAt(CommandLifecycleState.Acknowledged, CommandLifecycleState.Syncing, anchor));
        time.Advance(TimeSpan.FromMilliseconds(10_050));

        cut.WaitForAssertion(() => {
            cut.Markup.ShouldContain("Action needed", Case.Insensitive);
            cut.Markup.ShouldContain("Start over", Case.Insensitive);
        });
    }

    [Fact]
    public void ActionPrompt_Start_over_button_calls_NavigateTo_forceLoad_true() {
        (IRenderedComponent<FcLifecycleWrapper> cut, Action<CommandLifecycleTransition> push, FakeTimeProvider time) = RenderWrapperWithFakeTime();
        var nav = (TestNavigationManager)Services.GetRequiredService<NavigationManager>();
        DateTimeOffset anchor = time.GetUtcNow();
        push(TransitionAt(CommandLifecycleState.Acknowledged, CommandLifecycleState.Syncing, anchor));
        time.Advance(TimeSpan.FromMilliseconds(10_050));

        cut.WaitForState(() => cut.FindAll("[data-testid='fc-refresh-action']").Count > 0);
        cut.Find("[data-testid='fc-refresh-action']").Click();

        nav.LastNavigateCall.ShouldNotBeNull();
        nav.LastNavigateCall!.Value.ForceLoad.ShouldBeTrue();
    }

    [Fact]
    public void Confirmed_state_renders_success_message_bar_with_polite_aria_live() {
        (IRenderedComponent<FcLifecycleWrapper> cut, Action<CommandLifecycleTransition> push) = RenderWrapperWithLiveService();
        push(Transition(CommandLifecycleState.Syncing, CommandLifecycleState.Confirmed));

        cut.Find(".fc-lifecycle-wrapper").GetAttribute("data-lifecycle-state").ShouldBe("confirmed");
        IElement region = cut.Find("[data-testid='fc-surface-status']");
        region.GetAttribute("aria-live")!.ShouldBe("polite");
        region.GetAttribute("role")!.ShouldBe("status");
        cut.Markup.ShouldContain("Submission confirmed", Case.Insensitive);
    }

    [Fact]
    public void Confirmed_state_auto_dismisses_after_ConfirmedToastDurationMs() {
        (IRenderedComponent<FcLifecycleWrapper> cut, Action<CommandLifecycleTransition> push, FakeTimeProvider time) = RenderWrapperWithFakeTime();
        push(TransitionAt(CommandLifecycleState.Syncing, CommandLifecycleState.Confirmed, time.GetUtcNow()));
        cut.WaitForState(() => cut.Markup.Contains("Submission confirmed", StringComparison.OrdinalIgnoreCase));

        time.Advance(TimeSpan.FromMilliseconds(4_999));
        cut.Find("[data-testid='fc-confirmed']").TextContent.ShouldContain("Submission confirmed", Case.Insensitive);
        time.Advance(TimeSpan.FromMilliseconds(1));

        cut.WaitForAssertion(() => {
            cut.Markup.ShouldNotContain("Submission confirmed", Case.Insensitive);
            cut.Find("[data-testid='fc-surface-status']").TextContent.ShouldBeEmpty();
        });
    }

    [Fact]
    public void Rejected_state_renders_danger_message_bar_with_polite_aria_live_and_no_auto_dismiss() {
        (IRenderedComponent<FcLifecycleWrapper> cut, Action<CommandLifecycleTransition> push, FakeTimeProvider time) = RenderWrapperWithFakeTime();
        push(TransitionAt(CommandLifecycleState.Syncing, CommandLifecycleState.Rejected, time.GetUtcNow()));

        cut.Find(".fc-lifecycle-wrapper").GetAttribute("data-lifecycle-state").ShouldBe("rejected");
        IElement region = cut.Find("[data-testid='fc-surface-status']");
        region.GetAttribute("aria-live")!.ShouldBe("polite");
        region.GetAttribute("role")!.ShouldBe("status");
        cut.FindAll("[role='alert']").ShouldBeEmpty();

        time.Advance(TimeSpan.FromMinutes(10));

        cut.Markup.ShouldContain("Submission rejected", Case.Insensitive);
    }

    [Fact]
    public void UnmappedRejectionBarIsNotASecondLiveRegion() {
        (IRenderedComponent<FcLifecycleWrapper> cut, Action<CommandLifecycleTransition> push) = RenderWrapperWithLiveService();
        push(Transition(CommandLifecycleState.Syncing, CommandLifecycleState.Rejected));

        // AA27-01 — fluent-message-bar sets an implicit role="status"; an explicit aria-live="off" keeps
        // the Copy relabel from re-reading the bar beside the wrapper's own announcement.
        cut.Find("[data-testid='fc-rejected']").GetAttribute("aria-live").ShouldBe("off");
        cut.FindAll("[data-testid='fc-surface-status']").Count.ShouldBe(1);
    }

    [Fact]
    public void Rejected_state_uses_default_fallback_message_when_RejectionMessage_parameter_null() {
        (IRenderedComponent<FcLifecycleWrapper> cut, Action<CommandLifecycleTransition> push) = RenderWrapperWithLiveService(rejectionMessage: null);
        push(Transition(CommandLifecycleState.Syncing, CommandLifecycleState.Rejected));

        cut.Markup.ShouldContain("The command was rejected", Case.Insensitive);
    }

    [Fact]
    public void Rejected_state_uses_parameter_message_when_RejectionMessage_populated() {
        const string domainCopy = "Approval failed: insufficient inventory.";
        (IRenderedComponent<FcLifecycleWrapper> cut, Action<CommandLifecycleTransition> push) = RenderWrapperWithLiveService(rejectionMessage: domainCopy);
        push(Transition(CommandLifecycleState.Syncing, CommandLifecycleState.Rejected));

        cut.Markup.ShouldContain(domainCopy);
    }

    [Fact]
    public void CorrelationId_change_disposes_old_subscription_and_resubscribes_to_new_id() {
        ILifecycleStateService service = Substitute.For<ILifecycleStateService>();
        IDisposable firstHandle = Substitute.For<IDisposable>();
        IDisposable secondHandle = Substitute.For<IDisposable>();
        service.Subscribe("corr-a", Arg.Any<Action<CommandLifecycleTransition>>()).Returns(firstHandle);
        service.Subscribe("corr-b", Arg.Any<Action<CommandLifecycleTransition>>()).Returns(secondHandle);
        RegisterLifecycleService(service);

        IRenderedComponent<FcLifecycleWrapper> cut = Render<FcLifecycleWrapper>(p => p
            .Add(c => c.CorrelationId, "corr-a")
            .AddChildContent("<span class='child-content-marker'/>"));
        cut.Render(p => p.Add(c => c.CorrelationId, "corr-b"));

        firstHandle.Received(1).Dispose();
        service.Received(1).Subscribe("corr-b", Arg.Any<Action<CommandLifecycleTransition>>());
    }

    [Theory]
    [InlineData(CommandLifecycleState.Idle, CommandLifecycleState.Idle, false)]
    [InlineData(CommandLifecycleState.Idle, CommandLifecycleState.Submitting, true)]
    [InlineData(CommandLifecycleState.Submitting, CommandLifecycleState.Acknowledged, true)]
    [InlineData(CommandLifecycleState.Acknowledged, CommandLifecycleState.Syncing, true)]
    [InlineData(CommandLifecycleState.Syncing, CommandLifecycleState.Confirmed, false)]
    [InlineData(CommandLifecycleState.Syncing, CommandLifecycleState.Rejected, false)]
    public async Task ActiveLifecycleHeadingRendersOnlyWhileTheCommandIsInFlight(
        CommandLifecycleState previous,
        CommandLifecycleState next,
        bool expectedHeading) {
        const string displayLabel = "Approve order";
        ILifecycleStateService service = Substitute.For<ILifecycleStateService>();
        Action<CommandLifecycleTransition>? push = null;
        _ = service.Subscribe(Arg.Any<string>(), Arg.Do<Action<CommandLifecycleTransition>>(callback => push = callback))
            .Returns(Substitute.For<IDisposable>());
        RegisterLifecycleService(service);
        IRenderedComponent<FcLifecycleWrapper> cut = Render<FcLifecycleWrapper>(p => p
            .Add(c => c.CorrelationId, DefaultCorrelationId)
            .Add(c => c.DisplayLabel, displayLabel)
            .AddChildContent("<span class='child-content-marker'>child</span>"));

        if (next != CommandLifecycleState.Idle) {
            push.ShouldNotBeNull();
            await cut.InvokeAsync(() => push(Transition(previous, next)));
        }

        // VG4-01 / FM-09 — fc-focus.js moves "View active command" focus to exactly this markup, so it
        // exists with the display label only while the command is in flight.
        IReadOnlyList<IElement> headings = cut.FindAll("[data-fc-active-lifecycle='true'] [data-fc-lifecycle-heading][tabindex='-1']");
        if (expectedHeading) {
            headings.Count.ShouldBe(1);
            // The focus target is the heading element itself, not a role-less wrapper host.
            headings[0].TagName.ShouldBe("H2");
            headings[0].TextContent.ShouldContain(displayLabel);
        }
        else {
            headings.ShouldBeEmpty();
            cut.FindAll("[data-fc-lifecycle-heading]").ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task ActiveLifecycleHeadingFallsBackToTheGenericCommandLabel() {
        using CultureScope culture = new("en");
        ILifecycleStateService service = Substitute.For<ILifecycleStateService>();
        Action<CommandLifecycleTransition>? push = null;
        _ = service.Subscribe(Arg.Any<string>(), Arg.Do<Action<CommandLifecycleTransition>>(callback => push = callback))
            .Returns(Substitute.For<IDisposable>());
        RegisterLifecycleService(service);
        IRenderedComponent<FcLifecycleWrapper> cut = Render<FcLifecycleWrapper>(p => p
            .Add(c => c.CorrelationId, DefaultCorrelationId)
            .AddChildContent("<span class='child-content-marker'>child</span>"));

        push.ShouldNotBeNull();
        await cut.InvokeAsync(() => push(Transition(CommandLifecycleState.Idle, CommandLifecycleState.Submitting)));

        // VG27-02 — an adopter-hosted wrapper without DisplayLabel still names the "View active command" target.
        cut.Find("[data-fc-lifecycle-heading]").TextContent.ShouldBe("Command command status");
    }
}
