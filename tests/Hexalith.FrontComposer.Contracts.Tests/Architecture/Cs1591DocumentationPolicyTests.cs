using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

using Shouldly;

using Xunit;

namespace Hexalith.FrontComposer.Contracts.Tests.Architecture;

[Trait("Category", "Governance")]
public sealed class Cs1591DocumentationPolicyTests
{
    private const string ContractsProject = "src/Hexalith.FrontComposer.Contracts/Hexalith.FrontComposer.Contracts.csproj";
    private static readonly TimeSpan DotnetTimeout = TimeSpan.FromMinutes(2);

    private static readonly string[] _freezeScopes =
    {
        "Attributes",
        "Rendering",
        "Mcp",
        "Conformance",
    };

    private static readonly Regex _pragmaDisableCs1591 = new(
        @"^\s*#pragma\s+warning\s+disable\s+(?<ids>[^/\r\n]+)",
        RegexOptions.Multiline | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex _cliCs1591Suppression = new(
        @"(?:/nowarn:|/p:NoWarn=|-p:NoWarn=|--property:NoWarn=)[^\s""']*1591",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex _editorConfigSectionHeader = new(
        @"^(?<header>\[.+?\])\s*(?:[#;].*)?$",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    [Theory]
    [InlineData("net11.0")]
    [InlineData("netstandard2.0")]
    public async Task ContractsDocumentationPolicy_EffectiveNoWarn_ExcludesCs1591(string targetFramework)
    {
        string root = FindRepoRoot();
        string evaluation = await RunDotnetAsync(
            root,
            TestContext.Current.CancellationToken,
            "msbuild",
            ContractsProject,
            "-p:Configuration=Release",
            $"-p:TargetFramework={targetFramework}",
            "-getProperty:NoWarn,WarningsNotAsErrors",
            "-nologo").ConfigureAwait(true);

        (string noWarn, string warningsNotAsErrors) = ParseMsBuildProperties(evaluation, "NoWarn", "WarningsNotAsErrors");

        string[] noWarnIds = SplitDiagnosticIds(noWarn);
        noWarnIds.ShouldNotContain("1591");
        noWarnIds.ShouldNotContain("CS1591");
        noWarnIds.ShouldContain("1570");
        noWarnIds.ShouldContain("1572");
        noWarnIds.ShouldContain("1573");
        noWarnIds.ShouldContain("1574");

        string[] warningsNotAsErrorsIds = SplitDiagnosticIds(warningsNotAsErrors);
        warningsNotAsErrorsIds.ShouldNotContain("1591");
        warningsNotAsErrorsIds.ShouldNotContain("CS1591");
    }

    [Fact]
    public void ContractsDocumentationPolicy_EvaluationWithServerNotice_ParsesStandardOutputOnly()
    {
        const string json = """
            { "Properties": { "NoWarn": "1570;1572;1573;1574", "WarningsNotAsErrors": "" } }
            """;
        var result = (ExitCode: 0, StandardOutput: json,
            StandardError: "MSBuild server unavailable: falling back to an in-process build.");

        string evaluation = RequireSuccessfulDotnetOutput(result, ["msbuild", "-getProperty:NoWarn,WarningsNotAsErrors"]);
        (string noWarn, string warningsNotAsErrors) = ParseMsBuildProperties(evaluation, "NoWarn", "WarningsNotAsErrors");

        noWarn.ShouldBe("1570;1572;1573;1574");
        warningsNotAsErrors.ShouldBeEmpty();
        evaluation.ShouldBe(json);
    }

    [Fact]
    public void ContractsDocumentationPolicy_FailedEvaluationWithJson_PreservesBothDiagnosticStreams()
    {
        const string json = """{ "Properties": { "NoWarn": "1591", "WarningsNotAsErrors": "" } }""";
        const string error = "MSBUILD : error MSB1009: Project file does not exist.";
        var result = (ExitCode: 1, StandardOutput: json, StandardError: error);

        Shouldly.ShouldAssertException failure = Should.Throw<Shouldly.ShouldAssertException>(
            () => RequireSuccessfulDotnetOutput(result, ["msbuild", "missing.csproj"]));

        failure.Message.ShouldContain(json);
        failure.Message.ShouldContain(error);
        failure.Message.ShouldContain("missing.csproj");
    }

    [Fact]
    public void ContractsDocumentationPolicy_DefaultAndFreezeScopes_AreExplicit()
    {
        string root = FindRepoRoot();
        string editorConfig = File.ReadAllText(Path.Combine(root, ".editorconfig"));

        GetEditorConfigSeverity(editorConfig, "[*.cs]")
            .ShouldBe("none", "The default C# section must explicitly disable CS1591.");

        foreach (string scope in _freezeScopes)
        {
            string header = $"[src/Hexalith.FrontComposer.Contracts/{scope}/**.cs]";
            GetEditorConfigSeverity(editorConfig, header)
                .ShouldBe("warning", $"{header} must explicitly enable CS1591.");
        }
    }

    [Theory]
    [InlineData("", "dotnet_diagnostic.CS1591.severity = none", "none")]
    [InlineData("", "DOTNET_DIAGNOSTIC.cs1591.SEVERITY : none", "none")]
    [InlineData("", "# dotnet_diagnostic.CS1591.severity = none", "warning")]
    [InlineData("", "indent_size = 4", "warning")]
    [InlineData(" # repeated section ]", "dotnet_diagnostic.CS1591.severity = none ; disabled", "none")]
    public void ContractsDocumentationPolicy_RepeatedFreezeSection_UsesLastSeverityAssignment(
        string repeatedSectionHeaderSuffix,
        string repeatedSectionProperty,
        string expectedSeverity)
    {
        const string header = "[src/Hexalith.FrontComposer.Contracts/Attributes/**.cs]";
        string editorConfig = $"""
            {header}
            dotnet_diagnostic.CS1591.severity = warning

            [*.md]
            indent_size = 2

            {header}{repeatedSectionHeaderSuffix}
            {repeatedSectionProperty}

            [tests/**.cs]
            dotnet_diagnostic.CS1591.severity = none
            """;

        GetEditorConfigSeverity(editorConfig, header).ShouldBe(expectedSeverity);
    }

    [Fact]
    public void ContractsDocumentationPolicy_RootOwnedNoWarnEntries_ExcludeCs1591()
    {
        string root = FindRepoRoot();
        string[] excludedSegments = { ".git", "bin", "obj", "node_modules", "references" };

        AssertNoMsBuildCs1591Suppressions(root, excludedSegments);
        AssertNoCs1591PragmaDisables(root, excludedSegments);
        AssertNoCliCs1591Suppressions(root, excludedSegments);
    }

    [Fact]
    public void ContractsDocumentationPolicyReportsMalformedXmlAndOtherViolations()
    {
        DirectoryInfo fixture = Directory.CreateTempSubdirectory("fc-doc-policy-");
        try
        {
            string root = fixture.FullName;
            File.WriteAllText(Path.Combine(root, "01-malformed.props"), "<Project>");
            File.WriteAllText(
                Path.Combine(root, "02-suppressed.csproj"),
                "<Project><PropertyGroup><NoWarn>CS1591</NoWarn></PropertyGroup></Project>");
            File.WriteAllText(Path.Combine(root, "03-malformed.targets"), "<Project><PropertyGroup>");
            File.WriteAllText(
                Path.Combine(root, "04-demoted.props"),
                "<Project><PropertyGroup><WarningsNotAsErrors>1591</WarningsNotAsErrors></PropertyGroup></Project>");

            ShouldAssertException failure = Should.Throw<ShouldAssertException>(
                () => AssertNoMsBuildCs1591Suppressions(root, []));

            failure.Message.ShouldContain("01-malformed.props could not be parsed as MSBuild XML");
            failure.Message.ShouldContain("02-suppressed.csproj must not suppress CS1591 through NoWarn.");
            failure.Message.ShouldContain("03-malformed.targets could not be parsed as MSBuild XML");
            failure.Message.ShouldContain("04-demoted.props must not suppress CS1591 through WarningsNotAsErrors.");
        }
        finally
        {
            fixture.Delete(recursive: true);
        }
    }

    [Fact]
    public void ContractsDocumentationPolicy_FreezeScopes_MatchRealRecursiveSourceSets()
    {
        string root = FindRepoRoot();
        string contractsRoot = Path.Combine(root, "src", "Hexalith.FrontComposer.Contracts");

        foreach (string scope in _freezeScopes)
        {
            string scopeDirectory = Path.Combine(contractsRoot, scope);
            Directory.Exists(scopeDirectory).ShouldBeTrue($"Missing freeze-scope directory {scope}.");
            Directory.EnumerateFiles(scopeDirectory, "*.cs", SearchOption.AllDirectories)
                .ShouldNotBeEmpty($"Freeze scope {scope} must match real C# source recursively.");
        }
    }

    [Theory]
    [InlineData("net10.0")]
    [InlineData("net11.0")]
    [InlineData("netstandard2.0")]
    public async Task ContractsDocumentationPolicy_SyntheticBuilds_EnforceEveryScopeOnly(string targetFramework)
    {
        string root = FindRepoRoot();
        string temporaryRoot = Path.Combine(Path.GetTempPath(), "fc-doc-policy-" + Guid.NewGuid().ToString("N"));
        string temporarySrc = Path.Combine(temporaryRoot, "src");
        string temporaryContracts = Path.Combine(temporarySrc, "Hexalith.FrontComposer.Contracts");
        string projectPath = Path.Combine(temporaryContracts, "SyntheticContracts.csproj");

        try
        {
            _ = Directory.CreateDirectory(temporaryContracts);
            File.Copy(Path.Combine(root, ".editorconfig"), Path.Combine(temporaryRoot, ".editorconfig"));
            File.Copy(Path.Combine(root, "Directory.Build.props"), Path.Combine(temporaryRoot, "Directory.Build.props"));
            File.Copy(Path.Combine(root, "global.json"), Path.Combine(temporaryRoot, "global.json"));
            File.Copy(Path.Combine(root, "src", "Directory.Build.props"), Path.Combine(temporarySrc, "Directory.Build.props"));
            await File.WriteAllTextAsync(
                projectPath,
                $"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFramework>{targetFramework}</TargetFramework>
                    <IsPackable>false</IsPackable>
                  </PropertyGroup>
                </Project>
                """,
                TestContext.Current.CancellationToken).ConfigureAwait(true);

            foreach (string scope in _freezeScopes)
            {
                string scopeRoot = Path.Combine(temporaryContracts, scope);
                string nestedDirectory = Path.Combine(scopeRoot, "Nested");
                _ = Directory.CreateDirectory(nestedDirectory);
                await WriteSpecimenAsync(scopeRoot, $"{scope}Root", documented: false).ConfigureAwait(true);
                await WriteSpecimenAsync(nestedDirectory, scope, documented: false).ConfigureAwait(true);
            }

            string outsideDirectory = Path.Combine(temporaryContracts, "OutsideFreeze", "Nested");
            _ = Directory.CreateDirectory(outsideDirectory);
            await File.WriteAllTextAsync(
                Path.Combine(outsideDirectory, "UndocumentedOutsideFreeze.cs"),
                "namespace Synthetic; public sealed class UndocumentedOutsideFreeze;",
                TestContext.Current.CancellationToken).ConfigureAwait(true);

            (int negativeExitCode, string negativeStdout, string negativeStderr) = await RunDotnetResultAsync(
                temporaryRoot,
                TestContext.Current.CancellationToken,
                "build",
                projectPath,
                "-c",
                "Release",
                "-m:1",
                "/nr:false").ConfigureAwait(true);

            string negativeOutput = negativeStdout + Environment.NewLine + negativeStderr;
            negativeExitCode.ShouldNotBe(0, "Undocumented public symbols in freeze scopes must fail the build.");
            negativeOutput.ShouldContain("error CS1591");
            negativeOutput.ShouldNotContain("'UndocumentedOutsideFreeze'");
            foreach (string scope in _freezeScopes)
            {
                negativeOutput.ShouldContain($"'Undocumented{scope}Root'");
                negativeOutput.ShouldContain($"'Undocumented{scope}'");
            }

            foreach (string scope in _freezeScopes)
            {
                string scopeRoot = Path.Combine(temporaryContracts, scope);
                string nestedDirectory = Path.Combine(scopeRoot, "Nested");
                await WriteSpecimenAsync(scopeRoot, $"{scope}Root", documented: true).ConfigureAwait(true);
                await WriteSpecimenAsync(nestedDirectory, scope, documented: true).ConfigureAwait(true);
            }

            (int positiveExitCode, string positiveStdout, string positiveStderr) = await RunDotnetResultAsync(
                temporaryRoot,
                TestContext.Current.CancellationToken,
                "build",
                projectPath,
                "-c",
                "Release",
                "--no-restore",
                "--no-incremental",
                "-m:1",
                "/nr:false").ConfigureAwait(true);

            string positiveOutput = positiveStdout + Environment.NewLine + positiveStderr;
            positiveExitCode.ShouldBe(
                0,
                $"Documented freeze-scope symbols and undocumented out-of-scope symbols must compile.{Environment.NewLine}{positiveOutput}");
            positiveOutput.ShouldNotContain("error CS1591");
        }
        finally
        {
            if (Directory.Exists(temporaryRoot))
            {
                Directory.Delete(temporaryRoot, recursive: true);
            }
        }
    }

    private static void AssertNoMsBuildCs1591Suppressions(string root, string[] excludedSegments)
    {
        string[] extensions = { ".csproj", ".props", ".targets" };
        IEnumerable<string> files = Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Where(path => extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
            .Where(path => !Path.GetRelativePath(root, path)
                .Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                .Any(segment => excludedSegments.Contains(segment, StringComparer.OrdinalIgnoreCase)))
            .Order(StringComparer.Ordinal);

        List<string> violations = [];
        foreach (string file in files)
        {
            string relativePath = Path.GetRelativePath(root, file);
            XDocument document;
            try
            {
                document = XDocument.Load(file);
            }
            catch (XmlException exception)
            {
                violations.Add($"{relativePath} could not be parsed as MSBuild XML. {exception.Message}");
                continue;
            }

            foreach (XElement property in document.Descendants()
                .Where(element => element.Name.LocalName is "NoWarn" or "WarningsNotAsErrors"))
            {
                if (SplitDiagnosticIds(property.Value)
                    .Any(id => id.Equals("1591", StringComparison.OrdinalIgnoreCase)
                        || id.Equals("CS1591", StringComparison.OrdinalIgnoreCase)))
                {
                    violations.Add($"{relativePath} must not suppress CS1591 through {property.Name.LocalName}.");
                }
            }
        }

        violations.ShouldBeEmpty(string.Join(Environment.NewLine, violations));
    }

    private static void AssertNoCs1591PragmaDisables(string root, string[] excludedSegments)
    {
        IEnumerable<string> sourceFiles = Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(path => !Path.GetRelativePath(root, path)
                .Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                .Any(segment => excludedSegments.Contains(segment, StringComparer.OrdinalIgnoreCase)));

        foreach (string file in sourceFiles)
        {
            foreach (Match match in _pragmaDisableCs1591.Matches(File.ReadAllText(file)))
            {
                bool disablesCs1591 = SplitDiagnosticIds(match.Groups["ids"].Value)
                    .Any(id => id.Equals("1591", StringComparison.OrdinalIgnoreCase)
                        || id.Equals("CS1591", StringComparison.OrdinalIgnoreCase));

                disablesCs1591.ShouldBeFalse(
                    $"{Path.GetRelativePath(root, file)} must not disable CS1591 with #pragma warning disable.");
            }
        }
    }

    private static void AssertNoCliCs1591Suppressions(string root, string[] excludedSegments)
    {
        string[] extensions = { ".yml", ".yaml", ".ps1", ".sh", ".py", ".md", ".props", ".targets", ".csproj" };
        IEnumerable<string> files = Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Where(path => extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
            .Where(path => !Path.GetRelativePath(root, path)
                .Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                .Any(segment => excludedSegments.Contains(segment, StringComparer.OrdinalIgnoreCase)));

        foreach (string file in files)
        {
            string relativePath = Path.GetRelativePath(root, file);
            if (relativePath.StartsWith("_bmad-output", StringComparison.OrdinalIgnoreCase)
                || relativePath.StartsWith("docs", StringComparison.OrdinalIgnoreCase))
            {
                // Story/docs prose may cite the forbidden forms; only executable/config surfaces are sealed.
                continue;
            }

            _cliCs1591Suppression.IsMatch(File.ReadAllText(file)).ShouldBeFalse(
                $"{relativePath} must not suppress CS1591 through a command-line NoWarn/nowarn argument.");
        }
    }

    private static (string NoWarn, string WarningsNotAsErrors) ParseMsBuildProperties(
        string evaluation,
        string noWarnName,
        string warningsNotAsErrorsName)
    {
        // -getProperty:A,B emits either JSON (SDK 8+) or bare values; accept both shapes.
        string trimmed = evaluation.Trim();
        if (trimmed.StartsWith('{'))
        {
            using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(trimmed);
            System.Text.Json.JsonElement properties = document.RootElement.TryGetProperty("Properties", out System.Text.Json.JsonElement nested)
                ? nested
                : document.RootElement;
            return (
                properties.GetProperty(noWarnName).GetString() ?? string.Empty,
                properties.GetProperty(warningsNotAsErrorsName).GetString() ?? string.Empty);
        }

        // Fallback: sequential -getProperty without JSON returns newline-separated values in request order.
        string[] lines = trimmed.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        lines.Length.ShouldBeGreaterThanOrEqualTo(
            2,
            $"Expected NoWarn and WarningsNotAsErrors values from msbuild evaluation.{Environment.NewLine}{evaluation}");
        return (lines[0], lines[1]);
    }

    private static string[] SplitDiagnosticIds(string value)
        => value.Split(
            [';', ',', ' ', '\r', '\n', '\t'],
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static string? GetEditorConfigSeverity(string editorConfig, string header)
    {
        const string severityKey = "dotnet_diagnostic.CS1591.severity";
        string? severity = null;
        bool matchesHeader = false;
        using StringReader reader = new(editorConfig);
        while (reader.ReadLine() is { } rawLine)
        {
            string line = rawLine.Trim();
            Match sectionHeader = _editorConfigSectionHeader.Match(line);
            if (sectionHeader.Success)
            {
                matchesHeader = sectionHeader.Groups["header"].Value.Equals(header, StringComparison.Ordinal);
                continue;
            }

            int separator = line.IndexOfAny(['=', ':']);
            if (matchesHeader
                && separator >= 0
                && line.AsSpan(0, separator).Trim().Equals(severityKey, StringComparison.OrdinalIgnoreCase))
            {
                ReadOnlySpan<char> value = line.AsSpan(separator + 1);
                int comment = value.IndexOfAny('#', ';');
                severity = (comment < 0 ? value : value[..comment]).Trim().ToString().ToLowerInvariant();
            }
        }

        return severity;
    }

    private static Task WriteSpecimenAsync(string directory, string symbolSuffix, bool documented)
    {
        string documentation = documented
            ? $"/// <summary>Documented synthetic symbol for the {symbolSuffix} freeze specimen.</summary>{Environment.NewLine}"
            : string.Empty;
        string source = $"namespace Synthetic;{Environment.NewLine}{documentation}public sealed class Undocumented{symbolSuffix};{Environment.NewLine}";
        return File.WriteAllTextAsync(
            Path.Combine(directory, $"Undocumented{symbolSuffix}.cs"),
            source,
            TestContext.Current.CancellationToken);
    }

    private static async Task<string> RunDotnetAsync(
        string workingDirectory,
        CancellationToken cancellationToken,
        params string[] arguments)
    {
        (int ExitCode, string StandardOutput, string StandardError) result = await RunDotnetResultAsync(
            workingDirectory,
            cancellationToken,
            arguments).ConfigureAwait(false);

        return RequireSuccessfulDotnetOutput(result, arguments);
    }

    private static string RequireSuccessfulDotnetOutput(
        (int ExitCode, string StandardOutput, string StandardError) result,
        IReadOnlyList<string> arguments)
    {
        result.ExitCode.ShouldBe(
            0,
            $"dotnet {string.Join(' ', arguments)} failed.{Environment.NewLine}{result.StandardOutput}{Environment.NewLine}{result.StandardError}");
        // Successful MSBuild server fallback notices belong to stderr, outside the property JSON.
        return result.StandardOutput;
    }

    private static async Task<(int ExitCode, string StandardOutput, string StandardError)> RunDotnetResultAsync(
        string workingDirectory,
        CancellationToken cancellationToken,
        params string[] arguments)
    {
        ProcessStartInfo startInfo = new("dotnet")
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
        };

        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Failed to start dotnet.");

        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(DotnetTimeout);
        CancellationToken effectiveToken = timeout.Token;

        try
        {
            Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync(effectiveToken);
            Task<string> stderrTask = process.StandardError.ReadToEndAsync(effectiveToken);
            await process.WaitForExitAsync(effectiveToken).ConfigureAwait(false);
            string stdout = await stdoutTask.ConfigureAwait(false);
            string stderr = await stderrTask.ConfigureAwait(false);

            return (process.ExitCode, stdout, stderr);
        }
        catch (OperationCanceledException)
        {
            TryKillProcessTree(process);
            throw;
        }
    }

    private static void TryKillProcessTree(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (InvalidOperationException)
        {
            // Process already exited between the HasExited check and Kill.
        }
        catch (System.ComponentModel.Win32Exception)
        {
            // Process already gone or not killable in this environment.
        }
    }

    private static string FindRepoRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Hexalith.FrontComposer.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Could not locate repository root.");
    }
}
