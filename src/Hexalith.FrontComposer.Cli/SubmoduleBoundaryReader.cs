using System.Text;

namespace Hexalith.FrontComposer.Cli;

internal static class SubmoduleBoundaryReader {
    // 64 ancestors covers every realistic checkout depth (Windows MAX_PATH is 260, average path
    // segment length is well above 4 chars, so a 64-deep tree already exceeds Windows path limits).
    // The cap prevents pathological filesystems from spinning forever; the limit is documented so
    // future readers know it is intentional rather than arbitrary.
    private const int MaxAncestorWalk = 64;

    /// <summary>
    /// Reads the nearest repository's declared submodule roots, or returns <see langword="null"/>
    /// when the manifest cannot be inspected or read.
    /// </summary>
    public static HashSet<string>? Read(string projectDirectory)
    {
        HashSet<string> roots = new(PathUtilities.PathComparer);
        string repositoryRoot;
        string[] lines;
        try
        {
            string? gitmodules = FindManifest(projectDirectory);
            if (gitmodules is null)
            {
                return roots;
            }

            repositoryRoot = Path.GetDirectoryName(gitmodules)!;
            lines = File.ReadAllLines(gitmodules);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }

        bool inSubmoduleSection = false;
        foreach (string line in lines) {
            string trimmed = line.Trim();
            if (trimmed.StartsWith('[')) {
                const string sectionPrefix = "[submodule";
                inSubmoduleSection = trimmed.Length > sectionPrefix.Length
                    && trimmed.StartsWith(sectionPrefix, StringComparison.OrdinalIgnoreCase)
                    && trimmed[sectionPrefix.Length] is ' ' or '\t' or '.';
                continue;
            }

            if (!inSubmoduleSection) {
                continue;
            }

            int equals = trimmed.IndexOf('=', StringComparison.Ordinal);
            if (equals < 0 || !trimmed.AsSpan(0, equals).Trim().Equals("path", StringComparison.OrdinalIgnoreCase)) {
                continue;
            }

            string relative = UnquoteGitConfigValue(trimmed[(equals + 1)..].Trim());
            // Reject `..` traversal and absolute paths in `.gitmodules` entries; a malicious or
            // hand-edited file should not be able to mark arbitrary ancestors as submodules.
            if (relative.Length == 0 || Path.IsPathRooted(relative) || relative.Replace('\\', '/').Split('/').Any(s => s == "..")) {
                continue;
            }

            _ = roots.Add(PathUtilities.Canonical(Path.Combine(repositoryRoot, relative.Replace('/', Path.DirectorySeparatorChar))));
        }

        return roots;
    }

    private static string UnquoteGitConfigValue(string value) {
        if (value.Length >= 2
            && ((value[0] == '"' && value[^1] == '"') || (value[0] == '\'' && value[^1] == '\''))) {
            value = value[1..^1];
        }

        StringBuilder builder = new(value.Length);
        bool escaping = false;
        foreach (char ch in value) {
            if (escaping) {
                _ = builder.Append(ch switch {
                    '"' => '"',
                    '\'' => '\'',
                    '\\' => '\\',
                    'n' => '\n',
                    't' => '\t',
                    _ => ch,
                });
                escaping = false;
                continue;
            }

            if (ch == '\\') {
                escaping = true;
                continue;
            }

            _ = builder.Append(ch);
        }

        if (escaping) {
            _ = builder.Append('\\');
        }

        return builder.ToString();
    }

    private static string? FindManifest(string start)
    {
        DirectoryInfo? directory = new(Path.GetFullPath(start));
        int walked = 0;
        while (directory is not null && walked < MaxAncestorWalk)
        {
            string gitmodules = Path.Combine(directory.FullName, ".gitmodules");
            try
            {
                // File.Exists suppresses access errors and reports directories as absent.
                _ = File.GetAttributes(gitmodules);
                return gitmodules;
            }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
            {
                string gitMarker = Path.Combine(directory.FullName, ".git");
                if (Directory.Exists(gitMarker) || File.Exists(gitMarker))
                {
                    return null;
                }
            }

            directory = directory.Parent;
            walked++;
        }

        return null;
    }
}
