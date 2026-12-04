namespace Hexalith.FrontComposer.Shell.Tests.Infrastructure.EventStore;

/// <summary>Measures the actual bytes read from an accepted response without a computed length.</summary>
/// <param name="body">The fixture response bytes.</param>
internal sealed class ObservedAcceptedBodyStream(byte[] body) : MemoryStream(body, writable: false)
{
    /// <summary>Gets the number of bytes consumed by the response reader.</summary>
    public int BytesRead { get; private set; }

    /// <inheritdoc />
    public override bool CanSeek => false;

    /// <inheritdoc />
    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        int read = base.Read(buffer.Span);
        BytesRead += read;
        return ValueTask.FromResult(read);
    }

    /// <inheritdoc />
    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        => ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
}
