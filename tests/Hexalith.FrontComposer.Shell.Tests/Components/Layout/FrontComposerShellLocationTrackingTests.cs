using System.Reflection;

using Bunit;

using Fluxor;

using Hexalith.FrontComposer.Shell.Components.Layout;
using Hexalith.FrontComposer.Shell.Services;
using Hexalith.FrontComposer.Shell.State.Navigation;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Components.Layout;

/// <summary>
/// DW-985 regression tests verifying synchronized location-tracking registration,
/// teardown, and handler reads across <see cref="FrontComposerShell"/>.
/// </summary>
public sealed class FrontComposerShellLocationTrackingTests : LayoutComponentTestBase
{
    [Fact]
    public async Task LocationChangedAfterDisposeAsyncIsIgnored()
    {
        HandoffNavigationManager navigation = new();
        Services.Replace(ServiceDescriptor.Singleton<NavigationManager>(navigation));
        EnsureStoreInitialized();

        IActionSubscriber actions = Services.GetRequiredService<IActionSubscriber>();
        NavigationFailureNotifier failure = Services.GetRequiredService<NavigationFailureNotifier>();
        List<string?> contexts = [];
        actions.SubscribeToAction<BoundedContextChangedAction>(this, action => contexts.Add(action.NewBoundedContext));

        IRenderedComponent<FrontComposerShell> cut = Render<FrontComposerShell>();
        navigation.NavigateTo("/orders/list");
        cut.WaitForAssertion(() => contexts.ShouldContain("orders"));

        contexts.Clear();
        failure.BeginAttempt("http://localhost/counter");
        Task<bool> pendingConfirmation = failure.PrepareRouteConfirmation("http://localhost/counter");

        await cut.InvokeAsync(() => cut.Instance.DisposeAsync().AsTask());

        navigation.NavigateTo("/domain/commerce/submit-order-command");
        await cut.InvokeAsync(() => { });

        contexts.ShouldBeEmpty();
        pendingConfirmation.IsCompleted.ShouldBeFalse();
    }

    [Fact]
    public async Task QueuedLocationChangedDiscardedWhenDisposeAsyncDetachesBeforeRendererRuns()
    {
        HandoffNavigationManager navigation = new();
        Services.Replace(ServiceDescriptor.Singleton<NavigationManager>(navigation));
        EnsureStoreInitialized();

        IActionSubscriber actions = Services.GetRequiredService<IActionSubscriber>();
        NavigationFailureNotifier failure = Services.GetRequiredService<NavigationFailureNotifier>();
        List<string?> contexts = [];
        actions.SubscribeToAction<BoundedContextChangedAction>(this, action => contexts.Add(action.NewBoundedContext));

        IRenderedComponent<FrontComposerShell> cut = Render<FrontComposerShell>();
        navigation.NavigateTo("/orders/list");
        cut.WaitForAssertion(() => contexts.ShouldContain("orders"));

        contexts.Clear();
        failure.BeginAttempt("http://localhost/counter");
        Task<bool> pendingConfirmation = failure.PrepareRouteConfirmation("http://localhost/counter");

        using ManualResetEventSlim navigationQueued = new();
        // Hold the renderer turn while a background navigation queues HandleLocationChanged's
        // InvokeAsync callback, then detach via DisposeAsync before that queued callback runs.
        await cut.InvokeAsync(async () =>
        {
            Task backgroundNavigation = Task.Run(() =>
            {
                navigation.NavigateTo("/domain/commerce/submit-order-command");
                navigationQueued.Set();
            }, Xunit.TestContext.Current.CancellationToken);
            navigationQueued.Wait(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken).ShouldBeTrue();
            // The signal can precede task completion. Awaiting the worker first could yield the renderer.
            await cut.Instance.DisposeAsync().ConfigureAwait(true);
            await backgroundNavigation.ConfigureAwait(true);
        });

        await cut.InvokeAsync(() => { });

        contexts.ShouldBeEmpty();
        pendingConfirmation.IsCompleted.ShouldBeFalse();
    }

    [Fact]
    public async Task DirectPostDisposeHandleLocationChangedDeliveryIsNoOp()
    {
        HandoffNavigationManager navigation = new();
        Services.Replace(ServiceDescriptor.Singleton<NavigationManager>(navigation));
        EnsureStoreInitialized();

        IActionSubscriber actions = Services.GetRequiredService<IActionSubscriber>();
        NavigationFailureNotifier failure = Services.GetRequiredService<NavigationFailureNotifier>();
        List<string?> contexts = [];
        actions.SubscribeToAction<BoundedContextChangedAction>(this, action => contexts.Add(action.NewBoundedContext));

        IRenderedComponent<FrontComposerShell> cut = Render<FrontComposerShell>();
        navigation.NavigateTo("/orders/list");
        cut.WaitForAssertion(() => contexts.ShouldContain("orders"));

        await cut.InvokeAsync(() => cut.Instance.DisposeAsync().AsTask());

        contexts.Clear();
        failure.BeginAttempt("http://localhost/counter");
        Task<bool> pendingConfirmation = failure.PrepareRouteConfirmation("http://localhost/counter");

        navigation.NavigateTo("/domain/commerce/submit-order-command");

        // Simulate a multicast delegate snapshot invoking HandleLocationChanged after detach completed.
        MethodInfo handler = typeof(FrontComposerShell)
            .GetMethod("HandleLocationChanged", BindingFlags.Instance | BindingFlags.NonPublic)!;
        _ = handler.Invoke(cut.Instance, [navigation, new LocationChangedEventArgs(navigation.Uri, isNavigationIntercepted: false)]);

        await cut.InvokeAsync(() => { });

        contexts.ShouldBeEmpty();
        pendingConfirmation.IsCompleted.ShouldBeFalse();
    }

    [Fact]
    public async Task RepeatedDisposeAsyncIsIdempotentAndDoesNotThrowOrDispatch()
    {
        HandoffNavigationManager navigation = new();
        Services.Replace(ServiceDescriptor.Singleton<NavigationManager>(navigation));
        EnsureStoreInitialized();

        IActionSubscriber actions = Services.GetRequiredService<IActionSubscriber>();
        List<string?> contexts = [];
        actions.SubscribeToAction<BoundedContextChangedAction>(this, action => contexts.Add(action.NewBoundedContext));

        IRenderedComponent<FrontComposerShell> cut = Render<FrontComposerShell>();
        navigation.NavigateTo("/orders/list");
        cut.WaitForAssertion(() => contexts.ShouldContain("orders"));

        contexts.Clear();

        await cut.InvokeAsync(() => cut.Instance.DisposeAsync().AsTask());
        await cut.InvokeAsync(() => cut.Instance.DisposeAsync().AsTask());
        await Task.WhenAll(
            Task.Run(() => cut.Instance.DisposeAsync().AsTask(), Xunit.TestContext.Current.CancellationToken),
            Task.Run(() => cut.Instance.DisposeAsync().AsTask(), Xunit.TestContext.Current.CancellationToken));

        navigation.NavigateTo("/domain/commerce/submit-order-command");
        navigation.NavigateTo("/counter/counter-view");
        await cut.InvokeAsync(() => { });

        contexts.ShouldBeEmpty();
    }

    [Fact]
    public async Task DisposeAsyncBeforeFirstRenderCompletesPreventsLateLocationTrackingRegistration()
    {
        HandoffNavigationManager navigation = new();
        Services.Replace(ServiceDescriptor.Singleton<NavigationManager>(navigation));
        EnsureStoreInitialized();

        var keyboardRegistration = KeyboardModule.SetupVoid("registerShellKeyFilter", invocation => invocation.Arguments is [ElementReference]);
        IActionSubscriber actions = Services.GetRequiredService<IActionSubscriber>();
        List<string?> contexts = [];
        actions.SubscribeToAction<BoundedContextChangedAction>(this, action => contexts.Add(action.NewBoundedContext));

        IRenderedComponent<FrontComposerShell> cut = Render<FrontComposerShell>();
        cut.WaitForAssertion(() => keyboardRegistration.Invocations.Count.ShouldBe(1));

        // Dispose while OnAfterRenderAsync is still awaiting RegisterKeyboardInteropAsync.
        await cut.InvokeAsync(() => cut.Instance.DisposeAsync().AsTask());

        MethodInfo tryRegister = typeof(FrontComposerShell)
            .GetMethod("TryRegisterLocationTracking", BindingFlags.Instance | BindingFlags.NonPublic)!;
        ((bool)tryRegister.Invoke(cut.Instance, null)!).ShouldBeFalse();

        keyboardRegistration.SetVoidResult();
        await cut.InvokeAsync(() => { });

        navigation.NavigateTo("/domain/commerce/submit-order-command");
        await cut.InvokeAsync(() => { });

        MethodInfo isRegistered = typeof(FrontComposerShell)
            .GetMethod("IsLocationTrackingRegistered", BindingFlags.Instance | BindingFlags.NonPublic)!;
        ((bool)isRegistered.Invoke(cut.Instance, null)!).ShouldBeFalse();
        contexts.ShouldBeEmpty();
    }
}
