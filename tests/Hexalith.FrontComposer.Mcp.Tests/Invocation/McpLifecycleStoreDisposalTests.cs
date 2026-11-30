using System.Security.Claims;

using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Mcp.Invocation;

using Microsoft.Extensions.Options;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Pins the store's short disposal exception name and idempotent disposal.
/// </summary>
public sealed class McpLifecycleStoreDisposalTests {
    private static readonly FrontComposerMcpAgentContext Reader = new(
        "tenant-a",
        "agent-a",
        new ClaimsPrincipal(new ClaimsIdentity("test")));

    [Fact]
    public void TrackAcknowledged_AfterDispose_ThrowsObjectDisposedException() {
        FrontComposerMcpLifecycleStore store = CreateStore();
        store.Dispose();

        ObjectDisposedException disposed = Should.Throw<ObjectDisposedException>(
            () => store.TrackAcknowledged(null!, null!, null!, null!, null!, new CancellationToken(canceled: true)));
        disposed.ObjectName.ShouldBe(nameof(FrontComposerMcpLifecycleStore));
    }

    [Fact]
    public void TryRecordObservedTransition_AfterDispose_ThrowsObjectDisposedException() {
        FrontComposerMcpLifecycleStore store = CreateStore();
        store.Dispose();

        ObjectDisposedException disposed = Should.Throw<ObjectDisposedException>(
            () => store.TryRecordObservedTransition(new CommandLifecycleTransition(
                "01JBX0000000000000000000AB",
                CommandLifecycleState.Idle,
                CommandLifecycleState.Submitting,
                null,
                DateTimeOffset.UnixEpoch,
                DateTimeOffset.UnixEpoch,
                false)));
        disposed.ObjectName.ShouldBe(nameof(FrontComposerMcpLifecycleStore));
    }

    [Fact]
    public void TryReadSnapshot_AfterDispose_ThrowsObjectDisposedException() {
        FrontComposerMcpLifecycleStore store = CreateStore();
        store.Dispose();

        ObjectDisposedException disposed = Should.Throw<ObjectDisposedException>(
            () => store.TryReadSnapshot(
                "01JBX0000000000000000000AB",
                Reader,
                new FrontComposerMcpOptions(),
                out _,
                out _));
        disposed.ObjectName.ShouldBe(nameof(FrontComposerMcpLifecycleStore));
        disposed.Message.ShouldBe(new ObjectDisposedException(nameof(FrontComposerMcpLifecycleStore)).Message);
    }

    [Fact]
    public void TryReadSnapshot_BeforeDispose_DoesNotThrowAndReportsUnknownHandle() {
        using FrontComposerMcpLifecycleStore store = CreateStore();

        bool known = store.TryReadSnapshot(
            "01JBX0000000000000000000AB",
            Reader,
            new FrontComposerMcpOptions(),
            out _,
            out _);

        known.ShouldBeFalse("an unknown handle is a miss, not a disposal failure.");
    }

    [Fact]
    public void Dispose_CalledTwice_IsIdempotent() {
        FrontComposerMcpLifecycleStore store = CreateStore();

        store.Dispose();
        Should.NotThrow(store.Dispose);

        // Idempotent Dispose must not reopen the store: a post-dispose read still fails closed.
        _ = Should.Throw<ObjectDisposedException>(
            () => store.TryReadSnapshot(
                "01JBX0000000000000000000AB",
                Reader,
                new FrontComposerMcpOptions(),
                out _,
                out _));
    }

    private static FrontComposerMcpLifecycleStore CreateStore()
        => new(Options.Create(new FrontComposerMcpOptions()));
}
