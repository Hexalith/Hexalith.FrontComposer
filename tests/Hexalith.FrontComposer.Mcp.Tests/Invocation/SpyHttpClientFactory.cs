namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Outbound HTTP client factory spy covering <see cref="IHttpClientFactory"/> for EventStore and
/// token-relay HTTP seams.
/// </summary>
internal sealed class SpyHttpClientFactory : IHttpClientFactory, IDisposable
{
    private readonly SpyOutboundHttpMessageHandler _handler = new();
    private int _createClientCount;

    /// <summary>Gets the number of <see cref="CreateClient"/> calls observed.</summary>
    internal int CreateClientCount => Volatile.Read(ref _createClientCount);

    /// <summary>Gets the number of outbound HTTP requests sent through created clients.</summary>
    internal int OutboundRequestCount => _handler.RequestCount;

    /// <summary>Gets the total number of client-creation and outbound-request operations observed.</summary>
    internal int TotalCallCount => CreateClientCount + OutboundRequestCount;

    /// <summary>Resets all recorded HTTP factory and outbound request counts.</summary>
    internal void Reset()
    {
        Interlocked.Exchange(ref _createClientCount, 0);
        _handler.Reset();
    }

    /// <inheritdoc />
    public HttpClient CreateClient(string name)
    {
        _ = Interlocked.Increment(ref _createClientCount);
        return new HttpClient(_handler, disposeHandler: false);
    }

    /// <inheritdoc />
    public void Dispose() => _handler.Dispose();
}
