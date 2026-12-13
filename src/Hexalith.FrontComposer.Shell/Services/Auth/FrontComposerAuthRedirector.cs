using System.Buffers.Text;
using System.Security.Cryptography;

using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Diagnostics;
using Hexalith.FrontComposer.Shell.Options;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Hexalith.FrontComposer.Shell.Services.Auth;

/// <summary>
/// Issues ASP.NET Core authentication challenges for the configured FrontComposer provider,
/// sanitizing return URLs and attaching explicit anti-CSRF state for brokered providers.
/// </summary>
/// <param name="httpContextAccessor">Accessor for the current HTTP context.</param>
/// <param name="options">Configured FrontComposer authentication options.</param>
public sealed class FrontComposerAuthRedirector(
    IHttpContextAccessor httpContextAccessor,
    IOptions<FrontComposerAuthenticationOptions> options) : IAuthRedirector
{
    /// <summary>
    /// The <see cref="AuthenticationProperties.Items"/> key used to propagate an explicit
    /// cryptographically strong anti-CSRF state token to SAML2 and custom-brokered challenge handlers.
    /// </summary>
    public const string BrokeredCsrfStateItemKey = ".Hexalith.FrontComposer.BrokeredCsrfState";

    private const int CsrfStateEntropyBytes = 32;

    /// <inheritdoc />
    public async Task RedirectAsync(string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        HttpContext context = httpContextAccessor.HttpContext
            ?? throw new FrontComposerAuthenticationException(
                FcDiagnosticIds.HFC2011_AuthenticationConfigurationInvalid,
                $"{FcDiagnosticIds.HFC2011_AuthenticationConfigurationInvalid}: HTTP context is required for authentication challenge.");

        FrontComposerAuthenticationOptions authOptions = options.Value;
        AuthenticationProperties properties = CreateChallengeProperties(authOptions, returnUrl);
        await context.ChallengeAsync(authOptions.SelectedChallengeScheme(), properties).ConfigureAwait(false);
    }

    /// <summary>
    /// Creates <see cref="AuthenticationProperties"/> for an authentication challenge, sanitizing
    /// <paramref name="returnUrl"/> and attaching a fresh anti-CSRF state token when the selected
    /// provider is SAML2 or custom-brokered.
    /// </summary>
    /// <param name="options">The active FrontComposer authentication options.</param>
    /// <param name="returnUrl">The optional return URL to sanitize and preserve.</param>
    /// <returns>The populated <see cref="AuthenticationProperties"/> for the challenge.</returns>
    internal static AuthenticationProperties CreateChallengeProperties(
        FrontComposerAuthenticationOptions options,
        string? returnUrl)
    {
        ArgumentNullException.ThrowIfNull(options);

        string sanitizedReturnUrl = FrontComposerReturnUrl.Sanitize(returnUrl);
        AuthenticationProperties properties = new() { RedirectUri = sanitizedReturnUrl };

        if (RequiresExplicitBrokeredCsrfState(options))
        {
            properties.Items[BrokeredCsrfStateItemKey] = GenerateCsrfStateToken();
        }

        return properties;
    }

    private static bool RequiresExplicitBrokeredCsrfState(FrontComposerAuthenticationOptions options)
        => options.SelectedProviderKind is FrontComposerAuthenticationProviderKind.Saml2
            or FrontComposerAuthenticationProviderKind.CustomBrokered;

    private static string GenerateCsrfStateToken()
    {
        Span<byte> bytes = stackalloc byte[CsrfStateEntropyBytes];
        RandomNumberGenerator.Fill(bytes);
        return Base64Url.EncodeToString(bytes);
    }
}
