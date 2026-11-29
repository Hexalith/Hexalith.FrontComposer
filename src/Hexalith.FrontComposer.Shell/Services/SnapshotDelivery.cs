namespace Hexalith.FrontComposer.Shell.Services;

/// <summary>
/// Holds a reserved snapshot publication until its owner completes instrumentation.
/// The publisher sets readiness and captures context under its state lock.
/// </summary>
/// <typeparam name="T">The immutable snapshot type.</typeparam>
/// <param name="snapshot">The accepted snapshot.</param>
/// <param name="handlers">The subscribers present when the snapshot advanced.</param>
internal sealed class SnapshotDelivery<T>(T snapshot, Action<T>[] handlers)
    where T : class
{
    /// <summary>Gets the accepted snapshot.</summary>
    public T Snapshot { get; } = snapshot;

    /// <summary>Gets or sets the handlers to invoke once the publication is ready.</summary>
    public Action<T>[] Handlers { get; set; } = handlers;

    /// <summary>Gets or sets the publication context captured at readiness.</summary>
    public ExecutionContext? Context { get; set; }

    /// <summary>Gets or sets whether the publication has completed preparation.</summary>
    public bool Ready { get; set; }
}
