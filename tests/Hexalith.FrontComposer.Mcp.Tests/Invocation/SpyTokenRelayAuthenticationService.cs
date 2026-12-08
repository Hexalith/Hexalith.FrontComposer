using System.Security.Claims;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Token-relay and authentication-service spy covering <see cref="IAuthenticationService"/>
/// (the ASP.NET Core seam backing <c>HttpContext.GetTokenAsync</c>, challenge, and sign-in/out flows).
/// </summary>
internal sealed class SpyTokenRelayAuthenticationService : IAuthenticationService
{
    private int _authenticateCount;
    private int _challengeCount;
    private int _forbidCount;
    private int _signInCount;
    private int _signOutCount;

    /// <summary>Gets the number of <see cref="AuthenticateAsync"/> (token-relay/ticket) calls observed.</summary>
    internal int AuthenticateCount => Volatile.Read(ref _authenticateCount);

    /// <summary>Gets the number of <see cref="ChallengeAsync"/> calls observed.</summary>
    internal int ChallengeCount => Volatile.Read(ref _challengeCount);

    /// <summary>Gets the number of <see cref="ForbidAsync"/> calls observed.</summary>
    internal int ForbidCount => Volatile.Read(ref _forbidCount);

    /// <summary>Gets the number of <see cref="SignInAsync"/> calls observed.</summary>
    internal int SignInCount => Volatile.Read(ref _signInCount);

    /// <summary>Gets the number of <see cref="SignOutAsync"/> calls observed.</summary>
    internal int SignOutCount => Volatile.Read(ref _signOutCount);

    /// <summary>Gets the total number of authentication and token-relay calls observed.</summary>
    internal int TotalCallCount => AuthenticateCount + ChallengeCount + ForbidCount + SignInCount + SignOutCount;

    /// <summary>Resets all authentication and token-relay counters.</summary>
    internal void Reset()
    {
        Interlocked.Exchange(ref _authenticateCount, 0);
        Interlocked.Exchange(ref _challengeCount, 0);
        Interlocked.Exchange(ref _forbidCount, 0);
        Interlocked.Exchange(ref _signInCount, 0);
        Interlocked.Exchange(ref _signOutCount, 0);
    }

    /// <inheritdoc />
    public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme)
    {
        _ = Interlocked.Increment(ref _authenticateCount);
        return Task.FromResult(AuthenticateResult.NoResult());
    }

    /// <inheritdoc />
    public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
    {
        _ = Interlocked.Increment(ref _challengeCount);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
    {
        _ = Interlocked.Increment(ref _forbidCount);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties)
    {
        _ = Interlocked.Increment(ref _signInCount);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
    {
        _ = Interlocked.Increment(ref _signOutCount);
        return Task.CompletedTask;
    }
}
