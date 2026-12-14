using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;

using Hexalith.FrontComposer.Contracts.Diagnostics;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Hexalith.FrontComposer.SourceTools.Diagnostics;

/// <summary>Reports FrontComposer icons declared on classes without the command attribute.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CommandIconAnalyzer : DiagnosticAnalyzer
{
    private const string ContractsAssemblyName = "Hexalith.FrontComposer.Contracts";
    private const string AttributesNamespace = ContractsAssemblyName + ".Attributes.";

    private static readonly string _helpLink = string.Format(
        CultureInfo.InvariantCulture, FcDiagnosticLinks.Format, FcDiagnosticIds.HFC1074_IconRequiresCommand);

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        [DiagnosticDescriptors.IconRequiresCommand];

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
            INamedTypeSymbol? iconAttribute = contracts?.GetTypeByMetadataName(AttributesNamespace + "IconAttribute");
            INamedTypeSymbol? commandAttribute = contracts?.GetTypeByMetadataName(AttributesNamespace + "CommandAttribute");
            if (iconAttribute is not null && commandAttribute is not null)
            {
                compilation.RegisterSymbolAction(
                    action => AnalyzeClass(action, iconAttribute, commandAttribute), SymbolKind.NamedType);
            }
        });
    }

    private static void AnalyzeClass(
        SymbolAnalysisContext context,
        INamedTypeSymbol iconAttribute,
        INamedTypeSymbol commandAttribute)
    {
        INamedTypeSymbol type = (INamedTypeSymbol)context.Symbol;
        if (type.TypeKind != TypeKind.Class)
        {
            return;
        }

        ImmutableArray<AttributeData> attributes = type.GetAttributes();
        if (attributes.IsEmpty
            || attributes.Any(attribute => SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, commandAttribute)))
        {
            return;
        }

        foreach (AttributeData attribute in attributes)
        {
            if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, iconAttribute)
                && attribute.ApplicationSyntaxReference is { } application)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    DiagnosticDescriptors.IconRequiresCommand,
                    application.GetSyntax(context.CancellationToken).GetLocation(),
                    "What: The [Icon] attribute is ignored. Expected: [Command] on the same class. "
                    + $"Got: Class '{type.Name}' has [Icon] without [Command]. "
                    + "Fix: Remove [Icon] or mark the class with [Command] if it is a command. "
                    + $"DocsLink: {_helpLink}"));
            }
        }
    }
}
