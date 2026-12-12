using System.Text;

using Shouldly;

using Xunit;

namespace Hexalith.FrontComposer.Cli.Tests;

/// <summary>
/// Tests reading and metadata-preserving replacement of migration sources.
/// </summary>
public sealed class SourceFileTests
{
    /// <summary>
    /// Accepts a source file containing exactly the permitted number of bytes.
    /// </summary>
    [Fact]
    public async Task ReadAsyncAcceptsExactlyTheMaximumSize()
    {
        using var fixture = CliFixture.Create();
        string path = Path.Combine(fixture.Root, "AtLimit.cs");
        await using (FileStream stream = File.Create(path))
        {
            stream.SetLength(SourceFile.MaxSupportedBytes);
        }

        SourceFileContent result = await SourceFile.ReadAsync(path, TestContext.Current.CancellationToken);

        result.Text.Length.ShouldBe((int)SourceFile.MaxSupportedBytes);
    }

    /// <summary>
    /// Detects a byte beyond the limit even when the initially reported size fits.
    /// </summary>
    [Fact]
    public async Task ReadAsyncStopsWhenSourceGrowsBeyondTheLimit()
    {
        using MemoryStream source = new(new byte[SourceFile.MaxSupportedBytes + 2]);

        IOException exception = await Should.ThrowAsync<IOException>(
            () => SourceFile.ReadAsync(source, SourceFile.MaxSupportedBytes - 1, TestContext.Current.CancellationToken));

        exception.Message.ShouldContain("exceeds");
        source.Position.ShouldBe(SourceFile.MaxSupportedBytes + 1);
    }

    /// <summary>
    /// Reads any newly appended bytes that still fit within the limit.
    /// </summary>
    [Fact]
    public async Task ReadAsyncIncludesGrowthWithinTheLimit()
    {
        using MemoryStream source = new("grown"u8.ToArray());

        SourceFileContent result = await SourceFile.ReadAsync(source, 1, TestContext.Current.CancellationToken);

        result.Text.ShouldBe("grown");
    }

    /// <summary>
    /// Observes cancellation before starting file I/O.
    /// </summary>
    [Fact]
    public async Task ReadAsyncObservesCancellation()
    {
        using var fixture = CliFixture.Create();
        string path = Path.Combine(fixture.Root, "Canceled.cs");
        CancellationToken cancellationToken = new(canceled: true);

        OperationCanceledException exception = await Should.ThrowAsync<OperationCanceledException>(
            () => SourceFile.ReadAsync(path, cancellationToken));

        exception.CancellationToken.ShouldBe(cancellationToken);
    }

    /// <summary>
    /// Preserves custom Unix permission bits across replacement on non-Windows platforms.
    /// </summary>
    [Theory]
    [InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite)] // 0600
    [InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute)] // 0755
    [InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead)] // 0640
    [InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.OtherRead)] // 0664
    [InlineData(UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead)] // 0444
    public async Task TryWritePreservesUnixFileModeAsync(UnixFileMode expectedMode)
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        using var fixture = CliFixture.Create();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        string path = Path.Combine(fixture.Root, "Target.cs");
        await File.WriteAllTextAsync(path, "original", cancellationToken);
        File.SetUnixFileMode(path, expectedMode);
        File.GetUnixFileMode(path).ShouldBe(expectedMode);

        bool written = await SourceFile.TryWriteAsync(
            path,
            "replaced",
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            static () => true,
            cancellationToken);

        written.ShouldBeTrue();
        (await File.ReadAllTextAsync(path, cancellationToken)).ShouldBe("replaced");
        File.GetUnixFileMode(path).ShouldBe(expectedMode);
        Directory.GetFiles(fixture.Root, "*.tmp").ShouldBeEmpty();
    }

    /// <summary>
    /// Strips setuid, setgid, and sticky bits while preserving all nine standard rwx permission bits.
    /// </summary>
    [Fact]
    public void NormalizeUnixFileModeStripsSpecialPrivilegeBits()
    {
        UnixFileMode allStandard =
            UnixFileMode.UserRead
            | UnixFileMode.UserWrite
            | UnixFileMode.UserExecute
            | UnixFileMode.GroupRead
            | UnixFileMode.GroupWrite
            | UnixFileMode.GroupExecute
            | UnixFileMode.OtherRead
            | UnixFileMode.OtherWrite
            | UnixFileMode.OtherExecute;
        UnixFileMode specialBits = UnixFileMode.SetUser | UnixFileMode.SetGroup | UnixFileMode.StickyBit;
        UnixFileMode executable =
            UnixFileMode.UserRead
            | UnixFileMode.UserWrite
            | UnixFileMode.UserExecute
            | UnixFileMode.GroupRead
            | UnixFileMode.GroupExecute
            | UnixFileMode.OtherRead
            | UnixFileMode.OtherExecute;

        SourceFile.NormalizeUnixFileMode(specialBits).ShouldBe(UnixFileMode.None);
        SourceFile.NormalizeUnixFileMode(executable | specialBits).ShouldBe(executable);
        SourceFile.NormalizeUnixFileMode(allStandard | specialBits).ShouldBe(allStandard);
        SourceFile.NormalizeUnixFileMode(UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead)
            .ShouldBe(UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
    }

    /// <summary>
    /// Retains only safe non-structural regular-file attributes when normalizing captured attributes.
    /// </summary>
    [Fact]
    public void NormalizePreservedAttributesRetainsOnlySafeRegularFileAttributes()
    {
        FileAttributes safe = FileAttributes.Hidden | FileAttributes.Archive | FileAttributes.NotContentIndexed;
        FileAttributes excluded =
            FileAttributes.ReadOnly
            | FileAttributes.System
            | FileAttributes.Directory
            | FileAttributes.ReparsePoint
            | FileAttributes.Temporary
            | FileAttributes.Normal
            | FileAttributes.SparseFile
            | FileAttributes.Compressed
            | FileAttributes.Offline
            | FileAttributes.Encrypted
            | FileAttributes.Device
            | FileAttributes.IntegrityStream
            | FileAttributes.NoScrubData;

        SourceFile.NormalizePreservedAttributes(safe | excluded).ShouldBe(safe);
        SourceFile.NormalizePreservedAttributes(excluded).ShouldBe((FileAttributes)0);
    }

    /// <summary>
    /// Creates a new file cleanly when the replacement target does not yet exist.
    /// </summary>
    [Fact]
    public async Task TryWriteCreatesNewFileWhenTargetDoesNotExistAsync()
    {
        using var fixture = CliFixture.Create();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        string path = Path.Combine(fixture.Root, "Created.cs");
        File.Exists(path).ShouldBeFalse();

        bool written = await SourceFile.TryWriteAsync(
            path,
            "namespace Created;",
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            static () => true,
            cancellationToken);

        written.ShouldBeTrue();
        File.Exists(path).ShouldBeTrue();
        (await File.ReadAllTextAsync(path, cancellationToken)).ShouldBe("namespace Created;");
        Directory.GetFiles(fixture.Root, "*.tmp").ShouldBeEmpty();
    }

    /// <summary>
    /// Preserves the encoding byte-order mark even when writing empty text.
    /// </summary>
    [Fact]
    public async Task TryWritePreservesEncodingPreambleForEmptyTextAsync()
    {
        using var fixture = CliFixture.Create();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        string path = Path.Combine(fixture.Root, "EmptyBom.cs");

        bool written = await SourceFile.TryWriteAsync(
            path,
            string.Empty,
            Encoding.UTF8,
            static () => true,
            cancellationToken);

        written.ShouldBeTrue();
        (await File.ReadAllBytesAsync(path, cancellationToken)).ShouldBe(Encoding.UTF8.GetPreamble());
    }

    /// <summary>
    /// Cleans up the staged temporary file even after applying read-only mode 0444 when replacement is rejected.
    /// </summary>
    [Fact]
    public async Task TryWriteCleansUpReadOnlyStagedTempFileWhenCanReplaceRejectsAsync()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        using var fixture = CliFixture.Create();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        string path = Path.Combine(fixture.Root, "ReadOnly.cs");
        const UnixFileMode readOnlyMode = UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead;
        await File.WriteAllTextAsync(path, "original", cancellationToken);
        File.SetUnixFileMode(path, readOnlyMode);

        bool written = await SourceFile.TryWriteAsync(
            path,
            "replacement",
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            () =>
            {
                string staged = Directory.GetFiles(fixture.Root, "*.tmp").ShouldHaveSingleItem();
                if (!OperatingSystem.IsWindows())
                {
                    File.GetUnixFileMode(staged).ShouldBe(readOnlyMode);
                }

                File.ReadAllText(staged).ShouldBe("replacement");
                return false;
            },
            cancellationToken);

        written.ShouldBeFalse();
        (await File.ReadAllTextAsync(path, cancellationToken)).ShouldBe("original");
        File.GetUnixFileMode(path).ShouldBe(readOnlyMode);
        Directory.GetFiles(fixture.Root, "*.tmp").ShouldBeEmpty();
    }

    /// <summary>
    /// Does not follow a target symlink to capture permissions from the link target.
    /// </summary>
    [Fact]
    public async Task TryWriteDoesNotFollowSymlinkWhenCapturingMetadataAsync()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        using var fixture = CliFixture.Create();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        string realTarget = Path.Combine(fixture.Root, "RealTarget.cs");
        string symlinkPath = Path.Combine(fixture.Root, "Link.cs");
        const UnixFileMode executableMode =
            UnixFileMode.UserRead
            | UnixFileMode.UserWrite
            | UnixFileMode.UserExecute
            | UnixFileMode.GroupRead
            | UnixFileMode.GroupExecute
            | UnixFileMode.OtherRead
            | UnixFileMode.OtherExecute;
        await File.WriteAllTextAsync(realTarget, "real", cancellationToken);
        File.SetUnixFileMode(realTarget, executableMode);
        _ = File.CreateSymbolicLink(symlinkPath, realTarget);

        bool written = await SourceFile.TryWriteAsync(
            symlinkPath,
            "replacement",
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            () =>
            {
                string staged = Directory.GetFiles(fixture.Root, "*.tmp").ShouldHaveSingleItem();
                if (!OperatingSystem.IsWindows())
                {
                    (File.GetUnixFileMode(staged) & UnixFileMode.UserExecute).ShouldBe(UnixFileMode.None);
                }

                return false;
            },
            cancellationToken);

        written.ShouldBeFalse();
        (await File.ReadAllTextAsync(realTarget, cancellationToken)).ShouldBe("real");
        File.GetUnixFileMode(realTarget).ShouldBe(executableMode);
        Directory.GetFiles(fixture.Root, "*.tmp").ShouldBeEmpty();
    }

    /// <summary>
    /// Handles a dangling symlink target without failing metadata inspection and cleans up staged data on rejection.
    /// </summary>
    [Fact]
    public async Task TryWriteHandlesDanglingSymlinkWithoutFailingMetadataInspectionAsync()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        using var fixture = CliFixture.Create();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        string missingTarget = Path.Combine(fixture.Root, "MissingTarget.cs");
        string danglingLink = Path.Combine(fixture.Root, "DanglingLink.cs");
        _ = File.CreateSymbolicLink(danglingLink, missingTarget);

        bool written = await SourceFile.TryWriteAsync(
            danglingLink,
            "replacement",
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            static () => false,
            cancellationToken);

        written.ShouldBeFalse();
        File.Exists(missingTarget).ShouldBeFalse();
        Directory.GetFiles(fixture.Root, "*.tmp").ShouldBeEmpty();
    }

    /// <summary>
    /// Preserves custom Unix file permissions across an end-to-end migration apply.
    /// </summary>
    [Theory]
    [InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite)] // 0600
    [InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute)] // 0755
    [InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead)] // 0640
    [InlineData(UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead)] // 0444
    public async Task MigrationApplierPreservesCustomUnixPermissionsEndToEndAsync(UnixFileMode expectedMode)
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        using var fixture = CliFixture.Create();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        _ = Directory.CreateDirectory(Path.Combine(fixture.Root, ".git"));
        string project = fixture.WriteProject("Acme.App", "net10.0");
        string source = fixture.WriteSource("Acme.App", "Program.cs", "services.AddFrontComposerDebugOverlay();");
        File.SetUnixFileMode(source, expectedMode);
        File.GetUnixFileMode(source).ShouldBe(expectedMode);

        MigrationEdge edge = MigrationCatalog.Resolve("9.1.0", "9.2.0")!;
        MigrationPlan plan = await MigrationPlanner.PlanAsync(project, edge, cancellationToken);
        plan.FileEdits.Count.ShouldBe(1);

        MigrationResult result = await MigrationApplier.ApplyAsync(plan, cancellationToken);

        result.Applied.ShouldBeTrue();
        result.Summary.Changed.ShouldBe(1);
        result.Summary.Failed.ShouldBe(0);
        (await File.ReadAllTextAsync(source, cancellationToken)).ShouldBe("services.AddFrontComposerDevMode();");
        File.GetUnixFileMode(source).ShouldBe(expectedMode);
        Directory.GetFiles(Path.GetDirectoryName(source)!, "*.tmp").ShouldBeEmpty();
    }

    /// <summary>
    /// Observes cancellation before staging a replacement file.
    /// </summary>
    [Fact]
    public async Task TryWriteObservesCancellationBeforeWritingAsync()
    {
        using var fixture = CliFixture.Create();
        string path = Path.Combine(fixture.Root, "CanceledWrite.cs");
        CancellationToken cancellationToken = new(canceled: true);

        OperationCanceledException exception = await Should.ThrowAsync<OperationCanceledException>(
            () => SourceFile.TryWriteAsync(
                path,
                "content",
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
                static () => true,
                cancellationToken));

        exception.CancellationToken.ShouldBe(cancellationToken);
        File.Exists(path).ShouldBeFalse();
        Directory.GetFiles(fixture.Root, "*.tmp").ShouldBeEmpty();
    }

    /// <summary>
    /// Preserves standard BOM precedence for an exact 4-byte <c>FF FE 00 00</c> buffer as an empty UTF-32 LE file.
    /// </summary>
    [Fact]
    public async Task ReadAsyncResolvesExactFourByteUtf32LittleEndianBomByPrecedenceAsync()
    {
        byte[] bytes = [0xFF, 0xFE, 0x00, 0x00];
        Encoding detected = SourceFile.DetectEncoding(bytes);

        detected.CodePage.ShouldBe(12000);
        detected.GetPreamble().ShouldBe(bytes);

        using MemoryStream source = new(bytes);
        SourceFileContent result = await SourceFile.ReadAsync(source, bytes.Length, TestContext.Current.CancellationToken);

        result.Text.ShouldBe(string.Empty);
        result.Encoding.CodePage.ShouldBe(12000);
        result.Encoding.GetPreamble().ShouldBe(bytes);
    }

    /// <summary>
    /// Decodes valid UTF-32 LE payloads including ASCII, non-BMP, and Unicode scalar boundary values.
    /// </summary>
    [Fact]
    public async Task ReadAsyncDecodesValidUtf32LittleEndianPayloadsAsync()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        byte[] asciiBytes = [0xFF, 0xFE, 0x00, 0x00, 0x41, 0x00, 0x00, 0x00];
        using (MemoryStream source = new(asciiBytes))
        {
            SourceFileContent result = await SourceFile.ReadAsync(source, asciiBytes.Length, cancellationToken);
            result.Text.ShouldBe("A");
            result.Encoding.CodePage.ShouldBe(12000);
            result.Encoding.GetPreamble().ShouldBe([0xFF, 0xFE, 0x00, 0x00]);
        }

        byte[] nonBmpBytes = [0xFF, 0xFE, 0x00, 0x00, 0x00, 0xF6, 0x01, 0x00];
        using (MemoryStream source = new(nonBmpBytes))
        {
            SourceFileContent result = await SourceFile.ReadAsync(source, nonBmpBytes.Length, cancellationToken);
            result.Text.ShouldBe("\U0001F600");
            result.Encoding.CodePage.ShouldBe(12000);
        }

        byte[] scalarBoundaryBytes =
        [
            0xFF, 0xFE, 0x00, 0x00, // UTF-32 LE BOM
            0x00, 0x00, 0x00, 0x00, // U+0000
            0xFF, 0xD7, 0x00, 0x00, // U+D7FF (last scalar before surrogate block)
            0x00, 0xE0, 0x00, 0x00, // U+E000 (first scalar after surrogate block)
            0xFF, 0xFF, 0x10, 0x00, // U+10FFFF (maximum valid Unicode scalar)
        ];
        using (MemoryStream source = new(scalarBoundaryBytes))
        {
            SourceFileContent result = await SourceFile.ReadAsync(source, scalarBoundaryBytes.Length, cancellationToken);
            result.Text.ShouldBe("\0\uD7FF\uE000\U0010FFFF");
            result.Encoding.CodePage.ShouldBe(12000);
        }
    }

    /// <summary>
    /// Decodes UTF-32 BE BOM files with empty, ASCII, and non-BMP payloads.
    /// </summary>
    [Fact]
    public async Task ReadAsyncDecodesValidUtf32BigEndianPayloadsAsync()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        byte[] emptyBytes = [0x00, 0x00, 0xFE, 0xFF];
        using (MemoryStream source = new(emptyBytes))
        {
            SourceFileContent result = await SourceFile.ReadAsync(source, emptyBytes.Length, cancellationToken);
            result.Text.ShouldBe(string.Empty);
            result.Encoding.CodePage.ShouldBe(12001);
            result.Encoding.GetPreamble().ShouldBe(emptyBytes);
        }

        byte[] payloadBytes = [0x00, 0x00, 0xFE, 0xFF, 0x00, 0x00, 0x00, 0x41, 0x00, 0x01, 0xF6, 0x00];
        using (MemoryStream source = new(payloadBytes))
        {
            SourceFileContent result = await SourceFile.ReadAsync(source, payloadBytes.Length, cancellationToken);
            result.Text.ShouldBe("A\U0001F600");
            result.Encoding.CodePage.ShouldBe(12001);
            result.Encoding.GetPreamble().ShouldBe([0x00, 0x00, 0xFE, 0xFF]);
        }
    }

    /// <summary>
    /// Disambiguates UTF-16 LE files starting with U+0000 whose byte length is not a multiple of 4.
    /// </summary>
    [Fact]
    public async Task ReadAsyncDisambiguatesUtf16LittleEndianWithLeadingNullAndNonMultipleOfFourLengthAsync()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        byte[] sixByteUtf16Le = [0xFF, 0xFE, 0x00, 0x00, 0x41, 0x00];
        using (MemoryStream source = new(sixByteUtf16Le))
        {
            SourceFileContent result = await SourceFile.ReadAsync(source, sixByteUtf16Le.Length, cancellationToken);
            result.Text.ShouldBe("\0A");
            result.Encoding.CodePage.ShouldBe(Encoding.Unicode.CodePage);
            result.Encoding.GetPreamble().ShouldBe([0xFF, 0xFE]);
        }

        byte[] tenByteUtf16Le = [0xFF, 0xFE, 0x00, 0x00, 0x41, 0x00, 0x00, 0x00, 0x42, 0x00];
        using (MemoryStream source = new(tenByteUtf16Le))
        {
            SourceFileContent result = await SourceFile.ReadAsync(source, tenByteUtf16Le.Length, cancellationToken);
            result.Text.ShouldBe("\0A\0B");
            result.Encoding.CodePage.ShouldBe(Encoding.Unicode.CodePage);
            result.Encoding.GetPreamble().ShouldBe([0xFF, 0xFE]);
        }
    }

    /// <summary>
    /// Disambiguates multiple-of-4 UTF-16 LE files starting with U+0000 when any 32-bit unit exceeds U+10FFFF.
    /// </summary>
    [Fact]
    public async Task ReadAsyncDisambiguatesUtf16LittleEndianWithLeadingNullAndOutOfRangeUtf32UnitsAsync()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        // 0x00420041 > 0x10FFFF -> UTF-16 LE "\0AB"
        byte[] eightByteUtf16Le = [0xFF, 0xFE, 0x00, 0x00, 0x41, 0x00, 0x42, 0x00];
        using (MemoryStream source = new(eightByteUtf16Le))
        {
            SourceFileContent result = await SourceFile.ReadAsync(source, eightByteUtf16Le.Length, cancellationToken);
            result.Text.ShouldBe("\0AB");
            result.Encoding.CodePage.ShouldBe(Encoding.Unicode.CodePage);
            result.Encoding.GetPreamble().ShouldBe([0xFF, 0xFE]);
        }

        // First 4-byte unit (0x00000041) is a valid scalar, second (0x00430042) exceeds U+10FFFF -> UTF-16 LE "\0A\0BC"
        byte[] laterInvalidChunkUtf16Le = [0xFF, 0xFE, 0x00, 0x00, 0x41, 0x00, 0x00, 0x00, 0x42, 0x00, 0x43, 0x00];
        using (MemoryStream source = new(laterInvalidChunkUtf16Le))
        {
            SourceFileContent result = await SourceFile.ReadAsync(source, laterInvalidChunkUtf16Le.Length, cancellationToken);
            result.Text.ShouldBe("\0A\0BC");
            result.Encoding.CodePage.ShouldBe(Encoding.Unicode.CodePage);
        }

        // Exact scalar upper-bound + 1 (0x00110000) -> UTF-16 LE "\0\0\u0011"
        byte[] aboveMaxScalarUtf16Le = [0xFF, 0xFE, 0x00, 0x00, 0x00, 0x00, 0x11, 0x00];
        using (MemoryStream source = new(aboveMaxScalarUtf16Le))
        {
            SourceFileContent result = await SourceFile.ReadAsync(source, aboveMaxScalarUtf16Le.Length, cancellationToken);
            result.Text.ShouldBe("\0\0\u0011");
            result.Encoding.CodePage.ShouldBe(Encoding.Unicode.CodePage);
        }

        // Valid UTF-16 LE surrogate pair after U+0000 (0xDE00D83D > 0x10FFFF as UTF-32 LE) -> UTF-16 LE "\0\U0001F600"
        byte[] utf16SurrogatePairAfterNull = [0xFF, 0xFE, 0x00, 0x00, 0x3D, 0xD8, 0x00, 0xDE];
        using (MemoryStream source = new(utf16SurrogatePairAfterNull))
        {
            SourceFileContent result = await SourceFile.ReadAsync(source, utf16SurrogatePairAfterNull.Length, cancellationToken);
            result.Text.ShouldBe("\0\U0001F600");
            result.Encoding.CodePage.ShouldBe(Encoding.Unicode.CodePage);
        }
    }

    /// <summary>
    /// Falls back to UTF-16 LE when a buffer starting with <c>FF FE 00 00</c> contains UTF-32 surrogate code units.
    /// </summary>
    [Fact]
    public async Task ReadAsyncFallsBackToUtf16LittleEndianForUtf32SurrogateValuesAsync()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        byte[] highSurrogateUnit = [0xFF, 0xFE, 0x00, 0x00, 0x00, 0xD8, 0x00, 0x00];
        SourceFile.DetectEncoding(highSurrogateUnit).CodePage.ShouldBe(Encoding.Unicode.CodePage);
        using (MemoryStream source = new(highSurrogateUnit))
        {
            SourceFileContent result = await SourceFile.ReadAsync(source, highSurrogateUnit.Length, cancellationToken);
            result.Encoding.CodePage.ShouldBe(Encoding.Unicode.CodePage);
            result.Encoding.GetPreamble().ShouldBe([0xFF, 0xFE]);
        }

        byte[] lowSurrogateUnit = [0xFF, 0xFE, 0x00, 0x00, 0xFF, 0xDF, 0x00, 0x00];
        SourceFile.DetectEncoding(lowSurrogateUnit).CodePage.ShouldBe(Encoding.Unicode.CodePage);
        using (MemoryStream source = new(lowSurrogateUnit))
        {
            SourceFileContent result = await SourceFile.ReadAsync(source, lowSurrogateUnit.Length, cancellationToken);
            result.Encoding.CodePage.ShouldBe(Encoding.Unicode.CodePage);
            result.Encoding.GetPreamble().ShouldBe([0xFF, 0xFE]);
        }
    }

    /// <summary>
    /// Preserves standard detection for UTF-16 LE, UTF-16 BE, UTF-8 with BOM, and strict UTF-8 without BOM.
    /// </summary>
    [Fact]
    public async Task ReadAsyncPreservesStandardUtf16AndUtf8DetectionAsync()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        byte[] utf16Le = [0xFF, 0xFE, 0x41, 0x00];
        using (MemoryStream source = new(utf16Le))
        {
            SourceFileContent result = await SourceFile.ReadAsync(source, utf16Le.Length, cancellationToken);
            result.Text.ShouldBe("A");
            result.Encoding.CodePage.ShouldBe(Encoding.Unicode.CodePage);
            result.Encoding.GetPreamble().ShouldBe([0xFF, 0xFE]);
        }

        byte[] utf16Be = [0xFE, 0xFF, 0x00, 0x41];
        using (MemoryStream source = new(utf16Be))
        {
            SourceFileContent result = await SourceFile.ReadAsync(source, utf16Be.Length, cancellationToken);
            result.Text.ShouldBe("A");
            result.Encoding.CodePage.ShouldBe(Encoding.BigEndianUnicode.CodePage);
            result.Encoding.GetPreamble().ShouldBe([0xFE, 0xFF]);
        }

        byte[] utf8Bom = [0xEF, 0xBB, 0xBF, 0x41];
        using (MemoryStream source = new(utf8Bom))
        {
            SourceFileContent result = await SourceFile.ReadAsync(source, utf8Bom.Length, cancellationToken);
            result.Text.ShouldBe("A");
            result.Encoding.CodePage.ShouldBe(Encoding.UTF8.CodePage);
            result.Encoding.GetPreamble().ShouldBe([0xEF, 0xBB, 0xBF]);
        }

        byte[] utf8NoBom = [0x41];
        using (MemoryStream source = new(utf8NoBom))
        {
            SourceFileContent result = await SourceFile.ReadAsync(source, utf8NoBom.Length, cancellationToken);
            result.Text.ShouldBe("A");
            result.Encoding.CodePage.ShouldBe(Encoding.UTF8.CodePage);
            result.Encoding.GetPreamble().ShouldBeEmpty();
        }

        byte[] invalidUtf8 = [0xFF];
        using (MemoryStream source = new(invalidUtf8))
        {
            _ = await Should.ThrowAsync<DecoderFallbackException>(
                () => SourceFile.ReadAsync(source, invalidUtf8.Length, cancellationToken));
        }
    }

    /// <summary>
    /// Preserves exact bytes and detected encoding across <see cref="SourceFile.ReadAsync(string, CancellationToken)"/>
    /// and <see cref="SourceFile.TryWriteAsync"/> round-trips for UTF-32 and disambiguated UTF-16 LE files.
    /// </summary>
    [Theory]
    [InlineData("EmptyUtf32Le.cs", new byte[] { 0xFF, 0xFE, 0x00, 0x00 }, 12000, "")]
    [InlineData("Utf32LeAsciiAndEmoji.cs", new byte[] { 0xFF, 0xFE, 0x00, 0x00, 0x41, 0x00, 0x00, 0x00, 0x00, 0xF6, 0x01, 0x00 }, 12000, "A\U0001F600")]
    [InlineData("Utf32BeAscii.cs", new byte[] { 0x00, 0x00, 0xFE, 0xFF, 0x00, 0x00, 0x00, 0x41 }, 12001, "A")]
    [InlineData("Utf16LeLeadingNullSixBytes.cs", new byte[] { 0xFF, 0xFE, 0x00, 0x00, 0x41, 0x00 }, 1200, "\0A")]
    [InlineData("Utf16LeLeadingNullEightBytes.cs", new byte[] { 0xFF, 0xFE, 0x00, 0x00, 0x41, 0x00, 0x42, 0x00 }, 1200, "\0AB")]
    [InlineData("Utf16LeLeadingNullSurrogatePair.cs", new byte[] { 0xFF, 0xFE, 0x00, 0x00, 0x3D, 0xD8, 0x00, 0xDE }, 1200, "\0\U0001F600")]
    public async Task ReadAndTryWriteRoundTripPreservesDetectedEncodingAndBytesAsync(
        string fileName,
        byte[] originalBytes,
        int expectedCodePage,
        string expectedText)
    {
        using var fixture = CliFixture.Create();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        string path = Path.Combine(fixture.Root, fileName);
        await File.WriteAllBytesAsync(path, originalBytes, cancellationToken);

        SourceFileContent read = await SourceFile.ReadAsync(path, cancellationToken);
        read.Encoding.CodePage.ShouldBe(expectedCodePage);
        read.Text.ShouldBe(expectedText);

        bool written = await SourceFile.TryWriteAsync(
            path,
            read.Text,
            read.Encoding,
            static () => true,
            cancellationToken);

        written.ShouldBeTrue();
        byte[] persistedBytes = await File.ReadAllBytesAsync(path, cancellationToken);
        persistedBytes.ShouldBe(originalBytes);

        SourceFileContent reread = await SourceFile.ReadAsync(path, cancellationToken);
        reread.Encoding.CodePage.ShouldBe(expectedCodePage);
        reread.Encoding.GetPreamble().ShouldBe(read.Encoding.GetPreamble());
        reread.Text.ShouldBe(expectedText);
    }
}
