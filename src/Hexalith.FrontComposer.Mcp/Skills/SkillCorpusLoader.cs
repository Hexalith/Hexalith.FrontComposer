using System.Reflection;
using System.Text;

namespace Hexalith.FrontComposer.Mcp.Skills;

public static class SkillCorpusLoader {
    private const string SkillResourcePrefix = "Hexalith.FrontComposer.Mcp.Skills.";

    public static SkillCorpusSnapshot LoadEmbedded() {
        Assembly assembly = typeof(SkillCorpusLoader).Assembly;
        SkillCorpusSource[] sources = [.. assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(SkillResourcePrefix, StringComparison.Ordinal) && name.EndsWith(".md", StringComparison.Ordinal))
            .OrderBy(name => name, StringComparer.Ordinal)
            .Select(name => new SkillCorpusSource(ToPath(name), ReadResource(assembly, name)))];

        return SkillCorpusParser.Parse(sources);
    }

    /// <summary>Converts an embedded skill resource name to its repository-relative Markdown path.</summary>
    /// <param name="resourceName">A name with the skill resource prefix followed by the build's relative path.</param>
    /// <returns>The skill path with forward-slash directory separators.</returns>
    internal static string ToPath(string resourceName)
        // The build's LogicalName keeps the directory separators in RecursiveDir and the
        // literal dots in both directory and file names.
        => "docs/skills/frontcomposer/" + resourceName[SkillResourcePrefix.Length..].Replace('\\', '/');

    private static string ReadResource(Assembly assembly, string resourceName) {
        // The resource name was just enumerated from the same assembly; a missing stream
        // means the assembly is corrupt. Surfacing that as a hard failure beats silently
        // emitting an empty source that would be rejected with a misleading "missing front
        // matter" diagnostic.
        using Stream? stream = assembly.GetManifestResourceStream(resourceName) ?? throw new InvalidOperationException($"Embedded skill resource '{resourceName}' is missing.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
