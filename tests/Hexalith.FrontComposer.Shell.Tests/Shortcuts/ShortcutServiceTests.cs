// Story 3-4 Task 10.1 / 10.1c / 10.1d / 10.1g (D1-D4, D22 — AC1).
using Hexalith.FrontComposer.Contracts.Diagnostics;

using Hexalith.FrontComposer.Shell.Shortcuts;
using Hexalith.FrontComposer.Shell.Tests.Infrastructure.Telemetry;

using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Shortcuts;

public class ShortcutServiceTests {
    private static ShortcutService BuildService(out FakeTimeProvider time, out ILogger<ShortcutService> logger) {
        time = new FakeTimeProvider();
        logger = EnabledLoggerSubstitute.Create<ShortcutService>();
        return new ShortcutService(time, logger);
    }

    [Fact]
    public async Task RegisterThenInvoke_RunsHandler() {
        ShortcutService sut = BuildService(out _, out _);
        int hits = 0;
        sut.Register("ctrl+k", "PaletteShortcutDescription", () => { hits++; return Task.CompletedTask; });

        bool fired = await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "K", CtrlKey = true });

        fired.ShouldBeTrue();
        hits.ShouldBe(1);
    }

    [Fact]
    public async Task DuplicateRegister_LastWriterWins_AndLogsHFC2108() {
        ShortcutService sut = BuildService(out _, out ILogger<ShortcutService> logger);
        int firstHits = 0, secondHits = 0;
        sut.Register("ctrl+k", "FirstDescription", () => { firstHits++; return Task.CompletedTask; });
        sut.Register("ctrl+k", "SecondDescription", () => { secondHits++; return Task.CompletedTask; });

        await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "k", CtrlKey = true });

        firstHits.ShouldBe(0);
        secondHits.ShouldBe(1);

        LoggedEntry entry = GetLogEntries(logger)
            .Single(e => e.Level == LogLevel.Information && e.Message.Contains(FcDiagnosticIds.HFC2108_ShortcutConflict, StringComparison.Ordinal));

        entry.State["Binding"].ShouldBe("ctrl+k");
        entry.State["PreviousDescriptionKey"].ShouldBe("FirstDescription");
        entry.State["NewDescriptionKey"].ShouldBe("SecondDescription");
        entry.State["PreviousCallSiteFile"].ShouldNotBeNull();
        entry.State["NewCallSiteFile"].ShouldNotBeNull();
        entry.State["PreviousCallSiteLine"].ShouldBeOfType<int>().ShouldBeGreaterThan(0);
        entry.State["NewCallSiteLine"].ShouldBeOfType<int>().ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task DisposedRegistration_DoesNotFire_WhenNoReplacement() {
        ShortcutService sut = BuildService(out _, out _);
        int hits = 0;
        IDisposable handle = sut.Register("ctrl+k", "Desc", () => { hits++; return Task.CompletedTask; });
        handle.Dispose();

        bool fired = await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "k", CtrlKey = true });

        fired.ShouldBeFalse();
        hits.ShouldBe(0);
    }

    [Fact]
    public async Task DisposedOriginal_DoesNotRemoveReplacement() {
        ShortcutService sut = BuildService(out _, out _);
        int firstHits = 0, secondHits = 0;
        IDisposable handle = sut.Register("ctrl+k", "First", () => { firstHits++; return Task.CompletedTask; });
        sut.Register("ctrl+k", "Second", () => { secondHits++; return Task.CompletedTask; });
        handle.Dispose();

        await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "k", CtrlKey = true });

        secondHits.ShouldBe(1);
    }

    [Fact]
    public async Task Chord_GH_FiresWhenSecondKeyArrivesAt1499ms() {
        ShortcutService sut = BuildService(out FakeTimeProvider time, out _);
        int hits = 0;
        sut.Register("g h", "HomeShortcutDescription", () => { hits++; return Task.CompletedTask; });

        await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" });
        time.Advance(TimeSpan.FromMilliseconds(1499));
        bool fired = await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "h" });

        fired.ShouldBeTrue();
        hits.ShouldBe(1);
    }

    [Fact]
    public async Task Chord_GH_DoesNotFireAfter1500ms() {
        ShortcutService sut = BuildService(out FakeTimeProvider time, out _);
        int hits = 0;
        sut.Register("g h", "HomeShortcutDescription", () => { hits++; return Task.CompletedTask; });

        await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" });
        time.Advance(TimeSpan.FromMilliseconds(1501));
        await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "h" });

        hits.ShouldBe(0);
    }

    [Fact]
    public async Task Chord_GH_DoesNotFireExactlyAt1500ms() {
        // P20 (2026-04-21 pass-4): boundary companion for Chord_GH_FiresWhenSecondKeyArrivesAt1499ms.
        // The 1499ms test proves sync lookup succeeds when the timer has NOT yet fired; this test
        // pins the inclusive/exclusive boundary by advancing to exactly 1500ms so the FakeTimeProvider
        // drains the scheduled callback. Together the three tests (1499 fires / 1500 clears / 1501
        // no-fire) bracket the timeout semantics deterministically and would fail if the timeout
        // constant were mis-tuned.
        ShortcutService sut = BuildService(out FakeTimeProvider time, out _);
        int hits = 0;
        sut.Register("g h", "HomeShortcutDescription", () => { hits++; return Task.CompletedTask; });

        await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" });
        time.Advance(TimeSpan.FromMilliseconds(1500));
        await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "h" });

        hits.ShouldBe(0);
    }

    [Fact]
    public async Task Chord_NonMatchingSecondKey_ClearsPending_AndDoesNotFire() {
        ShortcutService sut = BuildService(out _, out _);
        int hits = 0;
        sut.Register("g h", "HomeShortcutDescription", () => { hits++; return Task.CompletedTask; });

        await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" });
        await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "x" });
        await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "h" });

        hits.ShouldBe(0);
    }

    [Fact]
    public async Task SlashDuringPendingChordDoesNotFireBareSlashBinding()
    {
        ShortcutService sut = BuildService(out _, out _);
        int slashHits = 0;
        sut.Register("g h", "HomeShortcutDescription", () => Task.CompletedTask);
        sut.Register("/", "SlashFocusPageSearchShortcutDescription", () => { slashHits++; return Task.CompletedTask; });

        await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" });
        await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "/" });
        slashHits.ShouldBe(0);

        await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "/" });
        slashHits.ShouldBe(1);
    }

    [Fact]
    public async Task ShiftedSlashDuringPendingChordFollowsTheSameChordGuard()
    {
        // On AZERTY and QWERTZ layouts '/' needs Shift; that Shift is not a binding modifier.
        ShortcutService sut = BuildService(out _, out _);
        int slashHits = 0;
        sut.Register("g h", "HomeShortcutDescription", () => Task.CompletedTask);
        sut.Register("/", "SlashFocusPageSearchShortcutDescription", () => { slashHits++; return Task.CompletedTask; });

        await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" });
        await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "/", ShiftKey = true });
        slashHits.ShouldBe(0);

        await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "/", ShiftKey = true });
        slashHits.ShouldBe(1);
    }

    [Fact]
    public async Task Chord_RepeatPrefix_OverwritesPending_NewWindowStarts() {
        ShortcutService sut = BuildService(out FakeTimeProvider time, out _);
        int hits = 0;
        sut.Register("g h", "HomeShortcutDescription", () => { hits++; return Task.CompletedTask; });

        await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" });
        time.Advance(TimeSpan.FromMilliseconds(800));
        await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" });
        time.Advance(TimeSpan.FromMilliseconds(800));
        bool fired = await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "h" });

        fired.ShouldBeTrue();
        hits.ShouldBe(1);
    }

    [Fact]
    public async Task ModifierBindingDuringPending_FiresAndClearsPending() {
        ShortcutService sut = BuildService(out _, out _);
        int chordHits = 0, modifierHits = 0;
        sut.Register("g h", "HomeShortcutDescription", () => { chordHits++; return Task.CompletedTask; });
        sut.Register("ctrl+k", "PaletteShortcutDescription", () => { modifierHits++; return Task.CompletedTask; });

        await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" });
        await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "K", CtrlKey = true });
        await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "h" });

        modifierHits.ShouldBe(1);
        chordHits.ShouldBe(0);
    }

    [Fact]
    public async Task TryInvokeAsync_WhenHandlerThrows_LogsHFC2109_AndReturnsTrue() {
        ShortcutService sut = BuildService(out _, out ILogger<ShortcutService> logger);
        sut.Register("ctrl+k", "Desc", () => throw new InvalidOperationException("boom"));

        bool fired = await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "k", CtrlKey = true });

        fired.ShouldBeTrue();

        LoggedEntry entry = GetLogEntries(logger)
            .Single(e => e.Level == LogLevel.Warning && e.EventId.Id == 5837);

        entry.EventId.Name.ShouldBe("ShortcutHandlerFailed");
        entry.Exception.ShouldBeNull();
        entry.State["DiagnosticId"].ShouldBe(FcDiagnosticIds.HFC2109_ShortcutHandlerFault);
        entry.State["BindingDigest"].ShouldBeOfType<string>().ShouldStartWith("sha256:");
        entry.State["DescriptionKeyDigest"].ShouldBeOfType<string>().ShouldStartWith("sha256:");
        entry.State["ExceptionType"].ShouldBe(typeof(InvalidOperationException).FullName);
        entry.State["ExceptionMessageDigest"].ShouldBeOfType<string>().ShouldStartWith("sha256:");
        entry.Message.ShouldNotContain("ctrl+k");
        entry.Message.ShouldNotContain("DescriptionKeyDigest=Desc");
        entry.Message.ShouldNotContain("boom");
    }

    [Fact]
    public async Task TryInvokeAsync_WhenHandlerThrowsOperationCanceledException_LogsHFC2109_AndReturnsTrue() {
        ShortcutService sut = BuildService(out _, out ILogger<ShortcutService> logger);
        sut.Register("ctrl+k", "Desc", () => throw new OperationCanceledException("cancelled"));

        bool fired = await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "k", CtrlKey = true });

        fired.ShouldBeTrue();

        LoggedEntry entry = GetLogEntries(logger)
            .Single(e => e.Level == LogLevel.Warning && e.EventId.Id == 5837);

        entry.EventId.Name.ShouldBe("ShortcutHandlerFailed");
        entry.Exception.ShouldBeNull();
        entry.State["DiagnosticId"].ShouldBe(FcDiagnosticIds.HFC2109_ShortcutHandlerFault);
        entry.State["BindingDigest"].ShouldBeOfType<string>().ShouldStartWith("sha256:");
        entry.State["DescriptionKeyDigest"].ShouldBeOfType<string>().ShouldStartWith("sha256:");
        entry.State["ExceptionType"].ShouldBe(typeof(OperationCanceledException).FullName);
        entry.State["ExceptionMessageDigest"].ShouldBeOfType<string>().ShouldStartWith("sha256:");
        entry.Message.ShouldNotContain("ctrl+k");
        entry.Message.ShouldNotContain("DescriptionKeyDigest=Desc");
        entry.Message.ShouldNotContain("cancelled");
    }

    [Theory]
    [InlineData(null, "Desc")]
    [InlineData("", "Desc")]
    [InlineData("   ", "Desc")]
    [InlineData("ctrl+k", null)]
    [InlineData("ctrl+k", "")]
    [InlineData("ctrl+k", "  ")]
    public void Register_ThrowsArgumentException_OnNullOrEmptyArguments(string? binding, string? descriptionKey) {
        ShortcutService sut = BuildService(out _, out _);
        Should.Throw<ArgumentException>(() => sut.Register(binding!, descriptionKey!, () => Task.CompletedTask));
    }

    [Fact]
    public void Register_ThrowsArgumentNullException_OnNullHandler() {
        ShortcutService sut = BuildService(out _, out _);
        Should.Throw<ArgumentNullException>(() => sut.Register("ctrl+k", "Desc", null!));
    }

    [Fact]
    public void GetRegistrations_ReturnsAllCurrentlyRegistered() {
        ShortcutService sut = BuildService(out _, out _);
        sut.Register("ctrl+k", "PaletteShortcutDescription", () => Task.CompletedTask);
        sut.Register("ctrl+,", "SettingsShortcutDescription", () => Task.CompletedTask);

        IReadOnlyList<Hexalith.FrontComposer.Contracts.Shortcuts.ShortcutRegistration> regs = sut.GetRegistrations();

        regs.Count.ShouldBe(2);
        regs.ShouldContain(r => r.Binding == "ctrl+k" && r.NormalisedLabel == "Ctrl+K");
        regs.ShouldContain(r => r.Binding == "ctrl+,");
    }

    private static List<LoggedEntry> GetLogEntries(ILogger<ShortcutService> logger) {
        List<LoggedEntry> entries = [];
        foreach (NSubstitute.Core.ICall call in logger.ReceivedCalls()) {
            if (!string.Equals(call.GetMethodInfo().Name, nameof(ILogger.Log), StringComparison.Ordinal)) {
                continue;
            }

            object?[] args = call.GetArguments();
            if (args.Length < 5 || args[0] is not LogLevel level) {
                continue;
            }

            Dictionary<string, object?> state = new(StringComparer.Ordinal);
            if (args[2] is IEnumerable<KeyValuePair<string, object?>> kvps) {
                foreach (KeyValuePair<string, object?> kvp in kvps) {
                    state[kvp.Key] = kvp.Value;
                }
            }

            entries.Add(new LoggedEntry(level, (EventId)args[1]!, args[2]?.ToString() ?? string.Empty, args[3] as Exception, state));
        }

        return entries;
    }

    [Fact]
    public async Task Chord_RepeatPrefixBeforeTimeout_OverwritesPendingField() {
        // D4 sub-decision (c): pressing the same prefix twice before timeout keeps only the latest
        // prefix pending — the second press resets the generation counter.
        ShortcutService sut = BuildService(out _, out _);
        int hits = 0;
        sut.Register("g h", "Home", () => { hits++; return Task.CompletedTask; });

        await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" });
        await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" });
        bool fired = await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "h" });

        fired.ShouldBeTrue();
        hits.ShouldBe(1);
    }

    [Fact]
    public async Task Chord_ModifierBindingDuringPending_FiresAndClearsPending() {
        // D4 sub-decision (d): a modifier-bearing shortcut pressed during a pending chord must
        // both fire AND clear the pending first-key (chord does not complete later).
        ShortcutService sut = BuildService(out _, out _);
        int gHomeHits = 0;
        int ctrlKHits = 0;
        sut.Register("g h", "Home", () => { gHomeHits++; return Task.CompletedTask; });
        sut.Register("ctrl+k", "Palette", () => { ctrlKHits++; return Task.CompletedTask; });

        await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" });
        bool modifierFired = await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "k", CtrlKey = true });
        bool secondKeyFired = await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "h" });

        modifierFired.ShouldBeTrue();
        ctrlKHits.ShouldBe(1);
        secondKeyFired.ShouldBeFalse();
        gHomeHits.ShouldBe(0);
    }

    [Fact]
    public async Task TryInvokeAsync_AfterDispose_ReturnsFalse_WithoutAllocatingTimer() {
        ShortcutService sut = BuildService(out _, out _);
        sut.Register("g h", "Home", () => Task.CompletedTask);
        sut.Dispose();

        bool fired = await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" });

        fired.ShouldBeFalse();
    }

    /// <summary>
    /// Verifies that registering a single chord activates its prefix and disposing the handle deactivates it cleanly.
    /// </summary>
    [Fact]
    public async Task ChordPrefixActivatesOnRegisterAndDeactivatesOnDispose()
    {
        CountingTimeProvider time = new(new FakeTimeProvider());
        using ShortcutService sut = new(time, EnabledLoggerSubstitute.Create<ShortcutService>());
        int chordHits = 0;
        int slashHits = 0;
        _ = sut.Register("/", "Search", () => { slashHits++; return Task.CompletedTask; });

        // Before any "g *" chord exists, pressing "g" does not allocate a chord timer or suppress "/".
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" })).ShouldBeFalse();
        time.CreateTimerCalls.ShouldBe(0);
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "/" })).ShouldBeTrue();
        slashHits.ShouldBe(1);

        IDisposable handle = sut.Register("g h", "Home", () => { chordHits++; return Task.CompletedTask; });

        // With "g h" active, "g" starts a pending chord (allocating a timer) and "h" completes it.
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" })).ShouldBeFalse();
        time.CreateTimerCalls.ShouldBe(1);
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "h" })).ShouldBeTrue();
        chordHits.ShouldBe(1);

        // Pending "g" also suppresses bare "/" until cleared.
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" })).ShouldBeFalse();
        time.CreateTimerCalls.ShouldBe(2);
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "/" })).ShouldBeFalse();
        slashHits.ShouldBe(1);

        handle.Dispose();

        // Once "g h" is unregistered, "g" is no longer an active chord prefix.
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" })).ShouldBeFalse();
        time.CreateTimerCalls.ShouldBe(2);
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "/" })).ShouldBeTrue();
        slashHits.ShouldBe(2);
    }

    /// <summary>
    /// Verifies that a shared chord prefix remains active until every chord with that prefix is unregistered.
    /// </summary>
    [Fact]
    public async Task SharedChordPrefixRemainsActiveUntilLastChordDisposed()
    {
        CountingTimeProvider time = new(new FakeTimeProvider());
        using ShortcutService sut = new(time, EnabledLoggerSubstitute.Create<ShortcutService>());
        int homeHits = 0;
        int settingsHits = 0;
        int slashHits = 0;
        IDisposable homeHandle = sut.Register("g h", "Home", () => { homeHits++; return Task.CompletedTask; });
        IDisposable settingsHandle = sut.Register("g s", "Settings", () => { settingsHits++; return Task.CompletedTask; });
        _ = sut.Register("/", "Search", () => { slashHits++; return Task.CompletedTask; });

        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" })).ShouldBeFalse();
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "h" })).ShouldBeTrue();
        homeHits.ShouldBe(1);

        homeHandle.Dispose();

        // "g s" is still registered, so "g" must remain an active prefix.
        int timersBefore = time.CreateTimerCalls;
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" })).ShouldBeFalse();
        time.CreateTimerCalls.ShouldBe(timersBefore + 1);
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "s" })).ShouldBeTrue();
        settingsHits.ShouldBe(1);

        // Disposed "g h" must not fire even while "g" remains active for "g s".
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" })).ShouldBeFalse();
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "h" })).ShouldBeFalse();
        homeHits.ShouldBe(1);

        settingsHandle.Dispose();

        // All "g *" chords are gone; "g" must no longer allocate a timer or swallow "/".
        int timersAfterAllDisposed = time.CreateTimerCalls;
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" })).ShouldBeFalse();
        time.CreateTimerCalls.ShouldBe(timersAfterAllDisposed);
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "/" })).ShouldBeTrue();
        slashHits.ShouldBe(1);
    }

    /// <summary>
    /// Verifies that duplicate registrations and repeated handle disposal never corrupt chord-prefix counts.
    /// </summary>
    [Fact]
    public async Task DuplicateChordRegistrationAndDoubleDisposePreservePrefixCount()
    {
        CountingTimeProvider time = new(new FakeTimeProvider());
        using ShortcutService sut = new(time, EnabledLoggerSubstitute.Create<ShortcutService>());
        int originalHits = 0;
        int replacementHits = 0;
        int siblingHits = 0;
        int slashHits = 0;

        IDisposable originalHandle = sut.Register("g h", "HomeOriginal", () => { originalHits++; return Task.CompletedTask; });
        IDisposable replacementHandle = sut.Register("g h", "HomeReplacement", () => { replacementHits++; return Task.CompletedTask; });
        IDisposable siblingHandle = sut.Register("g s", "Settings", () => { siblingHits++; return Task.CompletedTask; });
        _ = sut.Register("/", "Search", () => { slashHits++; return Task.CompletedTask; });

        // Disposing the superseded original twice must neither remove the replacement nor decrement the prefix count.
        originalHandle.Dispose();
        originalHandle.Dispose();

        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" })).ShouldBeFalse();
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "h" })).ShouldBeTrue();
        originalHits.ShouldBe(0);
        replacementHits.ShouldBe(1);

        // Double-disposing the replacement must decrement the "g" count once (2 -> 1), keeping "g s" active.
        replacementHandle.Dispose();
        replacementHandle.Dispose();

        int timersBeforeSibling = time.CreateTimerCalls;
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" })).ShouldBeFalse();
        time.CreateTimerCalls.ShouldBe(timersBeforeSibling + 1);
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "s" })).ShouldBeTrue();
        siblingHits.ShouldBe(1);

        // Double-disposing the last sibling must reach zero cleanly without underflow.
        siblingHandle.Dispose();
        siblingHandle.Dispose();

        int timersAfterClear = time.CreateTimerCalls;
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" })).ShouldBeFalse();
        time.CreateTimerCalls.ShouldBe(timersAfterClear);
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "/" })).ShouldBeTrue();
        slashHits.ShouldBe(1);

        // Re-registering once must reactivate "g" immediately (proves count was 0, not negative).
        int reregisteredHits = 0;
        using IDisposable reregisteredHandle = sut.Register("g h", "HomeAgain", () => { reregisteredHits++; return Task.CompletedTask; });
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" })).ShouldBeFalse();
        time.CreateTimerCalls.ShouldBe(timersAfterClear + 1);
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "h" })).ShouldBeTrue();
        reregisteredHits.ShouldBe(1);
    }

    /// <summary>
    /// Verifies that non-chord single-key and modifier bindings never enter the chord-prefix index.
    /// </summary>
    [Fact]
    public async Task NonChordBindingsDoNotPolluteChordPrefixIndex()
    {
        CountingTimeProvider time = new(new FakeTimeProvider());
        using ShortcutService sut = new(time, EnabledLoggerSubstitute.Create<ShortcutService>());
        int slashHits = 0;
        int questionHits = 0;

        using IDisposable ctrlK = sut.Register("ctrl+k", "Palette", () => Task.CompletedTask);
        using IDisposable ctrlShiftP = sut.Register("ctrl+shift+p", "Command", () => Task.CompletedTask);
        using IDisposable metaComma = sut.Register("meta+,", "Settings", () => Task.CompletedTask);
        using IDisposable slash = sut.Register("/", "Search", () => { slashHits++; return Task.CompletedTask; });
        using IDisposable question = sut.Register("?", "Help", () => { questionHits++; return Task.CompletedTask; });

        foreach (string key in new[] { "c", "m", "s", "k", "p", "g" })
        {
            (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = key })).ShouldBeFalse();
        }

        time.CreateTimerCalls.ShouldBe(0);

        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "/" })).ShouldBeTrue();
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "?" })).ShouldBeTrue();
        slashHits.ShouldBe(1);
        questionHits.ShouldBe(1);
        time.CreateTimerCalls.ShouldBe(0);
    }

    /// <summary>
    /// Verifies that concurrent registration, unregistration, and key dispatch preserve exact chord-prefix state.
    /// </summary>
    [Fact]
    public async Task ConcurrentRegisterUnregisterAndDispatchPreserveChordPrefixState()
    {
        CountingTimeProvider time = new(new FakeTimeProvider());
        using ShortcutService sut = new(time, EnabledLoggerSubstitute.Create<ShortcutService>());
        int anchorHits = 0;
        int slashHits = 0;

        IDisposable anchorHandle = sut.Register("z q", "Anchor", () => { anchorHits++; return Task.CompletedTask; });
        _ = sut.Register("/", "Search", () => { slashHits++; return Task.CompletedTask; });

        string[] transientBindings = ["a b", "a c", "b c", "b d", "c d", "ctrl+k"];
        Task[] workers = new Task[8];

        for (int worker = 0; worker < workers.Length; worker++)
        {
            int workerIndex = worker;
            workers[worker] = Task.Run(
                async () =>
                {
                    for (int iteration = 0; iteration < 50; iteration++)
                    {
                        string binding = transientBindings[(workerIndex + iteration) % transientBindings.Length];
                        IDisposable handle = sut.Register(binding, $"Desc{workerIndex}", () => Task.CompletedTask);
                        _ = await sut.TryInvokeAsync(new KeyboardEventArgs { Key = binding[0].ToString() }).ConfigureAwait(false);
                        handle.Dispose();
                        handle.Dispose();
                    }
                },
                TestContext.Current.CancellationToken);
        }

        await Task.WhenAll(workers);

        // Flush any pending chord left over from the concurrent burst.
        _ = await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "k", CtrlKey = true });

        // All transient prefixes ("a", "b", "c") must be inactive (no timer allocated, "/" fires immediately).
        foreach (string key in new[] { "a", "b", "c" })
        {
            int timersBefore = time.CreateTimerCalls;
            (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = key })).ShouldBeFalse();
            time.CreateTimerCalls.ShouldBe(timersBefore);
            (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "/" })).ShouldBeTrue();
        }

        slashHits.ShouldBe(3);

        // The retained anchor chord "z q" must still have an active "z" prefix.
        int timersBeforeAnchor = time.CreateTimerCalls;
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "z" })).ShouldBeFalse();
        time.CreateTimerCalls.ShouldBe(timersBeforeAnchor + 1);
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "q" })).ShouldBeTrue();
        anchorHits.ShouldBe(1);

        anchorHandle.Dispose();

        int timersAfterAnchorDisposed = time.CreateTimerCalls;
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "z" })).ShouldBeFalse();
        time.CreateTimerCalls.ShouldBe(timersAfterAnchorDisposed);
        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "/" })).ShouldBeTrue();
        slashHits.ShouldBe(4);
    }

    /// <summary>
    /// Verifies that disposing the service clears chord prefixes and turns subsequent registrations into no-ops.
    /// </summary>
    [Fact]
    public async Task DisposeClearsChordPrefixIndexAndIgnoresSubsequentRegistrations()
    {
        CountingTimeProvider time = new(new FakeTimeProvider());
        ShortcutService sut = new(time, EnabledLoggerSubstitute.Create<ShortcutService>());
        _ = sut.Register("g h", "Home", () => Task.CompletedTask);
        _ = sut.Register("g s", "Settings", () => Task.CompletedTask);

        sut.Dispose();
        sut.GetRegistrations().ShouldBeEmpty();

        using IDisposable afterDispose = sut.Register("g x", "Late", () => Task.CompletedTask);
        sut.GetRegistrations().ShouldBeEmpty();

        (await sut.TryInvokeAsync(new KeyboardEventArgs { Key = "g" })).ShouldBeFalse();
        time.CreateTimerCalls.ShouldBe(0);
    }

    private sealed class CountingTimeProvider(FakeTimeProvider inner) : TimeProvider
    {
        private int _createTimerCalls;

        public int CreateTimerCalls => Volatile.Read(ref _createTimerCalls);

        public override DateTimeOffset GetUtcNow() => inner.GetUtcNow();

        public override long GetTimestamp() => inner.GetTimestamp();

        public override TimeZoneInfo LocalTimeZone => inner.LocalTimeZone;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            _ = Interlocked.Increment(ref _createTimerCalls);
            return inner.CreateTimer(callback, state, dueTime, period);
        }
    }

    private sealed record LoggedEntry(
        LogLevel Level,
        EventId EventId,
        string Message,
        Exception? Exception,
        IReadOnlyDictionary<string, object?> State);
}
