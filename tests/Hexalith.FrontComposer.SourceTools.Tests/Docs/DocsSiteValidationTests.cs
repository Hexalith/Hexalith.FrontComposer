using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using Shouldly;

namespace Hexalith.FrontComposer.SourceTools.Tests.Docs;

/// <summary>
/// Story 9-5 documentation governance tests. The PowerShell validator is the runtime gate;
/// these tests keep the checked-in docs contract visible in the normal .NET test suite.
/// </summary>
[Trait("Category", "Governance")]
public sealed partial class DocsSiteValidationTests {
    private static readonly string[] RequiredFields =
        ["title", "description", "genre", "audience", "ownerStory", "status", "reviewed"];

    private static readonly string[] PublicationInputs =
    [
        "eng/validate-docs.ps1", "global.json", ".gitmodules", "eng/docfx/packages.lock.json", "docs",
        "src/Hexalith.FrontComposer.Cli/MigrationCatalog.cs",
        "src/Hexalith.FrontComposer.Shell/Components",
        "src/Hexalith.FrontComposer.Shell/State/ProjectionConnection/ProjectionConnectionStatus.cs",
        "src/Hexalith.FrontComposer.Contracts", "src/Hexalith.FrontComposer.Contracts.UI/Rendering",
        "_bmad-output/project-docs/component-inventory.md",
        "_bmad-output/contracts/fc-doc-component-documentation-2026-06-03.md",
    ];

    private static readonly ConcurrentBag<DocsPwshWorker> _pwshWorkers = [];

    private static readonly Lazy<Task<string>> _emptyGitTemplateRoot = new(
        CreateEmptyGitTemplateAsync,
        LazyThreadSafetyMode.ExecutionAndPublication);

    private static readonly Lazy<Task<string>> _publicationTemplateRoot = new(
        CreatePublicationTemplateAsync,
        LazyThreadSafetyMode.ExecutionAndPublication);

    static DocsSiteValidationTests()
    {
        AppDomain.CurrentDomain.ProcessExit += static (_, _) => CleanupSharedTestResources();
    }

    [Fact]
    public void ToolManifestPinsDocfxVersion() {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(ProjectRoot(), ".config", "source-tools.json")));
        string version = manifest.RootElement
            .GetProperty("tools")
            .GetProperty("docfx")
            .GetProperty("version")
            .GetString()!;

        version.ShouldBe("2.82.0");
        using var packages = JsonDocument.Parse(File.ReadAllText(Path.Combine(ProjectRoot(), "eng", "docfx", "packages.lock.json")));
        JsonElement locked = packages.RootElement.GetProperty("dependencies").GetProperty("net11.0");
        locked.GetProperty("Docfx.App").GetProperty("resolved").GetString().ShouldBe(version);
        locked.GetProperty("Docfx.Dotnet").GetProperty("resolved").GetString().ShouldBe(version);
        locked.GetProperty("YamlDotNet").GetProperty("resolved").GetString().ShouldBe("18.1.2");
    }

    [Fact]
    public void TocKeepsDiataxisTopLevelNavigation() {
        string[] tocLines = File.ReadAllLines(Path.Combine(ProjectRoot(), "docs", "toc.yml"));
        string[] topLevelNames = tocLines
            .Select(line => Regex.Match(line, "^- name:\\s*(.+?)\\s*$"))
            .Where(match => match.Success)
            .Select(match => match.Groups[1].Value)
            .ToArray();

        topLevelNames.ShouldBe(["Tutorials", "How-to", "Reference", "Concepts"]);
    }

    [Fact]
    public void AuthenticationGuideCoversEveryValidatorHelpAnchor() {
        string root = ProjectRoot();
        string docs = Path.Combine(root, "docs");
        string guide = File.ReadAllText(Path.Combine(docs, "how-to", "authentication.md"));
        string validator = File.ReadAllText(Path.Combine(root, "src", "Hexalith.FrontComposer.Shell",
            "Services", "Auth", "FrontComposerAuthenticationOptionsValidator.cs"));
        validator.ShouldContain("https://github.com/Hexalith/Hexalith.FrontComposer/blob/main/docs/how-to/authentication.md");
        File.ReadAllText(Path.Combine(docs, "toc.yml")).ShouldContain("href: how-to/authentication.md");

        MissingAuthenticationHelpAnchors(validator, guide).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("## SAML2 Handler!", "#saml2-handler")]
    [InlineData("## SAML2 Handler (v2) ##", "#saml2-handler-v2")]
    [InlineData("  ### SAML2-ready: Handler?", "#saml2-ready-handler")]
    [InlineData("## [SAML2_Handler](https://example.test/guide) (v2)", "#saml2_handler-v2")]
    public void AuthenticationHeadingSupportsDigitsHyphensAndPunctuation(string guide, string anchor)
    {
        string validator = AuthenticationValidatorFixture($$"""Fail("what", "expected", "got", "{{anchor}}");""");

        MissingAuthenticationHelpAnchors(validator, guide).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("```markdown", "```")]
    [InlineData("<!--", "-->")]
    public void HiddenAuthenticationHeadingCannotMaskMissingAnchor(string startHidden, string endHidden)
    {
        string validator = AuthenticationValidatorFixture("""
            Fail("what", "expected", "got", "#single-provider");
            Fail("what", "expected", "got", @"#saml2-handler");
            Fail("what", "expected", "got", "#after-hidden");
            """);
        string guide = $$"""
            ## Single provider

            {{startHidden}}
            ## SAML2 Handler!
            {{endHidden}}

            ## After hidden
            """;

        MissingAuthenticationHelpAnchors(validator, guide).ShouldBe(["#saml2-handler"]);
    }

    [Theory]
    [InlineData("""Fail("what", "expected", "got", "saml2-handler");""", "Fail")]
    [InlineData("""FailWithId(docsAnchor: "saml2-handler", what: "#not-a-help-argument", expected: "expected", got: "got", id: "id");""", "FailWithId")]
    public void MalformedAuthenticationHelpArgumentIsReported(string invocation, string helper)
    {
        string validator = AuthenticationValidatorFixture($$"""
            Fail("what", "expected", "got", "#single-provider");
            {{invocation}}
            """);

        MissingAuthenticationHelpAnchors(validator, "## Single provider\n\n## SAML2 Handler!")
            .ShouldBe([$"""{helper} docsAnchor must be a non-empty '#' fragment, found "saml2-handler"."""]);
    }

    private static string AuthenticationValidatorFixture(string invocations)
        => $$"""
            class Validator
            {
                void Validate()
                {
                    {{invocations}}
                }

                string Fail(string what, string expected, string got, string docsAnchor)
                    => FailWithId("id", what, expected, got, docsAnchor);

                string FailWithId(string id, string what, string expected, string got, string docsAnchor)
                    => "docs" + docsAnchor;
            }
            """;

    private static string[] MissingAuthenticationHelpAnchors(string validator, string guide)
    {
        SyntaxNode root = CSharpSyntaxTree.ParseText(validator).GetRoot();
        Dictionary<string, int> anchorPositions = root.DescendantNodes().OfType<MethodDeclarationSyntax>()
            .SelectMany(method => method.ParameterList.Parameters
                .Select((parameter, index) => (parameter, index))
                .Where(entry => entry.parameter.Identifier.ValueText == "docsAnchor")
                .Select(entry => (method.Identifier.ValueText, entry.index)))
            .ToDictionary(entry => entry.ValueText, entry => entry.index, StringComparer.Ordinal);

        HashSet<string> headingSlugs = AuthenticationHeadingSlugs(guide);
        List<string> failures = [];
        int literalCount = 0;
        foreach (InvocationExpressionSyntax invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            if (invocation.Expression is not IdentifierNameSyntax target
                || !anchorPositions.TryGetValue(target.Identifier.ValueText, out int index))
            {
                continue;
            }

            SeparatedSyntaxList<ArgumentSyntax> arguments = invocation.ArgumentList.Arguments;
            ArgumentSyntax? argument = arguments.FirstOrDefault(
                argument => argument.NameColon?.Name.Identifier.ValueText == "docsAnchor");
            if (argument is null && index < arguments.Count && arguments[index].NameColon is null)
            {
                argument = arguments[index];
            }

            if (argument?.Expression is IdentifierNameSyntax { Identifier.ValueText: "docsAnchor" }
                && invocation.Ancestors().OfType<MethodDeclarationSyntax>().FirstOrDefault()?.ParameterList.Parameters
                    .Any(parameter => parameter.Identifier.ValueText == "docsAnchor") == true)
            {
                continue; // Existing helper-to-helper forwarding preserves the caller's checked fragment.
            }

            if (argument?.Expression is not LiteralExpressionSyntax literal || !literal.IsKind(SyntaxKind.StringLiteralExpression))
            {
                failures.Add($"{target.Identifier.ValueText} docsAnchor must be a string literal or a forwarded docsAnchor parameter.");
                continue;
            }

            literalCount++;
            string anchor = literal.Token.ValueText;
            if (anchor.Length < 2 || !anchor.StartsWith('#'))
            {
                failures.Add($"{target.Identifier.ValueText} docsAnchor must be a non-empty '#' fragment, found {literal.Token.Text}.");
            }
            else if (!headingSlugs.Contains(anchor[1..]))
            {
                failures.Add(anchor);
            }
        }

        if (literalCount == 0)
        {
            failures.Add("The validator must supply at least one help fragment.");
        }

        return [.. failures.Distinct(StringComparer.Ordinal)];
    }

    private static HashSet<string> AuthenticationHeadingSlugs(string guide)
    {
        HashSet<string> headings = new(StringComparer.Ordinal);
        string? openFence = null;
        bool insideHtmlComment = false;
        using StringReader reader = new(guide);
        while (reader.ReadLine() is { } line)
        {
            if (openFence is null)
            {
                line = StripAuthenticationHtmlComments(line, ref insideHtmlComment);
            }

            Match fence = AuthenticationGuideFence().Match(line);
            if (fence.Success)
            {
                string run = fence.Groups["run"].Value;
                string tail = fence.Groups["tail"].Value;
                if (openFence is null && (run[0] == '~' || !tail.Contains('`')))
                {
                    openFence = run;
                }
                else if (openFence is not null && run.StartsWith(openFence, StringComparison.Ordinal) && string.IsNullOrWhiteSpace(tail))
                {
                    openFence = null;
                }
            }

            if (openFence is not null)
            {
                continue;
            }

            Match heading = AuthenticationGuideHeading().Match(line);
            if (!heading.Success)
            {
                continue;
            }

            string visibleText = AuthenticationHeadingInlineLink().Replace(heading.Groups["text"].Value, "${label}");
            if (visibleText.Contains("](", StringComparison.Ordinal)
                || visibleText.Contains("][", StringComparison.Ordinal)
                || visibleText.Contains("![", StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"Unsupported Markdown link syntax in authentication heading: {line}");
            }

            // This models the guide's basic ATX headings, not the full GitHub renderer.
            string slug = string.Concat(visibleText.Trim().ToLowerInvariant()
                .Where(character => char.IsLetterOrDigit(character) || character is ' ' or '-' or '_')
                .Select(character => character == ' ' ? '-' : character));
            string uniqueSlug = slug;
            for (int suffix = 1; !headings.Add(uniqueSlug); suffix++)
            {
                uniqueSlug = slug + "-" + suffix.ToString(CultureInfo.InvariantCulture);
            }
        }

        return headings;
    }

    private static string StripAuthenticationHtmlComments(string line, ref bool insideComment)
    {
        bool discardLine = insideComment || line.TrimStart().StartsWith("<!--", StringComparison.Ordinal);
        while (true)
        {
            int start = insideComment ? 0 : line.IndexOf("<!--", StringComparison.Ordinal);
            if (start < 0)
            {
                return discardLine ? string.Empty : line;
            }

            int end = line.IndexOf("-->", insideComment ? 0 : start + 4, StringComparison.Ordinal);
            insideComment = end < 0;
            if (insideComment)
            {
                return discardLine ? string.Empty : line[..start];
            }

            line = line.Remove(start, end + 3 - start);
        }
    }

    [GeneratedRegex(@"^ {0,3}(?<run>`{3,}|~{3,})(?<tail>.*)$")]
    private static partial Regex AuthenticationGuideFence();

    [GeneratedRegex(@"^ {0,3}#{1,6}[ \t]+(?<text>.+?)(?:[ \t]+#+)?[ \t]*$")]
    private static partial Regex AuthenticationGuideHeading();

    [GeneratedRegex(@"(?<!!)\[(?<label>[^\[\]]+)\]\([^\s()]+\)")]
    private static partial Regex AuthenticationHeadingInlineLink();

    [Fact]
    public void ContentPagesDeclareRequiredFrontMatterAndStableIdentities() {
        Dictionary<string, string> uids = new(StringComparer.Ordinal);
        Dictionary<string, string> slugs = new(StringComparer.Ordinal);

        foreach (string file in ContentFiles()) {
            Dictionary<string, string> frontMatter = ReadFrontMatter(file);
            string relative = Relative(file);

            foreach (string field in RequiredFields) {
                frontMatter.ContainsKey(field).ShouldBeTrue($"{relative} must declare {field}.");
                frontMatter[field].ShouldNotBeNullOrWhiteSpace($"{relative} must not leave {field} empty.");
            }

            (frontMatter.ContainsKey("uid") || frontMatter.ContainsKey("slug")).ShouldBeTrue($"{relative} needs uid or slug.");

            if (frontMatter.TryGetValue("uid", out string? uid)) {
                string canonical = Canonical(uid);
                uids.TryAdd(canonical, relative).ShouldBeTrue($"{relative} uid collides with {uids.GetValueOrDefault(canonical)}.");
            }

            if (frontMatter.TryGetValue("slug", out string? slug)) {
                string canonical = Canonical(slug);
                slugs.TryAdd(canonical, relative).ShouldBeTrue($"{relative} slug collides with {slugs.GetValueOrDefault(canonical)}.");
            }
        }
    }

    [Fact]
    public void McpReferenceExtractionKeepsReferenceAndStripsNarrative() {
        string page = File.ReadAllText(Path.Combine(ProjectRoot(), "docs", "reference", "mcp", "index.md"));

        string reference = HfcReferenceRegion().Match(page).Groups[1].Value;

        reference.ShouldContain("MCP slices retain bounded tables");
        reference.ShouldNotContain("Human docs keep onboarding");
    }

    [Fact]
    public void DiagnosticRegistryEntriesHavePublishedPagesWithRequiredSections() {
        using var registry = JsonDocument.Parse(File.ReadAllText(Path.Combine(ProjectRoot(), "docs", "diagnostics", "diagnostic-registry.json")));

        foreach (JsonElement diagnostic in registry.RootElement.GetProperty("diagnostics").EnumerateArray()) {
            string lifecycle = diagnostic.GetProperty("lifecycle").GetString()!;
            if (lifecycle is not ("active" or "reserved" or "deprecated")) {
                continue;
            }

            string id = diagnostic.GetProperty("id").GetString()!;
            string docsSlug = diagnostic.GetProperty("docsSlug").GetString()!;
            docsSlug.ShouldBe($"diagnostics/{id}");
            docsSlug.ShouldMatch("^diagnostics/HFC[0-9A-Za-z_-]+$");
            docsSlug.ShouldNotContain("..");

            string pagePath = Path.GetFullPath(Path.Combine(ProjectRoot(), "docs", docsSlug.Replace('/', Path.DirectorySeparatorChar) + ".md"));
            string diagnosticsRoot = Path.GetFullPath(Path.Combine(ProjectRoot(), "docs", "diagnostics")) + Path.DirectorySeparatorChar;
            pagePath.StartsWith(diagnosticsRoot, StringComparison.OrdinalIgnoreCase).ShouldBeTrue($"{id} docsSlug must stay under docs/diagnostics.");
            File.Exists(pagePath).ShouldBeTrue($"{id} must publish {docsSlug}.md.");

            string page = File.ReadAllText(pagePath);
            foreach (string section in new[] { "## Problem", "## Common Causes", "## How To Fix", "## Example", "## Suppression Guidance", "## Migration/Deprecation", "## Related Diagnostics" }) {
                page.ShouldContain(section, customMessage: $"{id} must include {section}.");
            }

            page.ShouldNotContain("The framework detected a condition represented by", customMessage: $"{id} must not keep generated placeholder prose.");
            page.ShouldNotContain("Expected: Follow the FrontComposer diagnostic contract.", customMessage: $"{id} must not keep generated placeholder prose.");
        }
    }

    [Fact]
    public void ProducerFingerprintBaselineCoversRequiredInputs() {
        string root = ProjectRoot();
        string path = Path.Combine(root, "docs", "validation", "producer-fingerprints.json");
        File.Exists(path).ShouldBeTrue("Docs validation must compare producer inputs against a checked-in fingerprint baseline.");

        using var baseline = JsonDocument.Parse(File.ReadAllText(path));
        var producers = baseline.RootElement
            .GetProperty("producers")
            .EnumerateArray()
            .ToLookup(item => item.GetProperty("path").GetString()!, StringComparer.OrdinalIgnoreCase);

        foreach (string required in new[] {
            "docs/skills/frontcomposer/index.md",
            "docs/diagnostics/samples/registry-drift-report.json",
            "docs/migrations/9.1-to-9.2.md",
            "docs/ide-parity-matrix.md",
            "docs/diagnostics/diagnostic-registry.json",
        }) {
            JsonElement producer = producers[required].ShouldHaveSingleItem();
            producer.GetProperty("path").GetString().ShouldBe(required);
            // Match Get-FileHashHex in eng/validate-docs.ps1 on Windows and Unix checkouts.
            string normalized = File.ReadAllText(Path.Combine(root, required))
                .Replace("\r\n", "\n", StringComparison.Ordinal)
                .Replace('\r', '\n');
            string digest = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)));
            digest.Equals(producer.GetProperty("sha256").GetString(), StringComparison.OrdinalIgnoreCase)
                .ShouldBeTrue($"Review changes to {required} and refresh its producer fingerprint if intentional.");
        }
    }

    [Fact]
    public void MigrationIndexPinsExactGuideVersionsAndClassifications()
    {
        string migrations = Path.Combine(ProjectRoot(), "docs", "migrations");
        string index = File.ReadAllText(Path.Combine(migrations, "index.md"));
        string toc = File.ReadAllText(Path.Combine(ProjectRoot(), "docs", "toc.yml"));
        foreach (string guide in Directory.EnumerateFiles(migrations, "*.md").Where(path => Path.GetFileName(path) != "index.md"))
        {
            Dictionary<string, string> front = ReadFrontMatter(guide);
            front["migrationMode"].ShouldBeOneOf("cli-supported", "manual-only");
            string row = $"| {front["fromVersion"]} | {front["toVersion"]} | {front["migrationMode"]} |";
            string[] linkedRows = index.Split('\n').Where(line => line.Contains($"]({Path.GetFileName(guide)})", StringComparison.Ordinal)).ToArray();
            linkedRows.Length.ShouldBe(1, $"{Relative(guide)} needs one classified index link.");
            linkedRows[0].ShouldStartWith(row);
            toc.ShouldContain($"href: migrations/{Path.GetFileName(guide)}");
        }

        ReadFrontMatter(Path.Combine(migrations, "3.1-to-4.0.md"))["fromVersion"].ShouldBe("3.1.1");
    }

    [Fact]
    public void MigrationGuidanceDescribesCliSafeFixAndSyntheticManualBoundary()
    {
        string guide = NormalizeWhitespace(File.ReadAllText(Path.Combine(ProjectRoot(), "docs", "migrations", "9.1-to-9.2.md")));
        ReadFrontMatter(Path.Combine(ProjectRoot(), "docs", "migrations", "9.1-to-9.2.md"))["codeFixAvailable"].ShouldBe("false");
        guide.ShouldContain("CLI-only safe fix");
        guide.ShouldContain("No IDE analyzer/code fix");
        guide.ShouldContain("`HFCM9002` is synthetic/manual-only");
        guide.ShouldContain("Production emission is not approved");
        guide.ShouldContain("--from 9.1.0 --to 9.2.0 --dry-run");

        string howTo = NormalizeWhitespace(File.ReadAllText(Path.Combine(ProjectRoot(), "docs", "how-to", "migration-guides.md")));
        howTo.ShouldContain("Dry-run is the default and writes nothing");
        howTo.ShouldContain("earlier successful writes remain");
        howTo.ShouldContain("applied=false");
        howTo.ShouldContain("file symlinks");
        howTo.ShouldContain("Compile` Link metadata does not authorize");
        foreach (string page in new[] { guide, howTo })
        {
            page.ShouldContain("IdentifierNameSyntax");
            page.ShouldContain("semantic validation");
            page.ShouldContain("nameof");
            page.ShouldContain("same-named non-API identifiers");
            page.ShouldContain("Review the diff");
            page.ShouldContain("../reference/components/customization.md");
            page.ShouldContain("compiled with `DEBUG`");
            page.ShouldContain("`IHostEnvironment` explicitly identifying");
            page.ShouldContain("Register logging and an unkeyed `IHostEnvironment` before calling `AddFrontComposerDevMode()`");
            page.ShouldContain("supports instances, factories, and implementation types");
            page.ShouldContain("`AddSingleton<IHostEnvironment, TEnvironment>()`");
            page.ShouldContain("registering only `IWebAssemblyHostEnvironment` does not satisfy this requirement");
            page.ShouldContain("explicit overload, also keep it registered as `IHostEnvironment` for the diagnostic panel");
            page.ShouldContain("published Release NuGet package does not emit these customization diagnostics or panels");
        }
        howTo.ShouldContain("`applied=false` on emitted reports");
        howTo.ShouldContain("Migration sidecars support arrays of diagnostic objects");
        howTo.ShouldContain("below the selected project directory are ineligible");
        howTo.ShouldContain("linked ancestor directories below the project directory");
        guide.ShouldContain("one manual-only finding per affected sidecar");
        guide.ShouldContain("report retains valid sibling entries");
        guide.ShouldContain("report identifies completed writes and each planned file left unwritten");
        howTo.ShouldContain("Cancellation during planning can return code 4 before a report is emitted");
        howTo.ShouldContain("report lists completed writes and each planned file left unwritten");
        howTo.ShouldContain("unsupported JSON shapes produce an `HFCM0002` warning for the affected sidecar");
        howTo.ShouldContain("Malformed payloads and directory read failures appear as manual-only sentinels");
        howTo.ShouldContain("Other readable diagnostics are still included");
    }

    [Fact]
    public void CliReferencePinsInspectCountsOrderingFilteringAndPathOptIn()
    {
        string reference = NormalizeWhitespace(File.ReadAllText(Path.Combine(ProjectRoot(), "docs", "reference", "cli.md")));
        reference.ShouldContain("frontcomposer.cli.inspect.v1");
        reference.ShouldContain("frontcomposer.cli.migrate.v1");
        reference.ShouldContain("`CommandForm`");
        reference.ShouldContain("`ProjectionRazor`");
        reference.ShouldContain("`Registration`");
        reference.ShouldContain("`TemplateManifest`");
        reference.ShouldContain("`mcpManifestEntries` counts files");
        reference.ShouldContain("share ordinal file ordering by related type, family name, then path");
        reference.ShouldContain("Both severity and type filters run before fail flags");
        reference.ShouldContain("one `HFCM0002` warning per affected sidecar");
        reference.ShouldContain("Malformed entries, unsupported JSON shapes, and per-file read errors");
        reference.ShouldContain("If the generated directory cannot be enumerated, inspection returns exit code 3");
        reference.ShouldContain("Handled CLI failures print messages without stack traces");
        reference.ShouldContain("echoed without escaping or a length budget");
        reference.ShouldContain("Single-line fields escape C0 controls (`U+0000`–`U+001F`) and DEL (`U+007F`)");
        reference.ShouldContain("Diff bodies retain carriage returns, line feeds, and tabs and escape other C0 controls and DEL");
        reference.ShouldContain("C1 controls (`U+0080`–`U+009F`) remain unchanged in the body");
        reference.ShouldContain("Diff header paths escape backslashes, control characters, Unicode line separators, and bidirectional controls");
        reference.ShouldNotContain("terminal-safe");
        reference.ShouldContain("filesystem exception messages may still contain private absolute paths");
        reference.ShouldContain("Migration sidecars accept arrays of diagnostic objects or objects containing a `diagnostics` array");
        reference.ShouldContain("Missing optional string fields other than `relatedType` become empty strings");
        reference.ShouldContain("linked ancestor directories/junctions below the selected project directory");
        reference.ShouldContain("Handled filesystem failures print exception messages with escaped control characters");
        reference.ShouldContain("those messages can include absolute filesystem paths");
        reference.ShouldContain("one manual-only sentinel per sidecar while valid sibling entries are still reported");
        reference.ShouldContain("An inaccessible sidecar directory produces a manual-only sentinel for `obj`");
        reference.ShouldContain("Global MCP/template manifests and diagnostics remain in type-filtered output");
        reference.ShouldContain("Global diagnostics, including the `HFCM0002` warning, report a null `relatedType` in JSON");
        reference.ShouldContain("linked ancestor directories/junctions below the project directory");
        reference.ShouldNotContain("The only executable edge");
        reference.ShouldContain("`applied=false` on emitted reports");
        reference.ShouldContain("Cancellation during planning can return code 4 before a report is emitted");
        reference.ShouldContain("report lists completed writes and a failed entry for each planned file that was left unwritten");
        reference.ShouldContain("`--absolute-paths`");
        reference.ShouldContain("Project and sidecar paths retain their relative or redacted form");
        reference.ShouldContain("64,000-character aggregate budget");
        reference.ShouldContain("do not semantically scrub", Case.Insensitive);
        reference.ShouldNotContain("reports generated-output paths, project metadata, schema fingerprints");

        string readme = NormalizeWhitespace(File.ReadAllText(Path.Combine(ProjectRoot(), "src", "Hexalith.FrontComposer.Cli", "README.md")));
        readme.ShouldNotContain("terminal-safe");
        readme.ShouldNotContain("log-safe");
        readme.ShouldNotContain("bounded/redacted");
        readme.ShouldContain("not semantically scrubbed");
        readme.ShouldContain("one manual-only sentinel");
        readme.ShouldContain("Valid entries in the same sidecar are still reported");
    }

    [Fact]
    public void Hfc1016DocumentationPinsUniformSetterAndFailClosedSuppressionContract() {
        string root = ProjectRoot();
        string page = File.ReadAllText(Path.Combine(root, "docs", "diagnostics", "HFC1016.md"));
        string registry = File.ReadAllText(Path.Combine(root, "docs", "diagnostics", "diagnostic-registry.json"));
        string apiContracts = File.ReadAllText(Path.Combine(root, "_bmad-output", "project-docs", "api-contracts.md"));
        string releases = File.ReadAllText(Path.Combine(root, "src", "Hexalith.FrontComposer.SourceTools", "AnalyzerReleases.Unshipped.md"));

        page.ShouldContain("Suppression cannot restore generation");
        page.ShouldContain("Breaking derivable-setter migration");
        page.ShouldContain("public non-init setter");
        page.ShouldContain("has no public setter");
        page.ShouldContain("is declared with an 'init' accessor");
        page.ShouldContain("has a non-public setter");
        page.ShouldContain("it points to the command declaration and names the inherited property");
        registry.ShouldContain("suppression cannot restore command generation");
        registry.ShouldContain("including derivable properties");
        apiContracts.ShouldContain("including derivable properties");
        apiContracts.ShouldContain("Suppression cannot restore generation");
        apiContracts.ShouldContain("breaking derivable-setter migration");
        releases.ShouldContain("breaking derivable-setter migration");
        releases.ShouldContain("suppression cannot restore generation");
    }

    [Fact]
    public void FluentContingencyPreservesDatedDecisionAndReceiptLifecycle()
    {
        string page = NormalizeWhitespace(File.ReadAllText(Path.Combine(ProjectRoot(), "docs", "fluent-ui-v5-contingency.md")));
        page.ShouldContain("2026-10-21 Product Owner + Architect decision is not approved");
        page.ShouldContain("https://github.com/Hexalith/Hexalith.FrontComposer/blob/6a6f06fd02f2acb72d00eb4971a639b0e366ee1e/_bmad-output/implementation-artifacts/spec-13-9-decide-the-exact-fluent-ui-v5-posture.md#product-decision-receipt");
        page.ShouldContain("OI-4, FLUENT-APP-1, D-13 and G-4 remain open");
        page.ShouldContain("one green hosted Quality run");
        page.ShouldContain("main commit whose root gitlink selects the exact target identity");
        page.ShouldContain("Chromium, Firefox, WebKit, `accessibility-visual` and Gate 3a bUnit");
        page.ShouldContain("Product Owner + Architect** must make a dated re-decision citing that run");
        page.ShouldContain("Human assistive-technology, zoom and device observations remain separate evidence under **OI-16**");
        page.ShouldContain("Equal package versions across Builds revisions do not transfer evidence between candidates");
        page.ShouldContain("After acceptance");
        page.ShouldContain("Architect addendum");
        page.ShouldContain("minor or major");
        page.ShouldContain("new Product Owner + Architect decision");
        page.ShouldContain("breaking Fluent change requires a FrontComposer major version");
        page.ShouldContain("2026-09-30");
        page.ShouldContain("Fluent canary workflow is **not implemented**");
        page.ShouldContain("Hexalith.Builds repository");
        foreach (string name in new[] { "FluentProviders", "FluentAccordion", "FluentBadge", "FluentTooltip", "FluentStack", "FluentGrid", "FluentLayout", "IThemeService.SetThemeAsync(ThemeSettings)", "ThemeSettings(Color, HueTorsion, Vibrancy, Mode, IsExact)", "ThemeMode", "--colorBrandForeground1", "--colorStatusSuccessForeground1", "--colorStatusWarningForeground1", "--colorStatusDangerForeground1" })
        {
            page.ShouldContain(name);
        }
        page.ShouldContain("**Unsupported:** `--colorStatusInfoForeground1` does not resolve");
        page.ShouldContain("retired the unused `--fc-color-info` alias in **DW-1986** without introducing a replacement color role");
        page.ShouldContain("Legacy v4/FAST tokens");
        page.ShouldNotContain("5.0.0-rc.2");
        page.ShouldNotContain("DefaultValues");
        page.ShouldNotContain("FluentLayoutItem");
        page.ShouldNotContain("204 tests");
    }

    [Fact]
    public void FluentContingencyParticipatesInMetadataAndHowToPublication()
    {
        string page = Path.Combine(ProjectRoot(), "docs", "fluent-ui-v5-contingency.md");
        ContentFiles().ShouldContain(page);
        Dictionary<string, string> front = ReadFrontMatter(page);
        front["genre"].ShouldBe("how-to");
        front["ownerStory"].ShouldBe("15.4");
        front["status"].ShouldBe("authored");
        using var config = JsonDocument.Parse(File.ReadAllText(Path.Combine(ProjectRoot(), "docs", "docfx.json")));
        config.RootElement.GetProperty("build").GetProperty("content").EnumerateArray()
            .SelectMany(entry => entry.GetProperty("files").EnumerateArray())
            .Count(file => file.GetString() == "fluent-ui-v5-contingency.md").ShouldBe(1);
        string toc = File.ReadAllText(Path.Combine(ProjectRoot(), "docs", "toc.yml"));
        Regex.Match(toc, @"(?ms)^- name: How-to\r?\n(.*?)(?=^- name:|\z)").Groups[1].Value
            .ShouldContain("href: fluent-ui-v5-contingency.md");
    }

    [Theory]
    [InlineData("Match", true)]
    [InlineData("MissingComponentsRow", false)]
    [InlineData("MissingIconsRow", false)]
    [InlineData("StaleComponentsRow", false)]
    [InlineData("StaleIconsRow", false)]
    [InlineData("DuplicateComponentsRow", false)]
    [InlineData("DuplicateIconsRow", false)]
    [InlineData("MissingComponentsCatalog", false)]
    [InlineData("MissingIconsCatalog", false)]
    [InlineData("DuplicateComponentsCatalog", false)]
    [InlineData("DuplicateIconsCatalog", false)]
    [InlineData("UnresolvedComponentsVersion", false)]
    [InlineData("UnresolvedIconsVersion", false)]
    [InlineData("UnresolvedDocumentVersion", false)]
    [InlineData("FloatingVersion", false)]
    [InlineData("ConditionalVersion", false)]
    [InlineData("MalformedXml", false)]
    [InlineData("MissingGitlink", false)]
    [InlineData("MissingObject", false)]
    [InlineData("MissingBuildsRepository", false)]
    [InlineData("MissingPage", false)]
    [InlineData("EmptyPage", false)]
    [InlineData("FencedTable", false)]
    [InlineData("SplitTables", false)]
    [InlineData("AdvancedCheckout", true)]
    [InlineData("DirtyCheckout", true)]
    public async Task FluentCatalogParityUsesRootHeadSelectedObjectsAsync(string scenario, bool passes)
    {
        await AssertFluentCatalogParityAsync(scenario, passes);
    }

    [Theory]
    [InlineData("AmbiguousItemUpdate", false)]
    [InlineData("UnrelatedLiteralEntries", true)]
    [InlineData("HtmlPreTable", false)]
    [InlineData("UnclosedHtmlPreTable", false)]
    [InlineData("UppercaseHtmlPreTable", false)]
    [InlineData("FencedPreExample", true)]
    public async Task FluentCatalogParityCoversReviewRegressionsAsync(string scenario, bool passes)
    {
        await AssertFluentCatalogParityAsync(scenario, passes);
    }

    /// <summary>
    /// Verifies exclusions cannot supply a Fluent identity while unrelated items remain permitted.
    /// </summary>
    /// <param name="scenario">The catalog fixture to validate.</param>
    /// <param name="passes">Whether the fixture should pass identity validation.</param>
    [Theory]
    [InlineData("ExcludedComponentsCatalog", false)]
    [InlineData("ExcludedIconsCatalog", false)]
    [InlineData("UnresolvedExclude", false)]
    [InlineData("EmptyExclude", false)]
    [InlineData("UnrelatedExclude", false)]
    [InlineData("LowercaseExclude", false)]
    [InlineData("LowercaseCondition", false)]
    [InlineData("UnrelatedExcludedPackage", true)]
    public async Task FluentCatalogParityHandlesExcludedItemsAsync(string scenario, bool passes)
    {
        await AssertFluentCatalogParityAsync(scenario, passes);
    }

    private static async Task AssertFluentCatalogParityAsync(string scenario, bool passes)
    {
        string root = NewFluentFixtureRoot();
        try
        {
            const string components = "Microsoft.FluentUI.AspNetCore.Components";
            const string icons = components + ".Icons";
            string catalog = FluentCatalog("7.8.9", "8.9.0");
            string page = "| Package ID | Selected version |\n| --- | --- |\n" +
                $"| `{components}` | `7.8.9` |\n| `{icons}` | `8.9.0` |\n";
            string componentRow = $"| `{components}` | `7.8.9` |\n";
            string iconsRow = $"| `{icons}` | `8.9.0` |\n";
            switch (scenario)
            {
                case "MissingComponentsRow": page = page.Replace(componentRow, "", StringComparison.Ordinal); break;
                case "MissingIconsRow": page = page.Replace(iconsRow, "", StringComparison.Ordinal); break;
                case "StaleComponentsRow": page = page.Replace("7.8.9", "7.8.8", StringComparison.Ordinal); break;
                case "StaleIconsRow": page = page.Replace("8.9.0", "8.8.9", StringComparison.Ordinal); break;
                case "DuplicateComponentsRow": page += componentRow; break;
                case "DuplicateIconsRow": page += iconsRow; break;
                case "MissingComponentsCatalog": catalog = catalog.Replace($"<PackageVersion Include=\"{components}\" Version=\"7.8.9\" />", "", StringComparison.Ordinal); break;
                case "MissingIconsCatalog": catalog = catalog.Replace($"<PackageVersion Include=\"{icons}\" Version=\"8.9.0\" />", "", StringComparison.Ordinal); break;
                case "DuplicateComponentsCatalog": catalog = catalog.Replace("</ItemGroup>", $"<PackageVersion Include=\"{components}\" Version=\"7.8.9\" /></ItemGroup>", StringComparison.Ordinal); break;
                case "DuplicateIconsCatalog": catalog = catalog.Replace("</ItemGroup>", $"<PackageVersion Include=\"{icons}\" Version=\"8.9.0\" /></ItemGroup>", StringComparison.Ordinal); break;
                case "UnresolvedComponentsVersion":
                    catalog = catalog.Replace("7.8.9", "$(FluentVersion)", StringComparison.Ordinal);
                    page = page.Replace("`7.8.9`", "`$(FluentVersion)`", StringComparison.Ordinal);
                    break;
                case "UnresolvedIconsVersion":
                    catalog = catalog.Replace("8.9.0", "$(FluentVersion)", StringComparison.Ordinal);
                    page = page.Replace("`8.9.0`", "`$(FluentVersion)`", StringComparison.Ordinal);
                    break;
                case "UnresolvedDocumentVersion": page = page.Replace("7.8.9", "$(FluentVersion)", StringComparison.Ordinal); break;
                case "FloatingVersion":
                    catalog = catalog.Replace("7.8.9", "7.*", StringComparison.Ordinal);
                    page = page.Replace("`7.8.9`", "`7.*`", StringComparison.Ordinal);
                    break;
                case "ConditionalVersion": catalog = catalog.Replace("<ItemGroup>", "<ItemGroup Condition=\"'$(TargetFramework)' == 'net10.0'\">", StringComparison.Ordinal); break;
                case "AmbiguousItemUpdate": catalog = catalog.Replace("</ItemGroup>", "<PackageVersion Update=\"@(PackageVersion)\" Version=\"99.0.0\" /></ItemGroup>", StringComparison.Ordinal); break;
                case "UnrelatedLiteralEntries": catalog = catalog.Replace("</ItemGroup>", "<PackageVersion Include=\"Unrelated.Package\" Version=\"$(OtherVersion)\" /><PackageVersion Update=\"Unrelated.Package\" Version=\"99.0.0\" /></ItemGroup>", StringComparison.Ordinal); break;
                case "ExcludedComponentsCatalog": catalog = catalog.Replace($"Include=\"{components}\"", $"Include=\"{components}\" Exclude=\"{components}\"", StringComparison.Ordinal); break;
                case "ExcludedIconsCatalog": catalog = catalog.Replace($"Include=\"{icons}\"", $"Include=\"{icons}\" Exclude=\"{icons}\"", StringComparison.Ordinal); break;
                case "UnresolvedExclude": catalog = catalog.Replace($"Include=\"{components}\"", $"Include=\"{components}\" Exclude=\"$(ExcludedPackages)\"", StringComparison.Ordinal); break;
                case "EmptyExclude": catalog = catalog.Replace($"Include=\"{components}\"", $"Include=\"{components}\" Exclude=\"\"", StringComparison.Ordinal); break;
                case "UnrelatedExclude": catalog = catalog.Replace($"Include=\"{components}\"", $"Include=\"{components}\" Exclude=\"Unrelated.Package\"", StringComparison.Ordinal); break;
                case "LowercaseExclude": catalog = catalog.Replace($"Include=\"{components}\"", $"Include=\"{components}\" exclude=\"{components}\"", StringComparison.Ordinal); break;
                case "LowercaseCondition": catalog = catalog.Replace($"<PackageVersion Include=\"{components}\"", $"<PackageVersion condition=\"'$(Configuration)' == 'Release'\" Include=\"{components}\"", StringComparison.Ordinal); break;
                case "UnrelatedExcludedPackage": catalog = catalog.Replace("</ItemGroup>", "<PackageVersion Include=\"Unrelated.Package\" Exclude=\"Unrelated.Package\" Version=\"99.0.0\" /></ItemGroup>", StringComparison.Ordinal); break;
                case "EmptyPage": page = ""; break;
                case "MalformedXml": catalog = "<Project>"; break;
                case "FencedTable": page = "```markdown\n" + page + "```\n"; break;
                case "HtmlPreTable": page = "<pre>\n" + page + "</pre>\n"; break;
                case "UnclosedHtmlPreTable": page = "<pre>\n" + page; break;
                case "UppercaseHtmlPreTable": page = "<PRE class=\"example\">\n" + page + "</PRE>\n"; break;
                case "FencedPreExample": page = "```html\n<pre>\n```\n\n" + page; break;
                case "SplitTables": page = page.Replace(iconsRow, "\n| Package ID | Selected version |\n| --- | --- |\n" + iconsRow, StringComparison.Ordinal); break;
            }
            _ = Directory.CreateDirectory(Path.Combine(root, "docs"));
            string pagePath = Path.Combine(root, "docs", "fluent-ui-v5-contingency.md");
            if (scenario != "MissingPage") { await File.WriteAllTextAsync(pagePath, page, CancellationToken.None).ConfigureAwait(false); }
            await SeedFluentAuthorityAsync(root, catalog, scenario == "MissingGitlink", scenario == "MissingObject").ConfigureAwait(false);
            string builds = Path.Combine(root, "references", "Hexalith.Builds");
            if (scenario is "AdvancedCheckout" or "DirtyCheckout")
            {
                await File.WriteAllTextAsync(Path.Combine(builds, "Props", "Directory.Packages.props"), FluentCatalog("99.0.0", "99.0.0"), CancellationToken.None).ConfigureAwait(false);
                if (scenario == "AdvancedCheckout") { await CommitFluentFixtureAsync(builds).ConfigureAwait(false); }
            }
            if (scenario == "MissingBuildsRepository") { Directory.Delete(Path.Combine(builds, ".git"), recursive: true); }

            string[] failures = await RunDocsCheckAsync(root, "Assert-FluentContingencyParity").ConfigureAwait(false);

            if (passes) { failures.ShouldBeEmpty(); }
            else { failures.ShouldNotBeEmpty(scenario); }
            string literalFailure = scenario switch
            {
                "UnresolvedComponentsVersion" or "FloatingVersion" or "LowercaseExclude" or "LowercaseCondition" =>
                    "references/Hexalith.Builds/Props/Directory.Packages.props: selected catalog requires an unconditional literal version without Exclude for " + components + ".",
                "UnresolvedIconsVersion" =>
                    "references/Hexalith.Builds/Props/Directory.Packages.props: selected catalog requires an unconditional literal version without Exclude for " + icons + ".",
                _ => "",
            };
            if (literalFailure.Length > 0)
            {
                failures.Length.ShouldBe(1, scenario);
                failures[0].ShouldBe(literalFailure);
            }
            failures.ShouldAllBe(failure => failure.StartsWith("docs/fluent-ui-v5-contingency.md:", StringComparison.Ordinal) || failure.StartsWith("references/Hexalith.Builds", StringComparison.Ordinal));
            failures.ShouldAllBe(failure => failure.Length < 260);
            string.Join('\n', failures).ShouldNotContain(root);
            // Deterministic diagnostics do not contain Git stderr, XML contents or random fixture paths.
            (await RunDocsCheckAsync(root, "Assert-FluentContingencyParity").ConfigureAwait(false)).ShouldBe(failures);
        }
        finally { DeleteFluentFixture(root); }
    }

    [Theory]
    [InlineData("Match")]
    [InlineData("ComponentsDrift")]
    [InlineData("IconsDrift")]
    [InlineData("MissingToc")]
    [InlineData("MissingDocfx")]
    [InlineData("MissingMetadata")]
    public async Task FluentContingencyPublicationCommandChecksIdentityAndWiringAsync(string scenario)
    {
        await AssertFluentPublicationAsync(scenario);
    }

    /// <summary>
    /// Verifies that the documentation command rejects missing runbook metadata.
    /// </summary>
    [Fact]
    public async Task ReleaseIncidentRunbookMetadataIsValidatedByPublicationCommandAsync()
    {
        await AssertFluentPublicationAsync("RunbookMissingMetadata");
    }

    /// <summary>
    /// Verifies that the documentation command checks release incident runbook existence and wiring even when DocFX is skipped.
    /// </summary>
    /// <param name="scenario">The runbook publication wiring to exercise.</param>
    [Theory]
    [InlineData("RunbookMissingPage")]
    [InlineData("RunbookMissingDocfx")]
    [InlineData("RunbookExcludedDocfx")]
    [InlineData("RunbookArrayDocfxSrc")]
    [InlineData("RunbookMissingToc")]
    [InlineData("RunbookWrongTocParent")]
    [InlineData("RunbookNamedSiblingTocParent")]
    [InlineData("RunbookEmptyTocItemName")]
    [InlineData("RunbookMalformedToc")]
    [InlineData("RunbookDuplicateKeyToc")]
    [InlineData("RunbookMissingHowToIndex")]
    [InlineData("RunbookIndexImage")]
    [InlineData("RunbookIndexInlineCode")]
    [InlineData("RunbookIndexFencedCode")]
    [InlineData("RunbookIndexEmptyLabel")]
    [InlineData("RunbookIndexHiddenBlock")]
    [InlineData("RunbookIndexReferenceLink")]
    public async Task ReleaseIncidentRunbookPublicationCommandChecksWiringAsync(string scenario)
    {
        await AssertFluentPublicationAsync(scenario);
    }

    /// <summary>
    /// Builds a small DocFX site and checks that both navigation surfaces lead to a freshly rendered runbook.
    /// </summary>
    /// <param name="scenario">The rendered link case to exercise.</param>
    [Theory]
    [InlineData("none")]
    [InlineData("toc")]
    [InlineData("index")]
    [InlineData("page")]
    [InlineData("dangling-links")]
    [InlineData("stale-toc")]
    [InlineData("stale-index")]
    [InlineData("root-absolute-index")]
    [InlineData("wrong-toc-parent")]
    [InlineData("hidden-index-link")]
    [InlineData("hidden-index-ancestor")]
    [InlineData("template-index-ancestor")]
    [InlineData("noscript-index-ancestor")]
    [InlineData("empty-index-label")]
    [InlineData("missing-html-parser")]
    public async Task RenderedReleaseRunbookRequiresPageAndBothNavigationLinksAsync(string scenario)
    {
        string root = NewFluentFixtureRoot();
        try
        {
            foreach (string input in new[] { "eng/docfx/packages.lock.json", "global.json" })
            {
                CopyFluentPublicationInput(Path.Combine(ProjectRoot(), input), Path.Combine(root, input));
            }
            string docs = Path.Combine(root, "docs");
            string howTo = Directory.CreateDirectory(Path.Combine(docs, "how-to")).FullName;
            File.WriteAllText(Path.Combine(docs, "docfx.json"), """
                { "build": { "content": [{ "files": ["*.md", "how-to/*.md", "toc.yml"] }], "dest": "_site", "template": ["default", "modern"] } }
                """);
            string toc = "- name: How-to\n  href: how-to/index.md\n";
            string index = "# How-to\n";
            if (scenario == "dangling-links")
            {
                toc += "  items:\n  - name: Runbook\n    href: release-incident-response.html\n";
                index += "[Runbook](../release-incident-response.html)";
            }
            else if (scenario != "page")
            {
                File.WriteAllText(Path.Combine(docs, "release-incident-response.md"), "# Release incident response");
                const string runbookItem = "  - name: Runbook\n    href: release-incident-response.md\n";
                toc += scenario switch
                {
                    "toc" => "",
                    "wrong-toc-parent" => "- items:\n" + runbookItem,
                    _ => "  items:\n" + runbookItem,
                };
                index += scenario switch
                {
                    "index" => "",
                    "root-absolute-index" => "[Runbook](/release-incident-response.html)",
                    "hidden-index-link" => """<a hidden href="../release-incident-response.html">Runbook</a>""",
                    "hidden-index-ancestor" => """<div hidden><a href="../release-incident-response.html">Runbook</a></div>""",
                    "template-index-ancestor" => """<template><a href="../release-incident-response.html">Runbook</a></template>""",
                    "noscript-index-ancestor" => """<noscript><a href="../release-incident-response.html">Runbook</a></noscript>""",
                    "empty-index-label" => """<a href="../release-incident-response.html">   </a>""",
                    _ => "[Runbook](../release-incident-response.md)",
                };
            }
            if (scenario != "stale-toc") { File.WriteAllText(Path.Combine(docs, "toc.yml"), toc); }
            if (scenario != "stale-index") { File.WriteAllText(Path.Combine(howTo, "index.md"), index); }
            string site = Directory.CreateDirectory(Path.Combine(docs, "_site")).FullName;
            string siteHowTo = Directory.CreateDirectory(Path.Combine(site, "how-to")).FullName;
            File.WriteAllText(Path.Combine(site, "release-incident-response.html"), "stale output");
            File.WriteAllText(Path.Combine(site, "toc.html"), "<a href=\"release-incident-response.html\">stale</a>");
            File.WriteAllText(Path.Combine(site, "toc.json"), """{"items":[{"name":"How-to","items":[{"name":"Runbook","href":"release-incident-response.html"}]}]}""");
            File.WriteAllText(Path.Combine(siteHowTo, "index.html"), "<a href=\"../release-incident-response.html\">stale</a>");

            IReadOnlyDictionary<string, string>? environment = null;
            if (scenario == "missing-html-parser")
            {
                _ = Directory.CreateDirectory(Path.Combine(root, "empty-private-package-cache"));
                environment = new Dictionary<string, string> { ["NUGET_PACKAGES"] = "empty-private-package-cache" };
            }

            string[] failures = await RunDocsCheckAsync(root, "Build-DocsSite", environment);
            string[] expected = scenario switch
            {
                "toc" or "wrong-toc-parent" => [
                    "docs/_site/toc.json is missing a link to release-incident-response.html.",
                    "docs/_site/toc.html is missing a link to release-incident-response.html."
                ],
                "index" or "root-absolute-index" or "hidden-index-link" or "hidden-index-ancestor" or "template-index-ancestor" or "noscript-index-ancestor" or "empty-index-label" => ["docs/_site/how-to/index.html is missing a link to release-incident-response.html."],
                "stale-toc" => [
                    "docs/_site/toc.json was not generated.",
                    "docs/_site/toc.html was not generated."
                ],
                "stale-index" => ["docs/_site/how-to/index.html was not generated."],
                "dangling-links" => ["docs/_site/release-incident-response.html was not generated."],
                "missing-html-parser" => ["Pinned DocFX HTML parser is unavailable; run dotnet restore Hexalith.FrontComposer.slnx."],
                "page" => [
                    "docs/_site/release-incident-response.html was not generated.",
                    "docs/_site/toc.json is missing a link to release-incident-response.html.",
                    "docs/_site/toc.html is missing a link to release-incident-response.html.",
                    "docs/_site/how-to/index.html is missing a link to release-incident-response.html."
                ],
                _ => [],
            };
            failures.ShouldBe(expected);
            foreach (string failure in failures)
            {
                failure.ShouldNotContain(root);
                failure.ShouldNotContain("empty-private-package-cache");
            }
        }
        finally { DeleteFluentFixture(root); }
    }

    /// <summary>Rejects stale runbook output through the validator's full DocFX entry point.</summary>
    [Fact]
    public async Task RenderedRunbookInWrongDestinationFailsFullValidationAsync()
    {
        await AssertFluentPublicationAsync("RunbookWrongDestination");
    }

    [Theory]
    [InlineData("RecursiveMarkdownExclusion")]
    [InlineData("ExactDocfxExclusion")]
    [InlineData("EmptyDocfxCache")]
    [InlineData("UnrelatedDocfxExclusion")]
    [InlineData("TocDescriptionScalar")]
    [InlineData("TocItemNameScalar")]
    public async Task FluentContingencyPublicationCoversReviewRegressionsAsync(string scenario)
    {
        await AssertFluentPublicationAsync(scenario);
    }

    [Fact]
    public async Task FluentProcessClosesInputAndPreservesOutputAndExitStatusAsync()
    {
        string root = NewFluentFixtureRoot();
        try
        {
            (int exitCode, string output, string error) = await RunFluentProcessAsync(root, "pwsh", "-NoProfile", "-Command",
                "if ([Console]::In.ReadToEnd().Length -ne 0) { exit 99 }; [Console]::Out.Write('stdout-after-eof'); [Console]::Error.Write('stderr-after-eof'); exit 7");

            exitCode.ShouldBe(7);
            output.ShouldBe("stdout-after-eof");
            error.ShouldBe("stderr-after-eof");
        }
        finally { DeleteFluentFixture(root); }
    }

    [Fact]
    public async Task FluentProcessTimeoutTerminatesAndReapsChildAsync()
    {
        string root = NewFluentFixtureRoot();
        try
        {
            string pidFile = Path.Combine(root, "child.pid");
            bool windows = OperatingSystem.IsWindows();
            string executable = windows ? "pwsh" : "sh";
            string runner = Path.Combine(root, windows ? "wait.ps1" : "wait.sh");
            // Use a lightweight Unix child so cold PowerShell startup does not consume the deadline.
            string script = windows
                ? "[IO.File]::WriteAllText($args[0], [string]$PID); Start-Sleep -Seconds 120"
                : """printf '%s' "$$" > "$1"; exec sleep 120""";
            await File.WriteAllTextAsync(runner, script, CancellationToken.None);
            string[] arguments = windows ? ["-NoProfile", "-File", runner, pidFile] : [runner, pidFile];

            int timeoutSeconds = windows ? 10 : 2;
            TimeoutException exception = await Should.ThrowAsync<TimeoutException>(() => RunFluentProcessWithTimeoutAsync(
                root, executable, null, TimeSpan.FromSeconds(timeoutSeconds), arguments));

            exception.Message.ShouldBe($"{executable} did not exit within {timeoutSeconds} seconds.");
            File.Exists(pidFile).ShouldBeTrue("the child must have started before the deadline");
            int childId = int.Parse(await File.ReadAllTextAsync(pidFile, CancellationToken.None), System.Globalization.CultureInfo.InvariantCulture);
            try
            {
                using Process child = Process.GetProcessById(childId);
                child.HasExited.ShouldBeTrue("the timeout must reap the child before returning");
            }
            catch (ArgumentException) { /* A reaped process no longer has a process-table entry. */ }
        }
        finally { DeleteFluentFixture(root); }
    }

    private static async Task AssertFluentPublicationAsync(string scenario)
    {
        string root = NewFluentFixtureRoot();
        try
        {
            string templateRoot = await _publicationTemplateRoot.Value.ConfigureAwait(false);
            CopyDirectoryRecursive(templateRoot, root);
            string page = Path.Combine(root, "docs", "fluent-ui-v5-contingency.md");
            if (scenario is "ComponentsDrift" or "IconsDrift")
            {
                string package = "Microsoft.FluentUI.AspNetCore.Components" + (scenario == "IconsDrift" ? ".Icons" : "");
                string text = File.ReadAllText(page);
                string drifted = Regex.Replace(text, @"(?m)^(\| `" + Regex.Escape(package) + @"` \| )`[^`]+`", "$1`99.0.0`");
                drifted.ShouldNotBe(text);
                File.WriteAllText(page, drifted);
            }
            if (scenario == "MissingToc")
            {
                string toc = Path.Combine(root, "docs", "toc.yml");
                File.WriteAllText(toc, File.ReadAllText(toc).Replace("    href: fluent-ui-v5-contingency.md", "    # href: fluent-ui-v5-contingency.md", StringComparison.Ordinal));
            }
            if (scenario is "TocDescriptionScalar" or "TocItemNameScalar")
            {
                string toc = Path.Combine(root, "docs", "toc.yml");
                string text = File.ReadAllText(toc).Replace("\r\n", "\n", StringComparison.Ordinal);
                if (scenario == "TocDescriptionScalar")
                {
                    text = text.Replace("  - name: Fluent UI v5 contingency\n    href: fluent-ui-v5-contingency.md\n", "", StringComparison.Ordinal)
                        .Replace("  href: how-to/index.md\n", "  href: how-to/index.md\n  description: |\n    href: fluent-ui-v5-contingency.md\n", StringComparison.Ordinal);
                }
                else
                {
                    text = text.Replace("  - name: Fluent UI v5 contingency", "  - name: |", StringComparison.Ordinal);
                }
                File.WriteAllText(toc, text);
            }
            if (scenario is "RecursiveMarkdownExclusion" or "UnrelatedDocfxExclusion" or "ExactDocfxExclusion" or "EmptyDocfxCache" or "RunbookExcludedDocfx")
            {
                string config = Path.Combine(root, "docs", "docfx.json");
                System.Text.Json.Nodes.JsonNode json = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(config))!;
                json["build"]!["content"]![0]!["exclude"] = JsonSerializer.SerializeToNode(new[]
                {
                    scenario switch
                    {
                        "RecursiveMarkdownExclusion" => "**/*.md",
                        "ExactDocfxExclusion" => "fluent-ui-v5-contingency.md",
                        "RunbookExcludedDocfx" => "release-incident-response.md",
                        _ => "reference/**/*.md",
                    },
                });
                File.WriteAllText(config, json.ToJsonString());
            }
            if (scenario == "MissingDocfx")
            {
                string config = Path.Combine(root, "docs", "docfx.json");
                File.WriteAllText(config, File.ReadAllText(config).Replace("\"fluent-ui-v5-contingency.md\",", "", StringComparison.Ordinal));
            }
            if (scenario == "MissingMetadata")
            {
                File.WriteAllText(page, Regex.Replace(File.ReadAllText(page), @"(?m)^reviewed:[^\n]*\n", ""));
            }
            if (scenario == "RunbookMissingMetadata")
            {
                string runbook = Path.Combine(root, "docs", "release-incident-response.md");
                File.WriteAllText(runbook, Regex.Replace(File.ReadAllText(runbook), @"(?m)^reviewed:[^\n]*\n", ""));
            }
            if (scenario == "RunbookMissingPage")
            {
                File.Delete(Path.Combine(root, "docs", "release-incident-response.md"));
            }
            if (scenario == "RunbookMissingDocfx")
            {
                string config = Path.Combine(root, "docs", "docfx.json");
                File.WriteAllText(config, File.ReadAllText(config).Replace("\"release-incident-response.md\",", "", StringComparison.Ordinal));
            }
            if (scenario == "RunbookArrayDocfxSrc")
            {
                string config = Path.Combine(root, "docs", "docfx.json");
                System.Text.Json.Nodes.JsonNode json = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(config))!;
                json["build"]!["content"]![0]!["src"] = System.Text.Json.Nodes.JsonNode.Parse("""[".", "other"]""");
                File.WriteAllText(config, json.ToJsonString());
            }
            if (scenario == "RunbookMissingToc")
            {
                string toc = Path.Combine(root, "docs", "toc.yml");
                File.WriteAllText(toc, File.ReadAllText(toc).Replace("    href: release-incident-response.md", "    # href: release-incident-response.md", StringComparison.Ordinal));
            }
            if (scenario is "RunbookWrongTocParent" or "RunbookNamedSiblingTocParent" or "RunbookEmptyTocItemName" or "RunbookMalformedToc" or "RunbookDuplicateKeyToc")
            {
                string toc = Path.Combine(root, "docs", "toc.yml");
                string text = File.ReadAllText(toc).Replace("\r\n", "\n", StringComparison.Ordinal);
                const string runbookItem = "  - name: Release incident response\n    href: release-incident-response.md\n";
                text.ShouldContain(runbookItem);
                text = scenario switch
                {
                    "RunbookWrongTocParent" => text.Replace(runbookItem, "", StringComparison.Ordinal)
                        .Replace("- name: Reference\n", "- items:\n" + runbookItem + "- name: Reference\n", StringComparison.Ordinal),
                    "RunbookNamedSiblingTocParent" => text.Replace(runbookItem, "", StringComparison.Ordinal)
                        .Replace("  - name: Diagnostics\n", runbookItem + "  - name: Diagnostics\n", StringComparison.Ordinal),
                    "RunbookEmptyTocItemName" => text.Replace("  - name: Release incident response\n", "  - name: \"\"\n", StringComparison.Ordinal),
                    "RunbookMalformedToc" => text.Replace("    href: release-incident-response.md\n", "   href: release-incident-response.md\n", StringComparison.Ordinal),
                    _ => text.Replace("    href: release-incident-response.md\n", "    href: release-incident-response.md\n    href: release-incident-response.md\n", StringComparison.Ordinal),
                };
                File.WriteAllText(toc, text);
            }
            if (scenario is "RunbookMissingHowToIndex" or "RunbookIndexImage" or "RunbookIndexInlineCode" or "RunbookIndexFencedCode" or "RunbookIndexEmptyLabel" or "RunbookIndexHiddenBlock" or "RunbookIndexReferenceLink")
            {
                string howToIndex = Path.Combine(root, "docs", "how-to", "index.md");
                const string original = "- [Respond to a release incident](../release-incident-response.md)";
                string replacement = scenario switch
                {
                    "RunbookIndexImage" => "![Runbook](../release-incident-response.md)",
                    "RunbookIndexInlineCode" => "`[Runbook](../release-incident-response.md)`",
                    "RunbookIndexFencedCode" => "\n```markdown\n[Runbook](../release-incident-response.md)\n```",
                    "RunbookIndexEmptyLabel" => "- [   ](../release-incident-response.md)",
                    "RunbookIndexHiddenBlock" => "<div hidden>\n\n- [Runbook](../release-incident-response.md)\n\n</div>",
                    "RunbookIndexReferenceLink" => "- [Runbook][incident]\n\n[incident]: ../release-incident-response.md",
                    _ => "",
                };
                string text = File.ReadAllText(howToIndex);
                text.ShouldContain(original);
                File.WriteAllText(howToIndex, text.Replace(original, replacement, StringComparison.Ordinal));
            }
            bool useDocfx = scenario == "RunbookWrongDestination";
            string alternateSite = "_unexpected-site-" + Guid.NewGuid().ToString("N");
            if (useDocfx)
            {
                Path.Exists(Path.Combine(root, "docs", alternateSite)).ShouldBeFalse();
                PrepareFullDocfxFixture(root, alternateSite);
            }
            IReadOnlyDictionary<string, string>? environment = null;
            if (scenario == "EmptyDocfxCache")
            {
                string cache = Path.Combine(root, "empty-private-package-cache");
                _ = Directory.CreateDirectory(cache);
                environment = new Dictionary<string, string> { ["NUGET_PACKAGES"] = cache };
            }
            (int exitCode, string output, string error) = (!useDocfx && environment is null)
                ? await RunValidateDocsSkipInWorkerAsync(root).ConfigureAwait(false)
                : await RunFluentProcessWithTimeoutAsync(
                    root,
                    "pwsh",
                    environment,
                    TimeSpan.FromSeconds(useDocfx ? 180 : 90),
                    useDocfx
                        ? ["-NoProfile", "-File", "eng/validate-docs.ps1", "-SkipSnippetBuild"]
                        : ["-NoProfile", "-File", "eng/validate-docs.ps1", "-SkipDocFx", "-SkipSnippetBuild"]).ConfigureAwait(false);
            string manifestPath = Path.Combine(root, "artifacts", "docs", "validation-manifest.json");
            File.Exists(manifestPath).ShouldBeTrue(output + error);
            using var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath));
            string[] inputRoots = manifest.RootElement.GetProperty("inputRoots").EnumerateArray().Select(value => value.GetString()!).ToArray();
            inputRoots.ShouldContain("docs/fluent-ui-v5-contingency.md");
            inputRoots.ShouldContain("docs/release-incident-response.md");
            string[] failures = manifest.RootElement.GetProperty("blockingFailures").EnumerateArray().Select(value => value.GetString()!).ToArray();
            if (useDocfx)
            {
                exitCode.ShouldBe(1, output + error);
                failures.ShouldBe([
                    "docs/_site/release-incident-response.html was not generated.",
                    "docs/_site/toc.json was not generated.",
                    "docs/_site/toc.html was not generated.",
                    "docs/_site/how-to/index.html was not generated."
                ]);
                File.Exists(Path.Combine(root, "docs", alternateSite, "release-incident-response.html")).ShouldBeTrue();
                string metadata = Path.Combine(root, "docs", "reference", "api", "FixtureApi.SampleApi.yml");
                File.ReadAllText(metadata).ShouldContain("uid: FixtureApi.SampleApi");
            }
            else if (scenario is "Match" or "UnrelatedDocfxExclusion" or "RunbookIndexReferenceLink")
            {
                exitCode.ShouldBe(0, output + error);
                failures.ShouldBeEmpty();
            }
            else if (scenario is "RecursiveMarkdownExclusion" or "RunbookArrayDocfxSrc")
            {
                exitCode.ShouldNotBe(0, output + error);
                failures.ShouldBe([
                    "docs/docfx.json: must publish the Fluent contingency page at its documentation path.",
                    "docs/docfx.json: must publish the release incident runbook page at its documentation path."
                ]);
                foreach (string failure in failures) { failure.ShouldNotContain(root); }
            }
            else if (scenario == "EmptyDocfxCache")
            {
                exitCode.ShouldNotBe(0, output + error);
                failures.ShouldBe([
                    "Pinned DocFX glob matcher is unavailable; run dotnet restore Hexalith.FrontComposer.slnx before documentation validation (including -SkipDocFx)."
                ]);
                (output + error).ShouldNotContain(root);
                (output + error).ShouldNotContain("empty-private-package-cache");
            }
            else
            {
                exitCode.ShouldNotBe(0, output + error);
                failures.Length.ShouldBe(1);
                string expected = scenario switch
                {
                    "MissingToc" or "TocDescriptionScalar" or "TocItemNameScalar" => "docs/toc.yml: missing Fluent contingency page under How-to.",
                    "MissingDocfx" or "ExactDocfxExclusion" => "docs/docfx.json: must publish the Fluent contingency page at its documentation path.",
                    "MissingMetadata" => "docs/fluent-ui-v5-contingency.md is missing required front matter 'reviewed'.",
                    "RunbookMissingMetadata" => "docs/release-incident-response.md is missing required front matter 'reviewed'.",
                    "RunbookMissingPage" => "docs/release-incident-response.md: missing release incident runbook page.",
                    "RunbookMissingDocfx" or "RunbookExcludedDocfx" => "docs/docfx.json: must publish the release incident runbook page at its documentation path.",
                    "RunbookMissingToc" or "RunbookWrongTocParent" or "RunbookNamedSiblingTocParent" or "RunbookEmptyTocItemName" => "docs/toc.yml: missing release incident runbook page under How-to.",
                    "RunbookMalformedToc" or "RunbookDuplicateKeyToc" => "docs/toc.yml: unable to parse release incident runbook navigation.",
                    "RunbookMissingHowToIndex" or "RunbookIndexImage" or "RunbookIndexInlineCode" or "RunbookIndexFencedCode" or "RunbookIndexEmptyLabel" or "RunbookIndexHiddenBlock" => "docs/how-to/index.md: missing link to ../release-incident-response.md.",
                    _ => "docs/fluent-ui-v5-contingency.md: version for Microsoft.FluentUI.AspNetCore.Components" + (scenario == "IconsDrift" ? ".Icons" : "") + " must match the root HEAD-selected catalog.",
                };
                failures[0].ShouldBe(expected);
                failures[0].ShouldNotContain(root);
                (output + error).ShouldNotContain(root);
            }
        }
        finally { DeleteFluentFixture(root); }
    }

    private static string DocfxHostDirectory()
    {
        string configuration = typeof(DocsSiteValidationTests).Assembly
            .GetCustomAttributes(typeof(System.Reflection.AssemblyConfigurationAttribute), false)
            .Cast<System.Reflection.AssemblyConfigurationAttribute>().Single().Configuration;
        return Path.Combine(ProjectRoot(), "eng", "docfx", "bin", configuration, "net11.0");
    }

    private static void PrepareFullDocfxFixture(string root, string alternateSite)
    {
        CopyFluentPublicationInput(DocfxHostDirectory(), Path.Combine(root, "eng", "docfx", "bin", "Release", "net11.0"));
        // The real validator still builds the solution, resolves project references, and generates API metadata.
        // A two-project fixture exercises those stages without rebuilding FrontComposer in a test.
        _ = Directory.CreateDirectory(Path.Combine(root, "FixtureApi"));
        _ = Directory.CreateDirectory(Path.Combine(root, "FixtureDependency"));
        File.WriteAllText(Path.Combine(root, "Hexalith.FrontComposer.slnx"), """
            <Solution>
              <Project Path="FixtureApi/FixtureApi.csproj" />
              <Project Path="FixtureDependency/FixtureDependency.csproj" />
            </Solution>
            """);
        File.WriteAllText(Path.Combine(root, "FixtureApi", "FixtureApi.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><TargetFramework>net11.0</TargetFramework></PropertyGroup>
              <ItemGroup><ProjectReference Include="../FixtureDependency/FixtureDependency.csproj" /></ItemGroup>
            </Project>
            """);
        File.WriteAllText(Path.Combine(root, "FixtureDependency", "FixtureDependency.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><TargetFramework>net11.0</TargetFramework></PropertyGroup>
            </Project>
            """);
        File.WriteAllText(Path.Combine(root, "FixtureApi", "SampleApi.cs"), """
            namespace FixtureApi;
            public sealed class SampleApi { public FixtureDependency.Result Read() => new(); }
            """);
        File.WriteAllText(Path.Combine(root, "FixtureDependency", "Result.cs"), """
            namespace FixtureDependency;
            public sealed class Result { }
            """);

        string docs = Path.Combine(root, "docs");
        string configPath = Path.Combine(docs, "docfx.json");
        System.Text.Json.Nodes.JsonNode config = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(configPath))!;
        config["metadata"]![0]!["src"]![0]!["files"] = new System.Text.Json.Nodes.JsonArray("FixtureApi/bin/Release/net11.0/FixtureApi.dll");
        config["build"]!["dest"] = alternateSite;
        File.WriteAllText(configPath, config.ToJsonString());
        File.WriteAllText(Path.Combine(docs, "validation", "api-summary-baseline.txt"), "# No FrontComposer API types in this fixture.");

        string site = Path.Combine(docs, "_site");
        Directory.CreateDirectory(Path.Combine(site, "how-to"));
        File.WriteAllText(Path.Combine(site, "release-incident-response.html"), "<h1>Stale runbook</h1>");
        File.WriteAllText(Path.Combine(site, "toc.json"), """{"items":[{"name":"How-to","items":[{"name":"Runbook","href":"release-incident-response.html"}]}]}""");
        File.WriteAllText(Path.Combine(site, "toc.html"), """<div id="toc"><ul><li><a>How-to</a><ul><li><a href="release-incident-response.html">Runbook</a></li></ul></li></ul></div>""");
        File.WriteAllText(Path.Combine(site, "how-to", "index.html"), """<article data-uid="how-to"><a href="../release-incident-response.html">Runbook</a></article>""");
    }

    private static string FluentCatalog(string components, string icons) => $"""
        <Project><ItemGroup>
          <PackageVersion Include="Microsoft.FluentUI.AspNetCore.Components" Version="{components}" />
          <PackageVersion Include="Microsoft.FluentUI.AspNetCore.Components.Icons" Version="{icons}" />
        </ItemGroup></Project>
        """;

    private static string NewFluentFixtureRoot()
    {
        string root = Path.Combine(Path.GetTempPath(), "hfc-fluent-doc-tests", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(root);
        return root;
    }

    private static async Task<string> CreateEmptyGitTemplateAsync()
    {
        string template = NewFluentFixtureRoot();
        _ = await RunFluentGitAsync(template, "init", "--quiet").ConfigureAwait(false);
        return template;
    }

    private static async Task<string> CreatePublicationTemplateAsync()
    {
        string template = NewFluentFixtureRoot();
        foreach (string relative in PublicationInputs)
        {
            CopyFluentPublicationInput(Path.Combine(ProjectRoot(), relative), Path.Combine(template, relative));
        }

        string selection = await RunFluentGitAsync(ProjectRoot(), "ls-tree", "HEAD", "--", "references/Hexalith.Builds").ConfigureAwait(false);
        string selected = selection.Split(' ', '\t')[2];
        string catalog = await RunFluentGitAsync(Path.Combine(ProjectRoot(), "references", "Hexalith.Builds"), "show", selected + ":Props/Directory.Packages.props").ConfigureAwait(false);
        await SeedFluentAuthorityAsync(template, catalog).ConfigureAwait(false);
        return template;
    }

    private static void CopyDirectoryRecursive(string source, string destination)
    {
        _ = Directory.CreateDirectory(destination);
        foreach (string file in Directory.EnumerateFiles(source))
        {
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), overwrite: true);
        }

        foreach (string directory in Directory.EnumerateDirectories(source))
        {
            CopyDirectoryRecursive(directory, Path.Combine(destination, Path.GetFileName(directory)));
        }
    }

    private static void CleanupSharedTestResources()
    {
        while (_pwshWorkers.TryTake(out DocsPwshWorker? worker))
        {
            worker.Dispose();
        }

        TryDeleteCachedTemplate(_emptyGitTemplateRoot);
        TryDeleteCachedTemplate(_publicationTemplateRoot);
    }

    private static void TryDeleteCachedTemplate(Lazy<Task<string>> template)
    {
        if (!template.IsValueCreated || !template.Value.IsCompletedSuccessfully)
        {
            return;
        }

        try
        {
            string path = template.Value.Result;
            if (Directory.Exists(path))
            {
                DeleteFluentFixture(path);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static async Task SeedFluentAuthorityAsync(string root, string catalog, bool missingGitlink = false, bool missingObject = false)
    {
        string emptyGitTemplate = await _emptyGitTemplateRoot.Value.ConfigureAwait(false);
        string builds = Path.Combine(root, "references", "Hexalith.Builds");
        _ = Directory.CreateDirectory(Path.Combine(builds, "Props"));
        CopyDirectoryRecursive(Path.Combine(emptyGitTemplate, ".git"), Path.Combine(builds, ".git"));
        await File.WriteAllTextAsync(Path.Combine(builds, "Props", "Directory.Packages.props"), catalog, CancellationToken.None).ConfigureAwait(false);
        await CommitFluentFixtureAsync(builds).ConfigureAwait(false);
        string selected = await ReadGitHeadAsync(builds).ConfigureAwait(false);
        CopyDirectoryRecursive(Path.Combine(emptyGitTemplate, ".git"), Path.Combine(root, ".git"));
        if (!missingGitlink)
        {
            await RunFluentGitAsync(root, "update-index", "--add", "--cacheinfo", "160000," + (missingObject ? new string('1', 40) : selected) + ",references/Hexalith.Builds").ConfigureAwait(false);
        }
        await RunFluentGitAsync(root, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "-c", "commit.gpgsign=false", "-c", "core.hooksPath=", "commit", "--quiet", "--allow-empty", "-m", "test: seed catalog fixture").ConfigureAwait(false);
    }

    private static async Task<string> ReadGitHeadAsync(string repositoryRoot)
    {
        string gitDir = Path.Combine(repositoryRoot, ".git");
        string headFile = Path.Combine(gitDir, "HEAD");
        if (File.Exists(headFile))
        {
            string headText = (await File.ReadAllTextAsync(headFile, CancellationToken.None).ConfigureAwait(false)).Trim();
            if (headText.StartsWith("ref: ", StringComparison.Ordinal))
            {
                string refPath = Path.Combine(gitDir, headText[5..].Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(refPath))
                {
                    return (await File.ReadAllTextAsync(refPath, CancellationToken.None).ConfigureAwait(false)).Trim();
                }
            }
            else if (headText.Length is 40 or 64)
            {
                return headText;
            }
        }

        return (await RunFluentGitAsync(repositoryRoot, "rev-parse", "HEAD").ConfigureAwait(false)).Trim();
    }

    private static async Task CommitFluentFixtureAsync(string root)
    {
        await RunFluentGitAsync(root, "add", "Props/Directory.Packages.props").ConfigureAwait(false);
        await RunFluentGitAsync(root, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "-c", "commit.gpgsign=false", "-c", "core.hooksPath=", "commit", "--quiet", "-m", "test: seed catalog fixture").ConfigureAwait(false);
    }

    private static async Task<string[]> RunDocsCheckAsync(string root, string check, IReadOnlyDictionary<string, string>? environment = null)
    {
        if (environment is null)
        {
            DocsWorkerResponse response = await InvokePwshWorkerAsync(new DocsWorkerRequest(
                "check",
                root,
                check,
                Path.Combine(DocfxHostDirectory(), "FrontComposer.Docfx.dll"))).ConfigureAwait(false);
            response.ExitCode.ShouldBe(0, response.Error + response.Output);
            return response.Failures ?? [];
        }

        string runner = Path.Combine(root, "docs-check.ps1");
        await File.WriteAllTextAsync(runner, """
            param([string]$Validator, [string]$FixtureRoot, [string]$Check, [string]$DocfxHost)
            $ErrorActionPreference = 'Stop'
            Set-StrictMode -Version Latest
            $tokens = $null; $errors = $null
            $ast = [System.Management.Automation.Language.Parser]::ParseFile($Validator, [ref]$tokens, [ref]$errors)
            if ($errors.Count) { throw 'Publication validator has parse errors.' }
            foreach ($statement in $ast.EndBlock.Statements) {
                if ($statement -is [System.Management.Automation.Language.FunctionDefinitionAst]) {
                    . ([scriptblock]::Create($statement.Extent.Text))
                }
            }
            $failures = [System.Collections.Generic.List[string]]::new()
            if ($Check -eq 'Build-DocsSite') { & $Check $FixtureRoot $failures $DocfxHost }
            else { & $Check $FixtureRoot $failures }
            ConvertTo-Json -InputObject $failures.ToArray() -Compress
            """, CancellationToken.None).ConfigureAwait(false);
        (int exitCode, string output, string error) = await RunFluentProcessWithEnvironmentAsync(root, "pwsh", environment, "-NoProfile", "-File", runner, Path.Combine(ProjectRoot(), "eng", "validate-docs.ps1"), root, check, Path.Combine(DocfxHostDirectory(), "FrontComposer.Docfx.dll")).ConfigureAwait(false);
        exitCode.ShouldBe(0, error + output);
        return JsonSerializer.Deserialize<string[]>(output)!;
    }

    private static async Task<(int ExitCode, string Output, string Error)> RunValidateDocsSkipInWorkerAsync(string root)
    {
        DocsWorkerResponse response = await InvokePwshWorkerAsync(new DocsWorkerRequest(
            "validate-skip",
            root,
            string.Empty,
            string.Empty)).ConfigureAwait(false);
        return (response.ExitCode, response.Output ?? string.Empty, response.Error ?? string.Empty);
    }

    private static async Task<DocsWorkerResponse> InvokePwshWorkerAsync(DocsWorkerRequest request)
    {
        DocsPwshWorker worker = _pwshWorkers.TryTake(out DocsPwshWorker? pooled) && pooled.IsAlive
            ? pooled
            : DocsPwshWorker.Start(ProjectRoot());

        bool healthy = false;
        try
        {
            DocsWorkerResponse response = await worker.SendAsync(request, TimeSpan.FromSeconds(90)).ConfigureAwait(false);
            healthy = worker.IsAlive;
            return response;
        }
        finally
        {
            if (healthy)
            {
                _pwshWorkers.Add(worker);
            }
            else
            {
                worker.Dispose();
            }
        }
    }

    private sealed record DocsWorkerRequest(string Mode, string Root, string Check, string DocfxHost);

    private sealed record DocsWorkerResponse(int ExitCode, string[]? Failures, string? Output, string? Error);

    private sealed class DocsPwshWorker : IDisposable
    {
        private const string WorkerScript = """
            param([string]$Validator)
            $ErrorActionPreference = 'Stop'
            Set-StrictMode -Version Latest
            $tokens = $null; $errors = $null
            $ast = [System.Management.Automation.Language.Parser]::ParseFile($Validator, [ref]$tokens, [ref]$errors)
            if ($errors.Count) { throw 'Publication validator has parse errors.' }
            foreach ($statement in $ast.EndBlock.Statements) {
                if ($statement -is [System.Management.Automation.Language.FunctionDefinitionAst]) {
                    . ([scriptblock]::Create($statement.Extent.Text))
                }
            }
            $origOut = [Console]::Out
            $origErr = [Console]::Error
            while ($null -ne ($line = [Console]::In.ReadLine())) {
                if ([string]::IsNullOrWhiteSpace($line)) { continue }
                $req = $line | ConvertFrom-Json
                $mode = [string]$req.Mode
                $root = [string]$req.Root
                $outWriter = [System.IO.StringWriter]::new()
                $errWriter = [System.IO.StringWriter]::new()
                $failures = [System.Collections.Generic.List[string]]::new()
                $code = 0
                $capturedText = ''
                Push-Location -LiteralPath $root
                try {
                    [Console]::SetOut($outWriter)
                    [Console]::SetError($errWriter)
                    if ($mode -ceq 'check') {
                        $check = [string]$req.Check
                        $docfxHost = [string]$req.DocfxHost
                        if ($check -ceq 'Build-DocsSite') { & $check $root $failures $docfxHost }
                        else { & $check $root $failures }
                    }
                    elseif ($mode -ceq 'validate-skip') {
                        $scriptPath = Join-Path $root 'eng/validate-docs.ps1'
                        $global:LASTEXITCODE = 0
                        $captured = & $scriptPath -SkipDocFx -SkipSnippetBuild 6>&1
                        $lines = [System.Collections.Generic.List[string]]::new()
                        foreach ($item in @($captured)) { if ($null -ne $item) { $lines.Add($item.ToString()) } }
                        $capturedText = $lines -join "`n"
                        if ($null -ne $global:LASTEXITCODE) { $code = [int]$global:LASTEXITCODE }
                    }
                    else {
                        throw "Unknown docs worker mode: $mode"
                    }
                }
                catch {
                    $code = 1
                    $errWriter.WriteLine($_.Exception.Message)
                }
                finally {
                    [Console]::SetOut($origOut)
                    [Console]::SetError($origErr)
                    Pop-Location
                }
                $combinedOut = $outWriter.ToString()
                if (-not [string]::IsNullOrEmpty($capturedText)) {
                    $combinedOut = if ([string]::IsNullOrEmpty($combinedOut)) { $capturedText } else { $combinedOut + "`n" + $capturedText }
                }
                $resp = [ordered]@{
                    ExitCode = $code
                    Failures = @($failures.ToArray())
                    Output = $combinedOut
                    Error = $errWriter.ToString()
                } | ConvertTo-Json -Compress -Depth 5
                $origOut.WriteLine($resp)
                $origOut.Flush()
            }
            """;

        private readonly Process _process;
        private readonly string _scriptPath;

        private DocsPwshWorker(Process process, string scriptPath)
        {
            _process = process;
            _scriptPath = scriptPath;
        }

        public bool IsAlive => !_process.HasExited;

        public static DocsPwshWorker Start(string repoRoot)
        {
            string scriptPath = Path.Combine(Path.GetTempPath(), "hfc-docs-worker-" + Guid.NewGuid().ToString("N") + ".ps1");
            File.WriteAllText(scriptPath, WorkerScript, Encoding.UTF8);

            ProcessStartInfo start = new("pwsh")
            {
                WorkingDirectory = repoRoot,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            start.ArgumentList.Add("-NoProfile");
            start.ArgumentList.Add("-NonInteractive");
            start.ArgumentList.Add("-File");
            start.ArgumentList.Add(scriptPath);
            start.ArgumentList.Add(Path.Combine(repoRoot, "eng", "validate-docs.ps1"));

            Process process = Process.Start(start)
                ?? throw new InvalidOperationException("Failed to start persistent pwsh docs worker.");
            return new DocsPwshWorker(process, scriptPath);
        }

        public async Task<DocsWorkerResponse> SendAsync(DocsWorkerRequest request, TimeSpan deadline)
        {
            string payload = JsonSerializer.Serialize(request);
            await _process.StandardInput.WriteLineAsync(payload.AsMemory(), CancellationToken.None).ConfigureAwait(false);
            await _process.StandardInput.FlushAsync(CancellationToken.None).ConfigureAwait(false);

            using CancellationTokenSource timeout = new(deadline);
            string? responseLine;
            try
            {
                responseLine = await _process.StandardOutput.ReadLineAsync(timeout.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                if (!_process.HasExited)
                {
                    _process.Kill(entireProcessTree: true);
                }

                throw new TimeoutException($"Persistent pwsh docs worker did not respond within {deadline.TotalSeconds} seconds.");
            }

            if (string.IsNullOrEmpty(responseLine))
            {
                string stderr = await _process.StandardError.ReadToEndAsync(CancellationToken.None).ConfigureAwait(false);
                throw new InvalidOperationException("Persistent pwsh docs worker exited unexpectedly: " + stderr);
            }

            return JsonSerializer.Deserialize<DocsWorkerResponse>(responseLine)
                ?? throw new InvalidOperationException("Persistent pwsh docs worker returned null response.");
        }

        public void Dispose()
        {
            try
            {
                if (!_process.HasExited)
                {
                    _process.StandardInput.Close();
                    if (!_process.WaitForExit(3000))
                    {
                        _process.Kill(entireProcessTree: true);
                    }
                }
            }
            catch (InvalidOperationException)
            {
            }
            catch (IOException)
            {
            }
            finally
            {
                _process.Dispose();
                try
                {
                    if (File.Exists(_scriptPath))
                    {
                        File.Delete(_scriptPath);
                    }
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
        }
    }

    private static async Task<string> RunFluentGitAsync(string root, params string[] arguments)
    {
        (int exitCode, string output, string error) = await RunFluentProcessAsync(root, "git", arguments).ConfigureAwait(false);
        exitCode.ShouldBe(0, error + output);
        return output;
    }

    private static Task<(int ExitCode, string Output, string Error)> RunFluentProcessAsync(string root, string fileName, params string[] arguments)
        => RunFluentProcessWithEnvironmentAsync(root, fileName, null, arguments);

    private static Task<(int ExitCode, string Output, string Error)> RunFluentProcessWithEnvironmentAsync(string root, string fileName, IReadOnlyDictionary<string, string>? environment, params string[] arguments)
        => RunFluentProcessWithTimeoutAsync(root, fileName, environment, TimeSpan.FromSeconds(90), arguments);

    private static async Task<(int ExitCode, string Output, string Error)> RunFluentProcessWithTimeoutAsync(string root, string fileName, IReadOnlyDictionary<string, string>? environment, TimeSpan deadline, params string[] arguments)
    {
        ProcessStartInfo start = new(fileName)
        {
            WorkingDirectory = root,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        if (environment is not null)
        {
            foreach (KeyValuePair<string, string> entry in environment) { start.Environment[entry.Key] = entry.Value; }
        }
        foreach (string argument in arguments) { start.ArgumentList.Add(argument); }
        using Process process = Process.Start(start)!;
        process.StandardInput.Close();
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> error = process.StandardError.ReadToEndAsync();
        using CancellationTokenSource timeout = new(deadline);
        try { await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false); }
        catch (OperationCanceledException)
        {
            if (!process.HasExited) { process.Kill(entireProcessTree: true); }
            await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
            await Task.WhenAll(output, error).ConfigureAwait(false);
            throw new TimeoutException(fileName + " did not exit within " + deadline.TotalSeconds + " seconds.");
        }
        return (process.ExitCode, await output.ConfigureAwait(false), await error.ConfigureAwait(false));
    }

    private static void CopyFluentPublicationInput(string source, string destination)
    {
        if (File.Exists(source))
        {
            _ = Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(source, destination);
            return;
        }
        _ = Directory.CreateDirectory(destination);
        foreach (string file in Directory.EnumerateFiles(source)) { File.Copy(file, Path.Combine(destination, Path.GetFileName(file))); }
        foreach (string directory in Directory.EnumerateDirectories(source))
        {
            if (Path.GetFileName(directory) is "bin" or "obj" or "_site") { continue; }
            CopyFluentPublicationInput(directory, Path.Combine(destination, Path.GetFileName(directory)));
        }
    }

    private static void DeleteFluentFixture(string root)
    {
        foreach (string file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)) { File.SetAttributes(file, FileAttributes.Normal); }
        Directory.Delete(root, recursive: true);
    }

    [GeneratedRegex("(?s)<!--\\s*hfc:reference:start\\s*-->(.*?)<!--\\s*hfc:reference:end\\s*-->")]
    private static partial Regex HfcReferenceRegion();

    private static IEnumerable<string> ContentFiles() {
        string docs = Path.Combine(ProjectRoot(), "docs");
        string[] roots = ["tutorials", "how-to", "reference", "concepts", "migrations"];

        yield return Path.Combine(docs, "index.md");
        yield return Path.Combine(docs, "fluent-ui-v5-contingency.md");
        yield return Path.Combine(docs, "release-incident-response.md");
        foreach (string root in roots) {
            foreach (string file in Directory.EnumerateFiles(Path.Combine(docs, root), "*.md", SearchOption.AllDirectories)) {
                yield return file;
            }
        }

        foreach (string file in Directory.EnumerateFiles(Path.Combine(docs, "diagnostics"), "HFC*.md", SearchOption.TopDirectoryOnly)) {
            yield return file;
        }
    }

    private static Dictionary<string, string> ReadFrontMatter(string file) {
        string text = File.ReadAllText(file);
        Match match = Regex.Match(text, "\\A---\\r?\\n(.*?)\\r?\\n---", RegexOptions.Singleline);
        match.Success.ShouldBeTrue($"{Relative(file)} must start with YAML front matter.");

        Dictionary<string, string> values = new(StringComparer.Ordinal);
        foreach (string line in match.Groups[1].Value.Split('\n')) {
            Match pair = Regex.Match(line.TrimEnd('\r'), "^([A-Za-z][A-Za-z0-9_-]*)\\s*:\\s*(.*?)\\s*$");
            if (!pair.Success) {
                continue;
            }

            values[pair.Groups[1].Value] = pair.Groups[2].Value.Trim().Trim('"');
        }

        return values;
    }

    private static string NormalizeWhitespace(string value)
        => Regex.Replace(value, @"\s+", " ").Trim();

    private static string Canonical(string value)
        => Regex.Replace(Uri.UnescapeDataString(value).Normalize().Trim().TrimEnd('/').ToLowerInvariant(), @"[\\/_\-\.\s]+", "");

    private static string Relative(string path)
        => Path.GetRelativePath(ProjectRoot(), path).Replace('\\', '/');

    private static string ProjectRoot() {
        DirectoryInfo directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Hexalith.FrontComposer.slnx"))) {
            directory = directory.Parent!;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Could not locate project root.");
    }
}
