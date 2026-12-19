using System.Collections.Immutable;

using Fluxor;
using Hexalith.FrontComposer.Shell.State.Navigation;

namespace Hexalith.FrontComposer.Shell.State.CommandPalette;

/// <summary>
/// Pure static reducers for <see cref="FrontComposerCommandPaletteState"/> (Story 3-4 D6 / D8 / D11 / D20).
/// </summary>
/// <remarks>
/// Reducers do NOT compute scores — the producer effect pre-resolves
/// <see cref="PaletteResultsComputedAction.Results"/> before dispatching (D8 — mirrors Story 3-3
/// ADR-039 purity invariant).
/// </remarks>
public static class CommandPaletteReducers {
    /// <summary>Invalidates prior-scope hydration before the palette-specific reload starts.</summary>
    [ReducerMethod]
    public static FrontComposerCommandPaletteState ReduceScopeChanged(
        FrontComposerCommandPaletteState state,
        ScopeChangedAction action) {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(action);
        return state with {
            IsOpen = false,
            Query = string.Empty,
            Results = ImmutableArray<PaletteResult>.Empty,
            RecentRouteUrls = ImmutableArray<string>.Empty,
            RecentRouteLabels = FrontComposerCommandPaletteState.EmptyRecentRouteLabels,
            SelectedIndex = 0,
            LoadState = PaletteLoadState.Idle,
            HydrationState = HydrationState.Idle,
            ScopeGeneration = state.ScopeGeneration + 1,
            ActivationDenial = null,
        };
    }

    /// <summary>
    /// Sets <see cref="FrontComposerCommandPaletteState.IsOpen"/> = <see langword="true"/> while
    /// preserving every other field (queries / results pre-population happen via the effect).
    /// </summary>
    /// <param name="state">The current palette state.</param>
    /// <param name="action">The palette-opened action.</param>
    /// <returns>A new state with the dialog open.</returns>
    [ReducerMethod]
    public static FrontComposerCommandPaletteState ReducePaletteOpened(
        FrontComposerCommandPaletteState state,
        PaletteOpenedAction action) {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(action);
        // P3 (Pass-6): explicitly reset Query/Results/SelectedIndex on every open so a programmatic
        // re-open path (test seam, future bell-icon trigger) cannot resurrect stale state from a
        // previous open that bypassed PaletteClosedAction.
        return state with {
            IsOpen = true,
            Query = string.Empty,
            Results = ImmutableArray<PaletteResult>.Empty,
            SelectedIndex = 0,
            LoadState = PaletteLoadState.Idle,
            ActivationDenial = null,
        };
    }

    /// <summary>
    /// Resets <see cref="FrontComposerCommandPaletteState.IsOpen"/> to <see langword="false"/> AND
    /// clears the in-flight query / result set so a subsequent open starts fresh.
    /// </summary>
    /// <param name="state">The current palette state.</param>
    /// <param name="action">The palette-closed action.</param>
    /// <returns>A new state with the dialog closed.</returns>
    [ReducerMethod]
    public static FrontComposerCommandPaletteState ReducePaletteClosed(
        FrontComposerCommandPaletteState state,
        PaletteClosedAction action) {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(action);
        return state with {
            IsOpen = false,
            Query = string.Empty,
            Results = ImmutableArray<PaletteResult>.Empty,
            SelectedIndex = 0,
            LoadState = PaletteLoadState.Idle,
            ActivationDenial = null,
        };
    }

    /// <summary>
    /// Records the new query and flips <see cref="FrontComposerCommandPaletteState.LoadState"/> to
    /// <see cref="PaletteLoadState.Searching"/>.
    /// </summary>
    /// <param name="state">The current palette state.</param>
    /// <param name="action">The query-changed action.</param>
    /// <returns>A new state with the query and a Searching load flag.</returns>
    [ReducerMethod]
    public static FrontComposerCommandPaletteState ReducePaletteQueryChanged(
        FrontComposerCommandPaletteState state,
        PaletteQueryChangedAction action) {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(action);
        // P1 (Pass-6): refuse query mutations when the palette is closed. Without this, a stray
        // dispatch (race vs PaletteClosedAction in flight, or sentinel-activation branch racing a
        // parallel close) would leave a closed palette with Query="…" + LoadState=Searching that
        // resurrects on the next open.
        if (!state.IsOpen) {
            return state;
        }

        return state with {
            Query = action.Query,
            LoadState = PaletteLoadState.Searching,
            ActivationDenial = null,
            QueryRevision = state.QueryRevision + 1,
        };
    }

    /// <summary>Displays the existing denial heading without closing or clearing the query.</summary>
    [ReducerMethod]
    public static FrontComposerCommandPaletteState ReduceActivationDenied(
        FrontComposerCommandPaletteState state,
        PaletteActivationDeniedAction action)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(action);
        return state.IsOpen
            ? state with { ActivationDenial = action.Kind, ActivationDenialVersion = state.ActivationDenialVersion + 1 }
            : state;
    }

    /// <summary>Records a failed navigation while keeping the current palette query editable.</summary>
    [ReducerMethod]
    public static FrontComposerCommandPaletteState ReduceActivationFailed(
        FrontComposerCommandPaletteState state,
        PaletteActivationFailedAction action)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(action);
        return state.IsOpen
            ? state with { ActivationFailureVersion = state.ActivationFailureVersion + 1 }
            : state;
    }

    /// <summary>Signals a new announcement for an informational shortcut in the current results.</summary>
    [ReducerMethod]
    public static FrontComposerCommandPaletteState ReduceInformationalShortcutActivated(
        FrontComposerCommandPaletteState state,
        PaletteInformationalShortcutActivatedAction action)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(action);
        return state.IsOpen
            && state.LoadState != PaletteLoadState.Searching
            && HydrationScopeGeneration.IsCurrent(state.ScopeGeneration, action.OriginScopeGeneration)
            && string.Equals(state.Query, action.Query, StringComparison.Ordinal)
            ? state with { InformationalShortcutVersion = state.InformationalShortcutVersion + 1 }
            : state;
    }

    /// <summary>
    /// Assigns the pre-computed <see cref="PaletteResultsComputedAction.Results"/>. The D20
    /// stale-result guard refuses assignments that arrive after the palette closed
    /// (<see cref="FrontComposerCommandPaletteState.IsOpen"/> is <see langword="false"/>).
    /// </summary>
    /// <param name="state">The current palette state.</param>
    /// <param name="action">The results-computed action.</param>
    /// <returns>The new state with results assigned, or the unchanged state when D20 fires.</returns>
    [ReducerMethod]
    public static FrontComposerCommandPaletteState ReducePaletteResultsComputed(
        FrontComposerCommandPaletteState state,
        PaletteResultsComputedAction action) {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(action);
        if (!state.IsOpen || !HydrationScopeGeneration.IsCurrent(state.ScopeGeneration, action.OriginScopeGeneration)) {
            // D20 — refuse assignments after close so a re-open does not flash stale results.
            return state;
        }

        // Stale-computation guard: a late-arriving scoring pass for an earlier query must not
        // overwrite the result set now bound to a newer query (debounce CTS race).
        if (!string.Equals(state.Query, action.Query, StringComparison.Ordinal)) {
            return state;
        }

        // DN4 — preserve the user's arrow-selection when the new Results still spans it,
        // instead of hard-resetting to 0 on every query refinement.
        // P30 (Pass-6): collapsed redundant double-branch — when action.Results is empty,
        // Math.Clamp(_, 0, action.Results.Length - 1) would clamp to 0 anyway, so a single
        // ternary is equivalent and clearer.
        int preservedIndex = action.Results.IsEmpty
            ? 0
            : Math.Clamp(state.SelectedIndex, 0, action.Results.Length - 1);

        return state with {
            Results = action.Results,
            SelectedIndex = preservedIndex,
            LoadState = PaletteLoadState.Ready,
        };
    }

    /// <summary>
    /// Clamps the selected index to <c>[0, Results.Length - 1]</c>. No-op on empty result set.
    /// No wrap-around in v1.
    /// </summary>
    /// <param name="state">The current palette state.</param>
    /// <param name="action">The selection-moved action.</param>
    /// <returns>A new state with the clamped selected index.</returns>
    [ReducerMethod]
    public static FrontComposerCommandPaletteState ReducePaletteSelectionMoved(
        FrontComposerCommandPaletteState state,
        PaletteSelectionMovedAction action) {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(action);
        if (state.Results.IsEmpty) {
            return state;
        }

        int candidate = state.SelectedIndex + action.Delta;
        int clamped = Math.Clamp(candidate, 0, state.Results.Length - 1);
        return clamped == state.SelectedIndex
            ? state
            : state with { SelectedIndex = clamped };
    }

    /// <summary>
    /// Marks an activation (no state mutation today — the effect handles navigation + recent-route
    /// dispatch). The reducer exists so Fluxor's pipeline observes the action; future state additions
    /// (e.g., a "last-activated" field) layer here.
    /// </summary>
    /// <param name="state">The current palette state.</param>
    /// <param name="action">The result-activated action.</param>
    /// <returns>The state unchanged.</returns>
    [ReducerMethod]
    public static FrontComposerCommandPaletteState ReducePaletteResultActivated(
        FrontComposerCommandPaletteState state,
        PaletteResultActivatedAction action) {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(action);
        return state;
    }

    /// <summary>
    /// Prepends the visited route to the ring buffer (max 5, de-dup on exact string match)
    /// (Story 3-4 D10).
    /// </summary>
    /// <param name="state">The current palette state.</param>
    /// <param name="action">The recent-route-visited action.</param>
    /// <returns>A new state with the ring buffer updated.</returns>
    [ReducerMethod]
    public static FrontComposerCommandPaletteState ReduceRecentRouteVisited(
        FrontComposerCommandPaletteState state,
        RecentRouteVisitedAction action) {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(action);
        if (!HydrationScopeGeneration.IsCurrent(state.ScopeGeneration, action.OriginScopeGeneration)) {
            return state;
        }
        // P14 (2026-04-21 pass-3): OrdinalIgnoreCase dedupe — Blazor's default routing is
        // case-insensitive, so `/Counter` and `/counter` resolve to the same view. Using Ordinal
        // here allowed the ring buffer to fill with near-duplicates differing only in case.
        ImmutableArray<string> updated = state.RecentRouteUrls.Remove(action.Url, StringComparer.OrdinalIgnoreCase).Insert(0, action.Url);
        ImmutableDictionary<string, string> labels = state.RecentRouteLabels;
        if (!string.IsNullOrWhiteSpace(action.DisplayLabel)) {
            labels = labels.SetItem(action.Url, action.DisplayLabel);
        }
        if (updated.Length > FrontComposerCommandPaletteState.RingBufferCap) {
            labels = labels.RemoveRange(updated.Skip(FrontComposerCommandPaletteState.RingBufferCap));
            updated = [.. updated.Take(FrontComposerCommandPaletteState.RingBufferCap)];
        }

        return state with { RecentRouteUrls = updated, RecentRouteLabels = labels };
    }

    /// <summary>
    /// Replaces <see cref="FrontComposerCommandPaletteState.RecentRouteUrls"/> wholesale from the
    /// hydrate payload. Does NOT trigger re-persistence (ADR-038 mirror).
    /// </summary>
    /// <param name="state">The current palette state.</param>
    /// <param name="action">The hydrated action.</param>
    /// <returns>A new state with the hydrated ring buffer assigned.</returns>
    [ReducerMethod]
    public static FrontComposerCommandPaletteState ReducePaletteHydrated(
        FrontComposerCommandPaletteState state,
        PaletteHydratedAction action) {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(action);
        if (!HydrationScopeGeneration.IsCurrent(state.ScopeGeneration, action.OriginScopeGeneration)) {
            return state;
        }

        // Hydrate-vs-first-visit race: if the user activated a palette result before storage
        // completed, that route is already in state. Do NOT overwrite with the (now-stale)
        // pre-visit hydrate payload.
        if (!state.RecentRouteUrls.IsEmpty) {
            return state;
        }

        // Cap tampered / schema-drifted blobs at RingBufferCap so the ring buffer invariant
        // survives untrusted storage contents.
        ImmutableArray<string> capped = action.RecentRouteUrls.Length > FrontComposerCommandPaletteState.RingBufferCap
            ? [.. action.RecentRouteUrls.Take(FrontComposerCommandPaletteState.RingBufferCap)]
            : action.RecentRouteUrls;
        return state with { RecentRouteUrls = capped, RecentRouteLabels = action.RecentRouteLabels };
    }

    /// <summary>
    /// Clears per-user state when the persistence scope (tenant/user) changes mid-circuit (DN2).
    /// The hydrate effect then repopulates from the new scope's storage partition.
    /// </summary>
    /// <param name="state">The current palette state.</param>
    /// <param name="action">The scope-changed action.</param>
    /// <returns>A new state with the ring buffer cleared.</returns>
    [ReducerMethod]
    public static FrontComposerCommandPaletteState ReducePaletteScopeChanged(
        FrontComposerCommandPaletteState state,
        PaletteScopeChangedAction action) {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(action);
        // P33 (Pass-6 C2-D3): fail-closed clear of all per-scope state on tenant/user change.
        // Aligns with feedback_tenant_isolation_fail_closed — never let cross-tenant Results,
        // Query, or selection survive a scope flip. Hydrate effect repopulates from new scope.
        // P3 (Pass-1 review): also clear IsOpen so a palette open at flip time does not bleed
        // OLD-tenant input through ReducePaletteQueryChanged's IsOpen precondition.
        // P4 (Pass-1 review): reset HydrationState=Idle so the post-flip hydrate properly
        // broadcasts Hydrating and Story 3-6's StorageReady recovery hook stays rearmed.
        return state with {
            IsOpen = false,
            HydrationState = HydrationState.Idle,
            RecentRouteUrls = ImmutableArray<string>.Empty,
            RecentRouteLabels = FrontComposerCommandPaletteState.EmptyRecentRouteLabels,
            Results = ImmutableArray<PaletteResult>.Empty,
            Query = string.Empty,
            SelectedIndex = 0,
            LoadState = PaletteLoadState.Idle,
        };
    }

    /// <summary>
    /// Flips <see cref="FrontComposerCommandPaletteState.HydrationState"/> from
    /// <see cref="HydrationState.Idle"/> to
    /// <see cref="HydrationState.Hydrating"/> at the start of the hydrate path
    /// (Story 3-6 D19). No-op when already <c>Hydrated</c>.
    /// </summary>
    /// <param name="state">The current palette state.</param>
    /// <param name="action">The palette-hydrating action.</param>
    /// <returns>A new state with <c>HydrationState = Hydrating</c> when transitioning from <c>Idle</c>.</returns>
    [ReducerMethod]
    public static FrontComposerCommandPaletteState ReducePaletteHydrating(
        FrontComposerCommandPaletteState state,
        PaletteHydratingAction action) {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(action);
        if (!HydrationScopeGeneration.IsCurrent(state.ScopeGeneration, action.OriginScopeGeneration)) {
            return state;
        }

        return state.HydrationState == HydrationState.Hydrated
            ? state
            : state with { HydrationState = HydrationState.Hydrating };
    }

    /// <summary>
    /// Flips <see cref="FrontComposerCommandPaletteState.HydrationState"/> to
    /// <see cref="HydrationState.Hydrated"/> at the end of the hydrate path
    /// (Story 3-6 D19). Called on BOTH happy path AND fail-closed path.
    /// </summary>
    /// <param name="state">The current palette state.</param>
    /// <param name="action">The palette-hydrated-completed action.</param>
    /// <returns>A new state with <c>HydrationState = Hydrated</c>.</returns>
    [ReducerMethod]
    public static FrontComposerCommandPaletteState ReducePaletteHydratedCompleted(
        FrontComposerCommandPaletteState state,
        PaletteHydratedCompletedAction action) {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(action);
        if (!HydrationScopeGeneration.IsCurrent(state.ScopeGeneration, action.OriginScopeGeneration)) {
            return state;
        }

        return state.HydrationState == HydrationState.Hydrated
            ? state
            : state with { HydrationState = HydrationState.Hydrated };
    }
}
