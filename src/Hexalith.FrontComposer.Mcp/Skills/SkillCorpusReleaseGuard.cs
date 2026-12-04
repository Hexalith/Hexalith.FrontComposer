using System.Text.RegularExpressions;

namespace Hexalith.FrontComposer.Mcp.Skills;

public static class SkillCorpusReleaseGuard {
    private static readonly Regex MigrationOwnerPattern = new(
        @"^Story\s+\d+-\d+(?:[A-Za-z])?\b",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(500));

    /// <summary>
    /// Validates that every supplied resource carries a migrationOwner that resembles a story
    /// reference (e.g. "Story 9-5"). P-35: empty/whitespace and informal placeholders such as
    /// "TBD" or "unknown" are rejected so the guardrail cannot be silenced by a hand-wave.
    /// </summary>
    public static SkillCorpusValidationResult ValidateBreakingChangesRequireMigration(IEnumerable<SkillCorpusResource> changedResources) {
        ArgumentNullException.ThrowIfNull(changedResources);

        List<SkillCorpusDiagnostic> diagnostics = [];
        foreach (SkillCorpusResource resource in changedResources) {
            ValidateMigrationOwner(resource, diagnostics);
        }

        return new SkillCorpusValidationResult(diagnostics);
    }

    /// <summary>
    /// Compares the current snapshot with its baseline. Retained resources with changed public
    /// API references or versions require a migration owner. Current-only resources are additive.
    /// A valid current snapshot must still contain every baseline URI because this comparison has
    /// no way to approve an intentional removal. An absent baseline is advisory, and a supplied
    /// baseline with errors fails before comparison.
    /// </summary>
    public static SkillCorpusValidationResult ValidateAgainstBaseline(
        SkillCorpusSnapshot current,
        ISkillCorpusBaselineProvider baselineProvider) {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(baselineProvider);

        List<SkillCorpusDiagnostic> diagnostics = [.. current.Diagnostics];
        SkillCorpusSnapshot? baseline = baselineProvider.GetBaseline();
        if (baseline is null) {
            // Stub mode: nothing to compare. Surface this as a benign info diagnostic so the
            // release pipeline knows it is running without a baseline.
            diagnostics.Add(new SkillCorpusDiagnostic(
                SkillCorpusDiagnosticCategory.BaselineMismatch,
                SkillCorpusAggregateManifestBuilder.ManifestResourceUri,
                "No skill corpus baseline configured — skipping breaking-change comparison.") { IsInformational = true });
            return new SkillCorpusValidationResult(diagnostics);
        }

        diagnostics.AddRange(baseline.Diagnostics);
        if (baseline.Diagnostics.Any(d => !d.IsInformational))
        {
            return new SkillCorpusValidationResult(diagnostics);
        }

        var baselineByUri = baseline.Resources.ToDictionary(r => r.ResourceUri, StringComparer.Ordinal);

        foreach (SkillCorpusResource currentResource in current.Resources) {
            if (!baselineByUri.TryGetValue(currentResource.ResourceUri, out SkillCorpusResource? baselineResource)) {
                continue;
            }

            bool publicApiDrift = !currentResource.PublicApiReferences.OrderBy(v => v, StringComparer.Ordinal)
                .SequenceEqual(baselineResource.PublicApiReferences.OrderBy(v => v, StringComparer.Ordinal), StringComparer.Ordinal);

            bool versionChanged = !string.Equals(currentResource.Version, baselineResource.Version, StringComparison.Ordinal);

            if ((publicApiDrift || versionChanged) && !MigrationOwnerLooksValid(currentResource.MigrationOwner)) {
                diagnostics.Add(new SkillCorpusDiagnostic(
                    SkillCorpusDiagnosticCategory.MigrationGuideMissing,
                    currentResource.SourceDoc,
                    $"Skill resource '{currentResource.ResourceUri}' has changed public API references or version vs baseline; migrationOwner must reference an owning story (e.g. 'Story 9-5')."));
            }
        }

        // An invalid parse may omit resources. Keep its blocking diagnostics rather than
        // interpreting incomplete input as an intentional removal.
        if (current.Diagnostics.All(d => d.IsInformational)) {
            HashSet<string> currentUris = current.Resources.Select(r => r.ResourceUri).ToHashSet(StringComparer.Ordinal);
            foreach (SkillCorpusResource baselineResource in baseline.Resources) {
                if (!currentUris.Contains(baselineResource.ResourceUri)) {
                    diagnostics.Add(new SkillCorpusDiagnostic(
                        SkillCorpusDiagnosticCategory.MigrationGuideMissing,
                        baselineResource.SourceDoc,
                        $"Skill resource '{baselineResource.ResourceUri}' is missing from the current corpus. Restore the baseline URI. Intentional removal requires separate migration review."));
                }
            }
        }

        return new SkillCorpusValidationResult(diagnostics);
    }

    private static void ValidateMigrationOwner(SkillCorpusResource resource, List<SkillCorpusDiagnostic> diagnostics) {
        if (!MigrationOwnerLooksValid(resource.MigrationOwner)) {
            diagnostics.Add(new SkillCorpusDiagnostic(
                SkillCorpusDiagnosticCategory.MigrationGuideMissing,
                resource.SourceDoc,
                "Breaking skill corpus changes require migrationOwner metadata referencing an owning story (e.g. 'Story 9-5')."));
        }
    }

    private static bool MigrationOwnerLooksValid(string? value)
        => !string.IsNullOrWhiteSpace(value) && MigrationOwnerPattern.IsMatch(value);
}
