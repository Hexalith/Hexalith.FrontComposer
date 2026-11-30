namespace Hexalith.FrontComposer.Cli;

internal static class MigrationJson {
    // Cap on accumulated diff previews. Entries after the budget is spent report a fixed
    // omission status in place of diff content.
    internal const int MaxAggregateDiffChars = 64_000;
    internal const int MaxPerEntryDiffChars = 8_000;

    public static object From(MigrationResult result) {
        int diffBudget = MaxAggregateDiffChars;
        return new {
            schemaVersion = "frontcomposer.cli.migrate.v1",
            applied = result.Applied,
            summary = new {
                changed = result.Summary.Changed,
                unchanged = result.Summary.Unchanged,
                skipped = result.Summary.Skipped,
                failed = result.Summary.Failed,
                manualOnly = result.Summary.ManualOnly,
                conflicts = result.Summary.Conflicts,
            },
            entries = result.Entries
                .OrderBy(x => x.Path, StringComparer.Ordinal)
                .ThenBy(x => x.DiagnosticId, StringComparer.Ordinal)
                .Select(x => new {
                    diagnosticId = x.DiagnosticId,
                    kind = x.Kind,
                    path = OutputSanitizer.Sanitize(x.Path),
                    what = OutputSanitizer.Sanitize(x.What),
                    expected = OutputSanitizer.Sanitize(x.Expected),
                    got = OutputSanitizer.Sanitize(x.Got),
                    fix = OutputSanitizer.Sanitize(x.Fix),
                    docsLink = OutputSanitizer.Sanitize(x.DocsLink),
                    diff = TakeDiffWithBudget(x.Diff, ref diffBudget),
                    formattingApplied = x.FormattingApplied,
                })
                .ToArray(),
        };
    }

    /// <summary>Renders a bounded diff preview and charges it against the remaining report budget.</summary>
    /// <param name="diff">The original diff, if present.</param>
    /// <param name="budget">The remaining budget in UTF-16 code units.</param>
    /// <returns>A diff preview, a fixed omission status, or an empty string.</returns>
    internal static string TakeDiffWithBudget(string? diff, ref int budget) {
        if (string.IsNullOrEmpty(diff)) {
            return string.Empty;
        }

        if (budget <= 0) {
            return "[diff omitted: aggregate diff budget exceeded]";
        }

        int allowed = Math.Min(budget, MaxPerEntryDiffChars);
        string sanitized = OutputSanitizer.SanitizeMultiLine(diff, allowed);
        budget -= sanitized.Length;
        return sanitized;
    }
}
