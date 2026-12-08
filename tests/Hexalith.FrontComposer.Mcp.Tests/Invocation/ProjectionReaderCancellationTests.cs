using System.Collections;
using System.Security.Claims;

using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Mcp.Invocation;
using Hexalith.FrontComposer.Mcp.Rendering;
using Hexalith.FrontComposer.Mcp.Tests.Logging;
using Hexalith.FrontComposer.Mcp.Tests.Rendering;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Regression tests for DW-1337 verifying that every cancellation path in
/// <see cref="FrontComposerMcpProjectionReader.ReadAsync"/> — pre-canceled entry, pre-query and
/// post-query snapshot visibility validation, synchronous and asynchronous query execution,
/// row materialization, empty-state suggestion lookup, default renderer failure mapping, and
/// custom renderer throws — converges on the identical canonical
/// <see cref="FrontComposerMcpFailureCategory.Canceled"/> envelope without logging a spurious
/// downstream failure warning, while <see cref="TimeoutException"/> remains distinct.
/// </summary>
public sealed class ProjectionReaderCancellationTests
{
    private const string ProjectionUri = "frontcomposer://Billing/projections/InvoiceProjection";
    private const string CreateInvoiceProtocolName = "Billing.CreateInvoiceCommand.Execute";

    /// <summary>Verifies that a pre-canceled token short-circuits ReadAsync before visibility, query, or render work.</summary>
    [Fact]
    public async Task ReadAsyncWithPreCanceledTokenReturnsCanonicalCanceledWithoutDownstreamWorkAsync()
    {
        using CancellationTokenSource cts = new();
        await cts.CancelAsync().ConfigureAwait(true);

        DelegateMcpResourceVisibilityGate visibilityGate = new((_, _, _, _) => ValueTask.FromResult(true));
        IQueryService queryService = Substitute.For<IQueryService>();
        IFrontComposerMcpProjectionRenderer renderer = Substitute.For<IFrontComposerMcpProjectionRenderer>();
        CapturingLogger<FrontComposerMcpProjectionReader> logger = new();

        await using ServiceProvider provider = BuildServiceProvider(
            queryService,
            visibilityGate: visibilityGate,
            renderer: renderer,
            logger: logger);
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult result = await reader.ReadAsync(ProjectionUri, cts.Token).ConfigureAwait(true);

        AssertCanonicalCanceled(result, logger);
        visibilityGate.InvocationCount.ShouldBe(0);
        _ = await queryService.DidNotReceive().QueryAsync<string>(Arg.Any<QueryRequest>(), Arg.Any<CancellationToken>());
        _ = renderer.DidNotReceive().Render(Arg.Any<McpProjectionRenderRequest>(), Arg.Any<FrontComposerMcpOptions>(), Arg.Any<CancellationToken>());
    }

    /// <summary>Verifies that cancellation during pre-query ValidateSnapshotAsync aborts before querying or rendering.</summary>
    /// <param name="mode">How the pre-query visibility gate signals cancellation.</param>
    [Theory]
    [InlineData("throw-oce")]
    [InlineData("throw-tce")]
    [InlineData("from-canceled")]
    [InlineData("cancel-and-return-true")]
    public async Task ReadAsyncWhenPreQueryValidateSnapshotCancelsReturnsCanonicalCanceledWithoutQueryAsync(string mode)
    {
        using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        DelegateMcpResourceVisibilityGate visibilityGate = new((callNumber, _, _, token) =>
        {
            if (callNumber == 2)
            {
                cts.Cancel();
                return mode switch
                {
                    "throw-oce" => throw new OperationCanceledException(token),
                    "throw-tce" => throw new TaskCanceledException("pre-query canceled", null, token),
                    "from-canceled" => ValueTask.FromCanceled<bool>(token),
                    "cancel-and-return-true" => ValueTask.FromResult(true),
                    _ => throw new InvalidOperationException($"Unsupported mode: {mode}"),
                };
            }

            return ValueTask.FromResult(true);
        });
        IQueryService queryService = Substitute.For<IQueryService>();
        IFrontComposerMcpProjectionRenderer renderer = Substitute.For<IFrontComposerMcpProjectionRenderer>();
        CapturingLogger<FrontComposerMcpProjectionReader> logger = new();

        await using ServiceProvider provider = BuildServiceProvider(
            queryService,
            visibilityGate: visibilityGate,
            renderer: renderer,
            logger: logger);
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult result = await reader.ReadAsync(ProjectionUri, cts.Token).ConfigureAwait(true);

        AssertCanonicalCanceled(result, logger);
        visibilityGate.InvocationCount.ShouldBe(2);
        _ = await queryService.DidNotReceive().QueryAsync<string>(Arg.Any<QueryRequest>(), Arg.Any<CancellationToken>());
        _ = renderer.DidNotReceive().Render(Arg.Any<McpProjectionRenderRequest>(), Arg.Any<FrontComposerMcpOptions>(), Arg.Any<CancellationToken>());
    }

    /// <summary>Verifies that synchronous cancellation thrown from IQueryService.QueryAsync (unwrapped from TargetInvocationException) maps to Canceled.</summary>
    /// <param name="throwTaskCanceled">Whether to throw TaskCanceledException instead of OperationCanceledException.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReadAsyncWhenQueryThrowsCancellationSynchronouslyReturnsCanonicalCanceledAsync(bool throwTaskCanceled)
    {
        using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        IQueryService queryService = Substitute.For<IQueryService>();
        _ = queryService.QueryAsync<string>(Arg.Any<QueryRequest>(), Arg.Any<CancellationToken>())
            .Returns<Task<QueryResult<string>>>(_ =>
            {
                cts.Cancel();
                Exception ex = throwTaskCanceled
                    ? new TaskCanceledException("sync query canceled", null, cts.Token)
                    : new OperationCanceledException("sync query canceled", cts.Token);
                throw ex;
            });
        IFrontComposerMcpProjectionRenderer renderer = Substitute.For<IFrontComposerMcpProjectionRenderer>();
        CapturingLogger<FrontComposerMcpProjectionReader> logger = new();

        await using ServiceProvider provider = BuildServiceProvider(
            queryService,
            renderer: renderer,
            logger: logger);
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult result = await reader.ReadAsync(ProjectionUri, cts.Token).ConfigureAwait(true);

        AssertCanonicalCanceled(result, logger);
        _ = renderer.DidNotReceive().Render(Arg.Any<McpProjectionRenderRequest>(), Arg.Any<FrontComposerMcpOptions>(), Arg.Any<CancellationToken>());
    }

    /// <summary>Verifies that canceled or cancellation-faulted tasks returned by IQueryService.QueryAsync map to Canceled.</summary>
    /// <param name="mode">The asynchronous cancellation task shape returned by the query service.</param>
    [Theory]
    [InlineData("task-from-canceled")]
    [InlineData("task-faulted-oce")]
    [InlineData("task-faulted-tce")]
    [InlineData("async-tcs-canceled")]
    public async Task ReadAsyncWhenQueryReturnsCanceledOrFaultedTaskReturnsCanonicalCanceledAsync(string mode)
    {
        using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        TaskCompletionSource<QueryResult<string>> asyncTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        IQueryService queryService = Substitute.For<IQueryService>();
        _ = queryService.QueryAsync<string>(Arg.Any<QueryRequest>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                CancellationToken token = callInfo.Arg<CancellationToken>();
                if (mode == "async-tcs-canceled")
                {
                    _ = token.Register(() => asyncTcs.TrySetCanceled(token));
                    return asyncTcs.Task;
                }

                cts.Cancel();
                return mode switch
                {
                    "task-from-canceled" => Task.FromCanceled<QueryResult<string>>(cts.Token),
                    "task-faulted-oce" => Task.FromException<QueryResult<string>>(new OperationCanceledException("async query canceled", cts.Token)),
                    "task-faulted-tce" => Task.FromException<QueryResult<string>>(new TaskCanceledException("async query canceled", null, cts.Token)),
                    _ => throw new InvalidOperationException($"Unsupported mode: {mode}"),
                };
            });
        IFrontComposerMcpProjectionRenderer renderer = Substitute.For<IFrontComposerMcpProjectionRenderer>();
        CapturingLogger<FrontComposerMcpProjectionReader> logger = new();

        await using ServiceProvider provider = BuildServiceProvider(
            queryService,
            renderer: renderer,
            logger: logger);
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        Task<FrontComposerMcpResult> pending = reader.ReadAsync(ProjectionUri, cts.Token);
        if (mode == "async-tcs-canceled")
        {
            pending.IsCompleted.ShouldBeFalse();
            await cts.CancelAsync().ConfigureAwait(true);
        }

        FrontComposerMcpResult result = await pending.ConfigureAwait(true);

        AssertCanonicalCanceled(result, logger);
        _ = renderer.DidNotReceive().Render(Arg.Any<McpProjectionRenderRequest>(), Arg.Any<FrontComposerMcpOptions>(), Arg.Any<CancellationToken>());
    }

    /// <summary>Verifies that AwaitDynamic propagates OperationCanceledException for canceled ValueTask and IValueTaskSource instances.</summary>
    /// <param name="useValueTaskSource">Whether to back the ValueTask with ManualValueTaskSource.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AwaitDynamicWithCanceledValueTaskPropagatesCancellationForReadAsyncBoundaryAsync(bool useValueTaskSource)
    {
        using CancellationTokenSource cts = new();
        if (!useValueTaskSource)
        {
            await cts.CancelAsync().ConfigureAwait(true);
            ValueTask<QueryResult<string>> canceled = ValueTask.FromCanceled<QueryResult<string>>(cts.Token);

            OperationCanceledException ex = await Should.ThrowAsync<OperationCanceledException>(
                () => FrontComposerMcpProjectionReader.AwaitDynamic(canceled)).ConfigureAwait(true);
            ex.CancellationToken.ShouldBe(cts.Token);
            return;
        }

        ManualValueTaskSource<QueryResult<string>> source = new();
        ValueTask<QueryResult<string>> valueTask = source.AsValueTask();
        Task<object> pending = FrontComposerMcpProjectionReader.AwaitDynamic(valueTask);
        pending.IsCompleted.ShouldBeFalse();

        await cts.CancelAsync().ConfigureAwait(true);
        source.SetException(new TaskCanceledException("valuetask source canceled", null, cts.Token));

        TaskCanceledException sourceException = await Should.ThrowAsync<TaskCanceledException>(() => pending).ConfigureAwait(true);
        sourceException.CancellationToken.ShouldBe(cts.Token);
    }

    /// <summary>Verifies that if a query returns a result after cancellation was signaled, post-query validation aborts immediately.</summary>
    [Fact]
    public async Task ReadAsyncWhenQueryCompletesAfterCancellationSkipsPostQueryGateAndRendererAsync()
    {
        using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        DelegateMcpResourceVisibilityGate visibilityGate = new((_, _, _, _) => ValueTask.FromResult(true));
        IQueryService queryService = Substitute.For<IQueryService>();
        _ = queryService.QueryAsync<string>(Arg.Any<QueryRequest>(), Arg.Any<CancellationToken>())
            .Returns<Task<QueryResult<string>>>(_ =>
            {
                cts.Cancel();
                return Task.FromResult(new QueryResult<string>(["row-1"], 1, null));
            });
        IFrontComposerMcpProjectionRenderer renderer = Substitute.For<IFrontComposerMcpProjectionRenderer>();
        CapturingLogger<FrontComposerMcpProjectionReader> logger = new();

        await using ServiceProvider provider = BuildServiceProvider(
            queryService,
            visibilityGate: visibilityGate,
            renderer: renderer,
            logger: logger);
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult result = await reader.ReadAsync(ProjectionUri, cts.Token).ConfigureAwait(true);

        AssertCanonicalCanceled(result, logger);
        visibilityGate.InvocationCount.ShouldBe(2);
        _ = renderer.DidNotReceive().Render(Arg.Any<McpProjectionRenderRequest>(), Arg.Any<FrontComposerMcpOptions>(), Arg.Any<CancellationToken>());
    }

    /// <summary>Verifies that cancellation during post-query ValidateSnapshotAsync aborts without rendering.</summary>
    /// <param name="mode">How the post-query visibility gate signals cancellation.</param>
    [Theory]
    [InlineData("throw-oce")]
    [InlineData("from-canceled")]
    [InlineData("cancel-and-return-true")]
    public async Task ReadAsyncWhenPostQueryValidateSnapshotCancelsReturnsCanonicalCanceledWithoutRenderingAsync(string mode)
    {
        using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        DelegateMcpResourceVisibilityGate visibilityGate = new((callNumber, _, _, token) =>
        {
            if (callNumber == 3)
            {
                cts.Cancel();
                return mode switch
                {
                    "throw-oce" => throw new OperationCanceledException(token),
                    "from-canceled" => ValueTask.FromCanceled<bool>(token),
                    "cancel-and-return-true" => ValueTask.FromResult(true),
                    _ => throw new InvalidOperationException($"Unsupported mode: {mode}"),
                };
            }

            return ValueTask.FromResult(true);
        });
        IQueryService queryService = Substitute.For<IQueryService>();
        _ = queryService.QueryAsync<string>(Arg.Any<QueryRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new QueryResult<string>(["row-1"], 1, null)));
        IFrontComposerMcpProjectionRenderer renderer = Substitute.For<IFrontComposerMcpProjectionRenderer>();
        CapturingLogger<FrontComposerMcpProjectionReader> logger = new();

        await using ServiceProvider provider = BuildServiceProvider(
            queryService,
            visibilityGate: visibilityGate,
            renderer: renderer,
            logger: logger);
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult result = await reader.ReadAsync(ProjectionUri, cts.Token).ConfigureAwait(true);

        AssertCanonicalCanceled(result, logger);
        visibilityGate.InvocationCount.ShouldBe(3);
        _ = await queryService.Received(1).QueryAsync<string>(Arg.Any<QueryRequest>(), cts.Token);
        _ = renderer.DidNotReceive().Render(Arg.Any<McpProjectionRenderRequest>(), Arg.Any<FrontComposerMcpOptions>(), Arg.Any<CancellationToken>());
    }

    /// <summary>Verifies that cancellation during BuildRenderRequestAsync row enumeration stops iteration and skips rendering.</summary>
    [Fact]
    public async Task ReadAsyncWhenRowEnumerationCancelsReturnsCanonicalCanceledWithoutRenderingAsync()
    {
        using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        IEnumerator<string> enumerator = Substitute.For<IEnumerator<string>>();
        _ = enumerator.MoveNext().Returns(_ =>
        {
            cts.Cancel();
            return true;
        });
        IReadOnlyList<string> items = Substitute.For<IReadOnlyList<string>>();
        _ = ((IEnumerable)items).GetEnumerator().Returns(enumerator);

        IQueryService queryService = Substitute.For<IQueryService>();
        _ = queryService.QueryAsync<string>(Arg.Any<QueryRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new QueryResult<string>(items, 1, null)));
        IFrontComposerMcpProjectionRenderer renderer = Substitute.For<IFrontComposerMcpProjectionRenderer>();
        CapturingLogger<FrontComposerMcpProjectionReader> logger = new();

        await using ServiceProvider provider = BuildServiceProvider(
            queryService,
            renderer: renderer,
            logger: logger);
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult result = await reader.ReadAsync(ProjectionUri, cts.Token).ConfigureAwait(true);

        AssertCanonicalCanceled(result, logger);
        enumerator.Received(1).Dispose();
        _ = renderer.DidNotReceive().Render(Arg.Any<McpProjectionRenderRequest>(), Arg.Any<FrontComposerMcpOptions>(), Arg.Any<CancellationToken>());
    }

    /// <summary>Verifies that cancellation during async BuildRenderRequestAsync suggestion lookup skips rendering.</summary>
    [Fact]
    public async Task ReadAsyncWhenAsyncSuggestionsCancelReturnsCanonicalCanceledWithoutRenderingAsync()
    {
        using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        TaskCompletionSource<bool> gateCompletion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        DelegateMcpTenantToolGate tenantGate = new((_, _, token) =>
        {
            _ = token.Register(() => gateCompletion.TrySetCanceled(token));
            return new ValueTask<bool>(gateCompletion.Task);
        });
        IQueryService queryService = Substitute.For<IQueryService>();
        _ = queryService.QueryAsync<string>(Arg.Any<QueryRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new QueryResult<string>([], 0, null)));
        IFrontComposerMcpProjectionRenderer renderer = Substitute.For<IFrontComposerMcpProjectionRenderer>();
        CapturingLogger<FrontComposerMcpProjectionReader> logger = new();

        await using ServiceProvider provider = BuildServiceProvider(
            queryService,
            renderer: renderer,
            logger: logger,
            tenantGate: tenantGate,
            emptyStateCtaCommandName: "CreateInvoiceCommand");
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        Task<FrontComposerMcpResult> pending = reader.ReadAsync(ProjectionUri, cts.Token);
        pending.IsCompleted.ShouldBeFalse();

        await cts.CancelAsync().ConfigureAwait(true);
        FrontComposerMcpResult result = await pending.ConfigureAwait(true);

        AssertCanonicalCanceled(result, logger);
        tenantGate.InvocationCount.ShouldBe(1);
        _ = renderer.DidNotReceive().Render(Arg.Any<McpProjectionRenderRequest>(), Arg.Any<FrontComposerMcpOptions>(), Arg.Any<CancellationToken>());
    }

    /// <summary>
    /// Verifies that cancellation mapped internally by <see cref="DefaultFrontComposerMcpProjectionRenderer"/>
    /// produces the exact same canonical wire payload as a thrown <see cref="OperationCanceledException"/>.
    /// </summary>
    [Fact]
    public async Task ReadAsyncDefaultRendererCanceledResultMatchesThrownCancellationEnvelopeAsync()
    {
        using CancellationTokenSource defaultRendererCts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        McpResourceDescriptor cancellableDescriptor = new(
            ProjectionUri,
            "CancellableProjection",
            typeof(McpMarkdownProjectionRendererTests.CancellableProjection).FullName!,
            "Billing",
            "Cancellable",
            "Cancellable",
            [
                new McpParameterDescriptor("Number", "String", "string", true, false, "Number", null, [], false),
                new McpParameterDescriptor("Cancels", "String", "string", true, false, "Cancels", null, [], false),
            ]);
        IQueryService cancellableQuery = Substitute.For<IQueryService>();
        _ = cancellableQuery.QueryAsync<McpMarkdownProjectionRendererTests.CancellableProjection>(Arg.Any<QueryRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new QueryResult<McpMarkdownProjectionRendererTests.CancellableProjection>(
                [new McpMarkdownProjectionRendererTests.CancellableProjection("INV-1", new McpMarkdownProjectionRendererTests.CancelingCell(defaultRendererCts))],
                1,
                null)));
        CapturingLogger<FrontComposerMcpProjectionReader> defaultRendererLogger = new();

        await using ServiceProvider defaultProvider = BuildServiceProvider(
            cancellableQuery,
            descriptor: cancellableDescriptor,
            renderer: new DefaultFrontComposerMcpProjectionRenderer(),
            logger: defaultRendererLogger);
        FrontComposerMcpProjectionReader defaultReader = defaultProvider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult defaultRendererResult = await defaultReader
            .ReadAsync(ProjectionUri, defaultRendererCts.Token)
            .ConfigureAwait(true);

        IQueryService throwingQuery = Substitute.For<IQueryService>();
        _ = throwingQuery.QueryAsync<string>(Arg.Any<QueryRequest>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromCanceled<QueryResult<string>>(new CancellationToken(canceled: true)));
        CapturingLogger<FrontComposerMcpProjectionReader> thrownLogger = new();

        await using ServiceProvider thrownProvider = BuildServiceProvider(
            throwingQuery,
            logger: thrownLogger);
        FrontComposerMcpProjectionReader thrownReader = thrownProvider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult thrownResult = await thrownReader
            .ReadAsync(ProjectionUri, TestContext.Current.CancellationToken)
            .ConfigureAwait(true);

        AssertCanonicalCanceled(defaultRendererResult, defaultRendererLogger);
        AssertCanonicalCanceled(thrownResult, thrownLogger);
        defaultRendererResult.Text.ShouldBe(thrownResult.Text);
        defaultRendererResult.Text.ShouldNotContain("INV-1");
        defaultRendererResult.StructuredContent!.ToJsonString().ShouldBe(thrownResult.StructuredContent!.ToJsonString());
    }

    /// <summary>
    /// Verifies that a custom <see cref="IFrontComposerMcpProjectionRenderer"/> throwing cancellation
    /// directly converges on the identical canonical Canceled envelope without logging ProjectionReaderFailedClosed.
    /// </summary>
    /// <param name="throwTaskCanceled">Whether the custom renderer throws TaskCanceledException instead of OperationCanceledException.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReadAsyncWhenCustomRendererThrowsCancellationReturnsCanonicalCanceledWithoutLoggingAsync(bool throwTaskCanceled)
    {
        using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        IQueryService queryService = Substitute.For<IQueryService>();
        _ = queryService.QueryAsync<string>(Arg.Any<QueryRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new QueryResult<string>(["row-1"], 1, null)));

        IFrontComposerMcpProjectionRenderer throwingRenderer = Substitute.For<IFrontComposerMcpProjectionRenderer>();
        _ = throwingRenderer.Render(Arg.Any<McpProjectionRenderRequest>(), Arg.Any<FrontComposerMcpOptions>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                cts.Cancel();
                Exception ex = throwTaskCanceled
                    ? new TaskCanceledException("custom renderer canceled", null, cts.Token)
                    : new OperationCanceledException("custom renderer canceled", cts.Token);
                throw ex;
            });

        IFrontComposerMcpProjectionRenderer resultRenderer = Substitute.For<IFrontComposerMcpProjectionRenderer>();
        _ = resultRenderer.Render(Arg.Any<McpProjectionRenderRequest>(), Arg.Any<FrontComposerMcpOptions>(), Arg.Any<CancellationToken>())
            .Returns(McpProjectionRenderResult.Failure(FrontComposerMcpFailureCategory.Canceled));

        CapturingLogger<FrontComposerMcpProjectionReader> throwingLogger = new();
        CapturingLogger<FrontComposerMcpProjectionReader> resultLogger = new();

        await using ServiceProvider throwingProvider = BuildServiceProvider(
            queryService,
            renderer: throwingRenderer,
            logger: throwingLogger);
        await using ServiceProvider resultProvider = BuildServiceProvider(
            queryService,
            renderer: resultRenderer,
            logger: resultLogger);

        FrontComposerMcpResult thrownResult = await throwingProvider
            .GetRequiredService<FrontComposerMcpProjectionReader>()
            .ReadAsync(ProjectionUri, cts.Token)
            .ConfigureAwait(true);
        FrontComposerMcpResult mappedResult = await resultProvider
            .GetRequiredService<FrontComposerMcpProjectionReader>()
            .ReadAsync(ProjectionUri, TestContext.Current.CancellationToken)
            .ConfigureAwait(true);

        AssertCanonicalCanceled(thrownResult, throwingLogger);
        AssertCanonicalCanceled(mappedResult, resultLogger);
        thrownResult.Text.ShouldBe(mappedResult.Text);
        thrownResult.StructuredContent!.ToJsonString().ShouldBe(mappedResult.StructuredContent!.ToJsonString());
    }

    /// <summary>
    /// Verifies that a custom renderer returning a document after the caller's token was canceled
    /// cannot leak post-cancellation output.
    /// </summary>
    [Fact]
    public async Task ReadAsyncWhenCustomRendererReturnsSuccessAfterCancellationReturnsCanonicalCanceledWithoutDocumentAsync()
    {
        using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        IQueryService queryService = Substitute.For<IQueryService>();
        _ = queryService.QueryAsync<string>(Arg.Any<QueryRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new QueryResult<string>(["row-1"], 1, null)));

        IFrontComposerMcpProjectionRenderer ignoringRenderer = Substitute.For<IFrontComposerMcpProjectionRenderer>();
        _ = ignoringRenderer.Render(Arg.Any<McpProjectionRenderRequest>(), Arg.Any<FrontComposerMcpOptions>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                cts.Cancel();
                McpMarkdownProjectionDocument document = new(
                    "InvoiceProjection",
                    McpProjectionRenderStrategy.Default.ToString(),
                    "Billing",
                    "visible",
                    IsTruncated: false,
                    RequestId: "req-canceled",
                    CorrelationId: null,
                    Text: "## Secret post-cancel content");
                return McpProjectionRenderResult.Success(document);
            });
        CapturingLogger<FrontComposerMcpProjectionReader> logger = new();

        await using ServiceProvider provider = BuildServiceProvider(
            queryService,
            renderer: ignoringRenderer,
            logger: logger);
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult result = await reader.ReadAsync(ProjectionUri, cts.Token).ConfigureAwait(true);

        AssertCanonicalCanceled(result, logger);
        result.Text.ShouldNotContain("Secret post-cancel content");
    }

    /// <summary>Verifies that TimeoutException maps to Timeout rather than Canceled across query and renderer boundaries.</summary>
    /// <param name="source">Where TimeoutException originates.</param>
    [Theory]
    [InlineData("query-sync")]
    [InlineData("query-async")]
    [InlineData("custom-renderer")]
    public async Task ReadAsyncWhenQueryOrRendererThrowsTimeoutExceptionReturnsTimeoutNotCanceledAsync(string source)
    {
        IQueryService queryService = Substitute.For<IQueryService>();
        IFrontComposerMcpProjectionRenderer? renderer = null;
        if (source == "query-sync")
        {
            _ = queryService.QueryAsync<string>(Arg.Any<QueryRequest>(), Arg.Any<CancellationToken>())
                .Returns<Task<QueryResult<string>>>(_ => throw new TimeoutException("raw tenant-a timeout"));
        }
        else if (source == "query-async")
        {
            _ = queryService.QueryAsync<string>(Arg.Any<QueryRequest>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromException<QueryResult<string>>(new TimeoutException("raw tenant-a timeout")));
        }
        else
        {
            _ = queryService.QueryAsync<string>(Arg.Any<QueryRequest>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(new QueryResult<string>(["row-1"], 1, null)));
            renderer = Substitute.For<IFrontComposerMcpProjectionRenderer>();
            _ = renderer.Render(Arg.Any<McpProjectionRenderRequest>(), Arg.Any<FrontComposerMcpOptions>(), Arg.Any<CancellationToken>())
                .Returns(_ => throw new TimeoutException("raw tenant-a renderer timeout"));
        }

        CapturingLogger<FrontComposerMcpProjectionReader> logger = new();

        await using ServiceProvider provider = BuildServiceProvider(
            queryService,
            renderer: renderer,
            logger: logger);
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult result = await reader.ReadAsync(ProjectionUri, TestContext.Current.CancellationToken).ConfigureAwait(true);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.Timeout);
        result.Category.ShouldNotBe(FrontComposerMcpFailureCategory.Canceled);
        result.Text.ShouldBe("Projection read timed out before a safe response was produced.");
        result.Text.ShouldNotContain("tenant-a");
        _ = result.StructuredContent.ShouldNotBeNull();
        result.StructuredContent!["category"]!.GetValue<string>().ShouldBe("timeout");
        result.StructuredContent["docsCode"]!.GetValue<string>().ShouldBe("HFC-MCP-PROJECTION-TIMEOUT");
        result.StructuredContent["retryable"]!.GetValue<bool>().ShouldBeTrue();
        result.StructuredContent["refreshResources"]!.GetValue<bool>().ShouldBeFalse();
        result.StructuredContent["isHiddenEquivalent"]!.GetValue<bool>().ShouldBeFalse();
        result.StructuredContent.ContainsKey("contentType").ShouldBeFalse();
        logger.Entries.ShouldBeEmpty();
    }

    private static void AssertCanonicalCanceled(
        FrontComposerMcpResult result,
        CapturingLogger<FrontComposerMcpProjectionReader> logger)
    {
        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.Canceled);
        result.Text.ShouldBe("Projection read was canceled before a safe response was produced.");
        _ = result.StructuredContent.ShouldNotBeNull();
        result.StructuredContent!["category"]!.GetValue<string>().ShouldBe("canceled");
        result.StructuredContent["message"]!.GetValue<string>().ShouldBe(result.Text);
        result.StructuredContent["docsCode"]!.GetValue<string>().ShouldBe("HFC-MCP-PROJECTION-CANCELED");
        result.StructuredContent["retryable"]!.GetValue<bool>().ShouldBeTrue();
        result.StructuredContent["refreshResources"]!.GetValue<bool>().ShouldBeFalse();
        result.StructuredContent["isHiddenEquivalent"]!.GetValue<bool>().ShouldBeFalse();
        result.StructuredContent.ContainsKey("contentType").ShouldBeFalse();
        logger.Entries.ShouldBeEmpty();
    }

    private static ServiceProvider BuildServiceProvider(
        IQueryService queryService,
        McpResourceDescriptor? descriptor = null,
        IFrontComposerMcpResourceVisibilityGate? visibilityGate = null,
        IFrontComposerMcpProjectionRenderer? renderer = null,
        ILogger<FrontComposerMcpProjectionReader>? logger = null,
        IFrontComposerMcpTenantToolGate? tenantGate = null,
        string? emptyStateCtaCommandName = null)
    {
        IFrontComposerMcpAgentContextAccessor accessor = Substitute.For<IFrontComposerMcpAgentContextAccessor>();
        _ = accessor.GetContext().Returns(new FrontComposerMcpAgentContext(
            "tenant-a",
            "agent-a",
            new ClaimsPrincipal(new ClaimsIdentity("test"))));

        McpManifest manifest = new(
            "frontcomposer.mcp.v1",
            [
                new McpCommandDescriptor(
                    CreateInvoiceProtocolName,
                    "Billing.CreateInvoiceCommand",
                    "Billing",
                    "Create invoice",
                    null,
                    null,
                    [],
                    []),
            ],
            [descriptor ?? CreateDescriptor(emptyStateCtaCommandName)]);

        ServiceCollection services = [];
        _ = services.AddLogging();
        _ = services.AddSingleton(queryService);
        _ = services.AddSingleton(tenantGate ?? new AllowAllMcpTenantToolGate());
        _ = services.AddSingleton(visibilityGate ?? new AllowAllResourceVisibilityGate());
        if (renderer is not null)
        {
            _ = services.AddSingleton(renderer);
        }

        if (logger is not null)
        {
            _ = services.AddSingleton(logger);
        }

        _ = services.Configure<FrontComposerMcpOptions>(o => o.Manifests.Add(manifest));
        _ = services.AddSingleton<FrontComposerMcpDescriptorRegistry>();
        _ = services.AddScoped(_ => accessor);
        _ = services.AddScoped<FrontComposerMcpToolAdmissionService>();
        _ = services.AddScoped<FrontComposerMcpProjectionReader>();
        return services.BuildServiceProvider();
    }

    private static McpResourceDescriptor CreateDescriptor(string? emptyStateCtaCommandName)
        => new(
            ProjectionUri,
            "InvoiceProjection",
            typeof(string).FullName!,
            "Billing",
            "Invoices",
            "Invoices",
            [],
            EntityPluralLabel: "Invoices",
            EmptyStateCtaCommandName: emptyStateCtaCommandName);
}
