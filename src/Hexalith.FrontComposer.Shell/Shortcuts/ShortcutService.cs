using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

using Hexalith.FrontComposer.Contracts.Diagnostics;
using Hexalith.FrontComposer.Contracts.Shortcuts;
using Hexalith.FrontComposer.Shell.Infrastructure.Telemetry;

using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging;

namespace Hexalith.FrontComposer.Shell.Shortcuts;

/// <summary>
/// Scoped (per-circuit / per-user) implementation of <see cref="IShortcutService"/> (Story 3-4 D2).
/// </summary>
/// <remarks>
/// <para>
/// Backing store is a <see cref="ConcurrentDictionary{TKey, TValue}"/> keyed on the normalised
/// binding so late registrations from background-scheduled adopter code do not race the shell
/// registrar (D2 rationale).
/// </para>
/// <para>
/// Two-key chord state (D4) and the O(1) chord-prefix reference-count index are guarded by
/// <see cref="_chordSync"/> together with <see cref="_entries"/> mutations so prefix counts never
/// drift under concurrent registration, replacement, unregistration, or disposal; the 1500 ms
/// pending-key timer is allocated via the injected <see cref="TimeProvider"/> so tests advance
/// virtual time (<c>FakeTimeProvider</c> per D22) instead of sleeping.
/// </para>
/// </remarks>
public sealed class ShortcutService : IShortcutService, IDisposable {
    private const int ChordTimeoutMilliseconds = 1500;

    private readonly ConcurrentDictionary<string, ShortcutEntry> _entries = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _chordPrefixCounts = new(StringComparer.Ordinal);
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ShortcutService> _logger;
    private readonly object _chordSync = new();

    private string? _pendingFirstKey;
    private long _pendingGeneration;
    private ITimer? _chordTimer;
    private int _disposed;

    /// <summary>
    /// Initialises a new instance of the <see cref="ShortcutService"/> class.
    /// </summary>
    /// <param name="timeProvider">Time source used by the chord-timeout timer (D22). When <see langword="null"/> falls back to <see cref="TimeProvider.System"/>.</param>
    /// <param name="logger">Logger for HFC2108 (conflict) + HFC2109 (handler-fault) diagnostics.</param>
    public ShortcutService(TimeProvider? timeProvider, ILogger<ShortcutService> logger) {
        ArgumentNullException.ThrowIfNull(logger);
        _timeProvider = timeProvider ?? TimeProvider.System;
        _logger = logger;
    }

    /// <inheritdoc />
    public IDisposable Register(
        string binding,
        string descriptionKey,
        Func<Task> handler,
        string? routeUrl = null,
        [CallerFilePath] string callSiteFile = "",
        [CallerLineNumber] int callSiteLine = 0) {
        ArgumentException.ThrowIfNullOrWhiteSpace(binding);
        ArgumentException.ThrowIfNullOrWhiteSpace(descriptionKey);
        ArgumentNullException.ThrowIfNull(handler);
        if (routeUrl is not null && string.IsNullOrWhiteSpace(routeUrl)) {
            throw new ArgumentException("Route URL must be null or non-empty.", nameof(routeUrl));
        }

        string normalised = ShortcutBinding.Normalize(binding);
        string? chordPrefix = ExtractChordPrefix(normalised);
        string label = ShortcutBinding.FormatLabel(normalised);
        ShortcutEntry entry = new(normalised, chordPrefix, descriptionKey, label, routeUrl, handler, callSiteFile, callSiteLine);

        // Serialise entry mutation with the chord-prefix reference count under _chordSync so
        // concurrent Register, RemoveIfMatches, Dispose, and IsChordPrefix calls observe a single
        // atomic state without prefix-count drift or silent duplicate overwrites.
        ShortcutEntry? previous = null;
        lock (_chordSync)
        {
            if (_disposed == 1)
            {
                return RegistrationDisposable.NoOp;
            }

            if (_entries.TryGetValue(normalised, out previous))
            {
                _entries[normalised] = entry;
            }
            else
            {
                _entries[normalised] = entry;
                IncrementChordPrefixLocked(chordPrefix);
            }
        }

        if (previous is not null) {
            FrontComposerDiagnosticLog.ShortcutDuplicateRegistrationReplaced(
                _logger,
                FcDiagnosticIds.HFC2108_ShortcutConflict,
                normalised,
                previous.DescriptionKey,
                descriptionKey,
                previous.CallSiteFile,
                previous.CallSiteLine,
                callSiteFile,
                callSiteLine);
        }

        return new RegistrationDisposable(this, entry);
    }

    /// <inheritdoc />
    public IReadOnlyList<ShortcutRegistration> GetRegistrations()
        => [.. _entries.Values
            .OrderBy(static e => e.Binding, StringComparer.Ordinal)
            .Select(static e => new ShortcutRegistration(e.Binding, e.DescriptionKey, e.NormalisedLabel, e.RouteUrl))];

    /// <inheritdoc />
    public async Task<bool> TryInvokeAsync(KeyboardEventArgs e) {
        ArgumentNullException.ThrowIfNull(e);

        // Post-dispose calls are benign (cleared _entries would miss every lookup), but explicitly
        // guarding keeps the chord-timer allocation path from racing circuit teardown. The
        // authoritative check also happens inside `_chordSync` below before any timer allocation.
        if (Volatile.Read(ref _disposed) == 1) {
            return false;
        }

        // Skip auto-repeat keystrokes — holding a chord-prefix letter like `g` would otherwise
        // allocate a fresh chord timer per tick, bump the generation, and reset pending state
        // unpredictably. The first press establishes the pending key; subsequent repeats no-op.
        if (e.Repeat) {
            return false;
        }

        if (!ShortcutBinding.TryFromKeyboardEvent(e, out string binding)) {
            return false;
        }

        // Fast-path: modifier-bearing combos NEVER form chord continuations (D4 sub-decision d).
        // Shift that only typed a non-letter character was normalised out of the binding, so a
        // shifted '/' follows the same chord rules as a bare '/'.
        bool hasModifier = e.CtrlKey || e.AltKey || e.MetaKey || binding.Contains("shift+", StringComparison.Ordinal);
        if (hasModifier) {
            ClearPending();
            return await TryInvokeBindingAsync(binding).ConfigureAwait(false);
        }

        // Bare-letter path: chord FSM.
        string? completed = null;
        bool chordMismatch = false;
        lock (_chordSync) {
            // Re-check disposed inside the lock — circuit-teardown that flips `_disposed` between
            // the early guard and here must not be able to allocate a timer on a cleared service.
            if (_disposed == 1) {
                return false;
            }

            if (_pendingFirstKey is { } pending) {
                string composite = $"{pending} {binding}";
                if (_entries.ContainsKey(composite)) {
                    completed = composite;
                    DisposeTimerLocked();
                    _pendingFirstKey = null;
                }
                else {
                    DisposeTimerLocked();
                    _pendingFirstKey = null;
                    chordMismatch = true;

                    // Re-evaluate the new key as a fresh single-key lookup. Bare letters cannot be
                    // single-key bindings (Normalize forbids them), so this only fires if a future
                    // binding form is added — the lookup is a safe no-op today.
                }
            }

            if (completed is null && IsChordPrefix(binding)) {
                long generation = ++_pendingGeneration;
                _pendingFirstKey = binding;
                DisposeTimerLocked();
                _chordTimer = _timeProvider.CreateTimer(
                    static state => {
                        var timerState = (ChordTimerState)state!;
                        ShortcutService self = timerState.Owner;
                        lock (self._chordSync) {
                            if (timerState.Generation != self._pendingGeneration) {
                                return;
                            }

                            self._pendingFirstKey = null;
                            self.DisposeTimerLocked();
                        }
                    },
                    new ChordTimerState(this, generation),
                    TimeSpan.FromMilliseconds(ChordTimeoutMilliseconds),
                    Timeout.InfiniteTimeSpan);
            }
        }

        if (completed is not null) {
            return await TryInvokeBindingAsync(completed).ConfigureAwait(false);
        }

        if (chordMismatch) {
            return false;
        }

        // Non-letter single-key bindings such as `/` do not participate in chords.
        return await TryInvokeBindingAsync(binding).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public void Dispose() {
        // Atomic — two concurrent Dispose calls (e.g., circuit teardown interleaved with
        // IAsyncDisposable cascades) cannot both observe zero and double-run the clear path.
        if (Interlocked.Exchange(ref _disposed, 1) == 1) {
            return;
        }

        lock (_chordSync)
        {
            DisposeTimerLocked();
            _pendingFirstKey = null;
            _entries.Clear();
            _chordPrefixCounts.Clear();
        }
    }

    private async Task<bool> TryInvokeBindingAsync(string binding) {
        if (!_entries.TryGetValue(binding, out ShortcutEntry? entry)) {
            return false;
        }

        try {
            Task? handlerTask = entry.Handler();
            if (handlerTask is null) {
                // Contract: Func<Task> should not return null, but guard to prevent an NRE from
                // bypassing the HFC2109 handler-fault path. Treat as "handler completed synchronously".
                return true;
            }

            await handlerTask.ConfigureAwait(false);
            return true;
        }
        catch (Exception ex) {
            FrontComposerWarningLog.ShortcutHandlerFailed(
                _logger,
                FcDiagnosticIds.HFC2109_ShortcutHandlerFault,
                entry.Binding,
                entry.DescriptionKey,
                ex);
            return true;
        }
    }

    private bool IsChordPrefix(string binding)
        // Caller must hold _chordSync. O(1) zero-allocation lookup maintained by Register/Remove/Dispose.
        => _chordPrefixCounts.ContainsKey(binding);

    private static string? ExtractChordPrefix(string normalisedBinding)
    {
        int separatorIndex = normalisedBinding.IndexOf(' ');
        return separatorIndex > 0 ? normalisedBinding[..separatorIndex] : null;
    }

    private void IncrementChordPrefixLocked(string? prefix)
    {
        if (prefix is null)
        {
            return;
        }

        _ = _chordPrefixCounts.TryGetValue(prefix, out int count);
        _chordPrefixCounts[prefix] = count + 1;
    }

    private void DecrementChordPrefixLocked(string? prefix)
    {
        if (prefix is null || !_chordPrefixCounts.TryGetValue(prefix, out int count))
        {
            return;
        }

        if (count <= 1)
        {
            _ = _chordPrefixCounts.Remove(prefix);
        }
        else
        {
            _chordPrefixCounts[prefix] = count - 1;
        }
    }

    private void ClearPending() {
        lock (_chordSync) {
            _pendingFirstKey = null;
            DisposeTimerLocked();
        }
    }

    private void DisposeTimerLocked() {
        ITimer? timer = _chordTimer;
        if (timer is null) {
            return;
        }

        _chordTimer = null;
        try {
            timer.Dispose();
        }
        catch (ObjectDisposedException) {
            // Already disposed by a racing callback — safe to ignore.
        }
    }

    private void RemoveIfMatches(ShortcutEntry entry)
    {
        // Only remove the binding slot if the live entry is the one being disposed — a replacement
        // registration must survive disposal of the original (D3 sub-decision: dispose targets the
        // original entry, not the slot). Serialised under _chordSync so the entry removal and
        // chord-prefix count decrement are atomic with respect to Register/Dispose/IsChordPrefix.
        lock (_chordSync)
        {
            if (_entries.TryGetValue(entry.Binding, out ShortcutEntry? current)
                && ReferenceEquals(current, entry)
                && _entries.TryRemove(entry.Binding, out _))
            {
                DecrementChordPrefixLocked(entry.ChordPrefix);
            }
        }
    }

    private sealed record ShortcutEntry(
        string Binding,
        string? ChordPrefix,
        string DescriptionKey,
        string NormalisedLabel,
        string? RouteUrl,
        Func<Task> Handler,
        string CallSiteFile,
        int CallSiteLine);

    private sealed record ChordTimerState(ShortcutService Owner, long Generation);

    private sealed class RegistrationDisposable : IDisposable
    {
        public static readonly IDisposable NoOp = new RegistrationDisposable();

        private readonly ShortcutService? _owner;
        private readonly ShortcutEntry? _entry;
        private int _disposed;

        private RegistrationDisposable()
        {
            _disposed = 1;
        }

        public RegistrationDisposable(ShortcutService owner, ShortcutEntry entry)
        {
            _owner = owner;
            _entry = entry;
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                _owner!.RemoveIfMatches(_entry!);
            }
        }
    }
}
