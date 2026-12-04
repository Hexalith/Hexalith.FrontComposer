using System.Collections.Immutable;
using System.Reflection;

using Fluxor;

using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Extensions;
using Hexalith.FrontComposer.Shell.Infrastructure.EventStore;
using Hexalith.FrontComposer.Shell.Infrastructure.ProjectionConnection;
using Hexalith.FrontComposer.Shell.Resources;
using Hexalith.FrontComposer.Shell.Services;
using Hexalith.FrontComposer.Shell.State.DataGridNavigation;
using Hexalith.FrontComposer.Shell.State.ProjectionConnection;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Extensions;

/// <summary>Protects published constructor signatures and context-aware Shell activation.</summary>
public sealed class ShellConstructorCompatibilityTests
{
    [Fact]
    public void PublishedSixParameterConstructorsRemainAvailable()
    {
        typeof(Hexalith.FrontComposer.Shell.Services.Auth.FrontComposerGatewayAuthorizationHandler).GetConstructor([
            typeof(Microsoft.AspNetCore.Http.IHttpContextAccessor),
            typeof(Hexalith.FrontComposer.Shell.Services.Auth.CircuitServicesAccessor),
            typeof(Hexalith.FrontComposer.Shell.Services.Auth.FrontComposerUserTokenStore),
        ]).ShouldNotBeNull();
        typeof(ProjectionFallbackRefreshScheduler).GetConstructor([
            typeof(IProjectionConnectionState), typeof(IProjectionPageLoader), typeof(IDispatcher),
            typeof(IState<LoadedPageState>), typeof(IOptionsMonitor<FcShellOptions>),
            typeof(ILogger<ProjectionFallbackRefreshScheduler>),
        ]).ShouldNotBeNull();
        ConstructorInfo constructor = typeof(LoadPageEffects).GetConstructor([
            typeof(IState<LoadedPageState>), typeof(IProjectionPageLoader), typeof(ILogger<LoadPageEffects>),
            typeof(IOptionsMonitor<FcShellOptions>), typeof(TimeProvider),
            typeof(IStringLocalizer<FcShellResources>),
        ]).ShouldNotBeNull();
        ParameterInfo[] parameters = constructor.GetParameters();
        AssertOptionalNullDefault(parameters[4], "timeProvider");
        AssertOptionalNullDefault(parameters[5], "localizer");
    }

    [Fact]
    public void PublishedContextAwarePageEffectsConstructorRetainsNamedArguments()
    {
        ConstructorInfo constructor = typeof(LoadPageEffects).GetConstructor([
            typeof(IState<LoadedPageState>), typeof(IProjectionPageLoader), typeof(ILogger<LoadPageEffects>),
            typeof(IOptionsMonitor<FcShellOptions>), typeof(TimeProvider),
            typeof(IStringLocalizer<FcShellResources>), typeof(IUserContextAccessor),
        ]).ShouldNotBeNull();
        ParameterInfo[] parameters = constructor.GetParameters();
        AssertOptionalNullDefault(parameters[4], "timeProvider");
        AssertOptionalNullDefault(parameters[5], "localizer");
        parameters[6].Name.ShouldBe("userContextAccessor");
        parameters[6].IsOptional.ShouldBeFalse();
        parameters[6].HasDefaultValue.ShouldBeFalse();
    }

    [Fact]
    public async Task PageEffectsRetainLegacyAndNamedContextSourceCalls()
    {
        IState<LoadedPageState> state = Substitute.For<IState<LoadedPageState>>();
        state.Value.Returns(new LoadedPageState());
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(),
            Arg.Any<IImmutableDictionary<string, string>>(), Arg.Any<string?>(), Arg.Any<bool>(),
            Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ProjectionPageResult([], 0, null)));
        ILogger<LoadPageEffects> logger = NullLogger<LoadPageEffects>.Instance;
        IOptionsMonitor<FcShellOptions> options = Substitute.For<IOptionsMonitor<FcShellOptions>>();
        options.CurrentValue.Returns(new FcShellOptions());
        IStringLocalizer<FcShellResources> localizer = Substitute.For<IStringLocalizer<FcShellResources>>();
        IUserContextAccessor identity = Substitute.For<IUserContextAccessor>();
        identity.TenantId.Returns("acme");
        identity.UserId.Returns("user-1");
        (LoadPageEffects Effect, bool HasContext)[] calls =
        [
            (new LoadPageEffects(state, loader, logger, options), false),
            (new LoadPageEffects(state, loader, logger, options, null), false),
            (new LoadPageEffects(state, loader, logger, options, localizer: localizer), false),
            (new LoadPageEffects(state, loader, logger, options, TimeProvider.System, localizer), false),
            (new LoadPageEffects(state, loader, logger, options, userContextAccessor: null), false),
            (new LoadPageEffects(state, loader, logger, options, userContextAccessor: identity), true),
            (new LoadPageEffects(state, loader, logger, options, TimeProvider.System, userContextAccessor: identity), true),
            (new LoadPageEffects(state, loader, logger, options, localizer: localizer, userContextAccessor: identity), true),
        ];

        foreach ((LoadPageEffects effect, bool hasContext) in calls)
        {
            IDispatcher dispatcher = Substitute.For<IDispatcher>();
            LoadPageAction action = CreateScopedPageLoadAction();

            await effect.HandleLoadPageAsync(action, dispatcher).ConfigureAwait(true);

            if (hasContext)
            {
                dispatcher.Received(1).Dispatch(Arg.Is<LoadPageSucceededAction>(result => result.Completion == action.Completion));
                dispatcher.DidNotReceive().Dispatch(Arg.Any<LoadPageCancelledAction>());
            }
            else
            {
                dispatcher.Received(1).Dispatch(Arg.Is<LoadPageCancelledAction>(result => result.Completion == action.Completion));
                dispatcher.DidNotReceive().Dispatch(Arg.Any<LoadPageSucceededAction>());
            }
        }
    }

    [Fact]
    public async Task NamedPageEffectsDependenciesPreserveSuppliedClockAndLocalization()
    {
        const int ElapsedMilliseconds = 317;
        const string LocalizedMessage = "Localized schema update";
        IState<LoadedPageState> state = Substitute.For<IState<LoadedPageState>>();
        state.Value.Returns(new LoadedPageState());
        IOptionsMonitor<FcShellOptions> options = Substitute.For<IOptionsMonitor<FcShellOptions>>();
        options.CurrentValue.Returns(new FcShellOptions());
        IUserContextAccessor identity = Substitute.For<IUserContextAccessor>();
        identity.TenantId.Returns("acme");
        identity.UserId.Returns("user-1");
        FakeTimeProvider time = new();
        IStringLocalizer<FcShellResources> localizer = Substitute.For<IStringLocalizer<FcShellResources>>();
        localizer["SectionUpdatingText"].Returns(new LocalizedString("SectionUpdatingText", LocalizedMessage));
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(),
            Arg.Any<IImmutableDictionary<string, string>>(), Arg.Any<string?>(), Arg.Any<bool>(),
            Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(
                _ =>
                {
                    time.Advance(TimeSpan.FromMilliseconds(ElapsedMilliseconds));
                    return Task.FromResult(new ProjectionPageResult([], 0, null));
                },
                _ => Task.FromException<ProjectionPageResult>(new ProjectionSchemaMismatchException("OrdersProjection")));
        IDispatcher dispatcher = Substitute.For<IDispatcher>();
        LoadPageEffects timed = new(state, loader, NullLogger<LoadPageEffects>.Instance, options,
            timeProvider: time, userContextAccessor: identity);
        LoadPageEffects localized = new(state, loader, NullLogger<LoadPageEffects>.Instance, options,
            localizer: localizer, userContextAccessor: identity);

        await timed.HandleLoadPageAsync(CreateScopedPageLoadAction(), dispatcher).ConfigureAwait(true);
        await localized.HandleLoadPageAsync(CreateScopedPageLoadAction(), dispatcher).ConfigureAwait(true);

        dispatcher.Received(1).Dispatch(Arg.Is<LoadPageSucceededAction>(result => result.ElapsedMs == ElapsedMilliseconds));
        dispatcher.Received(1).Dispatch(Arg.Is<LoadPageFailedAction>(result => result.ErrorMessage == LocalizedMessage));
    }

    [Fact]
    public async Task ShellActivationWithoutCustomContextFailsClosedForScopedPageOrigin()
    {
        IState<LoadedPageState> state = Substitute.For<IState<LoadedPageState>>();
        state.Value.Returns(new LoadedPageState());
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        IServiceCollection services = new ServiceCollection();
        _ = services.AddSingleton(state);
        _ = services.AddSingleton(loader);
        _ = services.AddHexalithFrontComposer();
        await using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<IUserContextAccessor>().ShouldBeOfType<NullUserContextAccessor>();
        LoadPageEffects effects = scope.ServiceProvider.GetRequiredService<LoadPageEffects>();
        IDispatcher dispatcher = Substitute.For<IDispatcher>();
        LoadPageAction action = CreateScopedPageLoadAction();

        await effects.HandleLoadPageAsync(action, dispatcher).ConfigureAwait(true);

        loader.ReceivedCalls().ShouldBeEmpty();
        dispatcher.Received(1).Dispatch(Arg.Is<LoadPageCancelledAction>(result => result.Completion == action.Completion));
        dispatcher.DidNotReceive().Dispatch(Arg.Any<LoadPageSucceededAction>());
        dispatcher.DidNotReceive().Dispatch(Arg.Any<LoadPageFailedAction>());
    }

    [Theory]
    [InlineData(false, null, false)]
    [InlineData(true, null, false)]
    [InlineData(false, ServiceLifetime.Scoped, false)]
    [InlineData(false, ServiceLifetime.Singleton, false)]
    [InlineData(false, ServiceLifetime.Transient, false)]
    [InlineData(false, null, true)]
    [InlineData(true, ServiceLifetime.Scoped, true)]
    public async Task ShellActivationPreservesPageOriginValidationWithOptionalLocalization(
        bool useLocalization, ServiceLifetime? registeredLifetime, bool addKeyedService)
    {
        IState<LoadedPageState> state = Substitute.For<IState<LoadedPageState>>();
        state.Value.Returns(new LoadedPageState());
        IUserContextAccessor identity = Substitute.For<IUserContextAccessor>();
        identity.TenantId.Returns("acme");
        identity.UserId.Returns("user-1");
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(),
            Arg.Any<IImmutableDictionary<string, string>>(), Arg.Any<string?>(), Arg.Any<bool>(),
            Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ProjectionPageResult([], 0, null)));
        IServiceCollection services = new ServiceCollection();
        _ = services.AddSingleton(state);
        _ = services.AddSingleton(identity);
        _ = services.AddSingleton(loader);
        if (useLocalization)
        {
            _ = services.AddLocalization();
        }
        if (registeredLifetime is { } lifetime)
        {
            services.Add(new ServiceDescriptor(typeof(LoadPageEffects), typeof(LoadPageEffects), lifetime));
        }
        LoadPageEffects keyedEffects = CreateEffects(state, loader, identity);
        if (addKeyedService)
        {
            _ = services.AddKeyedSingleton("custom", keyedEffects);
        }
        for (int initialization = 0; initialization < 2; initialization++)
        {
            _ = services.AddHexalithFrontComposer();
            ServiceDescriptor registration = services.Where(static descriptor =>
                descriptor.ServiceType == typeof(LoadPageEffects) && !descriptor.IsKeyedService).ShouldHaveSingleItem();
            registration.Lifetime.ShouldBe(registeredLifetime ?? ServiceLifetime.Scoped);
            services.Count(static descriptor => descriptor.ServiceType == typeof(LoadPageEffects) && descriptor.IsKeyedService)
                .ShouldBe(addKeyedService ? 1 : 0);
        }
        await using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();
        LoadPageEffects effects = scope.ServiceProvider.GetRequiredService<LoadPageEffects>();
        if (addKeyedService)
        {
            scope.ServiceProvider.GetRequiredKeyedService<LoadPageEffects>("custom").ShouldBeSameAs(keyedEffects);
        }
        IDispatcher dispatcher = Substitute.For<IDispatcher>();
        LoadPageAction action = new("acme:OrdersProjection", 0, 20, ImmutableDictionary<string, string>.Empty,
            null, false, null, new TaskCompletionSource<object>(), TestContext.Current.CancellationToken)
        {
            OriginTenantId = "acme",
            OriginUserId = "user-1",
        };

        await effects.HandleLoadPageAsync(action, dispatcher).ConfigureAwait(true);
        dispatcher.Received().Dispatch(Arg.Is<LoadPageSucceededAction>(result => result.ViewKey == action.ViewKey));

        dispatcher.ClearReceivedCalls();
        TaskCompletionSource<ProjectionPageResult> heldRead = new(TaskCreationOptions.RunContinuationsAsynchronously);
        loader.LoadPageAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(),
            Arg.Any<IImmutableDictionary<string, string>>(), Arg.Any<string?>(), Arg.Any<bool>(),
            Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(heldRead.Task);
        Task pending = effects.HandleLoadPageAsync(action with { Completion = new TaskCompletionSource<object>() }, dispatcher);
        pending.IsCompleted.ShouldBeFalse();
        identity.UserId.Returns("user-2");
        heldRead.SetResult(new ProjectionPageResult(["stale"], 1, null));
        await pending.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken).ConfigureAwait(true);
        dispatcher.Received().Dispatch(Arg.Any<LoadPageCancelledAction>());
        dispatcher.DidNotReceive().Dispatch(Arg.Any<LoadPageSucceededAction>());

        dispatcher.ClearReceivedCalls();
        loader.ClearReceivedCalls();
        await effects.HandleLoadPageAsync(action with { Completion = new TaskCompletionSource<object>() }, dispatcher)
            .ConfigureAwait(true);
        dispatcher.Received().Dispatch(Arg.Any<LoadPageCancelledAction>());
        await loader.DidNotReceiveWithAnyArgs().LoadPageAsync(default!, default, default, default!,
            default, default, default, TestContext.Current.CancellationToken).ConfigureAwait(true);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ShellInitializationPreservesCustomFactoryOrInstanceAndKeyedServices(bool useFactory)
    {
        IState<LoadedPageState> state = Substitute.For<IState<LoadedPageState>>();
        IProjectionPageLoader loader = Substitute.For<IProjectionPageLoader>();
        IUserContextAccessor identity = Substitute.For<IUserContextAccessor>();
        LoadPageEffects custom = CreateEffects(state, loader, identity);
        LoadPageEffects keyed = CreateEffects(state, loader, identity);
        ServiceDescriptor customRegistration = useFactory
            ? ServiceDescriptor.Scoped<LoadPageEffects>(_ => custom)
            : ServiceDescriptor.Singleton(custom);
        IServiceCollection services = new ServiceCollection();
        _ = services.AddScoped<LoadPageEffects>();
        services.Add(customRegistration);
        _ = services.AddKeyedSingleton("custom", keyed);

        for (int initialization = 0; initialization < 2; initialization++)
        {
            _ = services.AddHexalithFrontComposer();
            services.Where(static descriptor => descriptor.ServiceType == typeof(LoadPageEffects) && !descriptor.IsKeyedService)
                .ShouldHaveSingleItem().ShouldBeSameAs(customRegistration);
            services.Count(static descriptor => descriptor.ServiceType == typeof(LoadPageEffects) && descriptor.IsKeyedService)
                .ShouldBe(1);
        }
        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<LoadPageEffects>().ShouldBeSameAs(custom);
        scope.ServiceProvider.GetRequiredKeyedService<LoadPageEffects>("custom").ShouldBeSameAs(keyed);
    }

    private static void AssertOptionalNullDefault(ParameterInfo parameter, string name)
    {
        parameter.Name.ShouldBe(name);
        parameter.IsOptional.ShouldBeTrue();
        parameter.HasDefaultValue.ShouldBeTrue();
        parameter.DefaultValue.ShouldBeNull();
    }

    private static LoadPageAction CreateScopedPageLoadAction() =>
        new("acme:OrdersProjection", 0, 20, ImmutableDictionary<string, string>.Empty,
            null, false, null, new TaskCompletionSource<object>(), TestContext.Current.CancellationToken)
        {
            OriginTenantId = "acme",
            OriginUserId = "user-1",
        };

    private static LoadPageEffects CreateEffects(
        IState<LoadedPageState> state, IProjectionPageLoader loader, IUserContextAccessor identity)
    {
        IOptionsMonitor<FcShellOptions> options = Substitute.For<IOptionsMonitor<FcShellOptions>>();
        options.CurrentValue.Returns(new FcShellOptions());
        return new LoadPageEffects(state, loader, NullLogger<LoadPageEffects>.Instance, options, null, null, identity);
    }
}
