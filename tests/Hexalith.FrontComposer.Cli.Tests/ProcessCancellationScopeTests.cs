using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

using Shouldly;

using Xunit;

namespace Hexalith.FrontComposer.Cli.Tests;

/// <summary>
/// Unit and subprocess tests for <see cref="ProcessCancellationScope"/> POSIX and console cancellation handling.
/// </summary>
public sealed class ProcessCancellationScopeTests
{
    private static readonly TimeSpan SubprocessTimeout = TimeSpan.FromSeconds(20);

    /// <summary>
    /// Verifies that the first <c>SIGTERM</c> suppresses default termination and cancels the token,
    /// while a second <c>SIGTERM</c> restores immediate default OS termination.
    /// </summary>
    [Fact]
    public void FirstSigTermRequestsGracefulCancellationAndSecondRestoresDefaultTermination()
    {
        using CancellationTokenSource cancellation = new();
        Dictionary<PosixSignal, Action<PosixSignalContext>> handlers = [];
        Dictionary<PosixSignal, TrackingDisposable> registrations = [];
        int cancelKeyPressSubscribeCount = 0;
        int cancelKeyPressUnsubscribeCount = 0;

        using (ProcessCancellationScope scope = ProcessCancellationScope.Register(
            cancellation,
            (signal, handler) =>
            {
                handlers[signal] = handler;
                TrackingDisposable registration = new();
                registrations[signal] = registration;
                return registration;
            },
            _ => cancelKeyPressSubscribeCount++,
            _ => cancelKeyPressUnsubscribeCount++))
        {
            scope.HasSigTermRegistration.ShouldBeTrue();
            scope.HasSigIntRegistration.ShouldBeTrue();
            scope.HasCancelKeyPressSubscription.ShouldBeFalse();
            cancelKeyPressSubscribeCount.ShouldBe(0);
            handlers.Keys.ShouldContain(PosixSignal.SIGTERM);
            handlers.Keys.ShouldContain(PosixSignal.SIGINT);

            PosixSignalContext first = new(PosixSignal.SIGTERM);
            handlers[PosixSignal.SIGTERM](first);

            first.Cancel.ShouldBeTrue();
            cancellation.IsCancellationRequested.ShouldBeTrue();

            PosixSignalContext second = new(PosixSignal.SIGTERM);
            handlers[PosixSignal.SIGTERM](second);

            second.Cancel.ShouldBeFalse();
        }

        registrations[PosixSignal.SIGTERM].DisposeCount.ShouldBe(1);
        registrations[PosixSignal.SIGINT].DisposeCount.ShouldBe(1);
        cancelKeyPressUnsubscribeCount.ShouldBe(0);
    }

    /// <summary>
    /// Verifies that the first <c>SIGINT</c> suppresses default termination and cancels the token,
    /// while a second <c>SIGINT</c> restores immediate default OS termination.
    /// </summary>
    [Fact]
    public void FirstSigIntRequestsGracefulCancellationAndSecondRestoresDefaultTermination()
    {
        using CancellationTokenSource cancellation = new();
        Dictionary<PosixSignal, Action<PosixSignalContext>> handlers = [];

        using ProcessCancellationScope scope = ProcessCancellationScope.Register(
            cancellation,
            (signal, handler) =>
            {
                handlers[signal] = handler;
                return new TrackingDisposable();
            },
            static _ => { },
            static _ => { });

        PosixSignalContext first = new(PosixSignal.SIGINT);
        handlers[PosixSignal.SIGINT](first);

        first.Cancel.ShouldBeTrue();
        cancellation.IsCancellationRequested.ShouldBeTrue();

        PosixSignalContext second = new(PosixSignal.SIGINT);
        handlers[PosixSignal.SIGINT](second);

        second.Cancel.ShouldBeFalse();
    }

    /// <summary>
    /// Verifies that <c>SIGTERM</c> followed by <c>SIGINT</c> shares the cancellation state so the second signal terminates immediately.
    /// </summary>
    [Fact]
    public void MixedSigTermThenSigIntRestoresDefaultTerminationOnSecondSignal()
    {
        using CancellationTokenSource cancellation = new();
        Dictionary<PosixSignal, Action<PosixSignalContext>> handlers = [];

        using ProcessCancellationScope scope = ProcessCancellationScope.Register(
            cancellation,
            (signal, handler) =>
            {
                handlers[signal] = handler;
                return new TrackingDisposable();
            },
            static _ => { },
            static _ => { });

        PosixSignalContext first = new(PosixSignal.SIGTERM);
        handlers[PosixSignal.SIGTERM](first);

        first.Cancel.ShouldBeTrue();
        cancellation.IsCancellationRequested.ShouldBeTrue();

        PosixSignalContext second = new(PosixSignal.SIGINT);
        handlers[PosixSignal.SIGINT](second);

        second.Cancel.ShouldBeFalse();
    }

    /// <summary>
    /// Verifies that <c>SIGINT</c> followed by <c>SIGTERM</c> shares the cancellation state so the second signal terminates immediately.
    /// </summary>
    [Fact]
    public void MixedSigIntThenSigTermRestoresDefaultTerminationOnSecondSignal()
    {
        using CancellationTokenSource cancellation = new();
        Dictionary<PosixSignal, Action<PosixSignalContext>> handlers = [];

        using ProcessCancellationScope scope = ProcessCancellationScope.Register(
            cancellation,
            (signal, handler) =>
            {
                handlers[signal] = handler;
                return new TrackingDisposable();
            },
            static _ => { },
            static _ => { });

        PosixSignalContext first = new(PosixSignal.SIGINT);
        handlers[PosixSignal.SIGINT](first);

        first.Cancel.ShouldBeTrue();
        cancellation.IsCancellationRequested.ShouldBeTrue();

        PosixSignalContext second = new(PosixSignal.SIGTERM);
        handlers[PosixSignal.SIGTERM](second);

        second.Cancel.ShouldBeFalse();
    }

    /// <summary>
    /// Verifies that when <c>SIGTERM</c> throws <see cref="PlatformNotSupportedException"/>,
    /// <c>SIGINT</c> still registers cleanly without double-registering <see cref="Console.CancelKeyPress"/>.
    /// </summary>
    [Fact]
    public void UnsupportedSigTermStillRegistersSigIntWithoutSubscribingCancelKeyPress()
    {
        using CancellationTokenSource cancellation = new();
        Action<PosixSignalContext>? sigIntHandler = null;
        TrackingDisposable sigIntRegistration = new();
        int cancelKeyPressSubscribeCount = 0;
        int cancelKeyPressUnsubscribeCount = 0;

        using (ProcessCancellationScope scope = ProcessCancellationScope.Register(
            cancellation,
            (signal, handler) =>
            {
                if (signal == PosixSignal.SIGTERM)
                {
                    throw new PlatformNotSupportedException("SIGTERM is unsupported on this test platform.");
                }

                sigIntHandler = handler;
                return sigIntRegistration;
            },
            _ => cancelKeyPressSubscribeCount++,
            _ => cancelKeyPressUnsubscribeCount++))
        {
            scope.HasSigTermRegistration.ShouldBeFalse();
            scope.HasSigIntRegistration.ShouldBeTrue();
            scope.HasCancelKeyPressSubscription.ShouldBeFalse();
            cancelKeyPressSubscribeCount.ShouldBe(0);
            sigIntHandler.ShouldNotBeNull();

            PosixSignalContext first = new(PosixSignal.SIGINT);
            sigIntHandler(first);

            first.Cancel.ShouldBeTrue();
            cancellation.IsCancellationRequested.ShouldBeTrue();
        }

        sigIntRegistration.DisposeCount.ShouldBe(1);
        cancelKeyPressUnsubscribeCount.ShouldBe(0);
    }

    /// <summary>
    /// Verifies that when <c>SIGINT</c> is unsupported, <see cref="Console.CancelKeyPress"/> is subscribed as a fallback,
    /// unsubscribed with the exact same handler on dispose, and disposal is idempotent.
    /// </summary>
    [Fact]
    public void UnsupportedSigIntFallsBackToCancelKeyPressAndUnsubscribesOnDispose()
    {
        using CancellationTokenSource cancellation = new();
        ConsoleCancelEventHandler? subscribedHandler = null;
        ConsoleCancelEventHandler? unsubscribedHandler = null;
        int subscribeCount = 0;
        int unsubscribeCount = 0;

        ProcessCancellationScope scope = ProcessCancellationScope.Register(
            cancellation,
            static (_, _) => throw new PlatformNotSupportedException("POSIX signals are unsupported on this test platform."),
            handler =>
            {
                subscribeCount++;
                subscribedHandler = handler;
            },
            handler =>
            {
                unsubscribeCount++;
                unsubscribedHandler = handler;
            });

        scope.HasSigTermRegistration.ShouldBeFalse();
        scope.HasSigIntRegistration.ShouldBeFalse();
        scope.HasCancelKeyPressSubscription.ShouldBeTrue();
        subscribeCount.ShouldBe(1);
        subscribedHandler.ShouldNotBeNull();

        scope.RequestGracefulCancellation().ShouldBeTrue();
        cancellation.IsCancellationRequested.ShouldBeTrue();
        scope.RequestGracefulCancellation().ShouldBeFalse();

        scope.Dispose();
        scope.Dispose();

        unsubscribeCount.ShouldBe(1);
        unsubscribedHandler.ShouldBeSameAs(subscribedHandler);
        scope.HasCancelKeyPressSubscription.ShouldBeFalse();
    }

    /// <summary>
    /// Verifies that <see cref="PlatformNotSupportedException"/> from both POSIX signals and <see cref="Console.CancelKeyPress"/>
    /// is guarded cleanly without leaving an active subscription.
    /// </summary>
    [Fact]
    public void UnsupportedPosixAndCancelKeyPressAreGuardedCleanly()
    {
        using CancellationTokenSource cancellation = new();
        int unsubscribeCount = 0;

        using ProcessCancellationScope scope = ProcessCancellationScope.Register(
            cancellation,
            static (_, _) => throw new PlatformNotSupportedException("POSIX signals unsupported."),
            static _ => throw new PlatformNotSupportedException("Console.CancelKeyPress unsupported."),
            _ => unsubscribeCount++);

        scope.HasSigTermRegistration.ShouldBeFalse();
        scope.HasSigIntRegistration.ShouldBeFalse();
        scope.HasCancelKeyPressSubscription.ShouldBeFalse();
        scope.Dispose();
        unsubscribeCount.ShouldBe(0);
    }

    /// <summary>
    /// Verifies that unexpected registration failures are not swallowed and any prior registration is disposed before rethrow.
    /// </summary>
    [Fact]
    public void UnexpectedRegistrationFailureDisposesPriorRegistrationAndRethrows()
    {
        using CancellationTokenSource cancellation = new();
        TrackingDisposable sigTermRegistration = new();

        IOException exception = Should.Throw<IOException>(() =>
            ProcessCancellationScope.Register(
                cancellation,
                (signal, _) => signal == PosixSignal.SIGTERM
                    ? sigTermRegistration
                    : throw new IOException("Simulated OS signal install failure."),
                static _ => { },
                static _ => { }));

        exception.Message.ShouldContain("Simulated OS signal install failure.");
        sigTermRegistration.DisposeCount.ShouldBe(1);
    }

    /// <summary>
    /// Verifies that receiving a signal after the <see cref="CancellationTokenSource"/> has been disposed
    /// does not throw <see cref="ObjectDisposedException"/> on the signal thread.
    /// </summary>
    [Fact]
    public void DisposedCancellationTokenSourceRaceIsHandledCleanlyWithoutThrowing()
    {
        CancellationTokenSource cancellation = new();
        Dictionary<PosixSignal, Action<PosixSignalContext>> handlers = [];

        using ProcessCancellationScope scope = ProcessCancellationScope.Register(
            cancellation,
            (signal, handler) =>
            {
                handlers[signal] = handler;
                return new TrackingDisposable();
            },
            static _ => { },
            static _ => { });

        cancellation.Dispose();

        PosixSignalContext first = new(PosixSignal.SIGTERM);
        Should.NotThrow(() => handlers[PosixSignal.SIGTERM](first));
        first.Cancel.ShouldBeTrue();

        PosixSignalContext second = new(PosixSignal.SIGTERM);
        Should.NotThrow(() => handlers[PosixSignal.SIGTERM](second));
        second.Cancel.ShouldBeFalse();
    }

    /// <summary>
    /// Verifies that <see cref="ProcessCancellationScope.Dispose"/> still disposes remaining registrations
    /// even if disposing an earlier registration throws.
    /// </summary>
    [Fact]
    public void DisposeDisposesAllRegistrationsEvenWhenFirstDisposeThrows()
    {
        using CancellationTokenSource cancellation = new();
        TrackingDisposable sigTermRegistration = new();
        TrackingDisposable sigIntRegistration = new(() => throw new InvalidOperationException("Dispose failure."));

        ProcessCancellationScope scope = ProcessCancellationScope.Register(
            cancellation,
            (signal, _) => signal == PosixSignal.SIGTERM ? sigTermRegistration : sigIntRegistration,
            static _ => { },
            static _ => { });

        _ = Should.Throw<InvalidOperationException>(scope.Dispose);

        sigIntRegistration.DisposeCount.ShouldBe(1);
        sigTermRegistration.DisposeCount.ShouldBe(1);
    }

    /// <summary>
    /// Verifies that real platform signal registration succeeds and disposes cleanly before the token source is disposed.
    /// </summary>
    [Fact]
    public void LiveRegistrationOnCurrentPlatformRegistersAndDisposesCleanly()
    {
        using CancellationTokenSource cancellation = new();
        using ProcessCancellationScope scope = ProcessCancellationScope.Register(cancellation);

        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            scope.HasSigTermRegistration.ShouldBeTrue();
            scope.HasSigIntRegistration.ShouldBeTrue();
            scope.HasCancelKeyPressSubscription.ShouldBeFalse();
        }
    }

    /// <summary>
    /// Launches the built CLI subprocess on Unix, delivers a real POSIX signal (<c>SIGTERM</c> or <c>SIGINT</c>)
    /// while a child build process is running, and verifies graceful exit code 4, cancellation message, and child process cleanup.
    /// </summary>
    /// <param name="signal">The POSIX signal to send to the running CLI subprocess.</param>
    [Theory]
    [InlineData(PosixSignal.SIGTERM)]
    [InlineData(PosixSignal.SIGINT)]
    public async Task SubprocessPosixSignalTriggersGracefulCancellationAndCleansUpChildProcessAsync(PosixSignal signal)
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            Assert.Skip("Requires POSIX signal delivery.");
            return;
        }

        string cliAssemblyPath = typeof(CliApplication).Assembly.Location;
        string cliHostPath = Path.ChangeExtension(cliAssemblyPath, null);
        File.Exists(cliHostPath).ShouldBeTrue("Built CLI host executable must exist at " + cliHostPath + ".");

        using CliFixture fixture = CliFixture.Create();
        string project = fixture.WriteProject("Acme.App", "net11.0");
        string fakeBinDirectory = Path.Combine(fixture.Root, "fake-bin");
        _ = Directory.CreateDirectory(fakeBinDirectory);
        string readyFile = Path.Combine(fixture.Root, "child-ready.pid");
        string fakeDotnet = Path.Combine(fakeBinDirectory, "dotnet");

        // Use LF line endings explicitly so /bin/sh executes the shim cleanly on Linux/macOS.
        CancellationToken testCancellation = TestContext.Current.CancellationToken;
        await File.WriteAllTextAsync(
            fakeDotnet,
            "#!/bin/sh\n"
            + "printf '%s\\n' \"$$\" > \"$HFC_TEST_READY_FILE.tmp\"\n"
            + "mv \"$HFC_TEST_READY_FILE.tmp\" \"$HFC_TEST_READY_FILE\"\n"
            + "exec sleep 60\n",
            testCancellation);
        File.SetUnixFileMode(
            fakeDotnet,
            UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

        // Launch the CLI apphost directly rather than `dotnet <dll>` so the child process's
        // Environment.ProcessPath directory does not contain the real `dotnet` binary ahead of PATH.
        ProcessStartInfo startInfo = new(cliHostPath)
        {
            WorkingDirectory = fixture.Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        startInfo.ArgumentList.Add("inspect");
        startInfo.ArgumentList.Add("--project");
        startInfo.ArgumentList.Add(project);
        startInfo.ArgumentList.Add("--build");
        startInfo.Environment["PATH"] = fakeBinDirectory + Path.PathSeparator + (Environment.GetEnvironmentVariable("PATH") ?? string.Empty);
        startInfo.Environment["HFC_TEST_READY_FILE"] = readyFile;

        using Process process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Failed to start CLI subprocess.");
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(testCancellation);
        timeout.CancelAfter(SubprocessTimeout);
        Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync(timeout.Token);
        Task<string> stderrTask = process.StandardError.ReadToEndAsync(timeout.Token);
        int? childPid = null;

        try
        {
            while (!File.Exists(readyFile) && !process.HasExited)
            {
                await Task.Delay(20, timeout.Token);
            }

            if (!File.Exists(readyFile))
            {
                string earlyStdout = await stdoutTask.ConfigureAwait(true);
                string earlyStderr = await stderrTask.ConfigureAwait(true);
                File.Exists(readyFile).ShouldBeTrue(
                    $"CLI subprocess exited prematurely with code {process.ExitCode}. stdout: {earlyStdout} stderr: {earlyStderr}");
            }

            string rawPid = (await File.ReadAllTextAsync(readyFile, timeout.Token)).Trim();
            childPid = int.Parse(rawPid, CultureInfo.InvariantCulture);

            process.Signal(signal).ShouldBeTrue($"Expected {signal} delivery to CLI process {process.Id}.");

            await process.WaitForExitAsync(timeout.Token);
            string stdout = await stdoutTask.ConfigureAwait(true);
            string stderr = await stderrTask.ConfigureAwait(true);

            process.ExitCode.ShouldBe(
                ExitCodes.ApplyWriteFailure,
                $"Expected graceful cancellation exit code 4 for {signal}, got {process.ExitCode}. stdout: {stdout} stderr: {stderr}");
            stderr.ShouldContain("Operation was cancelled. No further files were written.");

            DateTimeOffset cleanupDeadline = DateTimeOffset.UtcNow.AddSeconds(5);
            while (IsProcessRunning(childPid.Value) && DateTimeOffset.UtcNow < cleanupDeadline)
            {
                await Task.Delay(20, timeout.Token);
            }

            IsProcessRunning(childPid.Value).ShouldBeFalse(
                $"Child process {childPid.Value} should have been terminated during {signal} cancellation.");
        }
        finally
        {
            if (!process.HasExited)
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException or System.ComponentModel.Win32Exception)
                {
                }
            }

            if (childPid is int pid)
            {
                TryKillProcess(pid);
            }
        }
    }

    private static bool IsProcessRunning(int pid)
    {
        try
        {
            using Process process = Process.GetProcessById(pid);
            return !process.HasExited;
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    private static void TryKillProcess(int pid)
    {
        try
        {
            using Process process = Process.GetProcessById(pid);
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or NotSupportedException or System.ComponentModel.Win32Exception)
        {
        }
    }
}
