using Hexalith.FrontComposer.Mcp.Skills;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Skills;

public sealed class SkillCorpusAggregateManifestVersionTests
{
    [Theory]
    [InlineData("9.0.0", "10.0.0", "10.0.0")]
    [InlineData("1.9.9", "1.10.0", "1.10.0")]
    [InlineData("1.0.9", "1.0.10", "1.0.10")]
    [InlineData("9.0.0", "2345678901234567890.0.0", "2345678901234567890.0.0")]
    [InlineData("1.0.0-preview", "1.0.0", "1.0.0")]
    [InlineData("1.0.0-rc.9", "1.0.0-rc.10", "1.0.0-rc.10")]
    [InlineData("1.0.0-rc", "1.0.0-rc.1", "1.0.0-rc.1")]
    [InlineData("1.0.0-rc.1", "1.0.0-rc.beta", "1.0.0-rc.beta")]
    [InlineData("1.0.0-rc.Beta", "1.0.0-rc.beta", "1.0.0-rc.beta")]
    [InlineData("1.0.0+build.z", "1.0.0+build.A", "1.0.0+build.z")]
    [InlineData("1.0.0+build.z", "1.0.1+build.A", "1.0.1+build.A")]
    [InlineData("1.0.0-rc.09", "1.0.0-rc.10", "1.0.0-rc.10")]
    [InlineData("1.0.0", "legacy", "1.0.0")]
    [InlineData("Legacy-a", "Legacy-Z", "Legacy-a")]
    public void Build_SelectsVersionIndependentlyOfResourceOrder(string first, string second, string expected)
    {
        SkillCorpusResource resource = SkillCorpusLoader.LoadEmbedded().Resources[0];
        SkillCorpusResource[] resources = [resource with { Version = first }, resource with { Version = second }];

        SkillCorpusAggregateManifestBuilder.Build(new SkillCorpusSnapshot(resources, [])).CorpusVersion.ShouldBe(expected);
        Array.Reverse(resources);
        SkillCorpusAggregateManifestBuilder.Build(new SkillCorpusSnapshot(resources, [])).CorpusVersion.ShouldBe(expected);
    }

    [Theory]
    [InlineData("0-local")]
    [InlineData("5-local")]
    [InlineData("legacy")]
    public void BuildPrefersSemanticVersionsOverLegacyLabels(string label)
    {
        SkillCorpusResource resource = SkillCorpusLoader.LoadEmbedded().Resources[0];
        SkillCorpusResource[] resources =
        [
            resource with { Version = "9.0.0" },
            resource with { Version = label },
            resource with { Version = "10.0.0" },
        ];

        SkillCorpusAggregateManifestBuilder.Build(new SkillCorpusSnapshot(resources, [])).CorpusVersion.ShouldBe("10.0.0");
        Array.Reverse(resources);
        SkillCorpusAggregateManifestBuilder.Build(new SkillCorpusSnapshot(resources, [])).CorpusVersion.ShouldBe("10.0.0");
    }

    [Fact]
    public void Build_EmptyCorpus_UsesZeroVersion()
    {
        SkillCorpusAggregateManifestBuilder.Build(new SkillCorpusSnapshot([], [])).CorpusVersion.ShouldBe("0.0.0");
    }

    [Fact]
    public void Build_ShippedCorpus_RetainsExistingVersion()
    {
        SkillCorpusAggregateManifestBuilder.Build(SkillCorpusLoader.LoadEmbedded()).CorpusVersion.ShouldBe("2.0.0");
    }
}
