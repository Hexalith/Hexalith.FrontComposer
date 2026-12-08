namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Configurable <see cref="IFrontComposerMcpDescriptorEpochProvider"/> allowing tests to hold
/// epochs steady or inject descriptor/catalog epoch drift on successive reads.
/// </summary>
internal sealed class SpyDescriptorEpochProvider : IFrontComposerMcpDescriptorEpochProvider
{
    private readonly Queue<McpDescriptorEpochs> _sequence = new();
    private McpDescriptorEpochs _steady = new(1, 1);

    /// <summary>Enqueues an ordered sequence of epoch snapshots to return on subsequent reads.</summary>
    /// <param name="epochs">Snapshots returned in FIFO order before falling back to the last value.</param>
    internal void Enqueue(params McpDescriptorEpochs[] epochs)
    {
        ArgumentNullException.ThrowIfNull(epochs);
        foreach (McpDescriptorEpochs epoch in epochs)
        {
            _sequence.Enqueue(epoch);
        }
    }

    /// <inheritdoc />
    public McpDescriptorEpochs GetEpochs()
    {
        if (_sequence.Count > 0)
        {
            _steady = _sequence.Dequeue();
        }

        return _steady;
    }
}
