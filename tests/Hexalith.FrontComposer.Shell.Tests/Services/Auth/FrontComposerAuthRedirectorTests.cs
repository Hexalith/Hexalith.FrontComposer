using System.Buffers.Text;

using Hexalith.FrontComposer.Contracts.Diagnostics;
using Hexalith.FrontComposer.Shell.Options;
using Hexalith.FrontComposer.Shell.Services.Auth;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Services.Auth;

public sealed class FrontComposerAuthRedirectorTests {
    [Theory]
    [InlineData("/orders/1", "/orders/1")]
    [InlineData("~/orders/1", "/orders/1")]
    [InlineData("?tab=summary", "/?tab=summary")]
    [InlineData("/orders/1#details", "/orders/1#details")]
    [InlineData("/orders/\U0001F680", "/orders/\U0001F680")]
    [InlineData("", "/")]
    [InlineData(null, "/")]
    public void SanitizeReturnUrl_PreservesLocalReturnPaths(string? input, string expected)
        => FrontComposerReturnUrl.Sanitize(input).ShouldBe(expected);

    [Theory]
    [InlineData("https://evil.test/callback")]
    [InlineData("//evil.test/callback")]
    [InlineData("/\\evil")]
    [InlineData("/%5cevil")]
    [InlineData("/%250d%250aHeader:%20value")]
    [InlineData("/%2f%2fevil.test")]
    // P4 — additional unsafe shapes covered:
    [InlineData("javascript:alert(1)")]
    [InlineData("JaVaScRiPt:alert(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("file:///etc/passwd")]
    [InlineData("/@evil.com/path")]
    [InlineData("/../admin")]
    [InlineData("/redirect?next=https://evil.test/callback")]
    [InlineData("/orders/%zz")]
    public void SanitizeReturnUrl_DropsUnsafeReturnPaths(string input)
        => FrontComposerReturnUrl.Sanitize(input).ShouldBe("/");

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void SanitizeReturnUrl_IllFormedUtf16_DropsReturnPath(int malformedCase) {
        string returnPath = malformedCase switch {
            0 => "/orders/" + (char)0xD800,
            1 => "/orders/" + (char)0xDC00,
            2 => "/orders/" + (char)0xD800 + "x" + (char)0xDC00,
            _ => throw new ArgumentOutOfRangeException(nameof(malformedCase)),
        };

        FrontComposerReturnUrl.Sanitize(returnPath).ShouldBe("/");
    }

    /// <summary>P3/P4 — Unicode format characters. Codepoints passed as int and materialized
    /// inside the test body so the test source itself never embeds raw control characters.</summary>
    [Theory]
    [InlineData(0x00A0)] // NO-BREAK SPACE
    [InlineData(0x200B)] // ZERO WIDTH SPACE
    [InlineData(0x200C)] // ZERO WIDTH NON-JOINER
    [InlineData(0x200D)] // ZERO WIDTH JOINER
    [InlineData(0x200E)] // LEFT-TO-RIGHT MARK
    [InlineData(0x200F)] // RIGHT-TO-LEFT MARK
    [InlineData(0x2028)] // LINE SEPARATOR
    [InlineData(0x2029)] // PARAGRAPH SEPARATOR
    [InlineData(0x202E)] // RIGHT-TO-LEFT OVERRIDE
    [InlineData(0x2060)] // WORD JOINER
    [InlineData(0xFEFF)] // BOM
    public void SanitizeReturnUrl_RejectsForbiddenUnicodeFormatChars(int codepoint) {
        string input = "/foo" + (char)codepoint + "evil";

        FrontComposerReturnUrl.Sanitize(input).ShouldBe("/");
    }

    [Fact]
    public void SanitizeReturnUrl_DropsOversizeReturnPaths() {
        string oversize = "/" + new string('a', FrontComposerReturnUrl.MaxReturnUrlLength + 1);

        FrontComposerReturnUrl.Sanitize(oversize).ShouldBe("/");
    }

    [Fact]
    public void SanitizeReturnUrl_QueryOnlyAtLengthCap_DropsNormalizedOversizePath() {
        string queryOnly = "?" + new string('a', FrontComposerReturnUrl.MaxReturnUrlLength - 1);

        FrontComposerReturnUrl.Sanitize(queryOnly).ShouldBe("/");
    }

    [Fact]
    public void SanitizeReturnUrl_QueryOnlyNormalizesToLengthCap_PreservesReturnPath() {
        string queryOnly = "?" + new string('a', FrontComposerReturnUrl.MaxReturnUrlLength - 2);
        string expected = "/" + queryOnly;

        expected.Length.ShouldBe(FrontComposerReturnUrl.MaxReturnUrlLength);
        FrontComposerReturnUrl.Sanitize(queryOnly).ShouldBe(expected);
    }

    [Fact]
    public async Task RedirectAsync_ThrowsHFC2011_WhenHttpContextIsAbsent() {
        FrontComposerAuthRedirector sut = new(
            new HttpContextAccessor(),
            Microsoft.Extensions.Options.Options.Create(BuildOptions()));

        FrontComposerAuthenticationException ex = await Should.ThrowAsync<FrontComposerAuthenticationException>(
            () => sut.RedirectAsync("/safe", TestContext.Current.CancellationToken));

        ex.DiagnosticId.ShouldBe(FcDiagnosticIds.HFC2011_AuthenticationConfigurationInvalid);
    }

    [Fact]
    public async Task RedirectAsync_ObservesPreCallCancellation() {
        FrontComposerAuthRedirector sut = new(
            new HttpContextAccessor(),
            Microsoft.Extensions.Options.Options.Create(BuildOptions()));
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();

        _ = await Should.ThrowAsync<OperationCanceledException>(
            () => sut.RedirectAsync("/safe", cts.Token));
    }

    [Fact]
    public async Task RedirectAsync_InvokesChallengeWithSelectedScheme() {
        FrontComposerAuthenticationOptions options = BuildOptions();
        DefaultHttpContext context = BuildAuthenticatedContext(out FakeAuthenticationService authService);
        HttpContextAccessor http = new() { HttpContext = context };
        FrontComposerAuthRedirector sut = new(http, Microsoft.Extensions.Options.Options.Create(options));

        await sut.RedirectAsync("/safe", TestContext.Current.CancellationToken);

        authService.ChallengeCalls.Count.ShouldBe(1);
        authService.ChallengeCalls[0].Scheme.ShouldBe(options.SelectedChallengeScheme());
        authService.ChallengeCalls[0].RedirectUri.ShouldBe("/safe");
    }

    [Fact]
    public async Task RedirectAsync_DropsUnsafeReturnUrlBeforeChallenge() {
        FrontComposerAuthenticationOptions options = BuildOptions();
        DefaultHttpContext context = BuildAuthenticatedContext(out FakeAuthenticationService authService);
        HttpContextAccessor http = new() { HttpContext = context };
        FrontComposerAuthRedirector sut = new(http, Microsoft.Extensions.Options.Options.Create(options));

        await sut.RedirectAsync("https://evil.test/", TestContext.Current.CancellationToken);

        authService.ChallengeCalls[0].RedirectUri.ShouldBe("/");
    }

    [Fact]
    public async Task RedirectAsyncSaml2PopulatesHighEntropyBrokeredCsrfStateAsync()
    {
        FrontComposerAuthenticationOptions options = BuildSaml2Options();
        DefaultHttpContext context = BuildAuthenticatedContext(out FakeAuthenticationService authService);
        HttpContextAccessor http = new() { HttpContext = context };
        FrontComposerAuthRedirector sut = new(http, Microsoft.Extensions.Options.Options.Create(options));

        await sut.RedirectAsync("/orders/42", TestContext.Current.CancellationToken);

        authService.ChallengeCalls.Count.ShouldBe(1);
        authService.ChallengeCalls[0].Scheme.ShouldBe(options.Saml2.ChallengeScheme);
        authService.ChallengeCalls[0].RedirectUri.ShouldBe("/orders/42");
        AssertValidBrokeredCsrfStateToken(authService.ChallengeCalls[0].Properties);
    }

    [Fact]
    public async Task RedirectAsyncCustomBrokeredPopulatesHighEntropyBrokeredCsrfStateAsync()
    {
        FrontComposerAuthenticationOptions options = BuildOptions();
        DefaultHttpContext context = BuildAuthenticatedContext(out FakeAuthenticationService authService);
        HttpContextAccessor http = new() { HttpContext = context };
        FrontComposerAuthRedirector sut = new(http, Microsoft.Extensions.Options.Options.Create(options));

        await sut.RedirectAsync("/dashboard", TestContext.Current.CancellationToken);

        authService.ChallengeCalls.Count.ShouldBe(1);
        authService.ChallengeCalls[0].Scheme.ShouldBe(options.CustomBrokered.ChallengeScheme);
        authService.ChallengeCalls[0].RedirectUri.ShouldBe("/dashboard");
        AssertValidBrokeredCsrfStateToken(authService.ChallengeCalls[0].Properties);
    }

    [Theory]
    [InlineData(FrontComposerAuthenticationProviderKind.Saml2)]
    [InlineData(FrontComposerAuthenticationProviderKind.CustomBrokered)]
    public async Task RedirectAsyncBrokeredProvidersGenerateDistinctCsrfStateTokensAsync(
        FrontComposerAuthenticationProviderKind providerKind)
    {
        FrontComposerAuthenticationOptions options = providerKind == FrontComposerAuthenticationProviderKind.Saml2
            ? BuildSaml2Options()
            : BuildOptions();
        DefaultHttpContext context = BuildAuthenticatedContext(out FakeAuthenticationService authService);
        HttpContextAccessor http = new() { HttpContext = context };
        FrontComposerAuthRedirector sut = new(http, Microsoft.Extensions.Options.Options.Create(options));
        HashSet<string> tokens = new(StringComparer.Ordinal);

        const int invocationCount = 16;
        for (int i = 0; i < invocationCount; i++)
        {
            await sut.RedirectAsync($"/orders/{i}", TestContext.Current.CancellationToken);
        }

        authService.ChallengeCalls.Count.ShouldBe(invocationCount);
        foreach ((_, _, AuthenticationProperties? properties) in authService.ChallengeCalls)
        {
            string token = AssertValidBrokeredCsrfStateToken(properties);
            tokens.Add(token).ShouldBeTrue();
        }

        tokens.Count.ShouldBe(invocationCount);
    }

    [Fact]
    public async Task RedirectAsyncOidcOmitsBrokeredCsrfStateItemAsync()
    {
        FrontComposerAuthenticationOptions options = new();
        options.UseKeycloak(
            new Uri("https://keycloak.test/realms/demo"),
            clientId: "frontcomposer",
            clientSecret: "secret",
            tenantClaimType: "tenant_id",
            userClaimType: "sub");
        DefaultHttpContext context = BuildAuthenticatedContext(out FakeAuthenticationService authService);
        HttpContextAccessor http = new() { HttpContext = context };
        FrontComposerAuthRedirector sut = new(http, Microsoft.Extensions.Options.Options.Create(options));

        await sut.RedirectAsync("/orders/1", TestContext.Current.CancellationToken);

        authService.ChallengeCalls.Count.ShouldBe(1);
        authService.ChallengeCalls[0].Scheme.ShouldBe(options.OpenIdConnect.ChallengeScheme);
        authService.ChallengeCalls[0].RedirectUri.ShouldBe("/orders/1");
        AuthenticationProperties properties = authService.ChallengeCalls[0].Properties.ShouldNotBeNull();
        properties.Items.ContainsKey(FrontComposerAuthRedirector.BrokeredCsrfStateItemKey).ShouldBeFalse();
        properties.Items.Count.ShouldBe(1);
    }

    [Fact]
    public async Task RedirectAsyncGitHubOAuthOmitsBrokeredCsrfStateItemAsync()
    {
        FrontComposerAuthenticationOptions options = new();
        options.UseGitHubOAuth(
            clientId: "github-client",
            clientSecret: "github-secret",
            tenantClaimType: "tenant_id");
        DefaultHttpContext context = BuildAuthenticatedContext(out FakeAuthenticationService authService);
        HttpContextAccessor http = new() { HttpContext = context };
        FrontComposerAuthRedirector sut = new(http, Microsoft.Extensions.Options.Options.Create(options));

        await sut.RedirectAsync("/orders/1", TestContext.Current.CancellationToken);

        authService.ChallengeCalls.Count.ShouldBe(1);
        authService.ChallengeCalls[0].Scheme.ShouldBe(options.GitHubOAuth.ChallengeScheme);
        authService.ChallengeCalls[0].RedirectUri.ShouldBe("/orders/1");
        AuthenticationProperties properties = authService.ChallengeCalls[0].Properties.ShouldNotBeNull();
        properties.Items.ContainsKey(FrontComposerAuthRedirector.BrokeredCsrfStateItemKey).ShouldBeFalse();
        properties.Items.Count.ShouldBe(1);
    }

    [Fact]
    public async Task RedirectAsyncNoProviderOmitsBrokeredCsrfStateItemAsync()
    {
        FrontComposerAuthenticationOptions options = new();
        DefaultHttpContext context = BuildAuthenticatedContext(out FakeAuthenticationService authService);
        HttpContextAccessor http = new() { HttpContext = context };
        FrontComposerAuthRedirector sut = new(http, Microsoft.Extensions.Options.Options.Create(options));

        await sut.RedirectAsync("/safe", TestContext.Current.CancellationToken);

        authService.ChallengeCalls.Count.ShouldBe(1);
        authService.ChallengeCalls[0].Scheme.ShouldBe(options.Redirect.DefaultChallengeScheme);
        authService.ChallengeCalls[0].RedirectUri.ShouldBe("/safe");
        AuthenticationProperties properties = authService.ChallengeCalls[0].Properties.ShouldNotBeNull();
        properties.Items.ContainsKey(FrontComposerAuthRedirector.BrokeredCsrfStateItemKey).ShouldBeFalse();
        properties.Items.Count.ShouldBe(1);
    }

    [Theory]
    [InlineData(FrontComposerAuthenticationProviderKind.Saml2)]
    [InlineData(FrontComposerAuthenticationProviderKind.CustomBrokered)]
    public async Task RedirectAsyncBrokeredProviderSanitizesUnsafeReturnUrlAlongsideCsrfStateAsync(
        FrontComposerAuthenticationProviderKind providerKind)
    {
        FrontComposerAuthenticationOptions options = providerKind == FrontComposerAuthenticationProviderKind.Saml2
            ? BuildSaml2Options()
            : BuildOptions();
        DefaultHttpContext context = BuildAuthenticatedContext(out FakeAuthenticationService authService);
        HttpContextAccessor http = new() { HttpContext = context };
        FrontComposerAuthRedirector sut = new(http, Microsoft.Extensions.Options.Options.Create(options));

        await sut.RedirectAsync("https://evil.test/steal", TestContext.Current.CancellationToken);

        authService.ChallengeCalls.Count.ShouldBe(1);
        authService.ChallengeCalls[0].RedirectUri.ShouldBe("/");
        AssertValidBrokeredCsrfStateToken(authService.ChallengeCalls[0].Properties);
    }

    private static string AssertValidBrokeredCsrfStateToken(AuthenticationProperties? properties)
    {
        AuthenticationProperties nonNullProperties = properties.ShouldNotBeNull();
        nonNullProperties.Items.TryGetValue(FrontComposerAuthRedirector.BrokeredCsrfStateItemKey, out string? token)
            .ShouldBeTrue();
        string nonNullToken = token.ShouldNotBeNull();
        nonNullToken.ShouldNotBeNullOrWhiteSpace();
        nonNullToken.Length.ShouldBe(43);
        nonNullToken.ShouldNotContain("+");
        nonNullToken.ShouldNotContain("/");
        nonNullToken.ShouldNotContain("=");

        byte[] decoded = Base64Url.DecodeFromChars(nonNullToken);
        decoded.Length.ShouldBe(32);
        return nonNullToken;
    }

    private static FrontComposerAuthenticationOptions BuildSaml2Options()
    {
        FrontComposerAuthenticationOptions options = new();
        options.Saml2.Enabled = true;
        options.TokenRelay.HostAccessTokenProvider = _ => ValueTask.FromResult<string?>("token");
        options.TenantClaimTypes.Add("tenant_id");
        options.UserClaimTypes.Add("sub");
        return options;
    }

    private static FrontComposerAuthenticationOptions BuildOptions() {
        FrontComposerAuthenticationOptions options = new();
        options.CustomBrokered.Enabled = true;
        options.TokenRelay.HostAccessTokenProvider = _ => ValueTask.FromResult<string?>("token");
        options.TenantClaimTypes.Add("tenant_id");
        options.UserClaimTypes.Add("sub");
        return options;
    }

    private static DefaultHttpContext BuildAuthenticatedContext(out FakeAuthenticationService authService) {
        DefaultHttpContext context = new();
        ServiceCollection services = new();
        authService = new FakeAuthenticationService();
        services.AddSingleton<IAuthenticationService>(authService);
        context.RequestServices = services.BuildServiceProvider();
        return context;
    }

    private sealed class FakeAuthenticationService : IAuthenticationService {
        public List<(string? Scheme, string? RedirectUri, AuthenticationProperties? Properties)> ChallengeCalls { get; } = [];

        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme)
            => Task.FromResult(AuthenticateResult.NoResult());

        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) {
            ChallengeCalls.Add((scheme, properties?.RedirectUri, properties));
            return Task.CompletedTask;
        }

        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
        public Task SignInAsync(HttpContext context, string? scheme, System.Security.Claims.ClaimsPrincipal principal, AuthenticationProperties? properties) => Task.CompletedTask;
        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
    }
}
