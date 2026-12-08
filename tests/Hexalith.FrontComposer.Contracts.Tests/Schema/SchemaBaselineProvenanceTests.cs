using Hexalith.FrontComposer.Contracts.Schema;

using Shouldly;

using Xunit;

namespace Hexalith.FrontComposer.Contracts.Tests.Schema;

/// <summary>
/// Verifies validation and normalization contracts on <see cref="SchemaBaselineProvenance"/>.
/// </summary>
public sealed class SchemaBaselineProvenanceTests
{
    /// <summary>
    /// Verifies that surrounding whitespace on <c>fingerprintAlgorithm</c> is trimmed and stored in normalized form.
    /// </summary>
    /// <param name="rawAlgorithm">The raw algorithm identifier including surrounding whitespace.</param>
    /// <param name="expectedAlgorithm">The expected normalized algorithm identifier.</param>
    [Theory]
    [InlineData("  " + SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1 + "  ", SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1)]
    [InlineData("\t" + SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1 + "\r\n", SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1)]
    [InlineData("\u00A0" + SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1 + "\u00A0", SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1)]
    [InlineData(" " + SchemaFingerprintAlgorithm.Sha256SourceToolsBlobV1 + "\n", SchemaFingerprintAlgorithm.Sha256SourceToolsBlobV1)]
    public void ConstructorTrimsLeadingAndTrailingWhitespaceOnFingerprintAlgorithm(
        string rawAlgorithm,
        string expectedAlgorithm)
    {
        SchemaBaselineProvenance provenance = CreateProvenance(rawAlgorithm);

        provenance.FingerprintAlgorithm.ShouldBe(expectedAlgorithm);
    }

    /// <summary>
    /// Verifies that an already normalized algorithm identifier is preserved unchanged.
    /// </summary>
    [Fact]
    public void ConstructorPreservesAlreadyTrimmedFingerprintAlgorithm()
    {
        SchemaBaselineProvenance provenance = CreateProvenance(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1);

        provenance.FingerprintAlgorithm.ShouldBe(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1);
    }

    /// <summary>
    /// Verifies that a null <c>fingerprintAlgorithm</c> is rejected with <see cref="ArgumentNullException"/>.
    /// </summary>
    [Fact]
    public void ConstructorRejectsNullFingerprintAlgorithm()
    {
        ArgumentNullException exception = Should.Throw<ArgumentNullException>(() => CreateProvenance(null!));

        exception.ParamName.ShouldBe("fingerprintAlgorithm");
    }

    /// <summary>
    /// Verifies that empty or whitespace-only <c>fingerprintAlgorithm</c> values are rejected.
    /// </summary>
    /// <param name="blankAlgorithm">An empty or whitespace-only algorithm string.</param>
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    [InlineData("\u00A0")]
    public void ConstructorRejectsEmptyOrWhitespaceOnlyFingerprintAlgorithm(string blankAlgorithm)
    {
        ArgumentException exception = Should.Throw<ArgumentException>(() => CreateProvenance(blankAlgorithm));

        exception.ParamName.ShouldBe("fingerprintAlgorithm");
    }

    /// <summary>
    /// Verifies that <c>fingerprintAlgorithm</c> values containing internal whitespace are rejected even when padded.
    /// </summary>
    /// <param name="malformedAlgorithm">An algorithm string containing internal whitespace.</param>
    [Theory]
    [InlineData("sha256 canonical")]
    [InlineData("  sha256 canonical  ")]
    [InlineData("frontcomposer.schema.sha256. canonical-json.v1")]
    [InlineData("frontcomposer.schema.sha256\tcanonical-json.v1")]
    [InlineData("frontcomposer.schema.sha256\ncanonical-json.v1")]
    [InlineData("frontcomposer.schema.sha256\u00A0canonical-json.v1")]
    public void ConstructorRejectsInternalWhitespaceInFingerprintAlgorithm(string malformedAlgorithm)
    {
        ArgumentException exception = Should.Throw<ArgumentException>(() => CreateProvenance(malformedAlgorithm));

        exception.ParamName.ShouldBe("fingerprintAlgorithm");
        exception.Message.ShouldContain("internal whitespace");
    }

    /// <summary>
    /// Verifies that tightening <c>fingerprintAlgorithm</c> validation does not relax safe-identifier enforcement.
    /// </summary>
    [Fact]
    public void ConstructorStillEnforcesSafeIdentifierOnPackageOwnerAndFixtureId()
    {
        Should.Throw<ArgumentException>(() => new SchemaBaselineProvenance(
            SchemaContractFamily.ProjectionResource,
            "frontcomposer.projection-resource.v1",
            SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1,
            "../etc/passwd",
            "baseline-known-v1",
            requiresMigrationGuide: false)).ParamName.ShouldBe("packageOwner");

        Should.Throw<ArgumentException>(() => new SchemaBaselineProvenance(
            SchemaContractFamily.ProjectionResource,
            "frontcomposer.projection-resource.v1",
            SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1,
            "Hexalith.FrontComposer",
            "../baseline",
            requiresMigrationGuide: false)).ParamName.ShouldBe("fixtureId");
    }

    private static SchemaBaselineProvenance CreateProvenance(string fingerprintAlgorithm)
        => new(
            SchemaContractFamily.ProjectionResource,
            "frontcomposer.projection-resource.v1",
            fingerprintAlgorithm,
            "Hexalith.FrontComposer",
            "baseline-known-v1",
            requiresMigrationGuide: false);
}
