namespace Hexalith.FrontComposer.Cli;

/// <summary>The project source files discovered for migration or a failure that prevented discovery.</summary>
/// <param name="ProjectDirectory">The directory containing the selected project.</param>
/// <param name="Documents">Project documents available for planning.</param>
/// <param name="PreprocessorSymbols">Evaluated conditional-compilation symbols declared by the project.</param>
/// <param name="Failure">A sanitized explanation when project loading fails.</param>
internal sealed record ProjectDocumentSet(
    string ProjectDirectory,
    IReadOnlyList<ProjectDocument> Documents,
    IReadOnlyList<string> PreprocessorSymbols,
    string? Failure = null);
