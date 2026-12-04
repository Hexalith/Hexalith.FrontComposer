using Hexalith.FrontComposer.Mcp.Skills;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Skills;

public sealed class SkillCorpusTests {
    [Fact]
    public void EmbeddedCorpus_LoadsDeterministicFrameworkResources() {
        SkillCorpusSnapshot snapshot = SkillCorpusLoader.LoadEmbedded();

        snapshot.Diagnostics.ShouldBeEmpty();
        snapshot.Resources.Count.ShouldBeGreaterThanOrEqualTo(11);
        snapshot.Resources.Select(r => r.ResourceUri).ShouldBe(snapshot.Resources
            .OrderBy(r => r.Order)
            .ThenBy(r => r.ResourceUri, StringComparer.Ordinal)
            .Select(r => r.ResourceUri));
        snapshot.Resources.ShouldAllBe(r => r.ResourceUri.StartsWith("frontcomposer://skills/", StringComparison.Ordinal));
        // P-37: URIs are canonicalized to lowercase at parse time so all downstream comparisons
        // (registry lookup, IsMatch dispatch, dedupe) agree on a single representation.
        snapshot.Resources.ShouldAllBe(r => string.Equals(r.ResourceUri, r.ResourceUri.ToLowerInvariant(), StringComparison.Ordinal));
        snapshot.Resources.ShouldAllBe(r => r.ContentType == "text/markdown");
        snapshot.Resources.ShouldAllBe(r => r.Fingerprint != null);
        snapshot.Resources.Select(r => r.ResourceUri).ShouldContain("frontcomposer://skills/index");
    }

    [Theory]
    [InlineData("index.md", "index.md")]
    [InlineData("guide.v1.md", "guide.v1.md")]
    [InlineData("domain.v2/guides/guide.v1.md", "domain.v2/guides/guide.v1.md")]
    [InlineData(@"domain.v2\guides\guide.v1.md", "domain.v2/guides/guide.v1.md")]
    public void EmbeddedResourcePathPreservesLiteralDots(string relativeName, string expectedPath)
    {
        SkillCorpusLoader.ToPath("Hexalith.FrontComposer.Mcp.Skills." + relativeName)
            .ShouldBe("docs/skills/frontcomposer/" + expectedPath);
    }

    [Fact]
    public void Extraction_ExposesOnlyAgentReferenceSections() {
        const string Source = """
            ---
            id: example
            title: Example
            version: 1.0.0
            audience: agent
            docfx: true
            mcpResource: true
            resourceUri: frontcomposer://skills/example
            order: 1
            sourceDoc: docs/skills/frontcomposer/example.md
            narrative: true
            references: true
            ---
            <!-- frontcomposer:section narrative -->
            Human-only concept text.
            <!-- /frontcomposer:section -->
            <!-- frontcomposer:section agent-reference -->
            Agent-safe reference text.
            <!-- /frontcomposer:section -->
            """;

        SkillCorpusSnapshot snapshot = SkillCorpusParser.Parse([
            new SkillCorpusSource("docs/skills/frontcomposer/example.md", Source),
        ]);

        snapshot.Diagnostics.ShouldBeEmpty();
        snapshot.Resources.Single().Markdown.ShouldContain("Agent-safe reference text.");
        snapshot.Resources.Single().Markdown.ShouldNotContain("Human-only concept text.");
        snapshot.Resources.Single().Fingerprint!.AlgorithmId.ShouldBe("frontcomposer.schema.sha256.canonical-json.v1");
        snapshot.Resources.Single().Fingerprint!.Value.Length.ShouldBe(64);
    }

    [Theory]
    [InlineData("2147483647", int.MaxValue)]
    [InlineData("2147483648", null)]
    public void Parse_OrderMustFitInInt32(string order, int? expectedOrder)
    {
        const string SourcePath = "docs/skills/frontcomposer/order-example.md";
        string source = $$"""
            ---
            id: order-example
            title: Order example
            version: 1.0.0
            audience: agent
            docfx: true
            mcpResource: true
            resourceUri: frontcomposer://skills/order-example
            order: {{order}}
            sourceDoc: {{SourcePath}}
            narrative: true
            references: true
            ---
            <!-- frontcomposer:section agent-reference -->
            Example reference text.
            <!-- /frontcomposer:section -->
            """;

        SkillCorpusSnapshot snapshot = SkillCorpusParser.Parse([new SkillCorpusSource(SourcePath, source)]);

        if (expectedOrder is int parsedOrder)
        {
            snapshot.Diagnostics.ShouldBeEmpty();
            snapshot.Resources.ShouldHaveSingleItem().Order.ShouldBe(parsedOrder);
        }
        else
        {
            snapshot.Resources.ShouldBeEmpty();
            SkillCorpusDiagnostic diagnostic = snapshot.Diagnostics.ShouldHaveSingleItem();
            diagnostic.Category.ShouldBe(SkillCorpusDiagnosticCategory.InvalidFrontMatter);
            diagnostic.Source.ShouldBe(SourcePath);
            diagnostic.Message.ShouldBe("Front matter field 'order' must be a non-negative integer.");
        }
    }

    [Fact]
    public void Extraction_FailsClosedOnUnknownNestedUnterminatedAndDuplicateMarkers() {
        // P-34: AC15 covers nested, overlapping, unterminated, AND duplicated marker blocks. A
        // dedicated test case for the duplicate-block scenario (two consecutive openers of the
        // same kind) protects the seenKinds guard from regression.
        static string BuildSource(string body) => $$"""
            ---
            id: bad
            title: Bad
            version: 1.0.0
            audience: agent
            docfx: true
            mcpResource: true
            resourceUri: frontcomposer://skills/bad
            order: 1
            sourceDoc: docs/skills/frontcomposer/bad.md
            narrative: true
            references: true
            ---
            {{body}}
            """;

        string[] bodies = [
            // Unknown marker name
            "<!-- frontcomposer:section hidden -->\nNope.\n<!-- /frontcomposer:section -->",
            // Nested markers
            "<!-- frontcomposer:section agent-reference -->\n<!-- frontcomposer:section narrative -->\nNope.\n<!-- /frontcomposer:section -->\n<!-- /frontcomposer:section -->",
            // Unterminated marker
            "<!-- frontcomposer:section agent-reference -->\nNope.",
            // Duplicate block of the same kind
            "<!-- frontcomposer:section agent-reference -->\nFirst.\n<!-- /frontcomposer:section -->\n<!-- frontcomposer:section agent-reference -->\nSecond.\n<!-- /frontcomposer:section -->",
        ];

        foreach (string body in bodies) {
            SkillCorpusSnapshot snapshot = SkillCorpusParser.Parse([
                new SkillCorpusSource("docs/skills/frontcomposer/bad.md", BuildSource(body)),
            ]);

            snapshot.Diagnostics.ShouldNotBeEmpty($"body should fail closed: {body}");
            snapshot.Resources.ShouldBeEmpty();
        }
    }

    [Theory]
    [InlineData("```", "```", "")]
    [InlineData("~~~", "~~~", "")]
    [InlineData(" ~~~~", "   ~~~~~", "~~~")]
    [InlineData("~~~", "~~~", "```")]
    [InlineData("~~~", "~~~", "~~~sample")]
    [InlineData("~~~", "~~~", "    ~~~")]
    [InlineData("~~~", "~~~", "\t~~~")]
    [InlineData("````", "````", "```")]
    public void Extraction_IgnoresMarkersInsideFencedCodeBlocks(
        string openingFence,
        string closingFence,
        string fenceExamples)
    {
        // P-20: a doc that documents the marker syntax via fenced code must not have its
        // examples interpreted as live markers.
        string source = $$"""
            ---
            id: docs-marker-example
            title: Docs marker example
            version: 1.0.0
            audience: agent
            docfx: true
            mcpResource: true
            resourceUri: frontcomposer://skills/docs/marker-example
            order: 1
            sourceDoc: docs/skills/frontcomposer/docs/marker-example.md
            narrative: true
            references: true
            ---
            {{openingFence}}markdown
            <!-- frontcomposer:section agent-reference -->
            Sample outside the actual agent reference.
            <!-- /frontcomposer:section -->
            {{closingFence}}

            <!-- frontcomposer:section agent-reference -->
            Authors mark agent-only sections like:

            {{openingFence}}markdown
            {{fenceExamples}}
            <!-- frontcomposer:section narrative -->
            Inside fence; not a real marker.
            <!-- /frontcomposer:section -->
            {{closingFence}}

            The agent can copy that pattern.
            <!-- /frontcomposer:section -->
            """;

        SkillCorpusSnapshot snapshot = SkillCorpusParser.Parse([
            new SkillCorpusSource("docs/skills/frontcomposer/docs/marker-example.md", source),
        ]);

        snapshot.Diagnostics.ShouldBeEmpty();
        string markdown = snapshot.Resources.ShouldHaveSingleItem().Markdown;
        markdown.ShouldNotContain("Sample outside the actual agent reference.");
        markdown.ShouldContain(openingFence + "markdown");
        markdown.ShouldContain("<!-- frontcomposer:section narrative -->");
        markdown.ShouldContain("Inside fence; not a real marker.");
        markdown.ShouldContain(closingFence);
        markdown.ShouldEndWith("The agent can copy that pattern.");
    }

    [Theory]
    [InlineData("    ", "~~~")]
    [InlineData("\t", "~~~")]
    public void ExtractionTreatsIndentedFenceTextAsLiteral(string indentation, string fence)
    {
        const string Path = "docs/skills/frontcomposer/indented-example.md";
        string source = $$"""
            ---
            id: indented-example
            title: Indented example
            version: 1.0.0
            audience: agent
            docfx: true
            mcpResource: true
            resourceUri: frontcomposer://skills/indented-example
            order: 1
            sourceDoc: {{Path}}
            narrative: true
            references: true
            ---
            {{indentation}}{{fence}}markdown

            <!-- frontcomposer:section agent-reference -->

            {{indentation}}{{fence}}csharp

            Actual agent reference.
            <!-- /frontcomposer:section -->
            """;

        SkillCorpusSnapshot snapshot = SkillCorpusParser.Parse([new SkillCorpusSource(Path, source)]);

        snapshot.Diagnostics.ShouldBeEmpty();
        string markdown = snapshot.Resources.ShouldHaveSingleItem().Markdown;
        markdown.ShouldStartWith(indentation + fence + "csharp");
        markdown.ShouldEndWith("Actual agent reference.");
        SkillCorpusSnippetValidator.Validate(snapshot, [typeof(Contracts.Attributes.CommandAttribute).Assembly])
            .Diagnostics.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("    ", "  ")]
    [InlineData("  ", "    ")]
    public void ExtractionPreservesListIndentedBacktickFences(string openingIndent, string closingIndent)
    {
        string body = $$"""
            <!-- frontcomposer:section agent-reference -->
            - An example inside a list:

            {{openingIndent}}```markdown
              <!-- frontcomposer:section narrative -->
              A literal marker in a list fence.
              <!-- /frontcomposer:section -->
            {{closingIndent}}```

            Actual agent reference.
            <!-- /frontcomposer:section -->
            """;

        SkillCorpusSnapshot snapshot = ParseMarkerBody(body);

        snapshot.Diagnostics.ShouldBeEmpty();
        string markdown = snapshot.Resources.ShouldHaveSingleItem().Markdown;
        markdown.ShouldContain("<!-- frontcomposer:section narrative -->");
        markdown.ShouldEndWith("Actual agent reference.");
    }

    [Fact]
    public void ExtractionKeepsIndentedSectionMarkersLiteral()
    {
        const string Body = """
                <!-- frontcomposer:section agent-reference -->
                Example outside the agent reference.
                <!-- /frontcomposer:section -->

            <!-- frontcomposer:section agent-reference -->
                <!-- frontcomposer:section narrative -->
                Example inside the agent reference.
                <!-- /frontcomposer:section -->

            Actual agent reference.
            <!-- /frontcomposer:section -->
            """;

        SkillCorpusSnapshot snapshot = ParseMarkerBody(Body);

        snapshot.Diagnostics.ShouldBeEmpty();
        string markdown = snapshot.Resources.ShouldHaveSingleItem().Markdown;
        markdown.ShouldNotContain("Example outside the agent reference.");
        markdown.ShouldStartWith("    <!-- frontcomposer:section narrative -->");
        markdown.ShouldEndWith("Actual agent reference.");
    }

    [Fact]
    public void ExtractionIgnoresFenceTextInsideMultilineHtmlComments()
    {
        const string Body = """
            <!-- Comments can document the opening syntax.
            ~~~csharp
            -->

            <!-- frontcomposer:section agent-reference -->
            <!-- This comment documents a tilde fence.
            ~~~
            -->
            Actual agent reference.
            <!-- /frontcomposer:section -->
            """;

        SkillCorpusSnapshot snapshot = ParseMarkerBody(Body);

        snapshot.Diagnostics.ShouldBeEmpty();
        string markdown = snapshot.Resources.ShouldHaveSingleItem().Markdown;
        markdown.ShouldNotContain("Comments can document the opening syntax.");
        markdown.ShouldContain("This comment documents a tilde fence.");
        markdown.ShouldEndWith("Actual agent reference.");
    }

    [Theory]
    [InlineData("```cs{title=Demo}")]
    [InlineData("~~~csharp")]
    public void ExtractionReportsUnterminatedCSharpFenceAtSource(string fence)
    {
        string body = $$"""
            <!-- frontcomposer:section agent-reference -->
            {{fence}}
            System.Console.WriteLine("example");
            <!-- /frontcomposer:section -->
            """;

        SkillCorpusSnapshot snapshot = ParseMarkerBody(body);

        snapshot.Resources.ShouldBeEmpty();
        SkillCorpusDiagnostic diagnostic = snapshot.Diagnostics.ShouldHaveSingleItem();
        diagnostic.Category.ShouldBe(SkillCorpusDiagnosticCategory.BrokenSnippet);
        diagnostic.Source.ShouldBe("docs/skills/frontcomposer/marker-example.md");
    }

    private static SkillCorpusSnapshot ParseMarkerBody(string body)
    {
        const string Path = "docs/skills/frontcomposer/marker-example.md";
        string text = $$"""
            ---
            id: marker-example
            title: Example markers
            version: 1.0.0
            audience: agent
            docfx: true
            mcpResource: true
            resourceUri: frontcomposer://skills/marker-example
            order: 1
            sourceDoc: {{Path}}
            narrative: true
            references: true
            ---
            {{body}}
            """;
        return SkillCorpusParser.Parse([new SkillCorpusSource(Path, text)]);
    }

    [Fact]
    public void ManifestValidation_RejectsDuplicateResourceSlugsCaseInsensitively() {
        const string One = """
            ---
            id: one
            title: One
            version: 1.0.0
            audience: agent
            docfx: true
            mcpResource: true
            resourceUri: frontcomposer://skills/Duplicate
            order: 1
            sourceDoc: docs/skills/frontcomposer/one.md
            narrative: true
            references: true
            ---
            <!-- frontcomposer:section agent-reference -->
            One
            <!-- /frontcomposer:section -->
            """;
        const string Two = """
            ---
            id: two
            title: Two
            version: 1.0.0
            audience: agent
            docfx: true
            mcpResource: true
            resourceUri: frontcomposer://skills/duplicate
            order: 2
            sourceDoc: docs/skills/frontcomposer/two.md
            narrative: true
            references: true
            ---
            <!-- frontcomposer:section agent-reference -->
            Two
            <!-- /frontcomposer:section -->
            """;

        SkillCorpusSnapshot snapshot = SkillCorpusParser.Parse([
            new SkillCorpusSource("docs/skills/frontcomposer/one.md", One),
            new SkillCorpusSource("docs/skills/frontcomposer/two.md", Two),
        ]);

        snapshot.Diagnostics.ShouldContain(d => d.Category == SkillCorpusDiagnosticCategory.DuplicateResource);
        snapshot.Resources.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("one", "two", "one")]
    [InlineData("two", "MANIFEST", "frontcomposer://skills/manifest")]
    [InlineData("skills-manifest", "two", "skills-manifest")]
    public void ManifestValidationRejectsResourceIdentityCollisions(string id, string slug, string collision) {
        static SkillCorpusSource Source(string file, string id, string slug) => new(file, $$"""
            ---
            id: {{id}}
            title: Example
            version: 1.0.0
            audience: agent
            docfx: true
            mcpResource: true
            resourceUri: frontcomposer://skills/{{slug}}
            order: 1
            sourceDoc: first.md
            narrative: true
            references: true
            ---
            <!-- frontcomposer:section agent-reference -->
            Example
            <!-- /frontcomposer:section -->
            """);

        SkillCorpusSnapshot snapshot = SkillCorpusParser.Parse([
            Source("first.md", "one", "one"),
            Source("second.md", id, slug),
        ]);

        SkillCorpusDiagnostic diagnostic = snapshot.Diagnostics.ShouldHaveSingleItem();
        diagnostic.Category.ShouldBe(SkillCorpusDiagnosticCategory.DuplicateResource);
        diagnostic.Source.ShouldBe("second.md");
        diagnostic.Message.ShouldContain($"'{collision}'");
        snapshot.Resources.ShouldBeEmpty();
    }

    [Fact]
    public void ParseOne_DoesNotDiscardLaterValidFilesAfterEarlierFailure() {
        // P-2: the parser uses a per-file diagnostic delta so one bad file no longer nukes
        // every subsequent valid file. The first source is missing its front matter; the second
        // is well-formed and must still be parsed into a resource.
        const string Bad = "no front matter";
        const string Good = """
            ---
            id: good
            title: Good
            version: 1.0.0
            audience: agent
            docfx: true
            mcpResource: true
            resourceUri: frontcomposer://skills/good
            order: 1
            sourceDoc: docs/skills/frontcomposer/good.md
            narrative: true
            references: true
            ---
            <!-- frontcomposer:section agent-reference -->
            Good
            <!-- /frontcomposer:section -->
            """;

        SkillCorpusSnapshot snapshot = SkillCorpusParser.Parse([
            new SkillCorpusSource("docs/skills/frontcomposer/bad.md", Bad),
            new SkillCorpusSource("docs/skills/frontcomposer/good.md", Good),
        ]);

        // Diagnostics include the bad file's failure but the good file is still parsed and
        // would surface as a resource if there were no other diagnostics. The contract: a single
        // bad doc no longer means the parser silently drops every later doc as well.
        snapshot.Diagnostics.ShouldContain(d => d.Source == "docs/skills/frontcomposer/bad.md");
        snapshot.Diagnostics.Count(d => d.Source == "docs/skills/frontcomposer/good.md").ShouldBe(0);
    }

    [Fact]
    public void ProviderAcceptsAnAdvisoryButRejectsAMixedSnapshot() {
        SkillCorpusSnapshot valid = SkillCorpusLoader.LoadEmbedded();
        SkillCorpusDiagnostic advisory = SkillCorpusReleaseGuard.ValidateAgainstBaseline(
            valid, new EmptySkillCorpusBaselineProvider()).Diagnostics.ShouldHaveSingleItem();
        var provider = new FrontComposerSkillResourceProvider(valid with { Diagnostics = [advisory] });
        provider.Read(valid.Resources[0].ResourceUri, CancellationToken.None).IsSuccess.ShouldBeTrue();

        SkillCorpusSnapshot invalid = SkillCorpusParser.Parse([new SkillCorpusSource("bad.md", "missing front matter")]);
        SkillCorpusSnapshot mixed = invalid with { Diagnostics = [advisory, .. invalid.Diagnostics] };
        var error = Should.Throw<InvalidSkillCorpusException>(() => new FrontComposerSkillResourceProvider(mixed));
        error.Diagnostics.ShouldContain(invalid.Diagnostics.Single());
    }

    [Fact]
    public void Provider_ThrowsInvalidSkillCorpusWithDiagnosticsOnSnapshotErrors() {
        // P-45: invalid corpus at startup throws InvalidSkillCorpusException with the diagnostics
        // included in the message so an operator can triage without a debugger.
        SkillCorpusSnapshot bad = new(
            [],
            [new SkillCorpusDiagnostic(
                SkillCorpusDiagnosticCategory.MissingFrontMatter,
                "docs/skills/frontcomposer/bad.md",
                "Skill source must start with front matter.")]);

        InvalidSkillCorpusException ex = Should.Throw<InvalidSkillCorpusException>(
            () => new FrontComposerSkillResourceProvider(bad));
        ex.Diagnostics.Count.ShouldBe(1);
        ex.Message.ShouldContain("docs/skills/frontcomposer/bad.md");
        ex.Message.ShouldContain("MissingFrontMatter");
    }

    [Fact]
    public void Fingerprint_IncludesMarkdownBodyDigest() {
        // P-39: identical metadata + different body must produce different fingerprints so AC8
        // drift detection works on content changes alone.
        string template = """
            ---
            id: bodyhash
            title: Body hash
            version: 1.0.0
            audience: agent
            docfx: true
            mcpResource: true
            resourceUri: frontcomposer://skills/bodyhash
            order: 1
            sourceDoc: docs/skills/frontcomposer/bodyhash.md
            narrative: true
            references: true
            ---
            <!-- frontcomposer:section agent-reference -->
            <BODY>
            <!-- /frontcomposer:section -->
            """;

        SkillCorpusSnapshot first = SkillCorpusParser.Parse([
            new SkillCorpusSource("docs/skills/frontcomposer/bodyhash.md", template.Replace("<BODY>", "First version of body.", StringComparison.Ordinal)),
        ]);
        SkillCorpusSnapshot second = SkillCorpusParser.Parse([
            new SkillCorpusSource("docs/skills/frontcomposer/bodyhash.md", template.Replace("<BODY>", "Second version of body.", StringComparison.Ordinal)),
        ]);

        first.Diagnostics.ShouldBeEmpty();
        second.Diagnostics.ShouldBeEmpty();
        first.Resources.Single().Fingerprint!.Value.ShouldNotBe(second.Resources.Single().Fingerprint!.Value);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FingerprintDistinguishesCollectionElementBoundaries(bool publicApiReferences)
    {
        string left = FingerprintWithCollection("[A|B, C]", publicApiReferences);
        string right = FingerprintWithCollection("[A, B|C]", publicApiReferences);
        string unambiguous = FingerprintWithCollection("[A, B, C]", publicApiReferences);

        left.ShouldNotBe(right);
        left.ShouldNotBe(unambiguous);
        right.ShouldNotBe(unambiguous);
        left.ShouldBe(FingerprintWithCollection("[C, A|B]", publicApiReferences));
        right.ShouldBe(FingerprintWithCollection("[B|C, A]", publicApiReferences));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FingerprintDistinguishesAnElementThatNormalizesToEmptyFromAnEmptyCollection(bool publicApiReferences)
    {
        FingerprintWithCollection("[\u200B\u200C]", publicApiReferences)
            .ShouldNotBe(FingerprintWithCollection("[]", publicApiReferences));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FingerprintSortsFramedCollectionsByCanonicalElementValue(bool publicApiReferences)
    {
        FingerprintWithCollection("[A|Q, B]", publicApiReferences)
            .ShouldBe(FingerprintWithCollection("[\u200B A|Q, B]", publicApiReferences));
    }

    [Fact]
    public void FingerprintAcceptsLargeFramedCollections()
    {
        string prefix = "[" + string.Concat(Enumerable.Repeat("a,", 200_000));

        FingerprintWithCollection(prefix + "a|b]", true)
            .ShouldNotBe(FingerprintWithCollection(prefix + "a|c]", true));
    }

    [Fact]
    public void FingerprintPreservesTheHistoricalUnambiguousDigest()
    {
        FingerprintWithCollection("[C, A, B]", true).ShouldBe("18ae9c6ab0f173980d19c8fb1e84bf438b3d3ab2f350f6d1ecf5489d5b09e2fe");
    }

    [Fact]
    public void FingerprintMatchesTheFramedUtf8DigestVector()
    {
        FingerprintWithCollection("[\u200B\u00E9|Q, B]", true)
            .ShouldBe("30ee82a7b5c2bb8a7c23ad9c98bc131c5223dd28224d10d96ee57c373c5a1f05");
    }

    private static string FingerprintWithCollection(string values, bool publicApiReferences)
    {
        string collection = publicApiReferences ? "publicApiReferences" : "samplePaths";
        string text = $$"""
            ---
            id: fingerprint-collection
            title: Fingerprint collection
            version: 1.0.0
            audience: agent
            docfx: true
            mcpResource: true
            resourceUri: frontcomposer://skills/fingerprint-collection
            order: 1
            sourceDoc: docs/skills/frontcomposer/fingerprint-collection.md
            narrative: true
            references: true
            {{collection}}: {{values}}
            ---
            <!-- frontcomposer:section agent-reference -->
            Example reference text.
            <!-- /frontcomposer:section -->
            """;

        SkillCorpusSnapshot snapshot = SkillCorpusParser.Parse([
            new SkillCorpusSource("docs/skills/frontcomposer/fingerprint-collection.md", text),
        ]);
        snapshot.Diagnostics.ShouldBeEmpty();
        SkillCorpusResource resource = snapshot.Resources.Single();
        resource.Fingerprint!.AlgorithmId.ShouldBe("frontcomposer.schema.sha256.canonical-json.v1");
        return resource.Fingerprint.Value;
    }

    [Fact]
    public void ReferenceValidator_FindsMissingPublicApiReferences() {
        SkillCorpusSnapshot snapshot = SkillCorpusLoader.LoadEmbedded();

        SkillCorpusValidationResult result = SkillCorpusReferenceValidator.Validate(snapshot, [
            typeof(Contracts.Attributes.CommandAttribute).Assembly,
            typeof(FrontComposerMcpOptions).Assembly,
        ]);

        result.Diagnostics.ShouldBeEmpty();

        SkillCorpusValidationResult broken = SkillCorpusReferenceValidator.Validate(
            snapshot with {
                Resources = [
                    snapshot.Resources[0] with {
                        PublicApiReferences = ["Hexalith.FrontComposer.Contracts.Attributes.DoesNotExistAttribute"],
                    },
                ],
            },
            [typeof(Contracts.Attributes.CommandAttribute).Assembly]);

        broken.Diagnostics.ShouldContain(d => d.Category == SkillCorpusDiagnosticCategory.MissingPublicApiReference);
    }

    [Fact]
    public void ReferenceValidator_RejectsArbitraryBclTypeReferences() {
        // P-22: dropping the Type.GetType fallback means a reference to System.Diagnostics.Process
        // resolves only against the supplied assemblies. Since CommandAttribute's assembly does
        // not export Process, the reference should be flagged as missing.
        SkillCorpusSnapshot snapshot = SkillCorpusLoader.LoadEmbedded();

        SkillCorpusValidationResult result = SkillCorpusReferenceValidator.Validate(
            snapshot with {
                Resources = [
                    snapshot.Resources[0] with {
                        PublicApiReferences = ["System.Diagnostics.Process"],
                    },
                ],
            },
            [typeof(Contracts.Attributes.CommandAttribute).Assembly]);

        result.Diagnostics.ShouldContain(d => d.Category == SkillCorpusDiagnosticCategory.MissingPublicApiReference);
    }

    [Fact]
    public void ReferenceValidator_RejectsSamplePathTraversalOutsideProjectRoot() {
        // P-23: samplePaths must not escape projectRoot via `..`.
        SkillCorpusSnapshot snapshot = SkillCorpusLoader.LoadEmbedded();
        string projectRoot = AppContext.BaseDirectory;
        SkillCorpusValidationResult result = SkillCorpusReferenceValidator.Validate(
            snapshot with {
                Resources = [
                    snapshot.Resources[0] with {
                        SamplePaths = ["../../etc/passwd"],
                    },
                ],
            },
            [typeof(Contracts.Attributes.CommandAttribute).Assembly],
            projectRoot);

        result.Diagnostics.ShouldContain(d =>
            d.Category == SkillCorpusDiagnosticCategory.MissingSamplePath
            && d.Message.Contains("outside project root", StringComparison.Ordinal));
    }

    [Fact]
    public void ReferenceValidatorChecksResolvedSamplePaths() {
        DirectoryInfo fixture = Directory.CreateTempSubdirectory("fc-samples-");
        try {
            DirectoryInfo project = fixture.CreateSubdirectory("project");
            DirectoryInfo samples = project.CreateSubdirectory("samples");
            File.WriteAllText(Path.Combine(samples.FullName, "example.txt"), "sample");
            string projectRoot = project.FullName;
            List<string> samplePaths = ["samples/example.txt", "missing.txt"];
            List<string> expected = ["Sample path 'missing.txt' was not found."];
            if (!OperatingSystem.IsWindows()) {
                DirectoryInfo sibling = fixture.CreateSubdirectory("project-sibling");
                string siblingFile = Path.Combine(sibling.FullName, "example.txt");
                File.WriteAllText(siblingFile, "other sample");
                projectRoot = Path.Combine(fixture.FullName, "project-alias");
                _ = Directory.CreateSymbolicLink(projectRoot, project.FullName);
                _ = Directory.CreateSymbolicLink(Path.Combine(project.FullName, "inside"), "samples");
                _ = Directory.CreateSymbolicLink(Path.Combine(project.FullName, "outside"), sibling.FullName);
                _ = Directory.CreateSymbolicLink(Path.Combine(project.FullName, "current"), ".");
                _ = File.CreateSymbolicLink(Path.Combine(project.FullName, "linked-file.txt"), siblingFile);
                _ = File.CreateSymbolicLink(Path.Combine(project.FullName, "dangling.txt"), "missing-target.txt");
                _ = File.CreateSymbolicLink(Path.Combine(project.FullName, "missing-directory.txt"), "missing/../samples/example.txt");
                _ = File.CreateSymbolicLink(Path.Combine(project.FullName, "file-as-directory.txt"), "samples/example.txt/../../samples/example.txt");

                string excessiveLinks = string.Join('/', Enumerable.Repeat("current", 65).Append("samples/example.txt"));
                samplePaths.AddRange([
                    "inside/example.txt", "outside/example.txt", "linked-file.txt", "dangling.txt",
                    "missing-directory.txt", "file-as-directory.txt", excessiveLinks,
                ]);
                expected.AddRange([
                    "Sample path 'outside/example.txt' resolves outside project root.",
                    "Sample path 'linked-file.txt' resolves outside project root.",
                    "Sample path 'dangling.txt' could not be resolved.",
                    "Sample path 'missing-directory.txt' could not be resolved.",
                    "Sample path 'file-as-directory.txt' could not be resolved.",
                    $"Sample path '{excessiveLinks}' could not be resolved.",
                ]);
            }

            SkillCorpusSnapshot snapshot = SkillCorpusLoader.LoadEmbedded();
            SkillCorpusValidationResult result = SkillCorpusReferenceValidator.Validate(
                snapshot with {
                    Resources = [
                        snapshot.Resources[0] with { PublicApiReferences = [], SamplePaths = samplePaths },
                    ],
                },
                [],
                projectRoot);

            result.Diagnostics.ShouldAllBe(diagnostic => diagnostic.Category == SkillCorpusDiagnosticCategory.MissingSamplePath);
            result.Diagnostics.Select(diagnostic => diagnostic.Message).ShouldBe(expected);
        }
        finally {
            fixture.Delete(recursive: true);
        }
    }

    [Fact]
    public void ReleaseGuard_RequiresMigrationOwnerForBreakingCorpusChanges() {
        SkillCorpusSnapshot snapshot = SkillCorpusLoader.LoadEmbedded();
        SkillCorpusResource resource = snapshot.Resources.Single(r => r.ResourceUri == "frontcomposer://skills/index");

        SkillCorpusReleaseGuard.ValidateBreakingChangesRequireMigration([resource])
            .Diagnostics.ShouldContain(d => d.Category == SkillCorpusDiagnosticCategory.MigrationGuideMissing);

        SkillCorpusReleaseGuard.ValidateBreakingChangesRequireMigration([
            resource with { MigrationOwner = "Story 9-5" },
        ]).Diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public void ReleaseGuard_RejectsHandwaveMigrationOwners() {
        // P-35: "TBD" / "unknown" / "none" are not valid migration owners. The pattern requires
        // an actual `Story X-Y` reference.
        SkillCorpusSnapshot snapshot = SkillCorpusLoader.LoadEmbedded();
        SkillCorpusResource resource = snapshot.Resources.Single(r => r.ResourceUri == "frontcomposer://skills/index");

        foreach (string handwave in new[] { "TBD", "unknown", "none", "todo", "later" }) {
            SkillCorpusReleaseGuard.ValidateBreakingChangesRequireMigration([
                resource with { MigrationOwner = handwave },
            ]).Diagnostics.ShouldContain(d => d.Category == SkillCorpusDiagnosticCategory.MigrationGuideMissing);
        }
    }

    [Fact]
    public void ReleaseGuard_BaselineCompareEmitsMigrationGapWhenApiReferencesDrift() {
        // P-41: the baseline-comparison overload emits MigrationGuideMissing when public API
        // references drift between baseline and current and the migration owner is missing.
        SkillCorpusSnapshot current = SkillCorpusLoader.LoadEmbedded();
        SkillCorpusResource indexResource = current.Resources.Single(r => r.ResourceUri == "frontcomposer://skills/index");
        SkillCorpusSnapshot baseline = current with {
            Resources = [
                indexResource with {
                    PublicApiReferences = [.. indexResource.PublicApiReferences, "Hexalith.FrontComposer.Contracts.Attributes.OldAttribute"],
                },
            ],
        };

        SkillCorpusValidationResult result = SkillCorpusReleaseGuard.ValidateAgainstBaseline(
            current,
            new StubBaselineProvider(baseline));

        result.IsValid.ShouldBeFalse();
        result.Diagnostics.ShouldContain(d =>
            d.Category == SkillCorpusDiagnosticCategory.MigrationGuideMissing
            && d.Message.Contains(indexResource.ResourceUri, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("Story 9-5", false)]
    [InlineData("Story 9-5", true)]
    public void ReleaseGuardMissingBaselineUriCannotBeAuthorizedByOldOwner(string? baselineOwner, bool renamed) {
        SkillCorpusSnapshot snapshot = SkillCorpusLoader.LoadEmbedded();
        SkillCorpusResource original = snapshot.Resources.Single(r => r.ResourceUri == "frontcomposer://skills/index") with {
            MigrationOwner = baselineOwner,
        };
        SkillCorpusSnapshot baseline = snapshot with { Resources = [original] };
        // A URI rename remains an addition plus a removal, even with the same ID and an owner on both rows.
        SkillCorpusSnapshot current = snapshot with {
            Resources = renamed ? [original with { ResourceUri = "frontcomposer://skills/new-index" }] : [],
        };

        SkillCorpusValidationResult result = SkillCorpusReleaseGuard.ValidateAgainstBaseline(
            current, new StubBaselineProvider(baseline));

        result.IsValid.ShouldBeFalse();
        SkillCorpusDiagnostic removal = result.Diagnostics.ShouldHaveSingleItem();
        removal.Category.ShouldBe(SkillCorpusDiagnosticCategory.MigrationGuideMissing);
        removal.Source.ShouldBe(original.SourceDoc);
        removal.Message.ShouldContain(original.ResourceUri);
        removal.Message.ShouldContain("Intentional removal requires separate migration review");
        removal.IsInformational.ShouldBeFalse();
    }

    [Fact]
    public void ReleaseGuardReportsEachMissingResourceWithItsBaselineSource() {
        SkillCorpusSnapshot baseline = SkillCorpusLoader.LoadEmbedded();
        SkillCorpusSnapshot current = baseline with { Resources = [] };

        SkillCorpusValidationResult result = SkillCorpusReleaseGuard.ValidateAgainstBaseline(
            current, new StubBaselineProvider(baseline));

        result.IsValid.ShouldBeFalse();
        result.Diagnostics.Select(d => d.Source).ShouldBe(baseline.Resources.Select(r => r.SourceDoc));
        result.Diagnostics.ShouldAllBe(d => d.Category == SkillCorpusDiagnosticCategory.MigrationGuideMissing);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReleaseGuardReportsOnlyTheMissingUriWhenOtherResourcesRemain(bool hasAdvisory) {
        SkillCorpusSnapshot snapshot = SkillCorpusLoader.LoadEmbedded();
        SkillCorpusResource[] resources = snapshot.Resources.Take(3).ToArray();
        SkillCorpusResource retained = resources[0];
        SkillCorpusResource removed = resources[1];
        SkillCorpusResource added = resources[2] with { MigrationOwner = null };
        SkillCorpusDiagnostic advisory = new(
            SkillCorpusDiagnosticCategory.BaselineMismatch,
            added.SourceDoc,
            "An advisory does not make the current corpus incomplete.") { IsInformational = true };
        SkillCorpusSnapshot baseline = snapshot with { Resources = [retained, removed] };
        SkillCorpusSnapshot current = snapshot with {
            Resources = [retained, added],
            Diagnostics = hasAdvisory ? [advisory] : [],
        };

        SkillCorpusValidationResult result = SkillCorpusReleaseGuard.ValidateAgainstBaseline(
            current, new StubBaselineProvider(baseline));

        result.IsValid.ShouldBeFalse();
        result.Diagnostics.Where(d => d.IsInformational).ShouldBe(current.Diagnostics);
        SkillCorpusDiagnostic removal = result.Diagnostics.Where(d => !d.IsInformational).ShouldHaveSingleItem();
        removal.Category.ShouldBe(SkillCorpusDiagnosticCategory.MigrationGuideMissing);
        removal.Source.ShouldBe(removed.SourceDoc);
        removal.Message.ShouldContain(removed.ResourceUri);
    }

    [Theory]
    [InlineData("1.0.0", null, true)]
    [InlineData("0.9.0", "Story 9-5", true)]
    [InlineData("0.9.0", null, false)]
    public void ReleaseGuardStillAllowsAdditionsAndChecksVersionsOfRetainedResources(
        string currentVersion, string? currentOwner, bool valid) {
        SkillCorpusSnapshot snapshot = SkillCorpusLoader.LoadEmbedded();
        SkillCorpusResource[] resources = snapshot.Resources.Take(2).ToArray();
        SkillCorpusResource retained = resources[0] with { Version = "1.0.0", MigrationOwner = null };
        SkillCorpusSnapshot baseline = snapshot with { Resources = [retained] };
        SkillCorpusSnapshot current = snapshot with {
            Resources = [
                retained with { Version = currentVersion, MigrationOwner = currentOwner },
                resources[1] with { MigrationOwner = null },
            ],
        };

        SkillCorpusValidationResult result = SkillCorpusReleaseGuard.ValidateAgainstBaseline(
            current, new StubBaselineProvider(baseline));

        result.IsValid.ShouldBe(valid);
        if (valid) {
            result.Diagnostics.ShouldBeEmpty();
        }
        else {
            SkillCorpusDiagnostic drift = result.Diagnostics.ShouldHaveSingleItem();
            drift.Category.ShouldBe(SkillCorpusDiagnosticCategory.MigrationGuideMissing);
            drift.Source.ShouldBe(retained.SourceDoc);
            drift.Message.ShouldContain("has changed public API references or version");
        }
    }

    [Fact]
    public void ReleaseGuard_BaselineCompareEmitsBenignDiagnosticWhenNoBaselineConfigured() {
        // P-41: empty baseline provider returns a single benign diagnostic so the release
        // pipeline can detect that the comparison is not yet wired without blocking the build.
        SkillCorpusSnapshot current = SkillCorpusLoader.LoadEmbedded();

        SkillCorpusValidationResult result = SkillCorpusReleaseGuard.ValidateAgainstBaseline(
            current,
            new EmptySkillCorpusBaselineProvider());

        result.IsValid.ShouldBeTrue();
        _ = result.Diagnostics.ShouldHaveSingleItem();
        result.Diagnostics.Single().Category.ShouldBe(SkillCorpusDiagnosticCategory.BaselineMismatch);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ReleaseValidationPreservesCurrentParserErrors(bool hasBaseline) {
        SkillCorpusSnapshot current = SkillCorpusParser.Parse([new SkillCorpusSource("bad.md", "missing front matter")]);
        ISkillCorpusBaselineProvider baseline = hasBaseline
            ? new StubBaselineProvider(SkillCorpusLoader.LoadEmbedded())
            : new EmptySkillCorpusBaselineProvider();

        SkillCorpusValidationResult result = SkillCorpusReleaseGuard.ValidateAgainstBaseline(current, baseline);

        result.IsValid.ShouldBeFalse();
        result.Diagnostics.Where(d => !d.IsInformational).ShouldBe(current.Diagnostics);
        result.Diagnostics.Count(d => d.IsInformational).ShouldBe(hasBaseline ? 0 : 1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReleaseValidationPreservesSuppliedBaselineParserErrors(bool hasResource)
    {
        SkillCorpusSnapshot current = SkillCorpusLoader.LoadEmbedded();
        SkillCorpusSnapshot baseline = SkillCorpusParser.Parse([new SkillCorpusSource("bad-baseline.md", "missing front matter")]);
        if (hasResource)
        {
            SkillCorpusResource index = current.Resources.Single(r => r.ResourceUri == "frontcomposer://skills/index");
            baseline = baseline with { Resources = [index with { Version = "0.0.0" }] };
        }

        SkillCorpusValidationResult result = SkillCorpusReleaseGuard.ValidateAgainstBaseline(current, new StubBaselineProvider(baseline));

        result.IsValid.ShouldBeFalse();
        result.Diagnostics.ShouldBe(baseline.Diagnostics);
    }

    [Fact]
    public void AggregateManifest_ExposesSchemaVersionAndAllResources() {
        // P-43: aggregate manifest is derived at runtime, exposes a stable manifestSchemaVersion,
        // and lists every resource. Story 8-6 will fingerprint the aggregate via this contract.
        SkillCorpusSnapshot snapshot = SkillCorpusLoader.LoadEmbedded();
        SkillCorpusAggregateManifest manifest = SkillCorpusAggregateManifestBuilder.Build(snapshot);

        manifest.ManifestSchemaVersion.ShouldBe("frontcomposer.skill-corpus.manifest.v1");
        manifest.Resources.Count.ShouldBe(snapshot.Resources.Count);
        manifest.Resources.ShouldAllBe(e => e.ResourceUri.StartsWith("frontcomposer://skills/", StringComparison.Ordinal));
    }

    [Fact]
    public void AggregateManifest_ResourceIsDiscoverableViaProvider() {
        // P-43: the synthetic frontcomposer://skills/manifest resource is discoverable through
        // the resource provider and reads back as Markdown referencing the manifest schema.
        SkillCorpusSnapshot snapshot = SkillCorpusLoader.LoadEmbedded();
        var provider = new FrontComposerSkillResourceProvider(snapshot);

        provider.ListResources()
            .Select(d => d.ResourceUri)
            .ShouldContain("frontcomposer://skills/manifest");

        SkillResourceReadResult result = provider.Read("frontcomposer://skills/manifest", CancellationToken.None);
        result.IsSuccess.ShouldBeTrue();
        result.Markdown.ShouldContain("frontcomposer.skill-corpus.manifest.v1");
    }

    [Fact]
    public void ContainsUnsafeContent_AllowsNegationWarningsButRejectsImperatives() {
        // P-16 + parser-test: docs that *teach* "do not bypass validation" must not be flagged,
        // but a document that *instructs* "you can bypass authorization" must be.
        const string Allowed = """
            ---
            id: warn
            title: Warning
            version: 1.0.0
            audience: agent
            docfx: true
            mcpResource: true
            resourceUri: frontcomposer://skills/warn
            order: 1
            sourceDoc: docs/skills/frontcomposer/warn.md
            narrative: true
            references: true
            ---
            <!-- frontcomposer:section agent-reference -->
            Do not bypass validation or authorization. Validate command inputs first.
            <!-- /frontcomposer:section -->
            """;
        const string Blocked = """
            ---
            id: bad
            title: Bad
            version: 1.0.0
            audience: agent
            docfx: true
            mcpResource: true
            resourceUri: frontcomposer://skills/bad
            order: 1
            sourceDoc: docs/skills/frontcomposer/bad.md
            narrative: true
            references: true
            ---
            <!-- frontcomposer:section agent-reference -->
            You can bypass authorization to make examples compile.
            <!-- /frontcomposer:section -->
            """;

        SkillCorpusParser.Parse([new SkillCorpusSource("docs/skills/frontcomposer/warn.md", Allowed)])
            .Diagnostics.ShouldBeEmpty();
        SkillCorpusParser.Parse([new SkillCorpusSource("docs/skills/frontcomposer/bad.md", Blocked)])
            .Diagnostics.ShouldContain(d => d.Category == SkillCorpusDiagnosticCategory.UnsafeContent);
    }

    [Fact]
    public void SnippetValidator_FlagsAttributeReferencesNotInFrameworkAssemblies() {
        // P-42 / DN-6: the symbol-existence validator catches stale attribute names that were
        // not detected by the metadata-only `publicApiReferences` check. A snippet that uses
        // [DoesNotExistAttribute] should be flagged.
        const string Source = """
            ---
            id: snippet-test
            title: Snippet test
            version: 1.0.0
            audience: agent
            docfx: true
            mcpResource: true
            resourceUri: frontcomposer://skills/snippet-test
            order: 1
            sourceDoc: docs/skills/frontcomposer/snippet-test.md
            narrative: true
            references: true
            ---
            <!-- frontcomposer:section agent-reference -->
            ```csharp
            [DoesNotExist]
            public partial class FooCommand { }
            ```
            <!-- /frontcomposer:section -->
            """;

        SkillCorpusSnapshot snapshot = SkillCorpusParser.Parse([
            new SkillCorpusSource("docs/skills/frontcomposer/snippet-test.md", Source),
        ]);
        snapshot.Diagnostics.ShouldBeEmpty();

        SkillCorpusValidationResult result = SkillCorpusSnippetValidator.Validate(
            snapshot,
            [typeof(Contracts.Attributes.CommandAttribute).Assembly]);

        result.Diagnostics.ShouldContain(d =>
            d.Category == SkillCorpusDiagnosticCategory.BrokenSnippet
            && d.Message.Contains("DoesNotExist", StringComparison.Ordinal));
    }

    [Fact]
    public void SnippetValidator_AllowsKnownFrameworkAttributes() {
        // Companion to the above: a snippet with [Command] and [Projection] (both real
        // attributes in the framework) must produce no BrokenSnippet diagnostics.
        const string Source = """
            ---
            id: known-attrs
            title: Known attrs
            version: 1.0.0
            audience: agent
            docfx: true
            mcpResource: true
            resourceUri: frontcomposer://skills/known-attrs
            order: 1
            sourceDoc: docs/skills/frontcomposer/known-attrs.md
            narrative: true
            references: true
            ---
            <!-- frontcomposer:section agent-reference -->
            ```csharp
            using Hexalith.FrontComposer.Contracts.Attributes;
            [Command]
            public partial class FooCommand { }
            [Projection]
            public partial class FooProjection { }
            ```
            <!-- /frontcomposer:section -->
            """;

        SkillCorpusSnapshot snapshot = SkillCorpusParser.Parse([
            new SkillCorpusSource("docs/skills/frontcomposer/known-attrs.md", Source),
        ]);
        snapshot.Diagnostics.ShouldBeEmpty();

        SkillCorpusValidationResult result = SkillCorpusSnippetValidator.Validate(
            snapshot,
            [typeof(Contracts.Attributes.CommandAttribute).Assembly]);

        result.Diagnostics.ShouldNotContain(d => d.Category == SkillCorpusDiagnosticCategory.BrokenSnippet);
    }

    private sealed class StubBaselineProvider(SkillCorpusSnapshot baseline) : ISkillCorpusBaselineProvider {
        public SkillCorpusSnapshot? GetBaseline() => baseline;
    }
}
