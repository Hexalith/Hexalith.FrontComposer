using System.Text.RegularExpressions;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Architecture;

[Trait("Category", "Governance")]
public sealed class AuthBoundaryTests {
    private static readonly IReadOnlyDictionary<string, string[]> AllowedOrganizationManifestLines
        = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase) {
            [Normalize("tests/Hexalith.FrontComposer.Shell.Tests/Architecture/ShellTypeOrganizationGovernanceTests.cs")] = [
                "Options/FrontComposerGitHubOAuthOptions.cs|Hexalith.FrontComposer.Shell.Options.FrontComposerGitHubOAuthOptions|class|public|public sealed",
                "Options/FrontComposerOpenIdConnectOptions.cs|Hexalith.FrontComposer.Shell.Options.FrontComposerOpenIdConnectOptions|class|public|public sealed",
                "Options/FrontComposerSaml2Options.cs|Hexalith.FrontComposer.Shell.Options.FrontComposerSaml2Options|class|public|public sealed",
            ],
        };

    // Exempt only the literal each approved file needs for token-name options or outbound relay.
    private static readonly Dictionary<string, string> TokenLiteralExemptions
        = new(StringComparer.Ordinal)
        {
            [Normalize("src/Hexalith.FrontComposer.Shell/Services/Auth/FrontComposerAccessTokenProvider.cs")] = "access_token",
            // The validator names the default option in a configuration diagnostic.
            [Normalize("src/Hexalith.FrontComposer.Shell/Services/Auth/FrontComposerAuthenticationOptionsValidator.cs")] = "access_token",
            // The relay sets the header on an outbound request. The storage checks still apply.
            [Normalize("src/Hexalith.FrontComposer.Shell/Services/Auth/FrontComposerGatewayAuthorizationHandler.cs")] = "Headers.Authorization",
        };

    [Fact]
    public void ProviderSpecificAuthenticationTypes_DoNotLeakOutsideShellAuthArea() {
        string root = FindRepositoryRoot();
        string[] bannedFragments = [
            "OpenIdConnect",
            "OAuthOptions",
            "OAuthCreatingTicketContext",
            "Saml",
            "GitHubOAuth",
        ];
        string[] allowedPathFragments = [
            Normalize("src/Hexalith.FrontComposer.Shell/Extensions/FrontComposerAuthenticationServiceExtensions.cs"),
            // Relocated framework-owned token-relay infrastructure (architecture.md §4): the Shell
            // already references Microsoft.AspNetCore.Authentication.OpenIdConnect to host the
            // circuit-safe bearer relay, so this is a legitimate Shell auth-area file.
            Normalize("src/Hexalith.FrontComposer.Shell/Extensions/FrontComposerTokenRelayServiceExtensions.cs"),
            Normalize("src/Hexalith.FrontComposer.Shell/Options/FrontComposerAuthenticationOptions.cs"),
            Normalize("src/Hexalith.FrontComposer.Shell/Options/FrontComposerAuthenticationProviderKind.cs"),
            Normalize("src/Hexalith.FrontComposer.Shell/Options/FrontComposerGitHubOAuthOptions.cs"),
            Normalize("src/Hexalith.FrontComposer.Shell/Options/FrontComposerOpenIdConnectOptions.cs"),
            Normalize("src/Hexalith.FrontComposer.Shell/Options/FrontComposerSaml2Options.cs"),
            Normalize("src/Hexalith.FrontComposer.Shell/Options/FrontComposerTokenRelayOptions.cs"),
            // AppHost owns local orchestration and may call provider-specific Aspire security helpers.
            Normalize("src/Hexalith.FrontComposer.AppHost/Program.cs"),
            Normalize("src/Hexalith.FrontComposer.Shell/Services/Auth/"),
            Normalize("tests/Hexalith.FrontComposer.Shell.Tests/Services/Auth/"),
            Normalize("tests/Hexalith.FrontComposer.Shell.Tests/Extensions/FrontComposerAuthenticationServiceExtensionsTests.cs"),
            Normalize("tests/Hexalith.FrontComposer.Shell.Tests/Architecture/AuthBoundaryTests.cs"),
            Normalize("tests/Hexalith.FrontComposer.Shell.Tests/Governance/ProductBuildContractTests.cs"),
            Normalize("tests/Hexalith.FrontComposer.Shell.Tests/Integration/FrontComposerUiAppHostTests.cs"),
            Normalize("_bmad-output/implementation-artifacts/7-1-oidc-saml-authentication-integration.md"),
        ];

        List<string> violations = [];
        foreach (string file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)) {
            string relative = Normalize(Path.GetRelativePath(root, file));
            // P18 — case-insensitive path comparison (Windows-developed, may run on Linux CI).
            if (relative.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                || relative.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                || relative.StartsWith($"references{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                || IsAllowedPath(relative, allowedPathFragments)) {
                continue;
            }

            // P18 — strip line and block comments before scanning so a doc-comment that legitimately
            // mentions "OpenIdConnect" does not trigger a boundary violation.
            string text = StripComments(File.ReadAllText(file));
            text = RemoveAllowedSourceLiterals(relative, text);
            // Configuration KEY segments (e.g. "Authentication:OpenIdConnect:ClientId" or the
            // double-underscore env-var form "Authentication__OpenIdConnect__Authority") name a
            // configuration section, not a provider-specific auth TYPE. Hosts MUST reference these
            // keys to wire OIDC settings, so they are not a type leak. Neutralize them before the
            // scan; a real AddOpenIdConnect(...) / OpenIdConnectOptions usage is still caught.
            text = text
                .Replace("Authentication:OpenIdConnect", "Authentication:_OidcConfigKey_", StringComparison.Ordinal)
                .Replace("Authentication__OpenIdConnect", "Authentication__OidcConfigKey_", StringComparison.Ordinal);
            foreach (string fragment in bannedFragments) {
                if (text.Contains(fragment, StringComparison.Ordinal)) {
                    violations.Add(relative + " contains " + fragment);
                }
            }
        }

        violations.ShouldBeEmpty();
    }

    [Fact]
    public void AllowedAuthenticationPath_ExactFileEntry_DoesNotMatchLongerFilename()
    {
        string exactFile = Normalize(
            "src/Hexalith.FrontComposer.Shell/Options/FrontComposerOpenIdConnectOptions.cs");
        string directory = Normalize("src/Hexalith.FrontComposer.Shell/Services/Auth/");

        IsAllowedPath(exactFile, [exactFile]).ShouldBeTrue();
        IsAllowedPath($"{exactFile}.Backup.cs", [exactFile]).ShouldBeFalse();
        IsAllowedPath($"{directory}NestedHandler.cs", [directory]).ShouldBeTrue();
    }

    [Fact]
    public void OrganizationManifest_ExactAllowedLine_DoesNotHideRuntimeTypeUsage()
    {
        string path = Normalize(
            "tests/Hexalith.FrontComposer.Shell.Tests/Architecture/ShellTypeOrganizationGovernanceTests.cs");
        string allowedLine = AllowedOrganizationManifestLines[path][1];
        string source = $"{allowedLine}\nOpenIdConnectOptions leaked = new();";

        string filtered = RemoveAllowedSourceLiterals(path, source);

        filtered.ShouldNotContain(allowedLine);
        filtered.ShouldContain("OpenIdConnectOptions leaked = new();");
    }

    [Fact]
    public void OrganizationManifest_AllowedLines_MatchLiveManifestAndCannotHideBannedFragments()
    {
        string path = Normalize(
            "tests/Hexalith.FrontComposer.Shell.Tests/Architecture/ShellTypeOrganizationGovernanceTests.cs");
        string[] allowedLines = AllowedOrganizationManifestLines[path];
        string[] bannedFragments =
        [
            "OpenIdConnect",
            "OAuthOptions",
            "OAuthCreatingTicketContext",
            "Saml",
            "GitHubOAuth",
        ];

        // Seal the dictionary key set and the exact three lines — length + live substring
        // alone stay green when a second path key or a decoy pipe-bearing line is added.
        AllowedOrganizationManifestLines.Count.ShouldBe(1);
        AllowedOrganizationManifestLines.Keys.ShouldBe([path]);
        allowedLines.ShouldBe(
        [
            "Options/FrontComposerGitHubOAuthOptions.cs|Hexalith.FrontComposer.Shell.Options.FrontComposerGitHubOAuthOptions|class|public|public sealed",
            "Options/FrontComposerOpenIdConnectOptions.cs|Hexalith.FrontComposer.Shell.Options.FrontComposerOpenIdConnectOptions|class|public|public sealed",
            "Options/FrontComposerSaml2Options.cs|Hexalith.FrontComposer.Shell.Options.FrontComposerSaml2Options|class|public|public sealed",
        ]);
        foreach (string allowedLine in allowedLines)
        {
            allowedLine.ShouldContain("|");
            foreach (string fragment in bannedFragments)
            {
                // A short allow entry that is a proper substring of a banned fragment (or
                // equal to one) would strip real type usage during the AuthBoundary scan.
                string.Equals(allowedLine, fragment, StringComparison.Ordinal).ShouldBeFalse();
                fragment.Contains(allowedLine, StringComparison.Ordinal).ShouldBeFalse(
                    customMessage: $"allow-list entry '{allowedLine}' must not be a substring of banned fragment '{fragment}'");
            }
        }

        string root = FindRepositoryRoot();
        string liveSource = File.ReadAllText(Path.Combine(root, path));
        foreach (string allowedLine in allowedLines)
        {
            liveSource.ShouldContain(allowedLine);
        }

        // Short banned substring in the allow-list must still leave a synthetic leak visible.
        string shortAllow = "OpenIdConnect";
        string leaked = $"{shortAllow}\nOpenIdConnectOptions leaked = new();";
        string afterShortStrip = leaked.Replace(shortAllow, string.Empty, StringComparison.Ordinal);
        afterShortStrip.ShouldContain("Options leaked = new();");
        // Prove today's allow-list does not behave like that short strip: after removing the
        // three full manifest lines, a real OpenIdConnectOptions usage remains intact.
        string filteredLive = RemoveAllowedSourceLiterals(path, $"{allowedLines[1]}\nOpenIdConnectOptions leaked = new();");
        filteredLive.ShouldContain("OpenIdConnectOptions leaked = new();");
    }

    [Fact]
    public void AuthBridge_DoesNotWriteTokensToFrameworkStorage() {
        string root = FindRepositoryRoot();
        string[] authFiles = Directory.EnumerateFiles(
                Path.Combine(root, "src", "Hexalith.FrontComposer.Shell"),
                "*.cs",
                SearchOption.AllDirectories)
            .Where(file => Normalize(Path.GetRelativePath(root, file)).Contains(
                Normalize("Services/Auth/"),
                StringComparison.OrdinalIgnoreCase))
            .ToArray();

        List<string> violations = [];
        foreach (string file in authFiles) {
            string text = File.ReadAllText(file);
            string relative = Path.GetRelativePath(root, file);
            if (text.Contains("IStorageService", StringComparison.Ordinal)
                || text.Contains("localStorage", StringComparison.Ordinal)
                || text.Contains(".SetAsync(", StringComparison.Ordinal)) {
                violations.Add(relative + " writes or references framework storage");
            }

            foreach (string tokenName in new[] { "access_token", "refresh_token", "id_token", "Headers.Authorization", "\"Authorization\"" }) {
                if (!text.Contains(tokenName, StringComparison.Ordinal)) {
                    continue;
                }

                if (!IsTokenLiteralExempt(relative, tokenName)) {
                    violations.Add(relative + " contains token-sensitive literal " + tokenName);
                }
            }
        }

        violations.ShouldBeEmpty();
    }

    /// <summary>Verifies that an approved literal exemption belongs to one repository-relative file.</summary>
    [Fact]
    public void TokenLiteralExemptionsRequireExactPathAndLiteral()
    {
        const string handlerName = "FrontComposerGatewayAuthorizationHandler.cs";
        const string header = "Headers.Authorization";
        string authDirectory = Normalize("src/Hexalith.FrontComposer.Shell/Services/Auth");

        IsTokenLiteralExempt(Path.Combine(authDirectory, handlerName), header).ShouldBeTrue();
        IsTokenLiteralExempt(Path.Combine(authDirectory, handlerName), "refresh_token").ShouldBeFalse();
        IsTokenLiteralExempt(Path.Combine(authDirectory, "Other" + handlerName), header).ShouldBeFalse();
        IsTokenLiteralExempt(Path.Combine(authDirectory, "Other", handlerName), header).ShouldBeFalse();
        IsTokenLiteralExempt(Path.Combine(authDirectory, handlerName.ToLowerInvariant()), header).ShouldBeFalse();
    }

    private static bool IsTokenLiteralExempt(string relativePath, string literal)
        => TokenLiteralExemptions.TryGetValue(relativePath, out string? allowedLiteral)
            && string.Equals(allowedLiteral, literal, StringComparison.Ordinal);

    private static string StripComments(string source) {
        // Block comments first (greedy reluctant), then line comments.
        string noBlocks = Regex.Replace(source, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
        return Regex.Replace(noBlocks, @"//.*?$", string.Empty, RegexOptions.Multiline);
    }

    private static bool IsAllowedPath(string relativePath, IReadOnlyList<string> allowedPaths)
        => allowedPaths.Any(allowedPath => allowedPath.EndsWith(Path.DirectorySeparatorChar)
            ? relativePath.StartsWith(allowedPath, StringComparison.OrdinalIgnoreCase)
            : string.Equals(relativePath, allowedPath, StringComparison.OrdinalIgnoreCase));

    private static string RemoveAllowedSourceLiterals(string relativePath, string source)
    {
        if (!AllowedOrganizationManifestLines.TryGetValue(relativePath, out string[]? allowedLines))
        {
            return source;
        }

        foreach (string allowedLine in allowedLines)
        {
            source = source.Replace(allowedLine, string.Empty, StringComparison.Ordinal);
        }

        return source;
    }

    private static string FindRepositoryRoot() {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Hexalith.FrontComposer.slnx"))) {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    private static string Normalize(string path)
        => path.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);
}
