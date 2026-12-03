using Hexalith.FrontComposer.SourceTools.Diagnostics;

using Microsoft.CodeAnalysis;

namespace Hexalith.FrontComposer.SourceTools.Drift;

internal static class DriftDiagnosticDescriptors {
    private static readonly (DiagnosticDescriptor Hidden, DiagnosticDescriptor Info, DiagnosticDescriptor Warning, DiagnosticDescriptor Error)
        _structuralVariants = CreateSeverityVariants(DiagnosticDescriptors.GeneratedUiStructuralDrift);

    private static readonly (DiagnosticDescriptor Hidden, DiagnosticDescriptor Info, DiagnosticDescriptor Warning, DiagnosticDescriptor Error)
        _metadataVariants = CreateSeverityVariants(DiagnosticDescriptors.GeneratedUiMetadataDrift);

    internal static DiagnosticDescriptor GetDescriptor(string id, DiagnosticSeverity severity)
        => id switch {
            DriftConstants.MissingBaselineId => DiagnosticDescriptors.GeneratedUiBaselineMissing,
            DriftConstants.InvalidBaselinePathId => DiagnosticDescriptors.GeneratedUiBaselinePathInvalid,
            DriftConstants.InvalidBaselineContentId => DiagnosticDescriptors.GeneratedUiBaselineContentInvalid,
            DriftConstants.UnsupportedSchemaId => DiagnosticDescriptors.GeneratedUiBaselineSchemaUnsupported,
            DriftConstants.UnsupportedAlgorithmId => DiagnosticDescriptors.GeneratedUiBaselineAlgorithmUnsupported,
            DriftConstants.BaselineBoundsExceededId => DiagnosticDescriptors.GeneratedUiBaselineBoundsExceeded,
            DriftConstants.DuplicateOrInvariantId => DiagnosticDescriptors.GeneratedUiBaselineIdentityInvalid,
            DriftConstants.StructuralDriftId => SelectSeverity(DiagnosticDescriptors.GeneratedUiStructuralDrift, _structuralVariants, severity),
            DriftConstants.MetadataDriftId => SelectSeverity(DiagnosticDescriptors.GeneratedUiMetadataDrift, _metadataVariants, severity),
            DriftConstants.InvalidOptionId => DiagnosticDescriptors.GeneratedUiDriftOptionInvalid,
            DriftConstants.TruncationId => DiagnosticDescriptors.GeneratedUiDriftTruncated,
            DriftConstants.RedactionSuppressedId => DiagnosticDescriptors.GeneratedUiDriftRedactionSuppressed,
            DriftConstants.TrimAotReflectionCatalogId => DiagnosticDescriptors.TrimAotReflectionCatalogWarning,
            _ => DiagnosticDescriptors.GeneratedUiStructuralDrift,
        };

    private static (DiagnosticDescriptor Hidden, DiagnosticDescriptor Info, DiagnosticDescriptor Warning, DiagnosticDescriptor Error)
        CreateSeverityVariants(DiagnosticDescriptor descriptor)
        => (
            WithSeverity(descriptor, DiagnosticSeverity.Hidden),
            WithSeverity(descriptor, DiagnosticSeverity.Info),
            WithSeverity(descriptor, DiagnosticSeverity.Warning),
            WithSeverity(descriptor, DiagnosticSeverity.Error));

    private static DiagnosticDescriptor SelectSeverity(
        DiagnosticDescriptor descriptor,
        (DiagnosticDescriptor Hidden, DiagnosticDescriptor Info, DiagnosticDescriptor Warning, DiagnosticDescriptor Error) variants,
        DiagnosticSeverity severity)
        => severity switch {
            DiagnosticSeverity.Hidden => variants.Hidden,
            DiagnosticSeverity.Info => variants.Info,
            DiagnosticSeverity.Warning => variants.Warning,
            DiagnosticSeverity.Error => variants.Error,
            _ => WithSeverity(descriptor, severity),
        };

    private static DiagnosticDescriptor WithSeverity(DiagnosticDescriptor descriptor, DiagnosticSeverity severity)
        => severity == descriptor.DefaultSeverity
            ? descriptor
            : new DiagnosticDescriptor(
                descriptor.Id,
                descriptor.Title,
                descriptor.MessageFormat,
                descriptor.Category,
                severity,
                descriptor.IsEnabledByDefault,
                descriptor.Description,
                descriptor.HelpLinkUri,
                descriptor.CustomTags.ToArray());
}
