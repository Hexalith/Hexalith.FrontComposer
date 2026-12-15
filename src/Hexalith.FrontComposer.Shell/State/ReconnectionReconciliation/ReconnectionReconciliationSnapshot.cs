namespace Hexalith.FrontComposer.Shell.State.ReconnectionReconciliation;

/// <summary>Immutable snapshot consumed by Shell status components.</summary>
public sealed record ReconnectionReconciliationSnapshot(
    ReconnectionReconciliationStatus Status,
    long Epoch,
    bool Changed,
    DateTimeOffset LastTransitionAt) {
    /// <summary>Whether the successful reconciliation read at least one data lane.</summary>
    public bool DataRead { get; init; } = true;

    /// <summary>Gets the authoritative connection epoch observed when the coordinator started this pass.</summary>
    internal long? ConnectionEpoch { get; init; }
}
