using System.Collections.Immutable;

namespace Hexalith.FrontComposer.Shell.State.CommandPalette;

/// <summary>
/// Fluxor state record for the framework-owned command palette (Story 3-4 D6 / D11 / D12 / D20
/// and Story 3-6 D19 deviation).
/// </summary>
/// <remarks>
/// <para>
/// <see cref="IsOpen"/> shadows <c>IDialogService</c>'s internal state for the shortcut-arbitration
/// path (D12 idempotent open). Every dismiss path eventually flips this back to
/// <see langword="false"/> via <c>PaletteClosedAction</c> (D11 dismiss-path coherence).
/// </para>
/// <para>
/// <see cref="RecentRouteUrls"/> and their labels are persisted under
/// <c>{tenantId}:{userId}:palette-recent:v2</c> (D10). <see cref="Results"/> is transient.
/// </para>
/// </remarks>
/// <param name="IsOpen">Whether the palette dialog is currently open.</param>
/// <param name="Query">The current search query (raw user input, not the alias-canonicalised form).</param>
/// <param name="Results">The current ranked result set.</param>
/// <param name="RecentRouteUrls">Ring buffer of recently-visited routes (max 5, most-recent-first).</param>
/// <param name="SelectedIndex">The flat index of the currently-selected result (clamped to <c>[0, Results.Length - 1]</c>).</param>
/// <param name="LoadState">Whether a debounce is in flight.</param>
/// <param name="HydrationState">
/// Transient three-state hydration marker (Story 3-6 D19). Initial value <see cref="HydrationState.Idle"/>;
/// flips <c>Idle → Hydrating → Hydrated</c> via dedicated reducers. NEVER persisted. Re-hydrate
/// via <c>StorageReadyAction</c> only runs when this is <see cref="HydrationState.Idle"/>.
/// </param>
public sealed record FrontComposerCommandPaletteState(
    bool IsOpen,
    string Query,
    ImmutableArray<PaletteResult> Results,
    ImmutableArray<string> RecentRouteUrls,
    int SelectedIndex,
    PaletteLoadState LoadState,
    HydrationState HydrationState = HydrationState.Idle) {
    internal long ScopeGeneration { get; init; }

    /// <summary>The current support-safe denial heading kind, if activation was refused.</summary>
    public PaletteActivationDenialKind? ActivationDenial { get; init; }

    /// <summary>Changes once for each denied activation so its focused heading can be refocused.</summary>
    public long ActivationDenialVersion { get; init; }

    /// <summary>Changes once for each navigation failure while the palette stays open.</summary>
    public long ActivationFailureVersion { get; init; }

    internal long InformationalShortcutVersion { get; init; }

    /// <summary>Monotonically increments for each accepted query change while the palette is open.</summary>
    internal long QueryRevision { get; init; }

    internal static ImmutableDictionary<string, string> EmptyRecentRouteLabels { get; } =
        ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase);

    internal ImmutableDictionary<string, string> RecentRouteLabels { get; init; } = EmptyRecentRouteLabels;

    internal string GetRecentRouteLabel(string url) => RecentRouteLabels.GetValueOrDefault(url, url);

    /// <summary>Maximum size of the recent-route ring buffer (Story 3-4 D10).</summary>
    public const int RingBufferCap = 5;
}
