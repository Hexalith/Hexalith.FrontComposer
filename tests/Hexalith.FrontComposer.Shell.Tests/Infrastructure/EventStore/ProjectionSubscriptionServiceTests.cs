using System.Diagnostics;
using System.Net;
using System.Runtime.CompilerServices;
using System.Security.Claims;

using Fluxor;

using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.Badges;
using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Infrastructure.EventStore;
using Hexalith.FrontComposer.Shell.Infrastructure.ProjectionConnection;
using Hexalith.FrontComposer.Shell.Infrastructure.Telemetry;
using Hexalith.FrontComposer.Shell.Infrastructure.Tenancy;
using Hexalith.FrontComposer.Shell.Options;
using Hexalith.FrontComposer.Shell.Services;
using Hexalith.FrontComposer.Shell.Services.Auth;
using Hexalith.FrontComposer.Shell.State.Navigation;
using Hexalith.FrontComposer.Shell.State.PendingCommands;
using Hexalith.FrontComposer.Shell.State.ProjectionConnection;
using Hexalith.FrontComposer.Shell.State.ReconnectionReconciliation;
using Hexalith.FrontComposer.Shell.Tests.Infrastructure.Telemetry;

using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Connections.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Infrastructure.EventStore;

public sealed class ProjectionSubscriptionServiceTests {
    private static readonly string[] ExpectedRejoinedGroups = ["billing:acme", "orders:acme"];

    [Fact]
    public async Task SubscribeAsync_AfterDispose_ThrowsObjectDisposedException() {
        // Story 11.21 CA1513 — pin fail-closed post-dispose SubscribeAsync (mirrors McpLifecycleStoreDisposalTests).
        FakeProjectionHubConnection connection = new();
        TestNotifier notifier = new();
        ProjectionSubscriptionService sut = Create(connection, notifier);
        await sut.DisposeAsync();

        ObjectDisposedException disposed = await Should.ThrowAsync<ObjectDisposedException>(
            () => sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken));
        disposed.ObjectName.ShouldBe(nameof(ProjectionSubscriptionService));
        disposed.Message.ShouldBe(new ObjectDisposedException(nameof(ProjectionSubscriptionService)).Message);
    }

    [Fact]
    public async Task Subscribe_CommitsActiveGroupOnlyAfterJoinSucceeds_AndNotifiesOnNudge() {
        FakeProjectionHubConnection connection = new();
        TestNotifier notifier = new();
        ProjectionSubscriptionService sut = Create(connection, notifier);

        await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
        await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
        await connection.RaiseAsync("orders", "acme");

        connection.StartCount.ShouldBe(1);
        connection.JoinedGroups.ShouldBe(["orders:acme"]);
        notifier.Changed.ShouldBe(["orders"]);
    }

    [Fact]
    public async Task SubscribeScoped_JoinsScopedGroup() {
        FakeProjectionHubConnection connection = new();
        TestNotifier notifier = new();
        ProjectionSubscriptionService sut = Create(connection, notifier);

        await sut.SubscribeAsync("orders", "acme", "conv-1", TestContext.Current.CancellationToken);

        connection.JoinedGroups.ShouldBe(["orders:acme:conv-1"]);
    }

    [Fact]
    public async Task SubscribeScoped_NullScope_JoinsTenantWideGroup() {
        FakeProjectionHubConnection connection = new();
        TestNotifier notifier = new();
        ProjectionSubscriptionService sut = Create(connection, notifier);

        await sut.SubscribeAsync("orders", "acme", null, TestContext.Current.CancellationToken);

        connection.JoinedGroups.ShouldBe(["orders:acme"]);
    }

    [Fact]
    public async Task SubscribeScoped_AndTenantWide_AreIndependentGroups() {
        FakeProjectionHubConnection connection = new();
        TestNotifier notifier = new();
        ProjectionSubscriptionService sut = Create(connection, notifier);

        await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
        await sut.SubscribeAsync("orders", "acme", "conv-1", TestContext.Current.CancellationToken);

        connection.JoinedGroups.ShouldBe(["orders:acme", "orders:acme:conv-1"]);
    }

    [Fact]
    public async Task UnsubscribeScoped_LeavesScopedGroup() {
        FakeProjectionHubConnection connection = new();
        TestNotifier notifier = new();
        ProjectionSubscriptionService sut = Create(connection, notifier);

        await sut.SubscribeAsync("orders", "acme", "conv-1", TestContext.Current.CancellationToken);
        await sut.UnsubscribeAsync("orders", "acme", "conv-1", TestContext.Current.CancellationToken);

        connection.LeftGroups.ShouldBe(["orders:acme:conv-1"]);
    }

    [Fact]
    public async Task Reconnect_RejoinsScopedGroupCarryingScope() {
        FakeProjectionHubConnection connection = new();
        TestNotifier notifier = new();
        ProjectionSubscriptionService sut = Create(connection, notifier);

        await sut.SubscribeAsync("orders", "acme", "conv-1", TestContext.Current.CancellationToken);
        await connection.RaiseStateAsync(new ProjectionHubConnectionStateChanged(ProjectionHubConnectionState.Reconnected));

        // Joined once on subscribe and once on reconnect rejoin — the scope survives reconnect.
        connection.JoinedGroups.ShouldBe(["orders:acme:conv-1", "orders:acme:conv-1"]);
    }

    [Fact]
    public async Task Closed_WithFallbackEnabled_RestartsAndRejoinsActiveGroups() {
        FakeProjectionHubConnection connection = new();
        TestNotifier notifier = new();
        TestProjectionConnectionState state = new();
        TestRefreshScheduler refresh = new();
        FcShellOptions shellOptions = new() { ProjectionFallbackPollingIntervalSeconds = 15 };
        ProjectionFallbackPollingDriver fallbackDriver = new(
            state,
            refresh,
            new TestOptionsMonitor(shellOptions),
            NullLogger<ProjectionFallbackPollingDriver>.Instance);
        ProjectionSubscriptionService sut = new(
            global::Microsoft.Extensions.Options.Options.Create(new EventStoreOptions {
                BaseAddress = new Uri("https://eventstore.test"),
                RequireAccessToken = false,
                ProjectionChangesHubPath = "/hubs/projection-changes",
            }),
            new FakeProjectionHubConnectionFactory(connection, "https://eventstore.test/hubs/projection-changes"),
            state,
            refresh,
            notifier,
            NullLogger<ProjectionSubscriptionService>.Instance,
            fallbackDriver: fallbackDriver,
            shellOptions: global::Microsoft.Extensions.Options.Options.Create(shellOptions),
            userContextAccessor: new MutableUserContextAccessor("acme", "user-1"));

        try {
            await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
            connection.JoinedGroups.Clear();

            await connection.RaiseStateAsync(new ProjectionHubConnectionStateChanged(
                ProjectionHubConnectionState.Closed,
                new IOException("transport")));

            connection.StartCount.ShouldBe(2);
            connection.JoinedGroups.ShouldBe(["orders:acme"]);
            state.Current.Status.ShouldBe(ProjectionConnectionStatus.Connected);
        }
        finally {
            await sut.DisposeAsync().ConfigureAwait(true);
        }
    }

    [Fact]
    public async Task Subscribe_CloseAfterJoinBeforePublication_RestartsAndRejoinsRetainedGroup() {
        FakeProjectionHubConnection connection = new();
        TestProjectionConnectionState state = new();
        TestRefreshScheduler refresh = new();
        FcShellOptions shellOptions = new() { ProjectionFallbackPollingIntervalSeconds = 15 };
        ProjectionFallbackPollingDriver fallbackDriver = new(
            state,
            refresh,
            new TestOptionsMonitor(shellOptions),
            NullLogger<ProjectionFallbackPollingDriver>.Instance);
        ProjectionSubscriptionService sut = new(
            global::Microsoft.Extensions.Options.Options.Create(new EventStoreOptions {
                BaseAddress = new Uri("https://eventstore.test"),
                ProjectionChangesHubPath = "/hubs/projection-changes",
                RequireAccessToken = false,
            }),
            new FakeProjectionHubConnectionFactory(connection, "https://eventstore.test/hubs/projection-changes"),
            state,
            refresh,
            new TestNotifier(),
            NullLogger<ProjectionSubscriptionService>.Instance,
            fallbackDriver: fallbackDriver,
            shellOptions: global::Microsoft.Extensions.Options.Options.Create(shellOptions),
            userContextAccessor: new MutableUserContextAccessor("acme", "user-1"));
        Task? closeAfterJoin = null;
        connection.JoinCompleted = () => {
            connection.JoinCompleted = null;
            return closeAfterJoin = connection.RaiseStateAsync(new ProjectionHubConnectionStateChanged(ProjectionHubConnectionState.Closed));
        };

        try {
            await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
            // A successful restart can already rejoin and replace the fake's last callback.
            // Keep the original close/restart task owned by this subscription attempt.
            await closeAfterJoin!.ConfigureAwait(true);

            connection.StartCount.ShouldBe(2);
            connection.JoinedGroups.ShouldBe(["orders:acme", "orders:acme"]);
            state.Current.Status.ShouldBe(ProjectionConnectionStatus.Connected);
        }
        finally {
            await sut.DisposeAsync().ConfigureAwait(true);
        }
    }

    [Fact]
    public async Task Subscribe_ReconnectingDuringJoin_RetainsGroupForReconnectEpoch() {
        FakeProjectionHubConnection connection = new();
        ProjectionSubscriptionService sut = Create(connection, new TestNotifier());
        connection.JoinStarting = () => {
            connection.JoinStarting = null;
            return connection.RaiseStateAsync(new ProjectionHubConnectionStateChanged(ProjectionHubConnectionState.Reconnecting));
        };

        try {
            await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
            connection.StartCount.ShouldBe(1);

            await connection.RaiseStateAsync(new ProjectionHubConnectionStateChanged(ProjectionHubConnectionState.Reconnected));

            connection.JoinedGroups.ShouldBe(["orders:acme", "orders:acme"]);
        }
        finally {
            await sut.DisposeAsync().ConfigureAwait(true);
        }
    }

    [Fact]
    public async Task Subscribe_DuringAutomaticReconnect_DoesNotStartAndJoinsNewGroupInEpoch() {
        FakeProjectionHubConnection connection = new();
        ProjectionSubscriptionService sut = Create(connection, new TestNotifier());
        try {
            await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
            await connection.RaiseStateAsync(new ProjectionHubConnectionStateChanged(ProjectionHubConnectionState.Reconnecting));
            connection.JoinedGroups.Clear();

            await sut.SubscribeAsync("billing", "acme", TestContext.Current.CancellationToken);

            connection.StartCount.ShouldBe(1);
            connection.JoinedGroups.ShouldBeEmpty();
            await connection.RaiseStateAsync(new ProjectionHubConnectionStateChanged(ProjectionHubConnectionState.Reconnected));

            // The rejoin sweep's ordering is not the contract under test; both groups must rejoin.
            connection.JoinedGroups.ShouldBe(["billing:acme", "orders:acme"], ignoreOrder: true);
        }
        finally {
            await sut.DisposeAsync().ConfigureAwait(true);
        }
    }

    [Fact]
    public async Task Closed_RestartTimeoutDuringBackoff_BeginsAnotherAttempt() {
        FakeTimeProvider time = new(new DateTimeOffset(2026, 8, 27, 12, 0, 0, TimeSpan.Zero));
        FakeProjectionHubConnection connection = new();
        TestProjectionConnectionState state = new();
        TestRefreshScheduler refresh = new();
        FcShellOptions shellOptions = new() { ProjectionFallbackPollingIntervalSeconds = 15 };
        ProjectionFallbackPollingDriver fallbackDriver = new(
            state,
            refresh,
            new TestOptionsMonitor(shellOptions),
            NullLogger<ProjectionFallbackPollingDriver>.Instance);
        ProjectionSubscriptionService sut = new(
            global::Microsoft.Extensions.Options.Options.Create(new EventStoreOptions {
                BaseAddress = new Uri("https://eventstore.test"),
                ProjectionChangesHubPath = "/hubs/projection-changes",
                RequireAccessToken = false,
            }),
            new FakeProjectionHubConnectionFactory(connection, "https://eventstore.test/hubs/projection-changes"),
            state,
            refresh,
            new TestNotifier(),
            NullLogger<ProjectionSubscriptionService>.Instance,
            fallbackDriver: fallbackDriver,
            shellOptions: global::Microsoft.Extensions.Options.Options.Create(shellOptions),
            timeProvider: time,
            userContextAccessor: new MutableUserContextAccessor("acme", "user-1"));
        await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
        TaskCompletionSource failedAttempt = new(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.StartOverride = async token => {
            await Task.Delay(TimeSpan.FromSeconds(9.5), time, token).ConfigureAwait(false);
            _ = failedAttempt.TrySetResult();
            throw new IOException("transient");
        };

        Task closed = connection.RaiseStateAsync(new ProjectionHubConnectionStateChanged(ProjectionHubConnectionState.Closed));
        time.Advance(TimeSpan.FromSeconds(9.5));
        await failedAttempt.Task.WaitAsync(TestContext.Current.CancellationToken);
        connection.StartOverride = null;
        time.Advance(TimeSpan.FromSeconds(0.5));
        await closed.WaitAsync(TestContext.Current.CancellationToken);

        connection.StartCount.ShouldBe(3);
        state.Current.Status.ShouldBe(ProjectionConnectionStatus.Connected);
        await sut.DisposeAsync().ConfigureAwait(true);
    }

    [Fact]
    public async Task Unsubscribe_OfNeverJoinedPendingGroup_DoesNotLeaveOnTheWireAndAllowsResubscribe() {
        FakeProjectionHubConnection connection = new();
        TestNotifier notifier = new();
        TestProjectionConnectionState state = new();
        TestRefreshScheduler refresh = new();
        ProjectionSubscriptionService sut = new(
            global::Microsoft.Extensions.Options.Options.Create(new EventStoreOptions {
                BaseAddress = new Uri("https://eventstore.test"),
                RequireAccessToken = false,
                ProjectionChangesHubPath = "/hubs/projection-changes",
            }),
            new FakeProjectionHubConnectionFactory(connection, "https://eventstore.test/hubs/projection-changes"),
            state,
            refresh,
            notifier,
            NullLogger<ProjectionSubscriptionService>.Instance,
            userContextAccessor: new MutableUserContextAccessor("acme", "user-1"));

        try {
            // SignalR owns an automatic reconnect, so the group is retained without a wire join.
            await connection.RaiseStateAsync(new ProjectionHubConnectionStateChanged(
                ProjectionHubConnectionState.Reconnecting,
                new IOException("transport")));

            await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
            connection.JoinedGroups.ShouldBeEmpty();

            // LeaveGroup on the inactive connection would throw and strand the key forever.
            await sut.UnsubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
            connection.LeftGroups.ShouldBeEmpty();

            // The key was released, so a later subscribe genuinely joins instead of no-oping.
            await connection.RaiseStateAsync(new ProjectionHubConnectionStateChanged(
                ProjectionHubConnectionState.Closed,
                new IOException("transport")));
            await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
            connection.JoinedGroups.ShouldBe(["orders:acme"]);
        }
        finally {
            await sut.DisposeAsync();
        }
    }

    [Fact]
    public async Task Subscribe_AfterReconnectNeverLanded_RetriesTheJoinInsteadOfReportingSuccess() {
        FakeProjectionHubConnection connection = new();
        TestNotifier notifier = new();
        TestProjectionConnectionState state = new();
        TestRefreshScheduler refresh = new();
        ProjectionSubscriptionService sut = new(
            global::Microsoft.Extensions.Options.Options.Create(new EventStoreOptions {
                BaseAddress = new Uri("https://eventstore.test"),
                RequireAccessToken = false,
                ProjectionChangesHubPath = "/hubs/projection-changes",
            }),
            new FakeProjectionHubConnectionFactory(connection, "https://eventstore.test/hubs/projection-changes"),
            state,
            refresh,
            notifier,
            NullLogger<ProjectionSubscriptionService>.Instance,
            userContextAccessor: new MutableUserContextAccessor("acme", "user-1"));

        try {
            await connection.RaiseStateAsync(new ProjectionHubConnectionStateChanged(
                ProjectionHubConnectionState.Reconnecting,
                new IOException("transport")));

            await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
            connection.JoinedGroups.ShouldBeEmpty();

            // The reconnect exhausted; with no restart path the group would stay Pending forever.
            await connection.RaiseStateAsync(new ProjectionHubConnectionStateChanged(
                ProjectionHubConnectionState.Closed,
                new IOException("transport")));

            await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
            connection.JoinedGroups.ShouldBe(["orders:acme"]);
        }
        finally {
            await sut.DisposeAsync();
        }
    }

    [Fact]
    public async Task Closed_WithFallbackDisabled_DoesNotRestart() {
        FakeProjectionHubConnection connection = new();
        TestNotifier notifier = new();
        FakeTimeProvider time = new();
        using ProjectionConnectionStateService state = new(time, NullLogger<ProjectionConnectionStateService>.Instance);
        TestRefreshScheduler refresh = new();
        FcShellOptions shellOptions = new() { ProjectionFallbackPollingIntervalSeconds = 0 };
        ProjectionFallbackPollingDriver fallbackDriver = new(
            state,
            refresh,
            new TestOptionsMonitor(shellOptions),
            NullLogger<ProjectionFallbackPollingDriver>.Instance,
            time);
        ProjectionSubscriptionService sut = new(
            global::Microsoft.Extensions.Options.Options.Create(new EventStoreOptions {
                BaseAddress = new Uri("https://eventstore.test"),
                RequireAccessToken = false,
                ProjectionChangesHubPath = "/hubs/projection-changes",
            }),
            new FakeProjectionHubConnectionFactory(connection, "https://eventstore.test/hubs/projection-changes"),
            state,
            refresh,
            notifier,
            NullLogger<ProjectionSubscriptionService>.Instance,
            fallbackDriver: fallbackDriver,
            shellOptions: global::Microsoft.Extensions.Options.Options.Create(shellOptions),
            userContextAccessor: new MutableUserContextAccessor("acme", "user-1"),
            timeProvider: time);

        try {
            await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
            connection.JoinedGroups.Clear();

            ProjectionHubConnectionStateChanged closed = new(ProjectionHubConnectionState.Closed, new IOException("transport"));
            await connection.RaiseStateAsync(closed);
            await connection.RaiseStateAsync(closed);
            time.Advance(TimeSpan.FromMinutes(1));

            refresh.FallbackCalls.ShouldBe(0);
            connection.StartCount.ShouldBe(1);
            connection.JoinedGroups.ShouldBeEmpty();
            state.Current.Status.ShouldBe(ProjectionConnectionStatus.Disconnected);
        }
        finally {
            await sut.DisposeAsync().ConfigureAwait(true);
        }
    }

    [Fact]
    public async Task Subscribe_CapturesCircuitTokenProvider_ForSignalRReconnectAfterCircuitContextClears() {
        DateTimeOffset now = new(2026, 7, 5, 12, 0, 0, TimeSpan.Zero);
        FrontComposerUserTokenStore store = new(new FixedTimeProvider(now));
        FrontComposerTokenSession session = new("session-1", "user-1", "acme");
        store.Set(session, "stored-token", now.AddMinutes(5));
        CircuitServicesAccessor circuitServices = new() {
            Services = new ServiceCollection()
                .AddScoped<AuthenticationStateProvider>(_ => new StubAuthenticationStateProvider(
                    new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "user-1"), new Claim(FrontComposerTokenSession.ClaimType, "session-1"), new Claim("tenant_id", "acme")], "Test"))))
                .BuildServiceProvider(),
        };
        FrontComposerAuthenticationOptions authOptions = new();
        authOptions.CustomBrokered.Enabled = true;
        authOptions.UserClaimTypes.Add("sub");
        authOptions.TenantClaimTypes.Add("tenant_id");
        FrontComposerAccessTokenProvider tokenProvider = new(
            new HttpContextAccessor(),
            circuitServices,
            store,
            global::Microsoft.Extensions.Options.Options.Create(authOptions),
            NullLogger<FrontComposerAccessTokenProvider>.Instance);
        FakeProjectionHubConnection connection = new();
        ProjectionSubscriptionService sut = new(
            global::Microsoft.Extensions.Options.Options.Create(new EventStoreOptions {
                BaseAddress = new Uri("https://eventstore.test"),
                RequireAccessToken = true,
                ProjectionChangesHubPath = "/hubs/projection-changes",
                AccessTokenProvider = tokenProvider.GetAccessTokenAsync,
            }),
            new FakeProjectionHubConnectionFactory(connection, "https://eventstore.test/hubs/projection-changes"),
            new TestProjectionConnectionState(),
            new TestRefreshScheduler(),
            new TestNotifier(),
            NullLogger<ProjectionSubscriptionService>.Instance,
            frontComposerAccessTokenProvider: tokenProvider,
            userContextAccessor: new MutableUserContextAccessor("acme", "user-1"));
        await using ConfiguredAsyncDisposable subscriptionLifetime = sut.ConfigureAwait(true);
        connection.StartOverride = async _ => {
            string? firstToken = await connection.AccessTokenProvider!(CancellationToken.None).ConfigureAwait(false);
            (firstToken == "stored-token").ShouldBeTrue();
        };

        await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
        store.Set(new FrontComposerTokenSession("session-2", "user-1", "other"), "other-session-token", now.AddMinutes(5));
        circuitServices.Services = null;
        store.Set(session, "rotated-token", now.AddMinutes(5));

        string? token = await connection.AccessTokenProvider!(TestContext.Current.CancellationToken);

        (token == "rotated-token").ShouldBeTrue("SignalR reconnect must fetch the fresh token for its original session");
        store.Remove(session);
        _ = await Should.ThrowAsync<FrontComposerAuthenticationException>(() => connection.AccessTokenProvider!(TestContext.Current.CancellationToken).AsTask());
    }

    [Fact]
    public async Task OnProjectionChangedDetail_RaisesDetailNotifierOpaquely() {
        FakeProjectionHubConnection connection = new();
        DetailCapturingNotifier notifier = new();
        ProjectionSubscriptionService sut = Create(connection, notifier);

        await sut.SubscribeAsync("orders", "acme", "conv-1", TestContext.Current.CancellationToken);
        ProjectionChangedDetail detail = new(
            "orders",
            "acme",
            "conv-1",
            new Dictionary<string, string> { ["sequence"] = "7", ["state"] = "running" });

        await connection.RaiseDetailAsync(detail);

        ProjectionChangedDetail captured = notifier.Details.ShouldHaveSingleItem();
        captured.GroupScope.ShouldBe("conv-1");
        captured.Metadata["sequence"].ShouldBe("7");
    }

    [Fact]
    public async Task OnProjectionChangedDetail_MalformedRouting_IsIgnored() {
        FakeProjectionHubConnection connection = new();
        DetailCapturingNotifier notifier = new();
        _ = Create(connection, notifier);

        // A colon in projectionType fails routing validation; the detail is dropped, not surfaced.
        await connection.RaiseDetailAsync(new ProjectionChangedDetail(
            "orders:bad", "acme", null, new Dictionary<string, string>()));

        notifier.Details.ShouldBeEmpty();
    }

    [Fact]
    public async Task Subscribe_TenantMismatch_BlocksBeforeStartJoinAndActiveGroupRegistration() {
        FakeProjectionHubConnection connection = new();
        TestNotifier notifier = new();
        MutableUserContextAccessor userContext = new("tenant-a", "user-a");
        TestRefreshScheduler refresh = new();
        TestReconciliationCoordinator reconciliation = new();
        TestPendingPolling pending = new();
        FcShellOptions shellOptions = new() { ProjectionFallbackPollingIntervalSeconds = 1 };
        FakeTimeProvider time = new();
        using ProjectionConnectionStateService state = new(time, NullLogger<ProjectionConnectionStateService>.Instance);
        ProjectionFallbackPollingDriver fallback = new(
            state, refresh, new TestOptionsMonitor(shellOptions), NullLogger<ProjectionFallbackPollingDriver>.Instance, time);
        ProjectionSubscriptionService sut = new(
            global::Microsoft.Extensions.Options.Options.Create(new EventStoreOptions {
                BaseAddress = new Uri("https://eventstore.test"),
                RequireAccessToken = false,
                ProjectionChangesHubPath = "/hubs/projection-changes",
            }),
            new FakeProjectionHubConnectionFactory(connection, "https://eventstore.test/hubs/projection-changes"),
            state,
            refresh,
            notifier,
            NullLogger<ProjectionSubscriptionService>.Instance,
            fallbackDriver: fallback,
            reconciliationCoordinator: reconciliation,
            pendingCommandPolling: pending,
            userContextAccessor: userContext,
            shellOptions: global::Microsoft.Extensions.Options.Options.Create(shellOptions),
            timeProvider: time);

        await using ConfiguredAsyncDisposable subscriptionLifetime = sut.ConfigureAwait(true);

        // A connected circuit should stay connected when a caller attempts a foreign subscription.
        await connection.RaiseStateAsync(new ProjectionHubConnectionStateChanged(ProjectionHubConnectionState.Connected));
        int fallbackCallsBeforeRejection = refresh.FallbackCalls;
        TenantContextException ex = await Should.ThrowAsync<TenantContextException>(
            async () => await sut.SubscribeAsync("orders", "tenant-b", TestContext.Current.CancellationToken).ConfigureAwait(true));

        ex.FailureCategory.ShouldBe(TenantContextFailureCategory.TenantMismatch);
        connection.StartCount.ShouldBe(0);
        connection.JoinedGroups.ShouldBeEmpty();
        await connection.RaiseAsync("orders", "tenant-b");
        time.Advance(TimeSpan.FromSeconds(2));
        state.Current.Status.ShouldBe(ProjectionConnectionStatus.Connected);
        refresh.FallbackCalls.ShouldBe(fallbackCallsBeforeRejection);
        refresh.NudgeRefreshes.ShouldBeEmpty();
        pending.Calls.ShouldBe(0);
        reconciliation.Calls.ShouldBe(0);
        notifier.Changed.ShouldBeEmpty();

        await connection.RaiseStateAsync(new ProjectionHubConnectionStateChanged(ProjectionHubConnectionState.Reconnected));
        reconciliation.Calls.ShouldBe(1);
        refresh.ReconciliationGroupHealth.ShouldNotBeNull().ShouldBeEmpty();
    }

    [Fact]
    public async Task Subscribe_WithoutIdentityAccessor_FailsBeforeConnectionStarts() {
        FakeProjectionHubConnection connection = new();
        ProjectionSubscriptionService sut = new(
            Microsoft.Extensions.Options.Options.Create(new EventStoreOptions {
                BaseAddress = new Uri("https://eventstore.test"),
                RequireAccessToken = false,
            }),
            new FakeProjectionHubConnectionFactory(connection, "https://eventstore.test/hubs/projection-changes"),
            new TestProjectionConnectionState(), new TestRefreshScheduler(), new TestNotifier(),
            NullLogger<ProjectionSubscriptionService>.Instance);

        _ = await Should.ThrowAsync<TenantContextException>(
            async () => await sut.SubscribeAsync("orders", "tenant-a", TestContext.Current.CancellationToken).ConfigureAwait(true)).ConfigureAwait(true);
        connection.StartCount.ShouldBe(0);
        connection.JoinedGroups.ShouldBeEmpty();
    }

    [Fact]
    public async Task Subscribe_QueuedAndStartingUnderOldScope_NeverJoinsAfterSwitch() {
        TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        FakeProjectionHubConnection connection = new() {
            StartOverride = async _ => {
                started.TrySetResult();
                await release.Task.ConfigureAwait(true);
            },
        };
        MutableUserContextAccessor identity = new("tenant-a", "user-a");
        ProjectionSubscriptionService sut = new(
            Microsoft.Extensions.Options.Options.Create(new EventStoreOptions {
                BaseAddress = new Uri("https://eventstore.test"), RequireAccessToken = false,
            }),
            new FakeProjectionHubConnectionFactory(connection, "https://eventstore.test/hubs/projection-changes"),
            new TestProjectionConnectionState(), new TestRefreshScheduler(), new TestNotifier(),
            NullLogger<ProjectionSubscriptionService>.Instance, userContextAccessor: identity);

        Task first = sut.SubscribeAsync("orders", "tenant-a", TestContext.Current.CancellationToken);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken).ConfigureAwait(true);
        Task queued = sut.SubscribeAsync("customers", "tenant-a", TestContext.Current.CancellationToken);
        identity.TenantId = "tenant-b";
        identity.UserId = "user-b";
        release.TrySetResult();

        _ = await Should.ThrowAsync<TenantContextException>(async () => await first.ConfigureAwait(true)).ConfigureAwait(true);
        _ = await Should.ThrowAsync<TenantContextException>(async () => await queued.ConfigureAwait(true)).ConfigureAwait(true);
        connection.JoinedGroups.ShouldBeEmpty();
    }

    [Fact]
    public async Task ScopeSwitch_BlocksOldGroupEvenWhenLeaveFails() {
        FakeProjectionHubConnection connection = new();
        DetailCapturingNotifier notifier = new();
        MutableUserContextAccessor identity = new("tenant-a", "user-a");
        ProjectionSubscriptionService sut = new(
            Microsoft.Extensions.Options.Options.Create(new EventStoreOptions {
                BaseAddress = new Uri("https://eventstore.test"),
                RequireAccessToken = false,
            }),
            new FakeProjectionHubConnectionFactory(connection, "https://eventstore.test/hubs/projection-changes"),
            new TestProjectionConnectionState(), new TestRefreshScheduler(), notifier,
            NullLogger<ProjectionSubscriptionService>.Instance,
            userContextAccessor: identity);
        await sut.SubscribeAsync("orders", "tenant-a", TestContext.Current.CancellationToken);

        identity.TenantId = "tenant-b";
        identity.UserId = "user-b";
        connection.LeaveException = new InvalidOperationException("leave unavailable");
        sut.BlockStaleGroups();
        sut.HasBlockedGroup("orders", "tenant-a").ShouldBeTrue();
        await sut.BlockStaleGroupsAsync();
        await connection.RaiseAsync("orders", "tenant-a");
        await connection.RaiseDetailAsync(new ProjectionChangedDetail(
            "orders", "tenant-a", null, new Dictionary<string, string>()));
        notifier.Changed.ShouldBeEmpty();
        notifier.Details.ShouldBeEmpty();
        sut.HasBlockedGroup("orders", "tenant-a").ShouldBeTrue();
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task RetiredSubscriptionDoesNotDeliverAfterRevalidation(bool detail, bool resubscribe) {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        FakeProjectionHubConnection connection = new();
        DetailCapturingNotifier notifier = new();
        TestRefreshScheduler refresh = new();
        TenantContextSnapshot captured = new("acme", "user-a", IsAuthenticated: true, CorrelationId: "correlation");
        TenantContextResult allowed = TenantContextResult.Success(captured);
        IFrontComposerTenantContextAccessor accessor = Substitute.For<IFrontComposerTenantContextAccessor>();
        _ = accessor.TryGetContext(Arg.Any<string?>(), Arg.Any<string>()).Returns(allowed);
        _ = accessor.Revalidate(Arg.Any<TenantContextSnapshot>(), Arg.Any<string>()).Returns(allowed);
        ProjectionSubscriptionService sut = new(
            accessor,
            Microsoft.Extensions.Options.Options.Create(new EventStoreOptions {
                BaseAddress = new Uri("https://eventstore.test"), RequireAccessToken = false,
            }),
            new FakeProjectionHubConnectionFactory(connection, "https://eventstore.test/hubs/projection-changes"),
            new TestProjectionConnectionState(), refresh, notifier, NullLogger<ProjectionSubscriptionService>.Instance);
        await using ConfiguredAsyncDisposable lifetime = sut.ConfigureAwait(true);
        await sut.SubscribeAsync("orders", "acme", cancellationToken);

        TaskCompletionSource entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using ManualResetEventSlim release = new();
        string operation = detail ? "projection-detail" : "projection-nudge";
        _ = accessor.Revalidate(captured, operation).Returns(_ => {
            entered.TrySetResult();
            release.Wait(cancellationToken);
            return allowed;
        });
        Task notification = Task.Run(() => detail
            ? connection.RaiseDetailAsync(new ProjectionChangedDetail("orders", "acme", null, new Dictionary<string, string>()))
            : connection.RaiseAsync("orders", "acme"), cancellationToken);
        try {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
            await sut.UnsubscribeAsync("orders", "acme", cancellationToken);
            if (resubscribe) {
                await sut.SubscribeAsync("orders", "acme", cancellationToken);
            }
        }
        finally {
            release.Set();
            await notification.ConfigureAwait(true);
        }

        notifier.Changed.ShouldBeEmpty();
        notifier.Details.ShouldBeEmpty();
        refresh.NudgeRefreshes.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(null, "HFC2015")]
    [InlineData("other-tenant", "HFC2019")]
    public async Task ProjectionNudgesRateLimitTenantWarningsAndRevalidateEveryGroup(
        string? changedTenant, string diagnosticId) {
        FakeProjectionHubConnection connection = new();
        DetailCapturingNotifier notifier = new();
        MutableUserContextAccessor identity = new("tenant-a", "user-a");
        TestRefreshScheduler refresh = new();
        CapturingLogger<ProjectionSubscriptionService> logger = new();
        FakeTimeProvider time = new();
        ProjectionSubscriptionService sut = new(
            Microsoft.Extensions.Options.Options.Create(new EventStoreOptions {
                BaseAddress = new Uri("https://eventstore.test"), RequireAccessToken = false,
            }),
            new FakeProjectionHubConnectionFactory(connection, "https://eventstore.test/hubs/projection-changes"),
            new TestProjectionConnectionState(), refresh, notifier, logger,
            userContextAccessor: identity, timeProvider: time);
        await using ConfiguredAsyncDisposable subscriptionLifetime = sut.ConfigureAwait(true);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await sut.SubscribeAsync("orders", "tenant-a", cancellationToken);
        await sut.SubscribeAsync("customers", "tenant-a", cancellationToken);

        identity.TenantId = changedTenant;
        await connection.RaiseAsync("orders", "tenant-a");
        await connection.RaiseAsync("customers", "tenant-a");

        string[] Warnings() => [.. logger.Entries.Where(entry => entry.Message.StartsWith(diagnosticId + ":", StringComparison.Ordinal))
            .Select(entry => entry.Message)];
        Warnings().ShouldHaveSingleItem();
        notifier.Changed.ShouldBeEmpty();
        refresh.NudgeRefreshes.ShouldBeEmpty();
        sut.HasBlockedGroup("orders", "tenant-a").ShouldBeTrue();
        sut.HasBlockedGroup("customers", "tenant-a").ShouldBeTrue();

        time.Advance(TimeSpan.FromSeconds(29));
        await connection.RaiseAsync("customers", "tenant-a");
        Warnings().ShouldHaveSingleItem();
        time.Advance(TimeSpan.FromSeconds(1));
        await connection.RaiseAsync("orders", "tenant-a");
        Warnings().Length.ShouldBe(2);

        // The throttle is specific to nudge callbacks. Interactive subscription failures still log.
        _ = await Should.ThrowAsync<TenantContextException>(() => sut.SubscribeAsync("other", "tenant-a", cancellationToken));
        logger.Entries.ShouldContain(entry => entry.Message.Contains("OperationKind=projection-subscribe", StringComparison.Ordinal));
        identity.TenantId = "tenant-a";
        await connection.RaiseAsync("orders", "tenant-a");
        notifier.Changed.ShouldHaveSingleItem();
        refresh.NudgeRefreshes.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task ScopeSwitch_RemovesStalePendingGroupWithoutLeavingItBlocked() {
        FakeProjectionHubConnection connection = new();
        MutableUserContextAccessor identity = new("tenant-a", "user-a");
        ProjectionSubscriptionService sut = new(
            Microsoft.Extensions.Options.Options.Create(new EventStoreOptions {
                BaseAddress = new Uri("https://eventstore.test"), RequireAccessToken = false,
            }),
            new FakeProjectionHubConnectionFactory(connection, "https://eventstore.test/hubs/projection-changes"),
            new TestProjectionConnectionState(), new TestRefreshScheduler(), new TestNotifier(),
            NullLogger<ProjectionSubscriptionService>.Instance, userContextAccessor: identity);
        await connection.RaiseStateAsync(new ProjectionHubConnectionStateChanged(ProjectionHubConnectionState.Reconnecting));
        await sut.SubscribeAsync("orders", "tenant-a", TestContext.Current.CancellationToken);

        identity.TenantId = "tenant-b";
        sut.BlockStaleGroups();
        sut.HasBlockedGroup("orders", "tenant-a").ShouldBeFalse();
        await sut.BlockStaleGroupsAsync();

        sut.HasBlockedGroup("orders", "tenant-a").ShouldBeFalse();
        connection.JoinedGroups.ShouldBeEmpty();
        connection.LeftGroups.ShouldBeEmpty();
    }

    [Fact]
    public async Task ScopeBoundary_AuthChange_ResetsRealAdmissionGateAndLeavesStaleGroup() {
        FakeProjectionHubConnection connection = new();
        MutableUserContextAccessor identity = new("tenant-a", "user-a");
        ProjectionSubscriptionService subscriptions = new(
            Microsoft.Extensions.Options.Options.Create(new EventStoreOptions {
                BaseAddress = new Uri("https://eventstore.test"), RequireAccessToken = false,
            }),
            new FakeProjectionHubConnectionFactory(connection, "https://eventstore.test/hubs/projection-changes"),
            new TestProjectionConnectionState(), new TestRefreshScheduler(), new TestNotifier(),
            NullLogger<ProjectionSubscriptionService>.Instance, userContextAccessor: identity);
        await subscriptions.SubscribeAsync("orders", "tenant-a", TestContext.Current.CancellationToken);
        connection.JoinedGroups.ShouldBe(["orders:tenant-a"]);

        FrontComposerTenantContextAccessor tenantAccessor = new(
            identity,
            Microsoft.Extensions.Options.Options.Create(new FcShellOptions()),
            NullLogger<FrontComposerTenantContextAccessor>.Instance);
        ValidatedPendingScope validated = new(tenantAccessor);
        PendingCommandStateService pending = new(
            Microsoft.Extensions.Options.Options.Create(new FcShellOptions()),
            Substitute.For<ILifecycleStateService>(), identity, validatedScope: validated);
        CommandExecutionAdmissionGate admissionGate = new(pending, validatedScope: validated);
        using CommandExecutionAdmission heldA = admissionGate.TryAcquire(new CommandExecutionAdmissionRequest("Counter.Create", "Create"));
        heldA.IsAdmitted.ShouldBeTrue();

        using ServiceProvider services = new ServiceCollection().AddSingleton(subscriptions).BuildServiceProvider();
        RaisableAuthenticationStateProvider auth = new();
        using ScopeBoundaryService boundary = new(
            auth, tenantAccessor, Substitute.For<IDispatcher>(), Substitute.For<IScopeReadinessGate>(), pending,
            Substitute.For<INewItemIndicatorStateService>(), Substitute.For<IBadgeCountService>(), admissionGate, services);
        boundary.Start();

        identity.TenantId = "tenant-b";
        identity.UserId = "user-b";
        auth.Raise();

        boundary.Generation.ShouldBe(1);
        boundary.IsCurrent.ShouldBeTrue();
        // A's admission is still held by its form, yet B must not be blocked by it.
        using CommandExecutionAdmission admissionB = admissionGate.TryAcquire(new CommandExecutionAdmissionRequest("Counter.Create", "Create"));
        admissionB.IsAdmitted.ShouldBeTrue();
        connection.LeftGroups.ShouldBe(["orders:tenant-a"]);
        subscriptions.HasBlockedGroup("orders", "tenant-a").ShouldBeFalse();
    }

    [Fact]
    public async Task OnNudge_AfterTenantSwitch_SkipsNotifierRefreshAndPendingPolling() {
        FakeProjectionHubConnection connection = new();
        TestNotifier notifier = new();
        TestRefreshScheduler refresh = new();
        TestPendingPolling pending = new();
        MutableUserContextAccessor userContext = new("tenant-a", "user-a");
        ProjectionSubscriptionService sut = new(
            global::Microsoft.Extensions.Options.Options.Create(new EventStoreOptions {
                BaseAddress = new Uri("https://eventstore.test"),
                RequireAccessToken = false,
                ProjectionChangesHubPath = "/hubs/projection-changes",
            }),
            new FakeProjectionHubConnectionFactory(connection, "https://eventstore.test/hubs/projection-changes"),
            new TestProjectionConnectionState(),
            refresh,
            notifier,
            NullLogger<ProjectionSubscriptionService>.Instance,
            pendingCommandPolling: pending,
            userContextAccessor: userContext,
            shellOptions: global::Microsoft.Extensions.Options.Options.Create(new FcShellOptions()));

        await sut.SubscribeAsync("orders", "tenant-a", TestContext.Current.CancellationToken);
        userContext.TenantId = "tenant-b";

        await connection.RaiseAsync("orders", "tenant-a");

        notifier.Changed.ShouldBeEmpty();
        refresh.NudgeRefreshes.ShouldBeEmpty();
        pending.Calls.ShouldBe(0);
    }

    [Fact]
    public async Task OnNudge_TriggersVisibleLaneRefreshScheduler_WithTenantRoute() {
        FakeProjectionHubConnection connection = new();
        TestNotifier notifier = new();
        TestRefreshScheduler refresh = new();
        ProjectionSubscriptionService sut = Create(connection, notifier, refreshScheduler: refresh);

        await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
        await connection.RaiseAsync("orders", "acme");

        refresh.NudgeRefreshes.ShouldBe([("orders", "acme")]);
    }

    [Fact]
    public async Task Reconnected_RejoinsActiveGroupsExactlyOnce_UsingExistingActiveSet() {
        FakeProjectionHubConnection connection = new();
        TestNotifier notifier = new();
        ProjectionSubscriptionService sut = Create(connection, notifier);

        await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
        connection.JoinedGroups.Clear();

        await connection.RaiseStateAsync(new ProjectionHubConnectionStateChanged(ProjectionHubConnectionState.Reconnected));

        connection.JoinedGroups.ShouldBe(["orders:acme"]);
    }

    [Fact]
    public async Task Reconnected_StartsReconciliationAfterRejoinCompletes() {
        FakeProjectionHubConnection connection = new();
        TestNotifier notifier = new();
        TestReconciliationCoordinator reconciliation = new();
        ProjectionSubscriptionService sut = new(
            global::Microsoft.Extensions.Options.Options.Create(new EventStoreOptions {
                BaseAddress = new Uri("https://eventstore.test"),
                RequireAccessToken = false,
                ProjectionChangesHubPath = "/hubs/projection-changes",
            }),
            new FakeProjectionHubConnectionFactory(connection, "https://eventstore.test/hubs/projection-changes"),
            new TestProjectionConnectionState(),
            new TestRefreshScheduler(),
            notifier,
            NullLogger<ProjectionSubscriptionService>.Instance,
            fallbackDriver: null,
            reconciliation,
            userContextAccessor: new MutableUserContextAccessor("acme", "user-1"));

        await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
        connection.JoinedGroups.Clear();

        await connection.RaiseStateAsync(new ProjectionHubConnectionStateChanged(ProjectionHubConnectionState.Reconnected));

        connection.JoinedGroups.ShouldBe(["orders:acme"]);
        reconciliation.Calls.ShouldBe(1);
    }

    [Fact]
    public async Task Reconnected_AppliesConnectedStateAfterRejoin_PerOrderingContract() {
        // P9 / DN5=a — the observable transition order on Reconnected is: rejoin completes → state
        // applies Connected → reconciliation fires. This locks the ordering contract so adopters
        // observing IProjectionConnectionState transitions cannot see Connected before rejoin.
        FakeProjectionHubConnection connection = new();
        TestNotifier notifier = new();
        TestRefreshScheduler refresh = new();
        TestReconciliationCoordinator reconciliation = new();
        TestProjectionConnectionState state = new();
        ProjectionSubscriptionService sut = new(
            global::Microsoft.Extensions.Options.Options.Create(new EventStoreOptions {
                BaseAddress = new Uri("https://eventstore.test"),
                RequireAccessToken = false,
                ProjectionChangesHubPath = "/hubs/projection-changes",
            }),
            new FakeProjectionHubConnectionFactory(connection, "https://eventstore.test/hubs/projection-changes"),
            state,
            refresh,
            notifier,
            NullLogger<ProjectionSubscriptionService>.Instance,
            fallbackDriver: null,
            reconciliation,
            userContextAccessor: new MutableUserContextAccessor("acme", "user-1"));

        await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
        await sut.SubscribeAsync("billing", "acme", TestContext.Current.CancellationToken);
        connection.JoinedGroups.Clear();

        await connection.RaiseStateAsync(new ProjectionHubConnectionStateChanged(ProjectionHubConnectionState.Reconnected));

        // P49 — multi-group at-most-once join per epoch. Two distinct groups → exactly two joins.
        connection.JoinedGroups.OrderBy(static g => g, StringComparer.Ordinal)
            .ShouldBe(ExpectedRejoinedGroups);
        // DN5=a — Connected applied unconditionally after rejoin completes (here both rejoins
        // succeed; per-group degradation in the failed-rejoin scenario is covered by
        // FailedRejoin_MarksGroupDegraded below).
        state.Current.Status.ShouldBe(ProjectionConnectionStatus.Connected);
        reconciliation.Calls.ShouldBe(1);
    }

    [Fact]
    public async Task InitialStartFailure_SurfacesDisconnectedState_WithoutActiveGroup() {
        FakeProjectionHubConnection connection = new() { StartException = new InvalidOperationException("token expired") };
        TestNotifier notifier = new();
        TestProjectionConnectionState state = new();
        ProjectionSubscriptionService sut = Create(connection, notifier, "/hubs/projection-changes", state);

        _ = await Should.ThrowAsync<InvalidOperationException>(
            async () => await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken).ConfigureAwait(true)).ConfigureAwait(true);

        state.Current.Status.ShouldBe(ProjectionConnectionStatus.Disconnected);
        state.Current.LastFailureCategory.ShouldBe("InitialStartFailed");
        connection.JoinedGroups.ShouldBeEmpty();
    }

    [Fact]
    public async Task SubscribeReusesPreflightTokenForProductionSignalRNegotiate() {
        int tokenRequests = 0;
        using ProjectionNegotiateTestHandler handler = new();
        SignalRProjectionHubConnectionFactory connectionFactory = new(logger: null, (builder, ignoredTokenProvider) => {
            _ = builder.Services.Configure<HttpConnectionOptions>(options => options.HttpMessageHandlerFactory = _ => handler);
        });
        ProjectionSubscriptionService sut = new(
            global::Microsoft.Extensions.Options.Options.Create(new EventStoreOptions {
                BaseAddress = new Uri("https://eventstore.test"),
                RequireAccessToken = true,
                AccessTokenProvider = _ => ValueTask.FromResult<string?>($"token-{++tokenRequests}"),
                ProjectionChangesHubPath = "/hubs/projection-changes",
            }),
            connectionFactory,
            new TestProjectionConnectionState(),
            new TestRefreshScheduler(),
            new TestNotifier(),
            NullLogger<ProjectionSubscriptionService>.Instance,
            userContextAccessor: new MutableUserContextAccessor("acme", "user-1"));
        await using ConfiguredAsyncDisposable subscriptionLifetime = sut.ConfigureAwait(true);

        HttpRequestException error = await Should.ThrowAsync<HttpRequestException>(
            () => sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken)).ConfigureAwait(true);

        error.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        tokenRequests.ShouldBe(1);
        handler.RequestUri.ShouldNotBeNull().AbsolutePath.ShouldBe("/hubs/projection-changes/negotiate");
        handler.UsedPreflightToken.ShouldBeTrue();
    }

    [Fact]
    public async Task SubscribeReusesPreflightTokenOnceAndRefetchesForReconnect() {
        FakeProjectionHubConnection connection = new();
        int tokenRequests = 0;
        ProjectionSubscriptionService sut = Create(connection, new TestNotifier(), "/hubs/projection-changes",
            new TestProjectionConnectionState(), accessTokenProvider: _ => ValueTask.FromResult<string?>($"token-{++tokenRequests}"));
        await using ConfiguredAsyncDisposable subscriptionLifetime = sut.ConfigureAwait(true);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        connection.StartOverride = async _ => {
            // SignalR calls the token provider on the transport path, which can suspend during startup.
            await Task.Yield();
            string? negotiationToken = await connection.AccessTokenProvider!(CancellationToken.None).ConfigureAwait(false);
            (negotiationToken == "token-1").ShouldBeTrue();
            tokenRequests.ShouldBe(1);

            string? followUpToken = await connection.AccessTokenProvider!(CancellationToken.None).ConfigureAwait(false);
            (followUpToken == "token-2").ShouldBeTrue();
        };

        await sut.SubscribeAsync("orders", "acme", cancellationToken).ConfigureAwait(true);

        string? reconnectToken = await connection.AccessTokenProvider!(CancellationToken.None).ConfigureAwait(true);
        (reconnectToken == "token-3").ShouldBeTrue();
        tokenRequests.ShouldBe(3);
        connection.JoinedGroups.ShouldBe(["orders:acme"]);
    }

    [Fact]
    public async Task SubscribeRetriesWithNewHandoffWhenStartFailsBeforeTokenCallback() {
        FakeProjectionHubConnection connection = new();
        int tokenRequests = 0;
        ProjectionSubscriptionService sut = Create(connection, new TestNotifier(), "/hubs/projection-changes",
            new TestProjectionConnectionState(), accessTokenProvider: _ => ValueTask.FromResult<string?>($"token-{++tokenRequests}"));
        await using ConfiguredAsyncDisposable subscriptionLifetime = sut.ConfigureAwait(true);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        TaskCompletionSource letCallbackContinue = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<string?>? delayedCallback = null;
        connection.StartOverride = _ => {
            delayedCallback = ReadTokenAfterFailureAsync();
            throw new InvalidOperationException("transport start failed before requesting a token");
        };

        try {
            _ = await Should.ThrowAsync<InvalidOperationException>(
                () => sut.SubscribeAsync("orders", "acme", cancellationToken)).ConfigureAwait(true);
            connection.JoinedGroups.ShouldBeEmpty();
            connection.StartOverride = async _ => {
                // This old callback resumes while the retry's one-use preflight token is ready.
                letCallbackContinue.SetResult();
                string? oldContextToken = await delayedCallback.ShouldNotBeNull().ConfigureAwait(false);
                (oldContextToken == "token-3").ShouldBeTrue();

                string? retryToken = await connection.AccessTokenProvider!(CancellationToken.None).ConfigureAwait(false);
                (retryToken == "token-2").ShouldBeTrue();
            };

            await sut.SubscribeAsync("orders", "acme", cancellationToken).ConfigureAwait(true);
        }
        finally {
            _ = letCallbackContinue.TrySetResult();
        }

        tokenRequests.ShouldBe(3);
        connection.StartCount.ShouldBe(2);
        connection.JoinedGroups.ShouldBe(["orders:acme"]);

        async Task<string?> ReadTokenAfterFailureAsync() {
            await letCallbackContinue.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            return await connection.AccessTokenProvider!(CancellationToken.None).ConfigureAwait(false);
        }
    }

    [Fact]
    public async Task Subscribe_WhenAccessTokenProviderReturnsEmpty_DoesNotStartSignalRConnection() {
        FakeProjectionHubConnection connection = new();
        TestNotifier notifier = new();
        ProjectionSubscriptionService sut = new(
            global::Microsoft.Extensions.Options.Options.Create(new EventStoreOptions {
                BaseAddress = new Uri("https://eventstore.test"),
                RequireAccessToken = true,
                AccessTokenProvider = _ => ValueTask.FromResult<string?>(null),
                ProjectionChangesHubPath = "/hubs/projection-changes",
            }),
            new FakeProjectionHubConnectionFactory(connection, "https://eventstore.test/hubs/projection-changes"),
            new TestProjectionConnectionState(),
            new TestRefreshScheduler(),
            notifier,
            NullLogger<ProjectionSubscriptionService>.Instance,
            userContextAccessor: new MutableUserContextAccessor("acme", "user-1"));

        _ = await Should.ThrowAsync<InvalidOperationException>(
            async () => await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken).ConfigureAwait(true)).ConfigureAwait(true);

        connection.StartCount.ShouldBe(0);
        connection.JoinedGroups.ShouldBeEmpty();
    }

    [Fact]
    public async Task Subscribe_WhenTokenAcquisitionIsCanceled_DoesNotStartSignalRConnection() {
        FakeProjectionHubConnection connection = new();
        using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        int tokenRequests = 0;
        ProjectionSubscriptionService sut = Create(connection, new TestNotifier(), "/hubs/projection-changes",
            new TestProjectionConnectionState(), accessTokenProvider: async _ => {
                tokenRequests++;
                await cts.CancelAsync().ConfigureAwait(false);
                return "token";
            });
        await using ConfiguredAsyncDisposable subscriptionLifetime = sut.ConfigureAwait(true);

        _ = await Should.ThrowAsync<OperationCanceledException>(
            () => sut.SubscribeAsync("orders", "acme", cts.Token)).ConfigureAwait(true);

        tokenRequests.ShouldBe(1);
        connection.StartCount.ShouldBe(0);
        connection.JoinedGroups.ShouldBeEmpty();
    }

    [Fact]
    public async Task SubscribeDoesNotReturnPreflightTokenWhenStartIsCanceled() {
        FakeProjectionHubConnection connection = new();
        using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        int tokenRequests = 0;
        ProjectionSubscriptionService sut = Create(connection, new TestNotifier(), "/hubs/projection-changes",
            new TestProjectionConnectionState(), accessTokenProvider: _ => ValueTask.FromResult<string?>($"token-{++tokenRequests}"));
        await using ConfiguredAsyncDisposable subscriptionLifetime = sut.ConfigureAwait(true);
        connection.StartOverride = async startToken => {
            startToken.ShouldBe(cts.Token);
            await cts.CancelAsync().ConfigureAwait(false);
            _ = await connection.AccessTokenProvider!(CancellationToken.None).ConfigureAwait(false);
        };

        OperationCanceledException error = await Should.ThrowAsync<OperationCanceledException>(
            () => sut.SubscribeAsync("orders", "acme", cts.Token)).ConfigureAwait(true);

        error.CancellationToken.ShouldBe(cts.Token);
        tokenRequests.ShouldBe(1);
        connection.StartCount.ShouldBe(1);
        connection.JoinedGroups.ShouldBeEmpty();
    }

    [Fact]
    public async Task Subscribe_WhenJoinFails_DoesNotLeaveStaleActiveGroup() {
        FakeProjectionHubConnection connection = new() { JoinException = new InvalidOperationException("join failed") };
        TestNotifier notifier = new();
        ProjectionSubscriptionService sut = Create(connection, notifier);

        _ = await Should.ThrowAsync<InvalidOperationException>(
            async () => await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken).ConfigureAwait(true)).ConfigureAwait(true);
        await sut.UnsubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);

        connection.LeftGroups.ShouldBeEmpty();
    }

    [Fact]
    public async Task Unsubscribe_LeavesOnlyActiveGroups_AndDisposeSuppressesCallbacks() {
        FakeProjectionHubConnection connection = new();
        TestNotifier notifier = new();
        ProjectionSubscriptionService sut = Create(connection, notifier);

        await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
        await sut.UnsubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
        await connection.RaiseAsync("orders", "acme");
        await sut.DisposeAsync();
        await connection.RaiseAsync("orders", "acme");

        connection.LeftGroups.ShouldBe(["orders:acme"]);
        connection.StopCount.ShouldBe(1);
        notifier.Changed.ShouldBeEmpty();
    }

    [Fact]
    public async Task Subscribe_HonorsConfiguredHubPath() {
        FakeProjectionHubConnection connection = new();
        TestNotifier notifier = new();
        ProjectionSubscriptionService sut = Create(connection, notifier, "/custom-hub");

        await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);

        connection.StartCount.ShouldBe(1);
    }

    [Fact]
    public async Task Subscribe_PropagatesCancellationToken_ToJoin() {
        // P7 (AC8): cancellation must reach SignalR JoinGroup.
        FakeProjectionHubConnection connection = new();
        TestNotifier notifier = new();
        ProjectionSubscriptionService sut = Create(connection, notifier);

        await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);

        connection.LastJoinToken.CanBeCanceled.ShouldBeTrue();
    }

    [Fact]
    public async Task Unsubscribe_KeepsActiveGroup_WhenLeaveGroupThrows() {
        // P3: leaving must not be observed before the server actually acknowledges.
        FakeProjectionHubConnection connection = new();
        TestNotifier notifier = new();
        ProjectionSubscriptionService sut = Create(connection, notifier);

        await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
        connection.LeaveException = new InvalidOperationException("transient hub error");

        _ = await Should.ThrowAsync<InvalidOperationException>(
            async () => await sut.UnsubscribeAsync("orders", "acme", TestContext.Current.CancellationToken).ConfigureAwait(true)).ConfigureAwait(true);

        // The group is still on the server; client view must agree so that a retry can leave it.
        connection.LeaveException = null;
        await sut.UnsubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);

        // The first leave threw before the fake recorded it; the retry succeeds and records once.
        connection.LeftGroups.ShouldBe(["orders:acme"]);
    }

    [Fact]
    public async Task OnNudge_RaisesTenantAwareEvent_WhenNotifierImplementsCompanionInterface() {
        // DN3: tenant-carrying notifier surface for Stories 5-3/5-4 consumers.
        FakeProjectionHubConnection connection = new();
        TenantAwareNotifier notifier = new();
        ProjectionSubscriptionService sut = Create(connection, notifier);

        await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
        await connection.RaiseAsync("orders", "acme");

        notifier.TenantChanged.ShouldBe([("orders", "acme")]);
        notifier.Changed.ShouldBe(["orders"]);
    }

    [Fact]
    public async Task OnNudge_DoesNotPropagateSubscriberException_ToSignalRDispatcher() {
        // P8: a buggy subscriber must not kill the SignalR callback dispatcher.
        FakeProjectionHubConnection connection = new();
        ThrowingNotifier notifier = new();
        ProjectionSubscriptionService sut = Create(connection, notifier);

        await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
        // Must not throw.
        await connection.RaiseAsync("orders", "acme");
    }

    [Fact]
    public async Task FailedRejoin_MarksGroupDegraded_AndSkipsNudgeRefresh_UntilNextSuccessfulRejoin() {
        // DN2: per-group degraded marker. After a rejoin failure, nudges for that group must
        // not trigger refresh until a subsequent rejoin succeeds.
        FakeProjectionHubConnection connection = new();
        TestNotifier notifier = new();
        TestRefreshScheduler refresh = new();
        ProjectionSubscriptionService sut = Create(connection, notifier, refreshScheduler: refresh);

        await sut.SubscribeAsync("orders", "acme", TestContext.Current.CancellationToken);
        connection.JoinedGroups.Clear();
        refresh.NudgeRefreshes.Clear();

        // Cause rejoin to fail.
        connection.JoinException = new InvalidOperationException("transient join failure");
        await connection.RaiseStateAsync(new ProjectionHubConnectionStateChanged(ProjectionHubConnectionState.Reconnected));

        // Nudge while degraded: must not trigger refresh.
        await connection.RaiseAsync("orders", "acme");
        refresh.NudgeRefreshes.ShouldBeEmpty();
        notifier.Changed.ShouldBeEmpty();

        // Recover on next successful rejoin.
        connection.JoinException = null;
        await connection.RaiseStateAsync(new ProjectionHubConnectionStateChanged(ProjectionHubConnectionState.Reconnected));
        await connection.RaiseAsync("orders", "acme");
        refresh.NudgeRefreshes.ShouldBe([("orders", "acme")]);
    }

    [Fact]
    public async Task RejoinFailure_LogsRedactedFailureCategory_NotRawExceptionMessage() {
        // P5 / D11: rejoin warning must log the bounded exception type name only — never the
        // raw exception message (which can carry group/tenant/payload arguments).
        FakeProjectionHubConnection connection = new();
        TestNotifier notifier = new();
        CapturingLogger<ProjectionSubscriptionService> logger = new();
        const string sensitive = "tenant=acme group=orders:acme token=Bearer-secret";

        ProjectionSubscriptionService sut = new(
            Microsoft.Extensions.Options.Options.Create(new EventStoreOptions {
                BaseAddress = new Uri("https://eventstore.test"),
                RequireAccessToken = false,
                ProjectionChangesHubPath = "/hubs/projection-changes",
            }),
            new FakeProjectionHubConnectionFactory(connection, "https://eventstore.test/hubs/projection-changes"),
            new TestProjectionConnectionState(),
            new TestRefreshScheduler(),
            notifier,
            logger,
            userContextAccessor: new MutableUserContextAccessor("acme", "user-1"));

        await using ConfiguredAsyncDisposable subscriptionLifetime = sut.ConfigureAwait(true);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await sut.SubscribeAsync("orders", "acme", cancellationToken);
        connection.JoinException = new InvalidOperationException(sensitive);
        using var parent = new Activity(nameof(RejoinFailure_LogsRedactedFailureCategory_NotRawExceptionMessage)).SetIdFormat(ActivityIdFormat.W3C).Start();
        using var capture = ActivityCapture.Start();

        await connection.RaiseStateAsync(new ProjectionHubConnectionStateChanged(ProjectionHubConnectionState.Reconnected));

        CapturedLogEntry warning = TelemetryRedactionAssertions.AssertLog(
            logger.Entries, 5623, "acme", "orders:acme", "Bearer-secret");
        warning.State["FailureCategory"].ShouldBe(nameof(InvalidOperationException));
        warning.State["ProjectionType"].ShouldBe("orders");
        Activity activity = TelemetryRedactionAssertions.AssertActivity(capture, parent.TraceId,
            FrontComposerTelemetry.ProjectionRejoinOperation, "acme", "orders:acme", "Bearer-secret");
        activity.Status.ShouldBe(ActivityStatusCode.Error);
        activity.GetTagItem(FrontComposerTelemetry.FailureCategoryTag).ShouldBe(nameof(InvalidOperationException));
    }

    private static ProjectionSubscriptionService Create(
        FakeProjectionHubConnection connection,
        IProjectionChangeNotifier notifier,
        string hubPath = "/hubs/projection-changes",
        IProjectionFallbackRefreshScheduler? refreshScheduler = null)
        => Create(connection, notifier, hubPath, new TestProjectionConnectionState(), refreshScheduler ?? new TestRefreshScheduler());

    private static ProjectionSubscriptionService Create(
        FakeProjectionHubConnection connection,
        IProjectionChangeNotifier notifier,
        string hubPath,
        IProjectionConnectionState connectionState,
        IProjectionFallbackRefreshScheduler? refreshScheduler = null,
        Func<CancellationToken, ValueTask<string?>>? accessTokenProvider = null)
        => new(
            global::Microsoft.Extensions.Options.Options.Create(new EventStoreOptions {
                BaseAddress = new Uri("https://eventstore.test"),
                RequireAccessToken = accessTokenProvider is not null,
                AccessTokenProvider = accessTokenProvider,
                ProjectionChangesHubPath = hubPath,
            }),
            new FakeProjectionHubConnectionFactory(connection, $"https://eventstore.test{hubPath}"),
            connectionState,
            refreshScheduler ?? new TestRefreshScheduler(),
            notifier,
            NullLogger<ProjectionSubscriptionService>.Instance,
            userContextAccessor: new MutableUserContextAccessor("acme", "user-1"));

    private sealed class FakeProjectionHubConnectionFactory(FakeProjectionHubConnection connection, string expectedHubUrl) : IProjectionHubConnectionFactory {
        public IProjectionHubConnection Create(Uri hubUri, Func<CancellationToken, ValueTask<string?>>? accessTokenProvider) {
            hubUri.ToString().ShouldBe(expectedHubUrl);
            connection.AccessTokenProvider = accessTokenProvider;
            return connection;
        }
    }

    private sealed class FakeProjectionHubConnection : IProjectionHubConnection {
        private Func<string, string, Task>? _handler;
        private Func<ProjectionChangedDetail, Task>? _detailHandler;
        private Func<ProjectionHubConnectionStateChanged, Task>? _stateHandler;

        public bool IsConnected { get; private set; }
        public ProjectionHubConnectionPhase Phase { get; private set; } = ProjectionHubConnectionPhase.Disconnected;
        public int StartCount { get; private set; }
        public int StopCount { get; private set; }
        public Func<CancellationToken, ValueTask<string?>>? AccessTokenProvider { get; set; }
        public Exception? StartException { get; set; }
        public Exception? JoinException { get; set; }
        public Exception? LeaveException { get; set; }
        public Func<CancellationToken, Task>? StartOverride { get; set; }
        public Func<Task>? JoinStarting { get; set; }
        public Func<Task>? JoinCompleted { get; set; }
        public Task? LastJoinCallbackTask { get; private set; }
        public List<string> JoinedGroups { get; } = [];
        public List<string> LeftGroups { get; } = [];
        public CancellationToken LastJoinToken { get; private set; }

        public IDisposable OnProjectionChanged(Func<string, string, Task> handler) {
            _handler = handler;
            return new Registration(() => _handler = null);
        }

        public IDisposable OnProjectionChangedDetail(Func<ProjectionChangedDetail, Task> handler) {
            _detailHandler = handler;
            return new Registration(() => _detailHandler = null);
        }

        public IDisposable OnConnectionStateChanged(Func<ProjectionHubConnectionStateChanged, Task> handler) {
            _stateHandler = handler;
            return new Registration(() => _stateHandler = null);
        }

        public async Task StartAsync(CancellationToken cancellationToken) {
            // Mirrors HubConnection: starting from any phase other than Disconnected is illegal,
            // so an illegal second start is observable instead of silently succeeding.
            if (Phase is not ProjectionHubConnectionPhase.Disconnected) {
                throw new InvalidOperationException(
                    $"Cannot start a connection that is not disconnected (phase: {Phase}).");
            }

            StartCount++;
            if (StartException is not null) {
                throw StartException;
            }

            if (StartOverride is not null) {
                await StartOverride(cancellationToken).ConfigureAwait(false);
            }

            IsConnected = true;
            Phase = ProjectionHubConnectionPhase.Connected;
            if (_stateHandler is not null) {
                await _stateHandler(new ProjectionHubConnectionStateChanged(ProjectionHubConnectionState.Connected)).ConfigureAwait(false);
            }
        }

        public Task JoinGroupAsync(string projectionType, string tenantId, CancellationToken cancellationToken)
            => JoinGroupAsync(projectionType, tenantId, scope: null, cancellationToken);

        public Task JoinGroupAsync(string projectionType, string tenantId, string? scope, CancellationToken cancellationToken) {
            LastJoinToken = cancellationToken;
            if (JoinException is not null) {
                throw JoinException;
            }

            LastJoinCallbackTask = JoinStarting?.Invoke();
            JoinedGroups.Add(string.IsNullOrWhiteSpace(scope)
                ? $"{projectionType}:{tenantId}"
                : $"{projectionType}:{tenantId}:{scope}");
            LastJoinCallbackTask = JoinCompleted?.Invoke() ?? LastJoinCallbackTask;
            return Task.CompletedTask;
        }

        public Task LeaveGroupAsync(string projectionType, string tenantId, CancellationToken cancellationToken)
            => LeaveGroupAsync(projectionType, tenantId, scope: null, cancellationToken);

        public Task LeaveGroupAsync(string projectionType, string tenantId, string? scope, CancellationToken cancellationToken) {
            if (LeaveException is not null) {
                throw LeaveException;
            }

            LeftGroups.Add(string.IsNullOrWhiteSpace(scope)
                ? $"{projectionType}:{tenantId}"
                : $"{projectionType}:{tenantId}:{scope}");
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) {
            StopCount++;
            IsConnected = false;
            Phase = ProjectionHubConnectionPhase.Disconnected;
            return Task.CompletedTask;
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

        public Task RaiseAsync(string projectionType, string tenantId)
            => _handler?.Invoke(projectionType, tenantId) ?? Task.CompletedTask;

        public Task RaiseDetailAsync(ProjectionChangedDetail detail)
            => _detailHandler?.Invoke(detail) ?? Task.CompletedTask;

        public Task RaiseStateAsync(ProjectionHubConnectionStateChanged change) {
            IsConnected = change.State is ProjectionHubConnectionState.Connected or ProjectionHubConnectionState.Reconnected;
            Phase = change.State switch {
                ProjectionHubConnectionState.Connected or ProjectionHubConnectionState.Reconnected => ProjectionHubConnectionPhase.Connected,
                ProjectionHubConnectionState.Reconnecting => ProjectionHubConnectionPhase.Reconnecting,
                ProjectionHubConnectionState.Closed => ProjectionHubConnectionPhase.Disconnected,
                _ => throw new ArgumentOutOfRangeException(nameof(change)),
            };
            return _stateHandler?.Invoke(change) ?? Task.CompletedTask;
        }
    }

    private sealed class StubAuthenticationStateProvider(ClaimsPrincipal principal) : AuthenticationStateProvider {
        public override Task<AuthenticationState> GetAuthenticationStateAsync()
            => Task.FromResult(new AuthenticationState(principal));
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class TestNotifier : IProjectionChangeNotifier {
        public event Action<string>? ProjectionChanged;
        public List<string> Changed { get; } = [];

        public void NotifyChanged(string projectionType) {
            Changed.Add(projectionType);
            ProjectionChanged?.Invoke(projectionType);
        }
    }

    private sealed class DetailCapturingNotifier : IProjectionChangeNotifier, IProjectionChangeDetailNotifier {
        public event Action<string>? ProjectionChanged;
        public event Func<ProjectionChangedDetail, Task>? ProjectionChangedDetail;
        public List<string> Changed { get; } = [];
        public List<ProjectionChangedDetail> Details { get; } = [];

        public void NotifyChanged(string projectionType) {
            Changed.Add(projectionType);
            ProjectionChanged?.Invoke(projectionType);
        }

        public Task NotifyDetailAsync(ProjectionChangedDetail detail, CancellationToken cancellationToken = default) {
            Details.Add(detail);
            return ProjectionChangedDetail?.Invoke(detail) ?? Task.CompletedTask;
        }
    }

    private sealed class TenantAwareNotifier : IProjectionChangeNotifierWithTenant {
        public event Action<string>? ProjectionChanged;
        public event Action<string, string>? ProjectionChangedForTenant;
        public List<string> Changed { get; } = [];
        public List<(string Projection, string Tenant)> TenantChanged { get; } = [];

        public void NotifyChanged(string projectionType) {
            Changed.Add(projectionType);
            ProjectionChanged?.Invoke(projectionType);
        }

        public void NotifyChanged(string projectionType, string tenantId) {
            Changed.Add(projectionType);
            TenantChanged.Add((projectionType, tenantId));
            ProjectionChanged?.Invoke(projectionType);
            ProjectionChangedForTenant?.Invoke(projectionType, tenantId);
        }
    }

    private sealed class ThrowingNotifier : IProjectionChangeNotifier {
        public event Action<string>? ProjectionChanged {
            add { }
            remove { }
        }

        public void NotifyChanged(string projectionType)
            => throw new InvalidOperationException("subscriber blew up");
    }

    private sealed class Registration(Action dispose) : IDisposable {
        public void Dispose() => dispose();
    }

    private sealed class TestProjectionConnectionState : IProjectionConnectionState {
        public ProjectionConnectionSnapshot Current { get; private set; } = new(
            ProjectionConnectionStatus.Connected,
            DateTimeOffset.UtcNow,
            ReconnectAttempt: 0,
            LastFailureCategory: null);

        public IDisposable Subscribe(Action<ProjectionConnectionSnapshot> handler, bool replay = true) {
            if (replay) {
                handler(Current);
            }

            return new Registration(() => { });
        }

        public void Apply(ProjectionConnectionTransition transition)
            => Current = new ProjectionConnectionSnapshot(
                transition.Status,
                DateTimeOffset.UtcNow,
                transition.ReconnectAttempt,
                transition.FailureCategory);
    }

    private sealed class TestRefreshScheduler : IProjectionFallbackRefreshScheduler {
        public List<(string ProjectionType, string TenantId)> NudgeRefreshes { get; } = [];
        public int FallbackCalls { get; private set; }
        public IReadOnlyDictionary<ProjectionFallbackGroupKey, bool>? ReconciliationGroupHealth { get; private set; }

        public void SetReconciliationGroupHealth(IReadOnlyDictionary<ProjectionFallbackGroupKey, bool> activeGroups)
            => ReconciliationGroupHealth = activeGroups;

        public IDisposable RegisterLane(ProjectionFallbackLane lane)
            => new Registration(() => { });

        public Task<int> TriggerFallbackOnceAsync(CancellationToken cancellationToken = default) {
            FallbackCalls++;
            return Task.FromResult(0);
        }

        public Task<int> TriggerNudgeRefreshAsync(string projectionType, string tenantId, CancellationToken cancellationToken = default) {
            NudgeRefreshes.Add((projectionType, tenantId));
            return Task.FromResult(1);
        }
    }

    private sealed class TestReconciliationCoordinator : IReconnectionReconciliationCoordinator {
        public int Calls { get; private set; }

        public Task<ProjectionReconciliationRefreshResult> ReconcileAsync(CancellationToken cancellationToken = default) {
            Calls++;
            return Task.FromResult(ProjectionReconciliationRefreshResult.Empty);
        }
    }

    private sealed class TestPendingPolling : IPendingCommandPollingCoordinator {
        public int Calls { get; private set; }

        public Task<int> PollOnceAsync(CancellationToken cancellationToken = default) {
            Calls++;
            return Task.FromResult(1);
        }
    }

    private sealed class TestOptionsMonitor(FcShellOptions value) : IOptionsMonitor<FcShellOptions> {
        public FcShellOptions CurrentValue => value;

        public FcShellOptions Get(string? name) => value;

        public IDisposable? OnChange(Action<FcShellOptions, string?> listener) => new Registration(() => { });
    }

    private sealed class RaisableAuthenticationStateProvider : AuthenticationStateProvider {
        private readonly Task<AuthenticationState> _state = Task.FromResult(new AuthenticationState(new ClaimsPrincipal()));

        public override Task<AuthenticationState> GetAuthenticationStateAsync() => _state;

        public void Raise() => NotifyAuthenticationStateChanged(_state);
    }

    private sealed class MutableUserContextAccessor(string? tenantId, string? userId) : IUserContextAccessor {
        public string? TenantId { get; set; } = tenantId;
        public string? UserId { get; set; } = userId;
    }
}
