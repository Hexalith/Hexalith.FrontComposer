using System.Text.RegularExpressions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Governance;

/// <summary>
/// Governance guard for the project-wide "every UI page/component uses FrontComposer or Fluent v5 only"
/// rule (architecture.md §4.1). In Fluent UI Blazor v5 the design system only styles its own custom
/// elements (<c>&lt;fluent-button&gt;</c>, <c>&lt;fluent-text-input&gt;</c>, …); a raw <c>&lt;button&gt;</c> /
/// <c>&lt;input&gt;</c> / <c>&lt;select&gt;</c> / <c>&lt;textarea&gt;</c> is never upgraded and falls back to
/// unstyled browser rendering, which also drops the NFR6 accessibility affordances the Fluent components
/// provide. These tests fail the build if a raw interactive HTML control is reintroduced into the framework
/// Shell or the Counter sample web app, mirroring the Tenants.UI guard
/// (<c>Hexalith.Tenants.UI.Tests.DomainUiFluentConformanceTests</c>). Raw <c>&lt;a&gt;</c> navigation links
/// are permitted. Documented carve-outs are allowlisted below and in architecture.md §4.1.
/// <para>
/// A second guard enforces the §4.1 "no theme redefinition" rule: hand-authored styles must express
/// typography/color/spacing through Fluent 2 design tokens (<c>--colorNeutralForeground*</c>,
/// <c>--fontSizeBase*</c>, …) or Fluent component parameters, never legacy Fluent v4 / FAST tokens
/// (<c>--type-ramp-*</c>, <c>--neutral-*</c>, <c>--accent-*</c>, <c>--palette-*</c>, …). Pre-v5 files
/// still referencing legacy tokens are an allowlisted migration backlog that may only shrink.
/// </para>
/// </summary>
[Trait("Category", "Governance")]
public sealed class FluentConformanceTests {
    private const string FluentV5Version = "5.1.0";

    // Matches an opening tag for a raw interactive HTML control. The trailing character class anchors on a
    // real tag boundary (whitespace, self-close, or '>') so attributes like `inputmode=` and Fluent
    // components like <FluentButton> / <FluentTextInput> (capitalised) are not matched. Case-sensitive on
    // purpose — Razor component tags are PascalCase, raw HTML controls are lowercase.
    private static readonly Regex RawInteractiveControl = new(
        "<(button|input|select|textarea)(\\s|/|>)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    // Matches a legacy Fluent v4 / FAST design token (kebab-case CSS custom property). Fluent 2 tokens used
    // by Fluent UI Blazor v5 are camelCase (--colorNeutralForeground1, --fontSizeBase300, …) and the
    // project's own bridge variables are --fc-* / --layout-*, so neither is matched. Case-sensitive on
    // purpose — legacy FAST tokens are always lowercase-kebab.
    private static readonly Regex LegacyFluentToken = new(
        "--(type-ramp|neutral-foreground|neutral-fill|neutral-stroke|neutral-layer|accent-fill|"
        + "accent-foreground|accent-stroke|accent-base|palette-|design-unit|elevation-shadow|corner-radius|"
        + "focus-stroke|stroke-width|disabled-opacity)[a-z0-9-]*",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    // Matches undefined FAST-era error token aliases that no longer track Fluent UI Blazor v5 themes.
    // `--error` is accepted by older FAST components, while `--error-background*` /
    // `--error-foreground*` and bare `error-background*` / `error-foreground*` spellings appeared in
    // pre-v5 component variables. Fluent 2 equivalents use --colorPaletteRed* or
    // --colorStatusDanger* tokens.
    private static readonly Regex LegacyErrorToken = new(
        "(?<![-\\w])--error(?:-(?:background|foreground)[a-z0-9-]*)?(?![-\\w])"
        + "|(?<![-\\w])error-(?:background|foreground)[a-z0-9-]*(?![-\\w])",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    // Matches a background/background-color declaration whose value references the Shell accent bridge
    // variables. Requiring the literal `background`/`background-color` keyword is what leaves the allowed
    // thread uses untouched (color, border, outline, focus rings, box-shadow active-nav bars, links, primary
    // affordances, badges, and selected states never contain that keyword). The negative lookbehind anchors
    // on a real property boundary so the keyword is not matched as the suffix of a longer identifier — e.g. a
    // custom-property *definition* named `--…-background: var(--fc-color-accent)` is left alone: defining an
    // accent-valued variable is allowed; painting the accent onto the `background` property is what is blocked.
    private static readonly Regex AccentSurfaceBackgroundDeclaration = new(
        "(?<![-\\w])background(?:-color)?\\s*:\\s*[^;}]*var\\(\\s*--fc-(?:color-accent|accent-base-color)(?:\\s*,[^)]*)?\\s*\\)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    // Matches a FluentAccordionItem opening tag that sets its title via the removed Fluent v4 `Heading=`
    // attribute instead of the Fluent v5 `Header=` parameter. In v5 FluentAccordionItem has no `Heading`
    // parameter, so `Heading="…"` is silently captured as an unknown splatted HTML attribute and the section
    // title never renders (the blank-accordion-header regression fixed by correct-course 2026-06-24).
    // `[^>]*?` keeps the match inside the FluentAccordionItem tag, so FcPageHeader's own legitimate `Heading`
    // parameter is not matched; `\bHeading\s*=` excludes the valid `HeadingLevel` attribute (the char after
    // "Heading" is 'L', not '=').
    private static readonly Regex V4AccordionHeadingAttribute = new(
        "<FluentAccordionItem\\b[^>]*?\\bHeading\\s*=",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex FluentPackageVersion = new(
        "<PackageVersion\\b[^>]*\\bInclude=\"(?<id>Microsoft\\.FluentUI\\.[^\"]+)\"[^>]*\\bVersion=\"(?<version>[^\"]+)\"",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex FluentIconTag = new(
        "<FluentIcon\\b(?<attributes>[^>]*)>",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.Singleline);

    private static readonly Regex ShellStylesheetPathProperty = new(
        "protected\\s+string\\s+(?<property>[A-Za-z0-9_]+StylesheetPath)\\s*=>\\s*NavigationManager\\s*"
        + "\\.\\s*ToAbsoluteUri\\(\\s*\"_content/Hexalith\\.FrontComposer\\.Shell/css/(?<file>[^\"]+\\.css)\"\\s*\\)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.Singleline);

    private static readonly Regex ShellHeadStylesheetLink = new(
        "<link\\b[^>]*\\bhref=\"@(?<property>[A-Za-z0-9_]+StylesheetPath)\"",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.Singleline);

    private static readonly Regex FluentComponentOpeningTag = new(
        "@\\*(?s:.*?)\\*@|(?<tag><Fluent[A-Za-z0-9_]+(?=\\s|/|>))",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex ComponentAttribute = new(
        "\\G\\s+(?<name>[^\\s=/>]+)(?:\\s*=\\s*(?:(?<quote>[\"'])|[^\\s>]+))?",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex CssClassToken = new(
        "(?:^|(?<=[ \\t\\r\\n\\f]))[A-Za-z_][A-Za-z0-9_-]*(?=$|[ \\t\\r\\n\\f])",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex CssComments = new(
        "/\\*.*?\\*/",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.Singleline);

    private static readonly Regex CssRuleSelectors = new(
        "(?<selectors>[^{}]+)\\{",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.Singleline);

    private static readonly Regex CssClassSelector = new(
        "(?<![-\\w])\\.(?<class>[A-Za-z_][A-Za-z0-9_-]*)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    [Fact]
    public void Shell_components_use_fluent_v5_only_except_documented_carveouts() {
        string root = Path.Combine(RepositoryRoot(), "src", "Hexalith.FrontComposer.Shell");

        // Documented carve-out (architecture.md §4.1): FcHomeCard is framework chrome — a full-card link
        // button (role="link" + custom keyboard activation, scoped .fc-home-card-button CSS) that hosts an
        // <h2> + projection <ul> a FluentButton cannot contain without visual regression. It is fully
        // styled and accessible, so it is not the unstyled-control defect this rule targets.
        string[] carveOuts = ["FcHomeCard.razor"];

        AssertNoRawControls(root, carveOuts);
    }

    [Fact]
    public void CounterWeb_components_use_fluent_v5_only() {
        // The Counter *web app* is a shipped UI surface and must be Fluent-clean. The Counter.Specimens
        // project is deliberately excluded: its raw controls ARE the a11y/visual specimen fixtures.
        string root = Path.Combine(RepositoryRoot(), "samples", "Counter", "Counter.Web");

        AssertNoRawControls(root, carveOuts: []);
    }

    [Fact]
    public void Shell_styles_use_no_legacy_fluent_v4_tokens_except_migration_backlog() {
        string root = Path.Combine(RepositoryRoot(), "src", "Hexalith.FrontComposer.Shell");

        // Migration backlog (architecture.md §4.1): scoped/global styles still referencing Fluent v4 / FAST
        // design tokens instead of Fluent 2 tokens (--colorNeutralForeground*, --fontSizeBase*, …) or Fluent
        // component parameters. The allowlist may only shrink: migrating a file off legacy tokens requires
        // deleting its entry here — the stale-entry assertion in AssertNoLegacyTokens enforces it. The backlog
        // has now been fully burned down (correct-course 2026-06-19): every pre-v5 Shell stylesheet expresses
        // typography/color/spacing through Fluent 2 tokens, and density-coupled spacing uses the project's
        // --fc-spacing-unit (ADR-041) rather than the undefined legacy --design-unit. The list is empty, so the
        // guard now blocks ANY legacy-token usage anywhere in the Shell. Do not add entries: author new styles
        // with Fluent 2 tokens / Fluent component parameters.
        string[] migrationBacklog = [];

        AssertNoLegacyTokens(root, migrationBacklog);
    }

    [Fact]
    public void Shell_wwwroot_css_files_are_linked_through_frontcomposer_shell() {
        string repoRoot = RepositoryRoot();
        string shellRoot = Path.Combine(repoRoot, "src", "Hexalith.FrontComposer.Shell");
        string cssRoot = Path.Combine(shellRoot, "wwwroot", "css");
        string shellMarkupPath = Path.Combine(shellRoot, "Components", "Layout", "FrontComposerShell.razor");
        string shellCodePath = Path.Combine(shellRoot, "Components", "Layout", "FrontComposerShell.razor.cs");

        Directory.Exists(cssRoot).ShouldBeTrue($"Shell CSS root not found: {cssRoot}");
        File.Exists(shellMarkupPath).ShouldBeTrue($"FrontComposerShell markup not found: {shellMarkupPath}");
        File.Exists(shellCodePath).ShouldBeTrue($"FrontComposerShell code-behind not found: {shellCodePath}");

        string[] cssFiles = Directory
            .EnumerateFiles(cssRoot, "*.css", SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileName)
            .OfType<string>()
            .Order(StringComparer.Ordinal)
            .ToArray();
        cssFiles.ShouldNotBeEmpty($"no Shell wwwroot/css files found under {cssRoot}");

        string code = File.ReadAllText(shellCodePath);
        Dictionary<string, string> filesByProperty = ShellStylesheetPathProperty
            .Matches(code)
            .ToDictionary(
                match => match.Groups["property"].Value,
                match => match.Groups["file"].Value,
                StringComparer.Ordinal);

        string markup = File.ReadAllText(shellMarkupPath);
        HashSet<string> linkedProperties = ShellHeadStylesheetLink
            .Matches(markup)
            .Select(match => match.Groups["property"].Value)
            .ToHashSet(StringComparer.Ordinal);

        List<string> missingPathProperties = [];
        List<string> missingHeadLinks = [];
        foreach (string cssFile in cssFiles) {
            string? property = filesByProperty
                .FirstOrDefault(kv => string.Equals(kv.Value, cssFile, StringComparison.Ordinal))
                .Key;

            if (string.IsNullOrEmpty(property)) {
                missingPathProperties.Add(cssFile);
                continue;
            }

            if (!linkedProperties.Contains(property)) {
                missingHeadLinks.Add($"{cssFile} via {property}");
            }
        }

        missingPathProperties.ShouldBeEmpty(
            "Every Shell wwwroot/css/*.css static web asset must have an authoritative "
            + $"FrontComposerShell path property. Missing path properties for: {string.Join("; ", missingPathProperties)}");
        missingHeadLinks.ShouldBeEmpty(
            "Every Shell wwwroot/css/*.css static web asset must be linked from FrontComposerShell "
            + $"HeadContent through its path property. Missing links for: {string.Join("; ", missingHeadLinks)}");
    }

    [Fact]
    public void Shell_scoped_css_does_not_target_classes_only_on_fluent_component_roots() {
        string repoRoot = RepositoryRoot();
        string root = Path.Combine(repoRoot, "src", "Hexalith.FrontComposer.Shell", "Components");
        Directory.Exists(root).ShouldBeTrue($"Scoped-CSS scan root not found: {root}");

        EnumerationOptions options = new() {
            RecurseSubdirectories = true,
            AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Hidden,
            IgnoreInaccessible = true,
        };

        string[] cssFiles = Directory
            .EnumerateFiles(root, "*.razor.css", options)
            .Where(f => !IsBuildOutput(f))
            .ToArray();
        cssFiles.ShouldNotBeEmpty($"no .razor.css files found under {root}");

        List<string> offenders = [];
        foreach (string cssFile in cssFiles) {
            string razorFile = cssFile[..^".css".Length];
            if (!File.Exists(razorFile)) {
                continue;
            }

            string relative = Path.GetRelativePath(repoRoot, razorFile).Replace('\\', '/');
            offenders.AddRange(FindDeadScopedCssOnFluentRoots(
                File.ReadAllText(razorFile),
                File.ReadAllText(cssFile),
                relative));
        }

        offenders.ShouldBeEmpty(
            "A class assigned directly to a Fluent component root is not scoped by Blazor CSS isolation. "
            + "Move the style to a raw scoped wrapper, target the Fluent descendant through `::deep` from "
            + $"a raw root, or use a Fluent component parameter/inline style. Offenders: {string.Join("; ", offenders)}");
    }

    [Fact]
    public void Shell_chrome_styles_never_use_accent_as_surface_background() {
        string root = Path.Combine(RepositoryRoot(), "src", "Hexalith.FrontComposer.Shell");

        // Accent-as-background backlog (architecture.md §4.1): Shell chrome must keep header, navigation,
        // and footer surfaces on neutral Fluent 2 background tokens. The accent remains a semantic thread for
        // active/focus/link/primary/badge/selected affordances, but this allowlist must stay empty on
        // completion and can only shrink if a future temporary carve-out is explicitly approved.
        string[] accentSurfaceBacklog = [];

        AssertNoAccentSurfaceBackgrounds(root, accentSurfaceBacklog);
    }

    [Fact]
    public void Fluent_package_versions_are_v5_only_and_icons_match_components() {
        string repoRoot = RepositoryRoot();
        EnumerationOptions options = new() {
            RecurseSubdirectories = true,
            AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Hidden,
            IgnoreInaccessible = true,
        };

        string[] packageFiles = Directory
            .EnumerateFiles(repoRoot, "Directory.Packages.props", options)
            .Where(f => !IsBuildOutput(f))
            .ToArray();

        packageFiles.ShouldNotBeEmpty("no Directory.Packages.props files found for Fluent package governance scan");

        List<string> v4Offenders = [];
        List<string> mismatchedV5Pins = [];
        foreach (string file in packageFiles) {
            string relative = Path.GetRelativePath(repoRoot, file).Replace('\\', '/');
            foreach (Match match in FluentPackageVersion.Matches(File.ReadAllText(file))) {
                string id = match.Groups["id"].Value;
                string version = match.Groups["version"].Value;

                if (string.Equals(id, "Microsoft.FluentUI.Components", StringComparison.Ordinal)
                    || version.StartsWith("4.", StringComparison.Ordinal)) {
                    v4Offenders.Add($"{relative}: {id} {version}");
                    continue;
                }

                if ((string.Equals(id, "Microsoft.FluentUI.AspNetCore.Components", StringComparison.Ordinal)
                        || string.Equals(id, "Microsoft.FluentUI.AspNetCore.Components.Icons", StringComparison.Ordinal))
                    && !string.Equals(version, FluentV5Version, StringComparison.Ordinal)) {
                    mismatchedV5Pins.Add($"{relative}: {id} {version}");
                }
            }
        }

        v4Offenders.ShouldBeEmpty(
            "FrontComposer package metadata must not declare Fluent UI v4 packages. Use "
            + $"Microsoft.FluentUI.AspNetCore.Components and .Icons {FluentV5Version}. Found: "
            + string.Join("; ", v4Offenders));
        mismatchedV5Pins.ShouldBeEmpty(
            "Fluent UI component and icon packages must stay on the same validated v5 pin "
            + $"{FluentV5Version}. Mismatches: {string.Join("; ", mismatchedV5Pins)}");
    }

    [Fact]
    public void Shell_fluent_icons_declare_v5_color_intent() {
        string repoRoot = RepositoryRoot();
        string root = Path.Combine(repoRoot, "src", "Hexalith.FrontComposer.Shell");
        EnumerationOptions options = new() {
            RecurseSubdirectories = true,
            AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Hidden,
            IgnoreInaccessible = true,
        };

        string[] razorFiles = Directory
            .EnumerateFiles(root, "*.razor", options)
            .Where(f => !IsBuildOutput(f))
            .ToArray();

        razorFiles.ShouldNotBeEmpty($"no .razor files found under {root}");

        List<string> offenders = [];
        foreach (string file in razorFiles) {
            string content = File.ReadAllText(file);
            foreach (Match match in FluentIconTag.Matches(content)) {
                if (match.Groups["attributes"].Value.Contains("Color=", StringComparison.Ordinal)) {
                    continue;
                }

                int line = content.Take(match.Index).Count(c => c == '\n') + 1;
                offenders.Add($"{Path.GetRelativePath(repoRoot, file).Replace('\\', '/')}:{line}");
            }
        }

        offenders.ShouldBeEmpty(
            "FluentIcon inherits its parent color in Fluent UI Blazor v5 instead of defaulting to the "
            + "accent color as it did in v4. Shell icons must declare Color explicitly, typically "
            + $"Color.Primary for accent affordances. Missing Color= in: {string.Join("; ", offenders)}");
    }

    [Theory]
    [InlineData("background: var(--fc-color-accent);")]
    [InlineData("background-color: var(--fc-accent-base-color);")]
    [InlineData("background: linear-gradient(var(--fc-color-accent), transparent);")]
    [InlineData("background-color: var(--fc-color-accent, #0097A7);")]
    [InlineData("Style=\"background: var( --fc-accent-base-color , #0097A7 );\"")]
    public void Accent_surface_guard_flags_background_declarations(string declaration) {
        AccentSurfaceBackgroundDeclaration.IsMatch(declaration).ShouldBeTrue();
    }

    [Theory]
    [InlineData("--fc-color-accent: var(--fc-accent-base-color);")]
    [InlineData("color: var(--fc-color-accent);")]
    [InlineData("border-color: var(--fc-accent-base-color);")]
    [InlineData("outline: 2px solid var(--fc-color-accent);")]
    [InlineData("box-shadow: inset 4px 0 0 var(--fc-color-accent);")]
    [InlineData("background-image: linear-gradient(var(--fc-color-accent), transparent);")]
    public void Accent_surface_guard_allows_thread_declarations(string declaration) {
        AccentSurfaceBackgroundDeclaration.IsMatch(declaration).ShouldBeFalse();
    }

    [Theory]
    [InlineData("outline: 2px dashed var(--error);")]
    [InlineData("background: var(--error-background);")]
    [InlineData("background: var(--error-background-hover, #a4262c);")]
    [InlineData("color: var(--error-foreground-rest);")]
    [InlineData("--button-foreground-primary: var(--error-foreground-on-color, #fff);")]
    [InlineData("--button-fill-primary: var(error-background-rest);")]
    [InlineData("color: error-foreground-rest;")]
    public void Legacy_token_guard_flags_error_tokens(string declaration) {
        LegacyErrorToken.IsMatch(declaration).ShouldBeTrue();
    }

    [Theory]
    [InlineData("outline: 2px dashed var(--colorPaletteRedBorder2);")]
    [InlineData("background: var(--colorPaletteRedBackground3);")]
    [InlineData("color: var(--colorStatusDangerForeground1);")]
    [InlineData("MessageBarIntent.Error")]
    [InlineData("--fc-color-danger: var(--colorStatusDangerForeground1);")]
    [InlineData("data-error-code=\"HFC1002\"")]
    public void Legacy_token_guard_allows_fluent2_error_semantics(string declaration) {
        LegacyErrorToken.IsMatch(declaration).ShouldBeFalse();
    }

    [Theory]
    [InlineData(
        "<FluentButton Class=\"dead-root\" />",
        ".dead-root { min-height: 32px; }",
        true)]
    [InlineData(
        "<div class=\"host\"><FluentButton Class=\"reachable-root\" /></div>",
        ".host ::deep .reachable-root { min-height: 32px; }",
        false)]
    [InlineData(
        "<FluentButton Class=\"global-hook\" />",
        ".other-hook { min-height: 32px; }",
        false)]
    [InlineData(
        "<div class=\"raw-root\"></div>",
        ".raw-root { min-height: 32px; }",
        false)]
    [InlineData(
        """<FluentButton Class="@("dead-root")" />""",
        ".dead-root { min-height: 32px; }",
        true)]
    [InlineData(
        """<FluentButton Title="a > b" Class="@(count > 1 ? "live-root" : "dead-root")" />""",
        ".dead-root { min-height: 32px; }",
        true)]
    [InlineData(
        """<FluentButton Class='@($"prefix-{Kind} dead-root {Extra}")' />""",
        ".dead-root { min-height: 32px; }",
        true)]
    [InlineData(
        """<FluentButton Class="@($"dead-root other-{Kind}")" />""",
        ".host ::deep .dead-root { min-height: 32px; }",
        false)]
    [InlineData(
        """<FluentButton Class="@CssClass" />""",
        ".CssClass { min-height: 32px; }",
        false)]
    [InlineData(
        """<FluentButton Class="@BuildClass("dead-root")" />""",
        ".dead-root { min-height: 32px; }",
        false)]
    [InlineData(
        """<FluentButton Class="@($"{Prefix}dead-root dead-root-{Suffix}")" />""",
        ".dead-root, .dead-root- { min-height: 32px; }",
        false)]
    [InlineData(
        """<FluentButton Class="@($"dead-root+{Suffix}")" />""",
        ".dead-root { min-height: 32px; }",
        false)]
    [InlineData(
        """<FluentButton Class="@(true ? "live-root" : "dead-root")" />""",
        ".dead-root { min-height: 32px; }",
        false)]
    [InlineData(
        """<FluentButton Title="@("Class='dead-root'")" data-class="dead-root" Class="live-root" />""",
        ".dead-root { min-height: 32px; }",
        false)]
    [InlineData(
        """<FluentButton Class='@((true) ? "live-root" : "dead-root")' />""",
        ".dead-root { min-height: 32px; }",
        false)]
    [InlineData(
        """<FluentButton Class='@((((false))) ? "dead-root" : "live-root")' />""",
        ".dead-root { min-height: 32px; }",
        false)]
    [InlineData(
        """@* <FluentButton Class='@("dead-root")' /> *@""",
        ".dead-root { min-height: 32px; }",
        false)]
    [InlineData(
        """
        @* <FluentButton Class='@("live-root")' />
           <FluentButton Class='@("live-root")' /> *@
        <FluentButton Class='@("dead-root")' />
        """,
        ".dead-root { min-height: 32px; }",
        true)]
    public void Scoped_css_guard_detects_dead_fluent_root_classes(
        string razor,
        string css,
        bool expectedOffender) {
        (FindDeadScopedCssOnFluentRoots(razor, css, "Fixture.razor").Count > 0).ShouldBe(expectedOffender);
    }

    [Fact]
    public void Accordion_items_use_v5_Header_param_not_removed_v4_Heading() {
        EnumerationOptions options = new() {
            RecurseSubdirectories = true,
            AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Hidden,
            IgnoreInaccessible = true,
        };

        string repoRoot = RepositoryRoot();
        string[] roots = [Path.Combine(repoRoot, "src"), Path.Combine(repoRoot, "samples")];

        List<string> offenders = [];
        bool scannedAny = false;
        foreach (string root in roots) {
            if (!Directory.Exists(root)) {
                continue;
            }

            foreach (string file in Directory
                .EnumerateFiles(root, "*.razor", options)
                .Where(f => !IsBuildOutput(f))) {
                scannedAny = true;
                if (V4AccordionHeadingAttribute.IsMatch(File.ReadAllText(file))) {
                    offenders.Add(Path.GetRelativePath(repoRoot, file).Replace('\\', '/'));
                }
            }
        }

        // Guard against a broken path silently passing the scan.
        scannedAny.ShouldBeTrue($"no .razor files found under {string.Join(", ", roots)}");

        offenders.ShouldBeEmpty(
            "FluentAccordionItem must set its section title via the Fluent v5 `Header` parameter, not the "
            + "removed v4 `Heading` parameter — v5 silently swallows `Heading=` so the section title never "
            + $"renders. Replace `Heading=` with `Header=` in: {string.Join("; ", offenders)}");
    }

    [Fact]
    public void Generator_emits_v5_Header_attribute_for_accordion_items() {
        string emittersRoot = Path.Combine(
            RepositoryRoot(), "src", "Hexalith.FrontComposer.SourceTools", "Emitters");
        Directory.Exists(emittersRoot).ShouldBeTrue($"Emitter scan root not found: {emittersRoot}");

        EnumerationOptions options = new() {
            RecurseSubdirectories = true,
            AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Hidden,
            IgnoreInaccessible = true,
        };

        // Scope the removed attribute check to each emitted FluentAccordionItem block. Other generated components,
        // such as FcPageHeader, legitimately expose a distinct `Heading` parameter.
        const string emittedV4HeadingAttribute = "\\\"Heading\\\"";
        const string emittedAccordionItemOpen = "OpenComponent<FluentAccordionItem>";
        const string emittedComponentClose = ".CloseComponent();";
        List<string> offenders = [];
        foreach (string file in Directory
            .EnumerateFiles(emittersRoot, "*.cs", options)
            .Where(f => !IsBuildOutput(f))) {
            bool insideAccordionItem = false;
            int lineNumber = 0;
            foreach (string line in File.ReadLines(file)) {
                lineNumber++;
                if (line.Contains(emittedAccordionItemOpen, StringComparison.Ordinal)) {
                    insideAccordionItem = true;
                }

                if (insideAccordionItem && line.Contains(emittedV4HeadingAttribute, StringComparison.Ordinal)) {
                    string relative = Path.GetRelativePath(RepositoryRoot(), file).Replace('\\', '/');
                    offenders.Add($"{relative}:{lineNumber}");
                }

                if (insideAccordionItem && line.Contains(emittedComponentClose, StringComparison.Ordinal)) {
                    insideAccordionItem = false;
                }
            }
        }

        offenders.ShouldBeEmpty(
            "The Razor emitter must emit the Fluent v5 `Header` attribute for FluentAccordionItem, not the "
            + "removed v4 `Heading` attribute — generated grouped projection/detail forms would otherwise "
            + $"render blank section headers. Found a \"Heading\" attribute literal in: {string.Join("; ", offenders)}");
    }

    [Fact]
    public void Projection_grid_css_uses_density_spacing_and_fluent2_hover_token() {
        string cssPath = Path.Combine(
            RepositoryRoot(),
            "src",
            "Hexalith.FrontComposer.Shell",
            "wwwroot",
            "css",
            "fc-projection.css");
        File.Exists(cssPath).ShouldBeTrue($"Projection CSS not found: {cssPath}");

        string css = File.ReadAllText(cssPath);
        css.ShouldContain(".fc-projection-grid", Case.Sensitive);
        css.ShouldContain("--fc-spacing-unit", Case.Sensitive);
        css.ShouldContain("--colorSubtleBackgroundHover", Case.Sensitive);

        // FluentDataGrid v5 renders a light-DOM <table> (<td>, <th class="column-header">, and
        // <tr class="fluent-data-grid-row"> elements), NOT a shadow-DOM web component. The polish must
        // therefore target real table elements; ::part() selectors silently match nothing and must not
        // be reintroduced.
        css.ShouldContain(".fc-projection-grid td", Case.Sensitive);
        css.ShouldContain("tr.fluent-data-grid-row:hover", Case.Sensitive);
        css.ShouldNotContain("::part(", Case.Sensitive);
    }

    private static void AssertNoRawControls(string root, string[] carveOuts) {
        Directory.Exists(root).ShouldBeTrue($"Fluent conformance scan root not found: {root}");

        EnumerationOptions options = new() {
            RecurseSubdirectories = true,
            AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Hidden,
            IgnoreInaccessible = true,
        };

        string[] razorFiles = Directory
            .EnumerateFiles(root, "*.razor", options)
            .Where(f => !IsBuildOutput(f))
            .ToArray();

        // Guard against a broken path silently passing the scan.
        razorFiles.ShouldNotBeEmpty($"no .razor files found under {root}");

        List<string> offenders = [];
        foreach (string file in razorFiles) {
            if (carveOuts.Contains(Path.GetFileName(file), StringComparer.Ordinal)) {
                continue;
            }

            MatchCollection matches = RawInteractiveControl.Matches(File.ReadAllText(file));
            if (matches.Count > 0) {
                string tags = string.Join(
                    ", ",
                    matches.Select(match => match.Groups[1].Value).Distinct(StringComparer.Ordinal));
                offenders.Add($"{Path.GetFileName(file)} ({tags})");
            }
        }

        offenders.ShouldBeEmpty(
            "UI .razor components must use FrontComposer/Fluent v5 components only (no raw <button>/<input>/"
            + "<select>/<textarea>; raw <a> nav links allowed). Carve-outs are allowlisted in architecture.md "
            + $"§4.1. Raw interactive controls found in: {string.Join("; ", offenders)}");
    }

    private static void AssertNoLegacyTokens(string root, string[] migrationBacklog) {
        Directory.Exists(root).ShouldBeTrue($"Legacy-token scan root not found: {root}");

        EnumerationOptions options = new() {
            RecurseSubdirectories = true,
            AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Hidden,
            IgnoreInaccessible = true,
        };

        string[] styleFiles = Directory
            .EnumerateFiles(root, "*.css", options)
            .Concat(Directory.EnumerateFiles(root, "*.razor", options))
            .Where(f => !IsBuildOutput(f))
            .ToArray();

        // Guard against a broken path silently passing the scan.
        styleFiles.ShouldNotBeEmpty($"no .css/.razor files found under {root}");

        HashSet<string> allowed = new(migrationBacklog, StringComparer.Ordinal);
        List<string> offenders = [];
        List<string> migrated = [];

        foreach (string file in styleFiles) {
            string relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            string content = File.ReadAllText(file);
            bool usesLegacyToken = LegacyFluentToken.IsMatch(content) || LegacyErrorToken.IsMatch(content);

            if (allowed.Contains(relative)) {
                if (!usesLegacyToken) {
                    migrated.Add(relative);
                }

                continue;
            }

            if (usesLegacyToken) {
                offenders.Add(relative);
            }
        }

        offenders.ShouldBeEmpty(
            "UI styles must express typography/color/spacing via Fluent 2 tokens (--colorNeutralForeground*, "
            + "--fontSizeBase*, --lineHeightBase*) or Fluent component parameters — never legacy Fluent v4 / "
            + "FAST tokens (--type-ramp-*, --neutral-*, --accent-*, --palette-*, --error*, …). See architecture.md §4.1. "
            + $"Legacy tokens found in: {string.Join("; ", offenders)}");

        migrated.ShouldBeEmpty(
            "These files no longer use legacy Fluent v4 tokens — remove them from the migrationBacklog "
            + $"allowlist so the backlog only shrinks: {string.Join("; ", migrated)}");
    }

    private static void AssertNoAccentSurfaceBackgrounds(string root, string[] accentSurfaceBacklog) {
        Directory.Exists(root).ShouldBeTrue($"Accent-surface scan root not found: {root}");

        EnumerationOptions options = new() {
            RecurseSubdirectories = true,
            AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Hidden,
            IgnoreInaccessible = true,
        };

        string repoRoot = RepositoryRoot();
        string[] styleFiles = Directory
            .EnumerateFiles(root, "*.css", options)
            .Concat(Directory.EnumerateFiles(root, "*.razor", options))
            .Where(f => !IsBuildOutput(f))
            .ToArray();

        // Guard against a broken path silently passing the scan.
        styleFiles.ShouldNotBeEmpty($"no .css/.razor files found under {root}");

        HashSet<string> allowed = new(accentSurfaceBacklog, StringComparer.Ordinal);
        List<string> offenders = [];
        List<string> cleaned = [];

        foreach (string file in styleFiles) {
            string relativeToShell = Path.GetRelativePath(root, file).Replace('\\', '/');
            string relativeToRepository = Path.GetRelativePath(repoRoot, file).Replace('\\', '/');
            bool usesAccentSurfaceBackground = AccentSurfaceBackgroundDeclaration.IsMatch(File.ReadAllText(file));

            if (allowed.Contains(relativeToShell)) {
                if (!usesAccentSurfaceBackground) {
                    cleaned.Add(relativeToShell);
                }

                continue;
            }

            if (usesAccentSurfaceBackground) {
                offenders.Add(relativeToRepository);
            }
        }

        offenders.ShouldBeEmpty(
            "Shell chrome backgrounds must use neutral Fluent 2 tokens such as --colorNeutralBackground* "
            + "with neutral dividers, not the accent bridge variables --fc-color-accent or "
            + "--fc-accent-base-color. Accent remains valid for thread uses like active nav, focus, links, "
            + "primary affordances, badges, and selected states. Accent-as-background declarations found in: "
            + $"{string.Join("; ", offenders)}");

        cleaned.ShouldBeEmpty(
            "These files no longer use accent bridge variables as background/background-color values — remove "
            + "them from the accentSurfaceBacklog allowlist so the backlog only shrinks: "
            + $"{string.Join("; ", cleaned)}");
    }

    private static bool IsBuildOutput(string file) {
        string normalized = file.Replace('\\', '/');
        return normalized.Contains("/bin/", StringComparison.Ordinal)
            || normalized.Contains("/obj/", StringComparison.Ordinal)
            || normalized.Contains("/_bmad-output/", StringComparison.Ordinal);
    }

    private static List<string> FindDeadScopedCssOnFluentRoots(
        string razor,
        string css,
        string displayPath) {
        HashSet<string> localScopedClasses = FindPlainScopedCssClasses(css);
        if (localScopedClasses.Count == 0) {
            return [];
        }

        List<string> offenders = [];
        foreach (Match tagMatch in FluentComponentOpeningTag.Matches(razor)) {
            // The comment alternative consumes any apparent component tags within it.
            if (!tagMatch.Groups["tag"].Success) {
                continue;
            }

            foreach (string className in FindFluentRootClasses(razor, tagMatch.Index + tagMatch.Length)) {
                if (localScopedClasses.Contains(className)) {
                    int line = razor.Take(tagMatch.Index).Count(c => c == '\n') + 1;
                    offenders.Add($"{displayPath}:{line} `{className}`");
                }
            }
        }

        return offenders;
    }

    private static HashSet<string> FindPlainScopedCssClasses(string css) {
        string uncommented = CssComments.Replace(css, string.Empty);
        HashSet<string> classes = new(StringComparer.Ordinal);

        foreach (Match rule in CssRuleSelectors.Matches(uncommented)) {
            string selectors = rule.Groups["selectors"].Value;
            foreach (string selector in selectors.Split(',')) {
                string trimmed = selector.Trim();
                if (trimmed.Length == 0
                    || trimmed.StartsWith('@')
                    || trimmed.Contains("::deep", StringComparison.Ordinal)
                    || trimmed.Contains(":global", StringComparison.Ordinal)) {
                    continue;
                }

                foreach (Match classMatch in CssClassSelector.Matches(trimmed)) {
                    classes.Add(classMatch.Groups["class"].Value);
                }
            }
        }

        return classes;
    }

    private static IEnumerable<string> FindFluentRootClasses(string razor, int position)
    {
        // Read whole attributes so a quoted > or a nested C# string cannot end the tag early.
        for (Match attribute = ComponentAttribute.Match(razor, position);
            attribute.Success;
            attribute = ComponentAttribute.Match(razor, position))
        {
            int valueStart = attribute.Index + attribute.Length;
            position = valueStart;
            Group quote = attribute.Groups["quote"];
            if (!quote.Success || valueStart == razor.Length)
            {
                continue;
            }

            char delimiter = quote.ValueSpan[0];
            bool isClass = attribute.Groups["name"].Value is "Class" or "class";
            if (razor[valueStart] == '@' && !razor.AsSpan(valueStart).StartsWith("@@", StringComparison.Ordinal))
            {
                ExpressionSyntax expression = SyntaxFactory.ParseExpression(razor, valueStart + 1, consumeFullText: false);
                int valueEnd = valueStart + 1 + expression.FullSpan.End;
                if (expression.ContainsDiagnostics || valueEnd >= razor.Length || razor[valueEnd] != delimiter)
                {
                    return [];
                }

                if (isClass)
                {
                    return FindExpressionClasses(expression);
                }

                position = valueEnd + 1;
                continue;
            }

            int closingQuote = razor.IndexOf(delimiter, valueStart);
            if (closingQuote < 0)
            {
                return [];
            }

            if (isClass)
            {
                string classValue = razor[valueStart..closingQuote];
                return classValue.Contains('@', StringComparison.Ordinal) ? [] : SplitLiteralCssClasses(classValue);
            }

            position = closingQuote + 1;
        }

        return [];
    }

    private static IEnumerable<string> FindExpressionClasses(ExpressionSyntax expression)
        => UnwrapParentheses(expression) switch
        {
            LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.StringLiteralExpression)
                => SplitLiteralCssClasses(literal.Token.ValueText),
            ConditionalExpressionSyntax conditional => UnwrapParentheses(conditional.Condition).Kind() switch
            {
                SyntaxKind.TrueLiteralExpression => FindExpressionClasses(conditional.WhenTrue),
                SyntaxKind.FalseLiteralExpression => FindExpressionClasses(conditional.WhenFalse),
                _ => FindExpressionClasses(conditional.WhenTrue)
                    .Concat(FindExpressionClasses(conditional.WhenFalse)).Distinct(StringComparer.Ordinal),
            },
            InterpolatedStringExpressionSyntax interpolated => FindInterpolatedClasses(interpolated),
            _ => [],
        };

    private static ExpressionSyntax UnwrapParentheses(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax parenthesized)
        {
            expression = parenthesized.Expression;
        }

        return expression;
    }

    private static IEnumerable<string> FindInterpolatedClasses(InterpolatedStringExpressionSyntax expression)
    {
        for (int index = 0; index < expression.Contents.Count; index++)
        {
            if (expression.Contents[index] is InterpolatedStringTextSyntax text)
            {
                // An interpolation can contribute any prefix or suffix to an adjacent token.
                foreach (string className in SplitLiteralCssClasses(text.TextToken.ValueText,
                    startsAfterInterpolation: index > 0,
                    endsBeforeInterpolation: index < expression.Contents.Count - 1))
                {
                    yield return className;
                }
            }
        }
    }

    private static IEnumerable<string> SplitLiteralCssClasses(
        string value,
        bool startsAfterInterpolation = false,
        bool endsBeforeInterpolation = false)
    {
        foreach (Match match in CssClassToken.Matches(value))
        {
            if ((!startsAfterInterpolation || match.Index > 0)
                && (!endsBeforeInterpolation || match.Index + match.Length < value.Length))
            {
                yield return match.Value;
            }
        }
    }

    private static string RepositoryRoot() {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null) {
            if (File.Exists(Path.Combine(dir.FullName, "Hexalith.FrontComposer.slnx"))) {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Could not locate repository root.");
    }
}
