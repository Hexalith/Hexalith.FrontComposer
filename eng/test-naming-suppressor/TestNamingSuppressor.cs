using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Hexalith.FrontComposer.Build;

/// <summary>Permits underscores in xUnit test method identifiers, not in other declarations.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class TestNamingSuppressor : DiagnosticSuppressor
{
    private static readonly SuppressionDescriptor _testMethod = new(
        "FCTEST001",
        "CA1707",
        "FrontComposer permits underscore-separated xUnit test method names.");

    /// <inheritdoc/>
    public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions => [_testMethod];

    /// <inheritdoc/>
    public override void ReportSuppressions(SuppressionAnalysisContext context)
    {
        INamedTypeSymbol? fact = context.Compilation.GetTypeByMetadataName("Xunit.v3.IFactAttribute");
        if (fact?.ContainingAssembly.Name != "xunit.v3.core"
            || SymbolEqualityComparer.Default.Equals(fact.ContainingAssembly, context.Compilation.Assembly))
        {
            return;
        }

        foreach (Diagnostic diagnostic in context.ReportedDiagnostics)
        {
            Location location = diagnostic.Location;
            if (location.SourceTree is not SyntaxTree tree || location.SourceSpan.IsEmpty)
            {
                continue;
            }

            SyntaxToken token = tree.GetRoot(context.CancellationToken).FindToken(location.SourceSpan.Start);
            if (token.Parent is not MethodDeclarationSyntax method || method.Identifier.Span != location.SourceSpan)
            {
                continue;
            }

            SemanticModel model = context.GetSemanticModel(tree);
            if (model.GetDeclaredSymbol(method, context.CancellationToken) is IMethodSymbol symbol
                && symbol.GetAttributes().Any(attribute =>
                    attribute.AttributeClass?.AllInterfaces.Contains(fact, SymbolEqualityComparer.Default) == true))
            {
                context.ReportSuppression(Suppression.Create(_testMethod, diagnostic));
            }
        }
    }
}
