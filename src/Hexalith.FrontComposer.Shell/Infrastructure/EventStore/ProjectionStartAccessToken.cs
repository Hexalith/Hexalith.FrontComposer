namespace Hexalith.FrontComposer.Shell.Infrastructure.EventStore;

/// <summary>Holds the bearer for the first transport callback during one explicit connection start.</summary>
internal sealed class ProjectionStartAccessToken(string accessToken, CancellationToken startCancellationToken)
{
    private readonly object _sync = new();
    private string? _accessToken = accessToken;
    private bool _cleared;

    /// <summary>Consumes the preflight bearer once, rejecting cancellation during the active start.</summary>
    public string? Take(CancellationToken callbackCancellationToken)
    {
        lock (_sync)
        {
            if (_cleared)
            {
                return null;
            }

            // SignalR supplies no cancellation token to the callback. Honor the start's token as well.
            startCancellationToken.ThrowIfCancellationRequested();
            callbackCancellationToken.ThrowIfCancellationRequested();
            string? token = _accessToken;
            _accessToken = null;
            return token;
        }
    }

    /// <summary>Ends the handoff in all execution contexts that inherited it.</summary>
    public void Clear()
    {
        lock (_sync)
        {
            _cleared = true;
            _accessToken = null;
        }
    }
}
