using System.Net;

namespace Hexalith.FrontComposer.Shell.Tests.Infrastructure.EventStore;

/// <summary>Reports bytes accepted by the application's buffer for a serializer-only response.</summary>
/// <param name="body">The fixture response bytes.</param>
internal sealed class SerializationOnlyAcceptedBodyContent(byte[] body) : HttpContent
{
    /// <summary>Gets the bytes successfully written to the buffer.</summary>
    public int BytesWritten { get; private set; }

    /// <inheritdoc />
    protected override bool TryComputeLength(out long length)
    {
        length = 0;
        return false;
    }

    /// <inheritdoc />
    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
        => SerializeToStreamAsync(stream, context, CancellationToken.None);

    /// <inheritdoc />
    protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context, CancellationToken cancellationToken)
    {
        const int ChunkSize = 8192;
        for (int offset = 0; offset < body.Length; offset += ChunkSize)
        {
            int count = Math.Min(ChunkSize, body.Length - offset);
            await stream.WriteAsync(body.AsMemory(offset, count), cancellationToken).ConfigureAwait(false);
            BytesWritten += count;
        }
    }
}
