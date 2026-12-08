using System.Text.RegularExpressions;

using Hexalith.FrontComposer.Contracts.Diagnostics;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Governance;

/// <summary>Guards the production use of current diagnostic identifiers.</summary>
public sealed partial class DiagnosticIdentifierGovernanceTests
{
    private const string CompatibilityAliasDeclarationPath =
        "src/Hexalith.FrontComposer.Contracts/Diagnostics/FcDiagnosticIds.cs";

    private const string ObsoleteAlias = "HFC2106_ThemeHydrationEmpty";

    /// <summary>Checks production and sample sources for the retired diagnostic constant.</summary>
    [Fact]
    [Trait("Category", "Governance")]
    public void ProductionSourcesUsePreferredHfc2106Identifier()
    {
        string root = CiGovernanceTests.RepositoryRoot();
        List<string> references = [];
        int compatibilityAliasDeclarationCount = 0;

        foreach (string directory in new[] { "src", "samples" })
        {
            foreach (string path in Directory.EnumerateFiles(Path.Combine(root, directory), "*", SearchOption.AllDirectories))
            {
                string relativePath = Path.GetRelativePath(root, path).Replace('\\', '/');
                string extension = Path.GetExtension(relativePath);
                bool isRazor = extension.Equals(".razor", StringComparison.OrdinalIgnoreCase);
                if ((!isRazor && !extension.Equals(".cs", StringComparison.OrdinalIgnoreCase))
                    || relativePath.Split('/').Any(static part =>
                        part.Equals("bin", StringComparison.OrdinalIgnoreCase) || part.Equals("obj", StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                bool isDeclarationFile = relativePath.Equals(CompatibilityAliasDeclarationPath, StringComparison.Ordinal);
                SourceText source = SourceText.From(File.ReadAllText(path));
                List<int> disallowed = FindObsoleteAliasOccurrences(source, isRazor, isDeclarationFile, out int permittedDeclarations);
                foreach (int position in disallowed)
                {
                    int line = source.Lines.GetLineFromPosition(position).LineNumber + 1;
                    references.Add($"{relativePath}:{line}");
                }

                compatibilityAliasDeclarationCount += permittedDeclarations;
            }
        }

        compatibilityAliasDeclarationCount.ShouldBe(
            1,
            $"Expected exactly one compatibility alias declaration of {ObsoleteAlias} in {CompatibilityAliasDeclarationPath}.");
        references.ShouldBeEmpty(
            $"Use {nameof(FcDiagnosticIds)}.{nameof(FcDiagnosticIds.HFC2106_PreferenceHydrationFallback)} in production. Disallowed occurrences of {ObsoleteAlias}: {string.Join(", ", references)}");
    }

    /// <summary>Checks syntax recognition for qualified, unqualified, suppressed, redeclared, and component occurrences.</summary>
    /// <param name="text">The source specimen.</param>
    /// <param name="isRazor">Whether the specimen is a Razor component.</param>
    /// <param name="allowCompatibilityAliasDeclaration">Whether the specimen represents the single permitted declaration file.</param>
    /// <param name="expected">The expected number of disallowed occurrences.</param>
    [Theory]
    [InlineData("class C { string Id => FcDiagnosticIds.HFC2106_ThemeHydrationEmpty; }", false, false, 1)]
    [InlineData("using static Hexalith.FrontComposer.Contracts.Diagnostics.FcDiagnosticIds; class C { string Id => HFC2106_ThemeHydrationEmpty; }", false, false, 1)]
    [InlineData("#pragma warning disable CS0618\nclass C { string Id => FcDiagnosticIds.HFC2106_ThemeHydrationEmpty; }\n#pragma warning restore CS0618", false, false, 1)]
    [InlineData("""[System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CS0618")] class C { string Id => FcDiagnosticIds.HFC2106_ThemeHydrationEmpty; }""", false, false, 1)]
    [InlineData("#if DEBUG\nclass C { string Id => FcDiagnosticIds.@HFC2106_ThemeHydrationEmpty; }\n#endif", false, false, 1)]
    [InlineData("class C { string Id =>\n#if CUSTOM\nHFC2106_ThemeHydrationEmpty;\n#else\nnull;\n#endif\n}", false, false, 1)]
    [InlineData("class C { void M() { Log(a\n#if CUSTOM\n, FcDiagnosticIds.HFC2106_ThemeHydrationEmpty\n#endif\n); } }", false, false, 1)]
    [InlineData("class C { string Id => FcDiagnosticIds.HFC2106_\\u0054hemeHydrationEmpty; }", false, false, 1)]
    [InlineData("""class Other { const string HFC2106_ThemeHydrationEmpty = "HFC2106"; }""", false, false, 1)]
    [InlineData("""class FcDiagnosticIds { public const string HFC2106_ThemeHydrationEmpty = HFC2106_PreferenceHydrationFallback; }""", false, true, 0)]
    [InlineData("""class FcDiagnosticIds { public const string HFC2106_ThemeHydrationEmpty = HFC2106_PreferenceHydrationFallback; public const string Other = HFC2106_ThemeHydrationEmpty; }""", false, true, 1)]
    [InlineData("""class C { string Id => "HFC2106_ThemeHydrationEmpty"; } // FcDiagnosticIds.HFC2106_ThemeHydrationEmpty""", false, false, 0)]
    [InlineData("#if CUSTOM\n// FcDiagnosticIds.HFC2106_ThemeHydrationEmpty\nstring s = \"HFC2106_ThemeHydrationEmpty\";\n#endif", false, false, 0)]
    [InlineData("""<span title="@FcDiagnosticIds.HFC2106_ThemeHydrationEmpty"></span>""", true, false, 1)]
    [InlineData("@code {\n#pragma warning disable CS0618\nstring Id => FcDiagnosticIds.HFC2106_ThemeHydrationEmpty;\n#pragma warning restore CS0618\n}", true, false, 1)]
    [InlineData("@* @FcDiagnosticIds.HFC2106_ThemeHydrationEmpty *@", true, false, 0)]
    public void Hfc2106SourceCheckRecognizesObsoleteAliasReferences(
        string text,
        bool isRazor,
        bool allowCompatibilityAliasDeclaration,
        int expected)
        => FindObsoleteAliasOccurrences(
            SourceText.From(text),
            isRazor,
            allowCompatibilityAliasDeclaration,
            out _).Count.ShouldBe(expected);

    private static List<int> FindObsoleteAliasOccurrences(
        SourceText source,
        bool isRazor,
        bool allowCompatibilityAliasDeclaration,
        out int permittedDeclarationCount)
    {
        permittedDeclarationCount = 0;
        List<int> disallowed = [];

        if (isRazor)
        {
            // Reserve the legacy field name in component source, including inline bindings.
            foreach (Match match in RazorCommentOrAlias().Matches(source.ToString()))
            {
                if (match.Groups["alias"].Success)
                {
                    disallowed.Add(match.Index);
                }
            }

            return disallowed;
        }

        SyntaxNode root = CSharpSyntaxTree.ParseText(source).GetRoot();
        foreach (SyntaxToken token in root.DescendantTokens())
        {
            if (!token.IsKind(SyntaxKind.IdentifierToken) || token.ValueText != ObsoleteAlias)
            {
                continue;
            }

            if (allowCompatibilityAliasDeclaration && IsPermittedAliasDeclaration(token))
            {
                permittedDeclarationCount++;
                continue;
            }

            disallowed.Add(token.SpanStart);
        }

        foreach (SyntaxTrivia trivia in root.DescendantTrivia())
        {
            if (!trivia.IsKind(SyntaxKind.DisabledTextTrivia))
            {
                continue;
            }

            foreach (SyntaxToken token in SyntaxFactory.ParseTokens(trivia.ToString()))
            {
                if (token.IsKind(SyntaxKind.IdentifierToken) && token.ValueText == ObsoleteAlias)
                {
                    disallowed.Add(trivia.SpanStart + token.SpanStart);
                }
            }
        }

        return disallowed;
    }

    private static bool IsPermittedAliasDeclaration(SyntaxToken token)
        => token.Parent is VariableDeclaratorSyntax declarator
            && declarator.Identifier == token
            && declarator.Parent is VariableDeclarationSyntax declaration
            && declaration.Parent is FieldDeclarationSyntax field
            && field.Modifiers.Any(SyntaxKind.ConstKeyword)
            && field.Parent is ClassDeclarationSyntax typeDeclaration
            && typeDeclaration.Identifier.ValueText == nameof(FcDiagnosticIds);

    [GeneratedRegex(@"@\*[\s\S]*?\*@|(?<alias>\b" + ObsoleteAlias + @"\b)", RegexOptions.CultureInvariant)]
    private static partial Regex RazorCommentOrAlias();
}
