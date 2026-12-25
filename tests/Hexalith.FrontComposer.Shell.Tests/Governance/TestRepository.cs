using System.Diagnostics;

namespace Hexalith.FrontComposer.Shell.Tests.Governance;

internal static class TestRepository {
    internal static string RepositoryRoot() {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null) {
            if (File.Exists(Path.Combine(dir.FullName, "Hexalith.FrontComposer.slnx"))) {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Could not locate repository root.");
    }

    internal static IEnumerable<string> EnumerateRepositoryOwnedBuildInputs(string root) {
        HashSet<string> ignoredDirectories = new(StringComparer.OrdinalIgnoreCase) {
            ".git",
            ".idea",
            ".vs",
            "_bmad-output",
            "artifacts",
            "bin",
            "coverage",
            "generated",
            "node_modules",
            "obj",
            "references",
            "TestResults",
        };
        Stack<string> pending = new();
        pending.Push(root);

        while (pending.TryPop(out string? directory)) {
            foreach (string file in Directory.EnumerateFiles(directory, "*", SearchOption.TopDirectoryOnly)) {
                string extension = Path.GetExtension(file);
                if (extension.Equals(".csproj", StringComparison.OrdinalIgnoreCase)
                    || extension.Equals(".props", StringComparison.OrdinalIgnoreCase)
                    || extension.Equals(".targets", StringComparison.OrdinalIgnoreCase)) {
                    yield return file;
                }
            }

            foreach (string child in Directory.EnumerateDirectories(directory, "*", SearchOption.TopDirectoryOnly)) {
                if (!ignoredDirectories.Contains(Path.GetFileName(child))) {
                    pending.Push(child);
                }
            }
        }
    }

    internal static ProcessResult RunPython(
        string root,
        IReadOnlyList<string> arguments,
        IReadOnlyDictionary<string, string>? environment = null) =>
        RunProcess(root, OperatingSystem.IsWindows() ? "python" : "python3", arguments, environment);

    internal static ProcessResult RunPwsh(
        string root,
        IReadOnlyList<string> arguments,
        IReadOnlyDictionary<string, string>? environment = null) =>
        RunProcess(root, "pwsh", arguments, environment);

    internal static ProcessResult RunProcess(
        string root,
        string executable,
        IReadOnlyList<string> arguments,
        IReadOnlyDictionary<string, string>? environment = null,
        IReadOnlyList<string>? clearedEnvironment = null) {
        ProcessStartInfo startInfo = new(executable) {
            WorkingDirectory = root,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };

        foreach (string argument in arguments) {
            startInfo.ArgumentList.Add(argument);
        }

        if (clearedEnvironment is not null) {
            string[] inheritedNames = [.. startInfo.Environment.Keys
                .Where(name => clearedEnvironment.Contains(name, StringComparer.OrdinalIgnoreCase))];
            foreach (string name in inheritedNames) {
                _ = startInfo.Environment.Remove(name);
            }
        }

        foreach ((string name, string value) in environment ?? new Dictionary<string, string>()) {
            startInfo.Environment[name] = value;
        }

        using Process process = Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start governance process.");
        Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
        Task<string> errorTask = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(120_000)) {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
            return new ProcessResult(-1, outputTask.GetAwaiter().GetResult(), $"{executable} timed out");
        }

        string output = outputTask.GetAwaiter().GetResult();
        string error = errorTask.GetAwaiter().GetResult();
        return new ProcessResult(process.ExitCode, output, error);
    }

    internal sealed record ProcessResult(int ExitCode, string Output, string Error);
}
