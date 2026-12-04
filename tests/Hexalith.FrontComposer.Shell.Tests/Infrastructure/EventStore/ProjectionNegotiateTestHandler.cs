using System.Net;

namespace Hexalith.FrontComposer.Shell.Tests.Infrastructure.EventStore;

/// <summary>Records the production SignalR negotiate request without opening a network connection.</summary>
internal sealed class ProjectionNegotiateTestHandler : HttpMessageHandler
{
    /// <summary>Gets the observed negotiate request URI.</summary>
    public Uri? RequestUri { get; private set; }

    /// <summary>Gets whether SignalR sent the synthetic first token.</summary>
    public bool UsedPreflightToken { get; private set; }

    /// <inheritdoc />
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RequestUri = request.RequestUri;
        UsedPreflightToken = request.Headers.Authorization is { Scheme: "Bearer", Parameter: "token-1" };
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
    }
}
