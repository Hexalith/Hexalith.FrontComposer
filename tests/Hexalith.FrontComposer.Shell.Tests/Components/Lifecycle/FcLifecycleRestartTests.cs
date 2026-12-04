using Bunit;

using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Shell.Components.Forms;
using Hexalith.FrontComposer.Shell.Components.Lifecycle;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Components.Lifecycle;

/// <summary>Exercises the lifecycle action against the actual navigation lock.</summary>
public sealed class FcLifecycleRestartTests : LifecycleWrapperTestBase
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task StartOverMatchesCorrelationBeforeChoosingAGuard(bool ancestor, bool siblingDirty)
    {
        LifecycleRestartTestNavigationManager navigation = RegisterNavigation(out Action<CommandLifecycleTransition> push);
        EditContext edit = new(new object());
        EditContext otherEdit = new(new object());

        IRenderedComponent<FcLifecycleWrapper> wrapper = ancestor
            ? Render<FcFormAbandonmentGuard>(p => p
                .Add(g => g.EditContext, otherEdit)
                .Add(g => g.CorrelationId, "another-command")
                .AddChildContent<FcLifecycleWrapper>(child => child
                    .Add(w => w.CorrelationId, DefaultCorrelationId)
                    .AddChildContent<FcFormAbandonmentGuard>(guard => guard
                        .Add(g => g.EditContext, edit)
                        .Add(g => g.CorrelationId, DefaultCorrelationId))))
                .FindComponent<FcLifecycleWrapper>()
            : Render<FcLifecycleWrapper>(p => p
                .Add(w => w.CorrelationId, DefaultCorrelationId)
                .AddChildContent<FcFormAbandonmentGuard>(child => child
                    .Add(g => g.EditContext, otherEdit)
                    .Add(g => g.CorrelationId, "another-command"))
                .AddChildContent<FcFormAbandonmentGuard>(child => child
                    .Add(g => g.EditContext, edit)
                    .Add(g => g.CorrelationId, DefaultCorrelationId)));
        IRenderedComponent<FcFormAbandonmentGuard> guard = wrapper.FindComponents<FcFormAbandonmentGuard>()
            .Single(child => child.Instance.CorrelationId == DefaultCorrelationId);

        await wrapper.InvokeAsync(() =>
        {
            edit.NotifyFieldChanged(edit.Field("Name"));
            if (siblingDirty)
            {
                otherEdit.NotifyFieldChanged(otherEdit.Field("OtherName"));
            }

            push(Transition(CommandLifecycleState.Acknowledged, CommandLifecycleState.Syncing));
            FakeTime.Advance(TimeSpan.FromSeconds(31));
        });

        await wrapper.Find("[data-testid='fc-refresh-action']").ClickAsync(new());
        (await navigation.LastDecision.ShouldNotBeNull()).ShouldBe(!siblingDirty);
        if (siblingDirty)
        {
            wrapper.FindComponents<FcFormAbandonmentGuard>()
                .Single(child => child.Instance.CorrelationId == "another-command")
                .FindAll("[data-testid='fc-form-abandonment-warning']").ShouldHaveSingleItem();
        }
        else
        {
            guard.FindAll("[data-testid='fc-form-abandonment-warning']").ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task StartOverTokenCannotBeReplayedWhenAnotherGuardPreventsTheCallback()
    {
        LifecycleRestartTestNavigationManager navigation = RegisterNavigation(out Action<CommandLifecycleTransition> push);
        EditContext edit = new(new object());
        IRenderedComponent<FcFormAbandonmentGuard> guard;
        string? blockedState;
        // A handler registered first can prevent even invoking the owning guard's callback.
        using (navigation.RegisterLocationChangingHandler(context =>
        {
            context.PreventNavigation();
            return ValueTask.CompletedTask;
        }))
        {
            guard = Render<FcFormAbandonmentGuard>(p => p
                .Add(g => g.EditContext, edit)
                .Add(g => g.CorrelationId, DefaultCorrelationId)
                .AddChildContent<FcLifecycleWrapper>(child => child.Add(w => w.CorrelationId, DefaultCorrelationId)));
            await guard.InvokeAsync(() =>
            {
                edit.NotifyFieldChanged(edit.Field("Name"));
                push(Transition(CommandLifecycleState.Acknowledged, CommandLifecycleState.Syncing));
                FakeTime.Advance(TimeSpan.FromSeconds(31));
            });

            await guard.Find("[data-testid='fc-refresh-action']").ClickAsync(new());
            (await navigation.LastDecision.ShouldNotBeNull()).ShouldBeFalse();
            blockedState = navigation.LastState.ShouldNotBeNull();
            guard.FindAll("[data-testid='fc-form-abandonment-warning']").ShouldBeEmpty();
        }

        await guard.InvokeAsync(() => navigation.NavigateTo(
            navigation.Uri, new NavigationOptions { ForceLoad = true, HistoryEntryState = blockedState }));
        (await navigation.LastDecision.ShouldNotBeNull()).ShouldBeFalse();
        guard.FindAll("[data-testid='fc-form-abandonment-warning']").ShouldHaveSingleItem();
    }

    [Theory]
    [InlineData("#section")]
    [InlineData("#")]
    public async Task StartOverRemovesOnlyTheFragmentAndReachesAnAsynchronousGuard(string fragment)
    {
        LifecycleRestartTestNavigationManager navigation = RegisterNavigation(
            out Action<CommandLifecycleTransition> push, "form?value=a%23b" + fragment);
        navigation.DelayNotification = true;
        EditContext edit = new(new object());
        var guard = Render<FcFormAbandonmentGuard>(p => p
            .Add(g => g.EditContext, edit)
            .Add(g => g.CorrelationId, DefaultCorrelationId)
            .AddChildContent<FcLifecycleWrapper>(child => child.Add(w => w.CorrelationId, DefaultCorrelationId)));
        await guard.InvokeAsync(() =>
        {
            edit.NotifyFieldChanged(edit.Field("Name"));
            push(Transition(CommandLifecycleState.Acknowledged, CommandLifecycleState.Syncing));
            FakeTime.Advance(TimeSpan.FromSeconds(31));
        });

        await guard.Find("[data-testid='fc-refresh-action']").ClickAsync(new());
        (await navigation.LastDecision.ShouldNotBeNull()).ShouldBeTrue();
        navigation.LastRequest.ShouldBe(("https://localhost/form?value=a%23b", true));
        guard.FindAll("[data-testid='fc-form-abandonment-warning']").ShouldBeEmpty();
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public async Task StartOverYieldsOnlyTheOwningGuardAndOnlyForThatAttempt(bool generatedComposition, bool unrelatedGuardMounted)
    {
        LifecycleRestartTestNavigationManager navigation = RegisterNavigation(out Action<CommandLifecycleTransition> push);
        EditContext edit = new(new object());

        IRenderedComponent<FcLifecycleWrapper> wrapper;
        IRenderedComponent<FcFormAbandonmentGuard> guard;
        if (generatedComposition)
        {
            guard = Render<FcFormAbandonmentGuard>(p => p
                .Add(g => g.EditContext, edit)
                .Add(g => g.CorrelationId, DefaultCorrelationId)
                .AddChildContent<FcLifecycleWrapper>(child => child.Add(w => w.CorrelationId, DefaultCorrelationId)));
            wrapper = guard.FindComponent<FcLifecycleWrapper>();
        }
        else
        {
            wrapper = Render<FcLifecycleWrapper>(p => p
                .Add(w => w.CorrelationId, DefaultCorrelationId)
                .AddChildContent<FcFormAbandonmentGuard>(child => child
                    .Add(g => g.EditContext, edit)
                    .Add(g => g.CorrelationId, DefaultCorrelationId)));
            guard = wrapper.FindComponent<FcFormAbandonmentGuard>();
        }

        EditContext? otherEdit = unrelatedGuardMounted ? new(new object()) : null;
        IRenderedComponent<FcFormAbandonmentGuard>? otherGuard = otherEdit is null
            ? null
            : Render<FcFormAbandonmentGuard>(p => p.Add(g => g.EditContext, otherEdit));

        await wrapper.InvokeAsync(() =>
        {
            edit.NotifyFieldChanged(edit.Field("Name"));
            otherEdit?.NotifyFieldChanged(otherEdit.Field("OtherName"));
            push(Transition(CommandLifecycleState.Acknowledged, CommandLifecycleState.Syncing));
            FakeTime.Advance(TimeSpan.FromSeconds(31));
        });

        await wrapper.Find("[data-testid='fc-refresh-action']").ClickAsync(new());
        (await navigation.LastDecision.ShouldNotBeNull()).ShouldBe(!unrelatedGuardMounted);
        navigation.LastRequest.ShouldBe((navigation.Uri, true));
        guard.FindAll("[data-testid='fc-form-abandonment-warning']").ShouldBeEmpty();
        otherGuard?.FindAll("[data-testid='fc-form-abandonment-warning']").ShouldHaveSingleItem();

        // A later reload attempt cannot reuse the already consumed bypass, even if the
        // first attempt was prevented by another guard and did not tear down the form.
        string? consumedState = navigation.LastState;
        await wrapper.InvokeAsync(() => navigation.NavigateTo(
            navigation.Uri, new NavigationOptions { ForceLoad = true, HistoryEntryState = consumedState }));
        (await navigation.LastDecision.ShouldNotBeNull()).ShouldBeFalse();
        guard.FindAll("[data-testid='fc-form-abandonment-warning']").ShouldHaveSingleItem();

        await wrapper.InvokeAsync(() => navigation.NavigateTo(navigation.Uri, forceLoad: true));
        (await navigation.LastDecision.ShouldNotBeNull()).ShouldBeFalse();
    }

    private LifecycleRestartTestNavigationManager RegisterNavigation(
        out Action<CommandLifecycleTransition> push, string initialLocation = "form")
    {
        LifecycleRestartTestNavigationManager navigation = new(initialLocation);
        Services.RemoveAll<NavigationManager>();
        _ = Services.AddSingleton<NavigationManager>(navigation);
        ILifecycleStateService lifecycle = Substitute.For<ILifecycleStateService>();
        Action<CommandLifecycleTransition>? subscribe = null;
        _ = lifecycle.Subscribe(DefaultCorrelationId, Arg.Do<Action<CommandLifecycleTransition>>(callback => subscribe = callback))
            .Returns(Substitute.For<IDisposable>());
        _ = lifecycle.GetState(DefaultCorrelationId).Returns(CommandLifecycleState.Syncing);
        RegisterLifecycleService(lifecycle);
        push = transition => subscribe.ShouldNotBeNull().Invoke(transition);
        return navigation;
    }
}
