using System.IO.Enumeration;
using System.Text;
using System.Xml;
using System.Xml.Linq;

using Microsoft.CodeAnalysis.CSharp;

namespace Hexalith.FrontComposer.Cli;

/// <summary>
/// Evaluates MSBuild project files to discover <c>Compile</c> source documents and preprocessor symbols
/// without invoking MSBuild evaluation engines.
/// </summary>
internal static class ProjectDocumentLoader
{
    private const string LegacyMsBuildNamespace = "http://schemas.microsoft.com/developer/msbuild/2003";

    private static readonly XmlReaderSettings _projectXmlReaderSettings = new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
    };

    /// <summary>
    /// Determines whether the project file declares any top-level MSBuild <c>Import</c> elements.
    /// </summary>
    /// <param name="projectPath">The path to the MSBuild project file.</param>
    /// <returns><see langword="true"/> when at least one top-level <c>Import</c> element is present; otherwise <see langword="false"/>.</returns>
    public static bool HasTopLevelImports(string projectPath)
    {
        XElement? project = ReadProject(projectPath).Project;
        return project?.Elements().Any(x => string.Equals(x.Name.LocalName, "Import", StringComparison.OrdinalIgnoreCase)) == true;
    }

    /// <summary>
    /// Loads the evaluated <c>Compile</c> documents and preprocessor symbols declared by the project file.
    /// </summary>
    /// <param name="projectPath">The path to the MSBuild project file.</param>
    /// <returns>The discovered project documents, preprocessor symbols, or a sanitized failure message.</returns>
    public static ProjectDocumentSet Load(string projectPath)
    {
        string projectFullPath = Path.GetFullPath(projectPath);
        string projectDirectory = Path.GetDirectoryName(projectFullPath)!;
        (XElement? project, string? failure) = ReadProject(projectFullPath);
        if (project is null)
        {
            return new ProjectDocumentSet(projectDirectory, [], [], failure);
        }

        (XElement[] properties, Dictionary<string, string> propertyValues) = EvaluateProperties(project);
        bool sdkProject = !string.IsNullOrWhiteSpace(GetAttributeValue(project, "Sdk"))
            || project.Elements().Any(element =>
                element.Name.Namespace == project.Name.Namespace
                && string.Equals(element.Name.LocalName, "Sdk", StringComparison.OrdinalIgnoreCase));
        (List<XElement> compileElements, bool hasAnyCompileIncludeElement) = CollectCompileElements(project, propertyValues);

        List<(string FullPath, string? ProjectRelativePath, bool InsideProject, string? Link, string RecursiveDir, string IncludeBaseDir)> items = [];
        try
        {
            string projectRoot = PathUtilities.Canonical(projectDirectory);
            string projectRootWithSep = projectRoot.EndsWith(Path.DirectorySeparatorChar)
                ? projectRoot
                : projectRoot + Path.DirectorySeparatorChar;

            if ((sdkProject || !hasAnyCompileIncludeElement) && AllowsDefaultCompileItems(properties, propertyValues))
            {
                string[] activeRemovePatterns = CollectDefaultRemovePatterns(projectDirectory, compileElements, propertyValues);
                string excludes = DefaultCompileExcludes(projectDirectory, properties, propertyValues, sdkProject, activeRemovePatterns);
                List<(string? LiteralFullPath, string? SearchRoot, string[] TailSegments)> defaultExcludeMatchers = ParsePatternMatchers(projectDirectory, excludes);
                foreach ((string fullPath, string recursiveDir, string includeBaseDir) in ExpandPatternList(
                    projectDirectory,
                    "**/*.cs",
                    defaultExcludeMatchers,
                    hasLink: false))
                {
                    AddEvaluatedItem(
                        items,
                        projectDirectory,
                        projectRoot,
                        projectRootWithSep,
                        fullPath,
                        recursiveDir,
                        includeBaseDir,
                        rawLink: null,
                        rawLinkBase: null);
                }
            }

            foreach (XElement compileElement in compileElements)
            {
                string includeSpec = ExpandKnownProperties(GetAttributeValue(compileElement, "Include"), propertyValues);
                string excludeSpec = ExpandKnownProperties(GetAttributeValue(compileElement, "Exclude"), propertyValues);
                string removeSpec = ExpandKnownProperties(GetAttributeValue(compileElement, "Remove"), propertyValues);
                string updateSpec = ExpandKnownProperties(GetAttributeValue(compileElement, "Update"), propertyValues);
                (bool hasLink, string? rawLink, bool hasLinkBase, string? rawLinkBase) = ResolveLinkMetadata(
                    compileElement,
                    project.Name.Namespace,
                    propertyValues);

                if (!string.IsNullOrWhiteSpace(includeSpec))
                {
                    List<(string? LiteralFullPath, string? SearchRoot, string[] TailSegments)> excludeMatchers = ParsePatternMatchers(projectDirectory, excludeSpec);
                    bool effectiveHasLink = hasLink || hasLinkBase;
                    foreach ((string fullPath, string recursiveDir, string includeBaseDir) in ExpandPatternList(
                        projectDirectory,
                        includeSpec,
                        excludeMatchers,
                        effectiveHasLink))
                    {
                        AddEvaluatedItem(
                            items,
                            projectDirectory,
                            projectRoot,
                            projectRootWithSep,
                            fullPath,
                            recursiveDir,
                            includeBaseDir,
                            rawLink,
                            rawLinkBase);
                    }
                }

                if (!string.IsNullOrWhiteSpace(removeSpec))
                {
                    List<(string? LiteralFullPath, string? SearchRoot, string[] TailSegments)> removeMatchers = ParsePatternMatchers(projectDirectory, removeSpec);
                    if (removeMatchers.Count > 0)
                    {
                        _ = items.RemoveAll(item => MatchesAnyItemPattern(item.FullPath, removeMatchers));
                    }
                }

                if (!string.IsNullOrWhiteSpace(updateSpec) && (hasLink || hasLinkBase))
                {
                    List<(string? LiteralFullPath, string? SearchRoot, string[] TailSegments)> updateMatchers = ParsePatternMatchers(projectDirectory, updateSpec);
                    if (updateMatchers.Count > 0)
                    {
                        for (int index = 0; index < items.Count; index++)
                        {
                            var current = items[index];
                            if (!MatchesAnyItemPattern(current.FullPath, updateMatchers))
                            {
                                continue;
                            }

                            string? updatedLink = ResolveLinkPath(
                                rawLink,
                                rawLinkBase,
                                current.FullPath,
                                current.RecursiveDir,
                                current.IncludeBaseDir);
                            items[index] = (
                                current.FullPath,
                                current.ProjectRelativePath,
                                current.InsideProject,
                                updatedLink,
                                current.RecursiveDir,
                                current.IncludeBaseDir);
                        }
                    }
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new ProjectDocumentSet(projectDirectory, [], [], "Project source files could not be enumerated during migration planning.");
        }

        List<ProjectDocument> documents = [];
        foreach (var item in items)
        {
            if (item.InsideProject)
            {
                documents.Add(new ProjectDocument(item.FullPath, item.ProjectRelativePath!));
            }
            else if (TryNormalizeLinkPath(item.Link, out string normalizedLink))
            {
                documents.Add(new ProjectDocument(item.FullPath, normalizedLink));
            }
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

    private static void AddEvaluatedItem(
        List<(string FullPath, string? ProjectRelativePath, bool InsideProject, string? Link, string RecursiveDir, string IncludeBaseDir)> items,
        string projectDirectory,
        string projectRoot,
        string projectRootWithSep,
        string fullPath,
        string recursiveDir,
        string includeBaseDir,
        string? rawLink,
        string? rawLinkBase)
    {
        string canonical = PathUtilities.Canonical(fullPath);
        bool insideProject = string.Equals(canonical, projectRoot, PathUtilities.PathComparison)
            || canonical.StartsWith(projectRootWithSep, PathUtilities.PathComparison);

        string? projectRelative = null;
        if (insideProject)
        {
            projectRelative = PathUtilities.ToProjectRelative(projectDirectory, fullPath);
            if (projectRelative == PathUtilities.RedactedPathSentinel)
            {
                return;
            }
        }

        string? resolvedLink = ResolveLinkPath(
            rawLink,
            rawLinkBase,
            fullPath,
            recursiveDir,
            includeBaseDir);
        items.Add((fullPath, projectRelative, insideProject, resolvedLink, recursiveDir, includeBaseDir));
    }

    private static (XElement[] Properties, Dictionary<string, string> PropertyValues) EvaluateProperties(XElement project)
    {
        List<XElement> activeProperties = [];
        Dictionary<string, string> propertyValues = new(StringComparer.OrdinalIgnoreCase);
        XNamespace ns = project.Name.Namespace;

        EvaluatePropertyContainer(project, ns, activeProperties, propertyValues);
        return ([.. activeProperties], propertyValues);
    }

    private static void EvaluatePropertyContainer(
        XElement container,
        XNamespace ns,
        List<XElement> activeProperties,
        Dictionary<string, string> propertyValues)
    {
        foreach (XElement child in container.Elements())
        {
            if (child.Name.Namespace != ns)
            {
                continue;
            }

            if (string.Equals(child.Name.LocalName, "PropertyGroup", StringComparison.OrdinalIgnoreCase))
            {
                if (!IsConditionActive(child, propertyValues))
                {
                    continue;
                }

                foreach (XElement property in child.Elements())
                {
                    if (!IsConditionActive(property, propertyValues))
                    {
                        continue;
                    }

                    activeProperties.Add(property);
                    string trimmed = property.Value.Trim();
                    if (TryExpandProperties(trimmed, propertyValues, out string expanded))
                    {
                        propertyValues[property.Name.LocalName] = expanded;
                    }
                    else
                    {
                        _ = propertyValues.Remove(property.Name.LocalName);
                    }
                }
            }
            else if (string.Equals(child.Name.LocalName, "Choose", StringComparison.OrdinalIgnoreCase))
            {
                XElement? selectedBranch = SelectChooseBranch(child, ns, propertyValues);
                if (selectedBranch is not null)
                {
                    EvaluatePropertyContainer(selectedBranch, ns, activeProperties, propertyValues);
                }
            }
        }
    }

    private static (List<XElement> CompileElements, bool HasAnyCompileIncludeElement) CollectCompileElements(
        XElement project,
        IReadOnlyDictionary<string, string> propertyValues)
    {
        List<XElement> activeCompileElements = [];
        bool hasAnyCompileIncludeElement = false;
        XNamespace ns = project.Name.Namespace;

        CollectCompileElementsFromContainer(project, ns, propertyValues, activeCompileElements, ref hasAnyCompileIncludeElement);
        return (activeCompileElements, hasAnyCompileIncludeElement);
    }

    private static void CollectCompileElementsFromContainer(
        XElement container,
        XNamespace ns,
        IReadOnlyDictionary<string, string> propertyValues,
        List<XElement> activeCompileElements,
        ref bool hasAnyCompileIncludeElement)
    {
        foreach (XElement child in container.Elements())
        {
            if (child.Name.Namespace != ns)
            {
                continue;
            }

            if (string.Equals(child.Name.LocalName, "ItemGroup", StringComparison.OrdinalIgnoreCase))
            {
                bool groupActive = IsConditionActive(child, propertyValues);
                foreach (XElement item in child.Elements())
                {
                    if (item.Name.Namespace != ns
                        || !string.Equals(item.Name.LocalName, "Compile", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(GetAttributeValue(item, "Include")))
                    {
                        hasAnyCompileIncludeElement = true;
                    }

                    if (groupActive && IsConditionActive(item, propertyValues))
                    {
                        activeCompileElements.Add(item);
                    }
                }
            }
            else if (string.Equals(child.Name.LocalName, "Choose", StringComparison.OrdinalIgnoreCase))
            {
                foreach (XElement branch in child.Elements())
                {
                    if (branch.Name.Namespace != ns)
                    {
                        continue;
                    }

                    if (string.Equals(branch.Name.LocalName, "When", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(branch.Name.LocalName, "Otherwise", StringComparison.OrdinalIgnoreCase))
                    {
                        if (ContainsCompileIncludeElement(branch, ns))
                        {
                            hasAnyCompileIncludeElement = true;
                        }
                    }
                }

                XElement? selectedBranch = SelectChooseBranch(child, ns, propertyValues);
                if (selectedBranch is not null)
                {
                    CollectCompileElementsFromContainer(
                        selectedBranch,
                        ns,
                        propertyValues,
                        activeCompileElements,
                        ref hasAnyCompileIncludeElement);
                }
            }
        }
    }

    private static bool ContainsCompileIncludeElement(XElement container, XNamespace ns)
    {
        foreach (XElement child in container.Elements())
        {
            if (child.Name.Namespace != ns)
            {
                continue;
            }

            if (string.Equals(child.Name.LocalName, "ItemGroup", StringComparison.OrdinalIgnoreCase))
            {
                foreach (XElement item in child.Elements())
                {
                    if (item.Name.Namespace == ns
                        && string.Equals(item.Name.LocalName, "Compile", StringComparison.OrdinalIgnoreCase)
                        && !string.IsNullOrWhiteSpace(GetAttributeValue(item, "Include")))
                    {
                        return true;
                    }
                }
            }
            else if (string.Equals(child.Name.LocalName, "Choose", StringComparison.OrdinalIgnoreCase))
            {
                foreach (XElement branch in child.Elements())
                {
                    if (branch.Name.Namespace == ns
                        && (string.Equals(branch.Name.LocalName, "When", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(branch.Name.LocalName, "Otherwise", StringComparison.OrdinalIgnoreCase))
                        && ContainsCompileIncludeElement(branch, ns))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private static XElement? SelectChooseBranch(
        XElement chooseElement,
        XNamespace ns,
        IReadOnlyDictionary<string, string> propertyValues)
    {
        foreach (XElement branch in chooseElement.Elements())
        {
            if (branch.Name.Namespace != ns)
            {
                continue;
            }

            if (string.Equals(branch.Name.LocalName, "When", StringComparison.OrdinalIgnoreCase))
            {
                bool? evaluation = EvaluateCondition(GetAttributeValue(branch, "Condition"), propertyValues);
                if (evaluation == true)
                {
                    return branch;
                }

                if (evaluation is null)
                {
                    return null;
                }
            }
            else if (string.Equals(branch.Name.LocalName, "Otherwise", StringComparison.OrdinalIgnoreCase))
            {
                return branch;
            }
        }

        return null;
    }

    private static (bool HasLink, string? RawLink, bool HasLinkBase, string? RawLinkBase) ResolveLinkMetadata(
        XElement compileElement,
        XNamespace ns,
        IReadOnlyDictionary<string, string> propertyValues)
    {
        bool hasLink = false;
        string? rawLink = null;
        bool hasLinkBase = false;
        string? rawLinkBase = null;

        string? linkAttribute = GetAttributeValue(compileElement, "Link");
        if (linkAttribute is not null)
        {
            hasLink = true;
            rawLink = ExpandKnownProperties(linkAttribute.Trim(), propertyValues);
        }

        string? linkBaseAttribute = GetAttributeValue(compileElement, "LinkBase");
        if (linkBaseAttribute is not null)
        {
            hasLinkBase = true;
            rawLinkBase = ExpandKnownProperties(linkBaseAttribute.Trim(), propertyValues);
        }

        foreach (XElement child in compileElement.Elements())
        {
            if (child.Name.Namespace != ns || !IsConditionActive(child, propertyValues))
            {
                continue;
            }

            if (string.Equals(child.Name.LocalName, "Link", StringComparison.OrdinalIgnoreCase))
            {
                hasLink = true;
                rawLink = ExpandKnownProperties(child.Value.Trim(), propertyValues);
            }
            else if (string.Equals(child.Name.LocalName, "LinkBase", StringComparison.OrdinalIgnoreCase))
            {
                hasLinkBase = true;
                rawLinkBase = ExpandKnownProperties(child.Value.Trim(), propertyValues);
            }
        }

        return (hasLink, rawLink, hasLinkBase, rawLinkBase);
    }

    private static string? ResolveLinkPath(
        string? rawLink,
        string? rawLinkBase,
        string fullPath,
        string recursiveDir,
        string includeBaseDir)
    {
        if (!string.IsNullOrWhiteSpace(rawLink))
        {
            string expanded = ExpandItemMetadata(rawLink, fullPath, recursiveDir);
            return CollapseSlashes(expanded.Replace('\\', '/'));
        }

        if (!string.IsNullOrWhiteSpace(rawLinkBase))
        {
            string normalizedBase = CollapseSlashes(rawLinkBase.Replace('\\', '/')).Trim('/');
            string relativeToBase = PathUtilities.ToProjectRelative(includeBaseDir, fullPath);
            string suffix = relativeToBase == PathUtilities.RedactedPathSentinel
                ? Path.GetFileName(fullPath)
                : relativeToBase;
            return string.IsNullOrEmpty(normalizedBase)
                ? suffix
                : normalizedBase + "/" + suffix;
        }

        return null;
    }

    private static string ExpandItemMetadata(string value, string fullPath, string recursiveDir)
    {
        string result = value.Replace("%(RecursiveDir)", recursiveDir, StringComparison.OrdinalIgnoreCase);
        result = result.Replace("%(Filename)", Path.GetFileNameWithoutExtension(fullPath), StringComparison.OrdinalIgnoreCase);
        result = result.Replace("%(Extension)", Path.GetExtension(fullPath), StringComparison.OrdinalIgnoreCase);
        return result;
    }

    private static string CollapseSlashes(string path)
    {
        while (path.Contains("//", StringComparison.Ordinal))
        {
            path = path.Replace("//", "/", StringComparison.Ordinal);
        }

        return path;
    }

    private static bool TryNormalizeLinkPath(string? link, out string normalizedLink)
    {
        normalizedLink = string.Empty;
        if (string.IsNullOrWhiteSpace(link)
            || link.Contains("$(", StringComparison.Ordinal)
            || link.Contains("@(", StringComparison.Ordinal)
            || link.Contains("%(", StringComparison.Ordinal))
        {
            return false;
        }

        string linkRelative = CollapseSlashes(link.Replace('\\', '/')).TrimStart('/');
        if (string.IsNullOrWhiteSpace(linkRelative)
            || Path.IsPathRooted(linkRelative)
            || (linkRelative.Length >= 2 && char.IsAsciiLetter(linkRelative[0]) && linkRelative[1] == ':')
            || linkRelative.Split('/').Any(segment => segment == ".."))
        {
            return false;
        }

        normalizedLink = linkRelative;
        return true;
    }

    private static bool AllowsDefaultCompileItems(
        XElement[] properties,
        IReadOnlyDictionary<string, string> propertyValues)
    {
        return !IsDisabled("EnableDefaultItems") && !IsDisabled("EnableDefaultCompileItems");

        bool IsDisabled(string name) => string.Equals(
            LastPropertyValue(properties, propertyValues, name),
            "false",
            StringComparison.OrdinalIgnoreCase);
    }

    private static string[] CollectDefaultRemovePatterns(
        string projectDirectory,
        List<XElement> compileElements,
        IReadOnlyDictionary<string, string> propertyValues)
    {
        List<string> patterns = [];
        foreach (XElement compileElement in compileElements)
        {
            string removeSpec = ExpandKnownProperties(GetAttributeValue(compileElement, "Remove"), propertyValues);
            if (string.IsNullOrWhiteSpace(removeSpec))
            {
                continue;
            }

            foreach (string rawPattern in removeSpec.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (rawPattern.Contains("$(", StringComparison.Ordinal)
                    || rawPattern.Contains("@(", StringComparison.Ordinal)
                    || rawPattern.Contains("%(", StringComparison.Ordinal))
                {
                    continue;
                }

                if (!ContainsWildcard(rawPattern))
                {
                    try
                    {
                        string fullPath = Path.GetFullPath(
                            rawPattern.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar),
                            projectDirectory);
                        string relative = PathUtilities.ToProjectRelative(projectDirectory, fullPath);
                        if (relative != PathUtilities.RedactedPathSentinel)
                        {
                            patterns.Add(relative);
                        }
                    }
                    catch (Exception ex) when (ex is ArgumentException or PathTooLongException or NotSupportedException)
                    {
                    }
                }
                else
                {
                    patterns.Add(rawPattern);
                }
            }
        }

        return [.. patterns];
    }

    // These declarations affect the implicit glob. Each explicit Include still has its own Exclude.
    private static string DefaultCompileExcludes(
        string projectDirectory,
        XElement[] properties,
        IReadOnlyDictionary<string, string> propertyValues,
        bool sdkProject,
        string[] activeRemovePatterns)
    {
        string[] declaredExcludes = [
            .. ResolveExclusionProperty(properties, "DefaultItemExcludes"),
            .. ResolveExclusionProperty(properties, "DefaultExcludesInProjectFolder"),
        ];
        string?[] sdkExcludes = sdkProject
            ? [
                "**/.*/**",
                .. ResolveExclusionProperty(properties, "DefaultItemExcludesInProjectFolder"),
                LiteralOutputExclusion(projectDirectory, LastPropertyValue(properties, propertyValues, "BaseOutputPath")),
                LiteralOutputExclusion(projectDirectory, LastPropertyValue(properties, propertyValues, "BaseIntermediateOutputPath")),
            ]
            : [];
        return string.Join(';', ["bin/**", "obj/**", .. sdkExcludes, .. declaredExcludes, .. activeRemovePatterns]);
    }

    private static string? LastPropertyValue(
        XElement[] properties,
        IReadOnlyDictionary<string, string> propertyValues,
        string name)
        => propertyValues.TryGetValue(name, out string? resolved)
            ? resolved
            : properties.LastOrDefault(property => string.Equals(property.Name.LocalName, name, StringComparison.OrdinalIgnoreCase))?.Value.Trim();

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

    private static string? GetAttributeValue(XElement element, string name)
        => element.Attributes()
            .FirstOrDefault(attribute => string.Equals(attribute.Name.LocalName, name, StringComparison.OrdinalIgnoreCase))
            ?.Value;

    private static bool IsConditionActive(XElement element, IReadOnlyDictionary<string, string> properties)
        => EvaluateCondition(GetAttributeValue(element, "Condition"), properties) == true;

    private static bool? EvaluateCondition(string? condition, IReadOnlyDictionary<string, string> properties)
    {
        if (string.IsNullOrWhiteSpace(condition))
        {
            return true;
        }

        if (!TryTokenizeCondition(condition, out List<(int Kind, string Text)> tokens))
        {
            return null;
        }

        int position = 0;
        bool? result = ParseOr(tokens, ref position, properties);
        return position == tokens.Count ? result : null;
    }

    // Token kinds: 0=LParen, 1=RParen, 2=Not, 3=Equals, 4=NotEquals, 5=And, 6=Or, 7=Value
    private static bool TryTokenizeCondition(string condition, out List<(int Kind, string Text)> tokens)
    {
        tokens = [];
        int index = 0;
        while (index < condition.Length)
        {
            char current = condition[index];
            if (char.IsWhiteSpace(current))
            {
                index++;
                continue;
            }

            if (current == '(')
            {
                tokens.Add((0, "("));
                index++;
                continue;
            }

            if (current == ')')
            {
                tokens.Add((1, ")"));
                index++;
                continue;
            }

            if (current == '=' && index + 1 < condition.Length && condition[index + 1] == '=')
            {
                tokens.Add((3, "=="));
                index += 2;
                continue;
            }

            if (current == '!' && index + 1 < condition.Length && condition[index + 1] == '=')
            {
                tokens.Add((4, "!="));
                index += 2;
                continue;
            }

            if (current == '!')
            {
                tokens.Add((2, "!"));
                index++;
                continue;
            }

            if (current == '\'')
            {
                int closing = condition.IndexOf('\'', index + 1);
                if (closing < 0)
                {
                    return false;
                }

                tokens.Add((7, condition[(index + 1)..closing]));
                index = closing + 1;
                continue;
            }

            if (current is '<' or '>' or '&' or '|')
            {
                return false;
            }

            int start = index;
            int parenDepth = 0;
            while (index < condition.Length)
            {
                char ch = condition[index];
                if (parenDepth == 0
                    && (char.IsWhiteSpace(ch) || ch is '(' or ')' or '!' or '=' or '\'' or '<' or '>' or '&' or '|'))
                {
                    break;
                }

                if (ch == '$' && index + 1 < condition.Length && condition[index + 1] == '(')
                {
                    parenDepth++;
                    index += 2;
                    continue;
                }

                if (ch == ')' && parenDepth > 0)
                {
                    parenDepth--;
                }

                index++;
            }

            if (parenDepth != 0 || index == start)
            {
                return false;
            }

            string text = condition[start..index];
            if (string.Equals(text, "And", StringComparison.OrdinalIgnoreCase))
            {
                tokens.Add((5, text));
            }
            else if (string.Equals(text, "Or", StringComparison.OrdinalIgnoreCase))
            {
                tokens.Add((6, text));
            }
            else
            {
                // Reject function-call syntax such as Exists('file') because static evaluation cannot prove it.
                if (index < condition.Length && condition[index] == '(')
                {
                    return false;
                }

                tokens.Add((7, text));
            }
        }

        return tokens.Count > 0;
    }

    private static bool? ParseOr(
        List<(int Kind, string Text)> tokens,
        ref int position,
        IReadOnlyDictionary<string, string> properties)
    {
        bool? left = ParseAnd(tokens, ref position, properties);
        while (position < tokens.Count && tokens[position].Kind == 6)
        {
            position++;
            bool? right = ParseAnd(tokens, ref position, properties);
            left = left == true || right == true
                ? true
                : left == false && right == false
                    ? false
                    : null;
        }

        return left;
    }

    private static bool? ParseAnd(
        List<(int Kind, string Text)> tokens,
        ref int position,
        IReadOnlyDictionary<string, string> properties)
    {
        bool? left = ParsePrimary(tokens, ref position, properties);
        while (position < tokens.Count && tokens[position].Kind == 5)
        {
            position++;
            bool? right = ParsePrimary(tokens, ref position, properties);
            left = left == false || right == false
                ? false
                : left == true && right == true
                    ? true
                    : null;
        }

        return left;
    }

    private static bool? ParsePrimary(
        List<(int Kind, string Text)> tokens,
        ref int position,
        IReadOnlyDictionary<string, string> properties)
    {
        if (position >= tokens.Count)
        {
            return null;
        }

        if (tokens[position].Kind == 2)
        {
            position++;
            bool? operand = ParsePrimary(tokens, ref position, properties);
            return operand.HasValue ? !operand.Value : null;
        }

        if (tokens[position].Kind == 0)
        {
            position++;
            bool? inner = ParseOr(tokens, ref position, properties);
            if (position >= tokens.Count || tokens[position].Kind != 1)
            {
                position = tokens.Count;
                return null;
            }

            position++;
            return inner;
        }

        if (tokens[position].Kind != 7)
        {
            position = tokens.Count;
            return null;
        }

        string leftRaw = tokens[position++].Text;
        if (position < tokens.Count && tokens[position].Kind is 3 or 4)
        {
            bool isEquals = tokens[position++].Kind == 3;
            if (position >= tokens.Count || tokens[position].Kind != 7)
            {
                position = tokens.Count;
                return null;
            }

            string rightRaw = tokens[position++].Text;
            if (!TryExpandProperties(leftRaw, properties, out string leftExpanded)
                || !TryExpandProperties(rightRaw, properties, out string rightExpanded))
            {
                return null;
            }

            bool equal = string.Equals(leftExpanded, rightExpanded, StringComparison.OrdinalIgnoreCase);
            return isEquals ? equal : !equal;
        }

        if (!TryExpandProperties(leftRaw, properties, out string valueExpanded))
        {
            return null;
        }

        if (string.Equals(valueExpanded, "true", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(valueExpanded, "false", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return null;
    }

    private static bool TryExpandProperties(
        string value,
        IReadOnlyDictionary<string, string> properties,
        out string expanded)
    {
        if (value.Contains("@(", StringComparison.Ordinal) || value.Contains("%(", StringComparison.Ordinal))
        {
            expanded = string.Empty;
            return false;
        }

        if (!value.Contains("$(", StringComparison.Ordinal))
        {
            expanded = value;
            return true;
        }

        StringBuilder builder = new(value.Length);
        int index = 0;
        while (index < value.Length)
        {
            int start = value.IndexOf("$(", index, StringComparison.Ordinal);
            if (start < 0)
            {
                _ = builder.Append(value, index, value.Length - index);
                break;
            }

            _ = builder.Append(value, index, start - index);
            int end = value.IndexOf(')', start + 2);
            if (end < 0)
            {
                expanded = string.Empty;
                return false;
            }

            string propertyName = value[(start + 2)..end];
            if (!IsSimplePropertyName(propertyName) || !properties.TryGetValue(propertyName, out string? replacement))
            {
                expanded = string.Empty;
                return false;
            }

            _ = builder.Append(replacement);
            index = end + 1;
        }

        expanded = builder.ToString();
        return true;
    }

    private static string ExpandKnownProperties(
        string? value,
        IReadOnlyDictionary<string, string> properties)
    {
        if (string.IsNullOrEmpty(value) || !value.Contains("$(", StringComparison.Ordinal))
        {
            return value ?? string.Empty;
        }

        StringBuilder builder = new(value.Length);
        int index = 0;
        while (index < value.Length)
        {
            int start = value.IndexOf("$(", index, StringComparison.Ordinal);
            if (start < 0)
            {
                _ = builder.Append(value, index, value.Length - index);
                break;
            }

            _ = builder.Append(value, index, start - index);
            int end = value.IndexOf(')', start + 2);
            if (end < 0)
            {
                _ = builder.Append(value, start, value.Length - start);
                break;
            }

            string propertyName = value[(start + 2)..end];
            if (IsSimplePropertyName(propertyName) && properties.TryGetValue(propertyName, out string? replacement))
            {
                _ = builder.Append(replacement);
            }
            else
            {
                _ = builder.Append(value, start, end - start + 1);
            }

            index = end + 1;
        }

        return builder.ToString();
    }

    private static bool IsSimplePropertyName(string propertyName)
    {
        if (string.IsNullOrEmpty(propertyName))
        {
            return false;
        }

        foreach (char ch in propertyName)
        {
            if (!(char.IsLetterOrDigit(ch) || ch is '_' or '-'))
            {
                return false;
            }
        }

        return true;
    }

    private static (XElement? Project, string? Failure) ReadProject(string projectPath)
    {
        try
        {
            using FileStream stream = File.OpenRead(projectPath);
            using XmlReader reader = XmlReader.Create(stream, _projectXmlReaderSettings);
            XElement? root = XDocument.Load(reader).Root;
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

    private static IEnumerable<(string FullPath, string RecursiveDir, string IncludeBaseDir)> ExpandPatternList(
        string projectDirectory,
        string includeSpec,
        List<(string? LiteralFullPath, string? SearchRoot, string[] TailSegments)> excludeMatchers,
        bool hasLink)
    {
        foreach (string pattern in includeSpec.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            foreach (var match in ExpandSinglePattern(projectDirectory, pattern, excludeMatchers, hasLink))
            {
                if (MatchesAnyItemPattern(match.FullPath, excludeMatchers))
                {
                    continue;
                }

                yield return match;
            }
        }
    }

    private static IEnumerable<(string FullPath, string RecursiveDir, string IncludeBaseDir)> ExpandSinglePattern(
        string projectDirectory,
        string pattern,
        List<(string? LiteralFullPath, string? SearchRoot, string[] TailSegments)> excludeMatchers,
        bool hasLink)
    {
        if (!TryParseGlobPattern(projectDirectory, pattern, out string? literalFullPath, out string? searchRoot, out string[] tailSegments))
        {
            yield break;
        }

        if (literalFullPath is not null)
        {
            if (IsExcludedBeforeProbe(literalFullPath, excludeMatchers, hasLink, directory: false))
            {
                yield break;
            }

            if (GetExistingPathAttributes(literalFullPath) is FileAttributes attributes && (attributes & FileAttributes.Directory) == 0)
            {
                yield return (literalFullPath, string.Empty, Path.GetDirectoryName(literalFullPath) ?? projectDirectory);
            }

            yield break;
        }

        if (searchRoot is null || tailSegments.Length == 0)
        {
            yield break;
        }

        if (IsExcludedBeforeProbe(searchRoot, excludeMatchers, hasLink, directory: true))
        {
            yield break;
        }

        if (GetExistingPathAttributes(searchRoot) is not FileAttributes rootAttributes || (rootAttributes & FileAttributes.Directory) == 0)
        {
            yield break;
        }

        bool ignoreCase = PathUtilities.PathComparison == StringComparison.OrdinalIgnoreCase;
        int firstGlobstar = Array.IndexOf(tailSegments, "**");
        int lastGlobstar = Array.LastIndexOf(tailSegments, "**");
        int trailingDirectorySegmentsAfterGlobstar = lastGlobstar >= 0 && lastGlobstar < tailSegments.Length - 1
            ? tailSegments.Length - 2 - lastGlobstar
            : 0;

        Stack<(string Directory, int[] ReachableStates, string[] RelativeSegments)> pending = new();
        pending.Push((searchRoot, ComputeEpsilonClosure([0], tailSegments), []));

        while (pending.TryPop(out var frame))
        {
            bool canMatchDirectFiles = false;
            bool canDescend = false;
            int lastIndex = tailSegments.Length - 1;
            bool lastIsGlobstar = tailSegments[lastIndex] == "**";

            foreach (int state in frame.ReachableStates)
            {
                if (state == lastIndex)
                {
                    canMatchDirectFiles = true;
                }

                if (state < lastIndex || lastIsGlobstar)
                {
                    canDescend = true;
                }
            }

            if (canMatchDirectFiles)
            {
                string filePattern = tailSegments[lastIndex];
                string recursiveDir = ComputeRecursiveDir(
                    frame.RelativeSegments,
                    firstGlobstar,
                    trailingDirectorySegmentsAfterGlobstar);

                foreach (string filePath in Directory.EnumerateFiles(frame.Directory))
                {
                    if (lastIsGlobstar
                        || FileSystemName.MatchesSimpleExpression(filePattern, Path.GetFileName(filePath), ignoreCase))
                    {
                        yield return (filePath, recursiveDir, searchRoot);
                    }
                }
            }

            if (!canDescend)
            {
                continue;
            }

            foreach (string childDirectory in Directory.EnumerateDirectories(frame.Directory))
            {
                string childName = Path.GetFileName(childDirectory);
                int[] nextStates = AdvanceDirectoryStates(frame.ReachableStates, tailSegments, childName, ignoreCase);
                if (nextStates.Length == 0)
                {
                    continue;
                }

                if (IsExcludedBeforeProbe(childDirectory, excludeMatchers, hasLink, directory: true))
                {
                    continue;
                }

                string[] childSegments = [.. frame.RelativeSegments, childName];
                pending.Push((childDirectory, nextStates, childSegments));
            }
        }
    }

    private static string ComputeRecursiveDir(
        string[] directorySegments,
        int firstGlobstar,
        int trailingDirectorySegmentsAfterGlobstar)
    {
        if (firstGlobstar < 0)
        {
            return string.Empty;
        }

        int end = directorySegments.Length - trailingDirectorySegmentsAfterGlobstar;
        return end > firstGlobstar
            ? string.Join('/', directorySegments[firstGlobstar..end]) + "/"
            : string.Empty;
    }

    private static int[] ComputeEpsilonClosure(IEnumerable<int> states, string[] pattern)
    {
        HashSet<int> closure = [];
        Queue<int> queue = new();
        foreach (int state in states)
        {
            if (state >= 0 && state < pattern.Length && closure.Add(state))
            {
                queue.Enqueue(state);
            }
        }

        while (queue.TryDequeue(out int current))
        {
            if (pattern[current] == "**" && current + 1 < pattern.Length && closure.Add(current + 1))
            {
                queue.Enqueue(current + 1);
            }
        }

        return [.. closure];
    }

    private static int[] AdvanceDirectoryStates(int[] currentStates, string[] pattern, string directoryName, bool ignoreCase)
    {
        List<int> next = [];
        int lastIndex = pattern.Length - 1;
        foreach (int state in currentStates)
        {
            if (pattern[state] == "**")
            {
                next.Add(state);
            }
            else if (state < lastIndex
                && FileSystemName.MatchesSimpleExpression(pattern[state], directoryName, ignoreCase))
            {
                next.Add(state + 1);
            }
        }

        return next.Count == 0 ? [] : ComputeEpsilonClosure(next, pattern);
    }

    private static List<(string? LiteralFullPath, string? SearchRoot, string[] TailSegments)> ParsePatternMatchers(
        string projectDirectory,
        string spec)
    {
        List<(string? LiteralFullPath, string? SearchRoot, string[] TailSegments)> matchers = [];
        if (string.IsNullOrWhiteSpace(spec))
        {
            return matchers;
        }

        foreach (string pattern in spec.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (TryParseGlobPattern(projectDirectory, pattern, out string? literalFullPath, out string? searchRoot, out string[] tailSegments))
            {
                matchers.Add((literalFullPath, searchRoot, tailSegments));
            }
        }

        return matchers;
    }

    private static bool TryParseGlobPattern(
        string projectDirectory,
        string pattern,
        out string? literalFullPath,
        out string? searchRoot,
        out string[] tailSegments)
    {
        literalFullPath = null;
        searchRoot = null;
        tailSegments = [];

        if (string.IsNullOrWhiteSpace(pattern))
        {
            return false;
        }

        string normalized = pattern.Replace('\\', '/');
        if (normalized == "**.cs")
        {
            normalized = "**/*.cs";
        }

        if (!ContainsWildcard(normalized))
        {
            try
            {
                literalFullPath = Path.GetFullPath(normalized.Replace('/', Path.DirectorySeparatorChar), projectDirectory);
                return true;
            }
            catch (Exception ex) when (ex is ArgumentException or PathTooLongException or NotSupportedException)
            {
                return false;
            }
        }

        string rootPrefix = string.Empty;
        string remainder = normalized;
        if (remainder.StartsWith("//", StringComparison.Ordinal))
        {
            rootPrefix = "//";
            remainder = remainder[2..];
        }
        else if (remainder.StartsWith('/'))
        {
            rootPrefix = "/";
            remainder = remainder[1..];
        }
        else if (remainder.Length >= 2 && char.IsAsciiLetter(remainder[0]) && remainder[1] == ':')
        {
            if (remainder.Length >= 3 && remainder[2] == '/')
            {
                rootPrefix = remainder[..3];
                remainder = remainder[3..];
            }
            else
            {
                rootPrefix = remainder[..2];
                remainder = remainder[2..];
            }
        }

        string[] rawSegments = remainder.Split('/', StringSplitOptions.RemoveEmptyEntries);
        int firstWildcard = Array.FindIndex(rawSegments, ContainsWildcard);
        if (firstWildcard < 0)
        {
            return false;
        }

        string staticPart = firstWildcard > 0
            ? rootPrefix + string.Join('/', rawSegments[..firstWildcard])
            : rootPrefix;

        try
        {
            searchRoot = string.IsNullOrEmpty(staticPart)
                ? projectDirectory
                : Path.GetFullPath(staticPart.Replace('/', Path.DirectorySeparatorChar), projectDirectory);
        }
        catch (Exception ex) when (ex is ArgumentException or PathTooLongException or NotSupportedException)
        {
            return false;
        }

        List<string> cleanedTail = [];
        for (int index = firstWildcard; index < rawSegments.Length; index++)
        {
            string segment = rawSegments[index];
            if (segment == ".")
            {
                continue;
            }

            if (segment == "..")
            {
                return false;
            }

            if (segment == "**" && cleanedTail.Count > 0 && cleanedTail[^1] == "**")
            {
                continue;
            }

            cleanedTail.Add(segment);
        }

        if (cleanedTail.Count == 0)
        {
            return false;
        }

        tailSegments = [.. cleanedTail];
        return true;
    }

    private static bool ContainsWildcard(string value)
        => value.AsSpan().IndexOfAny('*', '?') >= 0;

    private static bool IsExcludedBeforeProbe(
        string path,
        List<(string? LiteralFullPath, string? SearchRoot, string[] TailSegments)> excludeMatchers,
        bool hasLink,
        bool directory)
    {
        if (hasLink || excludeMatchers.Count == 0)
        {
            return false;
        }

        string fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        foreach ((string? literalFullPath, string? searchRoot, string[] tailSegments) in excludeMatchers)
        {
            if (literalFullPath is not null)
            {
                if (!directory && string.Equals(fullPath, Path.TrimEndingDirectorySeparator(literalFullPath), PathUtilities.PathComparison))
                {
                    return true;
                }

                continue;
            }

            if (searchRoot is null || tailSegments.Length == 0)
            {
                continue;
            }

            bool excludesSubtree = tailSegments[^1] == "**";
            if (directory && !excludesSubtree)
            {
                continue;
            }

            if (MatchesGlobMatcher(fullPath, searchRoot, tailSegments, directory))
            {
                return true;
            }
        }

        return false;
    }

    private static bool MatchesAnyItemPattern(
        string fullPath,
        List<(string? LiteralFullPath, string? SearchRoot, string[] TailSegments)> matchers)
    {
        if (matchers.Count == 0)
        {
            return false;
        }

        string normalizedFullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(fullPath));
        foreach ((string? literalFullPath, string? searchRoot, string[] tailSegments) in matchers)
        {
            if (literalFullPath is not null)
            {
                if (string.Equals(normalizedFullPath, Path.TrimEndingDirectorySeparator(literalFullPath), PathUtilities.PathComparison))
                {
                    return true;
                }

                continue;
            }

            if (searchRoot is not null
                && tailSegments.Length > 0
                && MatchesGlobMatcher(normalizedFullPath, searchRoot, tailSegments, directory: false))
            {
                return true;
            }
        }

        return false;
    }

    private static bool MatchesGlobMatcher(string fullPath, string searchRoot, string[] tailSegments, bool directory)
    {
        bool excludesSubtree = tailSegments[^1] == "**";
        if (!TryGetRelativeSegments(searchRoot, fullPath, allowEqual: directory, out string[] relativeSegments))
        {
            return false;
        }

        // A trailing globstar selects everything below a directory, so match the
        // containing directory for files and the directory itself during traversal.
        ReadOnlySpan<string> segments = excludesSubtree && !directory
            ? relativeSegments.AsSpan(0, relativeSegments.Length - 1)
            : relativeSegments;
        return MatchesPath(tailSegments, segments);
    }

    private static bool TryGetRelativeSegments(string root, string fullPath, bool allowEqual, out string[] segments)
    {
        string normalizedRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        string normalizedPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(fullPath));
        if (string.Equals(normalizedPath, normalizedRoot, PathUtilities.PathComparison))
        {
            segments = [];
            return allowEqual;
        }

        string relative = PathUtilities.ToProjectRelative(normalizedRoot, normalizedPath);
        if (relative == PathUtilities.RedactedPathSentinel)
        {
            segments = [];
            return false;
        }

        segments = relative.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return true;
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
