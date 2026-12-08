using System;
using System.Collections.Immutable;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Hexalith.FrontComposer.SourceTools.Diagnostics;

/// <summary>Detects direct references to the development overlay contracts in production source.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ProductionDevModeReferenceAnalyzer : DiagnosticAnalyzer
{
    private const string ContractsAssemblyName = "Hexalith.FrontComposer.Contracts";
    private const string OverlayNamespace = ContractsAssemblyName + ".DevMode";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        [DiagnosticDescriptors.ProductionDevModeContractReference];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static compilation =>
        {
            if (compilation.Options.AnalyzerConfigOptionsProvider.GlobalOptions.TryGetValue(
                    "build_property.IsTestProject", out string? isTestProject)
                && bool.TryParse(isTestProject, out bool isTest)
                && isTest)
            {
                return;
            }

            if (compilation.Compilation.ReferencedAssemblyNames.Any(static assembly =>
                    assembly.Name == ContractsAssemblyName))
            {
                compilation.RegisterSyntaxNodeAction(AnalyzeReference, SyntaxKind.IdentifierName);
            }
        });
    }

    private static void AnalyzeReference(SyntaxNodeAnalysisContext context)
    {
        IdentifierNameSyntax identifier = (IdentifierNameSyntax)context.Node;
        // Check names first so ordinary code does not pay for semantic lookups.
        if (identifier.Identifier.ValueText is not ("ComponentTreeNode" or "ComponentTreeContractVersion"
                or "ConventionDescriptor" or "ComponentTreeStaleReason")
            || (identifier.SyntaxTree.Options is CSharpParseOptions parseOptions
                && parseOptions.PreprocessorSymbolNames.Contains("DEBUG", StringComparer.Ordinal)))
        {
            return;
        }

        if (context.SemanticModel.GetSymbolInfo(identifier, context.CancellationToken).Symbol is INamedTypeSymbol type
            && type.ContainingAssembly.Name == ContractsAssemblyName
            && type.ContainingNamespace.ToDisplayString() == OverlayNamespace)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.ProductionDevModeContractReference,
                identifier.GetLocation(),
                $"What: {type.Name} is a development overlay contract. "
                + "Expected: Debug-only use of overlay contracts. "
                + "Got: A direct reference in a source file compiled without DEBUG. "
                + "Fix: Move the reference behind a DEBUG conditional or use a production customization contract. "
                + "DocsLink: https://hexalith.github.io/FrontComposer/diagnostics/HFC1072"));
        }
    }
}
