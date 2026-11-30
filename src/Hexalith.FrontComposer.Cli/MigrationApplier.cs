namespace Hexalith.FrontComposer.Cli;

internal static class MigrationApplier {
    public static async Task<MigrationResult> ApplyAsync(MigrationPlan plan, CancellationToken cancellationToken) {
        List<MigrationEntry> entries = [.. plan.Entries.Where(x => x.Kind != "safe-fix")];
        List<MigrationEntry> changed = [];
        if (plan.FileEdits.Count == 0)
        {
            return ToResult(entries);
        }

        PlannedFileEdit[] orderedEdits = plan.FileEdits.OrderBy(x => x.RelativePath, StringComparer.Ordinal).ToArray();
        for (int index = 0; index < orderedEdits.Length; index++) {
            PlannedFileEdit edit = orderedEdits[index];
            try {
                cancellationToken.ThrowIfCancellationRequested();
                HashSet<string>? submoduleRoots = SubmoduleBoundaryReader.Read(plan.ProjectDirectory);
                if (submoduleRoots is null)
                {
                    entries.Add(MigrationEntry.UnreadableSubmoduleBoundaries(plan.Edge));
                    break;
                }

                if (!IsWriteTargetSafe(plan, edit, submoduleRoots))
                {
                    entries.Add(Failed(edit, plan.Edge, "Resolved write target changed or became unsafe between planning and apply."));
                    continue;
                }

                SourceFileContent current;
                try {
                    current = await SourceFile.ReadAsync(edit.FullPath, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.DecoderFallbackException) {
                    entries.Add(Failed(edit, plan.Edge, "Source file could not be re-read during apply."));
                    continue;
                }

                if (!string.Equals(MigrationPlanner.Hash(current.Text), edit.OriginalHash, StringComparison.Ordinal)) {
                    entries.Add(Failed(edit, plan.Edge, "Source content changed between planning and apply."));
                    continue;
                }

                if (current.Encoding.CodePage != edit.OriginalContent.Encoding.CodePage
                    || !current.Encoding.Preamble.SequenceEqual(edit.OriginalContent.Encoding.Preamble)) {
                    entries.Add(Failed(edit, plan.Edge, "Source encoding or byte-order mark changed between planning and apply."));
                    continue;
                }

                // The source read can yield, so refresh repository boundaries at the write boundary.
                submoduleRoots = SubmoduleBoundaryReader.Read(plan.ProjectDirectory);
                if (submoduleRoots is null)
                {
                    entries.Add(MigrationEntry.UnreadableSubmoduleBoundaries(plan.Edge));
                    break;
                }

                if (!IsWriteTargetSafe(plan, edit, submoduleRoots))
                {
                    entries.Add(Failed(edit, plan.Edge, "Resolved write target changed or became unsafe between planning and apply."));
                    continue;
                }

                bool written = await SourceFile.TryWriteAsync(
                    edit.FullPath,
                    edit.UpdatedText,
                    edit.OriginalContent.Encoding,
                    () =>
                    {
                        submoduleRoots = SubmoduleBoundaryReader.Read(plan.ProjectDirectory);
                        return submoduleRoots is not null && IsWriteTargetSafe(plan, edit, submoduleRoots);
                    },
                    cancellationToken).ConfigureAwait(false);
                if (submoduleRoots is null)
                {
                    entries.Add(MigrationEntry.UnreadableSubmoduleBoundaries(plan.Edge));
                    break;
                }

                if (!written)
                {
                    entries.Add(Failed(edit, plan.Edge, "Resolved write target changed or became unsafe between planning and apply."));
                    continue;
                }

                changed.AddRange(edit.Entries);
            }
            catch (OperationCanceledException) {
                entries.AddRange(orderedEdits.Skip(index).Select(unwritten =>
                    Failed(unwritten, plan.Edge, "Migration apply was cancelled before this file was written.") with {
                        Got = "Cancellation requested.",
                        Fix = "Rerun migration to apply the remaining edits.",
                    }));
                break;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
                entries.Add(Failed(edit, plan.Edge, "Source file could not be written."));
            }
        }

        return ToResult([.. entries, .. changed]);
    }

    private static bool IsWriteTargetSafe(MigrationPlan plan, PlannedFileEdit edit, HashSet<string> submoduleRoots)
        => string.Equals(PathUtilities.Canonical(edit.FullPath), edit.CanonicalPath, PathUtilities.PathComparison)
            && WriteSafetyPolicy.IsAllowed(plan.ProjectDirectory, edit.FullPath, submoduleRoots);

    private static MigrationResult ToResult(List<MigrationEntry> entries)
    {
        List<MigrationEntry> final = [.. entries.OrderBy(x => x.Path, StringComparer.Ordinal).ThenBy(x => x.DiagnosticId, StringComparer.Ordinal).ThenBy(x => x.Kind, StringComparer.Ordinal)];
        // `Applied` reports whether apply ran to completion AND every planned write succeeded.
        // Cancellation OR any per-file Failed entry flips it to false so callers cannot mistake
        // a partial-write run for a clean apply.
        bool appliedClean = !final.Any(x => x.Kind == "failed");
        return new MigrationResult(appliedClean, final, MigrationSummary.From(final));
    }

    private static MigrationEntry Failed(PlannedFileEdit edit, MigrationEdge edge, string reason)
        => new(
            "HFCM0004",
            "failed",
            edit.RelativePath,
            reason,
            "Plan path and source hash remain stable until write.",
            "Plan drift detected.",
            "Re-run migration after reviewing source changes.",
            edge.DocsLink,
            null);
}
