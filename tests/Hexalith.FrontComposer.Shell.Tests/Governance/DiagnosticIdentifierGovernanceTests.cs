using System.Text.RegularExpressions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Governance;

/// <summary>Guards the production use of current diagnostic identifiers.</summary>
public sealed partial class DiagnosticIdentifierGovernanceTests
{
    private const string ObsoleteAlias = "HFC2106_ThemeHydrationEmpty";

    /// <summary>Checks production and sample sources for the retired diagnostic constant.</summary>
    [Fact]
    [Trait("Category", "Governance")]
    public void ProductionSourcesUsePreferredHfc2106Identifier()
    {
        string root = CiGovernanceTests.RepositoryRoot();
        List<string> references = [];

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

                SourceText source = SourceText.From(File.ReadAllText(path));
                foreach (int position in FindObsoleteAliasReferences(source, isRazor))
                {
                    int line = source.Lines.GetLineFromPosition(position).LineNumber + 1;
                    references.Add($"{relativePath}:{line}");
                }
            }
        }

        references.ShouldBeEmpty(
            $"Use HFC2106_PreferenceHydrationFallback in production. References to {ObsoleteAlias}: {string.Join(", ", references)}");
    }

    /// <summary>Checks syntax recognition for qualified, unqualified, and component references.</summary>
    /// <param name="text">The source specimen.</param>
    /// <param name="isRazor">Whether the specimen is a Razor component.</param>
    /// <param name="expected">The expected number of obsolete references.</param>
    [Theory]
    [InlineData("class C { string Id => FcDiagnosticIds.HFC2106_ThemeHydrationEmpty; }", false, 1)]
    [InlineData("using static Hexalith.FrontComposer.Contracts.Diagnostics.FcDiagnosticIds; class C { string Id => HFC2106_ThemeHydrationEmpty; }", false, 1)]
    [InlineData("#if DEBUG\nclass C { string Id => FcDiagnosticIds.@HFC2106_ThemeHydrationEmpty; }\n#endif", false, 1)]
    [InlineData("class C { string Id =>\n#if CUSTOM\nHFC2106_ThemeHydrationEmpty;\n#else\nnull;\n#endif\n}", false, 1)]
    [InlineData("""class FcDiagnosticIds { const string HFC2106_ThemeHydrationEmpty = "HFC2106"; }""", false, 0)]
    [InlineData("""class C { string Id => "HFC2106_ThemeHydrationEmpty"; } // FcDiagnosticIds.HFC2106_ThemeHydrationEmpty""", false, 0)]
    [InlineData("""<span title="@FcDiagnosticIds.HFC2106_ThemeHydrationEmpty"></span>""", true, 1)]
    [InlineData("@* @FcDiagnosticIds.HFC2106_ThemeHydrationEmpty *@", true, 0)]
    public void Hfc2106SourceCheckRecognizesObsoleteAliasReferences(string text, bool isRazor, int expected)
        => FindObsoleteAliasReferences(SourceText.From(text), isRazor).Count().ShouldBe(expected);

    private static IEnumerable<int> FindObsoleteAliasReferences(SourceText source, bool isRazor)
    {
        if (isRazor)
        {
            // Reserve the legacy field name in component source, including inline bindings.
            return RazorCommentOrAlias().Matches(source.ToString())
                .Where(static match => match.Groups["alias"].Success)
                .Select(static match => match.Index);
        }

        SyntaxNode root = CSharpSyntaxTree.ParseText(source).GetRoot();
        IEnumerable<int> activeReferences = FindIdentifierReferences(root);
        IEnumerable<int> inactiveReferences = root.DescendantTrivia()
            .Where(static trivia => trivia.IsKind(SyntaxKind.DisabledTextTrivia))
            .SelectMany(static trivia => FindIdentifierReferences(SyntaxFactory.ParseCompilationUnit(trivia.ToString()))
                .Select(position => trivia.SpanStart + position));
        return activeReferences.Concat(inactiveReferences);
    }

    private static IEnumerable<int> FindIdentifierReferences(SyntaxNode root)
        => root.DescendantNodes().OfType<IdentifierNameSyntax>()
            .Where(static name => name.Identifier.ValueText == ObsoleteAlias)
            .Select(static name => name.SpanStart);

    [GeneratedRegex(@"@\*[\s\S]*?\*@|(?<alias>\b" + ObsoleteAlias + @"\b)", RegexOptions.CultureInvariant)]
    private static partial Regex RazorCommentOrAlias();
}
