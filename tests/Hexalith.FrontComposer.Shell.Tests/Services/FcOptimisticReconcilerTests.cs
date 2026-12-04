using Hexalith.FrontComposer.Contracts.Freshness;
using Hexalith.FrontComposer.Shell.Services.Feedback;
using NSubstitute;
using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Services;

public sealed class FcOptimisticReconcilerTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StrengthenedCurrentRequiresWitnessAndRetriesSoleFailedOrStaleConfirmation(bool failFirst)
    {
        var time = new Microsoft.Extensions.Time.Testing.FakeTimeProvider();
        var states = new List<FcReconcileState>();
        Action? confirm = null;
        bool witnessed = false;
        int reads = 0;
        var handle = Substitute.For<IDisposable>();
        var request = NewRequest(states) with
        {
            Subscribe = callback => { confirm = callback; return handle; },
            IsConnected = () => true,
            TimeProvider = time,
            OperationWitness = _ => Task.FromResult(witnessed),
            Reconcile = _ => ++reads == 1 && failFirst ? throw new IOException("read unavailable") : Task.FromResult(FcFreshnessStatus.Current),
        };
        Task run = new FcOptimisticReconciler().ExecuteAsync(request, TestContext.Current.CancellationToken);
        confirm!();
        run.IsCompleted.ShouldBeFalse();
        time.Advance(TimeSpan.FromSeconds(30));
        run.IsCompleted.ShouldBeFalse();
        witnessed = true;
        time.Advance(TimeSpan.FromSeconds(30));
        await run.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        reads.ShouldBe(3);
        confirm();
        reads.ShouldBe(3);
        states.Count(state => state == FcReconcileState.Reconciled).ShouldBe(1);
        handle.Received(1).Dispose();
        time.Advance(TimeSpan.FromMinutes(1));
        reads.ShouldBe(3);
    }

    [Fact]
    public async Task StrengthenedCatchUpRetainsOutageDuringAcceptance()
    {
        var states = new List<FcReconcileState>();
        long generation = 0;
        int reads = 0;
        var request = NewRequest(states) with
        {
            RecoveryGeneration = () => generation,
            IssueCommand = _ => { generation += 2; return Task.FromResult(true); },
            OperationWitness = _ => Task.FromResult(true),
            Reconcile = _ => { reads++; return Task.FromResult(FcFreshnessStatus.Current); },
        };
        await new FcOptimisticReconciler().ExecuteAsync(request, TestContext.Current.CancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        reads.ShouldBe(1);
        states.ShouldBe([FcReconcileState.Saving, FcReconcileState.Reconciled]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AcceptanceUsesConfirmOrFallbackAndDisposesSubscription(bool connected)
    {
        Action? confirm = null;
        var handle = Substitute.For<IDisposable>();
        var states = new List<FcReconcileState>();
        int reads = 0;
        var request = NewRequest(states) with
        {
            IsConnected = () => connected,
            RunFallback = (poll, _, token) => connected ? Task.CompletedTask : poll(token),
            Subscribe = callback => { confirm = callback; return handle; },
            Reconcile = _ => { reads++; return Task.FromResult(FcFreshnessStatus.Current); },
        };
        Task run = new FcOptimisticReconciler().ExecuteAsync(request, TestContext.Current.CancellationToken);
        if (connected)
        {
            reads.ShouldBe(0);
            confirm!();
            confirm();
        }
        await run.ConfigureAwait(true);
        confirm!();
        reads.ShouldBe(1);
        states.ShouldBe([FcReconcileState.Saving, FcReconcileState.Reconciled]);
        handle.Received(1).Dispose();
    }

    [Fact]
    public async Task SimultaneousAndLateConfirmationsCannotApplyTwice()
    {
        Action? confirm = null;
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var read = new TaskCompletionSource<FcFreshnessStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
        int reads = 0;
        var states = new List<FcReconcileState>();
        var request = NewRequest(states) with
        {
            IsConnected = () => true,
            Subscribe = callback => { confirm = callback; return Substitute.For<IDisposable>(); },
            Reconcile = _ => { reads++; entered.TrySetResult(); return read.Task; },
        };
        Task run = new FcOptimisticReconciler().ExecuteAsync(request, TestContext.Current.CancellationToken);
        confirm!();
        await entered.Task.ConfigureAwait(true);
        confirm();
        read.SetResult(FcFreshnessStatus.Current);
        await run.ConfigureAwait(true);
        confirm();
        reads.ShouldBe(1);
        states.Count(s => s == FcReconcileState.Reconciled).ShouldBe(1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RejectionAndCommandFailureRevertOnce(bool throws)
    {
        const int originalCount = 3;
        const int optimisticCount = 4;
        int displayedCount = originalCount;
        var observations = new List<(string Step, int Count)>();
        var commandFailure = new InvalidOperationException("synthetic command failure");
        Exception? reportedFailure = null;
        var request = NewRequest([]) with
        {
            ApplyOptimistic = () => displayedCount++,
            Announce = state => observations.Add((state.ToString(), displayedCount)),
            IssueCommand = _ =>
            {
                observations.Add(("dispatch", displayedCount));
                return throws ? throw commandFailure : Task.FromResult(false);
            },
            Revert = () =>
            {
                displayedCount = originalCount;
                observations.Add(("rollback", displayedCount));
            },
            Rejected = () => observations.Add(("rejected", displayedCount)),
            Failed = exception =>
            {
                reportedFailure = exception;
                observations.Add(("failed", displayedCount));
            },
            Reconcile = _ => throw new InvalidOperationException("must not reconcile"),
        };

        CancellationToken token = TestContext.Current.CancellationToken;
        await new FcOptimisticReconciler().ExecuteAsync(request, token).WaitAsync(TimeSpan.FromSeconds(5), token);

        observations.ShouldBe([
            (nameof(FcReconcileState.Saving), optimisticCount),
            ("dispatch", optimisticCount),
            ("rollback", originalCount),
            (throws ? "failed" : "rejected", originalCount),
        ]);
        displayedCount.ShouldBe(originalCount);
        if (throws)
        {
            reportedFailure.ShouldBeSameAs(commandFailure);
        }
        else
        {
            reportedFailure.ShouldBeNull();
        }
    }

    [Fact]
    public async Task StaleAndRetryableFailureContinueUntilCurrent()
    {
        Action? confirm = null;
        int reads = 0;
        int failures = 0;
        var states = new List<FcReconcileState>();
        var request = NewRequest(states) with
        {
            IsConnected = () => true,
            Subscribe = callback => { confirm = callback; return Substitute.For<IDisposable>(); },
            Reconcile = _ => ++reads switch
            {
                1 => Task.FromResult(FcFreshnessStatus.Stale),
                2 => throw new InvalidOperationException("synthetic"),
                _ => Task.FromResult(FcFreshnessStatus.Current),
            },
            ReadFailed = () => failures++,
        };
        Task run = new FcOptimisticReconciler().ExecuteAsync(request, TestContext.Current.CancellationToken);
        confirm!();
        confirm();
        run.IsCompleted.ShouldBeFalse();
        confirm();
        await run.ConfigureAwait(true);
        failures.ShouldBe(1);
        states.ShouldBe([FcReconcileState.Saving, FcReconcileState.Degraded, FcReconcileState.Reconciled]);
    }

    [Fact]
    public async Task CancellationDuringReadSuppressesLateFeedbackAndDisposes()
    {
        using var cancellation = new CancellationTokenSource();
        Action? confirm = null;
        var handle = Substitute.For<IDisposable>();
        var states = new List<FcReconcileState>();
        var read = new TaskCompletionSource<FcFreshnessStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
        var request = NewRequest(states) with
        {
            IsConnected = () => true,
            Subscribe = callback => { confirm = callback; return handle; },
            Reconcile = _ => read.Task,
        };
        Task run = new FcOptimisticReconciler().ExecuteAsync(request, cancellation.Token);
        confirm!();
        await cancellation.CancelAsync().ConfigureAwait(true);
        read.SetResult(FcFreshnessStatus.Current);
        await run.ConfigureAwait(true);
        confirm();
        states.ShouldBe([FcReconcileState.Saving]);
        handle.Received(1).Dispose();
    }

    [Fact]
    public async Task CommandFaultAfterCallerCancellationAbandonsWithoutFailureFeedback()
    {
        using var cancellation = new CancellationTokenSource();
        var command = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var states = new List<FcReconcileState>();
        var request = NewRequest(states) with { IssueCommand = _ => command.Task };
        Task run = new FcOptimisticReconciler().ExecuteAsync(request, cancellation.Token);
        await cancellation.CancelAsync();
        command.SetException(new InvalidOperationException("abandoned command"));
        await run.WaitAsync(TestContext.Current.CancellationToken);
        states.ShouldBe([FcReconcileState.Saving]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RejectionCallbackFaultPropagatesWithoutSecondRollbackOrFailure(bool rollbackThrows)
    {
        int reverts = 0;
        int failures = 0;
        var fault = new InvalidOperationException("caller callback");
        var request = NewRequest([]) with
        {
            IssueCommand = _ => Task.FromResult(false),
            Revert = () => { reverts++; if (rollbackThrows) throw fault; },
            Rejected = () => throw fault,
            Failed = _ => failures++,
        };
        (await Should.ThrowAsync<InvalidOperationException>(() => new FcOptimisticReconciler()
            .ExecuteAsync(request, TestContext.Current.CancellationToken))).ShouldBeSameAs(fault);
        reverts.ShouldBe(1);
        failures.ShouldBe(0);
    }

    [Theory]
    [InlineData("reconciled", true)]
    [InlineData("degraded", true)]
    [InlineData("read-failed", true)]
    [InlineData("reconciled", false)]
    [InlineData("read-failed", false)]
    public async Task ReconcileCallbackFaultTerminatesAndDisposes(string callback, bool connected)
    {
        Action? confirm = null;
        var handle = Substitute.For<IDisposable>();
        var fault = new InvalidOperationException("caller callback");
        int reads = 0;
        var request = NewRequest([]) with
        {
            IsConnected = () => connected,
            Subscribe = action => { confirm = action; return handle; },
            Reconcile = _ =>
            {
                reads++;
                return callback == "read-failed" ? throw new IOException("retryable read")
                    : Task.FromResult(callback == "degraded" ? FcFreshnessStatus.Stale : FcFreshnessStatus.Current);
            },
            ReadFailed = () => throw fault,
            Announce = state => { if (state != FcReconcileState.Saving) throw fault; },
        };
        Task run = new FcOptimisticReconciler().ExecuteAsync(request, TestContext.Current.CancellationToken);
        confirm!();
        (await Should.ThrowAsync<InvalidOperationException>(() => run.WaitAsync(
            TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken))).ShouldBeSameAs(fault);
        confirm!();
        reads.ShouldBe(1);
        handle.Received(1).Dispose();
    }

    /// <summary>Verifies that a polling driver stops through the terminal predicate after a feedback callback faults.</summary>
    /// <param name="readFails">Whether to fault the read-failure callback rather than the degraded announcement.</param>
    /// <param name="inFlight">Whether the poll read is held until the operation is waiting asynchronously.</param>
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public async Task FallbackCompletionPredicateStopsDriverAfterCallbackFault(bool readFails, bool inFlight)
    {
        TimeSpan timeout = TimeSpan.FromSeconds(5);
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        using var ticks = new SemaphoreSlim(1);
        var readStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var pendingRead = new TaskCompletionSource<FcFreshnessStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
        var readFault = new IOException("synthetic retryable read");
        var handle = Substitute.For<IDisposable>();
        var fault = new InvalidOperationException("synthetic presentation failure");
        var states = new List<FcReconcileState>();
        Action? confirm = null;
        int reads = 0;
        int readFailures = 0;
        bool stoppedThroughPredicate = false;
        bool confirmedBeforeLifetimeCancellation = false;
        var request = NewRequest(states) with
        {
            Subscribe = callback => { confirm = callback; return handle; },
            Reconcile = readToken =>
            {
                reads++;
                if (inFlight)
                {
                    readStarted.TrySetResult();
                    return pendingRead.Task.WaitAsync(readToken);
                }

                return readFails
                    ? Task.FromException<FcFreshnessStatus>(readFault)
                    : Task.FromResult(FcFreshnessStatus.Stale);
            },
            ReadFailed = () => { readFailures++; throw fault; },
            Announce = state =>
            {
                states.Add(state);
                if (state == FcReconcileState.Degraded)
                {
                    throw fault;
                }
            },
            RunFallback = async (poll, done, token) =>
            {
                while (!done())
                {
                    // There is no second tick: only the terminal predicate or lifetime
                    // cancellation can stop the loop after its first poll.
                    await ticks.WaitAsync(token).ConfigureAwait(false);
                    await poll(token).ConfigureAwait(false);
                    if (!inFlight)
                    {
                        // This driver is still running inline, before the operation starts teardown.
                        confirmedBeforeLifetimeCancellation = !token.IsCancellationRequested;
                        confirm?.Invoke();
                    }
                }

                stoppedThroughPredicate = true;
            },
        };

        CancellationToken token = lifetime.Token;
        Task run = new FcOptimisticReconciler().ExecuteAsync(request, token);
        try
        {
            if (inFlight)
            {
                await readStarted.Task.WaitAsync(timeout, token);
                run.IsCompleted.ShouldBeFalse();
                if (readFails)
                {
                    pendingRead.SetException(readFault);
                }
                else
                {
                    pendingRead.SetResult(FcFreshnessStatus.Stale);
                }
            }

            (await Should.ThrowAsync<InvalidOperationException>(() => run.WaitAsync(timeout, token))).ShouldBeSameAs(fault);
        }
        finally
        {
            if (!run.IsCompleted)
            {
                await lifetime.CancelAsync();
                pendingRead.TrySetCanceled(token);
                try
                {
                    await run.WaitAsync(timeout, CancellationToken.None);
                }
                catch (InvalidOperationException exception) when (ReferenceEquals(exception, fault))
                {
                    // Preserve the assertion failure that triggered cleanup.
                }
            }
        }

        stoppedThroughPredicate.ShouldBeTrue();
        if (!inFlight)
        {
            confirmedBeforeLifetimeCancellation.ShouldBeTrue();
        }
        reads.ShouldBe(1);
        readFailures.ShouldBe(readFails ? 1 : 0);
        states.ShouldBe(readFails ? [FcReconcileState.Saving] : [FcReconcileState.Saving, FcReconcileState.Degraded]);
        handle.Received(1).Dispose();

        confirm.ShouldNotBeNull().Invoke();
        reads.ShouldBe(1);
    }

    [Fact]
    public async Task ConfirmationDuringCommandIsRecoveredByInitialRead()
    {
        Action? confirm = null;
        bool published = false;
        int reads = 0;
        var states = new List<FcReconcileState>();
        var request = NewRequest(states) with
        {
            IssueCommand = _ => { published = true; confirm?.Invoke(); return Task.FromResult(true); },
            Subscribe = callback => { confirm = callback; return Substitute.For<IDisposable>(); },
            Reconcile = _ => { reads++; return Task.FromResult(published ? FcFreshnessStatus.Current : FcFreshnessStatus.Stale); },
            IsConnected = () => true,
        };
        await new FcOptimisticReconciler().ExecuteAsync(request, TestContext.Current.CancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        reads.ShouldBe(1);
        states.ShouldBe([FcReconcileState.Saving, FcReconcileState.Reconciled]);
    }

    [Fact]
    public async Task DelayedTransportReadinessRecoversWithoutAnotherConfirmation()
    {
        Action? ready = null;
        var registrationReady = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        bool published = false;
        int reads = 0;
        var states = new List<FcReconcileState>();
        var request = NewRequest(states) with
        {
            WaitForSubscriptionAsync = (_, token) => registrationReady.Task.WaitAsync(token),
            IssueCommand = _ => { published = true; ready!(); return Task.FromResult(true); },
            Subscribe = callback => { ready = callback; return Substitute.For<IDisposable>(); },
            IsConnected = () => true,
            RunFallback = (_, _, _) => Task.CompletedTask,
            Reconcile = _ => { reads++; return Task.FromResult(published ? FcFreshnessStatus.Current : FcFreshnessStatus.Stale); },
        };
        Task run = new FcOptimisticReconciler().ExecuteAsync(request, TestContext.Current.CancellationToken);
        run.IsCompleted.ShouldBeFalse();
        published.ShouldBeFalse();
        reads.ShouldBe(0);
        registrationReady.SetResult();
        await run.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        reads.ShouldBe(1);
        states.Count(state => state == FcReconcileState.Reconciled).ShouldBe(1);
    }

    [Fact]
    public async Task FallbackObservesRepeatedDisconnectionsAndIsDrainedAtCompletion()
    {
        using var ticks = new SemaphoreSlim(0);
        using var observed = new SemaphoreSlim(0);
        bool connected = true;
        bool current = false;
        bool driverActive = false;
        int reads = 0;
        var request = NewRequest([]) with
        {
            IsConnected = () => connected,
            Reconcile = _ => { reads++; return Task.FromResult(current ? FcFreshnessStatus.Current : FcFreshnessStatus.Stale); },
            RunFallback = async (poll, done, token) =>
            {
                driverActive = true;
                try
                {
                    while (!done())
                    {
                        await ticks.WaitAsync(token).ConfigureAwait(false);
                        if (!connected) await poll(token).ConfigureAwait(false);
                        observed.Release();
                    }
                }
                finally
                {
                    driverActive = false;
                }
            },
        };
        Task run = new FcOptimisticReconciler().ExecuteAsync(request, TestContext.Current.CancellationToken);
        driverActive.ShouldBeTrue();
        connected = false;
        ticks.Release();
        await observed.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        reads.ShouldBe(1);
        connected = true;
        ticks.Release();
        await observed.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        reads.ShouldBe(1);
        connected = false;
        current = true;
        ticks.Release();
        await run.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        reads.ShouldBe(2);
        driverActive.ShouldBeFalse();
    }

    [Fact]
    public async Task Fallback_WhenAttemptAlreadyCanceled_SkipsReadAndAllowsNextAttemptAsync()
    {
        int reads = 0;
        int readsAfterCanceledPoll = -1;
        int connectivityChecks = 0;
        int checksAfterCanceledPoll = -1;
        int failures = 0;
        var states = new List<FcReconcileState>();
        var request = NewRequest(states) with
        {
            IsConnected = () =>
            {
                connectivityChecks++;
                return false;
            },
            RunFallback = async (poll, _, token) =>
            {
                await poll(new CancellationToken(canceled: true)).ConfigureAwait(false);
                readsAfterCanceledPoll = reads;
                checksAfterCanceledPoll = connectivityChecks;
                await poll(token).ConfigureAwait(false);
            },
            Reconcile = _ =>
            {
                reads++;
                return Task.FromResult(FcFreshnessStatus.Current);
            },
            ReadFailed = () => failures++,
        };

        await new FcOptimisticReconciler().ExecuteAsync(request, TestContext.Current.CancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        readsAfterCanceledPoll.ShouldBe(0);
        checksAfterCanceledPoll.ShouldBe(0);
        reads.ShouldBe(1);
        failures.ShouldBe(0);
        states.ShouldBe([FcReconcileState.Saving, FcReconcileState.Reconciled]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Fallback_WhenLinkedCancellationPropagationIsDelayed_SuppressesFeedbackAsync(bool readFaults)
    {
        using var operation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        using var attempt = new CancellationTokenSource();
        using var releaseCancellation = new ManualResetEventSlim();
        var blockingCallbackEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var read = new TaskCompletionSource<FcFreshnessStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
        var attemptFinished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var states = new List<FcReconcileState>();
        CancellationToken readToken = default;
        int failures = 0;
        var request = NewRequest(states) with
        {
            RunFallback = async (poll, _, _) =>
            {
                await poll(attempt.Token).ConfigureAwait(false);
                attemptFinished.SetResult();
            },
            Reconcile = token =>
            {
                readToken = token;
                return read.Task;
            },
            ReadFailed = () => failures++,
        };
        Task run = new FcOptimisticReconciler().ExecuteAsync(request, operation.Token);
        // Register after the linked source so LIFO notification reaches this callback first.
        using CancellationTokenRegistration registration = attempt.Token.Register(() =>
        {
            blockingCallbackEntered.SetResult();
            _ = releaseCancellation.Wait(TimeSpan.FromSeconds(15));
        });
        Task cancel = attempt.CancelAsync();
        try
        {
            await blockingCallbackEntered.Task.WaitAsync(TimeSpan.FromSeconds(5), operation.Token);
            attempt.IsCancellationRequested.ShouldBeTrue();
            readToken.IsCancellationRequested.ShouldBeFalse();
            if (readFaults)
            {
                read.SetException(new IOException("read transport stopped"));
            }
            else
            {
                read.SetResult(FcFreshnessStatus.Current);
            }

            await attemptFinished.Task.WaitAsync(TimeSpan.FromSeconds(5), operation.Token);
            run.IsCompleted.ShouldBeFalse();
            states.ShouldBe([FcReconcileState.Saving]);
            failures.ShouldBe(0);
        }
        finally
        {
            releaseCancellation.Set();
            read.TrySetResult(FcFreshnessStatus.Current);
            await cancel.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            await operation.CancelAsync();
            await run.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        }
    }

    [Fact]
    public async Task Fallback_WhenOperationCanceled_CancelsReadUsingIndependentAttemptTokenAsync()
    {
        using var operation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        using var attempt = new CancellationTokenSource();
        var read = new TaskCompletionSource<FcFreshnessStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
        var states = new List<FcReconcileState>();
        CancellationToken readToken = default;
        var request = NewRequest(states) with
        {
            RunFallback = (poll, _, _) => poll(attempt.Token),
            Reconcile = token =>
            {
                readToken = token;
                return read.Task.WaitAsync(token);
            },
        };
        Task run = new FcOptimisticReconciler().ExecuteAsync(request, operation.Token);
        try
        {
            await operation.CancelAsync();
            readToken.IsCancellationRequested.ShouldBeTrue();
            attempt.IsCancellationRequested.ShouldBeFalse();
            await run.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            states.ShouldBe([FcReconcileState.Saving]);
        }
        finally
        {
            read.TrySetResult(FcFreshnessStatus.Current);
            await run.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task Fallback_WhenActiveAttemptCanceled_DiscardsResultWithoutEndingOperationAsync(
        bool cancelDuringWitness, bool honorsCancellation)
    {
        using var operation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        using var attempt = new CancellationTokenSource();
        var entered = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var attemptFinished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var retry = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var states = new List<FcReconcileState>();
        int reads = 0;
        int witnesses = 0;
        int failures = 0;

        Task PauseAttemptAsync(CancellationToken token)
        {
            entered.SetResult(token);
            return honorsCancellation ? release.Task.WaitAsync(token) : release.Task;
        }

        var request = NewRequest(states) with
        {
            TimeProvider = new Microsoft.Extensions.Time.Testing.FakeTimeProvider(),
            RunFallback = async (poll, _, token) =>
            {
                await poll(attempt.Token).ConfigureAwait(false);
                attemptFinished.SetResult();
                await retry.Task.WaitAsync(token).ConfigureAwait(false);
                await poll(token).ConfigureAwait(false);
            },
            Reconcile = async token =>
            {
                if (++reads == 1 && !cancelDuringWitness)
                {
                    await PauseAttemptAsync(token).ConfigureAwait(false);
                }

                return FcFreshnessStatus.Current;
            },
            OperationWitness = async token =>
            {
                witnesses++;
                if (reads == 1 && cancelDuringWitness)
                {
                    await PauseAttemptAsync(token).ConfigureAwait(false);
                }

                return true;
            },
            ReadFailed = () => failures++,
        };
        Task run = new FcOptimisticReconciler().ExecuteAsync(request, operation.Token);
        try
        {
            CancellationToken readToken = await entered.Task.WaitAsync(TimeSpan.FromSeconds(5), operation.Token);
            await attempt.CancelAsync();
            readToken.IsCancellationRequested.ShouldBeTrue();
            operation.IsCancellationRequested.ShouldBeFalse();
            if (!honorsCancellation)
            {
                release.SetResult();
            }

            await attemptFinished.Task.WaitAsync(TimeSpan.FromSeconds(5), operation.Token);
            run.IsCompleted.ShouldBeFalse();
            states.ShouldBe([FcReconcileState.Saving]);
            failures.ShouldBe(0);
            witnesses.ShouldBe(cancelDuringWitness ? 1 : 0);

            retry.SetResult();
            await run.WaitAsync(TimeSpan.FromSeconds(5), operation.Token);
            reads.ShouldBe(2);
            witnesses.ShouldBe(cancelDuringWitness ? 2 : 1);
            states.ShouldBe([FcReconcileState.Saving, FcReconcileState.Reconciled]);
        }
        finally
        {
            release.TrySetResult();
            await operation.CancelAsync();
            await run.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        }
    }

    [Fact]
    public async Task Fallback_WhenWaitingAttemptCanceled_ReleasesWaitWithoutInterruptingActiveReadAsync()
    {
        using var operation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        using var waitingAttempt = new CancellationTokenSource();
        var read = new TaskCompletionSource<FcFreshnessStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
        var states = new List<FcReconcileState>();
        Func<CancellationToken, Task>? poll = null;
        CancellationToken activeReadToken = default;
        int reads = 0;
        var request = NewRequest(states) with
        {
            RunFallback = (attempt, _, _) =>
            {
                poll = attempt;
                return Task.CompletedTask;
            },
            Reconcile = token =>
            {
                reads++;
                activeReadToken = token;
                return read.Task;
            },
        };
        Task run = new FcOptimisticReconciler().ExecuteAsync(request, operation.Token);
        Task active = poll!(CancellationToken.None);
        Task waiting = poll(waitingAttempt.Token);
        try
        {
            waiting.IsCompleted.ShouldBeFalse();
            await waitingAttempt.CancelAsync();
            await waiting.WaitAsync(TimeSpan.FromSeconds(5), operation.Token);
            active.IsCompleted.ShouldBeFalse();
            activeReadToken.IsCancellationRequested.ShouldBeFalse();
            reads.ShouldBe(1);
            read.SetResult(FcFreshnessStatus.Current);
            await run.WaitAsync(TimeSpan.FromSeconds(5), operation.Token);
            states.ShouldBe([FcReconcileState.Saving, FcReconcileState.Reconciled]);
        }
        finally
        {
            read.TrySetResult(FcFreshnessStatus.Current);
            await operation.CancelAsync();
            await Task.WhenAll(active, waiting, run)
                .WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        }
    }

    [Fact]
    public async Task ConnectedDirectPollFallbackCannotReadOldCurrent()
    {
        using var cancellation = new CancellationTokenSource();
        Action? confirm = null;
        int reads = 0;
        var states = new List<FcReconcileState>();
        Task run = new FcOptimisticReconciler().ExecuteAsync(NewRequest(states) with
        {
            Subscribe = callback => { confirm = callback; return Substitute.For<IDisposable>(); },
            IsConnected = () => true,
            RunFallback = (poll, _, token) => poll(token),
            Reconcile = _ => { reads++; return Task.FromResult(FcFreshnessStatus.Current); },
        }, cancellation.Token);
        reads.ShouldBe(0);
        run.IsCompleted.ShouldBeFalse();
        confirm!();
        await run.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        reads.ShouldBe(1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task BufferedConfirmationCannotReconcileRejectedOrCancelledCommand(bool cancel)
    {
        using var cancellation = new CancellationTokenSource();
        Action? confirm = null;
        int reads = 0;
        int reverts = 0;
        var handle = Substitute.For<IDisposable>();
        await new FcOptimisticReconciler().ExecuteAsync(NewRequest([]) with
        {
            Subscribe = callback => { confirm = callback; return handle; },
            IssueCommand = token =>
            {
                confirm!();
                if (cancel)
                {
                    cancellation.Cancel();
                    token.ThrowIfCancellationRequested();
                }
                return Task.FromResult(false);
            },
            Reconcile = _ => { reads++; return Task.FromResult(FcFreshnessStatus.Current); },
            Revert = () => reverts++,
            Rejected = () => { },
        }, cancellation.Token).WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        reads.ShouldBe(0);
        reverts.ShouldBe(cancel ? 0 : 1);
        handle.Received(1).Dispose();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SubscriptionAcquisitionFailureRevertsOnceOrSilentlyAbandonsBeforeDispatch(bool cancel)
    {
        using var cancellation = new CancellationTokenSource();
        int commands = 0;
        int reverts = 0;
        int failures = 0;
        var fault = new InvalidOperationException("synthetic subscribe failure");
        await new FcOptimisticReconciler().ExecuteAsync(NewRequest([]) with
        {
            Subscribe = _ =>
            {
                if (cancel) cancellation.Cancel();
                throw fault;
            },
            IssueCommand = _ => { commands++; return Task.FromResult(true); },
            Revert = () => reverts++,
            Failed = exception => { exception.ShouldBeSameAs(fault); failures++; },
        }, cancellation.Token).WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        commands.ShouldBe(0);
        reverts.ShouldBe(cancel ? 0 : 1);
        failures.ShouldBe(cancel ? 0 : 1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AsynchronousSubscriptionDisposalIsAwaitedExactlyOnce(bool cancel)
    {
        using var cancellation = new CancellationTokenSource();
        Action? confirm = null;
        var removal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var handle = new DelayedReconcileSubscription(removal.Task);
        Task run = new FcOptimisticReconciler().ExecuteAsync(NewRequest([]) with
        {
            Subscribe = callback => { confirm = callback; return handle; },
        }, cancellation.Token);
        if (cancel) await cancellation.CancelAsync();
        else confirm!();
        await handle.DisposalStarted.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        run.IsCompleted.ShouldBeFalse();
        handle.DisposeCalls.ShouldBe(0);
        removal.SetResult();
        await run.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        handle.AsyncDisposeCalls.ShouldBe(1);
        handle.DisposeCalls.ShouldBe(0);
    }

    [Fact]
    public async Task ThrowingDisposalStillDrainsFallbackAndActiveRead()
    {
        using var cancellation = new CancellationTokenSource();
        Action? confirm = null;
        var read = new TaskCompletionSource<FcFreshnessStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
        var readExited = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var driver = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var fault = new InvalidOperationException("synthetic asynchronous disposal failure");
        var handle = new DelayedReconcileSubscription(Task.CompletedTask, fault);
        Task run = new FcOptimisticReconciler().ExecuteAsync(NewRequest([]) with
        {
            Subscribe = callback => { confirm = callback; return handle; },
            IsConnected = () => true,
            Reconcile = async _ =>
            {
                try { return await read.Task.ConfigureAwait(false); }
                finally { readExited.TrySetResult(); }
            },
            RunFallback = (_, _, _) => driver.Task,
        }, cancellation.Token);
        confirm!();
        await cancellation.CancelAsync();
        await handle.DisposalStarted.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        run.IsCompleted.ShouldBeFalse();
        read.SetResult(FcFreshnessStatus.Current);
        await readExited.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        run.IsCompleted.ShouldBeFalse();
        driver.SetResult();
        (await Should.ThrowAsync<InvalidOperationException>(() => run.WaitAsync(
            TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken))).ShouldBeSameAs(fault);
        handle.AsyncDisposeCalls.ShouldBe(1);
        handle.DisposeCalls.ShouldBe(0);
    }

    [Fact]
    public async Task CancellationCallbackFailureStillAwaitsRemovalAndFallback()
    {
        Action? confirm = null;
        var removal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var driver = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var handle = new DelayedReconcileSubscription(removal.Task);
        CancellationTokenRegistration faulting = default;
        Task run = new FcOptimisticReconciler().ExecuteAsync(NewRequest([]) with
        {
            Subscribe = callback => { confirm = callback; return handle; },
            Reconcile = token =>
            {
                faulting = token.Register(() => throw new InvalidOperationException("synthetic cancellation callback"));
                return Task.FromResult(FcFreshnessStatus.Current);
            },
            RunFallback = (_, _, _) => driver.Task,
        }, TestContext.Current.CancellationToken);
        confirm!();
        await handle.DisposalStarted.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        run.IsCompleted.ShouldBeFalse();
        removal.SetResult();
        run.IsCompleted.ShouldBeFalse();
        driver.SetResult();
        await Should.ThrowAsync<AggregateException>(() => run.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        faulting.Dispose();
        handle.AsyncDisposeCalls.ShouldBe(1);
        handle.DisposeCalls.ShouldBe(0);
    }

    private static FcOptimisticReconcileRequest NewRequest(List<FcReconcileState> states) => new()
    {
        ApplyOptimistic = () => { },
        IssueCommand = _ => Task.FromResult(true),
        Reconcile = _ => Task.FromResult(FcFreshnessStatus.Current),
        Revert = () => throw new InvalidOperationException("unexpected rollback"),
        Rejected = () => throw new InvalidOperationException("unexpected rejection"),
        Failed = _ => throw new InvalidOperationException("unexpected failure"),
        Announce = states.Add,
        Subscribe = _ => Substitute.For<IDisposable>(),
        IsConnected = () => false,
        RunFallback = (_, _, _) => Task.CompletedTask,
    };
}
