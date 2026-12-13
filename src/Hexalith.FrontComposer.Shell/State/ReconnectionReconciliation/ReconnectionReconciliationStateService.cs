using Hexalith.FrontComposer.Shell.Services;

using Hexalith.FrontComposer.Shell.Infrastructure.Telemetry;

using Microsoft.Extensions.Logging;

namespace Hexalith.FrontComposer.Shell.State.ReconnectionReconciliation;

/// <summary>In-memory reconciliation status service. History is intentionally not persisted.</summary>
/// <remarks>
/// Story 11.15 (M19 cluster 5): the handler-list / current-and-replay / fault-isolation /
/// idempotent-unsubscribe mechanics are delegated to the shared <see cref="SnapshotPublisher{T}"/>
/// primitive. This service retains its distinct semantics: epoch + status staleness gating,
/// logical-duplicate dedup, and atomic current-then-replay ordering (the guards run inside the
/// publisher's lock via <see cref="SnapshotPublisher{T}.Apply"/>). It intentionally does NOT
/// implement <see cref="IDisposable"/>.
/// </remarks>
public sealed class ReconnectionReconciliationStateService(
    TimeProvider timeProvider,
    ILogger<ReconnectionReconciliationStateService> logger) : IReconnectionReconciliationState {
    private readonly SnapshotPublisher<ReconnectionReconciliationSnapshot> _publisher = new(
        new ReconnectionReconciliationSnapshot(
            ReconnectionReconciliationStatus.Idle,
            Epoch: 0,
            Changed: false,
            timeProvider.GetUtcNow()) { DataRead = false },
        ex => FrontComposerHotPathLog.ReconciliationStateSubscriberFailed(logger, ex.GetType().Name));

    public ReconnectionReconciliationSnapshot Current => _publisher.Current;

    public IDisposable Subscribe(Action<ReconnectionReconciliationSnapshot> handler, bool replay = true)
        => _publisher.Subscribe(handler, replay);

    /// <inheritdoc />
    public void Start(long epoch) => Start(epoch, canStart: null);

    /// <summary>
    /// Starts reconciliation unless the epoch is older than the current epoch or <paramref name="canStart"/>
    /// rejects publication under the publisher lock.
    /// </summary>
    /// <param name="epoch">The epoch of the reconciliation pass.</param>
    /// <param name="canStart">Optional guard evaluated under the publisher lock before publishing.</param>
    internal void Start(long epoch, Func<bool>? canStart)
    {
        ReconnectionReconciliationSnapshot candidate = new(
            ReconnectionReconciliationStatus.Reconciling,
            epoch,
            Changed: false,
            timeProvider.GetUtcNow()) { DataRead = false };

        // A coordinator can publish allocated epochs out of order or dispose before publication.
        // Check both under the same lock as publication.
        _publisher.Apply(current =>
            (canStart is not null && !canStart())
            || epoch < current.Epoch
            || IsLogicalDuplicate(current, candidate)
                ? null
                : candidate);
    }

    /// <summary>Completes a successful reconciliation using the original public contract.</summary>
    public void Complete(long epoch, bool changed) => Complete(epoch, changed, succeeded: true, dataRead: true);

    /// <summary>Completes a reconciliation with its outcome and data-read result.</summary>
    public void Complete(long epoch, bool changed, bool succeeded = true, bool dataRead = true) {
        // P13/P15 — atomic epoch + status check inside the lock. Stale epoch results never overwrite
        // a fresh Start; once the pass has settled to Refreshed/Idle a duplicate Complete is silently
        // ignored.
        _publisher.Apply(current => {
            if (epoch != current.Epoch || current.Status != ReconnectionReconciliationStatus.Reconciling) {
                return null;
            }

            ReconnectionReconciliationSnapshot candidate = new(
                succeeded ? ReconnectionReconciliationStatus.Refreshed : ReconnectionReconciliationStatus.Idle,
                epoch,
                changed,
                timeProvider.GetUtcNow()) { DataRead = dataRead };
            return IsLogicalDuplicate(current, candidate) ? null : candidate;
        });
    }

    /// <inheritdoc />
    public void Reset(long? expectedEpoch = null) => Reset(expectedEpoch, notifySubscribers: true);

    /// <summary>Returns reconciliation to Idle as a state-only transition during circuit teardown.</summary>
    internal void ResetForDisposal() => Reset(expectedEpoch: null, notifySubscribers: false);

    private void Reset(long? expectedEpoch, bool notifySubscribers) {
        if (notifySubscribers) {
            _publisher.Apply(TransitionToIdle);
        }
        else {
            _publisher.ApplySilently(TransitionToIdle, clearPendingDeliveries: true);
        }

        // Check the expected epoch and advance to Idle under the same publisher lock.
        ReconnectionReconciliationSnapshot? TransitionToIdle(ReconnectionReconciliationSnapshot current) {
            if (expectedEpoch.HasValue && expectedEpoch.Value != current.Epoch) {
                return null;
            }

            ReconnectionReconciliationSnapshot candidate = new(
                ReconnectionReconciliationStatus.Idle,
                current.Epoch,
                Changed: false,
                timeProvider.GetUtcNow()) { DataRead = false };
            return IsLogicalDuplicate(current, candidate) ? null : candidate;
        }
    }

    private static bool IsLogicalDuplicate(ReconnectionReconciliationSnapshot current, ReconnectionReconciliationSnapshot next)
        => current.Status == next.Status
            && current.Epoch == next.Epoch
            && current.Changed == next.Changed
            && current.DataRead == next.DataRead;
}
