using Microsoft.AspNetCore.Components;

namespace Hexalith.FrontComposer.Shell.Tests.Components.Layout;

/// <summary>A navigation manager that delivers location notifications on the caller's thread.</summary>
internal sealed class HandoffNavigationManager : NavigationManager {
    /// <summary>Starts at the application root.</summary>
    internal HandoffNavigationManager()
        : this("http://localhost/", "http://localhost/")
    {
    }

    /// <summary>Starts at a known URL under the specified application base.</summary>
    /// <param name="baseUri">The application base URI.</param>
    /// <param name="currentUri">The current document URI.</param>
    internal HandoffNavigationManager(string baseUri, string currentUri) => Initialize(baseUri, currentUri);

    /// <inheritdoc />
    protected override void NavigateToCore(string uri, NavigationOptions options) {
        Uri = ToAbsoluteUri(uri).AbsoluteUri;
        NotifyLocationChanged(isInterceptedLink: false);
    }
}
