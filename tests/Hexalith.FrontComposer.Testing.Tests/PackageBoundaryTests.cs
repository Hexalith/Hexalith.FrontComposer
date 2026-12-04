using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Text.Json;
using System.Xml.Linq;

using Shouldly;

using Xunit;

namespace Hexalith.FrontComposer.Testing.Tests;

public sealed class PackageBoundaryTests {
    private const string FluentComponents = "Microsoft.FluentUI.AspNetCore.Components";
    private const string FluentIcons = "Microsoft.FluentUI.AspNetCore.Components.Icons";
    private const string TestingProject = "src/Hexalith.FrontComposer.Testing/Hexalith.FrontComposer.Testing.csproj";

    private static readonly string[] _consumerDependencies = [
        FluentComponents,
        FluentIcons,
        "Microsoft.Extensions.Localization.Abstractions",
        "Microsoft.NET.Test.Sdk",
        "xunit.runner.visualstudio",
        "xunit.v3",
        "xunit.v3.assert",
    ];

    [Fact]
    public void PublicApi_ExportedTypes_MatchIntentionalBaseline() {
        string root = FindRepoRoot();
        string baselinePath = Path.Combine(root, "src", "Hexalith.FrontComposer.Testing", "PublicAPI.Shipped.txt");
        string[] expected = File.ReadAllLines(baselinePath)
            .Where(line => !string.IsNullOrWhiteSpace(line) && !line.StartsWith('#'))
            .Order(StringComparer.Ordinal)
            .ToArray();

        string[] actual = EnumeratePublicApi(typeof(FrontComposerTestBase).Assembly)
            .Order(StringComparer.Ordinal)
            .ToArray();

        actual.ShouldBe(expected);
    }

    [Fact]
    public async Task DotnetPack_TestingPackage_DoesNotLeakRepoLocalArtifactsOrInternalTestAssemblies() {
        string root = FindRepoRoot();
        string output = Path.Combine(Path.GetTempPath(), "fc-testing-pack-" + Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(output);

        await RunDotnetAsync(root, TestContext.Current.CancellationToken, "pack", TestingProject, "-c", "Release", "-o", output, "--no-build", "-m:1", "/nr:false").ConfigureAwait(true);

        string package = Directory.GetFiles(output, "Hexalith.FrontComposer.Testing.*.nupkg").Single();
        using ZipArchive archive = ZipFile.OpenRead(package);
        string[] entries = archive.Entries.Select(e => e.FullName).ToArray();

        entries.ShouldContain(e => e.EndsWith("lib/net11.0/Hexalith.FrontComposer.Testing.dll", StringComparison.Ordinal));
        entries.ShouldContain(e => string.Equals(e, "README.md", StringComparison.Ordinal));
        entries.ShouldContain(e => e.EndsWith("build/Hexalith.FrontComposer.Testing.PublicAPI.Shipped.txt", StringComparison.Ordinal));
        entries.ShouldNotContain(e => e.Contains("tests/", StringComparison.OrdinalIgnoreCase));
        entries.ShouldNotContain(e => e.Contains("bin/", StringComparison.OrdinalIgnoreCase));
        entries.ShouldNotContain(e => e.Contains("obj/", StringComparison.OrdinalIgnoreCase));
        entries.ShouldNotContain(e => e.Contains("screenshots", StringComparison.OrdinalIgnoreCase));
        entries.ShouldNotContain(e => e.Contains(".git", StringComparison.OrdinalIgnoreCase));

        string nuspec = ReadNuspec(archive);
        nuspec.ShouldContain("Hexalith.FrontComposer.Contracts");
        nuspec.ShouldContain("Hexalith.FrontComposer.Shell");
        nuspec.ShouldContain("bunit");
        nuspec.ShouldContain("Microsoft.FluentUI.AspNetCore.Components");
        nuspec.ShouldNotContain("Hexalith.FrontComposer.Shell.Tests");
        nuspec.ShouldNotContain("NSubstitute");
        nuspec.ShouldNotContain("Shouldly");
        nuspec.ShouldNotContain("xunit.v3");
    }

    [Theory]
    [InlineData("Microsoft.Extensions.Localization.Abstractions")]
    [InlineData("Microsoft.NET.Test.Sdk")]
    public async Task CentralPackageVersion_Mismatch_ReportsExpectedAndActualBeforePackaging(string packageId) {
        Dictionary<string, string> versions = await ReadConsumerDependencyVersionsAsync(
            FindRepoRoot(), TestContext.Current.CancellationToken).ConfigureAwait(true);
        string actualVersion = versions[packageId];
        string mismatchedVersion = actualVersion == "0.0.0-boundary-probe"
            ? "0.0.1-boundary-probe"
            : "0.0.0-boundary-probe";
        ShouldAssertException exception = Should.Throw<ShouldAssertException>(() =>
            AssertDependencyVersion(packageId, actualVersion, mismatchedVersion));

        exception.Message.ShouldContain(mismatchedVersion);
        exception.Message.ShouldContain(actualVersion);
    }

    [Fact]
    public void SyntheticCatalogKeepsDistinctFluentPinsInConsumerReferences() {
        Dictionary<string, string> versions = ReadConsumerDependencyVersions(CreateCatalogFixture());
        XElement[] references = CreateConsumerPackageReferences(versions);

        references.Length.ShouldBe(_consumerDependencies.Length);
        references.ShouldContain(reference =>
            (string?)reference.Attribute("Include") == FluentComponents && (string?)reference.Attribute("Version") == "5.1.1");
        references.ShouldContain(reference =>
            (string?)reference.Attribute("Include") == FluentIcons && (string?)reference.Attribute("Version") == "5.1.2");
    }

    [Fact]
    public void SyntheticCatalogReportsPackageIdWhenVersionMetadataIsMissing() {
        ShouldAssertException exception = Should.Throw<ShouldAssertException>(() =>
            ReadConsumerDependencyVersions(CreateCatalogFixture(packageWithoutVersion: FluentIcons)));

        exception.Message.ShouldContain(FluentIcons);
        exception.Message.ShouldContain("Version metadata");
    }

    [Fact]
    public async Task CleanTemporaryConsumer_RestoresFromPackedNupkgs_WithoutRepoRelativeProjectReferences() {
        string root = FindRepoRoot();
        Dictionary<string, string> versions = await ReadConsumerDependencyVersionsAsync(
            root, TestContext.Current.CancellationToken).ConfigureAwait(true);
        string packageOutput = Path.Combine(Path.GetTempPath(), "fc-testing-clean-pack-" + Guid.NewGuid().ToString("N"));
        string consumer = Path.Combine(Path.GetTempPath(), "fc-testing-consumer-" + Guid.NewGuid().ToString("N"));
        string packageVersion = "2.0.0-review.g" + Guid.NewGuid().ToString("N")[..8];
        string? configuredPackages = Environment.GetEnvironmentVariable("NUGET_PACKAGES");
        string fallbackPackages = string.IsNullOrWhiteSpace(configuredPackages)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages")
            : Path.GetFullPath(configuredPackages, root);
        _ = Directory.CreateDirectory(packageOutput);
        _ = Directory.CreateDirectory(consumer);

        await RunDotnetAsync(root, TestContext.Current.CancellationToken, "pack", "src/Hexalith.FrontComposer.Contracts/Hexalith.FrontComposer.Contracts.csproj", "-c", "Release", "-o", packageOutput, "--no-build", "-m:1", "/nr:false", $"-p:Version={packageVersion}").ConfigureAwait(true);
        await RunDotnetAsync(root, TestContext.Current.CancellationToken, "pack", "src/Hexalith.FrontComposer.Contracts.UI/Hexalith.FrontComposer.Contracts.UI.csproj", "-c", "Release", "-o", packageOutput, "--no-build", "-m:1", "/nr:false", $"-p:Version={packageVersion}").ConfigureAwait(true);
        await RunDotnetAsync(root, TestContext.Current.CancellationToken, "pack", "src/Hexalith.FrontComposer.Shell/Hexalith.FrontComposer.Shell.csproj", "-c", "Release", "-o", packageOutput, "--no-build", "-m:1", "/nr:false", $"-p:Version={packageVersion}").ConfigureAwait(true);
        await RunDotnetAsync(root, TestContext.Current.CancellationToken, "pack", TestingProject, "-c", "Release", "-o", packageOutput, "--no-build", "-m:1", "/nr:false", $"-p:Version={packageVersion}").ConfigureAwait(true);

        AssertPackageDependencyVersion(packageOutput, "Hexalith.FrontComposer.Contracts.UI", FluentComponents, versions[FluentComponents]);
        AssertPackageDependencyVersion(packageOutput, "Hexalith.FrontComposer.Shell", FluentComponents, versions[FluentComponents]);
        AssertPackageDependencyVersion(packageOutput, "Hexalith.FrontComposer.Shell", FluentIcons, versions[FluentIcons]);
        AssertPackageDependencyVersion(packageOutput, "Hexalith.FrontComposer.Testing", FluentComponents, versions[FluentComponents]);
        AssertPackageDependencyVersion(packageOutput, "Hexalith.FrontComposer.Testing", FluentIcons, versions[FluentIcons]);

        string packageReferences = string.Join(Environment.NewLine, CreateConsumerPackageReferences(versions).Select(reference => "    " + reference));
        await File.WriteAllTextAsync(Path.Combine(consumer, "Consumer.csproj"), $$"""
<Project Sdk="Microsoft.NET.Sdk.Razor">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <NuGetAudit>false</NuGetAudit>
    <RestorePackagesPath>$(MSBuildProjectDirectory)/packages</RestorePackagesPath>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Hexalith.FrontComposer.Testing" Version="{{packageVersion}}" />
{{packageReferences}}
  </ItemGroup>
</Project>
""", TestContext.Current.CancellationToken).ConfigureAwait(true);
        string nugetConfigPath = Path.Combine(consumer, "nuget.config");
        await File.WriteAllTextAsync(nugetConfigPath, $$"""
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="{{packageOutput}}" />
  </packageSources>
  <fallbackPackageFolders>
    <add key="global" value="{{fallbackPackages}}" />
  </fallbackPackageFolders>
</configuration>
""", TestContext.Current.CancellationToken).ConfigureAwait(true);
        string nugetConfig = await File.ReadAllTextAsync(nugetConfigPath, TestContext.Current.CancellationToken).ConfigureAwait(true);
        nugetConfig.ShouldNotContain("http://", customMessage: "the clean consumer must not use a network package source.");
        nugetConfig.ShouldNotContain("https://", customMessage: "the clean consumer must not use a network package source.");
        await File.WriteAllTextAsync(Path.Combine(consumer, "ConsumerSmokeTests.cs"), """
using Bunit;
using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Contracts.Storage;
using Hexalith.FrontComposer.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public sealed class ConsumerSmokeTests
{
    [Fact]
    public async Task TestHost_DispatchesWithoutInternalTestAssemblies()
    {
        using BunitContext context = new();
        using FrontComposerTestHostBuilder host = context.Services.AddFrontComposerTestHost(context);
        ICommandService service = context.Services.GetRequiredService<ICommandService>();
        IStorageService storage = context.Services.GetRequiredService<IStorageService>();
        Assert.IsType<InMemoryStorageService>(storage);
        Assert.Equal(Microsoft.FluentUI.AspNetCore.Components.TextTag.Span, Typography.Body.Tag);
        await storage.SetAsync("smoke", "stored", Xunit.TestContext.Current.CancellationToken);
        Assert.Equal("stored", await storage.GetAsync<string>("smoke", Xunit.TestContext.Current.CancellationToken));
        await service.DispatchAsync(new SmokeCommand { Name = "demo" }, Xunit.TestContext.Current.CancellationToken);
        Assert.Single(host.CommandService.Evidence);
    }

    private sealed class SmokeCommand
    {
        public string? Name { get; init; }
    }
}
""", TestContext.Current.CancellationToken).ConfigureAwait(true);

        // Only external dependencies may enter the fallback cache. The unique packed
        // FrontComposer versions must still be restored from the consumer's local feed.
        await WarmExternalDependenciesAsync(root, packageOutput, Path.Combine(consumer, "Consumer.csproj"), fallbackPackages, TestContext.Current.CancellationToken).ConfigureAwait(true);

        await RunDotnetAsync(consumer, TestContext.Current.CancellationToken, "restore", "--configfile", nugetConfigPath, "--no-http-cache", "-m:1", "/nr:false").ConfigureAwait(true);
        await RunDotnetAsync(consumer, TestContext.Current.CancellationToken, "build", "--no-restore", "-m:1", "/nr:false").ConfigureAwait(true);

        string assets = await File.ReadAllTextAsync(Path.Combine(consumer, "obj", "project.assets.json"), TestContext.Current.CancellationToken).ConfigureAwait(true);
        assets.ShouldContain($"\"Hexalith.FrontComposer.Contracts/{packageVersion}\"");
        assets.ShouldContain($"\"Hexalith.FrontComposer.Contracts.UI/{packageVersion}\"");
        assets.ShouldContain($"\"Hexalith.FrontComposer.Shell/{packageVersion}\"");
        assets.ShouldContain($"\"Hexalith.FrontComposer.Testing/{packageVersion}\"");
        foreach (string packageId in _consumerDependencies) {
            assets.ShouldContain($"\"{packageId}/{versions[packageId]}\"");
        }
        assets.ShouldNotContain("\"Microsoft.FluentUI.AspNetCore.Components/4.");
        assets.ShouldNotContain("\"Microsoft.FluentUI.AspNetCore.Components.Icons/4.");
        assets.ShouldNotContain("\"type\": \"project\"");
        assets.ShouldNotContain(root.Replace('\\', '/'));
    }

    private static async Task WarmExternalDependenciesAsync(
        string root,
        string packageOutput,
        string consumerProjectPath,
        string fallbackPackages,
        CancellationToken cancellationToken) {
        List<XElement> references = XDocument.Load(consumerProjectPath)
            .Descendants("PackageReference")
            .Select(reference => new XElement(reference))
            .ToList();
        foreach (string package in Directory.EnumerateFiles(packageOutput, "*.nupkg")) {
            using ZipArchive archive = ZipFile.OpenRead(package);
            XDocument nuspec = XDocument.Parse(ReadNuspec(archive));
            references.AddRange(nuspec.Descendants()
                .Where(element => string.Equals(element.Name.LocalName, "dependency", StringComparison.Ordinal))
                .Select(dependency => new XElement("PackageReference",
                    new XAttribute("Include", dependency.Attribute("id")!.Value),
                    new XAttribute("Version", dependency.Attribute("version")!.Value))));
        }

        IEnumerable<XElement> externalReferences = references
            .Where(reference => !reference.Attribute("Include")!.Value.StartsWith("Hexalith.FrontComposer.", StringComparison.OrdinalIgnoreCase))
            .GroupBy(reference => reference.Attribute("Include")!.Value, StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => new XElement("PackageReference",
                new XAttribute("Include", group.Key),
                new XAttribute("Version", group.Select(reference => reference.Attribute("Version")!.Value).Distinct(StringComparer.Ordinal).Single())));
        XDocument project = new(new XElement("Project",
            new XAttribute("Sdk", "Microsoft.NET.Sdk"),
            new XElement("PropertyGroup",
                new XElement("TargetFramework", "net11.0"),
                new XElement("RestorePackagesPath", fallbackPackages)),
            new XElement("ItemGroup", externalReferences)));
        string warmup = Path.Combine(Path.GetTempPath(), "fc-testing-external-dependencies-" + Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(warmup);
        await File.WriteAllTextAsync(Path.Combine(warmup, "ExternalDependencies.csproj"), project.ToString(), cancellationToken).ConfigureAwait(true);
        await RunDotnetAsync(warmup, cancellationToken, "restore", "--configfile", Path.Combine(root, "nuget.config"), "--no-http-cache", "-m:1", "/nr:false").ConfigureAwait(true);
    }

    private static string ReadNuspec(ZipArchive archive) {
        ZipArchiveEntry entry = archive.Entries.Single(e => e.FullName.EndsWith(".nuspec", StringComparison.Ordinal));
        using Stream stream = entry.Open();
        using StreamReader reader = new(stream);
        return reader.ReadToEnd();
    }

    private static async Task<Dictionary<string, string>> ReadConsumerDependencyVersionsAsync(string root, CancellationToken cancellationToken) {
        // Evaluate the same central catalog used by pack, including umbrella overrides,
        // without relying on the versions observed in the resulting consumer restore.
        string output = await RunDotnetAsync(root, cancellationToken, "msbuild", TestingProject, "-p:Configuration=Release", "-nologo", "-m:1", "/nr:false", "-getItem:PackageVersion").ConfigureAwait(false);
        using JsonDocument document = JsonDocument.Parse(output);
        return ReadConsumerDependencyVersions(document.RootElement.GetProperty("Items").GetProperty("PackageVersion"));
    }

    private static Dictionary<string, string> ReadConsumerDependencyVersions(JsonElement catalog) {
        Dictionary<string, string> versions = new(StringComparer.Ordinal);
        foreach (string packageId in _consumerDependencies) {
            JsonElement package = catalog.EnumerateArray()
                .Where(item => string.Equals(item.GetProperty("Identity").GetString(), packageId, StringComparison.OrdinalIgnoreCase))
                .ShouldHaveSingleItem($"The effective central catalog must define exactly one version for {packageId}.");
            package.TryGetProperty("Version", out JsonElement versionMetadata).ShouldBeTrue(
                $"The effective central catalog must include Version metadata for {packageId}.");
            versionMetadata.ValueKind.ShouldBe(JsonValueKind.String, $"Version metadata for {packageId} must be a string.");
            string version = versionMetadata.GetString().ShouldNotBeNull();
            version.ShouldNotBeNullOrWhiteSpace($"Version metadata for {packageId} must not be blank.");
            versions.Add(packageId, version);
        }

        return versions;
    }

    private static XElement[] CreateConsumerPackageReferences(Dictionary<string, string> versions) =>
        [.. _consumerDependencies.Select(packageId => new XElement("PackageReference",
            new XAttribute("Include", packageId), new XAttribute("Version", versions[packageId])))];

    private static JsonElement CreateCatalogFixture(string? packageWithoutVersion = null) =>
        JsonSerializer.SerializeToElement(_consumerDependencies.Select(packageId => {
            Dictionary<string, string> item = new(StringComparer.Ordinal) { ["Identity"] = packageId };
            if (packageId != packageWithoutVersion) {
                item["Version"] = packageId switch {
                    FluentComponents => "5.1.1",
                    FluentIcons => "5.1.2",
                    _ => "1.2.3",
                };
            }

            return item;
        }));

    private static void AssertDependencyVersion(string dependencyId, string actualVersion, string expectedVersion)
        => actualVersion.ShouldBe(expectedVersion, $"Expected the required version of {dependencyId}.");

    private static void AssertPackageDependencyVersion(string packageOutput, string packageId, string dependencyId, string expectedVersion) {
        string package = Directory.GetFiles(packageOutput, $"{packageId}.*.nupkg").Single();
        using ZipArchive archive = ZipFile.OpenRead(package);
        ZipArchiveEntry nuspec = archive.Entries.Single(entry => entry.FullName.EndsWith(".nuspec", StringComparison.Ordinal));
        using Stream stream = nuspec.Open();
        XDocument document = XDocument.Load(stream);
        string actualVersion = document
            .Descendants()
            .Where(element => string.Equals(element.Name.LocalName, "dependency", StringComparison.Ordinal))
            .Where(element => string.Equals((string?)element.Attribute("id"), dependencyId, StringComparison.Ordinal))
            .Select(element => (string?)element.Attribute("version"))
            .Distinct(StringComparer.Ordinal)
            .Single()!;

        AssertDependencyVersion(dependencyId, actualVersion, expectedVersion);
    }

    private static string FormatTypeName(Type type) {
        if (type.IsGenericParameter) {
            return type.Name;
        }

        if (type.IsArray) {
            return FormatTypeName(type.GetElementType()!) + "[]";
        }

        if (type.IsByRef) {
            return FormatTypeName(type.GetElementType()!);
        }

        if (type == typeof(void)) {
            return "void";
        }

        if (!type.IsGenericType) {
            return type.FullName!;
        }

        string name = type.FullName ?? type.Name;
        int tick = name.IndexOf('`', StringComparison.Ordinal);
        string genericName = tick < 0 ? name : name[..tick];
        string args = string.Join(",", type.GetGenericArguments().Select(FormatTypeName));
        return $"{genericName}<{args}>";
    }

    private static IEnumerable<string> EnumeratePublicApi(Assembly assembly) {
        foreach (Type type in assembly
            .GetExportedTypes()
            .Where(type => type.Namespace == "Hexalith.FrontComposer.Testing")
            .OrderBy(FormatTypeName, StringComparer.Ordinal)) {
            string typeName = FormatTypeName(type);
            yield return typeName;

            foreach (ConstructorInfo constructor in type.GetConstructors(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)) {
                yield return $"{typeName}.#ctor({FormatParameters(constructor)})";
            }

            foreach (PropertyInfo property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)) {
                MethodInfo? getter = property.GetMethod;
                MethodInfo? setter = property.SetMethod;
                string access = $"{(getter is null ? "-" : "get")}/{(setter is null ? "-" : "set")}";
                yield return $"{typeName}.{property.Name}:{FormatTypeName(property.PropertyType)}:{access}";
            }

            foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)) {
                yield return $"{typeName}.{field.Name}:{FormatTypeName(field.FieldType)}";
            }

            foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(method => !method.IsSpecialName)) {
                string genericArgs = method.IsGenericMethodDefinition
                    ? $"<{string.Join(",", method.GetGenericArguments().Select(arg => arg.Name))}>"
                    : string.Empty;
                yield return $"{typeName}.{method.Name}{genericArgs}({FormatParameters(method)}):{FormatTypeName(method.ReturnType)}";
            }
        }
    }

    private static string FormatParameters(MethodBase method)
        => string.Join(",", method.GetParameters().Select(parameter => FormatTypeName(parameter.ParameterType)));

    private static async Task<string> RunDotnetAsync(string workingDirectory, CancellationToken cancellationToken, params string[] args) {
        ProcessStartInfo startInfo = new("dotnet") {
            WorkingDirectory = workingDirectory,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
        };
        foreach (string arg in args) {
            startInfo.ArgumentList.Add(arg);
        }

        using Process process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Failed to start dotnet.");
        Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        Task<string> stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        string stdout = await stdoutTask.ConfigureAwait(false);
        string stderr = await stderrTask.ConfigureAwait(false);

        if (process.ExitCode != 0) {
            throw new InvalidOperationException(
                $"dotnet {string.Join(' ', args)} failed with exit code {process.ExitCode}.{Environment.NewLine}{stdout}{Environment.NewLine}{stderr}");
        }

        return stdout;
    }

    private static string FindRepoRoot() {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null) {
            if (File.Exists(Path.Combine(directory.FullName, "Hexalith.FrontComposer.slnx"))) {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Could not locate repository root.");
    }
}
