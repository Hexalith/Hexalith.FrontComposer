using Microsoft.AspNetCore.Components;

namespace Hexalith.FrontComposer.Shell.Components.Layout;

/// <summary>Registers a built-in page label below explicit adopter labels in precedence.</summary>
internal sealed class FcPageContentLabel : ComponentBase, IDisposable {
    private FcContentLabelCoordinator? _registeredCoordinator;

    /// <summary>Id of the heading that names the landmark.</summary>
    [Parameter] public string? LabelledBy { get; set; }

    /// <summary>Visible heading text used when no heading id is available.</summary>
    [Parameter] public string? Label { get; set; }

    [CascadingParameter] private FcContentLabelCoordinator? ContentLabelCoordinator { get; set; }

    /// <summary>Renders the internal automatic label component from a Razor page.</summary>
    internal static RenderFragment Render(string? labelledBy, string? label = null) => builder => {
        builder.OpenComponent<FcPageContentLabel>(0);
        builder.AddComponentParameter(1, nameof(LabelledBy), labelledBy);
        builder.AddComponentParameter(2, nameof(Label), label);
        builder.CloseComponent();
    };

    /// <inheritdoc />
    protected override void OnAfterRender(bool firstRender) {
        _registeredCoordinator = ContentLabelCoordinator;
        _registeredCoordinator?.SetAutomatic(this, Label, LabelledBy);
    }

    /// <inheritdoc />
    public void Dispose() => _registeredCoordinator?.ResetAutomatic(this);
}
