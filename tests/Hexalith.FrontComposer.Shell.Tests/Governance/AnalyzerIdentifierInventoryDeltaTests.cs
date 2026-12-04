using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Governance;

/// <summary>Checks that declaration deltas agree with both inventory seals.</summary>
public sealed class AnalyzerIdentifierInventoryDeltaTests
{
    [Fact]
    public void CompareReportsExactSortedChangesIncludingRepeatedIdentities()
    {
        const string firstPath = "tests/First.cs";
        const string secondPath = "tests/Second.cs";
        const string beforeFirst = """
            public class Fixture
            {
                public void Z_Removed() { }
                public void B_Overload(int value) { }
                public void B_Overload(string value) { }
                public void C_Unchanged() { }
            }
            """;
        const string afterFirst = """
            public class Fixture
            {
                public void C_Unchanged() { }
                public void B_Overload(int value) { }
                public void A_Added() { }
            }
            """;
        const string beforeSecond = "public class Second { public void X_Removed() { } }";
        const string afterSecond = "public class Second { public void Z_Added() { } }";
        AnalyzerIdentifierInventory before = AnalyzerIdentifierInventory.FromSources([(secondPath, beforeSecond), (firstPath, beforeFirst)]);
        AnalyzerIdentifierInventory after = AnalyzerIdentifierInventory.FromSources([(secondPath, afterSecond), (firstPath, afterFirst)]);

        AnalyzerIdentifierInventoryDelta delta = AnalyzerIdentifierInventoryDelta.Compare(before, after);

        delta.Added.ShouldBe([
            "tests/First.cs|Method|A_Added",
            "tests/Second.cs|Method|Z_Added",
        ]);
        delta.Removed.ShouldBe([
            "tests/First.cs|Method|B_Overload",
            "tests/First.cs|Method|Z_Removed",
            "tests/Second.cs|Method|X_Removed",
        ]);
        List<string> reconstructed = [.. before.Declarations];
        foreach (string declaration in delta.Removed)
        {
            reconstructed.Remove(declaration).ShouldBeTrue();
        }

        reconstructed.AddRange(delta.Added);
        reconstructed.Sort(StringComparer.Ordinal);
        reconstructed.ShouldBe(after.Declarations);
        delta.BeforeCount.ShouldBe(before.Declarations.Count);
        delta.AfterCount.ShouldBe(reconstructed.Count);
        delta.BeforeSha256.ShouldBe(HashDeclarations(before.Declarations));
        delta.AfterSha256.ShouldBe(HashDeclarations(reconstructed));
    }

    [Fact]
    public void CompareUnchangedScopesReportsTheSameSealAndNoChanges()
    {
        AnalyzerIdentifierInventory inventory = AnalyzerIdentifierInventory.FromSources([
            ("tests/Fixture.cs", "public class Fixture { public void A_Test() { } }"),
        ]);

        AnalyzerIdentifierInventoryDelta delta = AnalyzerIdentifierInventoryDelta.Compare(inventory, inventory);

        delta.Added.ShouldBeEmpty();
        delta.Removed.ShouldBeEmpty();
        delta.BeforeCount.ShouldBe(1);
        delta.AfterCount.ShouldBe(delta.BeforeCount);
        delta.BeforeSha256.ShouldBe(inventory.Hash);
        delta.AfterSha256.ShouldBe(delta.BeforeSha256);
    }

    [Fact]
    public void ReviewedHistoricalReceiptKeepsItsExactDeclarationDelta()
    {
        string path = Path.Combine(CiGovernanceTests.RepositoryRoot(), "_bmad-output", "implementation-artifacts",
            "spec-dw-1727-identifier-reseal-provenance.json");
        using JsonDocument receipt = JsonDocument.Parse(File.ReadAllText(path));

        // Pin the reviewed revisions, both seals, and every added/removed declaration.
        // This is historical evidence, not a moving baseline for future re-seals.
        byte[] canonical = JsonSerializer.SerializeToUtf8Bytes(receipt.RootElement);
        Convert.ToHexString(SHA256.HashData(canonical)).ToLowerInvariant().ShouldBe(
            "fb1a51831223927fcc818d4d5db588f3dbc2159bbcfa043f75aa39196ff9c2c5");
    }

    private static string HashDeclarations(IEnumerable<string> declarations)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', declarations)))).ToLowerInvariant();
}
