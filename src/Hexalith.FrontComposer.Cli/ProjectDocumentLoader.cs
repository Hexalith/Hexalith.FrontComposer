using System.IO.Enumeration;
using System.Xml;
using System.Xml.Linq;

using Microsoft.CodeAnalysis.CSharp;

namespace Hexalith.FrontComposer.Cli;

internal static class ProjectDocumentLoader {
    private const string LegacyMsBuildNamespace = "http://schemas.microsoft.com/developer/msbuild/2003";

    public static bool HasTopLevelImports(string projectPath) {
        XElement? project = ReadProject(projectPath).Project;
        return project?.Elements().Any(x => string.Equals(x.Name.LocalName, "Import", StringComparison.Ordinal)) == true;
    }

    public static ProjectDocumentSet Load(string projectPath) {
        string projectFullPath = Path.GetFullPath(projectPath);
        string projectDirectory = Path.GetDirectoryName(projectFullPath)!;
        (XElement? project, string? failure) = ReadProject(projectFullPath);
        if (project is null) {
            return new ProjectDocumentSet(projectDirectory, [], [], failure);
        }

        List<ProjectDocument> documents = [];
        List<(string Include, string Exclude, string? Link)> compileItems = project
            .Descendants()
            .Where(x => string.Equals(x.Name.LocalName, "Compile", StringComparison.Ordinal))
            .Select(x => (
                (string?)x.Attribute("Include") ?? string.Empty,
                (string?)x.Attribute("Exclude") ?? string.Empty,
                (string?)x.Attribute("Link")))
            .Where(x => !string.IsNullOrWhiteSpace(x.Item1))
            .ToList();

        XElement[] properties = [.. UnconditionalItems(project, "PropertyGroup")];
        bool sdkProject = !string.IsNullOrWhiteSpace((string?)project.Attribute("Sdk"))
            || project.Elements(project.Name.Namespace + "Sdk").Any();
        try
        {
            if ((sdkProject || compileItems.Count == 0) && AllowsDefaultCompileItems(properties))
            {
                string excludes = DefaultCompileExcludes(project, projectDirectory, properties, sdkProject);
                documents.AddRange(EnumerateGlob(projectDirectory, "**/*.cs", excludes, link: null));
            }

            foreach ((string include, string exclude, string? link) in compileItems)
            {
                documents.AddRange(EnumerateGlob(projectDirectory, include, exclude, link));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new ProjectDocumentSet(projectDirectory, [], [], "Project source files could not be enumerated during migration planning.");
        }

        string[] preprocessorSymbols = ResolvePreprocessorSymbols(properties);

        return new ProjectDocumentSet(
            projectDirectory,
            documents
                .GroupBy(x => Path.GetFullPath(x.FullPath), PathUtilities.PathComparer)
                .Select(group => group.FirstOrDefault(document => !PathUtilities.HasLinkedPathSegment(projectDirectory, document.FullPath)) ?? group.First())
                .OrderBy(x => x.RelativePath, StringComparer.Ordinal)
                .ToArray(),
            preprocessorSymbols);
    }

    private static bool AllowsDefaultCompileItems(XElement[] properties)
    {
        return !IsDisabled("EnableDefaultItems") && !IsDisabled("EnableDefaultCompileItems");

        bool IsDisabled(string name) => string.Equals(
            LastPropertyValue(properties, name),
            "false",
            StringComparison.OrdinalIgnoreCase);
    }

    // These declarations affect the implicit glob. Each explicit Include still has its own Exclude.
    private static string DefaultCompileExcludes(XElement project, string projectDirectory, XElement[] properties, bool sdkProject)
    {
        string[] declaredExcludes = [
            .. ResolveExclusionProperty(properties, "DefaultItemExcludes"),
            .. ResolveExclusionProperty(properties, "DefaultExcludesInProjectFolder"),
        ];
        IEnumerable<string> removed = UnconditionalItems(project, "ItemGroup")
            .Where(item => item.Name.LocalName == "Compile")
            .Select(item => (string?)item.Attribute("Remove"))
            .OfType<string>();
        string?[] sdkExcludes = sdkProject
            ? [
                "**/.*/**",
                .. ResolveExclusionProperty(properties, "DefaultItemExcludesInProjectFolder"),
                LiteralOutputExclusion(projectDirectory, LastPropertyValue(properties, "BaseOutputPath")),
                LiteralOutputExclusion(projectDirectory, LastPropertyValue(properties, "BaseIntermediateOutputPath")),
            ]
            : [];
        return string.Join(';', ["bin/**", "obj/**", .. sdkExcludes, .. declaredExcludes, .. removed]);
    }

    private static string? LastPropertyValue(XElement[] properties, string name)
        => properties.LastOrDefault(property => string.Equals(property.Name.LocalName, name, StringComparison.OrdinalIgnoreCase))?.Value.Trim();

    private static string? LiteralOutputExclusion(string projectDirectory, string? value)
    {
        if (string.IsNullOrEmpty(value)
            || value.AsSpan().IndexOfAny("*?;") >= 0
            || value.Contains("$(", StringComparison.Ordinal)
            || value.Contains("@(", StringComparison.Ordinal)
            || value.Contains("%(", StringComparison.Ordinal))
        {
            return null;
        }

        try
        {
            string directory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(
                value.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar), projectDirectory));
            if (string.Equals(directory, projectDirectory, PathUtilities.PathComparison))
            {
                return "**";
            }

            string relative = PathUtilities.ToProjectRelative(projectDirectory, directory);
            return relative == PathUtilities.RedactedPathSentinel ? null : relative + "/**";
        }
        catch (Exception ex) when (ex is ArgumentException or PathTooLongException or NotSupportedException)
        {
            return null;
        }
    }

    private static List<string> ResolveExclusionProperty(XElement[] properties, string name)
    {
        string selfReference = $"$({name})";
        List<string> patterns = [];
        foreach (XElement property in properties.Where(property => string.Equals(property.Name.LocalName, name, StringComparison.OrdinalIgnoreCase)))
        {
            string[] parts = property.Value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            // A literal assignment replaces the property. A standalone self-reference retains
            // its earlier patterns without expanding a repeated reference into duplicate entries.
            if (!parts.Contains(selfReference, StringComparer.OrdinalIgnoreCase))
            {
                patterns.Clear();
            }

            patterns.AddRange(parts.Where(part => !string.Equals(part, selfReference, StringComparison.OrdinalIgnoreCase)));
        }

        return patterns;
    }

    private static string[] ResolvePreprocessorSymbols(XElement[] properties)
    {
        const string selfReference = "$(DefineConstants)";
        List<string> symbols = [];
        HashSet<string> seen = new(StringComparer.Ordinal);
        foreach (XElement property in properties.Where(property => string.Equals(property.Name.LocalName, "DefineConstants", StringComparison.OrdinalIgnoreCase)))
        {
            string[] parts = property.Value.Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            // A literal assignment replaces the property. A standalone self-reference retains
            // earlier symbols without expanding repeated references into duplicate entries.
            if (!parts.Contains(selfReference, StringComparer.OrdinalIgnoreCase))
            {
                symbols.Clear();
                seen.Clear();
            }

            foreach (string part in parts)
            {
                if (string.Equals(part, selfReference, StringComparison.OrdinalIgnoreCase)
                    || part.Contains("$(", StringComparison.Ordinal)
                    || part.Contains("@(", StringComparison.Ordinal)
                    || part.Contains("%(", StringComparison.Ordinal))
                {
                    continue;
                }

                foreach (string candidate in part.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (IsValidPreprocessorSymbol(candidate) && seen.Add(candidate))
                    {
                        symbols.Add(candidate);
                    }
                }
            }
        }

        return [.. symbols];
    }

    private static bool IsValidPreprocessorSymbol(string symbol)
        => SyntaxFacts.IsValidIdentifier(symbol)
            && !string.Equals(symbol, "true", StringComparison.Ordinal)
            && !string.Equals(symbol, "false", StringComparison.Ordinal);

    private static IEnumerable<XElement> UnconditionalItems(XElement project, string groupName)
        => project.Elements(project.Name.Namespace + groupName)
            .Where(group => group.Attribute("Condition") is null)
            .SelectMany(group => group.Elements())
            .Where(item => item.Attribute("Condition") is null);

    private static (XElement? Project, string? Failure) ReadProject(string projectPath)
    {
        try
        {
            XElement? root = XDocument.Load(projectPath).Root;
            return root is not null
                && root.Name.LocalName == "Project"
                && root.Name.NamespaceName is "" or LegacyMsBuildNamespace
                ? (root, null)
                : (null, "Project file does not have an MSBuild Project root.");
        }
        catch (Exception ex) when (ex is XmlException or IOException or UnauthorizedAccessException)
        {
            string failure = ex switch
            {
                XmlException => "Project file contains malformed XML.",
                FileNotFoundException or DirectoryNotFoundException => "Project file was not found during migration planning.",
                UnauthorizedAccessException => "Project file could not be read because access was denied.",
                _ => "Project file could not be read during migration planning.",
            };
            return (null, failure);
        }
    }

    private static IEnumerable<ProjectDocument> EnumerateGlob(string projectDirectory, string include, string exclude, string? link) {
        string[][] excludes = [.. exclude.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(pattern => pattern.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries)
                .SkipWhile(segment => segment == ".").ToArray())
            .Where(segments => segments.Length > 0)];
        string projectRoot = PathUtilities.Canonical(projectDirectory);
        string projectRootWithSep = projectRoot.EndsWith(Path.DirectorySeparatorChar)
            ? projectRoot
            : projectRoot + Path.DirectorySeparatorChar;

        foreach (string pattern in include.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) {
            foreach (string path in Expand(projectDirectory, pattern, excludes, hasLink: !string.IsNullOrWhiteSpace(link))) {
                string canonical = PathUtilities.Canonical(path);
                bool insideProject = string.Equals(canonical, projectRoot, PathUtilities.PathComparison)
                    || canonical.StartsWith(projectRootWithSep, PathUtilities.PathComparison);

                if (!insideProject) {
                    // P-D5 / AC23: a Compile Include that resolves outside the project root is allowed only when the element
                    // declares a Link attribute. The link target is then treated as project-relative for reporting.
                    if (string.IsNullOrWhiteSpace(link)) {
                        continue;
                    }

                    string linkRelative = link.Replace('\\', '/').TrimStart('/');
                    // Reject `..` traversal and rooted Link values; the link must be a clean project-relative path.
                    if (Path.IsPathRooted(linkRelative) || linkRelative.Split('/').Any(s => s == "..")) {
                        continue;
                    }

                    yield return new ProjectDocument(path, linkRelative);
                    continue;
                }

                string relative = PathUtilities.ToProjectRelative(projectDirectory, path);
                if (relative == PathUtilities.RedactedPathSentinel || IsExcluded(relative, excludes)) {
                    continue;
                }

                yield return new ProjectDocument(path, relative);
            }
        }
    }

    private static IEnumerable<string> Expand(string projectDirectory, string pattern, string[][] excludes, bool hasLink) {
        string normalized = pattern.Replace('\\', '/');
        if (!normalized.Contains('*', StringComparison.Ordinal)) {
            string path;
            try {
                path = Path.GetFullPath(normalized.Replace('/', Path.DirectorySeparatorChar), projectDirectory);
            }
            catch (Exception ex) when (ex is ArgumentException or PathTooLongException or NotSupportedException) {
                return [];
            }

            return !IsExcludedBeforeProbe(projectDirectory, path, excludes, hasLink, directory: false)
                && GetExistingPathAttributes(path) is FileAttributes attributes && (attributes & FileAttributes.Directory) == 0
                ? [path]
                : [];
        }

        if (normalized is "**/*.cs" or "**.cs") {
            return EnumerateFiles(projectDirectory, projectDirectory, "*.cs", SearchOption.AllDirectories, excludes);
        }

        string filePattern = Path.GetFileName(normalized);
        string directoryPart = normalized[..^filePattern.Length].TrimEnd('/');
        SearchOption search = directoryPart.EndsWith("**", StringComparison.Ordinal) || normalized.Contains("/**/", StringComparison.Ordinal)
            ? SearchOption.AllDirectories
            : SearchOption.TopDirectoryOnly;
        string root = directoryPart.Replace("/**", string.Empty).TrimEnd('/');
        string searchRoot;
        try {
            searchRoot = string.IsNullOrWhiteSpace(root)
                ? projectDirectory
                : Path.GetFullPath(root.Replace('/', Path.DirectorySeparatorChar), projectDirectory);
        }
        catch (Exception ex) when (ex is ArgumentException or PathTooLongException or NotSupportedException) {
            return [];
        }

        return !IsExcludedBeforeProbe(projectDirectory, searchRoot, excludes, hasLink, directory: true)
            && GetExistingPathAttributes(searchRoot) is FileAttributes rootAttributes && (rootAttributes & FileAttributes.Directory) != 0
            ? EnumerateFiles(projectDirectory, searchRoot, filePattern, search, excludes)
            : [];
    }

    private static bool IsExcludedBeforeProbe(string projectDirectory, string path, string[][] excludes, bool hasLink, bool directory)
    {
        if (hasLink || excludes.Length == 0)
        {
            return false;
        }

        // Unlinked includes can only report project-relative files. Links need the later canonical path check.
        string relativePath = PathUtilities.ToProjectRelative(projectDirectory, path);
        return relativePath != PathUtilities.RedactedPathSentinel && IsExcluded(relativePath, excludes, directory);
    }

    private static FileAttributes? GetExistingPathAttributes(string path)
    {
        try
        {
            return File.GetAttributes(path);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    private static IEnumerable<string> EnumerateFiles(string projectDirectory, string searchRoot, string pattern, SearchOption search, string[][] excludes) {
        if (search == SearchOption.TopDirectoryOnly || excludes.Length == 0) {
            return Directory.EnumerateFiles(searchRoot, pattern, search);
        }

        return EnumerateIncludedDirectories(projectDirectory, searchRoot, pattern, excludes);
    }

    private static IEnumerable<string> EnumerateIncludedDirectories(string projectDirectory, string searchRoot, string pattern, string[][] excludes) {
        Stack<string> pendingDirectories = new();
        pendingDirectories.Push(searchRoot);
        while (pendingDirectories.TryPop(out string? directory)) {
            foreach (string path in Directory.EnumerateFiles(directory, pattern)) {
                yield return path;
            }

            foreach (string child in Directory.EnumerateDirectories(directory)) {
                string relativePath = PathUtilities.ToProjectRelative(projectDirectory, child);
                if (!IsExcluded(relativePath, excludes, directory: true)) {
                    pendingDirectories.Push(child);
                }
            }
        }
    }

    private static bool IsExcluded(string relativePath, string[][] excludes, bool directory = false)
    {
        if (excludes.Length == 0)
        {
            return false;
        }

        string[] path = relativePath.Split('/');
        foreach (string[] pattern in excludes)
        {
            bool excludesSubtree = pattern[^1] == "**";
            if (directory && !excludesSubtree)
            {
                continue;
            }

            // A trailing globstar selects everything below a directory, so match the
            // containing directory for files and the directory itself during traversal.
            ReadOnlySpan<string> segments = excludesSubtree && !directory
                ? path.AsSpan(0, path.Length - 1)
                : path;
            if (MatchesPath(pattern, segments))
            {
                return true;
            }
        }

        return false;
    }

    private static bool MatchesPath(string[] pattern, ReadOnlySpan<string> path)
    {
        int patternIndex = 0;
        int pathIndex = 0;
        int recursivePattern = -1;
        int recursivePathEnd = 0;
        bool ignoreCase = PathUtilities.PathComparison == StringComparison.OrdinalIgnoreCase;

        while (pathIndex < path.Length)
        {
            if (patternIndex < pattern.Length && pattern[patternIndex] == "**")
            {
                // Try zero directories first. If the following segment does not match,
                // the last globstar can absorb one more directory without crossing a
                // separator in any ordinary wildcard segment.
                recursivePattern = patternIndex++;
                recursivePathEnd = pathIndex;
            }
            else if (patternIndex < pattern.Length
                && FileSystemName.MatchesSimpleExpression(pattern[patternIndex], path[pathIndex], ignoreCase))
            {
                patternIndex++;
                pathIndex++;
            }
            else if (recursivePattern >= 0)
            {
                patternIndex = recursivePattern + 1;
                pathIndex = ++recursivePathEnd;
            }
            else
            {
                return false;
            }
        }

        while (patternIndex < pattern.Length && pattern[patternIndex] == "**")
        {
            patternIndex++;
        }

        return patternIndex == pattern.Length;
    }
}
