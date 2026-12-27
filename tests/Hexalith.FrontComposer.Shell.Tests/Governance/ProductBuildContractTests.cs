using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Governance;

[Trait("Category", "Governance")]
public sealed class ProductBuildContractTests {
    private static readonly string[] ApprovedStrykerTargetRoots = [
        "src/Hexalith.FrontComposer.SourceTools/Parsing",
        "src/Hexalith.FrontComposer.SourceTools/Transforms",
    ];

    private static readonly string[] StrykerTriageActions = [
        "kill-with-test",
        "accepted-equivalent",
        "deferred-with-issue",
    ];

    [Fact]
    public void VerifySponsorship_OwnerApproval_IsAppliedThroughSharedTestConfiguration() {
        string root = TestRepository.RepositoryRoot();
        string testPropsPath = Path.Combine(root, "tests", "Directory.Build.props");
        XDocument testProps = XDocument.Load(testPropsPath);

        XElement sponsorship = testProps
            .Descendants("PropertyGroup")
            .Single(group => group.Element("Verify_GitHubSponsorAccount") is not null);

        sponsorship.Element("Verify_GitHubSponsorAccount")!.Value.ShouldBe("jpiquot");
        sponsorship.Element("Verify_SponsorshipStart")!.Value.ShouldBe("2026-09-17");
        sponsorship.Element("Verify_SponsorshipPrivateUntil")!.Value.ShouldBe("2027-09");
        string approvedUntil = sponsorship.Element("FrontComposerVerifySponsorshipApprovedUntil")!.Value;
        approvedUntil.ShouldBe("2031-09-17");
        DateOnly.ParseExact(approvedUntil, "yyyy-MM-dd", CultureInfo.InvariantCulture)
            .ShouldBeGreaterThanOrEqualTo(
                DateOnly.FromDateTime(DateTime.UtcNow),
                "the owner-approved sponsorship assertion must not remain active after its recorded term.");

        string[] alternateSponsorModes = [
            "Verify_OpenCollectiveSponsorAccount",
            "Verify_PolarSponsorAccount",
            "Verify_SponsorshipExemption",
            "Verify_SponsorshipExemptionUntil",
            "Verify_SponsorshipLicenseIgnored",
            "Verify_SponsorshipLicensedUntil",
        ];
        foreach (string propertyName in alternateSponsorModes) {
            testProps.Descendants(propertyName).ShouldBeEmpty(
                $"the owner-approved GitHub sponsorship assertion does not authorize {propertyName}.");
        }

        string[] approvedSponsorProperties = [
            "Verify_GitHubSponsorAccount",
            "Verify_SponsorshipStart",
            "Verify_SponsorshipPrivateUntil",
            .. alternateSponsorModes,
        ];
        HashSet<string> approvedSponsorPropertyNames = new(approvedSponsorProperties, StringComparer.Ordinal);
        string[] projectOverrides = [.. TestRepository.EnumerateRepositoryOwnedBuildInputs(root)
            .Where(file => !string.Equals(file, testPropsPath, StringComparison.Ordinal))
            .Where(file => XDocument.Load(file)
                .Descendants()
                .Any(element => approvedSponsorPropertyNames.Contains(element.Name.LocalName)))
            .Select(file => Path.GetRelativePath(root, file))];
        projectOverrides.ShouldBeEmpty(
            "repository-owned projects and build inputs must inherit the owner-approved shared SponsorCheck assertion without local overrides.");
    }

    [Fact]
    public void ValidateNugetPackagesScript_FailsClosedOnEmptyPackageDirectory() {
        string root = TestRepository.RepositoryRoot();
        string emptyDir = Path.Combine(Path.GetTempPath(), $"fc-empty-nupkgs-{Guid.NewGuid():N}");
        Directory.CreateDirectory(emptyDir);
        try {
            TestRepository.ProcessResult result = TestRepository.RunPython(root, ["scripts/validate-nuget-packages.py", emptyDir]);
            result.ExitCode.ShouldNotBe(
                0,
                $"validate-nuget-packages.py must fail closed on a package set that is not the 8 expected packages. stdout={result.Output} stderr={result.Error}");
            (result.Output + result.Error).ShouldContain(
                "Expected 8 packages",
                customMessage: "the failure must name the package-count mismatch so operators can act.");
        }
        finally {
            if (Directory.Exists(emptyDir)) {
                Directory.Delete(emptyDir, recursive: true);
            }
        }
    }

    [Fact]
    public void HexalithDependencyMode_DefaultsToProjectReferencesForDebugAndPackagesForRelease() {
        string root = TestRepository.RepositoryRoot();
        string directoryBuildProps = File.ReadAllText(Path.Combine(root, "Directory.Build.props"));
        string appHostProject = File.ReadAllText(Path.Combine(root, "src", "Hexalith.FrontComposer.AppHost", "Hexalith.FrontComposer.AppHost.csproj"));
        string appHostProgram = File.ReadAllText(Path.Combine(root, "src", "Hexalith.FrontComposer.AppHost", "Program.cs"));

        directoryBuildProps.ShouldContain("UseHexalithProjectReferences");
        directoryBuildProps.ShouldContain("$(Configuration)' == 'Debug'\">true</UseHexalithProjectReferences>");
        directoryBuildProps.ShouldContain("<Import Project=\"deps.local.props\" Condition=\"'$(UseHexalithProjectReferences)' == 'true'");
        directoryBuildProps.ShouldContain("<Import Project=\"deps.nuget.props\" Condition=\"'$(UseHexalithProjectReferences)' != 'true'");
        directoryBuildProps.ShouldContain("UseNuGetDeps", customMessage: "the legacy inverse switch remains supported for existing scripts");

        File.Exists(Path.Combine(root, "deps.local.props")).ShouldBeTrue();
        File.Exists(Path.Combine(root, "deps.nuget.props")).ShouldBeTrue();
        appHostProject.ShouldContain("ProjectReference Include=\"$(EventStorePath)/src/Hexalith.EventStore.Aspire/Hexalith.EventStore.Aspire.csproj\"");
        appHostProject.ShouldContain("Condition=\"'$(HexalithEventStoreFromSource)' == 'true'\"");
        appHostProject.ShouldContain("PackageReference Include=\"Hexalith.EventStore.Aspire\"");
        appHostProject.ShouldContain("Condition=\"'$(HexalithEventStoreFromSource)' != 'true'\"");
        appHostProgram.ShouldNotContain(
            "Hexalith.Commons.Aspire",
            customMessage: "Hexalith.Commons.Aspire is not published as a NuGet package, so AppHost Release builds must not depend on it.");
    }

    [Fact]
    public void AppHostReleaseEventStoreAspireVersionMatchesBuildsCatalog() {
        const string packageId = "Hexalith.EventStore.Aspire";
        const string catalogSelectors = "Hexalith1BuildPackageProps,Hexalith2BuildPackageProps,Hexalith3BuildPackageProps";
        string root = TestRepository.RepositoryRoot();
        string appHostPath = Path.Combine(root, "src", "Hexalith.FrontComposer.AppHost", "Hexalith.FrontComposer.AppHost.csproj");
        StringComparison pathComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        using JsonDocument appHost = EvaluateItems(appHostPath, [
            "-getItem:PackageVersion,PackageReference",
            $"-getProperty:DirectoryPackagesPropsPath,ManagePackageVersionsCentrally,{catalogSelectors}",
        ]);
        JsonElement properties = appHost.RootElement.GetProperty("Properties");
        string resolvedWrapper = properties.GetProperty("DirectoryPackagesPropsPath").GetString().ShouldNotBeNull();
        resolvedWrapper.ShouldNotBeNullOrWhiteSpace("The SDK must resolve FrontComposer's central package wrapper.");
        string packageWrapper = Path.Combine(root, "Directory.Packages.props");
        string.Equals(Path.GetFullPath(resolvedWrapper, Path.GetDirectoryName(appHostPath)!), packageWrapper, pathComparison)
            .ShouldBeTrue($"The Release AppHost must resolve the owning package wrapper '{packageWrapper}', not '{resolvedWrapper}'.");
        string.Equals(properties.GetProperty("ManagePackageVersionsCentrally").GetString(), "true", StringComparison.OrdinalIgnoreCase)
            .ShouldBeTrue("The Release AppHost must enforce the selected central package version.");
        string catalogPath = catalogSelectors.Split(',')
            .Select(name => properties.GetProperty(name).GetString())
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(path => Path.GetFullPath(path!, root))
            .FirstOrDefault(File.Exists).ShouldNotBeNull("The repository or umbrella must supply the pinned Hexalith.Builds catalog.");

        using JsonDocument catalog = EvaluateItems(catalogPath, ["-getItem:PackageVersion"],
            ["HexalithEventStoreVersion", "HexalithCatalogEventStoreVersion"]);
        JsonElement baseline = SelectPackage(catalog, "PackageVersion", packageId);
        string expected = baseline.GetProperty("Version").GetString().ShouldNotBeNull();
        expected.ShouldNotBeNullOrWhiteSpace();

        JsonElement effective = SelectPackage(appHost, "PackageVersion", packageId);
        effective.GetProperty("Version").GetString().ShouldBe(expected,
            "The Release AppHost must use the Hexalith.Builds pin, not a local version preset or item override.");
        string expectedOrigin = baseline.GetProperty("DefiningProjectFullPath").GetString().ShouldNotBeNull();
        string definingProject = effective.GetProperty("DefiningProjectFullPath").GetString().ShouldNotBeNull();
        string.Equals(Path.GetFullPath(definingProject), Path.GetFullPath(expectedOrigin), pathComparison)
            .ShouldBeTrue($"The central item must originate in the pinned Builds catalog, not '{definingProject}'.");

        JsonElement reference = SelectPackage(appHost, "PackageReference", packageId);
        foreach (string metadataName in new[] { "Version", "VersionOverride" }) {
            if (reference.TryGetProperty(metadataName, out JsonElement value)) {
                string.IsNullOrEmpty(value.GetString()).ShouldBeTrue($"The Release AppHost must not set {metadataName} on {packageId}.");
            }
        }

        JsonDocument EvaluateItems(string path, IReadOnlyList<string> evaluationArguments, IReadOnlyList<string>? clearedEnvironment = null) {
            TestRepository.ProcessResult result = TestRepository.RunProcess(root, "dotnet", ["msbuild", path, "-nr:false", "-p:Configuration=Release", "-nologo", .. evaluationArguments],
                clearedEnvironment: clearedEnvironment);
            result.ExitCode.ShouldBe(0, $"MSBuild could not evaluate '{path}'. {result.Error}");
            return JsonDocument.Parse(result.Output);
        }

        static JsonElement SelectPackage(JsonDocument project, string itemName, string packageId) =>
            project.RootElement.GetProperty("Items").GetProperty(itemName).EnumerateArray()
                .Where(item => string.Equals(item.GetProperty("Identity").GetString(), packageId, StringComparison.OrdinalIgnoreCase))
                .ShouldHaveSingleItem($"Exactly one evaluated {itemName} for {packageId} is required.");
    }

    [Fact]
    public void CentralPackageManagement_EnablesTransitivePinningForImportedPackageVersions() {
        string root = TestRepository.RepositoryRoot();
        XDocument packages = XDocument.Load(Path.Combine(root, "Directory.Packages.props"));

        XElement? transitivePinning = packages
            .Descendants("CentralPackageTransitivePinningEnabled")
            .SingleOrDefault();

        transitivePinning.ShouldNotBeNull(
            "OpenIdConnect restores IdentityModel packages transitively; imported PackageVersion pins must apply to prevent split Microsoft.IdentityModel assemblies.");
        transitivePinning.Value.ShouldBe("true");
    }

    [Fact]
    public void ReleaseSolutionBuild_ExcludesExternalHexalithReferenceProjects() {
        string root = TestRepository.RepositoryRoot();
        XDocument solution = XDocument.Load(Path.Combine(root, "Hexalith.FrontComposer.slnx"));

        List<string> offenders = [];
        int scanned = 0;
        foreach (XElement project in solution.Descendants("Project")) {
            string? path = project.Attribute("Path")?.Value;
            if (path is null || !path.StartsWith("references/Hexalith.", StringComparison.Ordinal)) {
                continue;
            }

            scanned++;
            bool disablesRelease = project
                .Elements("Build")
                .Any(static build =>
                    string.Equals((string?)build.Attribute("Solution"), "Release|*", StringComparison.Ordinal)
                    && string.Equals((string?)build.Attribute("Project"), "false", StringComparison.Ordinal));
            if (!disablesRelease) {
                offenders.Add(path);
            }
        }

        scanned.ShouldBeGreaterThan(0, "the solution should continue to expose external Hexalith projects for Debug/source navigation");
        offenders.ShouldBeEmpty(
            "references/Hexalith.* projects are source-debug conveniences only. Release solution builds must consume "
            + "published NuGet packages instead. Missing Release|* Project=false on: " + string.Join("; ", offenders));
    }

    [Fact]
    public void PackageInventory_IsExplicitLockstepAndReviewable() {
        string root = TestRepository.RepositoryRoot();
        string inventory = File.ReadAllText(Path.Combine(root, "eng/release-package-inventory.json"));
        string packScript = File.ReadAllText(Path.Combine(root, "scripts/pack-release-packages.py"));
        string compatibilityPolicy = File.ReadAllText(Path.Combine(root, "eng/release_compatibility.py"));
        string directoryTargets = File.ReadAllText(Path.Combine(root, "Directory.Build.targets"));
        string testingProject = File.ReadAllText(Path.Combine(root, "src/Hexalith.FrontComposer.Testing/Hexalith.FrontComposer.Testing.csproj"));

        inventory.ShouldContain("Hexalith.FrontComposer.Cli");
        inventory.ShouldContain("Hexalith.FrontComposer.Contracts");
        inventory.ShouldContain("Hexalith.FrontComposer.Contracts.UI");
        inventory.ShouldContain("Hexalith.FrontComposer.Mcp");
        inventory.ShouldContain("Hexalith.FrontComposer.Schema");
        inventory.ShouldContain("Hexalith.FrontComposer.Shell");
        inventory.ShouldContain("Hexalith.FrontComposer.Testing");
        inventory.ShouldContain("Hexalith.FrontComposer.SourceTools");
        inventory.ShouldContain("\"packable\": false");
        inventory.ShouldContain("exception");
        packScript.ShouldContain("release_properties(version)");
        compatibilityPolicy.ShouldContain("\"-p:EnableFrontComposerPackageValidation=true\"");
        compatibilityPolicy.ShouldContain("f\"-p:PackageVersion={version}\"");
        compatibilityPolicy.ShouldContain("\"-p:ContinuousIntegrationBuild=true\"");
        compatibilityPolicy.ShouldContain("-p:FrontComposerPackageValidationBaselineVersion={PUBLISHED_BASELINE_VERSION}");
        compatibilityPolicy.ShouldContain("\"-p:FrontComposerPackageValidationSkipBaseline=false\"");
        File.Exists(Path.Combine(root, "eng/pack_release_packages.py")).ShouldBeFalse(
            "the retired build-plus-pack lifecycle entrypoint must not coexist with the live packer.");
        directoryTargets.ShouldContain("Condition=\"'$(IsPackable)' == 'true' AND '$(EnableFrontComposerPackageValidation)' == 'true'\"");
        directoryTargets.ShouldContain("<IncludeSymbols>true</IncludeSymbols>");
        directoryTargets.ShouldContain("<SymbolPackageFormat>snupkg</SymbolPackageFormat>");
        testingProject.ShouldNotContain("<Version>");

        string output = Path.Combine(Path.GetTempPath(), $"fc-release-inventory-{Guid.NewGuid():N}.json");
        try {
            TestRepository.ProcessResult result = TestRepository.RunPython(root, [
                "eng/release_evidence.py",
                "inventory",
                "--root", ".",
                "--expected", "eng/release-package-inventory.json",
                "--output", output,
            ]);

            result.ExitCode.ShouldBe(0, result.Error);
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(output));
            doc.RootElement.GetProperty("status").GetString().ShouldBe("valid");
        }
        finally {
            if (File.Exists(output)) {
                File.Delete(output);
            }
        }
    }

    [Fact]
    public void SourceToolsMutationConfigs_AreProjectScopedAndReleaseBuilt() {
        string root = TestRepository.RepositoryRoot();
        foreach (string configPath in new[] {
            "tests/Hexalith.FrontComposer.SourceTools.Tests/Mutation/stryker-happy-path.json",
            "tests/Hexalith.FrontComposer.SourceTools.Tests/Mutation/stryker-error-handling.json",
        }) {
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, configPath)));
            JsonElement strykerConfig = doc.RootElement.GetProperty("stryker-config");
            strykerConfig.TryGetProperty("solution", out _).ShouldBeFalse(
                $"{configPath} must stay project-scoped (no umbrella '.slnx' Stryker build).");
            strykerConfig.GetProperty("configuration").GetString().ShouldBe("Release");
            strykerConfig.GetProperty("project").GetString().ShouldBe(
                "src/Hexalith.FrontComposer.SourceTools/Hexalith.FrontComposer.SourceTools.csproj");
            JsonElement testProjects = strykerConfig.GetProperty("test-projects");
            testProjects.EnumerateArray().Select(element => element.GetString()).ShouldContain(
                "tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj");
        }
    }

    [Fact]
    public void ValidateStrykerReportsScript_RejectsReintroducedSolutionAndMissingConfiguration() {
        string root = TestRepository.RepositoryRoot();
        string workDir = Path.Combine(root, "artifacts", $"mutation-governance-{Guid.NewGuid():N}");
        Directory.CreateDirectory(workDir);
        try {
            string mutatedConfigPath = Path.Combine(workDir, "stryker-mutated.json");
            using (JsonDocument original = JsonDocument.Parse(
                File.ReadAllText(Path.Combine(root, "tests/Hexalith.FrontComposer.SourceTools.Tests/Mutation/stryker-happy-path.json")))) {
                Dictionary<string, object?> strykerConfig = original.RootElement
                    .GetProperty("stryker-config")
                    .EnumerateObject()
                    .Where(property => property.Name != "configuration")
                    .ToDictionary(property => property.Name, property => (object?)JsonSerializer.Deserialize<JsonElement>(property.Value.GetRawText()));
                strykerConfig["solution"] = "Hexalith.FrontComposer.slnx";
                File.WriteAllText(mutatedConfigPath, JsonSerializer.Serialize(new Dictionary<string, object?> {
                    ["stryker-config"] = strykerConfig,
                }));
            }

            string manifestPath = Path.Combine(workDir, "manifest.json");
            File.WriteAllText(manifestPath, JsonSerializer.Serialize(new Dictionary<string, object?> {
                ["schemaVersion"] = "1.0",
                ["ownerStory"] = "governance-fixture",
                ["approvedTargetRoots"] = ApprovedStrykerTargetRoots,
                ["segments"] = new[] {
                    new Dictionary<string, object?> {
                        ["name"] = "happy-path",
                        ["config"] = Path.GetRelativePath(root, mutatedConfigPath).Replace('\\', '/'),
                        ["threshold"] = 80,
                        ["artifactPrefix"] = "source-tools-happy-path",
                        ["minimumMutantCount"] = 1,
                    },
                },
                ["explicitExclusions"] = Array.Empty<object>(),
                ["triageActions"] = StrykerTriageActions,
                ["problemMutantTriage"] = Array.Empty<object>(),
            }));

            TestRepository.ProcessResult result = TestRepository.RunPwsh(root, [
                "-NoProfile",
                "-NonInteractive",
                "-File", "eng/validate-stryker-reports.ps1",
                "-ManifestPath", Path.GetRelativePath(root, manifestPath).Replace('\\', '/'),
                "-ReportRoot", Path.GetRelativePath(root, workDir).Replace('\\', '/') + "/reports",
                "-OutputPath", Path.GetRelativePath(root, workDir).Replace('\\', '/') + "/job-summary.md",
                "-AllowMissingReports",
            ]);

            result.ExitCode.ShouldNotBe(0);
            string combined = Regex.Replace(result.Output + result.Error, @"\s+", " ");
            combined.ShouldContain("is missing 'configuration'");
            combined.ShouldContain("must not set 'solution'");
        }
        finally {
            if (Directory.Exists(workDir)) {
                Directory.Delete(workDir, recursive: true);
            }
        }
    }

    [Fact]
    public void ValidateStrykerReportsScript_SkipsTargetDriftWhenAReportIsMissing() {
        string root = TestRepository.RepositoryRoot();
        string reportRoot = $"artifacts/mutation-governance-{Guid.NewGuid():N}";
        string reportRootFullPath = Path.Combine(root, reportRoot);
        Directory.CreateDirectory(Path.Combine(reportRootFullPath, "happy-path"));

        File.WriteAllText(
            Path.Combine(reportRootFullPath, "happy-path", "source-tools-happy-path.json"),
            """
            {
              "schemaVersion": "1.0",
              "thresholds": { "high": 80, "low": 80 },
              "files": {
                "src/Hexalith.FrontComposer.SourceTools/Parsing/GovernanceFixture.cs": {
                  "language": "cs",
                  "mutants": [
                    { "id": "1", "mutatorName": "EqualityMutator", "status": "Killed", "location": {} }
                  ]
                }
              }
            }
            """);

        try {
            TestRepository.ProcessResult result = TestRepository.RunPwsh(root, [
                "-NoProfile",
                "-NonInteractive",
                "-File", "eng/validate-stryker-reports.ps1",
                "-ReportRoot", reportRoot,
                "-OutputPath", $"{reportRoot}/job-summary.md",
            ]);

            result.ExitCode.ShouldNotBe(0);
            string combined = Regex.Replace(result.Output + result.Error, @"\s+", " ");
            combined.ShouldContain("Missing JSON mutation report for segment");
            combined.ShouldContain("'error-handling'");
            combined.ShouldNotContain("Target drift:");
        }
        finally {
            if (Directory.Exists(reportRootFullPath)) {
                Directory.Delete(reportRootFullPath, recursive: true);
            }
        }
    }
}
