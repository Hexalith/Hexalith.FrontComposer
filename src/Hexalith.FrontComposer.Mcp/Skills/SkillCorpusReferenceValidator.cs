using System.Reflection;

namespace Hexalith.FrontComposer.Mcp.Skills;

public static class SkillCorpusReferenceValidator {
    private const int LinkResolutionLimit = 64;
    private static readonly char[] _directorySeparators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];

    public static SkillCorpusValidationResult Validate(
        SkillCorpusSnapshot snapshot,
        IEnumerable<Assembly> publicApiAssemblies,
        string projectRoot = "") {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(publicApiAssemblies);

        List<SkillCorpusDiagnostic> diagnostics = [.. snapshot.Diagnostics];
        Assembly[] assemblies = [.. publicApiAssemblies];

        foreach (SkillCorpusResource resource in snapshot.Resources) {
            foreach (string reference in resource.PublicApiReferences) {
                if (FindType(reference, assemblies) is null) {
                    diagnostics.Add(new SkillCorpusDiagnostic(
                        SkillCorpusDiagnosticCategory.MissingPublicApiReference,
                        resource.SourceDoc,
                        $"Public API reference '{reference}' was not found."));
                }
            }

            if (!string.IsNullOrWhiteSpace(projectRoot)) {
                foreach (string samplePath in resource.SamplePaths) {
                    string? problem = FindSamplePathProblem(projectRoot, samplePath);
                    if (problem is not null) {
                        diagnostics.Add(new SkillCorpusDiagnostic(
                            SkillCorpusDiagnosticCategory.MissingSamplePath,
                            resource.SourceDoc,
                            problem));
                    }
                }
            }
        }

        return new SkillCorpusValidationResult(diagnostics);
    }

    /// <summary>
    /// Resolves existing links beneath an approved root and returns the absolute target,
    /// or returns <see langword="null"/> when the supplied path or its target escapes the root.
    /// Ordinary missing components are allowed for new artifact destinations.
    /// </summary>
    internal static string? ResolveUnderRoot(string root, string path, bool allowRoot) {
        string fullRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        string fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.Combine(fullRoot, path)));
        if (!IsWithin(fullRoot, fullPath, allowRoot)) {
            return null;
        }

        int remainingLinks = LinkResolutionLimit;
        string resolvedRoot = ResolveAbsolutePath(fullRoot, allowMissing: true, ref remainingLinks);
        string resolvedPath = Path.IsPathRooted(path)
            ? ResolveAbsolutePath(path, allowMissing: true, ref remainingLinks)
            : ResolvePath(resolvedRoot, path, allowMissing: true, ref remainingLinks);
        return IsWithin(resolvedRoot, resolvedPath, allowRoot, verifyDirectoryAliases: true) ? resolvedPath : null;
    }

    private static string? FindSamplePathProblem(string projectRoot, string samplePath) {
        try {
            string? path = ResolveUnderRoot(projectRoot, samplePath, allowRoot: true);
            if (path is null) {
                return $"Sample path '{samplePath}' resolves outside project root.";
            }

            return Directory.Exists(path) || File.Exists(path) ? null : $"Sample path '{samplePath}' was not found.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) {
            return $"Sample path '{samplePath}' could not be resolved.";
        }
    }

    private static bool IsWithin(string root, string path, bool allowRoot, bool verifyDirectoryAliases = false) {
        string directoryPrefix = Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar;
        if (string.Equals(root, path, StringComparison.Ordinal)) {
            return allowRoot;
        }

        if (path.StartsWith(directoryPrefix, StringComparison.Ordinal)) {
            return true;
        }

        if (!verifyDirectoryAliases || !OperatingSystem.IsWindows()) {
            return false;
        }

        bool possibleAlias = path.Length == root.Length
            ? allowRoot && string.Equals(root, path, StringComparison.OrdinalIgnoreCase)
            : path.StartsWith(directoryPrefix, StringComparison.OrdinalIgnoreCase);
        return possibleAlias && IsSameWindowsDirectory(root, path[..root.Length]);
    }

    private static bool IsSameWindowsDirectory(string root, string candidateRoot) {
        string volume = Path.GetPathRoot(root)!;
        string candidateVolume = Path.GetPathRoot(candidateRoot)!;
        // A DOS drive letter is case-insensitive. Other volume identifiers need an exact match.
        if (!string.Equals(volume, candidateVolume, StringComparison.Ordinal)
            && !(volume.Length == 3 && char.IsAsciiLetter(volume[0]) && volume[1] == ':'
                && string.Equals(volume, candidateVolume, StringComparison.OrdinalIgnoreCase))) {
            return false;
        }

        string[] approvedParts = root[volume.Length..].Split(_directorySeparators, StringSplitOptions.RemoveEmptyEntries);
        string[] candidateParts = candidateRoot[candidateVolume.Length..].Split(_directorySeparators, StringSplitOptions.RemoveEmptyEntries);
        if (approvedParts.Length != candidateParts.Length) {
            return false;
        }

        EnumerationOptions comparisonOptions = new() {
            AttributesToSkip = 0,
            IgnoreInaccessible = false,
        };
        string directory = volume;
        for (int index = 0; index < approvedParts.Length; index++) {
            string approved = approvedParts[index];
            string candidate = candidateParts[index];
            if (string.Equals(approved, candidate, StringComparison.Ordinal)) {
                directory = Path.Combine(directory, approved);
                continue;
            }

            // Windows directories can opt into case sensitivity. Both spellings must exist and
            // the parent must contain exactly one directory matching them case-insensitively.
            if (!Directory.Exists(Path.Combine(directory, approved))
                || !Directory.Exists(Path.Combine(directory, candidate))) {
                return false;
            }

            using IEnumerator<string> matches = Directory.EnumerateDirectories(directory, "*", comparisonOptions)
                .Where(entry => string.Equals(Path.GetFileName(entry), approved, StringComparison.OrdinalIgnoreCase))
                .GetEnumerator();
            if (!matches.MoveNext()) {
                return false;
            }

            directory = matches.Current;
            if (matches.MoveNext()) {
                return false;
            }
        }

        return true;
    }

    private static string ResolveAbsolutePath(string path, bool allowMissing, ref int remainingLinks) {
        if (!Path.IsPathFullyQualified(path)) {
            throw new IOException("A path could not be resolved to an absolute location.");
        }

        string root = Path.GetPathRoot(path)!;
        return ResolvePath(root, path[root.Length..], allowMissing, ref remainingLinks);
    }

    private static string ResolvePath(string directory, string path, bool allowMissing, ref int remainingLinks) {
        string[] segments = path.Split(_directorySeparators, StringSplitOptions.RemoveEmptyEntries);
        for (int index = 0; index < segments.Length; index++) {
            string segment = segments[index];
            if (segment == ".") {
                continue;
            }

            if (segment == "..") {
                directory = Path.GetDirectoryName(directory) ?? directory;
                continue;
            }

            string entryPath = Path.Combine(directory, segment);
            FileAttributes attributes;
            try {
                attributes = File.GetAttributes(entryPath);
            }
            catch (IOException ex) when (allowMissing && ex is (FileNotFoundException or DirectoryNotFoundException)) {
                directory = entryPath;
                continue;
            }

            if ((attributes & FileAttributes.ReparsePoint) != 0) {
                FileSystemInfo entry = (attributes & FileAttributes.Directory) != 0
                    ? new DirectoryInfo(entryPath)
                    : new FileInfo(entryPath);
                string? target = entry.LinkTarget;
                if (target is null || remainingLinks == 0) {
                    throw new IOException("A path link could not be resolved.");
                }

                remainingLinks--;
                // Link targets must exist. Walk them before interpreting subsequent parent segments.
                entryPath = Path.IsPathRooted(target)
                    ? ResolveAbsolutePath(target, allowMissing: false, ref remainingLinks)
                    : ResolvePath(directory, target, allowMissing: false, ref remainingLinks);
                attributes = File.GetAttributes(entryPath);
            }

            bool needsDirectory = index < segments.Length - 1 || (!allowMissing && Path.EndsInDirectorySeparator(path));
            if (needsDirectory && (attributes & FileAttributes.Directory) == 0) {
                throw new IOException("A path component is not a directory.");
            }

            directory = entryPath;
        }

        return directory;
    }

    // P-22: drop the `Type.GetType` fallback that would resolve arbitrary loaded BCL types.
    // The validator's purpose is to keep skill examples scoped to the supplied framework
    // assemblies; admitting `System.*` types defeats it.
    private static Type? FindType(string fullName, IEnumerable<Assembly> assemblies) {
        foreach (Assembly assembly in assemblies) {
            Type? type = assembly.GetType(fullName, throwOnError: false, ignoreCase: false);
            if (type is not null) {
                return type;
            }
        }

        return null;
    }
}
