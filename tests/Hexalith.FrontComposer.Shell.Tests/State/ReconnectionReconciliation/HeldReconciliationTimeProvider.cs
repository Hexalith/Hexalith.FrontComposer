namespace Hexalith.FrontComposer.Shell.Tests.State.ReconnectionReconciliation;

/// <summary>Pauses one UTC timestamp read so a different reconciliation pass can publish first.</summary>
/// <param name="utcNow">The timestamp returned by each read.</param>
internal sealed class HeldReconciliationTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    private readonly TaskCompletionSource _readEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _readReleased = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _holdNextRead;

    /// <summary>Gets the signal that the held read reached the clock.</summary>
    public Task ReadEntered => _readEntered.Task;

    /// <summary>Holds the next read until released.</summary>
    public void HoldNextRead() => Volatile.Write(ref _holdNextRead, 1);

    /// <summary>Releases the held read.</summary>
    public void ReleaseRead() => _readReleased.TrySetResult();

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow()
    {
        if (Interlocked.Exchange(ref _holdNextRead, 0) != 0)
        {
            _readEntered.TrySetResult();
            _readReleased.Task.WaitAsync(TimeSpan.FromSeconds(10)).GetAwaiter().GetResult();
        }

        return utcNow;
    }
}
