using System.Runtime.InteropServices;

namespace Hexalith.FrontComposer.Cli;

/// <summary>
/// Coordinates process cancellation across <see cref="PosixSignal.SIGTERM"/>, <see cref="PosixSignal.SIGINT"/>,
/// and <see cref="Console.CancelKeyPress"/> so the first signal requests graceful cancellation and any subsequent
/// signal restores default immediate OS termination.
/// </summary>
internal sealed class ProcessCancellationScope : IDisposable
{
    private readonly CancellationTokenSource _cancellation;
    private readonly Action<ConsoleCancelEventHandler> _unsubscribeCancelKeyPress;
    private readonly ConsoleCancelEventHandler _cancelKeyPressHandler;
    private IDisposable? _sigTermRegistration;
    private IDisposable? _sigIntRegistration;
    private bool _cancelKeyPressSubscribed;
    private int _cancelRequested;
    private int _disposed;

    private ProcessCancellationScope(
        CancellationTokenSource cancellation,
        Action<ConsoleCancelEventHandler> unsubscribeCancelKeyPress)
    {
        _cancellation = cancellation;
        _unsubscribeCancelKeyPress = unsubscribeCancelKeyPress;
        _cancelKeyPressHandler = HandleCancelKeyPress;
    }

    /// <summary>
    /// Gets a value indicating whether a <see cref="PosixSignal.SIGTERM"/> registration is active.
    /// </summary>
    internal bool HasSigTermRegistration => _sigTermRegistration is not null;

    /// <summary>
    /// Gets a value indicating whether a <see cref="PosixSignal.SIGINT"/> registration is active.
    /// </summary>
    internal bool HasSigIntRegistration => _sigIntRegistration is not null;

    /// <summary>
    /// Gets a value indicating whether <see cref="Console.CancelKeyPress"/> was subscribed as a fallback.
    /// </summary>
    internal bool HasCancelKeyPressSubscription => _cancelKeyPressSubscribed;

    /// <summary>
    /// Registers process cancellation signal handlers bound to <paramref name="cancellation"/>.
    /// </summary>
    /// <param name="cancellation">The cancellation token source to cancel on the first termination signal.</param>
    /// <returns>A disposable scope that unregisters all installed signal handlers.</returns>
    public static ProcessCancellationScope Register(CancellationTokenSource cancellation)
        => Register(
            cancellation,
            static (signal, handler) => PosixSignalRegistration.Create(signal, handler),
            static handler => Console.CancelKeyPress += handler,
            static handler => Console.CancelKeyPress -= handler);

    /// <summary>
    /// Registers process cancellation signal handlers using injectable registration callbacks for deterministic testing.
    /// </summary>
    /// <param name="cancellation">The cancellation token source to cancel on the first termination signal.</param>
    /// <param name="registerPosixSignal">Factory that creates a POSIX signal registration for a signal and handler.</param>
    /// <param name="subscribeCancelKeyPress">Callback that subscribes a <see cref="ConsoleCancelEventHandler"/>.</param>
    /// <param name="unsubscribeCancelKeyPress">Callback that unsubscribes a <see cref="ConsoleCancelEventHandler"/>.</param>
    /// <returns>A disposable scope that unregisters all installed signal handlers.</returns>
    internal static ProcessCancellationScope Register(
        CancellationTokenSource cancellation,
        Func<PosixSignal, Action<PosixSignalContext>, IDisposable> registerPosixSignal,
        Action<ConsoleCancelEventHandler> subscribeCancelKeyPress,
        Action<ConsoleCancelEventHandler> unsubscribeCancelKeyPress)
    {
        ArgumentNullException.ThrowIfNull(cancellation);
        ArgumentNullException.ThrowIfNull(registerPosixSignal);
        ArgumentNullException.ThrowIfNull(subscribeCancelKeyPress);
        ArgumentNullException.ThrowIfNull(unsubscribeCancelKeyPress);

        ProcessCancellationScope scope = new(cancellation, unsubscribeCancelKeyPress);
        try
        {
            scope._sigTermRegistration = TryRegisterPosixSignal(
                PosixSignal.SIGTERM,
                scope.HandlePosixSignal,
                registerPosixSignal);
            scope._sigIntRegistration = TryRegisterPosixSignal(
                PosixSignal.SIGINT,
                scope.HandlePosixSignal,
                registerPosixSignal);

            // PosixSignal.SIGINT handles Ctrl+C on Windows and SIGINT/Ctrl+C on Unix.
            // Subscribe Console.CancelKeyPress only when SIGINT registration is unavailable on the
            // current platform so a single Ctrl+C/SIGINT is never dispatched or counted twice.
            if (scope._sigIntRegistration is null)
            {
                try
                {
                    subscribeCancelKeyPress(scope._cancelKeyPressHandler);
                    scope._cancelKeyPressSubscribed = true;
                }
                catch (PlatformNotSupportedException)
                {
                    // Host platform does not support console cancel-key events.
                }
            }

            return scope;
        }
        catch
        {
            scope.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Handles a POSIX termination signal, cancelling gracefully on the first signal and allowing
    /// immediate default OS termination on subsequent signals.
    /// </summary>
    /// <param name="context">The POSIX signal context provided by the runtime.</param>
    internal void HandlePosixSignal(PosixSignalContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Cancel = RequestGracefulCancellation();
    }

    /// <summary>
    /// Handles a <see cref="Console.CancelKeyPress"/> event, cancelling gracefully on the first signal
    /// and allowing immediate default OS termination on subsequent signals.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="eventArgs">The cancel-key event arguments.</param>
    internal void HandleCancelKeyPress(object? sender, ConsoleCancelEventArgs eventArgs)
    {
        ArgumentNullException.ThrowIfNull(eventArgs);
        eventArgs.Cancel = RequestGracefulCancellation();
    }

    /// <summary>
    /// Requests graceful cancellation on the first invocation and returns <see langword="false"/> on subsequent invocations.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> if default OS signal termination should be suppressed for graceful cancellation;
    /// otherwise <see langword="false"/> to allow immediate default termination.
    /// </returns>
    internal bool RequestGracefulCancellation()
    {
        if (Interlocked.CompareExchange(ref _cancelRequested, 1, 0) != 0)
        {
            return false;
        }

        try
        {
            _cancellation.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // Race: the CTS may already have been disposed while shutdown was finishing.
            // Treat as already-cancelled so the signal handler never throws on the signal thread.
        }

        return true;
    }

    /// <summary>
    /// Disposes all registered POSIX signal handles and unsubscribes <see cref="Console.CancelKeyPress"/> if subscribed.
    /// </summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        try
        {
            _sigIntRegistration?.Dispose();
        }
        finally
        {
            _sigIntRegistration = null;
            try
            {
                _sigTermRegistration?.Dispose();
            }
            finally
            {
                _sigTermRegistration = null;
                if (_cancelKeyPressSubscribed)
                {
                    _cancelKeyPressSubscribed = false;
                    _unsubscribeCancelKeyPress(_cancelKeyPressHandler);
                }
            }
        }
    }

    private static IDisposable? TryRegisterPosixSignal(
        PosixSignal signal,
        Action<PosixSignalContext> handler,
        Func<PosixSignal, Action<PosixSignalContext>, IDisposable> registerPosixSignal)
    {
        try
        {
            return registerPosixSignal(signal, handler);
        }
        catch (PlatformNotSupportedException)
        {
            return null;
        }
    }
}
