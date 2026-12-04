using System.Net;

namespace Hexalith.FrontComposer.Shell.Tests.Infrastructure.EventStore;

/// <summary>An accepted response body whose serialization never finishes until canceled.</summary>
internal sealed class StallingAcceptedContent : HttpContent {
    /// <summary>Signals that the optional body read began.</summary>
    public TaskCompletionSource<object> ReadAttempted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Gets the cancellation token used for the optional body read.</summary>
    public CancellationToken ObservedToken { get; private set; }

    /// <inheritdoc />
    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
        => SerializeToStreamAsync(stream, context, CancellationToken.None);

    /// <inheritdoc />
    protected override bool TryComputeLength(out long length) {
        length = 0;
        return false;
    }

    /// <inheritdoc />
    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context, CancellationToken cancellationToken) {
        ObservedToken = cancellationToken;
        ReadAttempted.TrySetResult(new object());
        TaskCompletionSource pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _ = cancellationToken.Register(() => pending.TrySetCanceled(cancellationToken));
        return pending.Task;
    }
}
