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
    [InlineData(true, true)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public async Task LeaveAfterAnotherGuardVetoesStartOverRetainsTheForcedReload(bool blockerFirst, bool guardAboveWrapper)
    {
        const string target = "https://localhost/form?value=a%23b";
        LifecycleRestartTestNavigationManager navigation = RegisterNavigation(
            out Action<CommandLifecycleTransition> push, "form?value=a%23b#section");
        navigation.DelayNotification = true;
        EditContext ownEdit = new(new object());
        EditContext otherEdit = new(new object());
        IRenderedComponent<FcFormAbandonmentGuard>? other = blockerFirst ? RenderDirtyGuard(otherEdit) : null;
        var wrapper = RenderRestartWrapper(ownEdit, guardAboveWrapper, out var owner);
        other ??= RenderDirtyGuard(otherEdit);
        await ArmGuardsAsync(owner, push, ownEdit, otherEdit);

        await wrapper.Find("[data-testid='fc-refresh-action']").ClickAsync(new());
        (await navigation.LastDecision.ShouldNotBeNull()).ShouldBeFalse();
        navigation.LastRequest.ShouldBe((target, true));
        string blockedState = navigation.LastState.ShouldNotBeNull();
        owner.FindAll("[data-testid='fc-form-abandonment-warning']").ShouldBeEmpty();

        await other.Find("[data-testid='fc-form-abandonment-leave']").ClickAsync(new());
        (await navigation.LastDecision.ShouldNotBeNull()).ShouldBeTrue();
        navigation.LastRequest.ShouldBe((target, true));
        string approvedState = navigation.LastState.ShouldNotBeNull();
        approvedState.ShouldNotBe(blockedState);

        // Even the continued request's identifier cannot be replayed as a new request.
        await owner.InvokeAsync(() => navigation.NavigateTo(target, new NavigationOptions { HistoryEntryState = approvedState }));
        (await navigation.LastDecision.ShouldNotBeNull()).ShouldBeFalse();
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task ChangedOwnerNeedsFreshApprovalAfterAnotherGuardVetoesStartOver(bool guardAboveWrapper, bool replacementForm)
    {
        LifecycleRestartTestNavigationManager navigation = RegisterNavigation(out Action<CommandLifecycleTransition> push);
        EditContext ownEdit = new(new object());
        EditContext otherEdit = new(new object());
        // The owner revision must be captured before a prior blocker can end the callback chain.
        var other = RenderDirtyGuard(otherEdit);
        var wrapper = RenderRestartWrapper(ownEdit, guardAboveWrapper, out var owner);
        await ArmGuardsAsync(owner, push, ownEdit, otherEdit);

        await wrapper.Find("[data-testid='fc-refresh-action']").ClickAsync(new());
        (await navigation.LastDecision.ShouldNotBeNull()).ShouldBeFalse();
        owner.FindAll("[data-testid='fc-form-abandonment-warning']").ShouldBeEmpty();

        if (replacementForm)
        {
            ownEdit = new(new object());
            owner.Render(parameters => parameters.Add(guard => guard.EditContext, ownEdit));
        }

        await owner.InvokeAsync(() =>
        {
            ownEdit.NotifyFieldChanged(ownEdit.Field("MoreEdits"));
            FakeTime.Advance(TimeSpan.FromSeconds(31));
        });
        await other.Find("[data-testid='fc-form-abandonment-leave']").ClickAsync(new());
        (await navigation.LastDecision.ShouldNotBeNull()).ShouldBeFalse();
        owner.FindAll("[data-testid='fc-form-abandonment-warning']").ShouldHaveSingleItem();
        other.FindAll("[data-testid='fc-form-abandonment-warning']").ShouldBeEmpty();

        await owner.Find("[data-testid='fc-form-abandonment-leave']").ClickAsync(new());
        (await navigation.LastDecision.ShouldNotBeNull()).ShouldBeTrue();
        navigation.LastRequest.ShouldBe((navigation.Uri, true));
    }

    [Fact]
    public async Task StartOverContinuationRequiresEachUnrelatedGuardToApprove()
    {
        LifecycleRestartTestNavigationManager navigation = RegisterNavigation(out Action<CommandLifecycleTransition> push);
        EditContext ownEdit = new(new object());
        EditContext firstEdit = new(new object());
        EditContext secondEdit = new(new object());
        var first = RenderDirtyGuard(firstEdit);
        var owner = RenderRestartForm(ownEdit);
        var second = RenderDirtyGuard(secondEdit);
        await ArmGuardsAsync(owner, push, ownEdit, firstEdit, secondEdit);

        await owner.Find("[data-testid='fc-refresh-action']").ClickAsync(new());
        (await navigation.LastDecision.ShouldNotBeNull()).ShouldBeFalse();
        second.FindAll("[data-testid='fc-form-abandonment-warning']").ShouldBeEmpty();

        await first.Find("[data-testid='fc-form-abandonment-leave']").ClickAsync(new());
        (await navigation.LastDecision.ShouldNotBeNull()).ShouldBeFalse();
        owner.FindAll("[data-testid='fc-form-abandonment-warning']").ShouldBeEmpty();

        // New edits after the first form approved must get their own confirmation.
        await first.InvokeAsync(() => firstEdit.NotifyFieldChanged(firstEdit.Field("MoreEdits")));
        await second.Find("[data-testid='fc-form-abandonment-leave']").ClickAsync(new());
        (await navigation.LastDecision.ShouldNotBeNull()).ShouldBeFalse();
        await first.Find("[data-testid='fc-form-abandonment-leave']").ClickAsync(new());
        (await navigation.LastDecision.ShouldNotBeNull()).ShouldBeTrue();
        navigation.LastRequest.ShouldBe((navigation.Uri, true));
    }

    [Fact]
    public async Task StayingAfterAStartOverVetoDoesNotApproveTheReloadOrAReplay()
    {
        LifecycleRestartTestNavigationManager navigation = RegisterNavigation(out Action<CommandLifecycleTransition> push);
        EditContext ownEdit = new(new object());
        EditContext otherEdit = new(new object());
        var owner = RenderRestartForm(ownEdit);
        var other = RenderDirtyGuard(otherEdit);
        await ArmGuardsAsync(owner, push, ownEdit, otherEdit);

        await owner.Find("[data-testid='fc-refresh-action']").ClickAsync(new());
        Task<bool> blocked = navigation.LastDecision.ShouldNotBeNull();
        (await blocked.ConfigureAwait(true)).ShouldBeFalse();
        string blockedState = navigation.LastState.ShouldNotBeNull();

        await other.Find("[data-testid='fc-form-abandonment-stay']").ClickAsync(new());
        ReferenceEquals(navigation.LastDecision, blocked).ShouldBeTrue();
        navigation.LastState.ShouldBe(blockedState);
        other.FindAll("[data-testid='fc-form-abandonment-warning']").ShouldBeEmpty();

        await owner.InvokeAsync(() => navigation.NavigateTo(
            navigation.Uri, new NavigationOptions { ForceLoad = true, HistoryEntryState = blockedState }));
        (await navigation.LastDecision.ShouldNotBeNull()).ShouldBeFalse();
        owner.FindAll("[data-testid='fc-form-abandonment-warning']").ShouldHaveSingleItem();
    }

    [Fact]
    public async Task VetoedRestartCannotBeReplayedFromAnInheritedCallback()
    {
        LifecycleRestartTestNavigationManager navigation = RegisterNavigation(out Action<CommandLifecycleTransition> push);
        EditContext ownEdit = new(new object());
        EditContext otherEdit = new(new object());
        TaskCompletionSource releaseReplay = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> replayDecision = new(TaskCreationOptions.RunContinuationsAsynchronously);
        int replayCount = 0;
        using IDisposable registration = navigation.RegisterLocationChangingHandler(async context =>
        {
            if (Interlocked.Increment(ref replayCount) == 1)
            {
                await releaseReplay.Task.ConfigureAwait(true);
                navigation.NavigateTo(context.TargetLocation, new NavigationOptions { HistoryEntryState = context.HistoryEntryState });
                _ = replayDecision.TrySetResult(await navigation.LastDecision.ShouldNotBeNull().ConfigureAwait(true));
            }
        });
        var owner = RenderRestartForm(ownEdit);
        var other = RenderDirtyGuard(otherEdit);
        await ArmGuardsAsync(owner, push, ownEdit, otherEdit);

        try
        {
            await owner.Find("[data-testid='fc-refresh-action']").ClickAsync(new());
            (await navigation.LastDecision.ShouldNotBeNull()).ShouldBeFalse();
        }
        finally
        {
            _ = releaseReplay.TrySetResult();
        }

        (await replayDecision.Task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken).ConfigureAwait(true)).ShouldBeFalse();
        owner.FindAll("[data-testid='fc-form-abandonment-warning']").ShouldBeEmpty();
        other.FindAll("[data-testid='fc-form-abandonment-warning']").ShouldHaveSingleItem();
    }

    [Fact]
    public async Task CompetingNavigationCannotActivateAnOlderVetoedRestart()
    {
        LifecycleRestartTestNavigationManager navigation = RegisterNavigation(out Action<CommandLifecycleTransition> push);
        EditContext ownEdit = new(new object());
        EditContext olderEdit = new(new object());
        EditContext competingEdit = new(new object());
        // The first guard will veto the newer attempt before the earlier blocker is even called.
        var competing = RenderDirtyGuard(competingEdit);
        var owner = RenderRestartForm(ownEdit);
        var older = RenderDirtyGuard(olderEdit);
        await ArmGuardsAsync(owner, push, ownEdit, olderEdit);
        await owner.Find("[data-testid='fc-refresh-action']").ClickAsync(new());
        (await navigation.LastDecision.ShouldNotBeNull()).ShouldBeFalse();

        await competing.InvokeAsync(() =>
        {
            competingEdit.NotifyFieldChanged(competingEdit.Field("Name"));
            FakeTime.Advance(TimeSpan.FromSeconds(31));
            navigation.NavigateTo("/newer");
        });
        Task<bool> newer = navigation.LastDecision.ShouldNotBeNull();
        (await newer.ConfigureAwait(true)).ShouldBeFalse();
        competing.FindAll("[data-testid='fc-form-abandonment-warning']").ShouldHaveSingleItem();

        await older.Find("[data-testid='fc-form-abandonment-leave']").ClickAsync(new());
        ReferenceEquals(navigation.LastDecision, newer).ShouldBeTrue();
        navigation.LastRequest.ShouldBe(("/newer", false));
        owner.FindAll("[data-testid='fc-form-abandonment-warning']").ShouldBeEmpty();

        await competing.Find("[data-testid='fc-form-abandonment-leave']").ClickAsync(new());
        navigation.LastRequest.ShouldBe(("https://localhost/newer", false));
        (await navigation.LastDecision.ShouldNotBeNull()).ShouldBeFalse();
        owner.FindAll("[data-testid='fc-form-abandonment-warning']").ShouldHaveSingleItem();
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

    private IRenderedComponent<FcFormAbandonmentGuard> RenderRestartForm(EditContext edit) =>
        Render<FcFormAbandonmentGuard>(p => p
            .Add(g => g.EditContext, edit)
            .Add(g => g.CorrelationId, DefaultCorrelationId)
            .AddChildContent<FcLifecycleWrapper>(child => child.Add(w => w.CorrelationId, DefaultCorrelationId)));

    private IRenderedComponent<FcLifecycleWrapper> RenderRestartWrapper(EditContext edit, bool guardAboveWrapper,
        out IRenderedComponent<FcFormAbandonmentGuard> owner)
    {
        if (guardAboveWrapper)
        {
            owner = RenderRestartForm(edit);
            return owner.FindComponent<FcLifecycleWrapper>();
        }

        var wrapper = Render<FcLifecycleWrapper>(p => p
            .Add(w => w.CorrelationId, DefaultCorrelationId)
            .AddChildContent<FcFormAbandonmentGuard>(guard => guard
                .Add(g => g.EditContext, edit)
                .Add(g => g.CorrelationId, DefaultCorrelationId)));
        owner = wrapper.FindComponent<FcFormAbandonmentGuard>();
        return wrapper;
    }

    private IRenderedComponent<FcFormAbandonmentGuard> RenderDirtyGuard(EditContext edit) =>
        Render<FcFormAbandonmentGuard>(p => p.Add(g => g.EditContext, edit));

    private Task ArmGuardsAsync(IRenderedComponent<FcFormAbandonmentGuard> owner,
        Action<CommandLifecycleTransition> push, params EditContext[] edits) => owner.InvokeAsync(() =>
    {
        foreach (EditContext edit in edits)
        {
            edit.NotifyFieldChanged(edit.Field("Name"));
        }

        push(Transition(CommandLifecycleState.Acknowledged, CommandLifecycleState.Syncing));
        FakeTime.Advance(TimeSpan.FromSeconds(31));
    });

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
