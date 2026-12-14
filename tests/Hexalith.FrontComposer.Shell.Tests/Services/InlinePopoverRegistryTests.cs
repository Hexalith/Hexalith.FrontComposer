using System.Runtime.CompilerServices;

using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Extensions;
using Hexalith.FrontComposer.Shell.Services;
using Hexalith.FrontComposer.Shell.Tests.Infrastructure.Telemetry;

using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Services;

public sealed class InlinePopoverRegistryTests {
    [Fact]
    public void Quickstart_RegistersRegistryAsScopedPerCircuit() {
        ServiceCollection services = [];
        _ = services.AddLogging();
        _ = services.AddHexalithFrontComposerQuickstart();
        _ = services.AddHexalithFrontComposerQuickstart();

        ServiceDescriptor handler = services.Where(item =>
            item.ServiceType == typeof(CircuitHandler) && item.ImplementationType == typeof(InlinePopoverCircuitHandler)).ShouldHaveSingleItem();
        handler.Lifetime.ShouldBe(ServiceLifetime.Scoped);

        ServiceDescriptor descriptor = services.Single(item => item.ServiceType == typeof(InlinePopoverRegistry));
        descriptor.Lifetime.ShouldBe(ServiceLifetime.Scoped);

        using ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        using IServiceScope firstScope = provider.CreateScope();
        using IServiceScope secondScope = provider.CreateScope();
        InlinePopoverRegistry first = firstScope.ServiceProvider.GetRequiredService<InlinePopoverRegistry>();
        InlinePopoverRegistry second = secondScope.ServiceProvider.GetRequiredService<InlinePopoverRegistry>();
        first.ShouldNotBeSameAs(second);
    }

    [Theory]
    [InlineData(ServiceLifetime.Singleton)]
    [InlineData(ServiceLifetime.Transient)]
    public void Quickstart_PreRegisteredNonScopedRegistry_Throws(ServiceLifetime lifetime) {
        IServiceCollection services = new ServiceCollection();
        services.Add(new ServiceDescriptor(typeof(InlinePopoverRegistry), typeof(InlinePopoverRegistry), lifetime));

        InvalidOperationException exception = Should.Throw<InvalidOperationException>(
            () => services.AddHexalithFrontComposerQuickstart());

        exception.Message.ShouldContain("must be registered as Scoped");
    }

    [Fact]
    public async Task OpenAsync_TwoPopovers_ClosesPreviousAndIgnoresStaleRelease() {
        InlinePopoverRegistry registry = new();
        IInlinePopover first = Substitute.For<IInlinePopover>();
        IInlinePopover second = Substitute.For<IInlinePopover>();
        IInlinePopover third = Substitute.For<IInlinePopover>();

        await registry.OpenAsync(first).ConfigureAwait(true);
        await registry.OpenAsync(second).ConfigureAwait(true);
        registry.Released(first);
        await registry.OpenAsync(third).ConfigureAwait(true);

        await first.Received(1).ClosePopoverAsync().ConfigureAwait(true);
        await second.Received(1).ClosePopoverAsync().ConfigureAwait(true);
    }

    [Fact]
    public async Task OpenAsyncDoesNotKeepADetachedPopoverAlive() {
        InlinePopoverRegistry registry = new();
        WeakReference<IInlinePopover> detached = RegisterDetachedPopover(registry);

        GC.Collect();

        detached.TryGetTarget(out _).ShouldBeFalse();
        await registry.OpenAsync(Substitute.For<IInlinePopover>()).ConfigureAwait(true);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<IInlinePopover> RegisterDetachedPopover(InlinePopoverRegistry registry) {
        IInlinePopover popover = Substitute.For<IInlinePopover>();
        registry.OpenAsync(popover).IsCompletedSuccessfully.ShouldBeTrue();
        return new WeakReference<IInlinePopover>(popover);
    }

    [Fact]
    public async Task OpenAsync_PreviousCloseFails_NewPopoverStillOpens() {
        const string privateDetails = "private popover payload";
        CapturingLogger<InlinePopoverRegistry> logger = new();
        ServiceCollection services = [];
        _ = services.AddSingleton<ILogger<InlinePopoverRegistry>>(logger);
        _ = services.AddHexalithFrontComposerQuickstart();
        using ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        using IServiceScope scope = provider.CreateScope();
        InlinePopoverRegistry registry = scope.ServiceProvider.GetRequiredService<InlinePopoverRegistry>();
        IInlinePopover first = Substitute.For<IInlinePopover>();
        IInlinePopover second = Substitute.For<IInlinePopover>();
        IInlinePopover third = Substitute.For<IInlinePopover>();
        first.ClosePopoverAsync().Returns(Task.FromException(new InvalidOperationException(privateDetails)));

        await registry.OpenAsync(first).ConfigureAwait(true);
        await registry.OpenAsync(second).ConfigureAwait(true);
        await registry.OpenAsync(third).ConfigureAwait(true);

        await second.Received(1).ClosePopoverAsync().ConfigureAwait(true);

        CapturedLogEntry entry = logger.Entries.ShouldHaveSingleItem();
        entry.EventId.Id.ShouldBe(5858);
        entry.EventId.Name.ShouldBe("InlinePopoverStaleCloseFailed");
        entry.Level.ShouldBe(LogLevel.Warning);
        entry.Message.ShouldNotContain(privateDetails);
        entry.Exception.ShouldBeNull();
        entry.State.Keys.ShouldHaveSingleItem().ShouldBe("{OriginalFormat}");
        GC.KeepAlive(first);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OpenAsyncIsolatesOnlyNonfatalLoggerFailures(bool fatal)
    {
        Exception? fatalCause = fatal
            ? (Exception)RuntimeHelpers.GetUninitializedObject(typeof(OutOfMemoryException))
            : null;
        InvalidOperationException failure = new("Logger failure", fatalCause);
        ILogger<InlinePopoverRegistry> logger = Substitute.For<ILogger<InlinePopoverRegistry>>();
        logger.IsEnabled(LogLevel.Warning).Returns(true);
        int logAttempts = 0;
        logger.WhenForAnyArgs(candidate => candidate.Log<Arg.AnyType>(default, default, default!, null, default!))
            .Do(_ =>
            {
                logAttempts++;
                throw failure;
            });
        InlinePopoverRegistry registry = new(logger);
        IInlinePopover first = Substitute.For<IInlinePopover>();
        IInlinePopover second = Substitute.For<IInlinePopover>();
        first.ClosePopoverAsync().Returns(Task.FromException(new InvalidOperationException("Stale close failure")));

        await registry.OpenAsync(first).ConfigureAwait(true);

        if (fatal)
        {
            InvalidOperationException observed =
                await Should.ThrowAsync<InvalidOperationException>(() => registry.OpenAsync(second)).ConfigureAwait(true);
            observed.ShouldBeSameAs(failure);
        }
        else
        {
            await registry.OpenAsync(second).ConfigureAwait(true);
            await registry.OpenAsync(Substitute.For<IInlinePopover>()).ConfigureAwait(true);
            await second.Received(1).ClosePopoverAsync().ConfigureAwait(true);
        }

        logAttempts.ShouldBe(1);
        GC.KeepAlive(first);
    }

    [Fact]
    public async Task FailedReconnectDismissalCanBeRetried() {
        InlinePopoverRegistry registry = new();
        IReconnectableInlinePopover popover = Substitute.For<IReconnectableInlinePopover>();
        popover.DismissOnReconnectAsync().Returns(
            Task.FromException<bool>(new InvalidOperationException("dismissal failed")),
            Task.FromResult(true));
        await registry.OpenAsync(popover).ConfigureAwait(true);

        _ = await Should.ThrowAsync<InvalidOperationException>(registry.DismissOnReconnectAsync).ConfigureAwait(true);
        (await registry.DismissOnReconnectAsync().ConfigureAwait(true)).ShouldBeTrue();
        (await registry.DismissOnReconnectAsync().ConfigureAwait(true)).ShouldBeFalse();
        await popover.Received(2).DismissOnReconnectAsync().ConfigureAwait(true);
    }

    /// <summary>Disposing the circuit releases a pending open without waiting for the legacy close.</summary>
    [Fact]
    public async Task OpenAsync_CircuitDisposedDuringClose_CancelsWaitAndRejectsLateOpens()
    {
        CapturingLogger<InlinePopoverRegistry> logger = new();
        ServiceCollection services = [];
        _ = services.AddSingleton<ILogger<InlinePopoverRegistry>>(logger);
        _ = services.AddHexalithFrontComposerQuickstart();
        using ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        using IServiceScope scope = provider.CreateScope();
        InlinePopoverRegistry registry = scope.ServiceProvider.GetRequiredService<InlinePopoverRegistry>();
        IInlinePopover first = Substitute.For<IInlinePopover>();
        IInlinePopover second = Substitute.For<IInlinePopover>();
        TaskCompletionSource close = new(TaskCreationOptions.RunContinuationsAsynchronously);
        first.ClosePopoverAsync().Returns(close.Task);

        await registry.OpenAsync(first).ConfigureAwait(true);
        Task opening = registry.OpenAsync(second);
        opening.IsCompleted.ShouldBeFalse();

        scope.Dispose();

        _ = await Should.ThrowAsync<OperationCanceledException>(
            () => opening.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken)).ConfigureAwait(true);
        opening.IsCanceled.ShouldBeTrue();
        close.Task.IsCompleted.ShouldBeFalse();
        close.SetException(new InvalidOperationException("Late close failure"));
        _ = await Should.ThrowAsync<OperationCanceledException>(() => registry.OpenAsync(first)).ConfigureAwait(true);
        await second.DidNotReceive().ClosePopoverAsync().ConfigureAwait(true);
        logger.Entries.ShouldBeEmpty();
        GC.KeepAlive(first);
    }

    /// <summary>A pending legacy close must not retain the disposed circuit through the late fault observer.</summary>
    [Fact]
    public void OpenAsync_ClosePendingAfterTeardown_DoesNotRetainCircuitContext()
    {
        TaskCompletionSource close = new(TaskCreationOptions.RunContinuationsAsynchronously);
        WeakReference<object> marker = AttachDetachedObserver(close.Task);

        GC.Collect();

        marker.TryGetTarget(out _).ShouldBeFalse();
        close.Task.IsCompleted.ShouldBeFalse();
        close.SetException(new InvalidOperationException("Late close failure"));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<object> AttachDetachedObserver(Task pendingClose)
    {
        using InlinePopoverRegistry registry = new();
        IInlinePopover first = Substitute.For<IInlinePopover>();
        IInlinePopover second = Substitute.For<IInlinePopover>();
        first.ClosePopoverAsync().Returns(_ =>
        {
            // Complete teardown before WhenAny so no worker stack still owns the context at collection.
            registry.Dispose();
            return pendingClose;
        });
        registry.OpenAsync(first).IsCompletedSuccessfully.ShouldBeTrue();

        AsyncLocal<object?> circuit = new() { Value = new object() };
        try
        {
            registry.OpenAsync(second).IsCanceled.ShouldBeTrue();
            GC.KeepAlive(first);
            return new WeakReference<object>(circuit.Value!);
        }
        finally
        {
            circuit.Value = null;
        }
    }

    [Fact]
    public async Task OpenAsync_PreviousCloseIsCanceled_PropagatesCancellation() {
        CapturingLogger<InlinePopoverRegistry> logger = new();
        InlinePopoverRegistry registry = new(logger);
        IInlinePopover first = Substitute.For<IInlinePopover>();
        IInlinePopover second = Substitute.For<IInlinePopover>();
        first.ClosePopoverAsync().Returns(Task.FromCanceled(new CancellationToken(canceled: true)));

        await registry.OpenAsync(first).ConfigureAwait(true);

        _ = await Should.ThrowAsync<OperationCanceledException>(() => registry.OpenAsync(second)).ConfigureAwait(true);
        logger.Entries.ShouldBeEmpty();
        GC.KeepAlive(first);
    }

    [Fact]
    public async Task OpenAsyncPropagatesWrappedFatalCloseFailure()
    {
        CapturingLogger<InlinePopoverRegistry> logger = new();
        InlinePopoverRegistry registry = new(logger);
        IInlinePopover first = Substitute.For<IInlinePopover>();
        IInlinePopover second = Substitute.For<IInlinePopover>();
        OutOfMemoryException fatal = (OutOfMemoryException)RuntimeHelpers.GetUninitializedObject(typeof(OutOfMemoryException));
        InvalidOperationException failure = new("Fatal close failure", fatal);
        first.ClosePopoverAsync().Returns(Task.FromException(failure));

        await registry.OpenAsync(first).ConfigureAwait(true);

        InvalidOperationException observed =
            await Should.ThrowAsync<InvalidOperationException>(() => registry.OpenAsync(second)).ConfigureAwait(true);
        observed.ShouldBeSameAs(failure);
        logger.Entries.ShouldBeEmpty();
        GC.KeepAlive(first);
    }
}
