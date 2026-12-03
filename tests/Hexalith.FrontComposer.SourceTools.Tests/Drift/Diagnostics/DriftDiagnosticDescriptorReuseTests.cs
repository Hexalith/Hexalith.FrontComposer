using Hexalith.FrontComposer.SourceTools.Diagnostics;
using Hexalith.FrontComposer.SourceTools.Drift;

using Microsoft.CodeAnalysis;

using Shouldly;

namespace Hexalith.FrontComposer.SourceTools.Tests.Drift.Diagnostics;

/// <summary>
/// Verifies that configurable drift severities reuse descriptors without changing their metadata.
/// </summary>
public sealed class DriftDiagnosticDescriptorReuseTests {
    /// <summary>
    /// Checks the canonical and non-default descriptors for both configurable drift diagnostic IDs.
    /// </summary>
    /// <param name="id">The diagnostic ID.</param>
    /// <param name="severity">The selected severity.</param>
    [Theory]
    [InlineData(DriftConstants.StructuralDriftId, DiagnosticSeverity.Hidden)]
    [InlineData(DriftConstants.StructuralDriftId, DiagnosticSeverity.Info)]
    [InlineData(DriftConstants.StructuralDriftId, DiagnosticSeverity.Warning)]
    [InlineData(DriftConstants.StructuralDriftId, DiagnosticSeverity.Error)]
    [InlineData(DriftConstants.MetadataDriftId, DiagnosticSeverity.Hidden)]
    [InlineData(DriftConstants.MetadataDriftId, DiagnosticSeverity.Info)]
    [InlineData(DriftConstants.MetadataDriftId, DiagnosticSeverity.Warning)]
    [InlineData(DriftConstants.MetadataDriftId, DiagnosticSeverity.Error)]
    public void GetDescriptor_ReusesSeverityVariantAndPreservesCanonicalMetadata(string id, DiagnosticSeverity severity) {
        DiagnosticDescriptor canonical = id == DriftConstants.StructuralDriftId
            ? DiagnosticDescriptors.GeneratedUiStructuralDrift
            : DiagnosticDescriptors.GeneratedUiMetadataDrift;
        DiagnosticDescriptor descriptor = DriftDiagnosticDescriptors.GetDescriptor(id, severity);

        DriftDiagnosticDescriptors.GetDescriptor(id, severity).ShouldBeSameAs(descriptor);
        descriptor.DefaultSeverity.ShouldBe(severity);
        if (severity == canonical.DefaultSeverity) {
            descriptor.ShouldBeSameAs(canonical);
        }

        descriptor.Id.ShouldBe(canonical.Id);
        descriptor.Title.ShouldBe(canonical.Title);
        descriptor.MessageFormat.ShouldBe(canonical.MessageFormat);
        descriptor.Category.ShouldBe(canonical.Category);
        descriptor.IsEnabledByDefault.ShouldBe(canonical.IsEnabledByDefault);
        descriptor.Description.ShouldBe(canonical.Description);
        descriptor.HelpLinkUri.ShouldBe(canonical.HelpLinkUri);
        descriptor.CustomTags.SequenceEqual(canonical.CustomTags).ShouldBeTrue();
    }
}
