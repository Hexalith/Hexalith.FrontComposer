using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

using Fluxor;

using Hexalith.FrontComposer.Contracts.Diagnostics;
using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Contracts.Registration;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Contracts.Shortcuts;
using Hexalith.FrontComposer.Contracts.Storage;
using Hexalith.FrontComposer.Shell.Infrastructure.Telemetry;
using Hexalith.FrontComposer.Shell.Resources;
using Hexalith.FrontComposer.Shell.Routing;
using Hexalith.FrontComposer.Shell.Services;
using Hexalith.FrontComposer.Shell.Services.Authorization;
using Hexalith.FrontComposer.Shell.State.Navigation;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;

namespace Hexalith.FrontComposer.Shell.State.CommandPalette;

/// <summary>
/// Async side effects for the command palette: 150 ms debounced fuzzy scoring (D7 / D8 / D9), recent
/// route ring-buffer persistence with fail-closed scope guard (D10), discoverable shortcuts entry +
/// alias canonicalisation (D23), stale-result cancellation (D20), and FullPage-route filtering (D21).
/// </summary>
/// <remarks>
/// Implements <see cref="IDisposable"/> so the per-dispatch <see cref="CancellationTokenSource"/>
/// is disposed when the circuit tears down.
/// </remarks>
public sealed class CommandPaletteEffects : IDisposable {
    private const string FeatureSegment = "palette-recent";
    private const string RecentRouteVersion = "v2";
    private const string DirectionHydrate = "hydrate";
    private const string DirectionPersist = "persist";
    private const int DebounceMilliseconds = 150;
    private const int TopResultCap = 50;
    private const int ContextualBonus = 15;

    /// <summary>
    /// Upper bound on how long <see cref="HandleRecentRouteVisited"/> waits for the persist gate
    /// (<see cref="_persistGate"/>) before dropping the payload as stale (Pass-1 P1). 2 seconds is
    /// generous for any reasonable browser-storage round-trip; persist failure is non-fatal — the
    /// next activation queues a fresher payload.
    /// </summary>
    private static readonly TimeSpan PersistGateTimeout = TimeSpan.FromSeconds(2);

    private static readonly string[] _shortcutAliases = ["?", "help", "keys", "kb", "shortcut"];
    private static readonly string[] _frenchShortcutAliases = ["aide", "clés", "cles", "raccourci", "raccourcis", "raccourcis clavier"];
    private const string ShortcutsCanonicalQuery = "shortcuts";

    /// <summary>Sentinel <c>CommandTypeName</c> for the synthetic "Keyboard Shortcuts" entry (D23).</summary>
    public const string KeyboardShortcutsSentinel = "@shortcuts";

    private readonly IState<FrontComposerNavigationState> _navState;
    private readonly IState<FrontComposerCommandPaletteState> _paletteState;
    private readonly ILogger<CommandPaletteEffects> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly object _ctsSync = new();
    private readonly SemaphoreSlim _persistGate = new(1, 1);
    private CancellationTokenSource? _queryCts;
    private long _activationAttemptVersion;
    private bool _disposed;
    private int _evaluatorMissingLogged;

    /// <summary>
    /// Initialises a new instance of the <see cref="CommandPaletteEffects"/> class.
    /// </summary>
    /// <param name="navState">Cross-feature read of the current bounded context for the contextual bonus.</param>
    /// <param name="paletteState">Intra-feature read of the current results / IsOpen / recent buffer.</param>
    /// <param name="logger">Logger for HFC2105 / HFC2110 / HFC2111 diagnostics.</param>
    /// <param name="serviceProvider">Lazy-resolves all non-Fluxor-core dependencies so the effect survives in unit-test fixtures that bypass <c>AddHexalithFrontComposer</c>.</param>
    public CommandPaletteEffects(
        IState<FrontComposerNavigationState> navState,
        IState<FrontComposerCommandPaletteState> paletteState,
        ILogger<CommandPaletteEffects> logger,
        IServiceProvider serviceProvider) {
        ArgumentNullException.ThrowIfNull(navState);
        ArgumentNullException.ThrowIfNull(paletteState);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(serviceProvider);

        _navState = navState;
        _paletteState = paletteState;
        _logger = logger;
        _serviceProvider = serviceProvider;
        // P13 (2026-04-21 pass-3): cache the TimeProvider once at construction. The prior per-dispatch
        // GetService<TimeProvider>() resolution could return different providers across the lifetime
        // of a single debounce cycle if the test harness rewired DI mid-flight, and split the chord
        // timer (ShortcutService, ctor-injected) from the debounce timer (effect, previously
        // per-dispatch) on different clocks.
        Time = serviceProvider.GetService<TimeProvider>() ?? TimeProvider.System;
    }

    private TimeProvider Time { get; }

    private string NewCorrelationId()
        => TryGetService<IUlidFactory>()?.NewUlid() ?? Guid.NewGuid().ToString("N");

    private string ResolveLocalised(string key, string fallback) {
        IStringLocalizer<FcShellResources>? localizer = TryGetService<IStringLocalizer<FcShellResources>>();
        if (localizer is null) {
            return fallback;
        }

        Microsoft.Extensions.Localization.LocalizedString result = localizer[key];
        return result.ResourceNotFound ? fallback : result.Value;
    }

    // P5 (2026-04-21 pass-3): the scoped IServiceProvider can be disposed mid-effect on circuit
    // teardown — GetService then throws ObjectDisposedException. Previously only the per-manifest
    // scoring loop guarded exceptions; these accessors were naked. Wrap each resolution so effects
    // observe a null dependency (same shape as "unregistered service") instead of blowing up.
    private T? TryGetService<T>() where T : class {
        try {
            return _serviceProvider.GetService<T>();
        }
        catch (ObjectDisposedException) {
            return null;
        }
    }

    private IFrontComposerRegistry? Registry => TryGetService<IFrontComposerRegistry>();

    private IShortcutService? Shortcuts => TryGetService<IShortcutService>();

    private IStorageService? Storage => TryGetService<IStorageService>();

    private IUserContextAccessor? UserContextAccessor => TryGetService<IUserContextAccessor>();

    // Story 11.15 (M19 cluster 4) — the single Scoped StorageScopeResolver, resolved lazily via the
    // same null-tolerant TryGetService pattern as UserContextAccessor. Falls back to a local instance
    // wrapping the (nullable) accessor + logger when the resolver is unregistered (DI-less fixtures),
    // preserving the former fail-closed behavior byte-for-byte.
    private IStorageScopeResolver ScopeResolver =>
        TryGetService<IStorageScopeResolver>() ?? new StorageScopeResolver(UserContextAccessor, _logger);

    /// <summary>
    /// Hydrates the recent-route ring buffer from storage on app initialisation. Read-only — does
    /// NOT trigger re-persistence (ADR-038 mirror). Filters tampered URLs through
    /// <see cref="CommandRouteBuilder.IsInternalRoute"/> per D10.
    /// </summary>
    /// <param name="action">The app-initialised action.</param>
    /// <param name="dispatcher">The Fluxor dispatcher.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    [EffectMethod]
    public async Task HandleAppInitialized(AppInitializedAction action, IDispatcher dispatcher) {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentNullException.ThrowIfNull(dispatcher);
        await HydrateRecentRoutesAsync(dispatcher).ConfigureAwait(false);
    }

    /// <summary>
    /// Re-runs hydrate on <see cref="Navigation.StorageReadyAction"/> iff the palette hydration
    /// state is still <see cref="HydrationState.Idle"/> (Story 3-6 D19).
    /// </summary>
    /// <param name="action">The storage-ready action.</param>
    /// <param name="dispatcher">The Fluxor dispatcher.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    [EffectMethod]
    public async Task HandleStorageReady(Navigation.StorageReadyAction action, IDispatcher dispatcher) {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentNullException.ThrowIfNull(dispatcher);
        if (_paletteState.Value.HydrationState != HydrationState.Idle) {
            return;
        }

        await HydrateRecentRoutesAsync(dispatcher).ConfigureAwait(false);
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicProperties, typeof(PaletteRecentRoute))]
    private async Task HydrateRecentRoutesAsync(IDispatcher dispatcher) {
        long scopeGeneration = _paletteState.Value.ScopeGeneration;
        if (!ScopeResolver.TryResolveScope(out string tenantId, out string userId, "Palette", DirectionHydrate)) {
            return;
        }

        dispatcher.Dispatch(new PaletteHydratingAction { OriginScopeGeneration = scopeGeneration });

        IStorageService? storage = Storage;
        if (storage is null) {
            if (IsHydrationScopeCurrent(tenantId, userId)) {
                dispatcher.Dispatch(new PaletteHydratedCompletedAction { OriginScopeGeneration = scopeGeneration });
            }
            return;
        }

        string key = StorageKeys.BuildKey(tenantId, userId, FeatureSegment, RecentRouteVersion);
        PaletteRecentRoute?[]? stored;
        try {
            stored = await storage.GetAsync<PaletteRecentRoute?[]>(key).ConfigureAwait(false);
            if (stored is null && IsHydrationScopeCurrent(tenantId, userId)) {
                string legacyKey = StorageKeys.BuildKey(tenantId, userId, FeatureSegment);
                string[]? legacy = await storage.GetAsync<string[]>(legacyKey).ConfigureAwait(false);
                stored = legacy?.Select(static url => new PaletteRecentRoute(url, null)).ToArray();
            }

            if (!IsHydrationScopeCurrent(tenantId, userId)) {
                return;
            }
        }
        catch (OperationCanceledException) {
            FrontComposerDiagnosticLog.PaletteHydrationCancelled(_logger);
            if (IsHydrationScopeCurrent(tenantId, userId)) {
                dispatcher.Dispatch(new PaletteHydratedCompletedAction { OriginScopeGeneration = scopeGeneration });
            }
            return;
        }
        catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
            // P8 (Pass-6): distinguish deserialisation/schema corruption from transient I/O so
            // operators can triage HFC2111 without misdiagnosing a network blip as data corruption.
            // P6 (Pass-1 review): InvalidOperationException is too broad to classify as "Corrupt"
            // — Fluxor's dispatcher and IStorageService implementations both throw IOE on lifecycle
            // / disposal races. Map IOE to "Lifecycle" so operators paging on Reason=Corrupt do not
            // mistriage a circuit-teardown event as a data-corruption incident.
            string reason = ex switch {
                IOException => "TransientFailure",
                TimeoutException => "TransientFailure",
                System.Text.Json.JsonException => "Corrupt",
                FormatException => "Corrupt",
                InvalidOperationException => "Lifecycle",
                _ => "Unknown",
            };
            FrontComposerDiagnosticLog.PaletteHydrationErrored(
                _logger,
                ex,
                FcDiagnosticIds.HFC2111_PaletteHydrationEmpty,
                reason);
            if (IsHydrationScopeCurrent(tenantId, userId)) {
                dispatcher.Dispatch(new PaletteHydratedCompletedAction { OriginScopeGeneration = scopeGeneration });
            }
            return;
        }

        if (stored is null || stored.Length == 0) {
            FrontComposerDiagnosticLog.PaletteHydrationEmpty(
                _logger,
                FcDiagnosticIds.HFC2111_PaletteHydrationEmpty,
                "Empty");
            dispatcher.Dispatch(new PaletteHydratedCompletedAction { OriginScopeGeneration = scopeGeneration });
            return;
        }

        // P6 (Pass-6): dedupe identical filtered entries — older code paths or storage corruption
        // could persist duplicates; the reducer dedupes on visit but NOT on hydrate.
        PaletteRecentRoute[] filtered = [.. stored
            .OfType<PaletteRecentRoute>()
            .Where(static route => IsAdvertisableRecentRoute(route.Url))
            .DistinctBy(static route => route.Url, StringComparer.OrdinalIgnoreCase)];
        int rejected = stored.Length - filtered.Length;
        if (rejected > 0) {
            FrontComposerDiagnosticLog.PaletteRecentRouteEntriesRejected(
                _logger,
                FcDiagnosticIds.HFC2111_PaletteHydrationEmpty,
                rejected,
                stored.Length,
                "Tampered");
        }

        // Cap tampered / schema-drifted blobs at RingBufferCap so untrusted storage contents
        // cannot seed an unbounded in-memory buffer.
        if (filtered.Length > FrontComposerCommandPaletteState.RingBufferCap) {
            filtered = [.. filtered.Take(FrontComposerCommandPaletteState.RingBufferCap)];
        }

        if (filtered.Length > 0) {
            dispatcher.Dispatch(new PaletteHydratedAction([.. filtered.Select(static route => route.Url)]) {
                OriginScopeGeneration = scopeGeneration,
                RecentRouteLabels = filtered.Where(static route => !string.IsNullOrWhiteSpace(route.Label))
                    .ToImmutableDictionary(static route => route.Url, static route => route.Label!, StringComparer.OrdinalIgnoreCase),
            });
        }

        dispatcher.Dispatch(new PaletteHydratedCompletedAction { OriginScopeGeneration = scopeGeneration });
    }

    private bool IsHydrationScopeCurrent(string tenantId, string userId)
        => ScopeResolver.TryResolveScope(out string currentTenant, out string currentUser, "Palette", DirectionHydrate)
            && string.Equals(currentTenant, tenantId, StringComparison.Ordinal)
            && string.Equals(currentUser, userId, StringComparison.Ordinal);

    private static bool IsAdvertisableRecentRoute(string? route) {
        if (route is null || !CommandRouteBuilder.IsInternalRoute(route)) {
            return false;
        }

        int suffixIndex = route.IndexOfAny(['?', '#']);
        ReadOnlySpan<char> path = suffixIndex >= 0 ? route.AsSpan(0, suffixIndex) : route.AsSpan();
        return !path.TrimStart('/').StartsWith("domain/", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Handles palette open — pre-populates the result list with the synthetic "Keyboard Shortcuts"
    /// entry (D23), recent routes, and a default top-20 projections preview.
    /// </summary>
    /// <param name="action">The palette-opened action.</param>
    /// <param name="dispatcher">The Fluxor dispatcher.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    [EffectMethod]
    public Task HandlePaletteOpened(PaletteOpenedAction action, IDispatcher dispatcher) {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentNullException.ThrowIfNull(dispatcher);

        long scopeGeneration = _paletteState.Value.ScopeGeneration;
        dispatcher.Dispatch(new PaletteResultsComputedAction(string.Empty, BuildDefaultResults()) { OriginScopeGeneration = scopeGeneration });
        return Task.CompletedTask;
    }

    /// <summary>
    /// Cancels the in-flight debounce when the palette closes (D20 stale-result guard upstream half).
    /// </summary>
    /// <param name="action">The palette-closed action.</param>
    /// <param name="dispatcher">The Fluxor dispatcher (unused — required by Fluxor signature).</param>
    /// <returns>A completed task.</returns>
    [EffectMethod]
    public Task HandlePaletteClosed(PaletteClosedAction action, IDispatcher dispatcher) {
        ArgumentNullException.ThrowIfNull(action);
        CancelInFlightQuery();
        return Task.CompletedTask;
    }

    /// <summary>
    /// Debounces 150 ms then either bypasses scoring for the "shortcuts" alias (D23) or runs the
    /// pure scorer + contextual bonus + top-N pass (D7 / D8). Filters unreachable commands via
    /// <see cref="IFrontComposerRegistry.HasFullPageRoute"/> (D21).
    /// </summary>
    /// <param name="action">The query-changed action.</param>
    /// <param name="dispatcher">The Fluxor dispatcher.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    [EffectMethod]
    public async Task HandlePaletteQueryChanged(PaletteQueryChangedAction action, IDispatcher dispatcher) {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentNullException.ThrowIfNull(dispatcher);

        long scopeGeneration = _paletteState.Value.ScopeGeneration;
        CancellationToken queryToken = ReplaceQueryToken();

        try {
            await Task.Delay(TimeSpan.FromMilliseconds(DebounceMilliseconds), Time, queryToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) {
            return;
        }

        if (queryToken.IsCancellationRequested) {
            return;
        }

        string canonical = ResolveShortcutAliasQuery(action.Query).Trim();

        if (string.IsNullOrWhiteSpace(canonical)) {
            dispatcher.Dispatch(new PaletteResultsComputedAction(action.Query, BuildDefaultResults()) { OriginScopeGeneration = scopeGeneration });
            return;
        }

        if (string.Equals(canonical, ShortcutsCanonicalQuery, StringComparison.OrdinalIgnoreCase)) {
            IShortcutService? shortcuts = Shortcuts;
            if (shortcuts is null) {
                // P10 (Pass-6): log when the alias bypass falls through to an empty result set
                // because IShortcutService is unregistered. Adopters who forget the registration
                // saw silent UX degradation (typing "?" produced an empty list with no clue why).
                FrontComposerWarningLog.PaletteShortcutServiceMissing(
                    _logger,
                    FcDiagnosticIds.HFC2110_PaletteScoringFault);
                dispatcher.Dispatch(new PaletteResultsComputedAction(action.Query, ImmutableArray<PaletteResult>.Empty) { OriginScopeGeneration = scopeGeneration });
                return;
            }

            ImmutableArray<PaletteResult> shortcutResults = [.. shortcuts.GetRegistrations()
                .Select(r => new PaletteResult(
                    Category: PaletteResultCategory.Shortcut,
                    DisplayLabel: r.NormalisedLabel,
                    BoundedContext: string.Empty,
                    RouteUrl: r.RouteUrl,
                    CommandTypeName: null,
                    Score: 0,
                    IsInCurrentContext: false,
                    ProjectionType: null,
                    DescriptionKey: r.DescriptionKey))];
            dispatcher.Dispatch(new PaletteResultsComputedAction(action.Query, shortcutResults) { OriginScopeGeneration = scopeGeneration });
            return;
        }

        string? currentContext = _navState.Value.CurrentBoundedContext;
        List<(PaletteResult Result, DomainManifest? Manifest)> scored = [];
        IFrontComposerRegistry? scoringRegistry = Registry;

        // Per-manifest try/catch so one malformed manifest (e.g., null/empty BoundedContext) does
        // not blank the entire result set. Registry enumeration itself remains outside-guarded.
        IReadOnlyList<DomainManifest> manifests;
        try {
            manifests = (scoringRegistry?.GetManifests() ?? []).ToList();
        }
        catch (Exception ex) when (!ExceptionGuard.IsFatal(ex))
        {
            if (queryToken.IsCancellationRequested)
            {
                return;
            }

            FrontComposerWarningLog.PaletteRegistryEnumerationFailed(
                _logger,
                FcDiagnosticIds.HFC2110_PaletteScoringFault,
                ex);
            dispatcher.Dispatch(new PaletteResultsComputedAction(action.Query, ImmutableArray<PaletteResult>.Empty) { OriginScopeGeneration = scopeGeneration });
            return;
        }

        foreach (DomainManifest manifest in manifests) {
            if (queryToken.IsCancellationRequested) {
                return;
            }

            // P5 (Pass-6): narrow the per-manifest catch so fatal exceptions (OOM, StackOverflow,
            // ThreadAbort) propagate. Otherwise a real fatal becomes a LogWarning + the loop
            // continues, masking serious issues as routine HFC2110 noise.
            try {
                if (string.IsNullOrWhiteSpace(manifest.BoundedContext)) {
                    // Skip manifests with null/empty BoundedContext — BuildRoute would throw and any
                    // generated URL would be invalid. One malformed manifest does not blank the rest.
                    continue;
                }

                foreach (string projection in manifest.Projections) {
                    if (queryToken.IsCancellationRequested)
                    {
                        return;
                    }

                    if (string.IsNullOrEmpty(projection)) {
                        continue;
                    }

                    string label = ProjectionRouteBuilder.ProjectionLabel(projection);
                    int score = PaletteScorer.Score(canonical, label);
                    if (score <= 0 || !ProjectionRouteBuilder.TryBuildRoute(manifest.BoundedContext, projection, out string? route)) {
                        continue;
                    }

                    bool inContext = IsInCurrentContext(manifest.BoundedContext, currentContext);
                    int finalScore = score + (inContext ? ContextualBonus : 0);
                    scored.Add((CreateProjectionResult(manifest, projection, route, finalScore, inContext), null));
                }

                foreach (string command in manifest.Commands) {
                    if (queryToken.IsCancellationRequested)
                    {
                        return;
                    }

                    string label = ShortName(command);
                    int score = PaletteScorer.Score(canonical, label);
                    if (score <= 0) {
                        continue;
                    }

                    bool hasFullPageRoute = scoringRegistry?.HasFullPageRoute(command) ?? true;
                    if (queryToken.IsCancellationRequested)
                    {
                        return;
                    }

                    if (!hasFullPageRoute)
                    {
                        continue;
                    }

                    bool inContext = IsInCurrentContext(manifest.BoundedContext, currentContext);
                    int finalScore = score + (inContext ? ContextualBonus : 0);
                    scored.Add((new PaletteResult(
                        Category: PaletteResultCategory.Command,
                        DisplayLabel: label,
                        BoundedContext: manifest.BoundedContext,
                        RouteUrl: null,
                        CommandTypeName: command,
                        Score: finalScore,
                        IsInCurrentContext: inContext), manifest));
                }
            }
            catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
                LogManifestScoringFailure(manifest, ex);
            }
        }

        if (queryToken.IsCancellationRequested)
        {
            return;
        }

        FrontComposerCommandPaletteState recentState = _paletteState.Value;
        foreach (string url in recentState.RecentRouteUrls) {
            if (queryToken.IsCancellationRequested)
            {
                return;
            }

            string label = recentState.GetRecentRouteLabel(url);
            int score = PaletteScorer.Score(canonical, label);
            if (score > 0) {
                scored.Add((new PaletteResult(
                    Category: PaletteResultCategory.Recent,
                    DisplayLabel: label,
                    BoundedContext: string.Empty,
                    RouteUrl: url,
                    CommandTypeName: null,
                    Score: score,
                    IsInCurrentContext: false), null));
            }
        }

        // OrderBy starts sorting before its first item, so check before ranking a superseded query.
        if (queryToken.IsCancellationRequested)
        {
            return;
        }

        // Authorize in stable score order so commands below the visible result limit need no policy check.
        Dictionary<(string Command, string Policy, string Context), bool> authorizationDecisions = [];
        ImmutableArray<PaletteResult>.Builder ranked = ImmutableArray.CreateBuilder<PaletteResult>();
        foreach ((PaletteResult result, DomainManifest? manifest) in scored.OrderByDescending(static entry => entry.Result.Score)) {
            if (queryToken.IsCancellationRequested) {
                return;
            }

            if (manifest is not null) {
                try {
                    if (!await CanSurfaceCommandAsync(manifest, result.CommandTypeName!, queryToken, authorizationDecisions).ConfigureAwait(false)) {
                        continue;
                    }
                }
                catch (OperationCanceledException) when (queryToken.IsCancellationRequested) {
                    return;
                }
                catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
                    LogManifestScoringFailure(manifest, ex);
                    continue;
                }
            }

            ranked.Add(result);
            if (ranked.Count == TopResultCap) {
                break;
            }
        }

        // Final stale-guard: if the palette closed (or the per-dispatch CTS was cancelled) while
        // the synchronous scoring loop ran, drop the dispatch so a torn-down dispatcher doesn't
        // raise `ObjectDisposedException`. Reducer-level `IsOpen` no-op covers the fast path, but
        // explicit check here also prevents the dispatch round-trip cost.
        if (queryToken.IsCancellationRequested || !_paletteState.Value.IsOpen) {
            return;
        }

        try {
            dispatcher.Dispatch(new PaletteResultsComputedAction(action.Query, ranked.ToImmutable()) { OriginScopeGeneration = scopeGeneration });
        }
        catch (ObjectDisposedException) {
            // Circuit disposed between stale-guard and dispatch — Fluxor store is gone, safe to ignore.
        }
    }

    private void SafeDispatchClose(IDispatcher dispatcher) {
        try {
            dispatcher.Dispatch(new PaletteClosedAction(NewCorrelationId()));
        }
        catch (ObjectDisposedException) {
            // Circuit torn down — nothing to close.
        }
        catch (InvalidOperationException) {
            // Fluxor can reject dispatch after synchronous circuit disposal.
        }
    }

    /// <summary>
    /// Routes a result activation to navigation OR (for the D23 sentinel) refills the palette with
    /// the shortcut reference view. Always closes the palette + records the recent route on a real
    /// navigation.
    /// </summary>
    /// <param name="action">The result-activated action.</param>
    /// <param name="dispatcher">The Fluxor dispatcher.</param>
    /// <returns>A completed task.</returns>
    [EffectMethod]
    public async Task HandlePaletteResultActivated(PaletteResultActivatedAction action, IDispatcher dispatcher) {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentNullException.ThrowIfNull(dispatcher);
        FrontComposerCommandPaletteState snapshot = _paletteState.Value;
        if (!snapshot.IsOpen) {
            return;
        }
        if (action.SelectedIndex < 0 || action.SelectedIndex >= snapshot.Results.Length) {
            if (action.ExpectedResult is not null) {
                dispatcher.Dispatch(new PaletteActivationDeniedAction(PaletteActivationDenialKind.Unavailable));
            }
            return;
        }

        PaletteResult result = snapshot.Results[action.SelectedIndex];
        if (action.ExpectedQuery is not null && !string.Equals(action.ExpectedQuery, snapshot.Query, StringComparison.Ordinal)) {
            return;
        }
        if (action.ExpectedResult is not null && action.ExpectedResult != result) {
            dispatcher.Dispatch(new PaletteActivationDeniedAction(PaletteActivationDenialKind.Unavailable));
            return;
        }

        if (result.Category == PaletteResultCategory.Shortcut && string.IsNullOrEmpty(result.RouteUrl)) {
            if (snapshot.LoadState != PaletteLoadState.Searching) {
                dispatcher.Dispatch(new PaletteInformationalShortcutActivatedAction(snapshot.Query) {
                    OriginScopeGeneration = snapshot.ScopeGeneration,
                });
            }
            return;
        }

        long activationAttempt = Interlocked.Increment(ref _activationAttemptVersion);

        // D23 sentinel — refill instead of navigating.
        if (string.Equals(result.CommandTypeName, KeyboardShortcutsSentinel, StringComparison.Ordinal)) {
            // P2 (Pass-6): IsOpen guard against double-activation race. If the palette already
            // closed (rapid double-click + interleaved PaletteClosedAction), dispatching a fresh
            // PaletteQueryChangedAction would be no-op'd by the reducer's IsOpen guard (P1)
            // anyway, but bailing early avoids the dispatch round-trip.
            if (!snapshot.IsOpen) {
                return;
            }

            dispatcher.Dispatch(new PaletteQueryChangedAction(NewCorrelationId(), ShortcutsCanonicalQuery));
            return;
        }

        // Re-check reachability at activation so a result computed before a late manifest merge
        // cannot navigate to a command whose generated page is no longer advertised.
        if (result.Category == PaletteResultCategory.Command
            && (string.IsNullOrWhiteSpace(result.CommandTypeName)
                || Registry is not { } activationRegistry
                || !activationRegistry.HasFullPageRoute(result.CommandTypeName))) {
            FrontComposerDiagnosticLog.PaletteCommandRouteMissing(_logger);
            dispatcher.Dispatch(new PaletteActivationDeniedAction(PaletteActivationDenialKind.Unavailable));
            return;
        }

        if (result.Category == PaletteResultCategory.Command) {
            IFrontComposerRegistry? authorizationRegistry = Registry;
            DomainManifest? manifest = authorizationRegistry?.GetManifests().FirstOrDefault(m =>
                string.Equals(m.BoundedContext, result.BoundedContext, StringComparison.Ordinal)
                && m.Commands.Contains(result.CommandTypeName!, StringComparer.Ordinal));
            if (manifest is null) {
                dispatcher.Dispatch(new PaletteActivationDeniedAction(PaletteActivationDenialKind.Unavailable));
                return;
            }

            bool authorized;
            try {
                authorized = await CanSurfaceCommandAsync(manifest, result.CommandTypeName!, CancellationToken.None).ConfigureAwait(true);
            }
            catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
                if (IsActivationCurrent(snapshot, action, result, activationAttempt)) {
                    dispatcher.Dispatch(new PaletteActivationDeniedAction(PaletteActivationDenialKind.Unavailable));
                }
                return;
            }

            // Authorization can complete after a query, selection, close, or tenant change.
            // A result from the old snapshot must never navigate or announce in the new state.
            if (!IsActivationCurrent(snapshot, action, result, activationAttempt)) {
                return;
            }
            if (!authorized) {
                dispatcher.Dispatch(new PaletteActivationDeniedAction(PaletteActivationDenialKind.Permission));
                return;
            }
            IFrontComposerRegistry? currentRegistry = Registry;
            if (currentRegistry is null
                || !currentRegistry.HasFullPageRoute(result.CommandTypeName!)
                || !currentRegistry.GetManifests().Any(currentManifest =>
                    string.Equals(currentManifest.BoundedContext, result.BoundedContext, StringComparison.Ordinal)
                    && currentManifest.Commands.Contains(result.CommandTypeName!, StringComparer.Ordinal))) {
                dispatcher.Dispatch(new PaletteActivationDeniedAction(PaletteActivationDenialKind.Unavailable));
                return;
            }
        }

        string? targetUrl = result.Category switch {
            PaletteResultCategory.Projection or PaletteResultCategory.Recent or PaletteResultCategory.Shortcut => result.RouteUrl,
            // Guard against a Command result with null/empty CommandTypeName or BoundedContext;
            // BuildRoute's ThrowIfNullOrWhiteSpace would otherwise escalate to an uncaught effect
            // exception. Fall through to null targetUrl so the palette still closes cleanly.
            PaletteResultCategory.Command when !string.IsNullOrWhiteSpace(result.BoundedContext) && !string.IsNullOrWhiteSpace(result.CommandTypeName)
                => CommandRouteBuilder.BuildRoute(result.BoundedContext, result.CommandTypeName),
            _ => null,
        };

        if (!string.IsNullOrEmpty(targetUrl)) {
            // A previously visited generated command can outlive the manifest that owned its
            // page. Reject that ordinary missing-route case before NavigateTo changes the URI.
            if (result.Category == PaletteResultCategory.Recent
                && targetUrl.StartsWith("/commands/", StringComparison.OrdinalIgnoreCase)
                && Registry is { } recentRegistry
                && !recentRegistry.GetManifests().Any(manifest => manifest.Commands.Any(command =>
                    recentRegistry.HasFullPageRoute(command)
                    && string.Equals(CommandRouteBuilder.BuildRoute(manifest.BoundedContext, command), targetUrl.Split('?', '#')[0], StringComparison.OrdinalIgnoreCase)))) {
                // Report before dispatching so the open palette can voice this AM-23.
                TryGetService<NavigationFailureNotifier>()?.ReportFailure();
                dispatcher.Dispatch(new PaletteActivationFailedAction());
                return;
            }

            // DN5 (2026-04-21 pass-3): re-validate Recent-category URLs against the open-redirect
            // filter at activation time. IsInternalRoute otherwise runs only at hydrate; any future
            // code path inserting directly into state (bypassing hydrate) would slip past the D10
            // contract. Cheap defence-in-depth — one predicate call on the happy path.
            // P5 (Pass-1 review): extend the revalidation to Projection and Command categories.
            // BuildRoute's output is only as safe as the manifest's BoundedContext + CommandTypeName;
            // a tampered/malformed manifest with backslashes or absolute schemes can otherwise smuggle
            // a non-internal target through the activation path. Shortcuts are reference rows
            // pre-validated at registration time and skip this gate.
            if (result.Category != PaletteResultCategory.Shortcut && !CommandRouteBuilder.IsInternalRoute(targetUrl)) {
                FrontComposerDiagnosticLog.PaletteActivationRejectedByRouteFilter(
                    _logger,
                    FcDiagnosticIds.HFC2111_PaletteHydrationEmpty,
                    result.Category,
                    "Tampered");
                dispatcher.Dispatch(new PaletteActivationDeniedAction(PaletteActivationDenialKind.Unavailable));
                return;
            }

            NavigationManager? navigation;
            try {
                navigation = _serviceProvider.GetService<NavigationManager>();
            }
            catch (ObjectDisposedException) {
                // Scoped provider torn down mid-dispatch — circuit is gone, nothing to do.
                return;
            }

            if (navigation is null) {
                // P6 (2026-04-21 pass-3): log when NavigationManager is unresolvable. Prior behaviour
                // silently closed the palette with no navigation and no diagnostic breadcrumb.
                FrontComposerWarningLog.PaletteNavigationServiceMissing(
                    _logger,
                    FcDiagnosticIds.HFC2110_PaletteScoringFault);
                TryGetService<NavigationFailureNotifier>()?.ReportFailure();
                dispatcher.Dispatch(new PaletteActivationFailedAction());
                return;
            }

            NavigationFailureNotifier? navigationFailure = TryGetService<NavigationFailureNotifier>();
            string destinationUri;
            Task<bool>? routeConfirmation;
            try {
                destinationUri = navigation.ToAbsoluteUri(targetUrl).AbsoluteUri;
                // Only the rendered current route is already confirmed. A historical confirmation
                // must not exempt a new transition from waiting for its heading.
                bool alreadyConfirmed = string.Equals(navigationFailure?.LastConfirmedUri, destinationUri, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(navigation.Uri, destinationUri, StringComparison.OrdinalIgnoreCase);
                navigationFailure?.BeginAttempt(destinationUri);
                routeConfirmation = alreadyConfirmed ? null : navigationFailure?.PrepareRouteConfirmation(destinationUri);
                navigation.NavigateTo(targetUrl);
            }
            catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or UriFormatException) {
                // P6: NavigateTo throws on invalid / forced-external URLs with hostile shapes. Log
                // and let the RecentRouteVisitedAction dispatch below be skipped — the user sees the
                // palette close without navigating, which is the correct behaviour for a rejected URL.
                FrontComposerWarningLog.PaletteNavigationRefused(
                    _logger,
                    FcDiagnosticIds.HFC2110_PaletteScoringFault,
                    ex);
                TryGetService<NavigationFailureNotifier>()?.ReportFailure();
                dispatcher.Dispatch(new PaletteActivationFailedAction());
                return;
            }

            if (routeConfirmation is not null) {
                // FcRouteFocus owns the rendered-heading deadline and extends it while
                // authorization is pending. A separate timer here can announce a false
                // failure during a valid, long authorization transition.
                bool confirmed = await routeConfirmation.ConfigureAwait(true);
                if (!confirmed) {
                    if (navigationFailure?.ConsumeCancellation(routeConfirmation) == true) {
                        // A navigation lock such as the form-abandonment guard held the route. Close
                        // without Recent or AM-23 so the lock's own prompt is reachable.
                        FrontComposerCommandPaletteState current = _paletteState.Value;
                        if (Volatile.Read(ref _activationAttemptVersion) == activationAttempt
                            && current.IsOpen
                            && current.ScopeGeneration == snapshot.ScopeGeneration) {
                            SafeDispatchClose(dispatcher);
                        }
                        return;
                    }

                    if (IsActivationCurrent(snapshot, action, result, activationAttempt)) {
                        if (navigationFailure?.Message is null
                            && string.Equals(navigation.Uri, destinationUri, StringComparison.OrdinalIgnoreCase)) {
                            navigationFailure?.ReportFailure();
                        }
                        dispatcher.Dispatch(new PaletteActivationFailedAction());
                    }
                    return;
                }
            }
            // Scope boundaries still retire work; query and selection changes do not undo navigation.
            if (_paletteState.Value.ScopeGeneration != snapshot.ScopeGeneration) return;
            // Once issued, rendered navigation settles independently of later query edits.
            SafeDispatchClose(dispatcher);

            // Shortcut-category rows are reference entries — never record them in the recent-route
            // ring buffer, even when they carry a RouteUrl (e.g., g-h with RouteUrl="/").
            if (result.Category != PaletteResultCategory.Shortcut) {
                try {
                    dispatcher.Dispatch(new RecentRouteVisitedAction(targetUrl) {
                        DisplayLabel = result.Category == PaletteResultCategory.Recent
                            ? snapshot.RecentRouteLabels.GetValueOrDefault(targetUrl)
                            : result.DisplayLabel,
                        OriginScopeGeneration = snapshot.ScopeGeneration,
                    });
                }
                catch (ObjectDisposedException) {
                    // Navigation tore down the circuit synchronously; nothing to persist.
                }
                catch (InvalidOperationException) {
                    // Fluxor store disposed before the confirmation completed.
                }
            }
        }
        else {
            // P9 (Pass-6): targetUrl is null on either (a) informational shortcut row (already
            // returned earlier in this method); (b) Command result with empty BoundedContext or
            // CommandTypeName that fell through the switch's `when` clause. Differentiate the two
            // so operators can diagnose unreachable-command cases. The shortcut path returned
            // before reaching here, so this else branch is the unreachable-command case.
            FrontComposerDiagnosticLog.PaletteActivationWithoutTargetUrl(
                _logger,
                FcDiagnosticIds.HFC2110_PaletteScoringFault,
                result.Category,
                result.BoundedContext ?? "<null>",
                result.CommandTypeName ?? "<null>");
            dispatcher.Dispatch(new PaletteActivationDeniedAction(PaletteActivationDenialKind.Unavailable));
        }
    }

    private bool IsActivationCurrent(
        FrontComposerCommandPaletteState original,
        PaletteResultActivatedAction action,
        PaletteResult result,
        long activationAttempt) {
        FrontComposerCommandPaletteState current = _paletteState.Value;
        return Volatile.Read(ref _activationAttemptVersion) == activationAttempt
            && current.IsOpen
            && current.ScopeGeneration == original.ScopeGeneration
            && string.Equals(current.Query, original.Query, StringComparison.Ordinal)
            && action.SelectedIndex >= 0
            && action.SelectedIndex < current.Results.Length
            && current.Results[action.SelectedIndex] == result
            && current.SelectedIndex == original.SelectedIndex;
    }

    /// <summary>
    /// Persists the recent-route ring buffer after a successful activation (Story 3-4 D10).
    /// Fail-closed on missing tenant / user.
    /// </summary>
    /// <param name="action">The recent-route-visited action.</param>
    /// <param name="dispatcher">The Fluxor dispatcher (unused).</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    [EffectMethod]
    public async Task HandleRecentRouteVisited(RecentRouteVisitedAction action, IDispatcher dispatcher) {
        ArgumentNullException.ThrowIfNull(action);
        FrontComposerCommandPaletteState snapshot = _paletteState.Value;
        if (!HydrationScopeGeneration.IsCurrent(snapshot.ScopeGeneration, action.OriginScopeGeneration)
            || !ScopeResolver.TryResolveScope(out string tenantId, out string userId, "Palette", DirectionPersist)) {
            return;
        }

        IStorageService? persistStorage = Storage;
        if (persistStorage is null) {
            return;
        }

        // The reducer has already updated state.RecentRouteUrls — read the post-reduce snapshot
        // BEFORE awaiting the persist gate so the snapshot reflects the action that triggered
        // this effect. Without the synchronous read, two rapid activations could swap snapshots
        // before either persist completes.
        PaletteRecentRoute[] payload = [.. snapshot.RecentRouteUrls.Select(url =>
            new PaletteRecentRoute(url, snapshot.RecentRouteLabels.GetValueOrDefault(url)))];
        string key = StorageKeys.BuildKey(tenantId, userId, FeatureSegment, RecentRouteVersion);

        // P7 (Pass-6): serialise persist calls so an older payload cannot overwrite a newer one
        // when storage I/O latency exceeds the inter-action interval. Snapshot is captured above.
        // P1 (Pass-1 review): bound the wait with a timeout so a stuck `SetAsync` does not block
        // every subsequent persist indefinitely. Drop-stale on timeout — the next activation will
        // queue a fresher payload, and the gate-holder either eventually completes (good) or also
        // times out (storage is wedged; logging the timeout here surfaces the wedge to operators).
        bool gateAcquired;
        try {
            gateAcquired = await _persistGate.WaitAsync(PersistGateTimeout).ConfigureAwait(false);
        }
        catch (ObjectDisposedException) {
            // Effect ran after Dispose — semaphore is gone, nothing to do.
            return;
        }

        if (!gateAcquired) {
            FrontComposerDiagnosticLog.PaletteRecentRoutePersistGateTimeout(
                _logger,
                FcDiagnosticIds.HFC2105_StoragePersistenceSkipped,
                (int)PersistGateTimeout.TotalMilliseconds);
            return;
        }

        try {
            await persistStorage.SetAsync(key, payload).ConfigureAwait(false);
        }
        catch (OperationCanceledException) {
            FrontComposerDiagnosticLog.PaletteRecentRoutePersistCancelled(_logger);
        }
        catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
            FrontComposerDiagnosticLog.PaletteRecentRoutePersistFailed(
                _logger,
                ex,
                FcDiagnosticIds.HFC2105_StoragePersistenceSkipped);
        }
        finally {
            try {
                _ = _persistGate.Release();
            }
            catch (ObjectDisposedException) {
                // Disposed mid-await — benign.
            }
        }
    }

    /// <summary>
    /// Read-only no-op test seam for <see cref="PaletteHydratedAction"/> (ADR-038 mirror — hydrate
    /// does NOT re-persist). Intentionally NOT decorated with <c>[EffectMethod]</c>; its existence
    /// anchors <c>CommandPaletteEffectsScopeTests.HydrateDoesNotRePersist</c>, which asserts that
    /// calling this entry point never writes to <see cref="IStorageService"/>.
    /// </summary>
    /// <param name="action">The hydrated action.</param>
    /// <param name="dispatcher">The Fluxor dispatcher (unused).</param>
    /// <returns>A completed task.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "CA1822:Mark members as static",
        Justification = "Public instance API contract — symmetry with the persist handlers per ADR-038.")]
    public Task HandlePaletteHydrated(PaletteHydratedAction action, IDispatcher dispatcher) {
        ArgumentNullException.ThrowIfNull(action);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Re-hydrates the palette for a new per-user persistence scope (DN2). The adopter wires this
    /// by dispatching <see cref="PaletteScopeChangedAction"/> when <see cref="IUserContextAccessor"/>
    /// surfaces a tenant/user change inside a live circuit. The reducer clears the ring buffer
    /// ahead of this effect; the effect reads from storage under the new scope's key.
    /// </summary>
    /// <param name="action">The scope-changed action.</param>
    /// <param name="dispatcher">The Fluxor dispatcher.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    [EffectMethod]
    public async Task HandlePaletteScopeChanged(PaletteScopeChangedAction action, IDispatcher dispatcher) {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentNullException.ThrowIfNull(dispatcher);

        // Cancel any in-flight debounced scoring before re-hydrating under the new scope. Without
        // this, a pending `Task.Delay` from the pre-switch tenant's query could resume and score
        // against the freshly hydrated post-switch state, mixing cross-scope results.
        CancelInFlightQuery();

        // P34 (Pass-6 C2-D4): call the extracted hydrate helper directly instead of dispatching
        // `AppInitializedAction` (which would broadcast to every app-init subscriber — theme,
        // navigation, capability discovery, expanded-row state — far broader than the palette
        // scope-change intent) or invoking the `HandleAppInitialized` effect by method (bypasses
        // Fluxor's middleware/observer pipeline). The shared `HydrateRecentRoutesAsync` is the
        // single source of truth for the hydrate path.
        await HydrateRecentRoutesAsync(dispatcher).ConfigureAwait(false);
    }

    /// <summary>
    /// Canonicalises the user query through the D23 alias table. Public for unit testing.
    /// </summary>
    /// <param name="query">The raw user query.</param>
    /// <returns>
    /// <c>"shortcuts"</c> when the query matches a default alias, a French alias in a French UI culture,
    /// or the canonical query; otherwise the input as
    /// supplied (raw — no trimming). Callers that need the trimmed shape must apply <c>.Trim()</c>
    /// themselves; the only call site (<see cref="HandlePaletteQueryChanged"/>) already does so.
    /// </returns>
    public static string ResolveShortcutAliasQuery(string query) {
        // P29 (Pass-6): single contract — return the canonical when matched, else return the raw
        // input. The caller still trims; returning trimmed-when-matched + raw-when-not collapses
        // the two-exit ambiguity that previously made readers wonder which branch trims.
        // P9 (Pass-1 review): clarified the XML doc to match the actual return shape on no-match
        // (raw, not trimmed) — the previous "input trimmed" wording was code/doc drift.
        if (string.IsNullOrWhiteSpace(query)) {
            return query;
        }

        string trimmed = query.Trim();
        foreach (string alias in _shortcutAliases) {
            if (string.Equals(trimmed, alias, StringComparison.OrdinalIgnoreCase)) {
                return ShortcutsCanonicalQuery;
            }
        }

        CultureInfo uiCulture = CultureInfo.CurrentUICulture;
        if (string.Equals(trimmed, ShortcutsCanonicalQuery, StringComparison.OrdinalIgnoreCase)
            || (uiCulture.TwoLetterISOLanguageName == "fr"
                && _frenchShortcutAliases.Any(alias => uiCulture.CompareInfo.Compare(trimmed, alias, CompareOptions.IgnoreCase) == 0))) {
            return ShortcutsCanonicalQuery;
        }

        return query;
    }

    private ImmutableArray<PaletteResult> BuildDefaultResults() {
        ImmutableArray<PaletteResult>.Builder builder = ImmutableArray.CreateBuilder<PaletteResult>();
        AddShortcutSentinel(builder);
        AddRecentRoutes(builder);

        IFrontComposerRegistry? registry = Registry;
        IReadOnlyList<DomainManifest> manifests;
        try {
            manifests = (registry?.GetManifests() ?? []).OrderBy(static m => m.Name, StringComparer.Ordinal).ToList();
        }
        catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
            FrontComposerWarningLog.PaletteOpenRegistryEnumerationFailed(
                _logger,
                FcDiagnosticIds.HFC2110_PaletteScoringFault,
                ex);
            return builder.ToImmutable();
        }

        // P4 (Pass-6): per-manifest try/catch so a single malformed manifest cannot blank the
        // whole projections preview. Mirrors the pattern in HandlePaletteQueryChanged.
        int projectionCount = 0;
        foreach (DomainManifest manifest in manifests) {
            if (projectionCount >= 20) {
                break;
            }

            try {
                if (string.IsNullOrWhiteSpace(manifest.BoundedContext)) {
                    continue;
                }

                foreach (string projection in manifest.Projections.OrderBy(static p => p, StringComparer.Ordinal)) {
                    if (projectionCount >= 20) {
                        break;
                    }

                    if (ProjectionRouteBuilder.TryBuildRoute(manifest.BoundedContext, projection, out string? route)) {
                        builder.Add(CreateProjectionResult(manifest, projection, route, 0, isInCurrentContext: false));
                        projectionCount++;
                    }
                }
            }
            catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
                FrontComposerWarningLog.PaletteOpenManifestFailed(
                    _logger,
                    FcDiagnosticIds.HFC2110_PaletteScoringFault,
                    manifest.BoundedContext,
                    ex);
            }
        }

        return builder.ToImmutable();
    }

    private void AddShortcutSentinel(ImmutableArray<PaletteResult>.Builder builder)
        => builder.Add(new PaletteResult(
            Category: PaletteResultCategory.Command,
            DisplayLabel: ResolveLocalised("KeyboardShortcutsCommandLabel", "Keyboard Shortcuts"),
            BoundedContext: string.Empty,
            RouteUrl: null,
            CommandTypeName: KeyboardShortcutsSentinel,
            Score: 1000,
            IsInCurrentContext: false,
            ProjectionType: null,
            DescriptionKey: "KeyboardShortcutsCommandDescription"));

    private void AddRecentRoutes(ImmutableArray<PaletteResult>.Builder builder) {
        FrontComposerCommandPaletteState state = _paletteState.Value;
        foreach (string url in state.RecentRouteUrls) {
            builder.Add(new PaletteResult(
                Category: PaletteResultCategory.Recent,
                DisplayLabel: state.GetRecentRouteLabel(url),
                BoundedContext: string.Empty,
                RouteUrl: url,
                CommandTypeName: null,
                Score: 0,
                IsInCurrentContext: false));
        }
    }

    private static PaletteResult CreateProjectionResult(DomainManifest manifest, string projection, string route, int score, bool isInCurrentContext) {
        string label = ProjectionRouteBuilder.ProjectionLabel(projection);
        return new PaletteResult(
            Category: PaletteResultCategory.Projection,
            DisplayLabel: label,
            BoundedContext: manifest.BoundedContext,
            RouteUrl: route,
            CommandTypeName: null,
            Score: score,
            IsInCurrentContext: isInCurrentContext,
            ProjectionType: ProjectionTypeResolver.Resolve(projection));
    }

    private async Task<bool> CanSurfaceCommandAsync(
        DomainManifest manifest,
        string commandTypeName,
        CancellationToken cancellationToken,
        Dictionary<(string Command, string Policy, string Context), bool>? authorizationDecisions = null) {
        if (!manifest.CommandPolicies.TryGetValue(commandTypeName, out string? policyName)
            || string.IsNullOrWhiteSpace(policyName)) {
            return true;
        }

        var key = (commandTypeName, policyName, manifest.BoundedContext);
        if (authorizationDecisions?.TryGetValue(key, out bool allowed) == true) {
            return allowed;
        }

        ICommandAuthorizationEvaluator? evaluator = TryGetService<ICommandAuthorizationEvaluator>();
        if (evaluator is null) {
            // Pass 3 — surface a one-line per-session warning so adopters that bypass AddHexalithFrontComposer*
            // see a clear signal that protected commands will be hidden from the palette.
            if (System.Threading.Interlocked.Exchange(ref _evaluatorMissingLogged, 1) == 0) {
                FrontComposerWarningLog.PaletteAuthorizationEvaluatorMissing(_logger);
            }

            return false;
        }

        Type? commandType = ProjectionTypeResolver.Resolve(commandTypeName);
        if (commandType is null) {
            // Pass 3 — distinguish silent-deny-due-to-missing-type from authorization deny per Pass-2 NP20.
            FrontComposerDiagnosticLog.PaletteCommandTypeUnresolved(_logger, commandTypeName);
            return false;
        }

        string displayLabel = ShortName(commandTypeName);
        CommandAuthorizationDecision decision = await evaluator.EvaluateAsync(
            new CommandAuthorizationRequest(
                commandType,
                policyName,
                null,
                manifest.BoundedContext,
                displayLabel,
                CommandAuthorizationSurface.CommandPalette),
            cancellationToken).ConfigureAwait(false);

        if (authorizationDecisions is not null) {
            authorizationDecisions[key] = decision.IsAllowed;
        }

        return decision.IsAllowed;
    }

    private void LogManifestScoringFailure(DomainManifest manifest, Exception exception)
        => FrontComposerWarningLog.PaletteManifestScoringFailed(
            _logger,
            FcDiagnosticIds.HFC2110_PaletteScoringFault,
            manifest.BoundedContext,
            exception);

    private static bool IsInCurrentContext(string? boundedContext, string? currentContext)
        => !string.IsNullOrWhiteSpace(currentContext)
            && !string.IsNullOrWhiteSpace(boundedContext)
            && string.Equals(boundedContext, currentContext, StringComparison.OrdinalIgnoreCase);

    /// <inheritdoc />
    public void Dispose() {
        if (_disposed) {
            return;
        }

        _disposed = true;
        CancelInFlightQuery();
        _persistGate.Dispose();
    }

    private CancellationToken ReplaceQueryToken() {
        lock (_ctsSync) {
            CancellationTokenSource? previous = _queryCts;
            try {
                previous?.Cancel();
            }
            catch (ObjectDisposedException) {
                // Previous CTS already disposed — ignore.
            }

            previous?.Dispose();
            if (_disposed) {
                _queryCts = null;
                return new CancellationToken(canceled: true);
            }

            CancellationTokenSource fresh = new();
            _queryCts = fresh;
            // Capture the token under the lock. A newer query can dispose the source immediately.
            return fresh.Token;
        }
    }

    private void CancelInFlightQuery() {
        lock (_ctsSync) {
            CancellationTokenSource? cts = _queryCts;
            if (cts is null) {
                return;
            }

            _queryCts = null;
            try {
                cts.Cancel();
            }
            catch (ObjectDisposedException) {
                // Already disposed by a racing thread — ignore.
            }

            cts.Dispose();
        }
    }

    private static string ShortName(string fullyQualifiedTypeName) {
        if (string.IsNullOrEmpty(fullyQualifiedTypeName)) {
            return fullyQualifiedTypeName;
        }

        int lastDot = fullyQualifiedTypeName.LastIndexOf('.');
        return lastDot >= 0 && lastDot + 1 < fullyQualifiedTypeName.Length
            ? fullyQualifiedTypeName[(lastDot + 1)..]
            : fullyQualifiedTypeName;
    }
}
