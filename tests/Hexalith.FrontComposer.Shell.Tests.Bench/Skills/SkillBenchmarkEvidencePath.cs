namespace Hexalith.FrontComposer.Mcp.Skills;

public static class SkillBenchmarkEvidencePath {
    public static string NormalizeUnderRoot(string evidenceRoot, string artifactName) {
        ArgumentException.ThrowIfNullOrWhiteSpace(evidenceRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(artifactName);

        if (Path.IsPathRooted(artifactName)) {
            throw new InvalidOperationException("evidence path must be relative");
        }

        try {
            // An evidence file must be a descendant of the approved root.
            return SkillCorpusReferenceValidator.ResolveUnderRoot(evidenceRoot, artifactName, false)
                ?? throw new InvalidOperationException("evidence path escapes approved root");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) {
            throw new InvalidOperationException("evidence path could not be resolved", ex);
        }
    }
}
