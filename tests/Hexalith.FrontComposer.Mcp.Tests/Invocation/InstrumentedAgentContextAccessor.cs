using System.Security.Claims;

using Hexalith.FrontComposer.Contracts.Schema;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Instrumented <see cref="IFrontComposerMcpAgentContextAccessor"/> that records exact
/// <see cref="GetContext"/> and <see cref="ClientFingerprintHint"/> access counts per probe.
/// </summary>
internal sealed class InstrumentedAgentContextAccessor : IFrontComposerMcpAgentContextAccessor
{
    private int _getContextCount;
    private int _clientFingerprintHintReadCount;
    private SchemaFingerprint? _clientFingerprintHint;

    /// <summary>Gets or sets the active tenant identifier.</summary>
    internal string TenantId { get; set; } = "tenant-a";

    /// <summary>Gets or sets the active user/agent identifier.</summary>
    internal string UserId { get; set; } = "agent-a";

    /// <inheritdoc />
    public IServiceProvider? RequestServices { get; set; }

    /// <summary>Gets the number of times <see cref="GetContext"/> was invoked since the last reset.</summary>
    internal int GetContextCount => Volatile.Read(ref _getContextCount);

    /// <summary>Gets the number of times <see cref="ClientFingerprintHint"/> was read since the last reset.</summary>
    internal int ClientFingerprintHintReadCount => Volatile.Read(ref _clientFingerprintHintReadCount);

    /// <summary>Configures the client schema fingerprint hint without incrementing the read counter.</summary>
    /// <param name="hint">Optional client schema fingerprint hint.</param>
    internal void ConfigureClientFingerprintHint(SchemaFingerprint? hint)
        => _clientFingerprintHint = hint;

    /// <summary>Resets all recorded accessor invocation counters.</summary>
    internal void ResetCounters()
    {
        _ = Interlocked.Exchange(ref _getContextCount, 0);
        _ = Interlocked.Exchange(ref _clientFingerprintHintReadCount, 0);
    }

    /// <inheritdoc />
    public SchemaFingerprint? ClientFingerprintHint
    {
        get
        {
            _ = Interlocked.Increment(ref _clientFingerprintHintReadCount);
            return _clientFingerprintHint;
        }
    }

    /// <inheritdoc />
    public FrontComposerMcpAgentContext GetContext()
    {
        _ = Interlocked.Increment(ref _getContextCount);
        return new FrontComposerMcpAgentContext(
            TenantId,
            UserId,
            new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim("TenantId", TenantId),
                    new Claim("UserId", UserId),
                ],
                authenticationType: "FrontComposerMcpTest")));
    }
}
