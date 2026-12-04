namespace Hexalith.FrontComposer.Shell.Components.Lifecycle;

/// <summary>A one-use reload request bound to one form scope and command correlation.</summary>
/// <param name="scope">The navigation scope shared by the wrapper and its guard.</param>
/// <param name="correlationId">The command being restarted.</param>
internal sealed class LifecycleRestartRequest(LifecycleRestartNavigation scope, string correlationId)
{
    private int _consumed;

    /// <summary>Gets the opaque identifier forwarded by Blazor's navigation pipeline.</summary>
    internal string Id { get; } = Guid.NewGuid().ToString("N");

    /// <summary>Tests the owner and marks this request as consumed on a match.</summary>
    /// <param name="candidateScope">The scope visible to the receiving guard.</param>
    /// <param name="candidateCorrelationId">The current command at the receiving guard.</param>
    /// <param name="candidateId">The identifier carried by this navigation callback.</param>
    /// <returns>Whether this is the first matching callback.</returns>
    internal bool TryConsume(LifecycleRestartNavigation candidateScope, string candidateCorrelationId, string? candidateId)
        => ReferenceEquals(scope, candidateScope)
            && !string.IsNullOrWhiteSpace(candidateCorrelationId)
            && string.Equals(correlationId, candidateCorrelationId, StringComparison.Ordinal)
            && string.Equals(Id, candidateId, StringComparison.Ordinal)
            && Interlocked.Exchange(ref _consumed, 1) == 0;
}
