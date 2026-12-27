namespace Hexalith.FrontComposer.AppHost;

/// <summary>Locates the selected EventStore sample owner for isolated verification only.</summary>
internal sealed class VerificationSample : IProjectMetadata
{
    /// <inheritdoc />
    public string ProjectPath => ProjectMetadataPaths.GetProjectPath("Hexalith.EventStore",
        "samples", "Hexalith.EventStore.Sample", "Hexalith.EventStore.Sample.csproj");

    /// <inheritdoc />
    public bool SuppressBuild => true;
}
