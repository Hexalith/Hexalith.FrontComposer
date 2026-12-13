using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Extensions;
using Hexalith.FrontComposer.Shell.Infrastructure.EventStore;
using Hexalith.FrontComposer.Shell.Options;
using Hexalith.FrontComposer.Shell.Services.Auth;
using Hexalith.FrontComposer.Shell.Tests.Infrastructure.Telemetry;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Extensions;

public sealed class FrontComposerAuthenticationServiceExtensionsTests {
    [Fact]
    public async Task AddHexalithFrontComposerAuthentication_ReplacesDefaultAuthSeamsOnlyWhenConfigured() {
        ServiceCollection services = new();
        _ = services.AddHexalithFrontComposer();
        _ = services.AddHexalithFrontComposerAuthentication(options => {
            options.CustomBrokered.Enabled = true;
            options.TenantClaimTypes.Add("tenant_id");
            options.UserClaimTypes.Add("sub");
            options.TokenRelay.HostAccessTokenProvider = _ => ValueTask.FromResult<string?>("token");
        });

        await using ServiceProvider provider = services.BuildServiceProvider();

        provider.GetRequiredService<IUserContextAccessor>().ShouldBeOfType<ClaimsPrincipalUserContextAccessor>();
        provider.GetRequiredService<IAuthRedirector>().ShouldBeOfType<FrontComposerAuthRedirector>();
        provider.GetRequiredService<IOptions<FrontComposerAuthenticationOptions>>().Value.CustomBrokered.Enabled.ShouldBeTrue();
    }

    [Fact]
    public async Task AddHexalithFrontComposer_AloneLeavesNullSeamsInPlace() {
        // P20 — negative test: when AddHexalithFrontComposerAuthentication is NOT called,
        // IUserContextAccessor and IAuthRedirector resolve to the no-op defaults rather than
        // the auth bridge implementations.
        ServiceCollection services = new();
        _ = services.AddHexalithFrontComposer();

        await using ServiceProvider provider = services.BuildServiceProvider();

        provider.GetRequiredService<IUserContextAccessor>().ShouldNotBeOfType<ClaimsPrincipalUserContextAccessor>();
        provider.GetRequiredService<IAuthRedirector>().ShouldNotBeOfType<FrontComposerAuthRedirector>();
    }

    [Fact]
    public async Task AddHexalithFrontComposerAuthentication_WiresEventStoreAccessTokenProvider() {
        ServiceCollection services = new();
        _ = services.AddHexalithFrontComposer();
        _ = services.AddHexalithEventStore(options => options.BaseAddress = new Uri("https://eventstore.test"));
        _ = services.AddHexalithFrontComposerAuthentication(options => {
            options.CustomBrokered.Enabled = true;
            options.TenantClaimTypes.Add("tenant_id");
            options.UserClaimTypes.Add("sub");
            options.TokenRelay.HostAccessTokenProvider = _ => ValueTask.FromResult<string?>("token");
        });

        await using ServiceProvider provider = services.BuildServiceProvider();

        EventStoreOptions eventStore = provider.GetRequiredService<IOptions<EventStoreOptions>>().Value;
        eventStore.AccessTokenProvider.ShouldNotBeNull();
        // P34 — auth bridge forces RequireAccessToken=true.
        eventStore.RequireAccessToken.ShouldBeTrue();
        string? token = await eventStore.AccessTokenProvider!(TestContext.Current.CancellationToken);
        token.ShouldBe("token");
    }

    [Fact]
    public async Task AddHexalithFrontComposerAuthentication_AlwaysReplacesPreSetEventStoreTokenProvider() {
        // DN2/P32 — adopter-supplied AccessTokenProvider is replaced (not silently skipped) so
        // the GitHub broker check (HFC2014) and the token-relay diagnostics path remain reachable.
        ServiceCollection services = new();
        CapturingLoggerProvider logging = new();
        services.AddLogging(builder => builder.AddProvider(logging));
        _ = services.AddHexalithFrontComposer();
        _ = services.AddHexalithEventStore(options => {
            options.BaseAddress = new Uri("https://eventstore.test");
            options.AccessTokenProvider = _ => ValueTask.FromResult<string?>("stale-adopter-token");
        });
        _ = services.AddHexalithFrontComposerAuthentication(options => {
            options.CustomBrokered.Enabled = true;
            options.TenantClaimTypes.Add("tenant_id");
            options.UserClaimTypes.Add("sub");
            options.TokenRelay.HostAccessTokenProvider = _ => ValueTask.FromResult<string?>("bridge-token");
        });

        await using ServiceProvider provider = services.BuildServiceProvider();

        EventStoreOptions eventStore = provider.GetRequiredService<IOptions<EventStoreOptions>>().Value;
        string? token = await eventStore.AccessTokenProvider!(TestContext.Current.CancellationToken);
        token.ShouldBe("bridge-token");
        CapturedLogEntry entry = logging.Logger.Entries
            .Where(static candidate => candidate.EventId.Id == 5661)
            .ShouldHaveSingleItem();
        entry.Level.ShouldBe(LogLevel.Information);
        entry.EventId.Name.ShouldBe("AuthenticationBridgeTokenProviderReplaced");
        entry.Exception.ShouldBeNull();
        entry.Message.ShouldNotContain("stale-adopter-token");
    }

    [Fact]
    public void AddHexalithFrontComposerAuthentication_RunsConfigureCallbackOnceForRegistration() {
        // P1 — `configure` is invoked exactly once at registration. The OptionsBuilder Configure
        // pipeline copies the captured snapshot rather than re-running adopter side-effects.
        int configureCalls = 0;
        ServiceCollection services = new();
        _ = services.AddHexalithFrontComposer();
        _ = services.AddHexalithFrontComposerAuthentication(options => {
            configureCalls++;
            options.CustomBrokered.Enabled = true;
            options.TenantClaimTypes.Add("tenant_id");
            options.UserClaimTypes.Add("sub");
            options.TokenRelay.HostAccessTokenProvider = _ => ValueTask.FromResult<string?>("token");
        });

        configureCalls.ShouldBe(1);
    }

    [Fact]
    public async Task AddHexalithFrontComposerAuthentication_DisablesInboundClaimMappingForOidc() {
        // P35 — regression for HFC2012 MissingClaim on `sub`: ASP.NET Core's default inbound claim
        // mapping renames `sub` to ClaimTypes.NameIdentifier, so the `sub` user-claim alias the
        // UseXxx recipes configure resolves to nothing and IUserContextAccessor.UserId is null
        // (self-scoped "My tenants" view fails closed). The OIDC handler must preserve raw claim
        // names so the alias contract holds.
        ServiceCollection services = new();
        _ = services.AddHexalithFrontComposer();
        _ = services.AddHexalithFrontComposerAuthentication(options => {
            options.UseKeycloak(
                new Uri("https://keycloak.test/realms/test"),
                clientId: "client",
                clientSecret: "secret",
                tenantClaimType: "eventstore:current-tenant",
                userClaimType: "sub");
            options.TokenRelay.HostAccessTokenProvider = _ => ValueTask.FromResult<string?>("token");
        });

        await using ServiceProvider provider = services.BuildServiceProvider();

        // Apply the registered configure actions to a fresh options instance rather than resolving
        // the post-configured handler (which pulls in data protection / the backchannel HttpClient).
        // A fresh OpenIdConnectOptions starts with MapInboundClaims=true, so a false result proves the
        // bridge's configure action ran.
        OpenIdConnectOptions oidc = new();
        string scheme = provider.GetRequiredService<IOptions<FrontComposerAuthenticationOptions>>()
            .Value.OpenIdConnect.ChallengeScheme;
        foreach (IConfigureOptions<OpenIdConnectOptions> configure in provider.GetServices<IConfigureOptions<OpenIdConnectOptions>>()) {
            if (configure is IConfigureNamedOptions<OpenIdConnectOptions> named) {
                named.Configure(scheme, oidc);
            }
            else {
                configure.Configure(oidc);
            }
        }

        oidc.MapInboundClaims.ShouldBeFalse();
    }

    [Fact]
    public async Task AddHexalithFrontComposerTokenRelay_CapturesOidcTokenExpiry() {
        DateTimeOffset now = new(2026, 7, 5, 12, 0, 0, TimeSpan.Zero);
        FakeTimeProvider time = new(now);
        ServiceCollection services = new();
        services.AddSingleton<TimeProvider>(time);
        services.AddOptions<FrontComposerAuthenticationOptions>().Configure(options => {
            options.TenantClaimTypes.Add("eventstore:current-tenant");
            options.UserClaimTypes.Add("sub");
        });
        services.AddSingleton<IHostEnvironment>(new TestHostEnvironment());
        _ = services.AddHexalithFrontComposerTokenRelay();

        await using ServiceProvider provider = services.BuildServiceProvider();
        OpenIdConnectOptions oidc = BuildOpenIdConnectOptions(provider);
        TicketReceivedContext context = BuildTicketReceivedContext(provider, oidc, "user-1", "opaque-token", expiresIn: "60");

        await oidc.Events.OnTicketReceived(context);

        FrontComposerUserTokenStore store = provider.GetRequiredService<FrontComposerUserTokenStore>();
        store.TryGet(FrontComposerTokenSession.Resolve(context.Principal, provider.GetRequiredService<IOptions<FrontComposerAuthenticationOptions>>().Value)!, out string token).ShouldBeTrue();
        (token == "opaque-token").ShouldBeTrue("the OIDC relay should store the access token before expiry");
        time.Advance(TimeSpan.FromSeconds(61));
        store.TryGet(FrontComposerTokenSession.Resolve(context.Principal, provider.GetRequiredService<IOptions<FrontComposerAuthenticationOptions>>().Value)!, out _).ShouldBeFalse();
    }

    [Fact]
    public async Task OidcSignIns_GenerateDistinctLocalSessions_AndRejectMissingCredentialAuthority()
    {
        ServiceCollection services = new();
        services.AddSingleton<IHostEnvironment>(new TestHostEnvironment());
        services.AddOptions<FrontComposerAuthenticationOptions>().Configure(options =>
        {
            options.TenantClaimTypes.Add("eventstore:current-tenant");
            options.UserClaimTypes.Add("sub");
        });
        _ = services.AddHexalithFrontComposerTokenRelay();
        await using ServiceProvider provider = services.BuildServiceProvider();
        OpenIdConnectOptions oidc = BuildOpenIdConnectOptions(provider);
        FrontComposerAuthenticationOptions options = provider.GetRequiredService<IOptions<FrontComposerAuthenticationOptions>>().Value;
        FrontComposerUserTokenStore store = provider.GetRequiredService<FrontComposerUserTokenStore>();
        TicketReceivedContext a = BuildTicketReceivedContext(provider, oidc, "shared", "token-a", "60");
        TicketReceivedContext b = BuildTicketReceivedContext(provider, oidc, "shared", "token-b", "60");
        ((System.Security.Claims.ClaimsIdentity)a.Principal!.Identity!).AddClaim(new(FrontComposerTokenSession.ClaimType, "incoming-session"));
        ((System.Security.Claims.ClaimsIdentity)b.Principal!.Identity!).AddClaim(new(FrontComposerTokenSession.ClaimType, "incoming-session"));
        await oidc.Events.OnTicketReceived(a);
        await oidc.Events.OnTicketReceived(b);
        FrontComposerTokenSession sessionA = FrontComposerTokenSession.Resolve(a.Principal, options)!;
        FrontComposerTokenSession sessionB = FrontComposerTokenSession.Resolve(b.Principal, options)!;
        sessionA.SessionId.ShouldNotBe(sessionB.SessionId);
        sessionA.SessionId.ShouldNotBe("incoming-session");
        store.TryGet(sessionA, out string first).ShouldBeTrue();
        store.TryGet(sessionB, out string second).ShouldBeTrue();
        (first == "token-a" && second == "token-b").ShouldBeTrue();

        foreach ((string token, string expiry) in new[] { ("", "60"), ("missing-expiry", ""), ("expired", "0") })
        {
            TicketReceivedContext missing = BuildTicketReceivedContext(provider, oidc, "shared", token, expiry);
            await oidc.Events.OnTicketReceived(missing);
            store.TryGet(FrontComposerTokenSession.Resolve(missing.Principal, options)!, out _).ShouldBeFalse();
        }
        TicketReceivedContext denied = BuildTicketReceivedContext(provider, oidc, "shared", "denied", "60");
        ((System.Security.Claims.ClaimsIdentity)denied.Principal!.Identity!).AddClaim(new("eventstore:current-tenant", "ambiguous"));
        await oidc.Events.OnTicketReceived(denied);
        FrontComposerTokenSession.Resolve(denied.Principal, options).ShouldBeNull();
    }

    [Fact]
    public async Task TokenRelay_UsesConfiguredScheme_AndTenantAddedAtFinalTicketCallback()
    {
        const string scheme = "Custom.Oidc";
        ServiceCollection services = new();
        services.AddSingleton<IHostEnvironment>(new TestHostEnvironment());
        services.AddOptions<FrontComposerAuthenticationOptions>().Configure(options =>
        {
            options.OpenIdConnect.ChallengeScheme = scheme;
            options.TenantClaimTypes.Add("eventstore:current-tenant");
            options.UserClaimTypes.Add("sub");
        });
        services.Configure<OpenIdConnectOptions>(scheme, options => options.Events.OnTicketReceived = context =>
        {
            ((System.Security.Claims.ClaimsIdentity)context.Principal!.Identity!).AddClaim(new("eventstore:current-tenant", "late-tenant"));
            return Task.CompletedTask;
        });
        _ = services.AddHexalithFrontComposerTokenRelay();
        await using ServiceProvider provider = services.BuildServiceProvider();
        OpenIdConnectOptions oidc = new();
        foreach (IConfigureOptions<OpenIdConnectOptions> setup in provider.GetServices<IConfigureOptions<OpenIdConnectOptions>>())
        {
            if (setup is IConfigureNamedOptions<OpenIdConnectOptions> named)
            {
                named.Configure(scheme, oidc);
            }
        }
        TicketReceivedContext context = BuildTicketReceivedContext(provider, oidc, "shared", "late-token", "60");
        System.Security.Claims.ClaimsIdentity identity = (System.Security.Claims.ClaimsIdentity)context.Principal!.Identity!;
        identity.RemoveClaim(identity.FindFirst("eventstore:current-tenant")!);
        await oidc.Events.OnTicketReceived(context);
        FrontComposerTokenSession session = FrontComposerTokenSession.Resolve(context.Principal,
            provider.GetRequiredService<IOptions<FrontComposerAuthenticationOptions>>().Value)!;
        session.TenantId.ShouldBe("late-tenant");
        provider.GetRequiredService<FrontComposerUserTokenStore>().TryGet(session, out string token).ShouldBeTrue();
        (token == "late-token").ShouldBeTrue();
    }

    [Fact]
    public async Task ProtectedCookieRoundTrip_IsolatesSameSubjectSessions_AndRevokesOnlySignedOutSession()
    {
        ServiceCollection services = new();
        services.AddSingleton<IHostEnvironment>(new TestHostEnvironment());
        services.AddLogging();
        services.AddDataProtection().UseEphemeralDataProtectionProvider();
        _ = services.AddHexalithFrontComposerServerSecurity(options => options.UseKeycloak(
            new Uri("https://identity.test/realms/demo"), "client", "secret", "eventstore:current-tenant", "sub"));
        await using ServiceProvider provider = services.BuildServiceProvider();
        OpenIdConnectOptions oidc = BuildOpenIdConnectOptions(provider);
        IOptions<FrontComposerAuthenticationOptions> options = provider.GetRequiredService<IOptions<FrontComposerAuthenticationOptions>>();
        FrontComposerUserTokenStore store = provider.GetRequiredService<FrontComposerUserTokenStore>();
        List<string> cookies = [];
        foreach (string token in new[] { "first-token", "second-token" })
        {
            using IServiceScope signInScope = provider.CreateScope();
            TicketReceivedContext ticket = BuildTicketReceivedContext(signInScope.ServiceProvider, oidc, "shared", token, "60");
            await oidc.Events.OnTicketReceived(ticket);
            DefaultHttpContext signIn = new() { RequestServices = signInScope.ServiceProvider };
            signIn.Request.Scheme = "https";
            await signIn.SignInAsync(options.Value.OpenIdConnect.SignInScheme, ticket.Principal!, ticket.Properties);
            cookies.Add(signIn.Response.Headers.SetCookie.ToString().Split(';')[0]);
        }

        using IServiceScope firstScope = provider.CreateScope();
        using IServiceScope secondScope = provider.CreateScope();
        DefaultHttpContext first = new() { RequestServices = firstScope.ServiceProvider };
        first.Request.Headers.Cookie = cookies[0];
        AuthenticateResult firstTicket = await first.AuthenticateAsync(options.Value.OpenIdConnect.SignInScheme);
        firstTicket.Succeeded.ShouldBeTrue();
        first.User = firstTicket.Principal!;
        DefaultHttpContext second = new() { RequestServices = secondScope.ServiceProvider };
        second.Request.Headers.Cookie = cookies[1];
        AuthenticateResult secondTicket = await second.AuthenticateAsync(options.Value.OpenIdConnect.SignInScheme);
        secondTicket.Succeeded.ShouldBeTrue();
        second.User = secondTicket.Principal!;
        FrontComposerTokenSession firstSession = FrontComposerTokenSession.Resolve(first.User, options.Value)!;
        FrontComposerTokenSession secondSession = FrontComposerTokenSession.Resolve(second.User, options.Value)!;
        firstSession.SessionId.ShouldNotBe(secondSession.SessionId);
        FrontComposerAccessTokenProvider tokens = new(new HttpContextAccessor { HttpContext = first },
            new CircuitServicesAccessor(), store, options,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<FrontComposerAccessTokenProvider>.Instance);
        Func<CancellationToken, ValueTask<string?>> captured = (await tokens.CaptureCurrentUserAccessTokenProviderAsync(TestContext.Current.CancellationToken))!;
        ((await captured(TestContext.Current.CancellationToken)) == "first-token").ShouldBeTrue();
        RouteEndpoint logout = BuildEndpoint(provider, options.Value.Redirect.LogoutPath);
        await logout.RequestDelegate!(first);
        first.Response.Headers.SetCookie.ToString().ShouldContain("expires=");
        (await captured(TestContext.Current.CancellationToken)).ShouldBeNull();
        store.TryGet(firstSession, out _).ShouldBeFalse();
        store.TryGet(secondSession, out string retained).ShouldBeTrue();
        (retained == "second-token").ShouldBeTrue();
    }

    [Fact]
    public async Task SignOutEndpoint_RemovesStoredTokenForCurrentUser() {
        FrontComposerUserTokenStore store = new();
        const string token = "sign-out-token";
        FrontComposerTokenSession sibling = new("session-2", "user-1", "other");
        store.Set(sibling, "sibling-token", DateTimeOffset.UtcNow.AddMinutes(5));
        store.Set(new FrontComposerTokenSession("session-1", "user-1", "acme"), token, DateTimeOffset.UtcNow.AddMinutes(5));
        RecordingAuthenticationService auth = new();
        await using ServiceProvider provider = BuildEndpointProvider(store, auth, userClaimType: "email");
        RouteEndpoint endpoint = BuildEndpoint(provider, "/authentication/sign-out");
        DefaultHttpContext context = new() {
            RequestServices = provider,
            User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity([
                new System.Security.Claims.Claim("sub", "user-1"),
                new System.Security.Claims.Claim(FrontComposerTokenSession.ClaimType, "session-1"),
                new System.Security.Claims.Claim("tenant_id", "acme"),
            ], "Test")),
        };

        FrontComposerAccessTokenProvider tokenProvider = new(
            new HttpContextAccessor { HttpContext = context }, new CircuitServicesAccessor(), store,
            provider.GetRequiredService<IOptions<FrontComposerAuthenticationOptions>>(),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<FrontComposerAccessTokenProvider>.Instance);
        Func<CancellationToken, ValueTask<string?>> captured = (await tokenProvider.CaptureCurrentUserAccessTokenProviderAsync(TestContext.Current.CancellationToken))!;
        ((await captured(TestContext.Current.CancellationToken)) == token).ShouldBeTrue();

        context.User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(context.User.Claims, "Test"));
        System.Security.Claims.ClaimsIdentity changed = (System.Security.Claims.ClaimsIdentity)context.User.Identity!;
        changed.RemoveClaim(changed.FindFirst("tenant_id")!);
        changed.AddClaim(new("tenant_id", "changed-tenant"));
        await endpoint.RequestDelegate!(context);

        (await captured(TestContext.Current.CancellationToken)).ShouldBeNull();
        store.TryGet(sibling, out _).ShouldBeTrue();
        store.TryGet(new FrontComposerTokenSession("session-1", "user-1", "acme"), out _).ShouldBeFalse();
        auth.SignOutCount.ShouldBe(1);
    }

    [Fact]
    public async Task SignOutEndpoint_RemovesStoredTokenByStableSubject_WhenUserAliasDiffers() {
        FrontComposerUserTokenStore store = new();
        const string token = "subject-token";
        store.Set(new FrontComposerTokenSession("session-1", "subject-1", "acme"), token, DateTimeOffset.UtcNow.AddMinutes(5));
        RecordingAuthenticationService auth = new();
        await using ServiceProvider provider = BuildEndpointProvider(store, auth);
        RouteEndpoint endpoint = BuildEndpoint(provider, "/authentication/sign-out");
        DefaultHttpContext context = new() {
            RequestServices = provider,
            User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity([
                new System.Security.Claims.Claim("email", "alice@example.test"),
                new System.Security.Claims.Claim("sub", "subject-1"),
                new System.Security.Claims.Claim(FrontComposerTokenSession.ClaimType, "session-1"),
                new System.Security.Claims.Claim("tenant_id", "acme"),
            ], "Test")),
        };

        await endpoint.RequestDelegate!(context);

        store.TryGet(new FrontComposerTokenSession("session-1", "subject-1", "acme"), out _).ShouldBeFalse();
        auth.SignOutCount.ShouldBe(1);
    }

    [Fact]
    public async Task SignOutEndpoint_DoesNotThrowForAnonymousUser() {
        FrontComposerUserTokenStore store = new();
        RecordingAuthenticationService auth = new();
        await using ServiceProvider provider = BuildEndpointProvider(store, auth);
        RouteEndpoint endpoint = BuildEndpoint(provider, "/authentication/sign-out");
        DefaultHttpContext context = new() {
            RequestServices = provider,
            User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity()),
        };

        await endpoint.RequestDelegate!(context);

        auth.SignOutCount.ShouldBe(1);
    }

    private sealed class CapturingLoggerProvider : ILoggerProvider {
        public CapturingLogger<FrontComposerAuthenticationServiceExtensionsTests> Logger { get; } = new();

        public ILogger CreateLogger(string categoryName) => Logger;

        public void Dispose() {
        }
    }

    [Fact]
    public async Task SignOutEndpoint_KeepsStoredToken_WhenSignOutFails() {
        FrontComposerUserTokenStore store = new();
        const string token = "sign-out-token";
        FrontComposerTokenSession sibling = new("session-2", "user-1", "other");
        store.Set(sibling, "sibling-token", DateTimeOffset.UtcNow.AddMinutes(5));
        store.Set(new FrontComposerTokenSession("session-1", "user-1", "acme"), token, DateTimeOffset.UtcNow.AddMinutes(5));
        RecordingAuthenticationService auth = new() { ThrowOnSignOut = true };
        await using ServiceProvider provider = BuildEndpointProvider(store, auth);
        RouteEndpoint endpoint = BuildEndpoint(provider, "/authentication/sign-out");
        DefaultHttpContext context = new() {
            RequestServices = provider,
            User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity([
                new System.Security.Claims.Claim("sub", "user-1"),
                new System.Security.Claims.Claim(FrontComposerTokenSession.ClaimType, "session-1"),
                new System.Security.Claims.Claim("tenant_id", "acme"),
            ], "Test")),
        };

        _ = await Should.ThrowAsync<InvalidOperationException>(() => endpoint.RequestDelegate!(context));

        store.TryGet(new FrontComposerTokenSession("session-1", "user-1", "acme"), out string stored).ShouldBeTrue();
        (stored == token).ShouldBeTrue("token eviction should happen only after the sign-out operation succeeds");
        auth.SignOutCount.ShouldBe(1);
    }

    [Fact]
    public void AddHexalithFrontComposerAuthentication_RejectsInvalidOptionsEagerly() {
        // P22 — eager validation throws before any handler is registered, preventing partial
        // DI state from leaking when ValidateOnStart later fires.
        ServiceCollection services = new();
        _ = services.AddHexalithFrontComposer();

        FrontComposerAuthenticationException ex = Should.Throw<FrontComposerAuthenticationException>(() =>
            services.AddHexalithFrontComposerAuthentication(options => {
                // No provider configured → should fail eagerly with HFC2011.
                options.TenantClaimTypes.Add("tenant_id");
                options.UserClaimTypes.Add("sub");
            }));

        ex.DiagnosticId.ShouldBe(Hexalith.FrontComposer.Contracts.Diagnostics.FcDiagnosticIds.HFC2011_AuthenticationConfigurationInvalid);
    }

    [Fact]
    public void AddHexalithFrontComposerAuthentication_RejectsOidcWithoutCircuitSafeTokenSource() {
        ServiceCollection services = new();
        _ = services.AddHexalithFrontComposer();

        FrontComposerAuthenticationException ex = Should.Throw<FrontComposerAuthenticationException>(() =>
            services.AddHexalithFrontComposerAuthentication(options => options.UseKeycloak(
                new Uri("https://keycloak.test/realms/test"),
                clientId: "client",
                clientSecret: "secret",
                tenantClaimType: "eventstore:current-tenant",
                userClaimType: "sub")));

        ex.DiagnosticId.ShouldBe(Hexalith.FrontComposer.Contracts.Diagnostics.FcDiagnosticIds.HFC2011_AuthenticationConfigurationInvalid);
        ex.Message.ShouldContain(Hexalith.FrontComposer.Contracts.Diagnostics.FcDiagnosticIds.HFC2013_AuthenticationTokenRelayFailed);
    }

    private static OpenIdConnectOptions BuildOpenIdConnectOptions(IServiceProvider provider) {
        OpenIdConnectOptions oidc = new();
        foreach (IConfigureOptions<OpenIdConnectOptions> configure in provider.GetServices<IConfigureOptions<OpenIdConnectOptions>>()) {
            if (configure is IConfigureNamedOptions<OpenIdConnectOptions> named) {
                named.Configure(FrontComposerTokenRelayServiceExtensions.OidcChallengeScheme, oidc);
            }
            else {
                configure.Configure(oidc);
            }
        }

        return oidc;
    }

    private static TicketReceivedContext BuildTicketReceivedContext(
        IServiceProvider provider,
        OpenIdConnectOptions oidc,
        string userId,
        string accessToken,
        string expiresIn) {
        DefaultHttpContext context = new() { RequestServices = provider };
        AuthenticationScheme scheme = new(
            FrontComposerTokenRelayServiceExtensions.OidcChallengeScheme,
            FrontComposerTokenRelayServiceExtensions.OidcChallengeScheme,
            typeof(Microsoft.AspNetCore.Authentication.OpenIdConnect.OpenIdConnectHandler));
        System.Security.Claims.ClaimsPrincipal principal = new(new System.Security.Claims.ClaimsIdentity([
            new System.Security.Claims.Claim("sub", userId),
            new System.Security.Claims.Claim("eventstore:current-tenant", "acme"),
        ], "Test"));
        AuthenticationProperties properties = new();
        List<AuthenticationToken> tokens = [new() { Name = "access_token", Value = accessToken }];
        if (int.TryParse(expiresIn, out int seconds))
        {
            DateTimeOffset now = provider.GetRequiredService<TimeProvider>().GetUtcNow();
            tokens.Add(new() { Name = "expires_at", Value = now.AddSeconds(seconds).ToString("O", System.Globalization.CultureInfo.InvariantCulture) });
        }
        properties.StoreTokens(tokens);
        TicketReceivedContext validated = new(context, scheme, oidc,
            new AuthenticationTicket(principal, properties, scheme.Name));
        return validated;
    }

    [Fact]
    public async Task MapAuthenticationEndpointsChallengePopulatesBrokeredCsrfStateForSaml2AndOmitsForOidcAsync()
    {
        FrontComposerUserTokenStore store = new(TimeProvider.System);
        RecordingAuthenticationService samlAuth = new();
        await using ServiceProvider samlProvider = BuildSaml2EndpointProvider(store, samlAuth);
        RouteEndpoint samlEndpoint = BuildEndpoint(samlProvider, "/authentication/challenge");
        DefaultHttpContext samlContext = new() { RequestServices = samlProvider };
        samlContext.Request.QueryString = new QueryString("?returnUrl=%2Forders%2F7");

        await samlEndpoint.RequestDelegate!(samlContext);

        samlAuth.ChallengeCalls.Count.ShouldBe(1);
        samlAuth.ChallengeCalls[0].Scheme.ShouldBe("Hexalith.FrontComposer.Saml2");
        AuthenticationProperties samlProperties = samlAuth.ChallengeCalls[0].Properties.ShouldNotBeNull();
        samlProperties.RedirectUri.ShouldBe("/orders/7");
        samlProperties.Items.TryGetValue(FrontComposerAuthRedirector.BrokeredCsrfStateItemKey, out string? stateToken)
            .ShouldBeTrue();
        stateToken.ShouldNotBeNullOrWhiteSpace();
        stateToken.Length.ShouldBe(43);

        RecordingAuthenticationService oidcAuth = new();
        await using ServiceProvider oidcProvider = BuildEndpointProvider(store, oidcAuth);
        RouteEndpoint oidcEndpoint = BuildEndpoint(oidcProvider, "/authentication/challenge");
        DefaultHttpContext oidcContext = new() { RequestServices = oidcProvider };
        oidcContext.Request.QueryString = new QueryString("?returnUrl=%2Forders%2F7");

        await oidcEndpoint.RequestDelegate!(oidcContext);

        oidcAuth.ChallengeCalls.Count.ShouldBe(1);
        AuthenticationProperties oidcProperties = oidcAuth.ChallengeCalls[0].Properties.ShouldNotBeNull();
        oidcProperties.RedirectUri.ShouldBe("/orders/7");
        oidcProperties.Items.ContainsKey(FrontComposerAuthRedirector.BrokeredCsrfStateItemKey).ShouldBeFalse();
    }

    private static ServiceProvider BuildSaml2EndpointProvider(
        FrontComposerUserTokenStore store,
        RecordingAuthenticationService auth)
    {
        ServiceCollection services = new();
        services.AddSingleton(store);
        services.AddSingleton<IAuthenticationService>(auth);
        services.AddOptions<FrontComposerAuthenticationOptions>()
            .Configure(options =>
            {
                options.Saml2.Enabled = true;
                options.TokenRelay.HostAccessTokenProvider = _ => ValueTask.FromResult<string?>("token");
                options.TenantClaimTypes.Add("tenant_id");
                options.UserClaimTypes.Add("sub");
            });
        return services.BuildServiceProvider();
    }

    private static ServiceProvider BuildEndpointProvider(
        FrontComposerUserTokenStore store,
        RecordingAuthenticationService auth,
        string userClaimType = "sub") {
        ServiceCollection services = new();
        services.AddSingleton(store);
        services.AddSingleton<IAuthenticationService>(auth);
        services.AddOptions<FrontComposerAuthenticationOptions>()
            .Configure(options => {
                options.OpenIdConnect.Enabled = true;
                options.OpenIdConnect.Authority = new Uri("https://identity.test/realms/demo");
                options.OpenIdConnect.ClientId = "frontcomposer";
                options.OpenIdConnect.ClientSecret = "secret";
                options.TenantClaimTypes.Add("tenant_id");
                options.UserClaimTypes.Add(userClaimType);
            });
        return services.BuildServiceProvider();
    }

    private static RouteEndpoint BuildEndpoint(IServiceProvider provider, string path) {
        TestEndpointRouteBuilder endpoints = new(provider);
        _ = endpoints.MapHexalithFrontComposerAuthenticationEndpoints();
        return endpoints.DataSources
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .Single(endpoint => string.Equals(endpoint.RoutePattern.RawText, path, StringComparison.Ordinal));
    }

    private sealed class FakeTimeProvider(DateTimeOffset utcNow) : TimeProvider {
        private DateTimeOffset _utcNow = utcNow;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void Advance(TimeSpan delta) => _utcNow = _utcNow.Add(delta);
    }

    private sealed class TestHostEnvironment : IHostEnvironment {
        public string EnvironmentName { get; set; } = Environments.Production;
        public string ApplicationName { get; set; } = "FrontComposer.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } =
            new Microsoft.Extensions.FileProviders.NullFileProvider();
    }

    private sealed class RecordingAuthenticationService : IAuthenticationService {
        public List<(string? Scheme, AuthenticationProperties? Properties)> ChallengeCalls { get; } = [];
        public int SignOutCount { get; private set; }
        public bool ThrowOnSignOut { get; init; }

        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme)
            => Task.FromResult(AuthenticateResult.NoResult());

        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
        {
            ChallengeCalls.Add((scheme, properties));
            return Task.CompletedTask;
        }

        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
            => Task.CompletedTask;

        public Task SignInAsync(
            HttpContext context,
            string? scheme,
            System.Security.Claims.ClaimsPrincipal principal,
            AuthenticationProperties? properties)
            => Task.CompletedTask;

        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) {
            SignOutCount++;
            if (ThrowOnSignOut) {
                throw new InvalidOperationException("sign-out failed");
            }

            return Task.CompletedTask;
        }
    }

    private sealed class TestEndpointRouteBuilder(IServiceProvider serviceProvider) : IEndpointRouteBuilder {
        public IApplicationBuilder CreateApplicationBuilder() => new ApplicationBuilder(ServiceProvider);

        public ICollection<EndpointDataSource> DataSources { get; } = [];

        public IServiceProvider ServiceProvider { get; } = serviceProvider;
    }
}
