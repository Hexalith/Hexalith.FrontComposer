using System.Collections;

namespace Hexalith.FrontComposer.Cli.Tests;

/// <summary>Runs a fixture action when apply reports a completed write.</summary>
/// <param name="entries">The entries to report for the completed write.</param>
/// <param name="onApplied">The action to run after those entries are enumerated.</param>
internal sealed class AfterAppliedMigrationEntries(
    IReadOnlyList<MigrationEntry> entries,
    Action onApplied) : IReadOnlyList<MigrationEntry>
{
    /// <inheritdoc />
    public int Count => entries.Count;

    /// <inheritdoc />
    public MigrationEntry this[int index] => entries[index];

    /// <inheritdoc />
    public IEnumerator<MigrationEntry> GetEnumerator()
    {
        foreach (MigrationEntry entry in entries)
        {
            yield return entry;
        }

        onApplied();
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
