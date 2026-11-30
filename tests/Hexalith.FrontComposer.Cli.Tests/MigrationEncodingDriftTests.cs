using System.Text;

using Shouldly;

using Xunit;

namespace Hexalith.FrontComposer.Cli.Tests;

/// <summary>Tests apply-time protection for changes to the source encoding.</summary>
public sealed class MigrationEncodingDriftTests
{
    private const string OriginalSource = "services.AddFrontComposerDebugOverlay();";

    /// <summary>Rejects encoding-only edits between planning and apply and preserves their on-disk bytes.</summary>
    [Theory]
    [InlineData("utf8", "utf8-bom")]
    [InlineData("utf8-bom", "utf8")]
    [InlineData("utf8-bom", "utf16-le")]
    [InlineData("utf16-le", "utf16-be")]
    public async Task ApplyRejectsEncodingDriftWithoutOverwritingSourceAsync(string originalEncoding, string replacementEncoding)
    {
        using var fixture = CliFixture.Create();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        string project = fixture.WriteProject("Acme.App", "net10.0");
        string source = fixture.WriteSource("Acme.App", "Program.cs", OriginalSource);
        await File.WriteAllTextAsync(source, OriginalSource, SelectEncoding(originalEncoding), cancellationToken);
        MigrationEdge edge = MigrationCatalog.Resolve("9.1.0", "9.2.0")!;
        MigrationPlan plan = await MigrationPlanner.PlanAsync(project, edge, cancellationToken);
        plan.FileEdits.Count.ShouldBe(1);
        byte[] originalBytes = await File.ReadAllBytesAsync(source, cancellationToken);

        await File.WriteAllTextAsync(source, OriginalSource, SelectEncoding(replacementEncoding), cancellationToken);
        byte[] replacementBytes = await File.ReadAllBytesAsync(source, cancellationToken);
        replacementBytes.SequenceEqual(originalBytes).ShouldBeFalse();
        (await File.ReadAllTextAsync(source, cancellationToken)).ShouldBe(OriginalSource);
        MigrationResult result = await MigrationApplier.ApplyAsync(plan, cancellationToken);

        result.Applied.ShouldBeFalse();
        result.Summary.Failed.ShouldBe(1);
        result.Summary.Changed.ShouldBe(0);
        MigrationEntry failure = result.Entries.Single();
        failure.Path.ShouldBe("Program.cs");
        failure.DiagnosticId.ShouldBe("HFCM0004");
        failure.What.ShouldContain("encoding or byte-order mark");
        (await File.ReadAllBytesAsync(source, cancellationToken)).ShouldBe(replacementBytes);
    }

    /// <summary>Applies a plan and retains the original BOM when no encoding drift occurred.</summary>
    [Fact]
    public async Task ApplyPreservesTheUnchangedEncodingAsync()
    {
        using var fixture = CliFixture.Create();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        string project = fixture.WriteProject("Acme.App", "net10.0");
        string source = fixture.WriteSource("Acme.App", "Program.cs", OriginalSource);
        await File.WriteAllTextAsync(source, OriginalSource, Encoding.Unicode, cancellationToken);
        MigrationEdge edge = MigrationCatalog.Resolve("9.1.0", "9.2.0")!;
        MigrationPlan plan = await MigrationPlanner.PlanAsync(project, edge, cancellationToken);

        MigrationResult result = await MigrationApplier.ApplyAsync(plan, cancellationToken);

        result.Applied.ShouldBeTrue();
        result.Summary.Changed.ShouldBe(1);
        byte[] updatedBytes = await File.ReadAllBytesAsync(source, cancellationToken);
        updatedBytes.AsSpan().StartsWith(Encoding.Unicode.Preamble).ShouldBeTrue();
        (await File.ReadAllTextAsync(source, cancellationToken)).ShouldContain("AddFrontComposerDevMode");
    }

    private static Encoding SelectEncoding(string encoding)
        => encoding switch
        {
            "utf8" => new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            "utf8-bom" => Encoding.UTF8,
            "utf16-le" => Encoding.Unicode,
            "utf16-be" => Encoding.BigEndianUnicode,
            _ => throw new ArgumentOutOfRangeException(nameof(encoding)),
        };
}
