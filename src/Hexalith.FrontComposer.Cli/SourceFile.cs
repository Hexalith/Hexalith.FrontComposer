using System.Text;

namespace Hexalith.FrontComposer.Cli;

internal static class SourceFile {
    public const long MaxSupportedBytes = 16 * 1024 * 1024;

    /// <summary>
    /// Reads and decodes a source file within the migration byte limit.
    /// </summary>
    public static async Task<SourceFileContent> ReadAsync(string path, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using FileStream source = new(path, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 1, FileOptions.Asynchronous | FileOptions.SequentialScan);
        return await ReadAsync(source, source.Length, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Reads a source stream up to the migration byte limit and one extra byte to detect growth.
    /// </summary>
    internal static async Task<SourceFileContent> ReadAsync(Stream source, long initialLength, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfNegative(initialLength);
        cancellationToken.ThrowIfCancellationRequested();

        const int maximumBufferSize = (int)MaxSupportedBytes + 1;
        if (initialLength > MaxSupportedBytes)
        {
            throw new IOException("Source file exceeds the maximum supported migration size of 16 MiB.");
        }

        byte[] bytes = new byte[(int)initialLength + 1];
        int totalRead = 0;
        while (true)
        {
            Memory<byte> remaining = bytes.AsMemory(totalRead);
            int read = await source.ReadAtLeastAsync(remaining, remaining.Length, throwOnEndOfStream: false, cancellationToken).ConfigureAwait(false);
            totalRead += read;
            if (totalRead == maximumBufferSize)
            {
                throw new IOException("Source file exceeds the maximum supported migration size of 16 MiB.");
            }

            if (read < remaining.Length)
            {
                if (totalRead < initialLength)
                {
                    throw new EndOfStreamException("Source file became shorter while it was being read.");
                }

                return Decode(bytes.AsSpan(0, totalRead));
            }

            Array.Resize(ref bytes, Math.Min(bytes.Length * 2, maximumBufferSize));
        }
    }

    /// <summary>Stages a replacement and publishes it only if its write boundary still permits it.</summary>
    public static async Task<bool> TryWriteAsync(
        string path,
        string text,
        Encoding encoding,
        Func<bool> canReplace,
        CancellationToken cancellationToken) {
        string directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
        string tempPath = Path.Combine(directory, "." + Path.GetFileName(path) + "." + Guid.NewGuid().ToString("N") + ".tmp");
        try {
            await File.WriteAllTextAsync(tempPath, text, encoding, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            if (!canReplace()) {
                return false;
            }

            File.Move(tempPath, path, overwrite: true);
            return true;
        }
        finally {
            try {
                if (File.Exists(tempPath)) {
                    File.Delete(tempPath);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            }
        }
    }

    private static SourceFileContent Decode(ReadOnlySpan<byte> bytes)
    {
        Encoding encoding = DetectEncoding(bytes);
        ReadOnlySpan<byte> preamble = encoding.Preamble;
        ReadOnlySpan<byte> payload = bytes.StartsWith(preamble) ? bytes[preamble.Length..] : bytes;
        return new SourceFileContent(encoding.GetString(payload), encoding);
    }

    private static Encoding DetectEncoding(ReadOnlySpan<byte> bytes) {
        if (bytes.Length >= 4 && bytes[0] == 0x00 && bytes[1] == 0x00 && bytes[2] == 0xFE && bytes[3] == 0xFF) {
            return new UTF32Encoding(bigEndian: true, byteOrderMark: true);
        }

        if (bytes.Length >= 4 && bytes[0] == 0xFF && bytes[1] == 0xFE && bytes[2] == 0x00 && bytes[3] == 0x00) {
            return new UTF32Encoding(bigEndian: false, byteOrderMark: true);
        }

        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) {
            return new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        }

        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE) {
            return Encoding.Unicode;
        }

        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF) {
            return Encoding.BigEndianUnicode;
        }

        // Strict UTF-8: fail closed on invalid bytes rather than silently replacing with U+FFFD.
        return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    }
}
