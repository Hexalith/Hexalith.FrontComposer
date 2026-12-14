using Hexalith.FrontComposer.Contracts.Rendering;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Hexalith.FrontComposer.Shell.Services;

/// <summary>
/// Story 2-2 Decision D37 — enforces the "at most one Inline popover open at a time per circuit"
/// invariant. When a renderer opens its popover, the registry asks any currently-open popover to close.
/// Registered as <c>Scoped</c> so each Blazor circuit gets its own instance.
/// </summary>
public sealed partial class InlinePopoverRegistry : IDisposable {
    private readonly TaskCompletionSource _teardown = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly object _gate = new();
    private readonly ILogger<InlinePopoverRegistry> _logger;
    // Blazor owns the renderer lifetime, including removal while a popover is open.
    private WeakReference<IInlinePopover>? _currentlyOpen;

    /// <summary>Creates an inline popover registry without logging.</summary>
    public InlinePopoverRegistry()
        : this(null)
    {
    }

    /// <summary>Creates an inline popover registry with optional diagnostics.</summary>
    /// <param name="logger">The logger for best-effort close failures.</param>
    internal InlinePopoverRegistry(ILogger<InlinePopoverRegistry>? logger)
    {
        _logger = logger ?? NullLogger<InlinePopoverRegistry>.Instance;
    }

    /// <summary>Releases pending close waits when the circuit scope is disposed.</summary>
    public void Dispose()
    {
        lock (_gate)
        {
            _currentlyOpen = null;
            _ = _teardown.TrySetCanceled();
        }
    }

    /// <summary>
    /// Records <paramref name="popover"/> as the newly-open popover after closing any previously
    /// open one.
    /// </summary>
    /// <exception cref="OperationCanceledException">The circuit was disposed or the previous close was canceled.</exception>
    public async Task OpenAsync(IInlinePopover popover) {
        ArgumentNullException.ThrowIfNull(popover);

        IInlinePopover? previous = null;
        lock (_gate) {
            if (_teardown.Task.IsCanceled)
            {
                throw new OperationCanceledException();
            }

            _ = _currentlyOpen?.TryGetTarget(out previous);
            _currentlyOpen = new WeakReference<IInlinePopover>(popover);
        }

        if (previous is not null && !ReferenceEquals(previous, popover)) {
            try {
                Task close = previous.ClosePopoverAsync();
                if (!close.IsCompleted && await Task.WhenAny(close, _teardown.Task).ConfigureAwait(false) == _teardown.Task)
                {
                    // The legacy close has no token. Observe a late fault without rooting
                    // the circuit's execution context while the component finishes.
                    using (ExecutionContext.SuppressFlow())
                    {
                        _ = close.ContinueWith(static task => { _ = task.Exception; },
                            CancellationToken.None,
                            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                            TaskScheduler.Default);
                    }

                    throw new OperationCanceledException();
                }

                await close.ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is not OperationCanceledException && !ExceptionGuard.IsFatal(exception)) {
                try {
                    LogStalePopoverCloseFailed(_logger);
                }
                catch (Exception loggingException) when (!ExceptionGuard.IsFatal(loggingException)) {
                    // The new popover can open even if the logging provider fails.
                }
            }
        }

        if (_teardown.Task.IsCanceled)
        {
            throw new OperationCanceledException();
        }
    }

    /// <summary>Dismisses the current reconnectable popover, if any, for circuit recovery.</summary>
    /// <returns>Whether an open popover was dismissed.</returns>
    internal async Task<bool> DismissOnReconnectAsync() {
        WeakReference<IInlinePopover>? registration;
        IReconnectableInlinePopover popover;
        lock (_gate) {
            registration = _currentlyOpen;
            if (registration?.TryGetTarget(out IInlinePopover? current) != true
                || current is not IReconnectableInlinePopover reconnectable) {
                return false;
            }

            popover = reconnectable;
        }

        bool dismissed = await popover.DismissOnReconnectAsync().ConfigureAwait(false);
        lock (_gate) {
            if (ReferenceEquals(_currentlyOpen, registration)) {
                _currentlyOpen = null;
            }
        }

        return dismissed;
    }

    /// <summary>Marks <paramref name="popover"/> as no longer the currently-open popover.</summary>
    public void Released(IInlinePopover popover) {
        lock (_gate) {
            if (_currentlyOpen?.TryGetTarget(out IInlinePopover? current) == true && ReferenceEquals(current, popover)) {
                _currentlyOpen = null;
            }
        }
    }

    [LoggerMessage(EventId = 5858, EventName = "InlinePopoverStaleCloseFailed", Level = LogLevel.Warning,
        Message = "Could not close the previous inline popover. The new popover can still open.")]
    private static partial void LogStalePopoverCloseFailed(ILogger logger);
}
