using System.Reflection;
using System.Security.Claims;

using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Mcp.Invocation;
using Hexalith.FrontComposer.Mcp.Rendering;

using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Regression tests for DW-1336 verifying that <see cref="FrontComposerMcpProjectionReader.BuildRenderRequestAsync"/>
/// returns <see cref="ValueTask{TResult}"/> aligned with <c>BuildSafeSuggestionsAsync</c>, completes
/// synchronously on non-empty rows and synchronous suggestion paths, awaits asynchronous suggestion evaluation,
/// and propagates cancellation cleanly.
/// </summary>
public sealed class ProjectionReaderRenderRequestTests
{
    private const string ProjectionUri = "frontcomposer://Billing/projections/InvoiceProjection";
    private const string CreateInvoiceProtocolName = "Billing.CreateInvoiceCommand.Execute";

    /// <summary>Verifies that BuildRenderRequestAsync and BuildSafeSuggestionsAsync both return ValueTask.</summary>
    [Fact]
    public void BuildRenderRequestAsyncAndBuildSafeSuggestionsAsyncReturnValueTask()
    {
        MethodInfo? buildRenderRequest = typeof(FrontComposerMcpProjectionReader).GetMethod(
            nameof(FrontComposerMcpProjectionReader.BuildRenderRequestAsync),
            BindingFlags.Instance | BindingFlags.NonPublic);
        MethodInfo? buildSafeSuggestions = typeof(FrontComposerMcpProjectionReader).GetMethod(
            "BuildSafeSuggestionsAsync",
            BindingFlags.Instance | BindingFlags.NonPublic);

        buildRenderRequest.ShouldNotBeNull();
        buildSafeSuggestions.ShouldNotBeNull();
        buildRenderRequest.ReturnType.ShouldBe(typeof(ValueTask<McpProjectionRenderRequest>));
        buildSafeSuggestions.ReturnType.ShouldBe(typeof(ValueTask<IReadOnlyList<McpCommandSuggestion>?>));
    }

    /// <summary>Verifies that non-empty rows complete synchronously without invoking suggestion lookup.</summary>
    [Fact]
    public async Task BuildRenderRequestAsyncWithNonEmptyRowsCompletesSynchronouslyWithoutSuggestionLookupAsync()
    {
        DelegateMcpTenantToolGate tenantGate = new((_, _, _) => ValueTask.FromResult(true));
        await using ServiceProvider provider = BuildServiceProvider(tenantGate, emptyStateCtaCommandName: "CreateInvoiceCommand");
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();
        FrontComposerMcpProjectionReadSnapshot snapshot = CreateSnapshot(emptyStateCtaCommandName: "CreateInvoiceCommand");
        QueryResult<string?> queryResult = new(["row-1", null, "row-2"], 5, "etag-1");

        ValueTask<McpProjectionRenderRequest> valueTask = reader.BuildRenderRequestAsync(
            snapshot,
            queryResult,
            TestContext.Current.CancellationToken);

        valueTask.IsCompletedSuccessfully.ShouldBeTrue();
        McpProjectionRenderRequest request = await valueTask.ConfigureAwait(true);
        request.Items.Count.ShouldBe(2);
        request.Items[0].ShouldBe("row-1");
        request.Items[1].ShouldBe("row-2");
        request.TotalCount.ShouldBe(5);
        request.IsTruncated.ShouldBeTrue();
        request.RequestId.ShouldBe("req-1336");
        request.SafeCommandSuggestions.ShouldBeNull();
        request.SafeCommandSuggestionPairs.ShouldBeNull();
        tenantGate.InvocationCount.ShouldBe(0);
    }

    /// <summary>Verifies that empty rows with synchronously completing suggestions complete synchronously.</summary>
    [Fact]
    public async Task BuildRenderRequestAsyncWithEmptyRowsAndSyncSuggestionsCompletesSynchronouslyAsync()
    {
        DelegateMcpTenantToolGate tenantGate = new((_, _, _) => ValueTask.FromResult(true));
        await using ServiceProvider provider = BuildServiceProvider(tenantGate, emptyStateCtaCommandName: "CreateInvoiceCommand");
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();
        FrontComposerMcpProjectionReadSnapshot snapshot = CreateSnapshot(emptyStateCtaCommandName: "CreateInvoiceCommand");
        QueryResult<string> queryResult = new([], 0, null);

        ValueTask<McpProjectionRenderRequest> valueTask = reader.BuildRenderRequestAsync(
            snapshot,
            queryResult,
            TestContext.Current.CancellationToken);

        valueTask.IsCompletedSuccessfully.ShouldBeTrue();
        McpProjectionRenderRequest request = await valueTask.ConfigureAwait(true);
        request.Items.ShouldBeEmpty();
        request.TotalCount.ShouldBe(0);
        request.IsTruncated.ShouldBeFalse();
        request.SafeCommandSuggestions.ShouldNotBeNull();
        request.SafeCommandSuggestions.ShouldBe([$"Create invoice ({CreateInvoiceProtocolName})"]);
        request.SafeCommandSuggestionPairs.ShouldNotBeNull();
        request.SafeCommandSuggestionPairs.Count.ShouldBe(1);
        request.SafeCommandSuggestionPairs[0].Title.ShouldBe("Create invoice");
        request.SafeCommandSuggestionPairs[0].ProtocolName.ShouldBe(CreateInvoiceProtocolName);
        tenantGate.InvocationCount.ShouldBe(1);
    }

    /// <summary>Verifies that empty rows without an empty-state CTA complete synchronously with null suggestions.</summary>
    [Fact]
    public async Task BuildRenderRequestAsyncWithEmptyRowsAndNoCtaCompletesSynchronouslyAsync()
    {
        DelegateMcpTenantToolGate tenantGate = new((_, _, _) => ValueTask.FromResult(true));
        await using ServiceProvider provider = BuildServiceProvider(tenantGate, emptyStateCtaCommandName: null);
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();
        FrontComposerMcpProjectionReadSnapshot snapshot = CreateSnapshot(emptyStateCtaCommandName: null);
        QueryResult<string> queryResult = new([], 0, null);

        ValueTask<McpProjectionRenderRequest> valueTask = reader.BuildRenderRequestAsync(
            snapshot,
            queryResult,
            TestContext.Current.CancellationToken);

        valueTask.IsCompletedSuccessfully.ShouldBeTrue();
        McpProjectionRenderRequest request = await valueTask.ConfigureAwait(true);
        request.Items.ShouldBeEmpty();
        request.SafeCommandSuggestions.ShouldBeNull();
        request.SafeCommandSuggestionPairs.ShouldBeNull();
        tenantGate.InvocationCount.ShouldBe(0);
    }

    /// <summary>Verifies that BuildRenderRequestAsync awaits asynchronous suggestion evaluation and returns expected suggestions.</summary>
    [Fact]
    public async Task BuildRenderRequestAsyncWithAsyncSuggestionGateAwaitsAndReturnsSuggestionsAsync()
    {
        TaskCompletionSource<bool> gateCompletion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        DelegateMcpTenantToolGate tenantGate = new((_, _, _) => new ValueTask<bool>(gateCompletion.Task));
        await using ServiceProvider provider = BuildServiceProvider(tenantGate, emptyStateCtaCommandName: "CreateInvoiceCommand");
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();
        FrontComposerMcpProjectionReadSnapshot snapshot = CreateSnapshot(emptyStateCtaCommandName: "CreateInvoiceCommand");
        QueryResult<string> queryResult = new([], 0, null);

        ValueTask<McpProjectionRenderRequest> pending = reader.BuildRenderRequestAsync(
            snapshot,
            queryResult,
            TestContext.Current.CancellationToken);

        pending.IsCompleted.ShouldBeFalse();

        gateCompletion.SetResult(true);
        McpProjectionRenderRequest request = await pending.ConfigureAwait(true);

        request.Items.ShouldBeEmpty();
        request.SafeCommandSuggestions.ShouldNotBeNull();
        request.SafeCommandSuggestions.ShouldBe([$"Create invoice ({CreateInvoiceProtocolName})"]);
        request.SafeCommandSuggestionPairs.ShouldNotBeNull();
        request.SafeCommandSuggestionPairs.Count.ShouldBe(1);
        request.SafeCommandSuggestionPairs[0].ProtocolName.ShouldBe(CreateInvoiceProtocolName);
        tenantGate.InvocationCount.ShouldBe(1);
    }

    /// <summary>Verifies that ReadAsync awaits asynchronous suggestion evaluation end to end and renders the CTA suggestion.</summary>
    [Fact]
    public async Task ReadAsyncWithAsyncSuggestionGateRendersEmptyStateSuggestionAsync()
    {
        TaskCompletionSource<bool> gateCompletion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        DelegateMcpTenantToolGate tenantGate = new((_, _, _) => new ValueTask<bool>(gateCompletion.Task));
        IQueryService queryService = Substitute.For<IQueryService>();
        _ = queryService.QueryAsync<string>(Arg.Any<QueryRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new QueryResult<string>([], 0, null)));

        await using ServiceProvider provider = BuildServiceProvider(
            tenantGate,
            emptyStateCtaCommandName: "CreateInvoiceCommand",
            queryService: queryService);
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        Task<FrontComposerMcpResult> pendingRead = reader.ReadAsync(ProjectionUri, TestContext.Current.CancellationToken);
        pendingRead.IsCompleted.ShouldBeFalse();

        gateCompletion.SetResult(true);
        FrontComposerMcpResult result = await pendingRead.ConfigureAwait(true);

        result.IsError.ShouldBeFalse();
        result.Text.ShouldContain($"- Create invoice ({CreateInvoiceProtocolName})");
    }

    /// <summary>Verifies that cancellation during asynchronous suggestion evaluation propagates OperationCanceledException.</summary>
    [Fact]
    public async Task BuildRenderRequestAsyncWhenCanceledDuringAsyncSuggestionsPropagatesOperationCanceledExceptionAsync()
    {
        using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        TaskCompletionSource<bool> gateCompletion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        DelegateMcpTenantToolGate tenantGate = new((_, _, token) =>
        {
            _ = token.Register(() => gateCompletion.TrySetCanceled(token));
            return new ValueTask<bool>(gateCompletion.Task);
        });

        await using ServiceProvider provider = BuildServiceProvider(tenantGate, emptyStateCtaCommandName: "CreateInvoiceCommand");
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();
        FrontComposerMcpProjectionReadSnapshot snapshot = CreateSnapshot(emptyStateCtaCommandName: "CreateInvoiceCommand");
        QueryResult<string> queryResult = new([], 0, null);

        ValueTask<McpProjectionRenderRequest> pending = reader.BuildRenderRequestAsync(
            snapshot,
            queryResult,
            cts.Token);

        pending.IsCompleted.ShouldBeFalse();

        await cts.CancelAsync().ConfigureAwait(true);

        OperationCanceledException ex = await Should.ThrowAsync<OperationCanceledException>(
            async () => await pending.ConfigureAwait(true)).ConfigureAwait(true);
        ex.CancellationToken.ShouldBe(cts.Token);
    }

    /// <summary>Verifies that cancellation observed after an async suggestion gate resolves still throws OperationCanceledException.</summary>
    [Fact]
    public async Task BuildRenderRequestAsyncWhenCanceledBeforeAsyncSuggestionContinuationThrowsOperationCanceledExceptionAsync()
    {
        using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        TaskCompletionSource<bool> gateCompletion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        DelegateMcpTenantToolGate tenantGate = new((_, _, _) => new ValueTask<bool>(gateCompletion.Task));

        await using ServiceProvider provider = BuildServiceProvider(tenantGate, emptyStateCtaCommandName: "CreateInvoiceCommand");
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();
        FrontComposerMcpProjectionReadSnapshot snapshot = CreateSnapshot(emptyStateCtaCommandName: "CreateInvoiceCommand");
        QueryResult<string> queryResult = new([], 0, null);

        ValueTask<McpProjectionRenderRequest> pending = reader.BuildRenderRequestAsync(
            snapshot,
            queryResult,
            cts.Token);

        pending.IsCompleted.ShouldBeFalse();

        await cts.CancelAsync().ConfigureAwait(true);
        gateCompletion.SetResult(true);

        OperationCanceledException ex = await Should.ThrowAsync<OperationCanceledException>(
            async () => await pending.ConfigureAwait(true)).ConfigureAwait(true);
        ex.CancellationToken.ShouldBe(cts.Token);
    }

    /// <summary>Verifies that an already-canceled token returns a canceled ValueTask without enumerating rows.</summary>
    [Fact]
    public async Task BuildRenderRequestAsyncWithPreCanceledTokenReturnsCanceledValueTaskAsync()
    {
        using CancellationTokenSource cts = new();
        await cts.CancelAsync().ConfigureAwait(true);

        DelegateMcpTenantToolGate tenantGate = new((_, _, _) => ValueTask.FromResult(true));
        await using ServiceProvider provider = BuildServiceProvider(tenantGate, emptyStateCtaCommandName: "CreateInvoiceCommand");
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();
        FrontComposerMcpProjectionReadSnapshot snapshot = CreateSnapshot(emptyStateCtaCommandName: "CreateInvoiceCommand");
        QueryResult<string> queryResult = new(["row-1"], 1, null);

        ValueTask<McpProjectionRenderRequest> valueTask = reader.BuildRenderRequestAsync(
            snapshot,
            queryResult,
            cts.Token);

        valueTask.IsCanceled.ShouldBeTrue();
        OperationCanceledException ex = await Should.ThrowAsync<OperationCanceledException>(
            async () => await valueTask.ConfigureAwait(true)).ConfigureAwait(true);
        ex.CancellationToken.ShouldBe(cts.Token);
        tenantGate.InvocationCount.ShouldBe(0);
    }

    private static ServiceProvider BuildServiceProvider(
        IFrontComposerMcpTenantToolGate tenantGate,
        string? emptyStateCtaCommandName,
        IQueryService? queryService = null)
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
            [CreateDescriptor(emptyStateCtaCommandName)]);

        ServiceCollection services = [];
        _ = services.AddLogging();
        _ = services.AddSingleton(queryService ?? Substitute.For<IQueryService>());
        _ = services.AddSingleton(tenantGate);
        _ = services.AddSingleton<IFrontComposerMcpResourceVisibilityGate, AllowAllResourceVisibilityGate>();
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

    private static FrontComposerMcpProjectionReadSnapshot CreateSnapshot(string? emptyStateCtaCommandName)
    {
        McpResourceDescriptor descriptor = CreateDescriptor(emptyStateCtaCommandName);
        return new FrontComposerMcpProjectionReadSnapshot(
            ProjectionKey: descriptor.Name,
            ProtocolUriCategory: "frontcomposer_projection",
            RenderStrategy: descriptor.RenderStrategy,
            BoundedContext: descriptor.BoundedContext,
            DescriptorEpoch: 0,
            CatalogEpoch: 0,
            QueryShapeCategory: "take",
            RequestId: "req-1336",
            Descriptor: FrontComposerMcpProjectionDescriptorSnapshot.FromDescriptor(descriptor),
            CancellationToken: CancellationToken.None);
    }
}
