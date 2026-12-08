using System.Security.Claims;

using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Mcp.Invocation;

using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Regression tests for DW-1308 verifying that <see cref="FrontComposerMcpProjectionReader.AwaitDynamic"/>
/// supports both <see cref="Task{TResult}"/> and <see cref="ValueTask{TResult}"/> (sync, async,
/// <see cref="System.Threading.Tasks.Sources.IValueTaskSource{TResult}"/>, faulted, canceled, and null result)
/// while failing closed on null, non-generic, or unsupported objects.
/// </summary>
public sealed class ProjectionReaderAwaitDynamicTests
{
    /// <summary>Verifies that a synchronously completed generic task returns its unwrapped result.</summary>
    [Fact]
    public async Task AwaitDynamicWithCompletedTaskReturnsQueryResultAsync()
    {
        QueryResult<string> expected = new(["row-1"], 1, "etag-1");

        object actual = await FrontComposerMcpProjectionReader.AwaitDynamic(Task.FromResult(expected));

        actual.ShouldBeSameAs(expected);
    }

    /// <summary>Verifies that an asynchronously completing generic task returns its unwrapped result.</summary>
    [Fact]
    public async Task AwaitDynamicWithAsyncTaskReturnsQueryResultAsync()
    {
        QueryResult<string> expected = new(["row-async"], 1, "etag-2");
        TaskCompletionSource<QueryResult<string>> tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);

        Task<object> pending = FrontComposerMcpProjectionReader.AwaitDynamic(tcs.Task);
        pending.IsCompleted.ShouldBeFalse();

        tcs.SetResult(expected);
        object actual = await pending.ConfigureAwait(true);

        actual.ShouldBeSameAs(expected);
    }

    /// <summary>Verifies that a faulted generic task propagates its original exception.</summary>
    [Fact]
    public async Task AwaitDynamicWithFaultedTaskPropagatesInnerExceptionAsync()
    {
        Task<QueryResult<string>> faulted = Task.FromException<QueryResult<string>>(
            new InvalidOperationException("task-query-boom"));

        InvalidOperationException ex = await Should.ThrowAsync<InvalidOperationException>(
            () => FrontComposerMcpProjectionReader.AwaitDynamic(faulted));

        ex.Message.ShouldBe("task-query-boom");
    }

    /// <summary>Verifies that a canceled generic task propagates cancellation.</summary>
    [Fact]
    public async Task AwaitDynamicWithCanceledTaskPropagatesOperationCanceledExceptionAsync()
    {
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();
        Task<QueryResult<string>> canceled = Task.FromCanceled<QueryResult<string>>(cts.Token);

        OperationCanceledException ex = await Should.ThrowAsync<OperationCanceledException>(
            () => FrontComposerMcpProjectionReader.AwaitDynamic(canceled));

        ex.CancellationToken.ShouldBe(cts.Token);
    }

    /// <summary>Verifies that a generic task resolving to null fails closed as DownstreamFailed.</summary>
    [Fact]
    public async Task AwaitDynamicWithNullResultTaskFailsClosedWithDownstreamFailedAsync()
    {
        Task<QueryResult<string>?> nullTask = Task.FromResult<QueryResult<string>?>(null);

        FrontComposerMcpException ex = await Should.ThrowAsync<FrontComposerMcpException>(
            () => FrontComposerMcpProjectionReader.AwaitDynamic(nullTask));

        ex.Category.ShouldBe(FrontComposerMcpFailureCategory.DownstreamFailed);
    }

    /// <summary>Verifies that a synchronously completed generic value task returns its unwrapped result.</summary>
    [Fact]
    public async Task AwaitDynamicWithCompletedValueTaskReturnsQueryResultAsync()
    {
        QueryResult<string> expected = new(["vt-row-1"], 1, "vt-etag-1");
        ValueTask<QueryResult<string>> valueTask = ValueTask.FromResult(expected);

        object actual = await FrontComposerMcpProjectionReader.AwaitDynamic(valueTask);

        actual.ShouldBeSameAs(expected);
    }

    /// <summary>Verifies that an async task-backed generic value task returns its unwrapped result.</summary>
    [Fact]
    public async Task AwaitDynamicWithAsyncTaskBackedValueTaskReturnsQueryResultAsync()
    {
        QueryResult<string> expected = new(["vt-row-async"], 1, "vt-etag-2");
        TaskCompletionSource<QueryResult<string>> tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        ValueTask<QueryResult<string>> valueTask = new(tcs.Task);

        Task<object> pending = FrontComposerMcpProjectionReader.AwaitDynamic(valueTask);
        pending.IsCompleted.ShouldBeFalse();

        tcs.SetResult(expected);
        object actual = await pending.ConfigureAwait(true);

        actual.ShouldBeSameAs(expected);
    }

    /// <summary>Verifies that an already-completed custom IValueTaskSource-backed value task returns its result.</summary>
    [Fact]
    public async Task AwaitDynamicWithSynchronouslyCompletedValueTaskSourceReturnsQueryResultAsync()
    {
        QueryResult<string> expected = new(["vts-sync"], 1, "vts-etag-1");
        ManualValueTaskSource<QueryResult<string>> source = new();
        ValueTask<QueryResult<string>> valueTask = source.AsValueTask();
        source.SetResult(expected);

        object actual = await FrontComposerMcpProjectionReader.AwaitDynamic(valueTask);

        actual.ShouldBeSameAs(expected);
        source.GetResultCallCount.ShouldBe(1);
    }

    /// <summary>Verifies that an asynchronously completing custom IValueTaskSource-backed value task returns its result.</summary>
    [Fact]
    public async Task AwaitDynamicWithAsynchronouslyCompletedValueTaskSourceReturnsQueryResultAsync()
    {
        QueryResult<string> expected = new(["vts-async"], 1, "vts-etag-2");
        ManualValueTaskSource<QueryResult<string>> source = new();
        ValueTask<QueryResult<string>> valueTask = source.AsValueTask();

        Task<object> pending = FrontComposerMcpProjectionReader.AwaitDynamic(valueTask);
        pending.IsCompleted.ShouldBeFalse();

        source.SetResult(expected);
        object actual = await pending.ConfigureAwait(true);

        actual.ShouldBeSameAs(expected);
        source.GetResultCallCount.ShouldBe(1);
    }

    /// <summary>Verifies that a faulted generic value task propagates its original exception.</summary>
    [Fact]
    public async Task AwaitDynamicWithFaultedValueTaskPropagatesInnerExceptionAsync()
    {
        ValueTask<QueryResult<string>> faulted = ValueTask.FromException<QueryResult<string>>(
            new TimeoutException("valuetask-query-timeout"));

        TimeoutException ex = await Should.ThrowAsync<TimeoutException>(
            () => FrontComposerMcpProjectionReader.AwaitDynamic(faulted));

        ex.Message.ShouldBe("valuetask-query-timeout");
    }

    /// <summary>Verifies that a faulted IValueTaskSource-backed value task propagates its original exception.</summary>
    /// <param name="completeBeforeAwait">Whether the source faults before AwaitDynamic is called.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AwaitDynamicWithFaultedValueTaskSourcePropagatesInnerExceptionAsync(bool completeBeforeAwait)
    {
        ManualValueTaskSource<QueryResult<string>> source = new();
        ValueTask<QueryResult<string>> valueTask = source.AsValueTask();

        if (completeBeforeAwait)
        {
            source.SetException(new InvalidOperationException("vts-boom"));
        }

        Task<object> pending = FrontComposerMcpProjectionReader.AwaitDynamic(valueTask);

        if (!completeBeforeAwait)
        {
            pending.IsCompleted.ShouldBeFalse();
            source.SetException(new InvalidOperationException("vts-boom"));
        }

        InvalidOperationException ex = await Should.ThrowAsync<InvalidOperationException>(() => pending);
        ex.Message.ShouldBe("vts-boom");
        source.GetResultCallCount.ShouldBe(1);
    }

    /// <summary>Verifies that a canceled generic value task propagates cancellation.</summary>
    [Fact]
    public async Task AwaitDynamicWithCanceledValueTaskPropagatesOperationCanceledExceptionAsync()
    {
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();
        ValueTask<QueryResult<string>> canceled = ValueTask.FromCanceled<QueryResult<string>>(cts.Token);

        OperationCanceledException ex = await Should.ThrowAsync<OperationCanceledException>(
            () => FrontComposerMcpProjectionReader.AwaitDynamic(canceled));

        ex.CancellationToken.ShouldBe(cts.Token);
    }

    /// <summary>Verifies that a canceled IValueTaskSource-backed value task propagates cancellation.</summary>
    /// <param name="completeBeforeAwait">Whether the source cancels before AwaitDynamic is called.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AwaitDynamicWithCanceledValueTaskSourcePropagatesOperationCanceledExceptionAsync(bool completeBeforeAwait)
    {
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();
        ManualValueTaskSource<QueryResult<string>> source = new();
        ValueTask<QueryResult<string>> valueTask = source.AsValueTask();

        if (completeBeforeAwait)
        {
            source.SetException(new OperationCanceledException(cts.Token));
        }

        Task<object> pending = FrontComposerMcpProjectionReader.AwaitDynamic(valueTask);

        if (!completeBeforeAwait)
        {
            pending.IsCompleted.ShouldBeFalse();
            source.SetException(new OperationCanceledException(cts.Token));
        }

        OperationCanceledException ex = await Should.ThrowAsync<OperationCanceledException>(() => pending);
        ex.CancellationToken.ShouldBe(cts.Token);
        source.GetResultCallCount.ShouldBe(1);
    }

    /// <summary>Verifies that a generic value task resolving to null fails closed as DownstreamFailed.</summary>
    /// <param name="useDefaultValueTask">Whether to use default(ValueTask&lt;T&gt;) instead of ValueTask.FromResult(null).</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AwaitDynamicWithNullResultValueTaskFailsClosedWithDownstreamFailedAsync(bool useDefaultValueTask)
    {
        ValueTask<QueryResult<string>?> nullValueTask = useDefaultValueTask
            ? default
            : ValueTask.FromResult<QueryResult<string>?>(null);

        FrontComposerMcpException ex = await Should.ThrowAsync<FrontComposerMcpException>(
            () => FrontComposerMcpProjectionReader.AwaitDynamic(nullValueTask));

        ex.Category.ShouldBe(FrontComposerMcpFailureCategory.DownstreamFailed);
    }

    /// <summary>Verifies that an IValueTaskSource-backed value task resolving to null fails closed as DownstreamFailed.</summary>
    [Fact]
    public async Task AwaitDynamicWithNullResultValueTaskSourceFailsClosedWithDownstreamFailedAsync()
    {
        ManualValueTaskSource<QueryResult<string>?> source = new();
        ValueTask<QueryResult<string>?> valueTask = source.AsValueTask();
        source.SetResult(null);

        FrontComposerMcpException ex = await Should.ThrowAsync<FrontComposerMcpException>(
            () => FrontComposerMcpProjectionReader.AwaitDynamic(valueTask));

        ex.Category.ShouldBe(FrontComposerMcpFailureCategory.DownstreamFailed);
        source.GetResultCallCount.ShouldBe(1);
    }

    /// <summary>Verifies that a null task object fails closed as DownstreamFailed instead of NullReferenceException.</summary>
    [Fact]
    public async Task AwaitDynamicWithNullObjectFailsClosedWithDownstreamFailedAsync()
    {
        FrontComposerMcpException ex = await Should.ThrowAsync<FrontComposerMcpException>(
            () => FrontComposerMcpProjectionReader.AwaitDynamic(null));

        ex.Category.ShouldBe(FrontComposerMcpFailureCategory.DownstreamFailed);
    }

    /// <summary>Verifies that non-generic Task variants (including runtime Task&lt;VoidTaskResult&gt;) fail closed as DownstreamFailed.</summary>
    [Fact]
    public async Task AwaitDynamicWithNonGenericTaskFailsClosedWithDownstreamFailedAsync()
    {
        static async Task YieldOnceAsync()
            => await Task.Yield();

        TaskCompletionSource incompleteNonGeneric = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Task delayTask = Task.Delay(1, TestContext.Current.CancellationToken);
        Task asyncVoidResultTask = YieldOnceAsync();

        try
        {
            foreach (Task nonGeneric in new[] { Task.CompletedTask, delayTask, asyncVoidResultTask, incompleteNonGeneric.Task })
            {
                FrontComposerMcpException ex = await Should.ThrowAsync<FrontComposerMcpException>(
                    () => FrontComposerMcpProjectionReader.AwaitDynamic(nonGeneric));

                ex.Category.ShouldBe(FrontComposerMcpFailureCategory.DownstreamFailed);
            }
        }
        finally
        {
            _ = incompleteNonGeneric.TrySetResult();
            await Task.WhenAll(delayTask, asyncVoidResultTask, incompleteNonGeneric.Task).ConfigureAwait(true);
        }
    }

    /// <summary>Verifies that non-generic ValueTask fails closed as DownstreamFailed.</summary>
    [Fact]
    public async Task AwaitDynamicWithNonGenericValueTaskFailsClosedWithDownstreamFailedAsync()
    {
        object[] nonGenericValueTasks =
        [
            ValueTask.CompletedTask,
            new ValueTask(Task.CompletedTask),
        ];

        foreach (object valueTask in nonGenericValueTasks)
        {
            FrontComposerMcpException ex = await Should.ThrowAsync<FrontComposerMcpException>(
                () => FrontComposerMcpProjectionReader.AwaitDynamic(valueTask));

            ex.Category.ShouldBe(FrontComposerMcpFailureCategory.DownstreamFailed);
        }
    }

    /// <summary>Verifies that non-awaitable arbitrary objects fail closed as DownstreamFailed instead of InvalidCastException.</summary>
    [Fact]
    public async Task AwaitDynamicWithUnsupportedObjectFailsClosedWithDownstreamFailedAsync()
    {
        object[] unsupported =
        [
            "not-a-task",
            42,
            new object(),
        ];

        foreach (object candidate in unsupported)
        {
            FrontComposerMcpException ex = await Should.ThrowAsync<FrontComposerMcpException>(
                () => FrontComposerMcpProjectionReader.AwaitDynamic(candidate));

            ex.Category.ShouldBe(FrontComposerMcpFailureCategory.DownstreamFailed);
        }
    }

    /// <summary>Verifies that ReadAsync fails closed as DownstreamFailed when IQueryService.QueryAsync returns null.</summary>
    [Fact]
    public async Task ReadAsyncWhenQueryServiceReturnsNullTaskFailsClosedWithDownstreamFailedAsync()
    {
        IQueryService queryService = Substitute.For<IQueryService>();
        _ = queryService.QueryAsync<string>(Arg.Any<QueryRequest>(), Arg.Any<CancellationToken>())
            .Returns((Task<QueryResult<string>>)null!);

        IFrontComposerMcpAgentContextAccessor accessor = Substitute.For<IFrontComposerMcpAgentContextAccessor>();
        _ = accessor.GetContext().Returns(new FrontComposerMcpAgentContext(
            "tenant-a",
            "agent-a",
            new ClaimsPrincipal(new ClaimsIdentity("test"))));

        McpManifest manifest = new(
            "frontcomposer.mcp.v1",
            [],
            [
                new McpResourceDescriptor(
                    "frontcomposer://Billing/projections/StringProjection",
                    "StringProjection",
                    typeof(string).FullName!,
                    "Billing",
                    "Strings",
                    "Test projection",
                    []),
            ]);

        ServiceCollection services = [];
        _ = services.AddSingleton(queryService);
        _ = services.AddSingleton<IFrontComposerMcpResourceVisibilityGate, AllowAllResourceVisibilityGate>();
        _ = services.Configure<FrontComposerMcpOptions>(o => o.Manifests.Add(manifest));
        _ = services.AddSingleton<FrontComposerMcpDescriptorRegistry>();
        _ = services.AddScoped(_ => accessor);
        _ = services.AddScoped<FrontComposerMcpProjectionReader>();

        await using ServiceProvider provider = services.BuildServiceProvider();
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult result = await reader.ReadAsync(
            "frontcomposer://Billing/projections/StringProjection",
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.DownstreamFailed);
    }
}
