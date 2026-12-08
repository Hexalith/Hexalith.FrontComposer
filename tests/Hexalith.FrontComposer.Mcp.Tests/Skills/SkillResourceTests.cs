using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Contracts.Schema;
using Hexalith.FrontComposer.Mcp.Skills;

using Microsoft.Extensions.DependencyInjection;

using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Skills;

public sealed class SkillResourceTests {
    [Fact]
    public void ProviderKeepsTheCorpusItWasConstructedWith() {
        List<string> api = ["Example.Command"];
        List<string> samples = ["samples/example"];
        SkillCorpusResource resource = SkillCorpusLoader.LoadEmbedded().Resources[0]
            with { PublicApiReferences = api, SamplePaths = samples };
        List<SkillCorpusResource> resources = [resource];
        var provider = new FrontComposerSkillResourceProvider(new SkillCorpusSnapshot(resources, []));

        resources.Clear();
        api.Clear();
        samples.Clear();

        string[] uris = [resource.ResourceUri, SkillCorpusAggregateManifestBuilder.ManifestResourceUri];
        provider.ListResources().Select(d => d.ResourceUri).ShouldBe(uris);
        provider.CreateMcpResources().Select(r => r.Descriptor.ResourceUri).ShouldBe(uris);
        provider.ResourceUris.Order(StringComparer.Ordinal).ShouldBe(uris.Order(StringComparer.Ordinal));
        provider.Read(resource.ResourceUri, CancellationToken.None).Markdown.ShouldBe(resource.Markdown);
        SkillCorpusManifestEntry entry = provider.AggregateManifest.Resources.ShouldHaveSingleItem();
        entry.PublicApiReferences.ShouldBe(["Example.Command"]);
        entry.SamplePaths.ShouldBe(["samples/example"]);
        provider.Read(SkillCorpusAggregateManifestBuilder.ManifestResourceUri, CancellationToken.None).Markdown
            .ShouldBe(SkillCorpusAggregateManifestBuilder.Render(provider.AggregateManifest));
    }

    [Fact]
    public void ReadLimitAcceptsZeroAndRejectsNegativeValues() {
        var zero = new SkillResourceReadOptions(MaxCharacters: 0);
        SkillCorpusResource empty = SkillCorpusLoader.LoadEmbedded().Resources[0] with { Markdown = string.Empty };
        var provider = new FrontComposerSkillResourceProvider(new SkillCorpusSnapshot([empty], []), zero);
        provider.Read(empty.ResourceUri, CancellationToken.None).IsSuccess.ShouldBeTrue();
        provider.Read(SkillCorpusAggregateManifestBuilder.ManifestResourceUri, CancellationToken.None).Category
            .ShouldBe(FrontComposerMcpFailureCategory.SkillResourceTooLarge);
        Should.Throw<ArgumentOutOfRangeException>(() => new SkillResourceReadOptions(-1)).ParamName
            .ShouldBe(nameof(SkillResourceReadOptions.MaxCharacters));
        Should.Throw<ArgumentOutOfRangeException>(() => { _ = zero with { MaxCharacters = -1 }; }).ParamName
            .ShouldBe(nameof(SkillResourceReadOptions.MaxCharacters));
    }

    [Fact]
    public void Provider_ListsAndReadsSkillResourcesWithoutTenantContext() {
        SkillCorpusSnapshot snapshot = SkillCorpusLoader.LoadEmbedded();
        var provider = new FrontComposerSkillResourceProvider(snapshot);

        SkillResourceDescriptor[] descriptors = [.. provider.ListResources()];

        descriptors.ShouldNotBeEmpty();
        // Aggregate manifest resource is included alongside per-file descriptors.
        descriptors.Select(d => d.ResourceUri).ShouldContain("frontcomposer://skills/manifest");

        SkillResourceReadResult result = provider.Read("frontcomposer://skills/index", CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.ContentType.ShouldBe("text/markdown");
        result.Markdown.ShouldContain("FrontComposer");
    }

    [Fact]
    public void Provider_ReturnsUnknownForMissingResourceAndHonorsCancellation() {
        SkillCorpusSnapshot snapshot = SkillCorpusLoader.LoadEmbedded();
        var provider = new FrontComposerSkillResourceProvider(snapshot);

        provider.Read("frontcomposer://skills/missing", CancellationToken.None).Category
            .ShouldBe(FrontComposerMcpFailureCategory.UnknownResource);

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        provider.Read("frontcomposer://skills/index", cts.Token).Category
            .ShouldBe(FrontComposerMcpFailureCategory.Canceled);
    }

    [Fact]
    public void ProtocolAdapter_MapsSkillResourcesAtTheMcpSdkEdge() {
        SkillCorpusSnapshot snapshot = SkillCorpusLoader.LoadEmbedded();
        var provider = new FrontComposerSkillResourceProvider(snapshot);
        FrontComposerSkillMcpResource resource = provider.CreateMcpResources().Single(r => r.Descriptor.ResourceUri == "frontcomposer://skills/index");

        resource.ProtocolResource.Uri.ShouldBe("frontcomposer://skills/index");
        resource.ProtocolResource.MimeType.ShouldBe("text/markdown");
        resource.ProtocolResourceTemplate.UriTemplate.ShouldBe("frontcomposer://skills/index");
        resource.ProtocolResourceTemplate.IsTemplated.ShouldBeFalse();
        resource.ProtocolResourceTemplate.AsResource().ShouldNotBeNull().Uri.ShouldBe("frontcomposer://skills/index");
        resource.Metadata.ShouldContain(resource.Descriptor);
        resource.IsMatch("frontcomposer://skills/index").ShouldBeTrue();
        resource.IsMatch("frontcomposer://skills/Index").ShouldBeFalse();
    }

    [Fact]
    public async Task ProtocolAdapter_ReadsOnlyRequestedSkillResourceAndEchoesRequestedUri() {
        SkillCorpusSnapshot snapshot = SkillCorpusLoader.LoadEmbedded();
        var provider = new FrontComposerSkillResourceProvider(snapshot);
        FrontComposerSkillMcpResource resource = provider.CreateMcpResources().Single(r => r.Descriptor.ResourceUri == "frontcomposer://skills/index");

        ReadResourceResult result = await resource.ReadAsync(
            Request("frontcomposer://skills/index"),
            TestContext.Current.CancellationToken);

        TextResourceContents text = result.Contents.Single().ShouldBeOfType<TextResourceContents>();
        text.Uri.ShouldBe("frontcomposer://skills/index");
        text.MimeType.ShouldBe("text/markdown");
        text.Text.ShouldBe(snapshot.Resources.Single(r => r.ResourceUri == "frontcomposer://skills/index").Markdown);
        text.Text.ShouldNotContain("frontcomposer:section narrative");
    }

    [Fact]
    public async Task ProtocolAdapter_SkillReadBypassesProjectionVisibilityGate() {
        SkillCorpusSnapshot snapshot = SkillCorpusLoader.LoadEmbedded();
        var provider = new FrontComposerSkillResourceProvider(snapshot);
        FrontComposerSkillMcpResource resource = provider.CreateMcpResources().Single(r => r.Descriptor.ResourceUri == "frontcomposer://skills/index");
        ServiceCollection services = [];
        _ = services.AddSingleton<IFrontComposerMcpResourceVisibilityGate, ThrowingVisibilityGate>();
        await using ServiceProvider serviceProvider = services.BuildServiceProvider();

        ReadResourceResult result = await resource.ReadAsync(
            Request("frontcomposer://skills/index", serviceProvider),
            TestContext.Current.CancellationToken);

        TextResourceContents text = result.Contents.Single().ShouldBeOfType<TextResourceContents>();
        text.MimeType.ShouldBe("text/markdown");
        text.Text.ShouldBe(snapshot.Resources.Single(r => r.ResourceUri == "frontcomposer://skills/index").Markdown);
    }

    [Fact]
    public async Task ProtocolAdapter_MissingUriUsesDescriptorUriAndMalformedToken() {
        SkillCorpusSnapshot snapshot = SkillCorpusLoader.LoadEmbedded();
        var provider = new FrontComposerSkillResourceProvider(snapshot);
        FrontComposerSkillMcpResource resource = provider.CreateMcpResources().Single(r => r.Descriptor.ResourceUri == "frontcomposer://skills/index");

        ReadResourceResult result = await resource.ReadAsync(
            Request(null),
            TestContext.Current.CancellationToken);

        TextResourceContents text = result.Contents.Single().ShouldBeOfType<TextResourceContents>();
        text.Uri.ShouldBe("frontcomposer://skills/index");
        text.MimeType.ShouldBe("text/plain");
        text.Text.ShouldBe("malformed_request");
    }

    [Fact]
    public async Task ProtocolAdapter_CancellationReturnsStableTokenWithoutEscaping() {
        SkillCorpusSnapshot snapshot = SkillCorpusLoader.LoadEmbedded();
        var provider = new FrontComposerSkillResourceProvider(snapshot);
        FrontComposerSkillMcpResource resource = provider.CreateMcpResources().Single(r => r.Descriptor.ResourceUri == "frontcomposer://skills/index");
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        ReadResourceResult result = await resource.ReadAsync(
            Request("frontcomposer://skills/index"),
            cts.Token);

        TextResourceContents text = result.Contents.Single().ShouldBeOfType<TextResourceContents>();
        text.Uri.ShouldBe("frontcomposer://skills/index");
        text.MimeType.ShouldBe("text/plain");
        text.Text.ShouldBe("canceled");
    }

    [Fact]
    public void Provider_ReturnsResponseTooLargeWhenMarkdownExceedsCap() {
        // P-27 / P-31: the bounded-response policy returns SkillResourceTooLarge instead of
        // truncating, because partial fenced code samples mislead agents.
        SkillCorpusSnapshot snapshot = SkillCorpusLoader.LoadEmbedded();
        var provider = new FrontComposerSkillResourceProvider(snapshot, new SkillResourceReadOptions(MaxCharacters: 10));

        SkillResourceReadResult result = provider.Read("frontcomposer://skills/index", CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.SkillResourceTooLarge);
        result.Markdown.ShouldBe("response_too_large");
    }

    [Fact]
    public void Provider_ManifestReadIsDeterministicAndIncludesResourceMetadata() {
        SkillCorpusSnapshot snapshot = SkillCorpusLoader.LoadEmbedded();
        var provider = new FrontComposerSkillResourceProvider(snapshot);

        SkillResourceReadResult first = provider.Read("frontcomposer://skills/manifest", CancellationToken.None);
        SkillResourceReadResult second = provider.Read("frontcomposer://skills/manifest", CancellationToken.None);

        first.IsSuccess.ShouldBeTrue();
        first.ContentType.ShouldBe("text/markdown");
        first.Markdown.ShouldBe(second.Markdown);
        first.Markdown.ShouldContain("manifestSchemaVersion");
        first.Markdown.ShouldContain("corpusVersion");
        first.Markdown.ShouldContain("resourceCount");
        first.Markdown.ShouldContain("publicApiReferences");
        first.Markdown.ShouldContain("samplePaths");
    }

    [Fact]
    public void Provider_FailureBodyExposesStableOpaqueTokensNotEnumNames() {
        // P-13: failure responses use stable opaque category tokens so the wire format does not
        // depend on internal enum naming and so hidden-equivalent failures (Story 8-4a DN-2)
        // remain indistinguishable.
        SkillCorpusSnapshot snapshot = SkillCorpusLoader.LoadEmbedded();
        var provider = new FrontComposerSkillResourceProvider(snapshot);

        SkillResourceReadResult missing = provider.Read("frontcomposer://skills/does-not-exist", CancellationToken.None);
        missing.Markdown.ShouldBe("unknown_resource");

        using var cts = new CancellationTokenSource();
        cts.Cancel();
        SkillResourceReadResult canceled = provider.Read("frontcomposer://skills/index", cts.Token);
        canceled.Markdown.ShouldBe("canceled");
    }

    [Fact]
    public void ReadResultFactories_EnforceValidStateMatrix() {
        var success = SkillResourceReadResult.Success("# Safe markdown");
        success.IsSuccess.ShouldBeTrue();
        success.Category.ShouldBe(FrontComposerMcpFailureCategory.None);
        success.ContentType.ShouldBe("text/markdown");
        success.Markdown.ShouldBe("# Safe markdown");

        var missing = SkillResourceReadResult.Failure(FrontComposerMcpFailureCategory.UnknownResource);
        missing.IsSuccess.ShouldBeFalse();
        missing.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownResource);
        missing.ContentType.ShouldBe("text/plain");
        missing.Markdown.ShouldBe("unknown_resource");

        var denied = SkillResourceReadResult.Failure(FrontComposerMcpFailureCategory.AuthFailed);
        denied.IsSuccess.ShouldBeFalse();
        // 11-5 review P4: AuthFailed and UnknownResource intentionally project the same opaque
        // "unknown_resource" markdown body (Story 8-4a DN-2 hidden-equivalence) so an unauth'd
        // probe cannot distinguish "exists but forbidden" from "does not exist". The Category
        // field must remain distinct, however, so internal correlation and telemetry can
        // separate them — a regression that collapses both factories to the same Category would
        // weaken the audit surface without strengthening the hidden-equivalence guarantee.
        denied.Category.ShouldBe(FrontComposerMcpFailureCategory.AuthFailed);
        denied.Category.ShouldNotBe(missing.Category);
        denied.Markdown.ShouldBe("unknown_resource");

        var invalid = SkillResourceReadResult.Failure(FrontComposerMcpFailureCategory.MalformedRequest);
        invalid.IsSuccess.ShouldBeFalse();
        invalid.Category.ShouldBe(FrontComposerMcpFailureCategory.MalformedRequest);
        invalid.Markdown.ShouldBe("malformed_request");
    }

    [Fact]
    public void PackagingFootprint_EmbedsAllSkillCorpusMarkdownButNoBenchmarkPrompt() {
        // P-30: the .Mcp assembly carries every skill corpus markdown file as an embedded
        // resource. The benchmark prompt-set belongs only to the non-packable Bench executable.
        // A regression that drops markdown or re-embeds benchmark evidence in MCP would violate
        // the runtime/package boundary, so both sides are asserted here.
        System.Reflection.Assembly mcpAssembly = typeof(FrontComposerSkillResourceProvider).Assembly;
        string[] embeddedNames = mcpAssembly.GetManifestResourceNames();

        embeddedNames.Where(n => n.StartsWith("Hexalith.FrontComposer.Mcp.Skills.", StringComparison.Ordinal)
                && n.EndsWith(".md", StringComparison.Ordinal))
            .Count()
            .ShouldBe(12);
        embeddedNames.ShouldNotContain("Hexalith.FrontComposer.Mcp.Skills.benchmark-prompts.v1.prompt-set.json");
    }

    [Fact]
    public async Task SkillMcpResourceReflectsReloadedDescriptorMetadataAndContent()
    {
        SchemaFingerprint fingerprintV1 = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('a', 64));
        SchemaFingerprint fingerprintV2 = new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, new string('b', 64));
        SkillCorpusResource initial = SkillCorpusLoader.LoadEmbedded().Resources[0] with
        {
            Id = "skill-v1",
            Title = "Initial Skill Title",
            Version = "1.0.0",
            McpResource = true,
            Order = 1,
            Markdown = "# Initial skill markdown",
            Fingerprint = fingerprintV1,
        };
        var provider = new FrontComposerSkillResourceProvider(new SkillCorpusSnapshot([initial], []));
        IReadOnlyList<FrontComposerSkillMcpResource> mcpResources = provider.CreateMcpResources();
        FrontComposerSkillMcpResource resource = mcpResources.Single(r => r.Descriptor.ResourceUri == initial.ResourceUri);
        FrontComposerSkillMcpResource manifestResource = mcpResources.Single(
            r => r.Descriptor.ResourceUri == SkillCorpusAggregateManifestBuilder.ManifestResourceUri);

        resource.Descriptor.Id.ShouldBe("skill-v1");
        resource.Descriptor.Title.ShouldBe("Initial Skill Title");
        resource.Descriptor.ContentType.ShouldBe("text/markdown");
        resource.Descriptor.Order.ShouldBe(1);
        resource.Descriptor.Fingerprint.ShouldBe(fingerprintV1);
        resource.ProtocolResource.Name.ShouldBe("skill-v1");
        resource.ProtocolResource.Title.ShouldBe("Initial Skill Title");
        resource.ProtocolResource.MimeType.ShouldBe("text/markdown");
        resource.ProtocolResourceTemplate.Name.ShouldBe("skill-v1");
        resource.ProtocolResourceTemplate.Title.ShouldBe("Initial Skill Title");
        resource.ProtocolResourceTemplate.MimeType.ShouldBe("text/markdown");
        resource.Metadata.ShouldHaveSingleItem().ShouldBe(resource.Descriptor);
        ((IMcpServerPrimitive)resource).Id.ShouldBe(initial.ResourceUri);
        resource.IsMatch(initial.ResourceUri).ShouldBeTrue();
        resource.IsMatch(initial.ResourceUri.ToUpperInvariant()).ShouldBeFalse();

        SkillCorpusResource reloaded = initial with
        {
            Id = "skill-v2",
            Title = "Reloaded Skill Title",
            Version = "2.0.0",
            McpResource = false,
            Order = 7,
            Markdown = "# Reloaded skill markdown",
            Fingerprint = fingerprintV2,
        };
        provider.Reload(new SkillCorpusSnapshot([reloaded], []));

        resource.Descriptor.Id.ShouldBe("skill-v2");
        resource.Descriptor.Title.ShouldBe("Reloaded Skill Title");
        resource.Descriptor.ContentType.ShouldBe("text/plain");
        resource.Descriptor.Order.ShouldBe(7);
        resource.Descriptor.Fingerprint.ShouldBe(fingerprintV2);

        resource.ProtocolResource.Uri.ShouldBe(initial.ResourceUri);
        resource.ProtocolResource.Name.ShouldBe("skill-v2");
        resource.ProtocolResource.Title.ShouldBe("Reloaded Skill Title");
        resource.ProtocolResource.Description.ShouldBe(resource.Descriptor.Description);
        resource.ProtocolResource.MimeType.ShouldBe("text/plain");

        resource.ProtocolResourceTemplate.UriTemplate.ShouldBe(initial.ResourceUri);
        resource.ProtocolResourceTemplate.Name.ShouldBe("skill-v2");
        resource.ProtocolResourceTemplate.Title.ShouldBe("Reloaded Skill Title");
        resource.ProtocolResourceTemplate.Description.ShouldBe(resource.Descriptor.Description);
        resource.ProtocolResourceTemplate.MimeType.ShouldBe("text/plain");

        resource.Metadata.ShouldHaveSingleItem().ShouldBe(resource.Descriptor);
        ((IMcpServerPrimitive)resource).Id.ShouldBe(initial.ResourceUri);
        resource.IsMatch(initial.ResourceUri).ShouldBeTrue();
        resource.IsMatch(initial.ResourceUri.ToUpperInvariant()).ShouldBeFalse();

        ReadResourceResult readResult = await resource.ReadAsync(
            Request(initial.ResourceUri),
            TestContext.Current.CancellationToken);
        TextResourceContents text = readResult.Contents.Single().ShouldBeOfType<TextResourceContents>();
        text.Uri.ShouldBe(initial.ResourceUri);
        text.Text.ShouldBe("# Reloaded skill markdown");

        provider.AggregateManifest.CorpusVersion.ShouldBe("2.0.0");
        ReadResourceResult manifestRead = await manifestResource.ReadAsync(
            Request(SkillCorpusAggregateManifestBuilder.ManifestResourceUri),
            TestContext.Current.CancellationToken);
        TextResourceContents manifestText = manifestRead.Contents.Single().ShouldBeOfType<TextResourceContents>();
        manifestText.Text.ShouldContain("`2.0.0`");
    }

    [Fact]
    public async Task SkillMcpResourceReusesCachedProjectionWhenDescriptorIsUnchanged()
    {
        SkillCorpusResource initial = SkillCorpusLoader.LoadEmbedded().Resources[0] with
        {
            Title = "Stable Title",
            Markdown = "# First body",
        };
        var provider = new FrontComposerSkillResourceProvider(new SkillCorpusSnapshot([initial], []));
        FrontComposerSkillMcpResource resource = provider.CreateMcpResources().Single(r => r.Descriptor.ResourceUri == initial.ResourceUri);

        Resource firstProtocolResource = resource.ProtocolResource;
        ResourceTemplate firstTemplate = resource.ProtocolResourceTemplate;
        IReadOnlyList<object> firstMetadata = resource.Metadata;

        ReferenceEquals(firstProtocolResource, resource.ProtocolResource).ShouldBeTrue();
        ReferenceEquals(firstTemplate, resource.ProtocolResourceTemplate).ShouldBeTrue();
        ReferenceEquals(firstMetadata, resource.Metadata).ShouldBeTrue();

        // Reloading with identical descriptor fields but updated markdown reuses the cached projection.
        SkillCorpusResource bodyOnlyUpdate = initial with { Markdown = "# Second body" };
        provider.Reload(new SkillCorpusSnapshot([bodyOnlyUpdate], []));

        ReferenceEquals(firstProtocolResource, resource.ProtocolResource).ShouldBeTrue();
        ReferenceEquals(firstTemplate, resource.ProtocolResourceTemplate).ShouldBeTrue();
        ReferenceEquals(firstMetadata, resource.Metadata).ShouldBeTrue();

        ReadResourceResult bodyRead = await resource.ReadAsync(
            Request(initial.ResourceUri),
            TestContext.Current.CancellationToken);
        bodyRead.Contents.Single().ShouldBeOfType<TextResourceContents>().Text.ShouldBe("# Second body");

        // Changing descriptor metadata invalidates and caches the new projection.
        SkillCorpusResource metadataUpdate = bodyOnlyUpdate with { Title = "Updated Title" };
        provider.Reload(new SkillCorpusSnapshot([metadataUpdate], []));

        Resource updatedProtocolResource = resource.ProtocolResource;
        ResourceTemplate updatedTemplate = resource.ProtocolResourceTemplate;
        IReadOnlyList<object> updatedMetadata = resource.Metadata;

        ReferenceEquals(firstProtocolResource, updatedProtocolResource).ShouldBeFalse();
        ReferenceEquals(firstTemplate, updatedTemplate).ShouldBeFalse();
        ReferenceEquals(firstMetadata, updatedMetadata).ShouldBeFalse();
        updatedProtocolResource.Title.ShouldBe("Updated Title");
        updatedTemplate.Title.ShouldBe("Updated Title");

        ReferenceEquals(updatedProtocolResource, resource.ProtocolResource).ShouldBeTrue();
        ReferenceEquals(updatedTemplate, resource.ProtocolResourceTemplate).ShouldBeTrue();
        ReferenceEquals(updatedMetadata, resource.Metadata).ShouldBeTrue();
    }

    [Fact]
    public async Task SkillMcpResourceFallsBackToInitialDescriptorWhenUriIsRemovedOnReload()
    {
        SkillCorpusResource initial = SkillCorpusLoader.LoadEmbedded().Resources[0] with
        {
            Title = "Initial Skill",
            Markdown = "# Initial body",
        };
        var provider = new FrontComposerSkillResourceProvider(new SkillCorpusSnapshot([initial], []));
        FrontComposerSkillMcpResource resource = provider.CreateMcpResources().Single(r => r.Descriptor.ResourceUri == initial.ResourceUri);
        SkillResourceDescriptor initialDescriptor = resource.Descriptor;

        // Advance cached projection first so fallback is proven even after prior hot-reload updates.
        provider.Reload(new SkillCorpusSnapshot([initial with { Title = "Intermediate Skill" }], []));
        resource.Descriptor.Title.ShouldBe("Intermediate Skill");

        // Remove the URI from the reloaded corpus snapshot.
        provider.Reload(new SkillCorpusSnapshot([], []));

        resource.Descriptor.ShouldBe(initialDescriptor);
        resource.ProtocolResource.Title.ShouldBe("Initial Skill");
        resource.ProtocolResourceTemplate.Title.ShouldBe("Initial Skill");
        resource.Metadata.ShouldHaveSingleItem().ShouldBe(initialDescriptor);
        ((IMcpServerPrimitive)resource).Id.ShouldBe(initial.ResourceUri);
        resource.IsMatch(initial.ResourceUri).ShouldBeTrue();
        resource.IsMatch(initial.ResourceUri.ToUpperInvariant()).ShouldBeFalse();

        Resource fallbackProtocolResource = resource.ProtocolResource;
        ReferenceEquals(fallbackProtocolResource, resource.ProtocolResource).ShouldBeTrue();

        ReadResourceResult missingRead = await resource.ReadAsync(
            Request(initial.ResourceUri),
            TestContext.Current.CancellationToken);
        TextResourceContents missingText = missingRead.Contents.Single().ShouldBeOfType<TextResourceContents>();
        missingText.Uri.ShouldBe(initial.ResourceUri);
        missingText.MimeType.ShouldBe("text/plain");
        missingText.Text.ShouldBe("unknown_resource");

        // Re-introducing the URI in a later reload immediately resumes live updates.
        provider.Reload(new SkillCorpusSnapshot([initial with { Title = "Restored Skill", Markdown = "# Restored body" }], []));
        resource.Descriptor.Title.ShouldBe("Restored Skill");
        resource.ProtocolResource.Title.ShouldBe("Restored Skill");
        ReadResourceResult restoredRead = await resource.ReadAsync(
            Request(initial.ResourceUri),
            TestContext.Current.CancellationToken);
        restoredRead.Contents.Single().ShouldBeOfType<TextResourceContents>().Text.ShouldBe("# Restored body");
    }

    [Fact]
    public async Task SkillMcpResourceGuardsArgumentsAndPreservesValidCorpusOnFailedReload()
    {
        SkillCorpusResource initial = SkillCorpusLoader.LoadEmbedded().Resources[0] with
        {
            Title = "Healthy Skill",
            Markdown = "# Healthy body",
        };
        var provider = new FrontComposerSkillResourceProvider(new SkillCorpusSnapshot([initial], []));
        FrontComposerSkillMcpResource resource = provider.CreateMcpResources().Single(r => r.Descriptor.ResourceUri == initial.ResourceUri);

        Should.Throw<ArgumentNullException>(() => new FrontComposerSkillMcpResource(null!, provider)).ParamName.ShouldBe("descriptor");
        Should.Throw<ArgumentNullException>(() => new FrontComposerSkillMcpResource(resource.Descriptor, null!)).ParamName.ShouldBe("provider");
        Should.Throw<ArgumentNullException>(() => provider.Reload(null!)).ParamName.ShouldBe("snapshot");
        Should.Throw<ArgumentNullException>(() => provider.TryGetDescriptor(null!, out _)).ParamName.ShouldBe("uri");

        SkillCorpusSnapshot invalidSnapshot = new(
            [initial with { Title = "Corrupted Skill", Markdown = "# Corrupted body" }],
            [new SkillCorpusDiagnostic(SkillCorpusDiagnosticCategory.InvalidFrontMatter, "skill.md", "broken front matter")]);

        _ = Should.Throw<InvalidSkillCorpusException>(() => provider.Reload(invalidSnapshot));

        resource.Descriptor.Title.ShouldBe("Healthy Skill");
        resource.ProtocolResource.Title.ShouldBe("Healthy Skill");
        ReadResourceResult readResult = await resource.ReadAsync(
            Request(initial.ResourceUri),
            TestContext.Current.CancellationToken);
        readResult.Contents.Single().ShouldBeOfType<TextResourceContents>().Text.ShouldBe("# Healthy body");
    }

    private static RequestContext<ReadResourceRequestParams> Request(
        string? uri,
        IServiceProvider? services = null) {
        var request = new JsonRpcRequest {
            Id = new RequestId("test-skill-read"),
            Method = RequestMethods.ResourcesRead,
        };
        return new RequestContext<ReadResourceRequestParams>(
            Substitute.For<McpServer>(),
            request,
            new ReadResourceRequestParams {
                Uri = uri!,
            }) {
            Services = services,
        };
    }

    private sealed class ThrowingVisibilityGate : IFrontComposerMcpResourceVisibilityGate {
        public ValueTask<bool> IsVisibleAsync(
            McpResourceDescriptor descriptor,
            FrontComposerMcpAgentContext context,
            CancellationToken cancellationToken)
            => throw new InvalidOperationException("skill resource must not call projection visibility gate");
    }
}
