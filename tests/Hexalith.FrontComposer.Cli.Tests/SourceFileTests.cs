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
}
