using Hexalith.FrontComposer.Shell.Components.Layout;

namespace Hexalith.FrontComposer.Shell.Tests.Components.Layout;

/// <summary>Exposes completion of the real palette lifecycle for delayed interop tests.</summary>
internal sealed class AwaitableCommandPalette : FcCommandPalette
{
    /// <summary>Gets the first after-render operation.</summary>
    public Task FirstRender { get; private set; } = Task.CompletedTask;

    /// <inheritdoc />
    protected override Task OnAfterRenderAsync(bool firstRender)
    {
        Task operation = base.OnAfterRenderAsync(firstRender);
        if (firstRender)
        {
            FirstRender = operation;
        }

        return operation;
    }
}
