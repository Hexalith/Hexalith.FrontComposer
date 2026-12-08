using Hexalith.FrontComposer.Contracts.Communication;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Auth redirect seam spy covering <see cref="IAuthRedirector"/>.
/// </summary>
internal sealed class SpyAuthRedirector : IAuthRedirector
{
    private int _redirectCount;

    /// <summary>Gets the number of <see cref="RedirectAsync"/> calls observed.</summary>
    internal int RedirectCount => Volatile.Read(ref _redirectCount);

    /// <summary>Resets the recorded redirect count.</summary>
    internal void Reset() => Interlocked.Exchange(ref _redirectCount, 0);

    /// <inheritdoc />
    public Task RedirectAsync(string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        _ = Interlocked.Increment(ref _redirectCount);
        return Task.CompletedTask;
    }
}
