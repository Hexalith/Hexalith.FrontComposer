using System.Security.Claims;

using Hexalith.FrontComposer.Contracts.Schema;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Configurable <see cref="IFrontComposerMcpAgentContextAccessor"/> for multi-seam spy tests,
/// supporting valid contexts, cross-tenant swaps, unauthenticated/blank contexts, thrown failures,
/// and client schema fingerprint hints.
/// </summary>
internal sealed class SpyAgentContextAccessor : IFrontComposerMcpAgentContextAccessor
{
    private Func<FrontComposerMcpAgentContext> _contextFactory = () => CreateAuthenticatedContext("tenant-a", "agent-a");

    /// <inheritdoc />
    public IServiceProvider? RequestServices { get; set; }

    /// <inheritdoc />
    public SchemaFingerprint? ClientFingerprintHint { get; set; }

    /// <summary>Sets the accessor to return an authenticated context for the specified tenant and user.</summary>
    /// <param name="tenantId">Tenant identifier.</param>
    /// <param name="userId">User or agent identifier.</param>
    internal void SetAuthenticated(string tenantId, string userId)
        => _contextFactory = () => CreateAuthenticatedContext(tenantId, userId);

    /// <summary>Sets a custom context factory (for example, unauthenticated or blank tenant/user contexts).</summary>
    /// <param name="factory">Delegate returning the context or throwing an authentication/tenant exception.</param>
    internal void SetContextFactory(Func<FrontComposerMcpAgentContext> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _contextFactory = factory;
    }

    /// <inheritdoc />
    public FrontComposerMcpAgentContext GetContext() => _contextFactory();

    /// <summary>Creates an authenticated agent context with canonical claims.</summary>
    /// <param name="tenantId">Tenant identifier.</param>
    /// <param name="userId">User or agent identifier.</param>
    /// <returns>An authenticated <see cref="FrontComposerMcpAgentContext"/>.</returns>
    internal static FrontComposerMcpAgentContext CreateAuthenticatedContext(string tenantId, string userId)
        => new(
            tenantId,
            userId,
            new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim("TenantId", tenantId),
                    new Claim("UserId", userId),
                ],
                authenticationType: "FrontComposerMcpTest")));
}
