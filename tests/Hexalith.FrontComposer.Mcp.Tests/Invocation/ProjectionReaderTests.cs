using System.Collections;
using System.Security.Claims;

using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Mcp.Invocation;
using Hexalith.FrontComposer.Mcp.Rendering;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

public sealed class ProjectionReaderTests {
    [Fact]
    public async Task ReadAsync_RoutesToQueryService_WithTenantContext_AndMarkdown() {
        RecordingQueryService query = new();
        ServiceProvider provider = Services(query).BuildServiceProvider();
        FrontComposerMcpProjectionReader reader = ActivatorUtilities.CreateInstance<FrontComposerMcpProjectionReader>(provider);

        FrontComposerMcpResult result = await reader.ReadAsync("frontcomposer://Billing/projections/InvoiceProjection", TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
        query.Request!.TenantId.ShouldBe("tenant-a");
        query.Request.Criteria.ProjectionType.ShouldBe(typeof(InvoiceProjection).FullName);
        query.Request.Criteria.Take.ShouldBe(50);
        result.Text.ShouldContain("# Invoices");
        result.Text.ShouldContain("| Number | Amount |");
        result.Text.ShouldContain("INV-1");
        result.StructuredContent!["contentType"]!.GetValue<string>().ShouldBe("text/markdown");
    }

    /// <summary>Verifies that canceling during materialization releases the enumerator before rendering.</summary>
    /// <param name="cancelFromMoveNext">Whether cancellation is requested while advancing rather than reading the current row.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReadAsyncStopsConsumingProjectionRowsAfterCancellationAsync(bool cancelFromMoveNext)
    {
        using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var enumerator = Substitute.For<IEnumerator<InvoiceProjection>>();
        enumerator.MoveNext().Returns(
            _ =>
            {
                if (cancelFromMoveNext)
                {
                    cancellation.Cancel();
                }

                return true;
            },
            _ => false);
        ((IEnumerator)enumerator).Current.Returns(_ =>
        {
            cancellation.Cancel();
            return new InvoiceProjection { Number = "INV-1", Amount = 42 };
        });
        var items = Substitute.For<IReadOnlyList<InvoiceProjection>>();
        ((IEnumerable)items).GetEnumerator().Returns(enumerator);
        var query = Substitute.For<IQueryService>();
        _ = query.QueryAsync<InvoiceProjection>(Arg.Any<QueryRequest>(), cancellation.Token)
            .Returns(new QueryResult<InvoiceProjection>(items, 2, null));
        var renderer = Substitute.For<IFrontComposerMcpProjectionRenderer>();
        IServiceCollection services = Services(query);
        _ = services.AddSingleton(renderer);
        await using ServiceProvider provider = services.BuildServiceProvider();
        var reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult result = await reader.ReadAsync("frontcomposer://Billing/projections/InvoiceProjection", cancellation.Token);

        _ = enumerator.Received(1).MoveNext();
        _ = ((IEnumerator)enumerator).Received(cancelFromMoveNext ? 0 : 1).Current;
        enumerator.Received(1).Dispose();
        _ = renderer.DidNotReceive().Render(Arg.Any<McpProjectionRenderRequest>(), Arg.Any<FrontComposerMcpOptions>(), Arg.Any<CancellationToken>());
        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.Canceled);
        result.Text.ShouldNotContain("INV-1");
    }

    [Fact]
    public async Task ReadAsync_EmptyProjection_UsesVisibleCatalogForCtaSuggestions() {
        ServiceCollection services = [];
        _ = services.AddLogging();
        _ = services.AddSingleton<IQueryService>(new EmptyQueryService());
        _ = services.AddSingleton<IFrontComposerMcpTenantToolGate, AllowAllMcpTenantToolGate>();
        _ = services.AddSingleton<IFrontComposerMcpResourceVisibilityGate, AllowAllResourceVisibilityGate>();
        _ = services.Configure<FrontComposerMcpOptions>(o => o.Manifests.Add(ManifestWithCreateCommand()));
        _ = services.AddSingleton<FrontComposerMcpDescriptorRegistry>();
        _ = services.AddScoped<IFrontComposerMcpAgentContextAccessor>(_ => new StaticAgentContextAccessor());
        _ = services.AddScoped<FrontComposerMcpToolAdmissionService>();
        _ = services.AddScoped<FrontComposerMcpProjectionReader>();
        ServiceProvider provider = services.BuildServiceProvider();
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult result = await reader.ReadAsync("frontcomposer://Billing/projections/InvoiceProjection", TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
        result.Text.ShouldContain("No invoices found.");
        result.Text.ShouldContain("- Create invoice (Billing.CreateInvoiceCommand.Execute)");
        // The empty-state suggestion list emits bullets directly under the empty-state line;
        // the previous "Suggestions:" inline label was not part of the canonical document grammar.
        result.Text.ShouldNotContain("Suggestions:");
    }

    [Theory]
    [InlineData("Créer une facture", "Billing.CreateInvoiceCommand.Execute")]
    [InlineData("Créer une facture", "billing_create_invoice")]
    public async Task ReadAsync_EmptyProjection_EmitsLocalizedTitleAndInvocableProtocolName(
        string commandTitle,
        string protocolName)
    {
        McpManifest manifest = new(
            "frontcomposer.mcp.v1",
            [
                new McpCommandDescriptor(
                    protocolName,
                    "Billing.CreateInvoiceCommand",
                    "Billing",
                    commandTitle,
                    null,
                    null,
                    [],
                    []),
            ],
            [InvoiceResourceDescriptor(emptyStateCtaCommandName: "CreateInvoiceCommand")]);

        await using ServiceProvider provider = EmptyProjectionServices(manifest).BuildServiceProvider();
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult result = await reader.ReadAsync("frontcomposer://Billing/projections/InvoiceProjection", TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
        result.Text.ShouldContain($"- {commandTitle} ({protocolName})");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Billing.CreateInvoiceCommand.Execute")]
    public async Task ReadAsync_EmptyProjection_FallsBackToProtocolNameWhenTitleEmptyOrEqual(string commandTitle)
    {
        McpManifest manifest = new(
            "frontcomposer.mcp.v1",
            [
                new McpCommandDescriptor(
                    "Billing.CreateInvoiceCommand.Execute",
                    "Billing.CreateInvoiceCommand",
                    "Billing",
                    commandTitle,
                    null,
                    null,
                    [],
                    []),
            ],
            [InvoiceResourceDescriptor(emptyStateCtaCommandName: "CreateInvoiceCommand")]);

        await using ServiceProvider provider = EmptyProjectionServices(manifest).BuildServiceProvider();
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult result = await reader.ReadAsync("frontcomposer://Billing/projections/InvoiceProjection", TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
        result.Text.ShouldContain($"- Billing.CreateInvoiceCommand.Execute{Environment.NewLine}");
        result.Text.ShouldNotContain("(Billing.CreateInvoiceCommand.Execute)");
    }

    [Fact]
    public async Task ReadAsync_EmptyProjection_EnforcesBoundedContextIsolationVisibilityAndMaxCap()
    {
        McpManifest manifest = new(
            "frontcomposer.mcp.v1",
            [
                new McpCommandDescriptor("Billing.C.CreateInvoiceCommand", "Billing.C.CreateInvoiceCommand", "Billing", "Create C", null, null, [], []),
                new McpCommandDescriptor("Billing.A.CreateInvoiceCommand", "Billing.A.CreateInvoiceCommand", "Billing", "Create A", null, null, [], []),
                new McpCommandDescriptor("Billing.B.CreateInvoiceCommand", "Billing.B.CreateInvoiceCommand", "Billing", "Create B", null, null, [], []),
                new McpCommandDescriptor("Billing.Hidden.CreateInvoiceCommand", "Billing.Hidden.CreateInvoiceCommand", "Billing", "Hidden create", null, "AdminOnly", [], []),
                new McpCommandDescriptor("Sales.CreateInvoiceCommand", "Sales.CreateInvoiceCommand", "Sales", "Sales create", null, null, [], []),
            ],
            [InvoiceResourceDescriptor(emptyStateCtaCommandName: "CreateInvoiceCommand")]);

        await using ServiceProvider provider = EmptyProjectionServices(manifest, o => o.MaxProjectionSuggestions = 2).BuildServiceProvider();
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult result = await reader.ReadAsync("frontcomposer://Billing/projections/InvoiceProjection", TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
        result.Text.ShouldContain("- Create A (Billing.A.CreateInvoiceCommand)");
        result.Text.ShouldContain("- Create B (Billing.B.CreateInvoiceCommand)");
        result.Text.ShouldNotContain("Billing.C.CreateInvoiceCommand");
        result.Text.ShouldNotContain("Billing.Hidden.CreateInvoiceCommand");
        result.Text.ShouldNotContain("Sales.CreateInvoiceCommand");
    }

    [Fact]
    public async Task ReadAsync_EmptyProjection_DropsUnsafeAndRedactsSensitiveSuggestions()
    {
        McpManifest manifest = new(
            "frontcomposer.mcp.v1",
            [
                new McpCommandDescriptor("Billing.UnsafeLink.CreateInvoiceCommand", "Billing.UnsafeLink.CreateInvoiceCommand", "Billing", "[hidden](frontcomposer://x)", null, null, [], []),
                new McpCommandDescriptor("Billing.UnsafeSlash.CreateInvoiceCommand", "Billing.UnsafeSlash.CreateInvoiceCommand", "Billing", "run /danger", null, null, [], []),
                new McpCommandDescriptor("Billing.SecretTitle.CreateInvoiceCommand", "Billing.SecretTitle.CreateInvoiceCommand", "Billing", "Create invoice api_key=secret123", null, null, [], []),
            ],
            [InvoiceResourceDescriptor(emptyStateCtaCommandName: "CreateInvoiceCommand")]);

        await using ServiceProvider provider = EmptyProjectionServices(manifest).BuildServiceProvider();
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult result = await reader.ReadAsync("frontcomposer://Billing/projections/InvoiceProjection", TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
        result.Text.ShouldNotContain("hidden");
        result.Text.ShouldNotContain("UnsafeLink");
        result.Text.ShouldNotContain("danger");
        result.Text.ShouldNotContain("UnsafeSlash");
        result.Text.ShouldNotContain("secret123");
        result.Text.ShouldContain(@"- Create invoice api\_key=\[redacted\] (Billing.SecretTitle.CreateInvoiceCommand)");
    }

    [Fact]
    public async Task ReadAsync_EmptyProjection_PopulatesStructuredAndStringSuggestionsOnRenderRequest()
    {
        McpProjectionRenderRequest? captured = null;
        var renderer = Substitute.For<IFrontComposerMcpProjectionRenderer>();
        _ = renderer.Render(Arg.Any<McpProjectionRenderRequest>(), Arg.Any<FrontComposerMcpOptions>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                captured = callInfo.Arg<McpProjectionRenderRequest>();
                return McpMarkdownProjectionRenderer.Render(captured, callInfo.Arg<FrontComposerMcpOptions>(), callInfo.Arg<CancellationToken>());
            });

        IServiceCollection services = EmptyProjectionServices(ManifestWithCreateCommand());
        _ = services.AddSingleton(renderer);
        await using ServiceProvider provider = services.BuildServiceProvider();
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult result = await reader.ReadAsync("frontcomposer://Billing/projections/InvoiceProjection", TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
        _ = captured.ShouldNotBeNull();
        captured.SafeCommandSuggestionPairs.ShouldBe([new McpCommandSuggestion("Create invoice", "Billing.CreateInvoiceCommand.Execute")]);
        captured.SafeCommandSuggestions.ShouldBe(["Create invoice (Billing.CreateInvoiceCommand.Execute)"]);
    }

    /// <summary>Verifies that canceling during the suggestion lookup prevents rendering.</summary>
    [Fact]
    public async Task ReadAsyncSkipsRenderingWhenSuggestionLookupCancelsAsync()
    {
        using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var catalog = Substitute.For<IFrontComposerMcpVisibleToolCatalogProvider>();
        _ = SubstituteExtensions.Returns(catalog.BuildVisibleCatalogAsync(cancellation.Token), _ =>
        {
            cancellation.Cancel();
            return new McpVisibleToolCatalog(
                new McpToolVisibilityContext("tenant-a", "agent-a", new ClaimsPrincipal()),
                [],
                IsTruncated: false);
        });
        var renderer = Substitute.For<IFrontComposerMcpProjectionRenderer>();
        IServiceCollection services = Services(new EmptyQueryService(), ManifestWithCreateCommand());
        _ = services.AddSingleton(catalog);
        _ = services.AddSingleton(renderer);
        await using ServiceProvider provider = services.BuildServiceProvider();
        var reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult result = await reader.ReadAsync("frontcomposer://Billing/projections/InvoiceProjection", cancellation.Token);

        _ = await catalog.Received(1).BuildVisibleCatalogAsync(cancellation.Token);
        _ = renderer.DidNotReceive().Render(Arg.Any<McpProjectionRenderRequest>(), Arg.Any<FrontComposerMcpOptions>(), Arg.Any<CancellationToken>());
        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.Canceled);
    }

    [Fact]
    public async Task ReadAsync_QueryCatchAll_LogsSanitizedFailure() {
        CapturingLogger<FrontComposerMcpProjectionReader> logger = new();
        IServiceCollection services = Services(new ThrowingQueryService());
        _ = services.AddSingleton<ILogger<FrontComposerMcpProjectionReader>>(logger);
        ServiceProvider provider = services.BuildServiceProvider();
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult result = await reader.ReadAsync("frontcomposer://Billing/projections/InvoiceProjection", TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.DownstreamFailed);
        LogEntry entry = logger.Entries.Single();
        entry.Message.ShouldContain("MCP projection reader failed closed");
        entry.Message.ShouldContain(FrontComposerMcpFailureCategory.DownstreamFailed.ToString());
        entry.Message.ShouldContain(nameof(InvalidOperationException));
        entry.Message.ShouldNotContain("frontcomposer://Billing/projections/InvoiceProjection");
        entry.Message.ShouldNotContain("tenant-a");
        entry.Message.ShouldNotContain("agent-a");
        entry.Message.ShouldNotContain("raw query failure");
        entry.Exception.ShouldBeNull();
    }

    [Theory]
    [InlineData(FrontComposerMcpFailureCategory.UnsupportedRender, "unsupported_render")]
    [InlineData(FrontComposerMcpFailureCategory.ResponseTooLarge, "response_too_large")]
    [InlineData(FrontComposerMcpFailureCategory.Canceled, "canceled")]
    [InlineData(FrontComposerMcpFailureCategory.DownstreamFailed, "downstream_failed")]
    public async Task ReadAsync_RenderFailure_MapsFailureWithoutContentTypePayloadAsync(
        FrontComposerMcpFailureCategory category,
        string expectedTaxonomyCategory)
    {
        McpProjectionRenderResult renderFailure = McpProjectionRenderResult.Failure(category);
        renderFailure.ContentType.ShouldBeNull();
        var renderer = Substitute.For<IFrontComposerMcpProjectionRenderer>();
        _ = renderer.Render(
                Arg.Any<McpProjectionRenderRequest>(),
                Arg.Any<FrontComposerMcpOptions>(),
                Arg.Any<CancellationToken>())
            .Returns(renderFailure);
        IServiceCollection services = Services(new RecordingQueryService());
        _ = services.AddSingleton(renderer);
        await using ServiceProvider provider = services.BuildServiceProvider();
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult result = await reader.ReadAsync(
            "frontcomposer://Billing/projections/InvoiceProjection",
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(category);
        _ = result.StructuredContent.ShouldNotBeNull();
        result.StructuredContent!["category"]!.GetValue<string>().ShouldBe(expectedTaxonomyCategory);
        result.StructuredContent.ContainsKey("contentType").ShouldBeFalse();
    }

    [Fact]
    public async Task ReadAsync_CustomRendererSuccessWithNullContentType_DefaultsToMarkdownContentTypeAsync()
    {
        McpMarkdownProjectionDocument document = new(
            "InvoiceProjection",
            McpProjectionRenderStrategy.Default.ToString(),
            "Billing",
            "visible",
            IsTruncated: false,
            RequestId: "req-1",
            CorrelationId: null,
            Text: "## Invoices");
        var renderer = Substitute.For<IFrontComposerMcpProjectionRenderer>();
        _ = renderer.Render(
                Arg.Any<McpProjectionRenderRequest>(),
                Arg.Any<FrontComposerMcpOptions>(),
                Arg.Any<CancellationToken>())
            .Returns(new McpProjectionRenderResult(true, FrontComposerMcpFailureCategory.None, null, document));
        IServiceCollection services = Services(new RecordingQueryService());
        _ = services.AddSingleton(renderer);
        await using ServiceProvider provider = services.BuildServiceProvider();
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult result = await reader.ReadAsync(
            "frontcomposer://Billing/projections/InvoiceProjection",
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
        result.Text.ShouldBe("## Invoices");
        result.StructuredContent!["contentType"]!.GetValue<string>().ShouldBe("text/markdown");
    }

    [Fact]
    public async Task ReadAsync_CustomRendererSuccessWithNullDocument_FailsClosedWithoutContentTypeAsync()
    {
        var renderer = Substitute.For<IFrontComposerMcpProjectionRenderer>();
        _ = renderer.Render(
                Arg.Any<McpProjectionRenderRequest>(),
                Arg.Any<FrontComposerMcpOptions>(),
                Arg.Any<CancellationToken>())
            .Returns(new McpProjectionRenderResult(true, FrontComposerMcpFailureCategory.None, "text/markdown", null));
        IServiceCollection services = Services(new RecordingQueryService());
        _ = services.AddSingleton(renderer);
        await using ServiceProvider provider = services.BuildServiceProvider();
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult result = await reader.ReadAsync(
            "frontcomposer://Billing/projections/InvoiceProjection",
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.DownstreamFailed);
        _ = result.StructuredContent.ShouldNotBeNull();
        result.StructuredContent!["category"]!.GetValue<string>().ShouldBe("downstream_failed");
        result.StructuredContent.ContainsKey("contentType").ShouldBeFalse();
    }

    private static ServiceCollection Services(IQueryService queryService, McpManifest? manifest = null) {
        var services = new ServiceCollection();
        _ = services.AddSingleton(queryService);
        _ = services.Configure<FrontComposerMcpOptions>(o => o.Manifests.Add(manifest ?? Manifest()));
        _ = services.AddSingleton<FrontComposerMcpDescriptorRegistry>();
        _ = services.AddScoped<IFrontComposerMcpAgentContextAccessor>(_ => new StaticAgentContextAccessor());
        _ = services.AddScoped<FrontComposerMcpProjectionReader>();
        _ = services.AddSingleton<IFrontComposerMcpResourceVisibilityGate, AllowAllResourceVisibilityGate>();
        return services;
    }

    private static ServiceCollection EmptyProjectionServices(
        McpManifest manifest,
        Action<FrontComposerMcpOptions>? configureOptions = null)
    {
        ServiceCollection services = [];
        _ = services.AddLogging();
        _ = services.AddSingleton<IQueryService>(new EmptyQueryService());
        _ = services.AddSingleton<IFrontComposerMcpTenantToolGate, AllowAllMcpTenantToolGate>();
        _ = services.AddSingleton<IFrontComposerMcpResourceVisibilityGate, AllowAllResourceVisibilityGate>();
        _ = services.Configure<FrontComposerMcpOptions>(o =>
        {
            o.Manifests.Add(manifest);
            configureOptions?.Invoke(o);
        });
        _ = services.AddSingleton<FrontComposerMcpDescriptorRegistry>();
        _ = services.AddScoped<IFrontComposerMcpAgentContextAccessor>(_ => new StaticAgentContextAccessor());
        _ = services.AddScoped<FrontComposerMcpToolAdmissionService>();
        _ = services.AddScoped<FrontComposerMcpProjectionReader>();
        return services;
    }

    private static McpResourceDescriptor InvoiceResourceDescriptor(string? emptyStateCtaCommandName = null)
        => new(
            "frontcomposer://Billing/projections/InvoiceProjection",
            "InvoiceProjection",
            typeof(InvoiceProjection).FullName!,
            "Billing",
            "Invoices",
            "Invoices",
            [
                new McpParameterDescriptor("Number", "String", "string", true, false, "Number", null, [], false),
                new McpParameterDescriptor("Amount", "Int32", "number", true, false, "Amount", null, [], false),
            ],
            EntityPluralLabel: "Invoices",
            EmptyStateCtaCommandName: emptyStateCtaCommandName);

    private static McpManifest Manifest()
        => new("frontcomposer.mcp.v1", [], [
            new McpResourceDescriptor(
                "frontcomposer://Billing/projections/InvoiceProjection",
                "InvoiceProjection",
                typeof(InvoiceProjection).FullName!,
                "Billing",
                "Invoices",
                "Invoices",
                [
                    new McpParameterDescriptor("Number", "String", "string", true, false, "Number", null, [], false),
                    new McpParameterDescriptor("Amount", "Int32", "number", true, false, "Amount", null, [], false),
                ]),
        ]);

    private static McpManifest ManifestWithCreateCommand()
        => new(
            "frontcomposer.mcp.v1",
            [
                new McpCommandDescriptor(
                    "Billing.CreateInvoiceCommand.Execute",
                    "Billing.CreateInvoiceCommand",
                    "Billing",
                    "Create invoice",
                    null,
                    null,
                    [],
                    []),
            ],
            [
                new McpResourceDescriptor(
                    "frontcomposer://Billing/projections/InvoiceProjection",
                    "InvoiceProjection",
                    typeof(InvoiceProjection).FullName!,
                    "Billing",
                    "Invoices",
                    "Invoices",
                    [
                        new McpParameterDescriptor("Number", "String", "string", true, false, "Number", null, [], false),
                        new McpParameterDescriptor("Amount", "Int32", "number", true, false, "Amount", null, [], false),
                    ],
                    EntityPluralLabel: "Invoices",
                    EmptyStateCtaCommandName: "CreateInvoiceCommand"),
            ]);

    public sealed class InvoiceProjection {
        public string Number { get; set; } = "";
        public int Amount { get; set; }
    }

    private sealed class RecordingQueryService : IQueryService {
        public QueryRequest? Request { get; private set; }

        public Task<QueryResult<T>> QueryAsync<T>(QueryRequest request, CancellationToken cancellationToken = default) {
            Request = request;
            object[] items = [new InvoiceProjection { Number = "INV-1", Amount = 42 }];
            return Task.FromResult(new QueryResult<T>(items.Cast<T>().ToArray(), 1, null));
        }
    }

    private sealed class EmptyQueryService : IQueryService {
        public Task<QueryResult<T>> QueryAsync<T>(QueryRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(new QueryResult<T>([], 0, null));
    }

    private sealed class ThrowingQueryService : IQueryService {
        public Task<QueryResult<T>> QueryAsync<T>(QueryRequest request, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException(
                "raw query failure for frontcomposer://Billing/projections/InvoiceProjection tenant-a agent-a");
    }

    private sealed class StaticAgentContextAccessor : IFrontComposerMcpAgentContextAccessor {
        public FrontComposerMcpAgentContext GetContext()
            => new("tenant-a", "agent-a", new ClaimsPrincipal(new ClaimsIdentity("test")));
    }

    private sealed class CapturingLogger<T> : ILogger<T> {
        public List<LogEntry> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
            => NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
            => Entries.Add(new LogEntry(logLevel, formatter(state, exception), exception));
    }

    private sealed record LogEntry(LogLevel Level, string Message, Exception? Exception);

    private sealed class NullScope : IDisposable {
        public static readonly NullScope Instance = new();

        public void Dispose() {
        }
    }
}
