using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Contracts.Schema;

using Hexalith.FrontComposer.Mcp.Extensions;
using Hexalith.FrontComposer.Mcp.Rendering;
using Hexalith.FrontComposer.Mcp.Tests.Logging;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Rendering;

/// <summary>
/// AC14 / T7 — at least one .Mcp adapter produces a FrontComposerRenderContract per Markdown
/// projection resource and registers it through the descriptor registry. Web/Blazor adapters
/// remain placeholders pending future stories.
/// </summary>
public sealed class RenderContractAdapterTests {
    [Fact]
    public void DescriptorRegistry_ExposesRenderContract_PerMarkdownProjectionResource() {
        FrontComposerMcpDescriptorRegistry registry = BuildRegistry(SampleResource());

        IReadOnlyList<FrontComposerRenderContract> contracts = registry.GetRenderContracts();

        contracts.ShouldNotBeEmpty("AC14: at least one Markdown projection resource must publish a render contract.");
        contracts.ShouldContain(c => c.Surface == RenderSurfaceKind.McpMarkdown);
    }

    [Fact]
    public void RenderContract_BoundsMatchOptions_AndCarrySanitizedTaxonomy() {
        const int maxRows = 17;
        const int maxColumns = 5;
        const int maxCharacters = 4200;
        const int maxCellCharacters = 121;
        FrontComposerMcpDescriptorRegistry registry = BuildRegistry(SampleResource(), options => {
            options.MaxRowsPerResource = maxRows;
            options.MaxFieldsPerResource = maxColumns;
            options.MaxProjectionMarkdownCharacters = maxCharacters;
            options.MaxProjectionCellCharacters = maxCellCharacters;
        });

        FrontComposerRenderContract contract = registry.GetRenderContracts()
            .First(c => c.Surface == RenderSurfaceKind.McpMarkdown);

        contract.OutputContentType.ShouldBe("text/markdown");
        contract.Capabilities.ShouldContain(RenderCapability.BoundedMarkdown);
        contract.Capabilities.ShouldContain(RenderCapability.SanitizedInertText);
        contract.Bounds.ShouldBe(new RenderBounds(maxRows, maxColumns, maxCharacters, maxCellCharacters));
        contract.Fingerprint.AlgorithmId.ShouldBeOneOf(
            SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1,
            SchemaFingerprintAlgorithm.Sha256SourceToolsBlobV1);
    }

    [Fact]
    public void WebBlazorAdapter_RemainsPlaceholder_DoesNotRegisterContract() {
        // Story 8-6a scope guard: only the .Mcp adapter ships in this story; Web/Blazor adapters
        // remain placeholders. The registry must not yet expose a WebBlazor render contract.
        FrontComposerMcpDescriptorRegistry registry = BuildRegistry(SampleResource());

        registry.GetRenderContracts()
            .ShouldNotContain(c => c.Surface == RenderSurfaceKind.WebBlazor,
                "AC14 scope guard: WebBlazor adapter is out of scope for Story 8-6a.");
    }

    /// <summary>Only the non-empty, ungroupable status overview emits a payload-free warning.</summary>
    [Theory]
    [InlineData(McpProjectionRenderStrategy.StatusOverview, false, false, true)]
    [InlineData(McpProjectionRenderStrategy.StatusOverview, true, false, false)]
    [InlineData(McpProjectionRenderStrategy.StatusOverview, false, true, false)]
    [InlineData(McpProjectionRenderStrategy.Default, false, false, false)]
    public void Render_StatusGroupingFallback_LogsOnlyWhenSkipped(
        McpProjectionRenderStrategy strategy, bool empty, bool supported, bool expectWarning)
    {
        CapturingLogger<DefaultFrontComposerMcpProjectionRenderer> logger = new();
        ServiceCollection services = [];
        services.AddSingleton<ILogger<DefaultFrontComposerMcpProjectionRenderer>>(logger);
        services.AddSingleton<IFrontComposerMcpTenantToolGate, AllowAllMcpTenantToolGate>();
        services.AddSingleton<IFrontComposerMcpResourceVisibilityGate, AllowAllResourceVisibilityGate>();
        services.AddFrontComposerMcp();
        using ServiceProvider provider = services.BuildServiceProvider();
        var renderer = provider.GetRequiredService<IFrontComposerMcpProjectionRenderer>();
        McpResourceDescriptor descriptor = SampleResource();
        descriptor = descriptor with
        {
            RenderStrategy = strategy,
            Fields = [.. descriptor.Fields, new McpParameterDescriptor("Status", "Enum", "string", true, false, "Status", null, [], !supported)],
        };
        McpProjectionRenderRequest request = new(descriptor, empty ? [] : [new { Number = "Private", Status = "Ready" }], empty ? 0 : 1);
        FrontComposerMcpOptions options = new() { MaxFieldsPerResource = 1 };
        CancellationToken token = TestContext.Current.CancellationToken;
        McpProjectionRenderResult result = renderer.Render(request, options, token);
        result.IsSuccess.ShouldBeTrue();
        result.ShouldBe(McpMarkdownProjectionRenderer.Render(request, options, token));
        if (!expectWarning)
        {
            logger.Entries.ShouldBeEmpty();
            return;
        }

        CapturedLogEntry entry = logger.Entries.ShouldHaveSingleItem();
        entry.EventId.Id.ShouldBe(8321);
        entry.Level.ShouldBe(LogLevel.Warning);
        entry.State.Keys.ShouldBe(["{OriginalFormat}"]);
        entry.Message.ShouldBe("MCP status overview omitted grouping because no supported badge or enum field was available.");

        ILogger broken = Substitute.For<ILogger>();
        broken.IsEnabled(LogLevel.Warning).Returns(_ => throw new InvalidOperationException("sink unavailable"));
        new DefaultFrontComposerMcpProjectionRenderer { Logger = broken }.Render(request, options, token).ShouldBe(result);
    }

    private static FrontComposerMcpDescriptorRegistry BuildRegistry(
        McpResourceDescriptor resource,
        Action<FrontComposerMcpOptions>? configure = null) {
        ServiceCollection services = [];
        _ = services.Configure<FrontComposerMcpOptions>(options => {
            options.Manifests.Add(new McpManifest("frontcomposer.mcp.v1", [], [resource]));
            configure?.Invoke(options);
        });
        _ = services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        _ = services.AddSingleton<FrontComposerMcpDescriptorRegistry>();
        return services.BuildServiceProvider().GetRequiredService<FrontComposerMcpDescriptorRegistry>();
    }

    private static McpResourceDescriptor SampleResource()
        => new(
            "frontcomposer://Billing/projections/InvoiceProjection",
            "InvoiceProjection",
            "Hexalith.FrontComposer.Sample.InvoiceProjection",
            "Billing",
            "Invoices",
            null,
            [
                new McpParameterDescriptor("Number", "String", "string", true, false, "Number", null, [], false),
            ],
            RenderStrategy: McpProjectionRenderStrategy.Default,
            Fingerprint: new SchemaFingerprint(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('a', 64)));
}
