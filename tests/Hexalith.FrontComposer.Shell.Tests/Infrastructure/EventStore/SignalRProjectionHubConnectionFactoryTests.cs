using System.IO.Pipelines;
using System.Net;
using System.Text;

using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Shell.Infrastructure.EventStore;

using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Http.Connections.Client;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Infrastructure.EventStore;

public sealed class SignalRProjectionHubConnectionFactoryTests
{
    [Fact]
    public async Task Create_ConfiguresProductionRetryTokenAndInitialPhase()
    {
        HubConnectionBuilder? observedBuilder = null;
        Func<Task<string?>>? observedTokenProvider = null;
        SignalRProjectionHubConnectionFactory sut = new(
            logger: null,
            (builder, tokenProvider) =>
            {
                observedBuilder = builder;
                observedTokenProvider = tokenProvider;
            });

        IProjectionHubConnection connection = sut.Create(
            new Uri("https://eventstore.test/hubs/projection-changes"),
            _ => ValueTask.FromResult<string?>("captured-token"));
        await using (connection.ConfigureAwait(false))
        {
            observedBuilder.ShouldNotBeNull();
            observedBuilder.Services.ShouldContain(descriptor =>
                descriptor.ServiceType == typeof(IRetryPolicy)
                && descriptor.ImplementationInstance is ProjectionHubRetryPolicy);
            observedTokenProvider.ShouldNotBeNull();
            (await observedTokenProvider()).ShouldBe("captured-token");

            // Assert what WithUrl actually installed, not the wrapper handed to the observer:
            // emptying the configure callback must not leave this test green.
            (await ResolveAccessTokenAsync(observedBuilder)).ShouldBe("captured-token");
            connection.Phase.ShouldBe(ProjectionHubConnectionPhase.Disconnected);
        }
    }

    [Theory]
    [InlineData(HubConnectionState.Disconnected, (int)ProjectionHubConnectionPhase.Disconnected)]
    [InlineData(HubConnectionState.Connecting, (int)ProjectionHubConnectionPhase.Connecting)]
    [InlineData(HubConnectionState.Connected, (int)ProjectionHubConnectionPhase.Connected)]
    [InlineData(HubConnectionState.Reconnecting, (int)ProjectionHubConnectionPhase.Reconnecting)]
    public void MapConnectionPhase_MapsEverySignalRPhase(
        HubConnectionState source,
        int expected)
        => ((int)SignalRProjectionHubConnectionFactory.MapConnectionPhase(source)).ShouldBe(expected);

    [Theory]
    [InlineData(true, null, "JoinGroup")]
    [InlineData(true, "   ", "JoinGroup")]
    [InlineData(false, "   ", "LeaveGroup")]
    [InlineData(true, "conversation", "JoinGroupScoped")]
    [InlineData(false, null, "LeaveGroup")]
    [InlineData(false, "conversation", "LeaveGroupScoped")]
    public void SelectGroupMethod_MapsScopedAndUnscopedAdapterCalls(
        bool join,
        string? scope,
        string expected)
        => SignalRProjectionHubConnectionFactory.SelectGroupMethod(join, scope).ShouldBe(expected);

    [Fact]
    public void ProjectionHubWireContract_UsesEventStoreHubMethodNames()
    {
        ProjectionHubWireContract.ProjectionChanged.ShouldBe("ProjectionChanged");
        ProjectionHubWireContract.ProjectionChangedDetail.ShouldBe("ProjectionChangedDetail");
        ProjectionHubWireContract.JoinGroup.ShouldBe("JoinGroup");
        ProjectionHubWireContract.JoinGroupScoped.ShouldBe("JoinGroupScoped");
        ProjectionHubWireContract.LeaveGroup.ShouldBe("LeaveGroup");
        ProjectionHubWireContract.LeaveGroupScoped.ShouldBe("LeaveGroupScoped");
    }

    [Theory]
    [InlineData("""["counter","tenant-a","conversation-1",{"etag":"v1"}]""", "conversation-1", "v1")]
    [InlineData("""["counter","tenant-a",null,null]""", null, null)]
    public async Task OnProjectionChangedDetail_PositionalInvocation_MapsProjectionDetailAsync(
        string arguments,
        string? expectedScope,
        string? expectedETag)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        CancellationToken cancellationToken = timeout.Token;
        Pipe incoming = new();
        Pipe outgoing = new();
        IDuplexPipe transport = Substitute.For<IDuplexPipe>();
        transport.Input.Returns(incoming.Reader);
        transport.Output.Returns(outgoing.Writer);
        DefaultConnectionContext context = new() { Transport = transport };
        IConnectionFactory transportFactory = Substitute.For<IConnectionFactory>();
        _ = SubstituteExtensions.Returns(
            transportFactory.ConnectAsync(Arg.Any<EndPoint>(), Arg.Any<CancellationToken>()),
            context);
        SignalRProjectionHubConnectionFactory sut = new(
            logger: null,
            (builder, _) => builder.Services.AddSingleton(transportFactory));
        await using IProjectionHubConnection connection = sut.Create(
            new Uri("https://eventstore.test/hubs/projection-changes"),
            accessTokenProvider: null);
        TaskCompletionSource<ProjectionChangedDetail> received = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using IDisposable registration = connection.OnProjectionChangedDetail(detail =>
        {
            _ = received.TrySetResult(detail);
            return Task.CompletedTask;
        });

        _ = await incoming.Writer.WriteAsync("{}\u001e"u8.ToArray(), cancellationToken);
        await connection.StartAsync(cancellationToken);
        string invocation = $$"""{"type":1,"target":"ProjectionChangedDetail","arguments":{{arguments}}}""";
        _ = await incoming.Writer.WriteAsync(Encoding.UTF8.GetBytes(invocation + '\u001e'), cancellationToken);

        ProjectionChangedDetail detail = await received.Task.WaitAsync(cancellationToken);
        detail.ProjectionType.ShouldBe("counter");
        detail.TenantId.ShouldBe("tenant-a");
        detail.GroupScope.ShouldBe(expectedScope);
        detail.Metadata.Count.ShouldBe(expectedETag is null ? 0 : 1);
        detail.Metadata.GetValueOrDefault("etag").ShouldBe(expectedETag);
    }

    [Fact]
    public void ProjectionHubRetryPolicy_NeverStopsRetrying_AndCapsDelay()
    {
        ProjectionHubRetryPolicy sut = new(_ => 0);

        foreach (long retryCount in new[] { 0L, 1L, 2L, 3L, 10L, 100L })
        {
            TimeSpan? delay = sut.NextRetryDelay(new RetryContext
            {
                PreviousRetryCount = retryCount,
                ElapsedTime = TimeSpan.FromDays(30),
                RetryReason = new IOException("transport"),
            });

            delay.ShouldNotBeNull();
            (delay.Value <= TimeSpan.FromMilliseconds(ProjectionHubRetryPolicy.MaxDelayMilliseconds)).ShouldBeTrue();
        }
    }

    [Fact]
    public void ProjectionHubRetryPolicy_AppliesJitter()
    {
        RetryContext context = new()
        {
            PreviousRetryCount = 3,
            ElapsedTime = TimeSpan.FromSeconds(10),
            RetryReason = new IOException("transport"),
        };
        TimeSpan low = new ProjectionHubRetryPolicy(_ => 0).NextRetryDelay(context)!.Value;
        TimeSpan high = new ProjectionHubRetryPolicy(maxExclusive => maxExclusive - 1).NextRetryDelay(context)!.Value;

        high.ShouldBeGreaterThan(low);
    }

    [Fact]
    public async Task Create_WithoutAccessTokenProvider_InstallsNoAccessTokenProvider()
    {
        HubConnectionBuilder? observedBuilder = null;
        SignalRProjectionHubConnectionFactory sut = new(
            logger: null,
            (builder, _) => observedBuilder = builder);

        IProjectionHubConnection connection = sut.Create(
            new Uri("https://eventstore.test/hubs/projection-changes"),
            accessTokenProvider: null);
        await using (connection.ConfigureAwait(false))
        {
            observedBuilder.ShouldNotBeNull();
            HttpConnectionOptions options = ResolveHttpConnectionOptions(observedBuilder);
            options.AccessTokenProvider.ShouldBeNull();
        }
    }

    [Fact]
    public async Task Create_WithAccessTokenProvider_PassesCancellableTokenNotCanceledByStopAsync()
    {
        HubConnectionBuilder? observedBuilder = null;
        CancellationToken observedToken = default;
        SignalRProjectionHubConnectionFactory sut = new(
            logger: null,
            (builder, _) => observedBuilder = builder);

        IProjectionHubConnection connection = sut.Create(
            new Uri("https://eventstore.test/hubs/projection-changes"),
            cancellationToken =>
            {
                observedToken = cancellationToken;
                return ValueTask.FromResult<string?>("live-token");
            });

        await using (connection.ConfigureAwait(false))
        {
            observedBuilder.ShouldNotBeNull();
            (await ResolveAccessTokenAsync(observedBuilder)).ShouldBe("live-token");
            observedToken.CanBeCanceled.ShouldBeTrue();
            observedToken.IsCancellationRequested.ShouldBeFalse();

            // A stopped connection may be restarted before disposal, so StopAsync must not cancel the token.
            await connection.StopAsync(TestContext.Current.CancellationToken);
            observedToken.IsCancellationRequested.ShouldBeFalse();
        }

        observedToken.IsCancellationRequested.ShouldBeTrue();
    }

    [Fact]
    public async Task DisposeAsync_WithInFlightAccessTokenProvider_CancelsTokenAndCompletesCleanly()
    {
        HubConnectionBuilder? observedBuilder = null;
        TaskCompletionSource providerStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken observedToken = default;
        SignalRProjectionHubConnectionFactory sut = new(
            logger: null,
            (builder, _) => observedBuilder = builder);

        IProjectionHubConnection connection = sut.Create(
            new Uri("https://eventstore.test/hubs/projection-changes"),
            async cancellationToken =>
            {
                observedToken = cancellationToken;
                _ = providerStarted.TrySetResult();
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken).ConfigureAwait(false);
                return "unreachable";
            });

        observedBuilder.ShouldNotBeNull();
        Task<string?> inFlightTokenAcquisition = ResolveAccessTokenAsync(observedBuilder);
        await providerStarted.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        observedToken.CanBeCanceled.ShouldBeTrue();
        observedToken.IsCancellationRequested.ShouldBeFalse();
        inFlightTokenAcquisition.IsCompleted.ShouldBeFalse();

        await connection.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        observedToken.IsCancellationRequested.ShouldBeTrue();
        _ = await Should.ThrowAsync<OperationCanceledException>(
            () => inFlightTokenAcquisition.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AccessTokenProvider_InvokedAfterDisposeAsync_PassesAlreadyCanceledTokenWithoutObjectDisposedException()
    {
        HubConnectionBuilder? observedBuilder = null;
        Func<Task<string?>>? observedTokenProvider = null;
        List<CancellationToken> observedTokens = [];
        SignalRProjectionHubConnectionFactory sut = new(
            logger: null,
            (builder, tokenProvider) =>
            {
                observedBuilder = builder;
                observedTokenProvider = tokenProvider;
            });

        IProjectionHubConnection connection = sut.Create(
            new Uri("https://eventstore.test/hubs/projection-changes"),
            cancellationToken =>
            {
                observedTokens.Add(cancellationToken);
                return ValueTask.FromResult<string?>(cancellationToken.IsCancellationRequested ? "canceled" : "active");
            });

        await connection.DisposeAsync();

        observedBuilder.ShouldNotBeNull();
        observedTokenProvider.ShouldNotBeNull();
        (await observedTokenProvider()).ShouldBe("canceled");
        (await ResolveAccessTokenAsync(observedBuilder)).ShouldBe("canceled");

        observedTokens.Count.ShouldBe(2);
        foreach (CancellationToken token in observedTokens)
        {
            token.CanBeCanceled.ShouldBeTrue();
            token.IsCancellationRequested.ShouldBeTrue();
        }
    }

    [Fact]
    public async Task DisposeAsync_CalledTwice_IsIdempotentAndDoesNotThrow()
    {
        Func<Task<string?>>? observedTokenProvider = null;
        CancellationToken observedToken = default;
        SignalRProjectionHubConnectionFactory sut = new(
            logger: null,
            (_, tokenProvider) => observedTokenProvider = tokenProvider);

        IProjectionHubConnection withTokenProvider = sut.Create(
            new Uri("https://eventstore.test/hubs/projection-changes"),
            cancellationToken =>
            {
                observedToken = cancellationToken;
                return ValueTask.FromResult<string?>("token");
            });

        observedTokenProvider.ShouldNotBeNull();
        _ = await observedTokenProvider();

        await withTokenProvider.DisposeAsync();
        await withTokenProvider.DisposeAsync();
        observedToken.IsCancellationRequested.ShouldBeTrue();

        IProjectionHubConnection withoutTokenProvider = sut.Create(
            new Uri("https://eventstore.test/hubs/projection-changes"),
            accessTokenProvider: null);

        await withoutTokenProvider.DisposeAsync();
        await withoutTokenProvider.DisposeAsync();
    }

    [Fact]
    public void Create_WhenConfigurationObserverThrows_PropagatesExceptionAndDisposesCancellationSource()
    {
        CancellationToken observedToken = default;
        SignalRProjectionHubConnectionFactory sut = new(
            logger: null,
            (_, tokenProvider) =>
            {
                tokenProvider.ShouldNotBeNull();
                tokenProvider().GetAwaiter().GetResult().ShouldBe("token");
                throw new InvalidOperationException("observer failure");
            });

        InvalidOperationException exception = Should.Throw<InvalidOperationException>(() => sut.Create(
            new Uri("https://eventstore.test/hubs/projection-changes"),
            cancellationToken =>
            {
                observedToken = cancellationToken;
                return ValueTask.FromResult<string?>("token");
            }));

        exception.Message.ShouldBe("observer failure");
        observedToken.CanBeCanceled.ShouldBeTrue();
        _ = Should.Throw<ObjectDisposedException>(() => _ = observedToken.WaitHandle);
    }

    [Fact]
    public void Create_WithNullHubUri_ThrowsArgumentNullException()
    {
        SignalRProjectionHubConnectionFactory sut = new();

        _ = Should.Throw<ArgumentNullException>(() => sut.Create(
            null!,
            _ => ValueTask.FromResult<string?>("token")));
    }

    private static async Task<string?> ResolveAccessTokenAsync(HubConnectionBuilder builder)
    {
        HttpConnectionOptions options = ResolveHttpConnectionOptions(builder);
        options.AccessTokenProvider.ShouldNotBeNull();
        return await options.AccessTokenProvider().ConfigureAwait(false);
    }

    private static HttpConnectionOptions ResolveHttpConnectionOptions(HubConnectionBuilder builder)
    {
        using ServiceProvider provider = builder.Services.BuildServiceProvider();
        return provider.GetRequiredService<IOptions<HttpConnectionOptions>>().Value;
    }
}
