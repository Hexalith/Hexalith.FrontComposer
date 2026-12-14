using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;

using Hexalith.FrontComposer.Contracts.Diagnostics;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Hexalith.FrontComposer.SourceTools.Diagnostics;

/// <summary>Reports switches over the FrontComposer command render mode without a fallback.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CommandRenderModeSwitchAnalyzer : DiagnosticAnalyzer
{
    private const string ContractsAssemblyName = "Hexalith.FrontComposer.Contracts";
    private const string RenderModeMetadataName = ContractsAssemblyName + ".Rendering.CommandRenderMode";

    private static readonly string _helpLink = string.Format(
        CultureInfo.InvariantCulture, FcDiagnosticLinks.Format, FcDiagnosticIds.HFC1075_RenderModeSwitchRequiresFallback);

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        [DiagnosticDescriptors.RenderModeSwitchRequiresFallback];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static compilation =>
        {
            IAssemblySymbol? contracts = compilation.Compilation.SourceModule.ReferencedAssemblySymbols
                .FirstOrDefault(static assembly => assembly.Name == ContractsAssemblyName);
            if (contracts?.GetTypeByMetadataName(RenderModeMetadataName) is { TypeKind: TypeKind.Enum } renderMode)
            {
                compilation.RegisterSyntaxNodeAction(action => AnalyzeSwitch(action, renderMode), SyntaxKind.SwitchStatement);
            }
        });
    }

    private static void AnalyzeSwitch(SyntaxNodeAnalysisContext context, INamedTypeSymbol renderMode)
    {
        var statement = (SwitchStatementSyntax)context.Node;
        ITypeSymbol? inputType = context.SemanticModel.GetTypeInfo(statement.Expression, context.CancellationToken).Type;
        var nullableType = inputType as INamedTypeSymbol;
        bool isNullable = nullableType?.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;
        ITypeSymbol? enumType = isNullable ? nullableType!.TypeArguments[0] : inputType;
        if (!SymbolEqualityComparer.Default.Equals(enumType, renderMode)
            || HasFallback(statement, context, renderMode, isNullable))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.RenderModeSwitchRequiresFallback,
            statement.SwitchKeyword.GetLocation(),
            "What: A CommandRenderMode switch can skip unhandled values. Expected: An unconditional fallback. "
            + "Got: A switch statement without a case that covers all remaining values. "
            + "Fix: Add a default or an unconditional catch-all case. "
            + $"DocsLink: {_helpLink}"));
    }

    private static bool HasFallback(
        SwitchStatementSyntax statement,
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol renderMode,
        bool isNullable)
    {
        // A nullable input can handle null in the catch-all or through a separate label.
        bool coversNull = !isNullable;
        bool coversEnum = false;
        var compilation = (CSharpCompilation)context.Compilation;
        foreach (SwitchLabelSyntax label in statement.Sections.SelectMany(static section => section.Labels))
        {
            if (label is DefaultSwitchLabelSyntax)
            {
                return true;
            }

            switch (context.SemanticModel.GetOperation(label, context.CancellationToken))
            {
                case ISingleValueCaseClauseOperation { Value.ConstantValue: { HasValue: true, Value: null } }:
                    coversNull = true;
                    break;
                case IPatternCaseClauseOperation clause
                    when clause.Guard is null or { ConstantValue: { HasValue: true, Value: true } }:
                    coversEnum = coversEnum || MatchesInput(clause.Pattern, compilation, renderMode, isNull: false);
                    coversNull = coversNull || MatchesInput(clause.Pattern, compilation, renderMode, isNull: true);
                    break;
            }

            if (coversEnum && coversNull)
            {
                return true;
            }
        }

        return false;
    }

    // Test coverage of the entire non-null enum domain and of null independently. A nullable
    // input's catch-all must match both, even when the current named values all have cases.
    private static bool MatchesInput(IPatternOperation pattern, CSharpCompilation compilation, INamedTypeSymbol renderMode, bool isNull)
        => pattern switch
        {
            IDiscardPatternOperation or IDeclarationPatternOperation { MatchesNull: true } => true,
            IConstantPatternOperation { Value.ConstantValue: { HasValue: true, Value: null } } => isNull,
            INegatedPatternOperation { Pattern: IConstantPatternOperation { Value.ConstantValue: { HasValue: true, Value: null } } }
                => !isNull,
            INegatedPatternOperation
            {
                Pattern: IRecursivePatternOperation { DeconstructionSubpatterns.IsEmpty: true, PropertySubpatterns.IsEmpty: true } recursive,
            } => isNull && MatchesEnumType(compilation, renderMode, recursive.MatchedType),
            IBinaryPatternOperation { OperatorKind: BinaryOperatorKind.Or } binary =>
                MatchesInput(binary.LeftPattern, compilation, renderMode, isNull)
                || MatchesInput(binary.RightPattern, compilation, renderMode, isNull),
            IBinaryPatternOperation { OperatorKind: BinaryOperatorKind.And } binary =>
                MatchesInput(binary.LeftPattern, compilation, renderMode, isNull)
                && MatchesInput(binary.RightPattern, compilation, renderMode, isNull),
            IDeclarationPatternOperation { MatchedType: { } matchedType } =>
                !isNull && MatchesEnumType(compilation, renderMode, matchedType),
            ITypePatternOperation type => !isNull && MatchesEnumType(compilation, renderMode, type.MatchedType),
            IRecursivePatternOperation { DeconstructionSubpatterns.IsEmpty: true, PropertySubpatterns.IsEmpty: true } recursive =>
                !isNull && MatchesEnumType(compilation, renderMode, recursive.MatchedType),
            _ => false,
        };

    private static bool MatchesEnumType(CSharpCompilation compilation, INamedTypeSymbol renderMode, ITypeSymbol matchedType)
        => compilation.ClassifyConversion(renderMode, matchedType) is { IsIdentity: true } or { IsBoxing: true };
}
