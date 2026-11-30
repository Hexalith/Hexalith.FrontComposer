using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Hexalith.FrontComposer.Mcp.Skills;

public static class SkillCorpusAggregateManifestBuilder {
    public const string ManifestSchemaVersion = "frontcomposer.skill-corpus.manifest.v1";
    internal const string ManifestResourceId = "skills-manifest";
    public const string ManifestResourceUri = "frontcomposer://skills/manifest";

    private const string NumericIdentifier = @"(?:0|[1-9][0-9]*)";
    private const string PrereleaseIdentifier = $"(?:{NumericIdentifier}|[0-9]*[A-Za-z-][0-9A-Za-z-]*)";
    private static readonly Regex SemanticVersionPattern = new(
        $@"\A(?<core>{NumericIdentifier}\.{NumericIdentifier}\.{NumericIdentifier})(?:-(?<prerelease>{PrereleaseIdentifier}(?:\.{PrereleaseIdentifier})*))?(?:\+[A-Za-z0-9-]+(?:\.[A-Za-z0-9-]+)*)?\z",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    public static SkillCorpusAggregateManifest Build(SkillCorpusSnapshot snapshot) {
        ArgumentNullException.ThrowIfNull(snapshot);

        IReadOnlyList<SkillCorpusManifestEntry> entries = [.. snapshot.Resources
            .OrderBy(r => r.Order)
            .ThenBy(r => r.ResourceUri, StringComparer.Ordinal)
            .Select(r => new SkillCorpusManifestEntry(
                r.Id,
                r.ResourceUri,
                r.SourceDoc,
                r.Version,
                r.OwningStory,
                r.MigrationOwner,
                r.PublicApiReferences,
                r.SamplePaths))];

        string corpusVersion = SelectCorpusVersion(snapshot.Resources);

        return new SkillCorpusAggregateManifest(ManifestSchemaVersion, corpusVersion, entries);
    }

    public static string Render(SkillCorpusAggregateManifest manifest) {
        ArgumentNullException.ThrowIfNull(manifest);

        StringBuilder sb = new();
        _ = sb.AppendLine("# FrontComposer Skill Corpus Manifest");
        _ = sb.AppendLine();
        _ = sb.AppendLine(CultureInfo.InvariantCulture, $"- manifestSchemaVersion: `{manifest.ManifestSchemaVersion}`");
        _ = sb.AppendLine(CultureInfo.InvariantCulture, $"- corpusVersion: `{manifest.CorpusVersion}`");
        _ = sb.AppendLine(CultureInfo.InvariantCulture, $"- resourceCount: `{manifest.Resources.Count}`");
        _ = sb.AppendLine();
        _ = sb.AppendLine("## Resources");
        _ = sb.AppendLine();
        foreach (SkillCorpusManifestEntry entry in manifest.Resources) {
            _ = sb.AppendLine(CultureInfo.InvariantCulture, $"### `{entry.ResourceUri}`");
            _ = sb.AppendLine();
            _ = sb.AppendLine(CultureInfo.InvariantCulture, $"- id: `{entry.Id}`");
            _ = sb.AppendLine(CultureInfo.InvariantCulture, $"- sourceDoc: `{entry.SourceDoc}`");
            _ = sb.AppendLine(CultureInfo.InvariantCulture, $"- version: `{entry.Version}`");
            if (!string.IsNullOrWhiteSpace(entry.OwningStory)) {
                _ = sb.AppendLine(CultureInfo.InvariantCulture, $"- owningStory: `{entry.OwningStory}`");
            }

            if (!string.IsNullOrWhiteSpace(entry.MigrationOwner)) {
                _ = sb.AppendLine(CultureInfo.InvariantCulture, $"- migrationOwner: `{entry.MigrationOwner}`");
            }

            if (entry.PublicApiReferences.Count > 0) {
                _ = sb.AppendLine(CultureInfo.InvariantCulture, $"- publicApiReferences: {string.Join(", ", entry.PublicApiReferences.Select(v => $"`{v}`"))}");
            }

            if (entry.SamplePaths.Count > 0) {
                _ = sb.AppendLine(CultureInfo.InvariantCulture, $"- samplePaths: {string.Join(", ", entry.SamplePaths.Select(v => $"`{v}`"))}");
            }

            _ = sb.AppendLine();
        }

        return sb.ToString();
    }

    private static string SelectCorpusVersion(IReadOnlyList<SkillCorpusResource> resources)
    {
        Match? highestSemanticVersion = null;
        string? highestLegacyLabel = null;
        foreach (SkillCorpusResource resource in resources)
        {
            if (resource.Version is not { } version)
            {
                continue;
            }

            Match candidate = SemanticVersionPattern.Match(version);
            if (!candidate.Success)
            {
                if (string.CompareOrdinal(version, highestLegacyLabel) > 0)
                {
                    highestLegacyLabel = version;
                }

                continue;
            }

            if (highestSemanticVersion is null || CompareSemanticVersions(candidate, highestSemanticVersion) > 0)
            {
                highestSemanticVersion = candidate;
            }
        }

        // Free-form labels remain valid fallbacks for corpora without semantic versions.
        return highestSemanticVersion?.Value ?? highestLegacyLabel ?? "0.0.0";
    }

    private static int CompareSemanticVersions(Match left, Match right)
    {
        int comparison = CompareIdentifiers(left.Groups["core"].Value, right.Groups["core"].Value);
        if (comparison != 0)
        {
            return comparison;
        }

        Group leftPrerelease = left.Groups["prerelease"];
        Group rightPrerelease = right.Groups["prerelease"];
        if (leftPrerelease.Success != rightPrerelease.Success)
        {
            return leftPrerelease.Success ? -1 : 1;
        }

        if (leftPrerelease.Success)
        {
            comparison = CompareIdentifiers(leftPrerelease.Value, rightPrerelease.Value);
        }

        // Build metadata does not affect precedence. Break ties ordinally while
        // retaining the exact original spelling of a version in the manifest.
        return comparison != 0 ? comparison : string.CompareOrdinal(left.Value, right.Value);
    }

    private static int CompareIdentifiers(string left, string right)
    {
        string[] leftParts = left.Split('.');
        string[] rightParts = right.Split('.');
        for (int i = 0; i < Math.Min(leftParts.Length, rightParts.Length); i++)
        {
            string leftPart = leftParts[i];
            string rightPart = rightParts[i];
            bool leftNumeric = leftPart.All(char.IsAsciiDigit);
            bool rightNumeric = rightPart.All(char.IsAsciiDigit);
            if (leftNumeric != rightNumeric)
            {
                return leftNumeric ? -1 : 1;
            }

            // Numeric identifiers have no leading zeroes, so the digit count orders
            // values of different lengths without limiting their numeric range.
            int comparison = leftNumeric && leftPart.Length != rightPart.Length
                ? leftPart.Length.CompareTo(rightPart.Length)
                : string.CompareOrdinal(leftPart, rightPart);
            if (comparison != 0)
            {
                return comparison;
            }
        }

        return leftParts.Length.CompareTo(rightParts.Length);
    }
}
