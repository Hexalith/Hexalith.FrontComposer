using System.Buffers.Binary;
using System.Text;

namespace Hexalith.FrontComposer.Cli;

internal static class SourceFile
{
    public const long MaxSupportedBytes = 16 * 1024 * 1024;

    /// <summary>
    /// Standard POSIX rwx permission bits preserved across replacement; special privilege bits
    /// (<see cref="UnixFileMode.SetUser"/>, <see cref="UnixFileMode.SetGroup"/>, and
    /// <see cref="UnixFileMode.StickyBit"/>) are intentionally excluded so newly staged files
    /// never inherit privilege-escalation bits.
    /// </summary>
    internal const UnixFileMode PreservedUnixFileModeMask =
        UnixFileMode.UserRead
        | UnixFileMode.UserWrite
        | UnixFileMode.UserExecute
        | UnixFileMode.GroupRead
        | UnixFileMode.GroupWrite
        | UnixFileMode.GroupExecute
        | UnixFileMode.OtherRead
        | UnixFileMode.OtherWrite
        | UnixFileMode.OtherExecute;

    /// <summary>
    /// Safe non-structural regular-file attributes preserved across replacement.
    /// Structural, symlink, and write-blocking attributes (such as <see cref="FileAttributes.ReadOnly"/>,
    /// <see cref="FileAttributes.ReparsePoint"/>, and <see cref="FileAttributes.Directory"/>) are excluded.
    /// </summary>
    internal const FileAttributes PreservedFileAttributesMask =
        FileAttributes.Hidden
        | FileAttributes.Archive
        | FileAttributes.NotContentIndexed;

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
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(encoding);
        ArgumentNullException.ThrowIfNull(canReplace);
        cancellationToken.ThrowIfCancellationRequested();

        string fullPath = Path.GetFullPath(path);
        string? directory = Path.GetDirectoryName(fullPath);
        if (string.IsNullOrEmpty(directory))
        {
            throw new ArgumentException("Target path must include a parent directory.", nameof(path));
        }

        string tempPath = Path.Combine(directory, "." + Path.GetFileName(fullPath) + "." + Guid.NewGuid().ToString("N") + ".tmp");
        (FileAttributes? safeAttributes, UnixFileMode? unixMode) = TryCaptureTargetMetadata(fullPath);

        try
        {
            await WriteStagedFileAsync(
                tempPath,
                text,
                encoding,
                restrictToOwnerDuringStaging: unixMode.HasValue,
                cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();

            ApplyTargetMetadata(tempPath, safeAttributes, unixMode);
            cancellationToken.ThrowIfCancellationRequested();

            if (!canReplace())
            {
                return false;
            }

            File.Move(tempPath, fullPath, overwrite: true);
            return true;
        }
        finally
        {
            try
            {
                if (File.Exists(tempPath))
                {
                    if (OperatingSystem.IsWindows())
                    {
                        FileAttributes tempAttributes = File.GetAttributes(tempPath);
                        if ((tempAttributes & FileAttributes.ReadOnly) != 0)
                        {
                            File.SetAttributes(tempPath, tempAttributes & ~FileAttributes.ReadOnly);
                        }
                    }

                    File.Delete(tempPath);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    /// <summary>
    /// Retains only the 9 standard POSIX rwx permission bits and strips setuid, setgid, and sticky bits.
    /// </summary>
    internal static UnixFileMode NormalizeUnixFileMode(UnixFileMode mode)
        => mode & PreservedUnixFileModeMask;

    /// <summary>
    /// Retains only safe non-structural regular-file attributes for cross-platform preservation.
    /// </summary>
    internal static FileAttributes NormalizePreservedAttributes(FileAttributes attributes)
        => attributes & PreservedFileAttributesMask;

    private static (FileAttributes? SafeAttributes, UnixFileMode? UnixMode) TryCaptureTargetMetadata(string fullPath)
    {
        FileAttributes existingAttributes;
        try
        {
            existingAttributes = File.GetAttributes(fullPath);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return (null, null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return (null, null);
        }

        // Never follow symlinks/reparse points or copy directory metadata onto a staged regular file.
        if ((existingAttributes & (FileAttributes.ReparsePoint | FileAttributes.Directory)) != 0
            || HasLinkTarget(fullPath))
        {
            return (null, null);
        }

        FileAttributes safeAttributes = NormalizePreservedAttributes(existingAttributes);
        UnixFileMode? unixMode = null;
        if (!OperatingSystem.IsWindows())
        {
            try
            {
                unixMode = NormalizeUnixFileMode(File.GetUnixFileMode(fullPath));
            }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
            {
                return (null, null);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or PlatformNotSupportedException or NotSupportedException)
            {
                unixMode = null;
            }
        }

        return (safeAttributes, unixMode);
    }

    private static bool HasLinkTarget(string fullPath)
    {
        try
        {
            return new FileInfo(fullPath).LinkTarget is not null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return true;
        }
    }

    private static async Task WriteStagedFileAsync(
        string tempPath,
        string text,
        Encoding encoding,
        bool restrictToOwnerDuringStaging,
        CancellationToken cancellationToken)
    {
        FileStreamOptions options = new()
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Share = FileShare.None,
            BufferSize = 4096,
            Options = FileOptions.Asynchronous,
        };
        if (restrictToOwnerDuringStaging && !OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        using FileStream stream = new(tempPath, options);
        byte[] preamble = encoding.GetPreamble();
        if (preamble.Length > 0)
        {
            await stream.WriteAsync(preamble, cancellationToken).ConfigureAwait(false);
        }

        if (text.Length > 0)
        {
            byte[] payload = encoding.GetBytes(text);
            await stream.WriteAsync(payload, cancellationToken).ConfigureAwait(false);
        }

        await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
    }

    private static void ApplyTargetMetadata(
        string tempPath,
        FileAttributes? safeAttributes,
        UnixFileMode? unixMode)
    {
        if (safeAttributes.HasValue && OperatingSystem.IsWindows())
        {
            try
            {
                FileAttributes currentAttributes = File.GetAttributes(tempPath);
                FileAttributes updatedAttributes = (currentAttributes & ~PreservedFileAttributesMask) | safeAttributes.Value;
                if (updatedAttributes == 0)
                {
                    updatedAttributes = FileAttributes.Normal;
                }

                if (updatedAttributes != currentAttributes)
                {
                    File.SetAttributes(tempPath, updatedAttributes);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or PlatformNotSupportedException or NotSupportedException)
            {
            }
        }

        if (unixMode.HasValue && !OperatingSystem.IsWindows())
        {
            try
            {
                File.SetUnixFileMode(tempPath, unixMode.Value);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or PlatformNotSupportedException or NotSupportedException)
            {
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

    /// <summary>
    /// Detects the text encoding for a source byte buffer using standard BOM precedence with
    /// UTF-32 LE versus UTF-16 LE disambiguation for files starting with <c>FF FE 00 00</c>.
    /// </summary>
    /// <remarks>
    /// An exact 4-byte <c>FF FE 00 00</c> buffer is inherently ambiguous between an empty UTF-32 LE
    /// file (BOM only) and a UTF-16 LE file containing a single <c>U+0000</c> code unit; standard
    /// BOM precedence resolves that exact 4-byte tie-breaker to UTF-32 LE. When additional bytes
    /// follow <c>FF FE 00 00</c>, UTF-32 LE is selected only if the remaining payload length is a
    /// multiple of 4 and every 4-byte little-endian unit is a valid Unicode scalar value
    /// (<c>U+0000</c>–<c>U+D7FF</c> or <c>U+E000</c>–<c>U+10FFFF</c>); otherwise detection falls
    /// through to UTF-16 LE (<c>FF FE</c>).
    /// </remarks>
    internal static Encoding DetectEncoding(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length >= 4 && bytes[0] == 0x00 && bytes[1] == 0x00 && bytes[2] == 0xFE && bytes[3] == 0xFF)
        {
            return new UTF32Encoding(bigEndian: true, byteOrderMark: true);
        }

        if (bytes.Length >= 4
            && bytes[0] == 0xFF
            && bytes[1] == 0xFE
            && bytes[2] == 0x00
            && bytes[3] == 0x00
            && IsValidUtf32LittleEndianPayload(bytes[4..]))
        {
            return new UTF32Encoding(bigEndian: false, byteOrderMark: true);
        }

        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            return new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        }

        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
        {
            return Encoding.Unicode;
        }

        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
        {
            return Encoding.BigEndianUnicode;
        }

        // Strict UTF-8: fail closed on invalid bytes rather than silently replacing with U+FFFD.
        return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    }

    private static bool IsValidUtf32LittleEndianPayload(ReadOnlySpan<byte> payload)
    {
        if ((payload.Length & 3) != 0)
        {
            return false;
        }

        for (int offset = 0; offset < payload.Length; offset += 4)
        {
            uint codePoint = BinaryPrimitives.ReadUInt32LittleEndian(payload.Slice(offset, 4));
            if (!Rune.IsValid(codePoint))
            {
                return false;
            }
        }

        return true;
    }
}
