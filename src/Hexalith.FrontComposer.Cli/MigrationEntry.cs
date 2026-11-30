namespace Hexalith.FrontComposer.Cli;

internal sealed record MigrationEntry(
    string DiagnosticId,
    string Kind,
    string Path,
    string What,
    string Expected,
    string Got,
    string Fix,
    string DocsLink,
    string? Diff,
    bool FormattingApplied = false)
{
    /// <summary>Creates the migration failure reported when repository boundaries cannot be verified.</summary>
    public static MigrationEntry UnreadableSubmoduleBoundaries(MigrationEdge edge)
        => new(
            "HFCM0004",
            "failed",
            ".gitmodules",
            "Submodule boundaries could not be verified; migration refused to write source files.",
            "The repository's .gitmodules file, when present, is readable.",
            "The submodule manifest could not be inspected or read.",
            "Restore access to the repository's .gitmodules file and rerun migration.",
            edge.DocsLink,
            null);
}
