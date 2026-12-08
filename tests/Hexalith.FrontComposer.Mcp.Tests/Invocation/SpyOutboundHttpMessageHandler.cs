using System.Net;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Outbound HTTP message handler spy that records any attempt to send HTTP requests (for example,
/// EventStore HTTP or bearer-token relay traffic) without touching the network.
/// </summary>
internal sealed class SpyOutboundHttpMessageHandler : HttpMessageHandler
{
    private int _requestCount;

    /// <summary>Gets the number of outbound HTTP requests observed.</summary>
    internal int RequestCount => Volatile.Read(ref _requestCount);

    /// <summary>Resets the recorded outbound request count.</summary>
    internal void Reset() => Interlocked.Exchange(ref _requestCount, 0);

    /// <inheritdoc />
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        _ = Interlocked.Increment(ref _requestCount);
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
    }
}
