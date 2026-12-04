namespace Hexalith.FrontComposer.Shell.Tests.Governance;

/// <summary>Compares one scope's sealed declarations as a sorted multiset.</summary>
/// <param name="BeforeCount">Number of declarations in the previous inventory.</param>
/// <param name="BeforeSha256">Seal of the previous inventory.</param>
/// <param name="AfterCount">Number of declarations in the new inventory.</param>
/// <param name="AfterSha256">Seal of the new inventory.</param>
/// <param name="Added">Ordinally sorted declaration identities added to the inventory.</param>
/// <param name="Removed">Ordinally sorted declaration identities removed from the inventory.</param>
internal sealed record AnalyzerIdentifierInventoryDelta(
    int BeforeCount,
    string BeforeSha256,
    int AfterCount,
    string AfterSha256,
    IReadOnlyList<string> Added,
    IReadOnlyList<string> Removed)
{
    /// <summary>Reports exact additions and removals, preserving multiplicity for repeated identities.</summary>
    /// <param name="before">Previously sealed inventory for the scope.</param>
    /// <param name="after">Recomputed inventory for the same scope.</param>
    /// <returns>The before and after seals and the declaration delta.</returns>
    public static AnalyzerIdentifierInventoryDelta Compare(AnalyzerIdentifierInventory before, AnalyzerIdentifierInventory after)
    {
        List<string> added = [];
        List<string> removed = [];
        int previous = 0;
        int current = 0;

        while (previous < before.Count && current < after.Count)
        {
            string oldDeclaration = before.Declarations[previous];
            string newDeclaration = after.Declarations[current];
            int order = string.CompareOrdinal(oldDeclaration, newDeclaration);
            if (order < 0)
            {
                removed.Add(oldDeclaration);
                previous++;
            }
            else if (order > 0)
            {
                added.Add(newDeclaration);
                current++;
            }
            else
            {
                previous++;
                current++;
            }
        }

        for (; previous < before.Count; previous++)
        {
            removed.Add(before.Declarations[previous]);
        }

        for (; current < after.Count; current++)
        {
            added.Add(after.Declarations[current]);
        }

        return new(before.Count, before.Hash, after.Count, after.Hash, added.AsReadOnly(), removed.AsReadOnly());
    }
}
