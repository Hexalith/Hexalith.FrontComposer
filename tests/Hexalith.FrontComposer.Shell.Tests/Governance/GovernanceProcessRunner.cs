using System.Diagnostics;
using System.Text;

namespace Hexalith.FrontComposer.Shell.Tests.Governance;

/// <summary>
/// Runs a redirected governance child process within one deadline that includes pipe drainage.
/// </summary>
internal static class GovernanceProcessRunner
{
    private static readonly TimeSpan CleanupGrace = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Runs the configured process, capturing standard output and standard error separately.
    /// </summary>
    /// <param name="startInfo">The fully configured process start information.</param>
    /// <param name="deadline">The maximum duration for process exit and redirected pipe drainage.</param>
    /// <param name="cancellationToken">The caller cancellation token.</param>
    /// <returns>The process exit code and the two redirected output streams.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="deadline"/> is not positive.</exception>
    /// <exception cref="TimeoutException">Thrown after the process tree is terminated and its output is drained on deadline expiry.</exception>
    /// <exception cref="OperationCanceledException">Thrown after the process tree is terminated and its output is drained on caller cancellation.</exception>
    internal static Task<(int ExitCode, string StandardOutput, string StandardError)> RunAsync(
        ProcessStartInfo startInfo,
        TimeSpan deadline,
        CancellationToken cancellationToken)
    {
        // Caller cancellation must surface as a faulted OperationCanceledException that still
        // carries the drained child output. Letting RunCoreAsync's task cancel directly would
        // discard that message, so the cancellation signal is relayed through this source.
        TaskCompletionSource<(int ExitCode, string StandardOutput, string StandardError)> completion = new(
            TaskCreationOptions.RunContinuationsAsynchronously);
        _ = TransferCompletionAsync(
            RunCoreAsync(startInfo, deadline, cancellationToken),
            completion);
        return completion.Task;
    }

    private static async Task<(int ExitCode, string StandardOutput, string StandardError)> RunCoreAsync(
        ProcessStartInfo startInfo,
        TimeSpan deadline,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(startInfo);
        if (deadline <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(deadline), deadline, "The process deadline must be positive.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        startInfo.UseShellExecute = false;
        startInfo.RedirectStandardOutput = true;
        startInfo.RedirectStandardError = true;

        using Process process = new() { StartInfo = startInfo };
        if (!process.Start())
        {
            throw new InvalidOperationException($"Failed to start {startInfo.FileName}.");
        }

        // Process.Close does not own readers once StandardOutput and StandardError are accessed.
        using StreamReader outputReader = process.StandardOutput;
        using StreamReader errorReader = process.StandardError;
        StringBuilder capturedOutput = new();
        StringBuilder capturedError = new();
        Task standardOutput = CapturePipeAsync(outputReader, capturedOutput);
        Task standardError = CapturePipeAsync(errorReader, capturedError);
        Task drainage = Task.WhenAll(standardOutput, standardError);
        Task completion = Task.WhenAll(process.WaitForExitAsync(CancellationToken.None), drainage);

        // On deadline or cancellation this task may outlive its process when a detached writer
        // retains a pipe. Observe post-disposal faults so they cannot escape the governing error.
        _ = completion.ContinueWith(
            static abandoned => _ = abandoned.Exception,
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
        try
        {
            await completion.WaitAsync(deadline, cancellationToken).ConfigureAwait(false);
            return (process.ExitCode, ReadCapturedOutput(capturedOutput), ReadCapturedOutput(capturedError));
        }
        catch (TimeoutException exception)
        {
            (string output, string cleanupFailure) = await TerminateAndDrainAsync(
                process,
                drainage,
                capturedOutput,
                capturedError).ConfigureAwait(false);
            if (cancellationToken.IsCancellationRequested)
            {
                throw new CallerCancellationSignalException(
                    $"{FormatCommand(startInfo)} was canceled by the caller."
                    + FormatFailureDetails(output, cleanupFailure),
                    exception,
                    cancellationToken);
            }

            throw new TimeoutException(
                $"{FormatCommand(startInfo)} exceeded the {deadline.TotalSeconds:F3}-second governance bound."
                + FormatFailureDetails(output, cleanupFailure),
                exception);
        }
        catch (OperationCanceledException exception) when (cancellationToken.IsCancellationRequested)
        {
            (string output, string cleanupFailure) = await TerminateAndDrainAsync(
                process,
                drainage,
                capturedOutput,
                capturedError).ConfigureAwait(false);
            throw new CallerCancellationSignalException(
                $"{FormatCommand(startInfo)} was canceled by the caller."
                + FormatFailureDetails(output, cleanupFailure),
                exception,
                cancellationToken);
        }
        catch
        {
            _ = await TerminateAndDrainAsync(process, drainage, capturedOutput, capturedError).ConfigureAwait(false);
            throw;
        }
    }

    private static async Task TransferCompletionAsync(
        Task<(int ExitCode, string StandardOutput, string StandardError)> run,
        TaskCompletionSource<(int ExitCode, string StandardOutput, string StandardError)> completion)
    {
        try
        {
            completion.SetResult(await run.ConfigureAwait(false));
        }
        catch (CallerCancellationSignalException exception)
        {
            completion.SetException(new OperationCanceledException(
                exception.Message,
                exception.InnerException,
                exception.CancellationToken));
        }
        catch (Exception exception)
        {
            completion.SetException(exception);
        }
    }

    private static async Task CapturePipeAsync(StreamReader reader, StringBuilder captured)
    {
        // Capture every chunk as it arrives. ReadToEndAsync exposes nothing from a pipe whose
        // writer is still open when the cleanup grace expires.
        char[] buffer = new char[4096];
        int read;
        while ((read = await reader.ReadAsync(buffer.AsMemory(), CancellationToken.None).ConfigureAwait(false)) != 0)
        {
            lock (captured)
            {
                _ = captured.Append(buffer, 0, read);
            }
        }
    }

    private static string ReadCapturedOutput(StringBuilder captured)
    {
        lock (captured)
        {
            return captured.ToString();
        }
    }

    private static async Task<(string Output, string CleanupFailure)> TerminateAndDrainAsync(
        Process process,
        Task drainage,
        StringBuilder capturedOutput,
        StringBuilder capturedError)
    {
        List<string> cleanupFailures = [];
        using CancellationTokenSource cleanupDeadline = new(CleanupGrace);
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (InvalidOperationException)
        {
            // The process exited between HasExited and Kill. The governing timeout or
            // cancellation remains authoritative, and the pipes are still drained below.
        }
        catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
        {
            cleanupFailures.Add($"process-tree termination failed: {exception.Message}");
        }

        try
        {
            await process.WaitForExitAsync(cleanupDeadline.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cleanupDeadline.IsCancellationRequested)
        {
            cleanupFailures.Add(
                $"process exit observation exceeded the {CleanupGrace.TotalSeconds:F0}-second cleanup bound");
        }
        catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
        {
            cleanupFailures.Add($"process exit observation failed: {exception.Message}");
        }

        try
        {
            await drainage.WaitAsync(cleanupDeadline.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cleanupDeadline.IsCancellationRequested)
        {
            cleanupFailures.Add(
                $"redirected pipe drainage exceeded the {CleanupGrace.TotalSeconds:F0}-second cleanup bound");
        }
        catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
        {
            cleanupFailures.Add($"redirected pipe drainage failed: {exception.Message}");
        }

        return (
            ReadCapturedOutput(capturedOutput) + ReadCapturedOutput(capturedError),
            string.Join("; ", cleanupFailures));
    }

    private static string FormatCommand(ProcessStartInfo startInfo)
        => string.Join(' ', new[] { startInfo.FileName }.Concat(startInfo.ArgumentList));

    private static string FormatFailureDetails(string output, string cleanupFailure)
    {
        StringBuilder details = new();
        if (!string.IsNullOrEmpty(output))
        {
            _ = details.AppendLine().AppendLine("Captured output:").Append(output);
        }

        if (!string.IsNullOrEmpty(cleanupFailure))
        {
            _ = details.AppendLine().Append("Cleanup diagnostics: ").Append(cleanupFailure);
        }

        return details.ToString();
    }

    private sealed class CallerCancellationSignalException(
        string message,
        Exception innerException,
        CancellationToken cancellationToken)
        : Exception(message, innerException)
    {
        internal CancellationToken CancellationToken { get; } = cancellationToken;
    }
}
