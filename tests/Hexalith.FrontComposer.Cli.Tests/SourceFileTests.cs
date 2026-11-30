using Shouldly;

using Xunit;

namespace Hexalith.FrontComposer.Cli.Tests;

/// <summary>
/// Tests the byte limit for reading migration sources.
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
}
