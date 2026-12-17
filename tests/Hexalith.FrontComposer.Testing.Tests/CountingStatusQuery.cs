using Hexalith.FrontComposer.Shell.State.PendingCommands;

namespace Hexalith.FrontComposer.Testing.Tests;

/// <summary>Counts command-status requests while leaving the command unconfirmed.</summary>
internal sealed class CountingStatusQuery : IPendingCommandStatusQuery
{
    /// <summary>Gets the number of status requests made by the polling coordinator.</summary>
    public int Count { get; private set; }

    /// <inheritdoc />
    public ValueTask<PendingCommandOutcomeObservation?> QueryAsync(PendingCommandEntry pendingCommand, CancellationToken cancellationToken)
    {
        Count++;
        return ValueTask.FromResult<PendingCommandOutcomeObservation?>(null);
    }
}
