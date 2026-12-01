using System.Security.Claims;

using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Mcp.Invocation;
using Hexalith.FrontComposer.Mcp.Rendering;
using Hexalith.FrontComposer.Mcp.Tests.Logging;
using Hexalith.FrontComposer.Mcp.Tests.Rendering;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

public sealed class ProjectionResourceAdapterTests {
    [Fact]
    public async Task ReadAsync_ValidUri_RoutesThroughProjectionReaderAndReturnsMarkdownContent() {
        RecordingQueryService query = new();
        await using ServiceProvider provider = BuildServices(query);
        McpResourceDescriptor descriptor = Descriptor();
        FrontComposerMcpResource resource = new(descriptor);

        ReadResourceResult result = await resource.ReadAsync(
            Request(provider, descriptor.ProtocolUri),
            TestContext.Current.CancellationToken);

        TextResourceContents text = result.Contents.Single().ShouldBeOfType<TextResourceContents>();
        text.Uri.ShouldBe(descriptor.ProtocolUri);
        text.MimeType.ShouldBe("text/markdown");
        text.Text.ShouldContain("# Invoices");
        text.Text.ShouldContain("INV-1");
        _ = query.Request.ShouldNotBeNull();
        query.Request!.TenantId.ShouldBe("tenant-a");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not a uri")]
    [InlineData("frontcomposer://Billing/projections/MissingProjection?token=eyJabc.def#secret")]
    public async Task ReadAsync_InvalidRequests_ReturnSanitizedPlainTextWithoutRawUri(string? uri) {
        RecordingQueryService query = new();
        await using ServiceProvider provider = BuildServices(query);
        McpResourceDescriptor descriptor = Descriptor();
        FrontComposerMcpResource resource = new(descriptor);

        ReadResourceResult result = await resource.ReadAsync(
            Request(provider, uri),
            TestContext.Current.CancellationToken);

        TextResourceContents text = result.Contents.Single().ShouldBeOfType<TextResourceContents>();
        text.Uri.ShouldBe(descriptor.ProtocolUri);
        text.MimeType.ShouldBe("text/plain");
        if (string.IsNullOrWhiteSpace(uri) || uri == "not a uri") {
            text.Text.ShouldContain("malformed_resource");
            text.Text.ShouldContain("Projection resource request is invalid.");
        }

        text.Text.ShouldNotContain("eyJabc");
        text.Text.ShouldNotContain("secret");
        text.Text.ShouldNotContain("MissingProjection");
        query.CallCount.ShouldBe(0);
    }

    /// <summary>Verifies safe resource responses and logging for failed projection formatting.</summary>
    /// <param name="useThrowingRenderer">Whether the exception escapes a host-provided renderer.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReadAsyncKeepsFormatterFailureDetailsPrivateAsync(bool useThrowingRenderer)
    {
        const string privateFailure = "raw tenant-a exception text";
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        var projection = new McpMarkdownProjectionRendererTests.BrokenProjection();
        McpResourceDescriptor descriptor = Descriptor() with
        {
            ProjectionTypeName = projection.GetType().FullName!,
            Fields = [new McpParameterDescriptor(nameof(projection.Explodes), "String", "string", true, false, "Explodes", null, [], false)],
        };
        var query = Substitute.For<IQueryService>();
        _ = query.QueryAsync<McpMarkdownProjectionRendererTests.BrokenProjection>(Arg.Any<QueryRequest>(), cancellationToken)
            .Returns(new QueryResult<McpMarkdownProjectionRendererTests.BrokenProjection>([projection], 1, null));
        var logger = new CapturingLogger<FrontComposerMcpProjectionReader>();
        await using ServiceProvider provider = BuildServices(query, services =>
        {
            _ = services.AddSingleton<ILogger<FrontComposerMcpProjectionReader>>(logger);
            if (useThrowingRenderer)
            {
                var renderer = Substitute.For<IFrontComposerMcpProjectionRenderer>();
                _ = renderer.Render(Arg.Any<McpProjectionRenderRequest>(), Arg.Any<FrontComposerMcpOptions>(), cancellationToken)
                    .Returns(_ => throw new InvalidOperationException(privateFailure));
                _ = services.AddSingleton(renderer);
            }
        }, descriptor);
        var resource = new FrontComposerMcpResource(descriptor);

        ReadResourceResult result = await resource.ReadAsync(Request(provider, descriptor.ProtocolUri), cancellationToken);

        TextResourceContents text = result.Contents.Single().ShouldBeOfType<TextResourceContents>();
        text.MimeType.ShouldBe("text/plain");
        text.Text.ShouldBe($"downstream_failed{Environment.NewLine}Projection data is temporarily unavailable.");
        var metadata = text.Meta.ShouldNotBeNull();
        metadata["category"]?.GetValue<string>().ShouldBe("downstream_failed");
        metadata.ToJsonString().ShouldNotContain(privateFailure);
        if (useThrowingRenderer)
        {
            CapturedLogEntry entry = logger.Entries.ShouldHaveSingleItem();
            entry.Level.ShouldBe(LogLevel.Warning);
            entry.Message.ShouldNotContain(privateFailure);
            entry.Exception.ShouldBeNull();
            entry.State["Category"].ShouldBe("DownstreamFailed");
            entry.State["ExceptionType"].ShouldBe(typeof(InvalidOperationException).FullName);
            entry.State.Values.ShouldNotContain(value => value != null && value.ToString()!.Contains(privateFailure, StringComparison.Ordinal));
        }
        else
        {
            logger.Entries.ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task ReadAsync_MissingRequestServices_ReturnsSanitizedFailure() {
        McpResourceDescriptor descriptor = Descriptor();
        FrontComposerMcpResource resource = new(descriptor);

        ReadResourceResult result = await resource.ReadAsync(
            Request(null, descriptor.ProtocolUri),
            TestContext.Current.CancellationToken);

        TextResourceContents text = result.Contents.Single().ShouldBeOfType<TextResourceContents>();
        text.Uri.ShouldBe(descriptor.ProtocolUri);
        text.MimeType.ShouldBe("text/plain");
        text.Text.ShouldBe("Request failed.");
    }

    [Fact]
    public async Task ReadAsync_HiddenProjection_ReturnsSanitizedUnknownResourceAtAdapterEdge() {
        RecordingQueryService query = new();
        await using ServiceProvider provider = BuildServices(
            query,
            services => services.AddSingleton<IFrontComposerMcpResourceVisibilityGate>(new DenyingResourceVisibilityGate()));
        McpResourceDescriptor descriptor = Descriptor();
        FrontComposerMcpResource resource = new(descriptor);

        ReadResourceResult result = await resource.ReadAsync(
            Request(provider, descriptor.ProtocolUri),
            TestContext.Current.CancellationToken);

        TextResourceContents text = result.Contents.Single().ShouldBeOfType<TextResourceContents>();
        text.Uri.ShouldBe(descriptor.ProtocolUri);
        text.MimeType.ShouldBe("text/plain");
        text.Text.ShouldBe("Projection resource is not available.");
        text.Text.ShouldNotContain("tenant-a");
        text.Text.ShouldNotContain("InvoiceProjection");
        query.CallCount.ShouldBe(0);
    }

    [Fact]
    public void ProtocolResource_AdvertisesExactCanonicalDescriptorAndDirectResourceTemplate() {
        McpResourceDescriptor descriptor = Descriptor();
        FrontComposerMcpResource resource = new(descriptor);

        resource.ProtocolResource.Uri.ShouldBe(descriptor.ProtocolUri);
        resource.ProtocolResource.MimeType.ShouldBe("text/markdown");
        resource.ProtocolResourceTemplate.UriTemplate.ShouldBe(descriptor.ProtocolUri);
        resource.ProtocolResourceTemplate.IsTemplated.ShouldBeFalse();
        resource.ProtocolResourceTemplate.AsResource().ShouldNotBeNull().Uri.ShouldBe(descriptor.ProtocolUri);
        resource.Metadata.Single().ShouldBeSameAs(descriptor);
        resource.IsMatch(descriptor.ProtocolUri).ShouldBeTrue();
        resource.IsMatch(descriptor.ProtocolUri.ToLowerInvariant()).ShouldBeFalse();
    }

    private static ServiceProvider BuildServices(
        IQueryService queryService,
        Action<IServiceCollection>? configureServices = null,
        McpResourceDescriptor? descriptor = null) {
        ServiceCollection services = [];
        _ = services.AddSingleton(queryService);
        _ = services.Configure<FrontComposerMcpOptions>(o => o.Manifests.Add(
            new McpManifest("frontcomposer.mcp.v1", [], [descriptor ?? Descriptor()])));
        _ = services.AddSingleton<FrontComposerMcpDescriptorRegistry>();
        _ = services.AddScoped<IFrontComposerMcpAgentContextAccessor, StaticAgentContextAccessor>();
        _ = services.AddScoped<FrontComposerMcpProjectionReader>();
        _ = services.AddSingleton<IFrontComposerMcpResourceVisibilityGate, AllowAllResourceVisibilityGate>();
        configureServices?.Invoke(services);
        services.TryAddSingleton<IFrontComposerMcpProjectionRenderer, DefaultFrontComposerMcpProjectionRenderer>();
        return services.BuildServiceProvider();
    }

    private static RequestContext<ReadResourceRequestParams> Request(
        IServiceProvider? services,
        string? uri) {
        var request = new JsonRpcRequest {
            Id = new RequestId("test-read"),
            Method = RequestMethods.ResourcesRead,
        };
        var context = new RequestContext<ReadResourceRequestParams>(
            Substitute.For<McpServer>(),
            request,
            new ReadResourceRequestParams {
                Uri = uri!,
            }) {
            Services = services,
        };
        return context;
    }

    private static McpResourceDescriptor Descriptor()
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
            ]);

    public sealed record InvoiceProjection(string Number, int Amount);

    private sealed class RecordingQueryService : IQueryService {
        public QueryRequest? Request { get; private set; }

        public int CallCount { get; private set; }

        public Task<QueryResult<T>> QueryAsync<T>(QueryRequest request, CancellationToken cancellationToken = default) {
            Request = request;
            CallCount++;
            object[] items = [new InvoiceProjection("INV-1", 42)];
            return Task.FromResult(new QueryResult<T>(items.Cast<T>().ToArray(), 1, null));
        }
    }

    private sealed class StaticAgentContextAccessor : IFrontComposerMcpAgentContextAccessor {
        public FrontComposerMcpAgentContext GetContext()
            => new("tenant-a", "agent-a", new ClaimsPrincipal(new ClaimsIdentity(authenticationType: "test")));
    }

    private sealed class DenyingResourceVisibilityGate : IFrontComposerMcpResourceVisibilityGate {
        public ValueTask<bool> IsVisibleAsync(
            McpResourceDescriptor descriptor,
            FrontComposerMcpAgentContext context,
            CancellationToken cancellationToken)
            => ValueTask.FromResult(false);
    }
}
