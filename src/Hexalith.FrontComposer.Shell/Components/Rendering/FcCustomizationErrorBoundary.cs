using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Hexalith.FrontComposer.Shell.Components.Rendering;

/// <summary>Isolates customization faults without duplicating the host's structured warning.</summary>
/// <remarks>
/// The owning host handles the fault through <see cref="ErrorBoundaryBase.ErrorContent"/> and
/// emits a payload-free warning. Do not send the original adopter exception to Blazor's logger.
/// </remarks>
internal sealed class FcCustomizationErrorBoundary : ErrorBoundary
{
    /// <inheritdoc />
    protected override Task OnErrorAsync(Exception exception) => Task.CompletedTask;
}
