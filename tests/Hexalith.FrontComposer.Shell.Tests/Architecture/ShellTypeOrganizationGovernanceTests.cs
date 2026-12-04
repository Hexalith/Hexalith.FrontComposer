using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Architecture;

[Trait("Category", "Governance")]
public sealed class ShellTypeOrganizationGovernanceTests
{
    private const string ShellAssemblyName = "Hexalith.FrontComposer.Shell";
    private const string ShellNamespace = "Hexalith.FrontComposer.Shell";
    private const string LinkedExceptionGuardPath = "Services/ExceptionGuard.cs";
    private const string CounterSampleSymbol = "FRONTCOMPOSER_COUNTER_SAMPLE";
    private const string ShellRepositoryPathPrefix = "src/Hexalith.FrontComposer.Shell/";

    private static readonly IReadOnlyDictionary<string, string[]> ActionGroupExceptions
        = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["State/CapabilityDiscovery/CapabilityDiscoveryActions.cs"] =
            [
                "BadgeCountsSeededAction",
                "BadgeCountChangedAction",
                "CapabilityVisitedAction",
                "SeenCapabilitiesHydratedAction",
            ],
            ["State/CommandPalette/CommandPaletteActions.cs"] =
            [
                "PaletteOpenedAction",
                "PaletteClosedAction",
                "PaletteQueryChangedAction",
                "PaletteScopeChangedAction",
                "PaletteResultsComputedAction",
                "PaletteSelectionMovedAction",
                "PaletteResultActivatedAction",
                "RecentRouteVisitedAction",
                "PaletteHydratedAction",
                "PaletteHydratingAction",
                "PaletteHydratedCompletedAction",
            ],
            ["State/DataGridNavigation/GridViewHydratedAction.cs"] =
            [
                "GridViewHydratedAction",
                "DataGridNavigationHydratingAction",
                "DataGridNavigationHydratedCompletedAction",
            ],
            ["State/Density/DensityActions.cs"] =
            [
                "DensityChangedAction",
                "UserPreferenceChangedAction",
                "UserPreferenceClearedAction",
                "DensityHydratedAction",
                "EffectiveDensityRecomputedAction",
                "DensityHydratingAction",
                "DensityHydratedCompletedAction",
            ],
            ["State/Navigation/NavigationActions.cs"] =
            [
                "SidebarToggledAction",
                "NavGroupToggledAction",
                "ViewportTierChangedAction",
                "SidebarExpandedAction",
                "NavigationHydratedAction",
                "LastActiveRouteChangedAction",
                "LastActiveRouteHydratedAction",
                "StorageReadyAction",
                "NavigationHydratingAction",
                "NavigationHydratedCompletedAction",
            ],
            ["State/Theme/ThemeActions.cs"] =
            [
                "ThemeChangedAction",
                "ThemeHydratingAction",
                "ThemeHydratedCompletedAction",
            ],
        };

    [Fact]
    public void ActionGroupExceptions_AreExactlyTheSixAc3Groups()
    {
        // AC3 freezes membership of the grandfathered exception set. Live-vs-map checks
        // alone stay green when a seventh path is added in lockstep with a new multi-type
        // action file, or when the 38-identity census shrinks with its sources. Path set
        // plus cardinality alone also stay green when identities are swapped in lockstep
        // with their sources — pin the exact ordered name arrays independently.
        Dictionary<string, string[]> expected = new(StringComparer.Ordinal)
        {
            ["State/CapabilityDiscovery/CapabilityDiscoveryActions.cs"] =
            [
                "BadgeCountsSeededAction",
                "BadgeCountChangedAction",
                "CapabilityVisitedAction",
                "SeenCapabilitiesHydratedAction",
            ],
            ["State/CommandPalette/CommandPaletteActions.cs"] =
            [
                "PaletteOpenedAction",
                "PaletteClosedAction",
                "PaletteQueryChangedAction",
                "PaletteScopeChangedAction",
                "PaletteResultsComputedAction",
                "PaletteSelectionMovedAction",
                "PaletteResultActivatedAction",
                "RecentRouteVisitedAction",
                "PaletteHydratedAction",
                "PaletteHydratingAction",
                "PaletteHydratedCompletedAction",
            ],
            ["State/DataGridNavigation/GridViewHydratedAction.cs"] =
            [
                "GridViewHydratedAction",
                "DataGridNavigationHydratingAction",
                "DataGridNavigationHydratedCompletedAction",
            ],
            ["State/Density/DensityActions.cs"] =
            [
                "DensityChangedAction",
                "UserPreferenceChangedAction",
                "UserPreferenceClearedAction",
                "DensityHydratedAction",
                "EffectiveDensityRecomputedAction",
                "DensityHydratingAction",
                "DensityHydratedCompletedAction",
            ],
            ["State/Navigation/NavigationActions.cs"] =
            [
                "SidebarToggledAction",
                "NavGroupToggledAction",
                "ViewportTierChangedAction",
                "SidebarExpandedAction",
                "NavigationHydratedAction",
                "LastActiveRouteChangedAction",
                "LastActiveRouteHydratedAction",
                "StorageReadyAction",
                "NavigationHydratingAction",
                "NavigationHydratedCompletedAction",
            ],
            ["State/Theme/ThemeActions.cs"] =
            [
                "ThemeChangedAction",
                "ThemeHydratingAction",
                "ThemeHydratedCompletedAction",
            ],
        };

        ActionGroupExceptions.Count.ShouldBe(6);
        ActionGroupExceptions.Keys.OrderBy(path => path, StringComparer.Ordinal)
            .ShouldBe(expected.Keys.OrderBy(path => path, StringComparer.Ordinal));
        ActionGroupExceptions.Sum(entry => entry.Value.Length).ShouldBe(38);
        foreach ((string path, string[] expectedNames) in expected)
        {
            ActionGroupExceptions[path].ShouldBe(expectedNames);
        }
    }

    [Fact]
    public void HandwrittenShellSources_DirectDeclarations_FollowExactFileOrganization()
    {
        SourceFile[] sources = LoadShellSources();

        sources.ShouldNotBeEmpty("the organization scan must cover handwritten Shell sources");
        sources.ShouldContain(source => source.Path.EndsWith(".razor.cs", StringComparison.Ordinal));
        FindOrganizationViolations(sources, ActionGroupExceptions, ShellRepositoryPathPrefix).ShouldBeEmpty();
    }

    /// <summary>Checks that only the exact linked declaration can share a Shell file owner.</summary>
    [Theory]
    [InlineData(LinkedExceptionGuardPath, "Counter.Web", CounterSampleSymbol, false, true)]
    [InlineData(LinkedExceptionGuardPath, "Counter.Another", CounterSampleSymbol, false, false)]
    [InlineData(LinkedExceptionGuardPath, "Counter.Web", "UNRELATED_SYMBOL", false, false)]
    [InlineData(LinkedExceptionGuardPath, "Counter.Web", CounterSampleSymbol + " && !NET", false, false)]
    [InlineData(LinkedExceptionGuardPath, "Counter.Web", null, false, false)]
    [InlineData("Other/ExceptionGuard.cs", "Counter.Web", CounterSampleSymbol, false, false)]
    [InlineData(LinkedExceptionGuardPath, "Counter.Web", CounterSampleSymbol, true, false)]
    public void OrganizationGuard_LinkedExceptionGuard_RequiresExactNamespacePair(
        string path, string counterNamespace, string? sampleCondition, bool separateDeclaration, bool allowed)
    {
        const string declaration = "internal static class ExceptionGuard { }";
        string content = sampleCondition is null
            ? $"namespace {ShellNamespace}.Services;\n{declaration}"
            : $"#if {sampleCondition}\nnamespace {counterNamespace};\n"
                + (separateDeclaration ? $"{declaration}\n" : string.Empty)
                + $"#else\nnamespace {ShellNamespace}.Services;\n#endif\n{declaration}";
        List<string> violations = FindOrganizationViolations(
            [new SourceFile(path, content)], new Dictionary<string, string[]>(StringComparer.Ordinal));

        (violations.Count == 0).ShouldBe(allowed);
    }

    /// <summary>Verifies that filename suffixes do not exempt handwritten files from the Shell census.</summary>
    [Theory]
    [InlineData(".g.cs")]
    [InlineData(".g.i.cs")]
    [InlineData(".generated.cs")]
    [InlineData(".designer.cs")]
    [InlineData(".AssemblyInfo.cs")]
    [InlineData(".AssemblyAttributes.cs")]
    public void HandwrittenSourceWithGeneratedSuffixEntersCensus(string suffix)
    {
        DirectoryInfo shellRoot = Directory.CreateTempSubdirectory("frontcomposer-shell-organization-");
        try
        {
            DirectoryInfo sourceDirectory = shellRoot.CreateSubdirectory("Services");
            DirectoryInfo intermediateOutput = shellRoot.CreateSubdirectory("OBJ");
            DirectoryInfo binaryOutput = shellRoot.CreateSubdirectory("bin");
            DirectoryInfo nestedBinary = sourceDirectory.CreateSubdirectory("bin");
            DirectoryInfo nestedIntermediate = sourceDirectory.CreateSubdirectory("obj");
            const string bundledDeclarations = "namespace Example; public class Rules {} public class Extra {}";
            string sourceName = $"Rules{suffix}";
            File.WriteAllText(Path.Combine(sourceDirectory.FullName, sourceName), bundledDeclarations);
            File.WriteAllText(Path.Combine(intermediateOutput.FullName, "Intermediate.cs"), bundledDeclarations);
            File.WriteAllText(Path.Combine(binaryOutput.FullName, "BuildOutput.g.cs"), bundledDeclarations);
            File.WriteAllText(
                Path.Combine(nestedBinary.FullName, "NestedBinary.cs"),
                "namespace Hexalith.FrontComposer.Shell.Services.bin; public class NestedBinary {}");
            File.WriteAllText(
                Path.Combine(nestedIntermediate.FullName, "NestedIntermediate.cs"),
                "namespace Hexalith.FrontComposer.Shell.Services.obj; public class NestedIntermediate {}");

            SourceFile[] sources = LoadShellSources(shellRoot.FullName);

            sources.Select(source => source.Path).ShouldBe(
                [$"Services/{sourceName}", "Services/bin/NestedBinary.cs", "Services/obj/NestedIntermediate.cs"]);
            FindOrganizationViolations(sources, new Dictionary<string, string[]>(StringComparer.Ordinal))
                .ShouldBe([$"Services/{sourceName}: found 2 direct declarations (Rules, Extra); exactly one is allowed"]);
        }
        finally
        {
            shellRoot.Delete(recursive: true);
        }
    }

    [Fact]
    public void SplitDeclarations_SourceShapes_MatchExactPinnedManifest()
    {
        SourceFile[] sources = LoadShellSources();
        DeclarationPin[] expected = ParseDeclarationPins();
        DirectDeclaration[] actual = [.. sources.SelectMany(ParseDirectDeclarations)];

        expected.Length.ShouldBe(111);
        expected.Count(pin => pin.Accessibility == "public").ShouldBe(98);
        expected.Count(pin => pin.Accessibility == "internal").ShouldBe(13);

        // AC2's exact type-kind census. Without this a pin row could be swapped for any
        // other already-conforming public declaration and the suite would stay green,
        // because the loop below validates each pin only against itself.
        expected.Count(pin => pin.Kind == "class").ShouldBe(33);
        expected.Count(pin => pin.Kind == "enum").ShouldBe(22);
        expected.Count(pin => pin.Kind == "interface").ShouldBe(17);
        expected.Count(pin => pin.Kind == "record").ShouldBe(37);
        expected.Count(pin => pin.Kind == "record struct").ShouldBe(2);

        // Seal the manifest itself. The census below is derived from the manifest, so a
        // pin row swapped for another already-conforming declaration of the same kind
        // moves both sides in lockstep and every count stays invariant — measured: doing
        // exactly that left this class green. A content hash is the only check that makes
        // substitution visible, because it does not depend on the manifest to describe
        // itself. Re-seal deliberately when the split output legitimately changes.
        ManifestChecksum().ShouldBe(
            "cd4aca3532360a4545ddd845b151f3bc35b87539fc69d5fde10e41c3bb503aa7",
            "the 111-declaration manifest is sealed; re-seal only for a deliberate split change");

        FindManifestUniquenessViolations(expected).ShouldBeEmpty();
        actual.ShouldNotBeEmpty("the source-shape pin must scan real Shell declarations");

        // Bind the manifest to the live census: the pinned files must contain exactly the
        // pinned declarations and nothing else, so a declaration added to or removed from
        // a pinned file cannot pass unnoticed.
        HashSet<string> pinnedPaths = [.. expected.Select(pin => pin.Path)];
        DirectDeclaration[] livingInPinnedPaths =
            [.. actual.Where(declaration => pinnedPaths.Contains(declaration.Path))];
        livingInPinnedPaths.Length.ShouldBe(
            expected.Length,
            "every declaration in a pinned file must be pinned, and every pin must be live");

        foreach (DeclarationPin pin in expected)
        {
            DirectDeclaration[] matches =
            [
                .. actual.Where(declaration => string.Equals(
                    declaration.Identity,
                    pin.Identity,
                    StringComparison.Ordinal)),
            ];
            matches.Length.ShouldBe(1, $"{pin.Identity} must have exactly one direct source declaration");
            matches[0].Path.ShouldBe(pin.Path);
            matches[0].Kind.ShouldBe(pin.Kind);
            matches[0].Accessibility.ShouldBe(pin.Accessibility);
            matches[0].Modifiers.ShouldBe(pin.Modifiers);
        }
    }

    [Fact]
    public void SplitDeclarations_RuntimeShapes_RemainTopLevelInShellAssembly()
    {
        Assembly shellAssembly = typeof(Hexalith.FrontComposer.Shell.Options.FcShellOptions).Assembly;
        DeclarationPin[] expected = ParseDeclarationPins();

        shellAssembly.GetName().Name.ShouldBe(ShellAssemblyName);
        foreach (DeclarationPin pin in expected)
        {
            Type? type = shellAssembly.GetType(pin.Identity, throwOnError: false, ignoreCase: false);

            type.ShouldNotBeNull($"{pin.Identity} must remain loadable from {ShellAssemblyName}");
            type.Assembly.ShouldBe(shellAssembly);
            type.DeclaringType.ShouldBeNull($"{pin.Identity} must remain top-level");
            type.IsNested.ShouldBeFalse($"{pin.Identity} must remain top-level");
            (type.IsPublic ? "public" : "internal").ShouldBe(pin.Accessibility);
            RuntimeKind(type).ShouldBe(pin.Kind);
        }
    }

    [Fact]
    public void OrganizationGuard_InterfaceImplementationAndDtoBundle_IsReported()
    {
        SourceFile[] sources =
        [
            new(
                "Services/Widget.cs",
                "namespace Hexalith.FrontComposer.Shell.Services; "
                + "public interface IWidget { } public sealed class Widget : IWidget { } "
                + "public sealed record WidgetDto(string Value);"),
        ];

        AssertSyntheticViolation(sources, "Services/Widget.cs", "3 direct declarations");
    }

    [Fact]
    public void OrganizationGuard_MixedDeclarationKinds_IsReported()
    {
        SourceFile[] sources =
        [
            new(
                "State/Example/Example.cs",
                "namespace Hexalith.FrontComposer.Shell.State.Example; "
                + "public enum ExampleKind { None } public sealed record Example(string Value);"),
        ];

        AssertSyntheticViolation(sources, "State/Example/Example.cs", "2 direct declarations");
    }

    [Fact]
    public void OrganizationGuard_InactiveConditionalDeclaration_IsReported()
    {
        SourceFile[] sources =
        [
            new(
                "Services/ConditionalOwner.cs",
                "namespace Hexalith.FrontComposer.Shell.Services;\n"
                + "public sealed class ConditionalOwner { }\n"
                + "#if false\npublic sealed record HiddenDto(string Value);\n#endif"),
        ];

        AssertSyntheticViolation(sources, "Services/ConditionalOwner.cs", "2 direct declarations");
    }

    [Fact]
    public void OrganizationGuard_UnreachableBranch_KeepsItsOwnNamespaceAndNesting()
    {
        SourceFile source = new(
            "Services/Owner.cs",
            """
            #if true
            namespace Example.Live;
            public class Owner
            {
            #else
            namespace Example.Dead;
            public class Extra { }
            public class Owner
            {
            #endif
            }
            """);

        ParseDirectDeclarations(source).Select(declaration => declaration.Identity).ShouldBe(
            ["Example.Live.Owner", "Example.Dead.Extra", "Example.Dead.Owner"]);
    }

    [Theory]
    [InlineData("#if false\npublic partial class Owner { }\npublic partial class Owner { }\n#endif")]
    [InlineData("public partial class Owner { }\n#if false\npublic partial class Owner { }\n#endif")]
    public void OrganizationGuard_UnreachablePartialFragmentsThatCanCoexist_Collapse(string declarations)
    {
        SourceFile source = new("Services/Owner.cs", "namespace Example;\n" + declarations);

        ParseDirectDeclarations(source).ShouldHaveSingleItem();
    }

    [Fact]
    public void OrganizationGuard_UnreachableBranch_CanChangeEnclosingTypeOfLaterDeclarations()
    {
        SourceFile source = new(
            "Services/Owner.cs",
            """
            public class Owner
            {
            #if false
            }
            namespace Example {
            #endif
            public class Hidden { }
            }
            """);

        ParseDirectDeclarations(source).Select(declaration => declaration.Identity).ShouldBe(["Owner", "Example.Hidden"]);
    }

    [Fact]
    public void OrganizationGuard_NestedNamespaceDeclarations_AreReported()
    {
        SourceFile[] sources =
        [
            new(
                "Services/NestedOwner.cs",
                "namespace Hexalith.FrontComposer.Shell.Services { public sealed class NestedOwner { } "
                + "namespace Hidden { public sealed record NestedDto(string Value); } }"),
        ];

        AssertSyntheticViolation(sources, "Services/NestedOwner.cs", "2 direct declarations");
    }

    [Fact]
    public void OrganizationGuard_FileNameMismatch_IsReported()
    {
        SourceFile[] sources =
        [
            new(
                "Services/ExpectedOwner.cs",
                "namespace Hexalith.FrontComposer.Shell.Services; public sealed class OtherOwner { }"),
        ];

        AssertSyntheticViolation(sources, "Services/ExpectedOwner.cs", "must match direct declaration OtherOwner");
    }

    /// <summary>Verifies that filename parity does not hide a misplaced declaration.</summary>
    [Theory]
    [InlineData("namespace Hexalith.FrontComposer.Shell.services;", "Hexalith.FrontComposer.Shell.services")]
    [InlineData("", "<global>")]
    public void OrganizationGuardReportsMismatchedFolderNamespace(string declarationPrefix, string actualNamespace)
    {
        const string path = "Services/Owner.cs";
        SourceFile source = new(path, $"{declarationPrefix} public sealed class Owner {{ }}");

        string violation = FindOrganizationViolations([source], new Dictionary<string, string[]>(StringComparer.Ordinal))
            .ShouldHaveSingleItem();
        violation.ShouldBe($"{path}: declaration namespace {actualNamespace} must match folder namespace Hexalith.FrontComposer.Shell.Services");
    }

    /// <summary>Verifies namespace parity for Shell root types and nested Razor code-behind.</summary>
    [Theory]
    [InlineData("Owner.cs", "namespace Hexalith.FrontComposer.Shell; public sealed class Owner { }")]
    [InlineData(
        "Components/DataGrid/Owner.razor.cs",
        "namespace Hexalith.FrontComposer.Shell.Components { namespace DataGrid { public sealed partial class Owner { } } }")]
    public void OrganizationGuardAcceptsMatchingRootAndRazorNamespaces(string path, string content)
    {
        SourceFile source = new(path, content);

        FindOrganizationViolations([source], new Dictionary<string, string[]>(StringComparer.Ordinal)).ShouldBeEmpty();
    }

    [Fact]
    public void OrganizationGuard_UnallowlistedActionGroup_IsReported()
    {
        SourceFile[] sources =
        [
            new(
                "State/Example/ExampleActions.cs",
                "namespace Hexalith.FrontComposer.Shell.State.Example; "
                + "public sealed record FirstAction; public sealed record SecondAction;"),
        ];

        AssertSyntheticViolation(sources, "State/Example/ExampleActions.cs", "2 direct declarations");
    }

    [Fact]
    public void OrganizationGuard_ConditionalDeclarationsWithSameIdentity_AreReported()
    {
        SourceFile[] sources =
        [
            new(
                "Services/ConditionalOwner.cs",
                "namespace Hexalith.FrontComposer.Shell.Services;\n"
                + "#if FIRST\npublic sealed record ConditionalOwner(string First);\n"
                + "#else\npublic sealed record ConditionalOwner(string Second);\n#endif"),
        ];

        AssertSyntheticViolation(sources, "Services/ConditionalOwner.cs", "2 direct declarations");
    }

    [Fact]
    public void OrganizationGuard_GenericAllowlistedAction_IsReported()
    {
        const string path = "State/Example/ExampleActions.cs";
        SourceFile[] sources =
        [
            new(
                path,
                "namespace Hexalith.FrontComposer.Shell.State.Example; "
                + "public sealed record ExampleAction<T>(T Value);"),
        ];
        Dictionary<string, string[]> exceptions = new(StringComparer.Ordinal)
        {
            [path] = ["ExampleAction"],
        };

        FindOrganizationViolations(sources, exceptions).ShouldContain(
            violation => violation.Contains(path, StringComparison.Ordinal)
                && violation.Contains("non-generic", StringComparison.Ordinal));
    }

    [Fact]
    public void OrganizationGuard_ProductionViolation_ReportsRepositoryRelativePath()
    {
        SourceFile[] sources =
        [
            new(
                "Services/ExpectedOwner.cs",
                "namespace Hexalith.FrontComposer.Shell.Services; public sealed class OtherOwner { }"),
        ];

        FindOrganizationViolations(
            sources,
            new Dictionary<string, string[]>(StringComparer.Ordinal),
            ShellRepositoryPathPrefix).ShouldContain(
                violation => violation.StartsWith(
                    $"{ShellRepositoryPathPrefix}Services/ExpectedOwner.cs:",
                    StringComparison.Ordinal));
    }

    [Fact]
    public void DeclarationManifest_DuplicatePathAndIdentity_AreReported()
    {
        DeclarationPin duplicate = new(
            "Services/Example.cs",
            "Hexalith.FrontComposer.Shell.Services.Example",
            "class",
            "public",
            "public sealed");

        List<string> violations = FindManifestUniquenessViolations([duplicate, duplicate]);

        violations.ShouldContain("duplicate manifest path Services/Example.cs");
        violations.ShouldContain("duplicate manifest identity Hexalith.FrontComposer.Shell.Services.Example");
    }

    [Fact]
    public void OrganizationGuard_PartialDeclarationsInOneFile_AreNotReported()
    {
        SourceFile[] sources =
        [
            new(
                "Services/PartialOwner.cs",
                "namespace Hexalith.FrontComposer.Shell.Services;\n"
                + "public sealed partial class PartialOwner { }\n"
                + "public sealed partial class PartialOwner { }"),
        ];

        FindOrganizationViolations(sources, new Dictionary<string, string[]>(StringComparer.Ordinal))
            .ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Hexalith.FrontComposer.Shell.Services", "public")]
    [InlineData("Hexalith.FrontComposer . @Shell.Services", "public")]
    [InlineData("Hexalith.FrontComposer.Shell.Services", "#if LOCAL\nfile\n#else\npublic\n#endif")]
    public void OrganizationGuard_PartialDeclarationsAcrossHandwrittenFiles_AreReported(
        string secondNamespace, string modifiers)
    {
        string declaration = $"{modifiers}\npartial class PartialOwner {{ }}";
        SourceFile[] sources =
        [
            new("Services/PartialOwner.cs", $"namespace Hexalith.FrontComposer.Shell.Services;\n{declaration}"),
            new("Services/PartialOwner.razor.cs", $"namespace {secondNamespace};\n{declaration}"),
        ];

        List<string> violations = FindOrganizationViolations(
            sources,
            new Dictionary<string, string[]>(StringComparer.Ordinal));

        string violation = violations.ShouldHaveSingleItem();
        violation.ShouldContain("must be declared in one handwritten file");
        violation.ShouldContain("Services/PartialOwner.cs");
        violation.ShouldContain("Services/PartialOwner.razor.cs");
    }

    [Fact]
    public void OrganizationGuard_FileLocalTypesCanShareNamesAcrossFiles()
    {
        const string declaration = "namespace Hexalith.FrontComposer.Shell.Services; file sealed class LocalOwner { }";
        SourceFile[] sources =
        [
            new("Services/LocalOwner.cs", declaration),
            new("Services/LocalOwner.razor.cs", declaration),
        ];

        FindOrganizationViolations(sources, new Dictionary<string, string[]>(StringComparer.Ordinal))
            .ShouldBeEmpty();
    }

    [Theory]
    [InlineData(
        "#if FIRST\npublic sealed partial class PartialOwner { }\n#endif\n"
        + "#if SECOND\npublic sealed partial class PartialOwner { }\n#endif\n"
        + "#if !(FIRST && SECOND)\npublic sealed partial class PartialOwner { }\n#endif")]
    [InlineData(
        "public\n#if FIRST\nsealed\n#endif\npartial class PartialOwner { }\n"
        + "public\n#if !FIRST\nsealed\n#endif\npartial class PartialOwner { }")]
    public void OrganizationGuard_CompatiblePartialDeclarationsCanCoexistInDifferentConfigurations(string declarations)
    {
        SourceFile source = new(
            "Services/PartialOwner.cs",
            "namespace Hexalith.FrontComposer.Shell.Services;\n" + declarations);

        ParseDirectDeclarations(source).ShouldHaveSingleItem();
    }

    [Fact]
    public void OrganizationGuard_SameShapePartialDeclarationsInExclusiveBranches_AreReported()
    {
        SourceFile[] sources =
        [
            new(
                "Services/ConditionalOwner.cs",
                "namespace Hexalith.FrontComposer.Shell.Services;\n"
                + "#if FIRST\npublic sealed partial record ConditionalOwner(string First);\n"
                + "#else\npublic sealed partial record ConditionalOwner(string Second);\n#endif"),
        ];

        AssertSyntheticViolation(sources, "Services/ConditionalOwner.cs", "2 direct declarations");
    }

    [Theory]
    [InlineData("public sealed partial", true)]
    [InlineData("public partialValue", false)]
    [InlineData("public impartial", false)]
    [InlineData("public", false)]
    public void OrganizationGuard_PartialMustBeACompleteModifierToken(string modifiers, bool expected)
    {
        DirectDeclaration declaration = new("Owner.cs", string.Empty, "Owner", "Owner", "class", "public", modifiers, 0, 0);

        IsPartial(declaration).ShouldBe(expected);
    }

    [Fact]
    public void OrganizationGuard_MixedPartialAndNonPartialSameIdentity_AreReported()
    {
        SourceFile[] sources =
        [
            new(
                "Services/MixedOwner.cs",
                "namespace Hexalith.FrontComposer.Shell.Services;\n"
                + "#if FIRST\npublic sealed partial class MixedOwner { }\n"
                + "#else\npublic sealed class MixedOwner { }\n#endif"),
        ];

        AssertSyntheticViolation(sources, "Services/MixedOwner.cs", "2 direct declarations");
    }

    [Fact]
    public void OrganizationGuard_PartialDeclarationsWithDivergentAccessibility_AreReported()
    {
        SourceFile[] sources =
        [
            new(
                "Services/DivergentOwner.cs",
                "namespace Hexalith.FrontComposer.Shell.Services;\n"
                + "#if FIRST\npublic sealed partial class DivergentOwner { }\n"
                + "#else\ninternal sealed partial class DivergentOwner { }\n#endif"),
        ];

        AssertSyntheticViolation(sources, "Services/DivergentOwner.cs", "2 direct declarations");
    }

    [Fact]
    public void RuntimeKind_ClassifiesEveryPinnableDeclarationKind()
    {
        RuntimeKind(typeof(SampleEnum)).ShouldBe("enum");
        RuntimeKind(typeof(SampleDelegate)).ShouldBe("delegate");
        RuntimeKind(typeof(ISampleInterface)).ShouldBe("interface");
        RuntimeKind(typeof(SampleRecord)).ShouldBe("record");
        RuntimeKind(typeof(SampleRecordStruct)).ShouldBe("record struct");
        RuntimeKind(typeof(SampleStruct)).ShouldBe("struct");
        RuntimeKind(typeof(SampleClass)).ShouldBe("class");
    }

    [Fact]
    public void RuntimeKind_ClassDeclaringItsOwnPrintMembers_RemainsClass()
    {
        // This repository hand-writes PrintMembers for redaction (CommandAuthorizationRequest,
        // CommandAuthorizationResource, and the inheritable QueryRequest), so the reference-type
        // branch must key on the unspeakable "<Clone>$" marker rather than that legal identifier.
        RuntimeKind(typeof(SampleClassWithPrintMembers)).ShouldBe("class");
        RuntimeKind(typeof(SampleClassInheritingPrintMembers)).ShouldBe("class");
    }

    [Fact]
    public void RuntimeKind_ValueTypeWithLookalikePrintMembers_RemainsStruct()
    {
        RuntimeKind(typeof(SampleStructWithWrongPrintMembersParameter)).ShouldBe("struct");
        RuntimeKind(typeof(SampleStructWithWrongPrintMembersReturn)).ShouldBe("struct");
    }

    [Fact]
    public void RuntimeKind_UsesRecordEvidenceWhenBothStructKindsDeclareTheirOwnPrintMembers()
    {
        RuntimeKind(typeof(SampleStructWithExactPrintMembers)).ShouldBe("struct");
        RuntimeKind(typeof(SampleRecordStructWithCustomPrintMembers)).ShouldBe("record struct");
    }

    [Fact]
    public void RuntimeKind_RecordStructWithExtraPrintMembersOverload_RemainsRecordStruct()
    {
        RuntimeKind(typeof(SampleRecordStructWithExtraOverload)).ShouldBe("record struct");
    }

    [Fact]
    public void OrganizationGuard_PartialDeclarationsWithDivergentKind_AreReported()
    {
        SourceFile[] sources =
        [
            new(
                "Services/KindOwner.cs",
                "namespace Hexalith.FrontComposer.Shell.Services;\n"
                + "#if FIRST\npublic partial class KindOwner { }\n"
                + "#else\npublic partial record KindOwner { }\n#endif"),
        ];

        AssertSyntheticViolation(sources, "Services/KindOwner.cs", "2 direct declarations");
    }

    [Fact]
    public void OrganizationGuard_PartialDeclarationsWithDivergentModifiers_AreReported()
    {
        SourceFile[] sources =
        [
            new(
                "Services/ModifierOwner.cs",
                "namespace Hexalith.FrontComposer.Shell.Services;\n"
                + "#if FIRST\npublic sealed partial class ModifierOwner { }\n"
                + "#else\npublic partial class ModifierOwner { }\n#endif"),
        ];

        AssertSyntheticViolation(sources, "Services/ModifierOwner.cs", "2 direct declarations");
    }

    [Fact]
    public void OrganizationGuard_SingleDeclarationWithConditionalModifiers_IsNotReported()
    {
        // One physical type whose modifiers are conditionally compiled parses into several
        // dictionary entries at the same SpanStart. It is one declaration, not several.
        SourceFile[] sources =
        [
            new(
                "Services/ConditionalModifierOwner.cs",
                "namespace Hexalith.FrontComposer.Shell.Services;\n"
                + "public\n#if FOO\nsealed\n#endif\npartial class ConditionalModifierOwner { }"),
        ];

        FindOrganizationViolations(sources, new Dictionary<string, string[]>(StringComparer.Ordinal))
            .ShouldBeEmpty();
    }

    [Fact]
    public void OrganizationGuard_ConditionalAttributeOrLeadingModifier_IsOneDeclaration()
    {
        // A member's span starts at its first attribute list, so a conditional attribute —
        // or a conditional modifier written before the accessibility keyword — moves
        // SpanStart. Both are one physical type and neither is partial, so nothing may be
        // reported. Anchoring the span to the identifier is what makes this hold.
        SourceFile[] sources =
        [
            new(
                "Services/AttributeOwner.cs",
                "namespace Hexalith.FrontComposer.Shell.Services;\n"
                + "#if DEBUG\n[System.Obsolete]\n#endif\npublic sealed class AttributeOwner { }"),
            new(
                "Services/LeadingModifierOwner.cs",
                "namespace Hexalith.FrontComposer.Shell.Services;\n"
                + "#if FOO\nsealed\n#endif\npublic class LeadingModifierOwner { }"),
        ];

        FindOrganizationViolations(sources, new Dictionary<string, string[]>(StringComparer.Ordinal))
            .ShouldBeEmpty();
    }

    [Fact]
    public void OrganizationGuard_ConditionalModifierFold_KeepsTheMostSpecificObservedVariant()
    {
        // When adding a modifier produces a real shape, the fold keeps that richer shape.
        SourceFile source = new(
            "Services/ConditionalModifierOwner.cs",
            "namespace Hexalith.FrontComposer.Shell.Services;\n"
            + "public\n#if FOO\nsealed\n#endif\npartial class ConditionalModifierOwner { }");

        DirectDeclaration[] declarations = ParseDirectDeclarations(source);

        declarations.Length.ShouldBe(1);
        declarations[0].Modifiers.ShouldBe("public sealed partial");
    }

    [Theory]
    [InlineData("public", "sealed", "abstract", "public abstract partial")]
    [InlineData("", "public", "internal", "internal partial")]
    public void OrganizationGuard_ExclusiveConditionalModifiers_KeepAnObservedShape(
        string commonModifiers, string first, string second, string expectedModifiers)
    {
        SourceFile source = new(
            "Services/ConditionalModifierOwner.cs",
            "namespace Hexalith.FrontComposer.Shell.Services;\n"
            + $"{commonModifiers}\n#if FIRST\n{first}\n#else\n{second}\n#endif\n"
            + "partial class ConditionalModifierOwner { }");

        DirectDeclaration declaration = ParseDirectDeclarations(source).ShouldHaveSingleItem();
        declaration.Modifiers.ShouldBe(expectedModifiers);
    }

    [Fact]
    public void OrganizationGuard_ActionGroupDrift_IsCollectedAndDoesNotMaskOtherViolations()
    {
        // The identity assertion used to throw from inside the collector, so the first
        // action-group drift aborted the run and hid every later violation — including the
        // count message, which the throw made unreachable.
        SourceFile[] sources =
        [
            new(
                "State/Theme/ThemeActions.cs",
                "namespace Hexalith.FrontComposer.Shell.State.Theme;\n"
                + "public sealed record ThemeHydratingAction;"),
            new(
                "Services/BundleOwner.cs",
                "namespace Hexalith.FrontComposer.Shell.Services;\n"
                + "public sealed class BundleOwner { }\npublic sealed class BundleCompanion { }"),
        ];
        Dictionary<string, string[]> exceptions = new(StringComparer.Ordinal)
        {
            ["State/Theme/ThemeActions.cs"] = ["ThemeChangedAction", "ThemeHydratingAction"],
        };

        List<string> violations = FindOrganizationViolations(sources, exceptions);

        violations.ShouldContain(violation => violation.Contains("found 1", StringComparison.Ordinal));
        violations.ShouldContain(violation => violation.Contains("exact ordered action identity set", StringComparison.Ordinal));
        violations.ShouldContain(violation => violation.Contains("Services/BundleOwner.cs", StringComparison.Ordinal));
    }

    [Fact]
    public void OrganizationGuard_MissingActionGroupExceptionFile_IsReported()
    {
        // The missing-file branch is unreachable on a green production run. Without a
        // synthetic, a typo'd or phantom ActionGroupExceptions entry (and deletion of the
        // missing-file check itself) stays invisible.
        SourceFile[] sources =
        [
            new(
                "Services/BundleOwner.cs",
                "namespace Hexalith.FrontComposer.Shell.Services;\n"
                + "public sealed class BundleOwner { }\npublic sealed class BundleCompanion { }"),
        ];
        Dictionary<string, string[]> exceptions = new(StringComparer.Ordinal)
        {
            ["State/Theme/NonexistentActions.cs"] = ["ThemeChangedAction", "ThemeHydratingAction"],
        };

        List<string> violations = FindOrganizationViolations(sources, exceptions);

        violations.ShouldContain(violation => violation.Contains(
            "exact action-group exception file is missing",
            StringComparison.Ordinal));
        violations.ShouldContain(violation => violation.Contains(
            "Services/BundleOwner.cs",
            StringComparison.Ordinal));
    }

    [Fact]
    public void OrganizationGuard_ThemeChangedActionOutsideThemeActions_MustBeSealed()
    {
        const string path = "State/Example/ExampleActions.cs";
        SourceFile[] sources =
        [
            new(
                path,
                "namespace Hexalith.FrontComposer.Shell.State.Example;\n"
                + "public record ThemeChangedAction;\n"
                + "public sealed record ExampleHydratingAction;"),
        ];
        Dictionary<string, string[]> exceptions = new(StringComparer.Ordinal)
        {
            [path] = ["ThemeChangedAction", "ExampleHydratingAction"],
        };

        FindOrganizationViolations(sources, exceptions).ShouldContain(
            violation => violation.Contains(path, StringComparison.Ordinal)
                && violation.Contains("ThemeChangedAction", StringComparison.Ordinal)
                && violation.Contains("sealed", StringComparison.Ordinal));
    }

    [Fact]
    public void DeclarationManifest_MalformedRow_IsReported()
    {
        // Exercise the live fail-closed call site, not only the helper in isolation —
        // otherwise deleting the shape check inside ParseDeclarationPins leaves this fact green.
        string[] malformed =
        [
            "Services/Example.cs|Hexalith.FrontComposer.Shell.Services.Example|class|public",
            "Services/Example.cs|Hexalith.FrontComposer.Shell.Services.Example|class|public|public sealed|extra",
            "   ",
        ];

        InvalidOperationException exception = Should.Throw<InvalidOperationException>(
            () => ParseDeclarationPins(malformed));

        exception.Message.ShouldContain("exactly 5 pipe-separated fields");
        exception.Message.ShouldContain("must not be whitespace-only");
        FindManifestShapeViolations(malformed).Count.ShouldBe(3);
    }

    private static void AssertSyntheticViolation(
        IReadOnlyList<SourceFile> sources,
        string expectedPath,
        string expectedMessage)
    {
        List<string> violations = FindOrganizationViolations(
            sources,
            new Dictionary<string, string[]>(StringComparer.Ordinal));

        violations.ShouldContain(
            violation => violation.Contains(expectedPath, StringComparison.Ordinal)
                && violation.Contains(expectedMessage, StringComparison.Ordinal),
            customMessage: string.Join(", ", violations));
    }

    private static List<string> FindOrganizationViolations(
        IReadOnlyList<SourceFile> sources,
        IReadOnlyDictionary<string, string[]> actionGroupExceptions,
        string reportPathPrefix = "")
    {
        List<string> violations = [];
        Dictionary<string, DirectDeclaration[]> declarationsByPath = sources.ToDictionary(
            source => source.Path,
            ParseDirectDeclarations,
            StringComparer.Ordinal);

        foreach ((string path, string[] expectedNames) in actionGroupExceptions)
        {
            string reportPath = $"{reportPathPrefix}{path}";
            if (!declarationsByPath.TryGetValue(path, out DirectDeclaration[]? declarations))
            {
                violations.Add($"{reportPath}: exact action-group exception file is missing");
                continue;
            }

            string expectedNamespace = NamespaceFromPath(path);
            if (declarations.Length != expectedNames.Length)
            {
                violations.Add($"{reportPath}: expected {expectedNames.Length} exact action declarations, found {declarations.Length}");
            }

            // Collect, never throw. A throwing assertion here aborted the whole method on
            // the first action-group drift, so one such drift masked every other
            // organization violation in the run and made the count message above
            // unreachable — the only state that would emit it had already thrown.
            string[] actualNames = [.. declarations.Select(declaration => declaration.Name)];
            if (!actualNames.SequenceEqual(expectedNames, StringComparer.Ordinal))
            {
                violations.Add(
                    $"{reportPath}: must retain its exact ordered action identity set, found [{string.Join(", ", actualNames)}]");
            }

            foreach (DirectDeclaration declaration in declarations)
            {
                // ThemeChangedAction is intentionally non-sealed only in ThemeActions.cs
                // (AC3). A name-global special case would let any allowlisted action file
                // host a non-sealed ThemeChangedAction and stay green.
                string expectedModifiers = path == "State/Theme/ThemeActions.cs"
                    && declaration.Name == "ThemeChangedAction"
                        ? "public"
                        : "public sealed";
                if (!declaration.Name.EndsWith("Action", StringComparison.Ordinal)
                    || declaration.Kind != "record"
                    || declaration.Accessibility != "public"
                    || declaration.Modifiers != expectedModifiers
                    || declaration.Arity != 0
                    || declaration.Namespace != expectedNamespace)
                {
                    violations.Add(
                        $"{reportPath}: {declaration.Identity} must be an exact public{(expectedModifiers.Contains("sealed", StringComparison.Ordinal) ? " sealed" : string.Empty)} non-generic top-level record action");
                }
            }
        }

        foreach (SourceFile source in sources)
        {
            string reportPath = $"{reportPathPrefix}{source.Path}";
            if (actionGroupExceptions.ContainsKey(source.Path))
            {
                continue;
            }

            DirectDeclaration[] declarations = declarationsByPath[source.Path];
            if (source.Path == LinkedExceptionGuardPath)
            {
                DirectDeclaration? shell = ResolveLinkedExceptionGuard(source, declarations);
                if (shell is null)
                {
                    violations.Add($"{reportPath}: the same internal ExceptionGuard must switch namespaces only with {CounterSampleSymbol}");
                }
                else
                {
                    declarations = [shell];
                }
            }

            if (declarations.Length > 1)
            {
                violations.Add(
                    $"{reportPath}: found {declarations.Length} direct declarations "
                    + $"({string.Join(", ", declarations.Select(declaration => declaration.Name))}); exactly one is allowed");
                continue;
            }

            if (declarations.Length == 1)
            {
                DirectDeclaration declaration = declarations[0];
                string ownerName = NormalizeOwnerName(source.Path);
                if (!string.Equals(ownerName, declaration.Name, StringComparison.Ordinal))
                {
                    violations.Add(
                        $"{reportPath}: normalized file owner {ownerName} must match direct declaration {declaration.Name}");
                }

                string expectedNamespace = NamespaceFromPath(source.Path);
                if (!string.Equals(expectedNamespace, declaration.Namespace, StringComparison.Ordinal))
                {
                    string actualNamespace = declaration.Namespace.Length == 0 ? "<global>" : declaration.Namespace;
                    violations.Add(
                        $"{reportPath}: declaration namespace {actualNamespace} must match folder namespace {expectedNamespace}");
                }
            }
        }

        // The declaration/file parity rule also applies to partial types. Razor-generated
        // declarations have already been excluded by the caller's source scan.
        foreach (IGrouping<string, DirectDeclaration> group in declarationsByPath.Values
            .SelectMany(declarations => declarations)
            .Where(declaration => !declaration.IsFileLocal)
            .GroupBy(declaration => declaration.Identity, StringComparer.Ordinal))
        {
            string[] paths = [.. group.Select(declaration => declaration.Path).Distinct(StringComparer.Ordinal)
                .OrderBy(path => path, StringComparer.Ordinal)];
            if (paths.Length > 1)
            {
                string locations = string.Join(", ", paths.Select(path => $"{reportPathPrefix}{path}"));
                violations.Add($"{group.Key} must be declared in one handwritten file. Found in {locations}");
            }
        }

        return violations;
    }

    private static DirectDeclaration? ResolveLinkedExceptionGuard(SourceFile source, DirectDeclaration[] declarations)
    {
        // Counter.Web source-links the same internal declaration, at the same identifier span.
        if (declarations.Length != 2 || Array.Find(declarations, declaration =>
            declaration.Identity == $"{ShellNamespace}.Services.ExceptionGuard"
            && declaration is { Kind: "class", Modifiers: "internal static", Arity: 0 }) is not { } shell)
        {
            return null;
        }

        DirectDeclaration sample = shell with { Namespace = "Counter.Web", Identity = "Counter.Web.ExceptionGuard" };
        if (!declarations.Contains(sample))
        {
            return null;
        }

        CSharpParseOptions options = new(LanguageVersion.Latest);
        CompilationUnitSyntax root = CSharpSyntaxTree.ParseText(source.Content, options, source.Path).GetCompilationUnitRoot();
        string[] conditionalSymbols = ReadConditionalSymbols(root);
        if (!conditionalSymbols.Contains(CounterSampleSymbol, StringComparer.Ordinal))
        {
            return null;
        }

        // Test the dependency on the sample flag even when an SDK or configuration flag is also present.
        for (int mask = 0; mask < (1 << conditionalSymbols.Length); mask++)
        {
            string[] symbols = [.. conditionalSymbols.Where((_, index) => (mask & (1 << index)) != 0)];
            CompilationUnitSyntax variant = CSharpSyntaxTree.ParseText(
                source.Content, options.WithPreprocessorSymbols(symbols), source.Path).GetCompilationUnitRoot();
            DirectDeclaration expected = symbols.Contains(CounterSampleSymbol, StringComparer.Ordinal) ? sample : shell;
            if (ReadDirectDeclarations(variant, source.Path) is not [var actual] || actual != expected)
            {
                return null;
            }
        }

        return shell;
    }

    private static SourceFile[] LoadShellSources()
        => LoadShellSources(Path.Combine(FindRepositoryRoot(), "src", ShellAssemblyName));

    private static SourceFile[] LoadShellSources(string shellRoot)
        =>
        [
            .. Directory.EnumerateFiles(shellRoot, "*.cs", SearchOption.AllDirectories)
                .Select(path => (FullPath: path, RelativePath: Normalize(Path.GetRelativePath(shellRoot, path))))
                .Where(path => !IsBuildOutputPath(path.RelativePath))
                .Select(path => new SourceFile(path.RelativePath, File.ReadAllText(path.FullPath)))
                .OrderBy(source => source.Path, StringComparer.Ordinal),
        ];

    private static bool IsBuildOutputPath(string relativePath)
        // The SDK excludes the project-root bin and obj directories from default Compile items.
        => relativePath.StartsWith("bin/", StringComparison.OrdinalIgnoreCase)
            || relativePath.StartsWith("obj/", StringComparison.OrdinalIgnoreCase);

    private static DirectDeclaration[] ParseDirectDeclarations(SourceFile source)
    {
        CSharpParseOptions initialOptions = new(LanguageVersion.Latest);
        CompilationUnitSyntax initialRoot = CSharpSyntaxTree.ParseText(
            source.Content,
            initialOptions,
            source.Path).GetCompilationUnitRoot();
        string[] conditionalSymbols = ReadConditionalSymbols(initialRoot);
        conditionalSymbols.Length.ShouldBeLessThanOrEqualTo(
            8,
            $"{source.Path} has too many conditional symbols for exhaustive organization analysis");

        List<DirectDeclaration[]> configurations = [];
        HashSet<int> activeBranches = [];
        int combinations = 1 << conditionalSymbols.Length;
        for (int mask = 0; mask < combinations; mask++)
        {
            string[] activeSymbols =
            [
                .. conditionalSymbols.Where((_, index) => (mask & (1 << index)) != 0),
            ];
            CompilationUnitSyntax root = mask == 0
                ? initialRoot
                : CSharpSyntaxTree.ParseText(
                    source.Content,
                    initialOptions.WithPreprocessorSymbols(activeSymbols),
                    source.Path).GetCompilationUnitRoot();
            configurations.Add(ReadDirectDeclarations(root, source.Path));
            activeBranches.UnionWith(ReadDirectives(root)
                .OfType<BranchingDirectiveTriviaSyntax>()
                .Where(branch => branch.IsActive && branch.BranchTaken)
                .Select(branch => branch.SpanStart));
        }

        IEnumerable<DirectDeclaration> observed = configurations.SelectMany(declarations => declarations);
        HashSet<(string Identity, int SpanStart)> observedDeclarations =
            [.. observed.Select(declaration => (declaration.Identity, declaration.SpanStart))];
        List<DirectDeclaration[]> isolatedConfigurations = ReadUnreachableConfigurations(
            source, initialRoot, initialOptions, activeBranches);
        IEnumerable<DirectDeclaration> unreachable = isolatedConfigurations.SelectMany(declarations => declarations)
            .Where(declaration => !observedDeclarations.Contains((declaration.Identity, declaration.SpanStart)));

        // Keep an observed shape for each identifier and count it as file-local only
        // if all of its shapes are file-local.
        return
        [
            .. observed.Concat(unreachable)
                .GroupBy(declaration => (declaration.Identity, declaration.SpanStart))
                .Select(group => group
                    .OrderByDescending(declaration => ModifierTokens(declaration).Length)
                    .ThenBy(declaration => declaration.Modifiers, StringComparer.Ordinal)
                    .First() with { IsFileLocal = group.All(declaration => declaration.IsFileLocal) })
                .GroupBy(declaration => declaration.Identity, StringComparer.Ordinal)
                .SelectMany(group => CollapseCompatiblePartialDeclarations(group, configurations, isolatedConfigurations))
                .OrderBy(declaration => declaration.SpanStart),
        ];
    }

    private static string[] ReadConditionalSymbols(CompilationUnitSyntax root)
        =>
        [
            .. root.DescendantTrivia(descendIntoTrivia: true)
                .Select(trivia => trivia.GetStructure())
                .OfType<ConditionalDirectiveTriviaSyntax>()
                .SelectMany(directive => directive.Condition.DescendantTokens())
                .Where(token => token.IsKind(SyntaxKind.IdentifierToken))
                .Select(token => token.ValueText)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(symbol => symbol, StringComparer.Ordinal),
        ];

    private static DirectDeclaration[] ReadDirectDeclarations(CompilationUnitSyntax root, string path)
        => [.. root.DescendantNodes().OfType<MemberDeclarationSyntax>()
            .Where(IsDirectDeclaration)
            .Select(member => CreateDeclaration(path, member))];

    private static string[] ModifierTokens(DirectDeclaration declaration)
        => declaration.Modifiers.Split(' ', StringSplitOptions.RemoveEmptyEntries);

    private static DirectDeclaration[] CollapseCompatiblePartialDeclarations(
        IEnumerable<DirectDeclaration> group,
        List<DirectDeclaration[]> configurations,
        List<DirectDeclaration[]> isolatedConfigurations)
    {
        DirectDeclaration[] members = [.. group];
        if (members.Length > 1
            && Array.TrueForAll(members, IsPartial)
            && members.DistinctBy(
                declaration => (declaration.Kind, declaration.Accessibility, declaration.Modifiers))
                .Count() == 1
            && PartialDeclarationsCanCoexist(members, configurations, isolatedConfigurations))
        {
            return [members.MinBy(declaration => declaration.SpanStart)! with
            {
                IsFileLocal = Array.TrueForAll(members, declaration => declaration.IsFileLocal),
            }];
        }

        return members;
    }

    private static bool PartialDeclarationsCanCoexist(
        DirectDeclaration[] members,
        List<DirectDeclaration[]> configurations,
        List<DirectDeclaration[]> isolatedConfigurations)
    {
        // Independent partial fragments can be optional. If both appear in real parses,
        // only a real parse can establish that they are present together.
        for (int left = 0; left < members.Length; left++)
        {
            DirectDeclaration first = members[left];
            for (int right = left + 1; right < members.Length; right++)
            {
                DirectDeclaration second = members[right];
                if (configurations.Exists(configuration =>
                    HasDeclaration(configuration, first) && HasDeclaration(configuration, second)))
                {
                    continue;
                }

                if ((configurations.Exists(configuration => HasDeclaration(configuration, first))
                    && configurations.Exists(configuration => HasDeclaration(configuration, second)))
                    || !isolatedConfigurations.Exists(configuration =>
                        HasDeclaration(configuration, first) && HasDeclaration(configuration, second)))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool HasDeclaration(DirectDeclaration[] configuration, DirectDeclaration candidate)
        => Array.Exists(configuration, declaration => declaration.SpanStart == candidate.SpanStart
            && declaration.Identity == candidate.Identity);

    private static bool IsPartial(DirectDeclaration declaration)
        => ModifierTokens(declaration).Contains("partial", StringComparer.Ordinal);

    private static IEnumerable<DirectiveTriviaSyntax> ReadDirectives(CompilationUnitSyntax root)
        => root.DescendantTrivia(descendIntoTrivia: true)
            .Select(trivia => trivia.GetStructure())
            .OfType<DirectiveTriviaSyntax>();

    private static List<DirectDeclaration[]> ReadUnreachableConfigurations(
        SourceFile source,
        CompilationUnitSyntax initialRoot,
        CSharpParseOptions options,
        HashSet<int> activeBranches)
    {
        List<DirectDeclaration[]> configurations = [];
        Stack<BranchingDirectiveTriviaSyntax> branchPath = new();
        foreach (DirectiveTriviaSyntax directive in ReadDirectives(initialRoot))
        {
            if (directive is ElifDirectiveTriviaSyntax or ElseDirectiveTriviaSyntax or EndIfDirectiveTriviaSyntax)
            {
                _ = branchPath.Pop();
            }

            if (directive is not BranchingDirectiveTriviaSyntax branch)
            {
                continue;
            }

            branchPath.Push(branch);
            if (activeBranches.Contains(branch.SpanStart))
            {
                continue;
            }

            // Mask only the competing arms of this branch and its enclosing branches.
            // This keeps the selected arm's namespace and braces intact at original offsets.
            char[] isolated = source.Content.ToCharArray();
            foreach (BranchingDirectiveTriviaSyntax selected in branchPath)
            {
                List<DirectiveTriviaSyntax> related = selected.GetRelatedDirectives();
                int index = related.FindIndex(candidate => candidate.SpanStart == selected.SpanStart);
                BlankRange(isolated, related[0].FullSpan.Start, selected.FullSpan.End);
                BlankRange(isolated, related[index + 1].FullSpan.Start, related[^1].FullSpan.End);
            }

            CompilationUnitSyntax root = CSharpSyntaxTree.ParseText(new string(isolated), options, source.Path)
                .GetCompilationUnitRoot();
            configurations.Add(ReadDirectDeclarations(root, source.Path));
        }

        return configurations;
    }

    private static void BlankRange(char[] content, int start, int end)
    {
        for (int index = start; index < end; index++)
        {
            if (content[index] is not ('\r' or '\n'))
            {
                content[index] = ' ';
            }
        }
    }

    private static bool IsDirectDeclaration(MemberDeclarationSyntax member)
        => member is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax
            && member.Parent is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax;

    private static DirectDeclaration CreateDeclaration(string path, MemberDeclarationSyntax member)
    {
        SyntaxTokenList modifiers;
        string name;
        string kind;

        // Anchor the span to the identifier, not to the member start. A member's span
        // begins at its first attribute list, so a conditionally compiled attribute — or a
        // leading modifier, as in `#if FOO sealed #endif public partial class C` — moves
        // SpanStart and splits one physical declaration into two rows the per-SpanStart
        // fold can no longer merge, reporting "2 direct declarations" for a single legal
        // type. An identifier cannot be conditionally compiled without changing identity,
        // so it is the stable anchor. Genuinely distinct conditional declarations of the
        // same identity still sit at different identifier positions and stay separate rows.
        int spanStart = member switch
        {
            BaseTypeDeclarationSyntax typeDeclaration => typeDeclaration.Identifier.SpanStart,
            DelegateDeclarationSyntax delegateDeclaration => delegateDeclaration.Identifier.SpanStart,
            _ => member.SpanStart,
        };
        switch (member)
        {
            case RecordDeclarationSyntax record:
                modifiers = record.Modifiers;
                name = record.Identifier.ValueText;
                kind = record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) ? "record struct" : "record";
                break;
            case ClassDeclarationSyntax @class:
                modifiers = @class.Modifiers;
                name = @class.Identifier.ValueText;
                kind = "class";
                break;
            case InterfaceDeclarationSyntax @interface:
                modifiers = @interface.Modifiers;
                name = @interface.Identifier.ValueText;
                kind = "interface";
                break;
            case StructDeclarationSyntax @struct:
                modifiers = @struct.Modifiers;
                name = @struct.Identifier.ValueText;
                kind = "struct";
                break;
            case EnumDeclarationSyntax @enum:
                modifiers = @enum.Modifiers;
                name = @enum.Identifier.ValueText;
                kind = "enum";
                break;
            case DelegateDeclarationSyntax @delegate:
                modifiers = @delegate.Modifiers;
                name = @delegate.Identifier.ValueText;
                kind = "delegate";
                break;
            default:
                throw new InvalidOperationException($"Unsupported direct declaration in {path}: {member.Kind()}");
        }

        string @namespace = string.Join(
            '.',
            member.Ancestors()
                .OfType<BaseNamespaceDeclarationSyntax>()
                .Reverse()
                .SelectMany(declaration => declaration.Name.DescendantTokens())
                .Where(token => token.IsKind(SyntaxKind.IdentifierToken))
                .Select(token => token.ValueText));
        string modifierText = string.Join(' ', modifiers.Select(modifier => modifier.ValueText));
        string accessibility = modifiers.Any(SyntaxKind.PublicKeyword) ? "public" : "internal";
        int arity = member switch
        {
            TypeDeclarationSyntax type => type.TypeParameterList?.Parameters.Count ?? 0,
            DelegateDeclarationSyntax @delegate => @delegate.TypeParameterList?.Parameters.Count ?? 0,
            _ => 0,
        };
        string metadataName = arity == 0 ? name : $"{name}`{arity}";
        return new(
            path,
            @namespace,
            name,
            string.IsNullOrEmpty(@namespace) ? metadataName : $"{@namespace}.{metadataName}",
            kind,
            accessibility,
            modifierText,
            arity,
            spanStart,
            modifiers.Any(SyntaxKind.FileKeyword));
    }

    private static List<string> FindManifestUniquenessViolations(IReadOnlyList<DeclarationPin> pins)
    {
        List<string> violations = [];
        violations.AddRange(
            pins.GroupBy(pin => pin.Path, StringComparer.Ordinal)
                .Where(group => group.Count() > 1)
                .Select(group => $"duplicate manifest path {group.Key}"));
        violations.AddRange(
            pins.GroupBy(pin => pin.Identity, StringComparer.Ordinal)
                .Where(group => group.Count() > 1)
                .Select(group => $"duplicate manifest identity {group.Key}"));
        return violations;
    }

    private static List<string> FindManifestShapeViolations(IEnumerable<string> lines)
    {
        List<string> violations = [];
        foreach (string line in lines)
        {
            string trimmed = line.Trim();
            if (trimmed.Length == 0)
            {
                // Whitespace-only rows must not fall through to index-based pin construction.
                if (line.Length > 0)
                {
                    violations.Add("manifest row must not be whitespace-only");
                }

                continue;
            }

            string[] parts = trimmed.Split('|');
            if (parts.Length != 5)
            {
                violations.Add(
                    $"manifest row must have exactly 5 pipe-separated fields: {trimmed}");
            }
        }

        return violations;
    }

    private static string ManifestChecksum()
    {
        // Normalize line endings so the seal survives CRLF/LF checkout differences and
        // pins the manifest's content rather than its encoding.
        string normalized = TargetDeclarationManifest.Replace("\r\n", "\n", StringComparison.Ordinal);
        byte[] hash = System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
        return Convert.ToHexStringLower(hash);
    }

    private static DeclarationPin[] ParseDeclarationPins()
        => ParseDeclarationPins(TargetDeclarationManifest.Split('\n', StringSplitOptions.RemoveEmptyEntries));

    private static DeclarationPin[] ParseDeclarationPins(IEnumerable<string> lines)
    {
        string[] material = [.. lines];
        List<string> shapeViolations = FindManifestShapeViolations(material);
        if (shapeViolations.Count > 0)
        {
            throw new InvalidOperationException(string.Join("; ", shapeViolations));
        }

        return
        [
            .. material
                .Select(line => line.Trim())
                .Where(trimmed => trimmed.Length > 0)
                .Select(trimmed => trimmed.Split('|'))
                .Select(parts => new DeclarationPin(parts[0], parts[1], parts[2], parts[3], parts[4])),
        ];
    }
    private static string RuntimeKind(Type type)
    {
        if (type.IsEnum)
        {
            return "enum";
        }

        if (typeof(Delegate).IsAssignableFrom(type))
        {
            return "delegate";
        }

        if (type.IsInterface)
        {
            return "interface";
        }

        // Record classes expose the compiler's reserved clone method. Record structs
        // synthesize an equality operator even when they supply their own PrintMembers.
        return type.IsValueType
            ? DeclaresSynthesizedEqualityOperator(type) ? "record struct" : "struct"
            : type.GetMethod("<Clone>$") is not null ? "record" : "class";
    }

    private static bool DeclaresSynthesizedEqualityOperator(Type type)
        => type.GetMethod(
            "op_Equality",
            BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly,
            binder: null,
            [type, type],
            modifiers: null)?.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false) == true;

    private static string NormalizeOwnerName(string path)
    {
        string owner = Path.GetFileNameWithoutExtension(path);
        return owner.EndsWith(".razor", StringComparison.Ordinal) ? owner[..^".razor".Length] : owner;
    }

    private static string NamespaceFromPath(string path)
    {
        string? directory = Path.GetDirectoryName(path);
        return string.IsNullOrEmpty(directory)
            ? ShellNamespace
            : $"{ShellNamespace}.{Normalize(directory).Replace('/', '.')}";
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Hexalith.FrontComposer.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    private static string Normalize(string path) => path.Replace('\\', '/');

    private sealed record SourceFile(string Path, string Content);

    private sealed record DirectDeclaration(
        string Path,
        string Namespace,
        string Name,
        string Identity,
        string Kind,
        string Accessibility,
        string Modifiers,
        int Arity,
        int SpanStart,
        bool IsFileLocal = false);

    private sealed record DeclarationPin(
        string Path,
        string Identity,
        string Kind,
        string Accessibility,
        string Modifiers);

    // Fixtures for RuntimeKind. The pinned manifest contains no delegate and no plain struct, so
    // without these the classifier's delegate and struct branches would never execute.
    private delegate void SampleDelegate(string value);

    private enum SampleEnum
    {
        None = 0,
    }

    private interface ISampleInterface;

    private sealed record SampleRecord(string Value);

    private readonly record struct SampleRecordStruct(string Value);

    private readonly struct SampleStruct
    {
        public int Value { get; }
    }

    private sealed class SampleClass;

    private class SampleClassWithPrintMembers
    {
        protected virtual bool PrintMembers(StringBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);
            return false;
        }
    }

    private sealed class SampleClassInheritingPrintMembers : SampleClassWithPrintMembers;

    private readonly struct SampleStructWithWrongPrintMembersParameter
    {
        public int Value { get; }

        public bool PrintMembers(string builder) => builder?.Length == Value;
    }

    private readonly struct SampleStructWithWrongPrintMembersReturn
    {
        public int Value { get; }

        public void PrintMembers(StringBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);
            builder.Append(Value);
        }
    }

    private readonly struct SampleStructWithExactPrintMembers(int value) : IEquatable<SampleStructWithExactPrintMembers>
    {
        private int Value { get; } = value;

        public static bool operator ==(SampleStructWithExactPrintMembers left, SampleStructWithExactPrintMembers right)
            => left.Equals(right);

        public static bool operator !=(SampleStructWithExactPrintMembers left, SampleStructWithExactPrintMembers right)
            => !left.Equals(right);

        public bool Equals(SampleStructWithExactPrintMembers other) => Value == other.Value;

        public override bool Equals(object? obj) => obj is SampleStructWithExactPrintMembers other && Equals(other);

        public override int GetHashCode() => Value;

        public bool PrintMembers(StringBuilder builder) => builder.Append(Value).Length > 0;
    }

    private readonly record struct SampleRecordStructWithCustomPrintMembers(int Value)
    {
        private bool PrintMembers(StringBuilder builder) => builder.Append(Value).Length > 0;
    }

    private readonly record struct SampleRecordStructWithExtraOverload(string Value)
    {
        public bool PrintMembers(string other) => string.Equals(other, Value, StringComparison.Ordinal);
    }

    private const string TargetDeclarationManifest = """
Components/Badges/OptimisticBadgeState.cs|Hexalith.FrontComposer.Shell.Components.Badges.OptimisticBadgeState|enum|public|public
Components/Badges/FcDesaturatedBadge.razor.cs|Hexalith.FrontComposer.Shell.Components.Badges.FcDesaturatedBadge|class|public|public partial
Components/DataGrid/FcColumnPrioritizer.razor.cs|Hexalith.FrontComposer.Shell.Components.DataGrid.FcColumnPrioritizer|class|public|public partial
Components/DataGrid/ColumnDescriptor.cs|Hexalith.FrontComposer.Shell.Components.DataGrid.ColumnDescriptor|record|public|public sealed
Components/DataGrid/ColumnVisibilityContext.cs|Hexalith.FrontComposer.Shell.Components.DataGrid.ColumnVisibilityContext|class|public|public sealed
Components/Home/FcHomeDirectory.razor.cs|Hexalith.FrontComposer.Shell.Components.Home.FcHomeDirectory|class|public|public partial
Components/Home/HomeCardModel.cs|Hexalith.FrontComposer.Shell.Components.Home.HomeCardModel|record|public|public sealed
Components/Home/HomeProjectionRow.cs|Hexalith.FrontComposer.Shell.Components.Home.HomeProjectionRow|record|public|public sealed
Components/Lifecycle/LifecycleTimerPhase.cs|Hexalith.FrontComposer.Shell.Components.Lifecycle.LifecycleTimerPhase|enum|public|public
Components/Lifecycle/LifecycleUiState.cs|Hexalith.FrontComposer.Shell.Components.Lifecycle.LifecycleUiState|record|public|public sealed
Extensions/FrontComposerBootstrapStage.cs|Hexalith.FrontComposer.Shell.Extensions.FrontComposerBootstrapStage|enum|internal|internal
Extensions/IFrontComposerBootstrapMarker.cs|Hexalith.FrontComposer.Shell.Extensions.IFrontComposerBootstrapMarker|interface|internal|internal
Extensions/QuickstartBootstrapMarker.cs|Hexalith.FrontComposer.Shell.Extensions.QuickstartBootstrapMarker|record|internal|internal sealed
Extensions/DomainBootstrapMarker.cs|Hexalith.FrontComposer.Shell.Extensions.DomainBootstrapMarker|record|internal|internal sealed
Extensions/EventStoreBootstrapMarker.cs|Hexalith.FrontComposer.Shell.Extensions.EventStoreBootstrapMarker|record|internal|internal sealed
Infrastructure/EventStore/EventStoreResponseClassifier.cs|Hexalith.FrontComposer.Shell.Infrastructure.EventStore.EventStoreResponseClassifier|class|public|public sealed
Infrastructure/EventStore/EventStoreCommandClassification.cs|Hexalith.FrontComposer.Shell.Infrastructure.EventStore.EventStoreCommandClassification|record|public|public sealed
Infrastructure/EventStore/EventStoreQueryClassification.cs|Hexalith.FrontComposer.Shell.Infrastructure.EventStore.EventStoreQueryClassification|record|public|public sealed
Infrastructure/EventStore/QueryClassificationOutcome.cs|Hexalith.FrontComposer.Shell.Infrastructure.EventStore.QueryClassificationOutcome|enum|public|public
Infrastructure/EventStore/IProjectionHubConnection.cs|Hexalith.FrontComposer.Shell.Infrastructure.EventStore.IProjectionHubConnection|interface|internal|internal
Infrastructure/EventStore/IProjectionHubConnectionFactory.cs|Hexalith.FrontComposer.Shell.Infrastructure.EventStore.IProjectionHubConnectionFactory|interface|internal|internal
Infrastructure/EventStore/ProjectionHubConnectionState.cs|Hexalith.FrontComposer.Shell.Infrastructure.EventStore.ProjectionHubConnectionState|enum|internal|internal
Infrastructure/EventStore/ProjectionHubConnectionStateChanged.cs|Hexalith.FrontComposer.Shell.Infrastructure.EventStore.ProjectionHubConnectionStateChanged|record|internal|internal sealed
Infrastructure/Storage/LocalStorageService.cs|Hexalith.FrontComposer.Shell.Infrastructure.Storage.LocalStorageService|class|public|public sealed
Infrastructure/Storage/PendingWrite.cs|Hexalith.FrontComposer.Shell.Infrastructure.Storage.PendingWrite|record struct|internal|internal readonly
Options/FrontComposerAuthenticationOptions.cs|Hexalith.FrontComposer.Shell.Options.FrontComposerAuthenticationOptions|class|public|public sealed
Options/FrontComposerAuthenticationProviderKind.cs|Hexalith.FrontComposer.Shell.Options.FrontComposerAuthenticationProviderKind|enum|public|public
Options/FrontComposerOpenIdConnectOptions.cs|Hexalith.FrontComposer.Shell.Options.FrontComposerOpenIdConnectOptions|class|public|public sealed
Options/FrontComposerSaml2Options.cs|Hexalith.FrontComposer.Shell.Options.FrontComposerSaml2Options|class|public|public sealed
Options/FrontComposerGitHubOAuthOptions.cs|Hexalith.FrontComposer.Shell.Options.FrontComposerGitHubOAuthOptions|class|public|public sealed
Options/FrontComposerCustomBrokeredOptions.cs|Hexalith.FrontComposer.Shell.Options.FrontComposerCustomBrokeredOptions|class|public|public sealed
Options/FrontComposerAuthRedirectOptions.cs|Hexalith.FrontComposer.Shell.Options.FrontComposerAuthRedirectOptions|class|public|public sealed
Options/FrontComposerAuthCookieOptions.cs|Hexalith.FrontComposer.Shell.Options.FrontComposerAuthCookieOptions|class|public|public sealed
Options/FrontComposerTokenRelayOptions.cs|Hexalith.FrontComposer.Shell.Options.FrontComposerTokenRelayOptions|class|public|public sealed
Services/Auth/FrontComposerClaimExtractor.cs|Hexalith.FrontComposer.Shell.Services.Auth.FrontComposerClaimExtractor|class|internal|internal static
Services/Auth/FrontComposerClaimExtractionResult.cs|Hexalith.FrontComposer.Shell.Services.Auth.FrontComposerClaimExtractionResult|record|internal|internal sealed
Services/Auth/FrontComposerUserTokenStore.cs|Hexalith.FrontComposer.Shell.Services.Auth.FrontComposerUserTokenStore|class|public|public sealed
Services/Auth/CircuitServicesAccessor.cs|Hexalith.FrontComposer.Shell.Services.Auth.CircuitServicesAccessor|class|public|public sealed
Services/Auth/FrontComposerCircuitServicesHandler.cs|Hexalith.FrontComposer.Shell.Services.Auth.FrontComposerCircuitServicesHandler|class|public|public sealed
Services/Auth/FrontComposerGatewayAuthorizationHandler.cs|Hexalith.FrontComposer.Shell.Services.Auth.FrontComposerGatewayAuthorizationHandler|class|public|public sealed
Services/Authorization/CommandAuthorizationDecisionKind.cs|Hexalith.FrontComposer.Shell.Services.Authorization.CommandAuthorizationDecisionKind|enum|public|public
Services/Authorization/CommandAuthorizationReason.cs|Hexalith.FrontComposer.Shell.Services.Authorization.CommandAuthorizationReason|enum|public|public
Services/Authorization/CommandAuthorizationSurface.cs|Hexalith.FrontComposer.Shell.Services.Authorization.CommandAuthorizationSurface|enum|public|public
Services/Authorization/CommandAuthorizationRequest.cs|Hexalith.FrontComposer.Shell.Services.Authorization.CommandAuthorizationRequest|record|public|public sealed
Services/Authorization/CommandAuthorizationResource.cs|Hexalith.FrontComposer.Shell.Services.Authorization.CommandAuthorizationResource|record|public|public sealed
Services/Authorization/CommandAuthorizationDecision.cs|Hexalith.FrontComposer.Shell.Services.Authorization.CommandAuthorizationDecision|record|public|public sealed
Services/Feedback/ICommandFeedbackPublisher.cs|Hexalith.FrontComposer.Shell.Services.Feedback.ICommandFeedbackPublisher|interface|public|public
Services/Feedback/CommandFeedbackWarning.cs|Hexalith.FrontComposer.Shell.Services.Feedback.CommandFeedbackWarning|record|public|public sealed
Services/IEmptyStateCtaResolver.cs|Hexalith.FrontComposer.Shell.Services.IEmptyStateCtaResolver|interface|public|public
Services/EmptyStateCta.cs|Hexalith.FrontComposer.Shell.Services.EmptyStateCta|record|public|public sealed
Services/IExpandInRowJSModule.cs|Hexalith.FrontComposer.Shell.Services.IExpandInRowJSModule|interface|public|public
Services/ExpandInRowJSModule.cs|Hexalith.FrontComposer.Shell.Services.ExpandInRowJSModule|class|public|public sealed
State/CapabilityDiscovery/CapabilityDiscoveryHydrationState.cs|Hexalith.FrontComposer.Shell.State.CapabilityDiscovery.CapabilityDiscoveryHydrationState|enum|public|public
State/CapabilityDiscovery/FrontComposerCapabilityDiscoveryState.cs|Hexalith.FrontComposer.Shell.State.CapabilityDiscovery.FrontComposerCapabilityDiscoveryState|record|public|public sealed
State/CommandPalette/PaletteResultCategory.cs|Hexalith.FrontComposer.Shell.State.CommandPalette.PaletteResultCategory|enum|public|public
State/CommandPalette/PaletteLoadState.cs|Hexalith.FrontComposer.Shell.State.CommandPalette.PaletteLoadState|enum|public|public
State/CommandPalette/PaletteResult.cs|Hexalith.FrontComposer.Shell.State.CommandPalette.PaletteResult|record|public|public sealed
State/DataGridNavigation/IProjectionPageLoader.cs|Hexalith.FrontComposer.Shell.State.DataGridNavigation.IProjectionPageLoader|interface|public|public
State/DataGridNavigation/ProjectionPageResult.cs|Hexalith.FrontComposer.Shell.State.DataGridNavigation.ProjectionPageResult|record|public|public sealed
State/DataGridNavigation/NullProjectionPageLoader.cs|Hexalith.FrontComposer.Shell.State.DataGridNavigation.NullProjectionPageLoader|class|public|public sealed
State/DataGridNavigation/LoadedPageReducers.cs|Hexalith.FrontComposer.Shell.State.DataGridNavigation.LoadedPageReducers|class|public|public sealed
State/DataGridNavigation/VirtualizationViewStateReducers.cs|Hexalith.FrontComposer.Shell.State.DataGridNavigation.VirtualizationViewStateReducers|class|public|public static
State/PendingCommands/ICommandExecutionAdmissionGate.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.ICommandExecutionAdmissionGate|interface|public|public
State/PendingCommands/CommandExecutionAdmissionRequest.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.CommandExecutionAdmissionRequest|record|public|public sealed
State/PendingCommands/CommandExecutionAdmissionDenialReason.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.CommandExecutionAdmissionDenialReason|enum|public|public
State/PendingCommands/CommandExecutionAdmission.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.CommandExecutionAdmission|class|public|public sealed
State/PendingCommands/ICommandExecutionAdmissionReleaser.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.ICommandExecutionAdmissionReleaser|interface|internal|internal
State/PendingCommands/NewItemIndicatorEntry.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.NewItemIndicatorEntry|record|public|public sealed
State/PendingCommands/INewItemIndicatorStateService.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.INewItemIndicatorStateService|interface|public|public
State/PendingCommands/NewItemIndicatorStateService.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.NewItemIndicatorStateService|class|public|public sealed
State/PendingCommands/PendingCommandRegistration.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.PendingCommandRegistration|record|public|public sealed
State/PendingCommands/PendingCommandStatus.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.PendingCommandStatus|enum|public|public
State/PendingCommands/PendingCommandTerminalOutcome.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.PendingCommandTerminalOutcome|enum|public|public
State/PendingCommands/PendingCommandRegistrationStatus.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.PendingCommandRegistrationStatus|enum|public|public
State/PendingCommands/PendingCommandResolutionStatus.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.PendingCommandResolutionStatus|enum|public|public
State/PendingCommands/PendingCommandEntry.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.PendingCommandEntry|record|public|public sealed
State/PendingCommands/PendingCommandRegistrationResult.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.PendingCommandRegistrationResult|record|public|public sealed
State/PendingCommands/PendingCommandTerminalObservation.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.PendingCommandTerminalObservation|record|public|public sealed
State/PendingCommands/PendingCommandResolutionResult.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.PendingCommandResolutionResult|record|public|public sealed
State/PendingCommands/PendingCommandOutcomeSource.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.PendingCommandOutcomeSource|enum|public|public
State/PendingCommands/PendingCommandOutcomeResolutionStatus.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.PendingCommandOutcomeResolutionStatus|enum|public|public
State/PendingCommands/PendingCommandOutcomeObservation.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.PendingCommandOutcomeObservation|record|public|public sealed
State/PendingCommands/PendingCommandOutcomeResolutionResult.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.PendingCommandOutcomeResolutionResult|record|public|public sealed
State/PendingCommands/IPendingCommandOutcomeResolver.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.IPendingCommandOutcomeResolver|interface|public|public
State/PendingCommands/PendingCommandOutcomeResolver.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.PendingCommandOutcomeResolver|class|public|public sealed
State/PendingCommands/IPendingCommandStatusQuery.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.IPendingCommandStatusQuery|interface|public|public
State/PendingCommands/NullPendingCommandStatusQuery.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.NullPendingCommandStatusQuery|class|public|public sealed
State/PendingCommands/IPendingCommandPollingCoordinator.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.IPendingCommandPollingCoordinator|interface|public|public
State/PendingCommands/PendingCommandPollingCoordinator.cs|Hexalith.FrontComposer.Shell.State.PendingCommands.PendingCommandPollingCoordinator|class|public|public sealed
State/ProjectionConnection/ProjectionConnectionStatus.cs|Hexalith.FrontComposer.Shell.State.ProjectionConnection.ProjectionConnectionStatus|enum|public|public
State/ProjectionConnection/ProjectionConnectionSnapshot.cs|Hexalith.FrontComposer.Shell.State.ProjectionConnection.ProjectionConnectionSnapshot|record|public|public sealed
State/ProjectionConnection/ProjectionConnectionTransition.cs|Hexalith.FrontComposer.Shell.State.ProjectionConnection.ProjectionConnectionTransition|record|public|public sealed
State/ProjectionConnection/IProjectionConnectionState.cs|Hexalith.FrontComposer.Shell.State.ProjectionConnection.IProjectionConnectionState|interface|public|public
State/ProjectionConnection/ProjectionConnectionStateService.cs|Hexalith.FrontComposer.Shell.State.ProjectionConnection.ProjectionConnectionStateService|class|public|public sealed
State/ProjectionConnection/ProjectionFallbackLane.cs|Hexalith.FrontComposer.Shell.State.ProjectionConnection.ProjectionFallbackLane|record|public|public sealed
State/ProjectionConnection/ProjectionFallbackLaneRefreshOutcome.cs|Hexalith.FrontComposer.Shell.State.ProjectionConnection.ProjectionFallbackLaneRefreshOutcome|enum|public|public
State/ProjectionConnection/ProjectionFallbackGroupKey.cs|Hexalith.FrontComposer.Shell.State.ProjectionConnection.ProjectionFallbackGroupKey|record struct|public|public readonly
State/ProjectionConnection/IProjectionFallbackRefreshScheduler.cs|Hexalith.FrontComposer.Shell.State.ProjectionConnection.IProjectionFallbackRefreshScheduler|interface|public|public
State/ProjectionConnection/ProjectionReconciliationRefreshResult.cs|Hexalith.FrontComposer.Shell.State.ProjectionConnection.ProjectionReconciliationRefreshResult|record|public|public sealed
State/ReconnectionReconciliation/ReconciliationSweepState.cs|Hexalith.FrontComposer.Shell.State.ReconnectionReconciliation.ReconciliationSweepState|record|public|public sealed
State/ReconnectionReconciliation/ReconciliationSweepMarker.cs|Hexalith.FrontComposer.Shell.State.ReconnectionReconciliation.ReconciliationSweepMarker|record|public|public sealed
State/ReconnectionReconciliation/MarkReconciliationSweepAction.cs|Hexalith.FrontComposer.Shell.State.ReconnectionReconciliation.MarkReconciliationSweepAction|record|public|public sealed
State/ReconnectionReconciliation/ClearExpiredReconciliationSweepsAction.cs|Hexalith.FrontComposer.Shell.State.ReconnectionReconciliation.ClearExpiredReconciliationSweepsAction|record|public|public sealed
State/ReconnectionReconciliation/ReconciliationSweepFeature.cs|Hexalith.FrontComposer.Shell.State.ReconnectionReconciliation.ReconciliationSweepFeature|class|public|public sealed
State/ReconnectionReconciliation/ReconciliationSweepReducers.cs|Hexalith.FrontComposer.Shell.State.ReconnectionReconciliation.ReconciliationSweepReducers|class|public|public static
State/ReconnectionReconciliation/IReconnectionReconciliationCoordinator.cs|Hexalith.FrontComposer.Shell.State.ReconnectionReconciliation.IReconnectionReconciliationCoordinator|interface|public|public
State/ReconnectionReconciliation/ReconnectionReconciliationCoordinator.cs|Hexalith.FrontComposer.Shell.State.ReconnectionReconciliation.ReconnectionReconciliationCoordinator|class|public|public sealed
State/ReconnectionReconciliation/ReconnectionReconciliationStatus.cs|Hexalith.FrontComposer.Shell.State.ReconnectionReconciliation.ReconnectionReconciliationStatus|enum|public|public
State/ReconnectionReconciliation/ReconnectionReconciliationSnapshot.cs|Hexalith.FrontComposer.Shell.State.ReconnectionReconciliation.ReconnectionReconciliationSnapshot|record|public|public sealed
State/ReconnectionReconciliation/IReconnectionReconciliationState.cs|Hexalith.FrontComposer.Shell.State.ReconnectionReconciliation.IReconnectionReconciliationState|interface|public|public
State/ReconnectionReconciliation/ReconnectionReconciliationStateService.cs|Hexalith.FrontComposer.Shell.State.ReconnectionReconciliation.ReconnectionReconciliationStateService|class|public|public sealed
""";
}
