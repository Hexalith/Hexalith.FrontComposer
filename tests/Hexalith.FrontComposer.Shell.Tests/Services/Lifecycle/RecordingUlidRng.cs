using NUlid.Rng;

namespace Hexalith.FrontComposer.Shell.Tests.Services.Lifecycle;

/// <summary>Returns a sequence of fixed entropy payloads and records the requests.</summary>
internal sealed class RecordingUlidRng : IUlidRng
{
    private const int EntropySize = 10;

    private readonly Queue<byte[]> _payloads = new();

    /// <summary>Initializes an entropy sequence with at least one ten-byte payload.</summary>
    /// <param name="payloads">The exact bytes to return on successive requests.</param>
    internal RecordingUlidRng(params byte[][] payloads)
    {
        ArgumentNullException.ThrowIfNull(payloads);
        if (payloads.Length == 0)
        {
            throw new ArgumentException("At least one entropy payload is required.", nameof(payloads));
        }

        foreach (byte[] payload in payloads)
        {
            if (payload is not { Length: EntropySize })
            {
                throw new ArgumentException("Each entropy payload must be exactly ten bytes.", nameof(payloads));
            }

            _payloads.Enqueue([.. payload]);
        }
    }

    /// <summary>Gets the number of entropy requests.</summary>
    internal int RequestCount { get; private set; }

    /// <inheritdoc />
    public byte[] GetRandomBytes(DateTimeOffset dateTime) => TakePayload();

    /// <inheritdoc />
    public void GetRandomBytes(Span<byte> buffer, DateTimeOffset dateTime)
    {
        if (buffer.Length != EntropySize)
        {
            throw new ArgumentException("The entropy buffer must be exactly ten bytes.", nameof(buffer));
        }

        TakePayload().AsSpan().CopyTo(buffer);
    }

    private byte[] TakePayload()
    {
        byte[] payload = _payloads.Dequeue();
        RequestCount++;
        return payload;
    }
}
