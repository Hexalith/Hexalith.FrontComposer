using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;

using Fluxor;
using Fluxor.DependencyInjection;

using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.Attributes;
using Hexalith.FrontComposer.Contracts.Badges;
using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Contracts.Registration;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Contracts.Shortcuts;
using Hexalith.FrontComposer.Contracts.Storage;
using Hexalith.FrontComposer.Shell.Badges;
using Hexalith.FrontComposer.Shell.Infrastructure.PendingCommands;
using Hexalith.FrontComposer.Shell.Infrastructure.ProjectionConnection;
using Hexalith.FrontComposer.Shell.Infrastructure.Storage;
using Hexalith.FrontComposer.Shell.Infrastructure.Tenancy;
using Hexalith.FrontComposer.Shell.Options;
using Hexalith.FrontComposer.Shell.Registration;
using Hexalith.FrontComposer.Shell.Services;
using Hexalith.FrontComposer.Shell.Services.Announcements;
using Hexalith.FrontComposer.Shell.Services.Auth;
using Hexalith.FrontComposer.Shell.Services.Authorization;
using Hexalith.FrontComposer.Shell.Services.DerivedValues;
using Hexalith.FrontComposer.Shell.Services.Feedback;
using Hexalith.FrontComposer.Shell.Services.Lifecycle;
using Hexalith.FrontComposer.Shell.Services.ProjectionSlots;
using Hexalith.FrontComposer.Shell.Services.ProjectionTemplates;
using Hexalith.FrontComposer.Shell.Services.ProjectionViewOverrides;
using Hexalith.FrontComposer.Shell.Shortcuts;
using Hexalith.FrontComposer.Shell.State.CapabilityDiscovery;
using Hexalith.FrontComposer.Shell.State.CommandPalette;
using Hexalith.FrontComposer.Shell.State.DataGridNavigation;
using Hexalith.FrontComposer.Shell.State.Density;
using Hexalith.FrontComposer.Shell.State.ETagCache;
using Hexalith.FrontComposer.Shell.State.Navigation;
using Hexalith.FrontComposer.Shell.State.PendingCommands;
using Hexalith.FrontComposer.Shell.State.ProjectionConnection;
using Hexalith.FrontComposer.Shell.State.ReconnectionReconciliation;
using Hexalith.FrontComposer.Shell.State.Theme;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.FluentUI.AspNetCore.Components;

namespace Hexalith.FrontComposer.Shell.Extensions;

/// <summary>
/// Extension methods for registering FrontComposer Shell services.
/// </summary>
public static class ServiceCollectionExtensions {
    /// <summary>Registers the shared scoped tenant services for Shell and EventStore entry points.</summary>
    internal static void AddHexalithTenancy(IServiceCollection services) {
        services.TryAddScoped<IFrontComposerTenantContextAccessor, FrontComposerTenantContextAccessor>();
        services.TryAddScoped<ITenantScopedManifestGate, TenantScopedManifestGate>();
    }


    /// <summary>
    /// Discovers and registers generated domain registration classes from the assembly containing <typeparamref name="T"/>.
    /// Each class whose name ends in "Registration" and exposes both a static <c>Manifest</c> property
    /// of type <see cref="DomainManifest"/> and a static <c>RegisterDomain(IFrontComposerRegistry)</c> method
    /// is registered for invocation when the registry is constructed.
    /// </summary>
    /// <typeparam name="T">A marker type in the domain assembly to scan.</typeparam>
    /// <param name="services">The service collection to configure.</param>
    /// <returns>The service collection for chaining.</returns>
    [RequiresUnreferencedCode("Domain discovery uses reflection to scan assembly types at runtime.")]
    public static IServiceCollection AddHexalithDomain<T>(this IServiceCollection services)
        where T : class {
        // Story 1.1 AC2 — append the Domain ordering marker and register the validation gate
        // (idempotent). See AddHexalithFrontComposer for the full guard rationale.
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IFrontComposerBootstrapMarker, DomainBootstrapMarker>());
        _ = services.AddHostedService<FrontComposerBootstrapValidationGate>();

        Assembly domainAssembly = typeof(T).Assembly;
        BoundedContextAttribute? markerContext = typeof(T).GetCustomAttribute<BoundedContextAttribute>();
        var commandGroups = new Dictionary<string, CommandGroup>(StringComparer.Ordinal);
        var generatedManifestCommands = new HashSet<string>(StringComparer.Ordinal);

        foreach (Type type in domainAssembly.GetExportedTypes()) {
            if (type.Name.EndsWith("LastUsedSubscriber", StringComparison.Ordinal)
                && typeof(IDisposable).IsAssignableFrom(type)) {
                services.TryAdd(ServiceDescriptor.Scoped(type, type));
            }

            // Story 2-3 Decision D5 — auto-register per-command {Command}LifecycleBridge types discovered
            // in the domain assembly so LifecycleBridgeRegistry.Ensure<T>() can resolve them via DI.
            if (type.Name.EndsWith("LifecycleBridge", StringComparison.Ordinal)
                && typeof(IDisposable).IsAssignableFrom(type)) {
                services.TryAdd(ServiceDescriptor.Scoped(type, type));
            }

            if (!type.Name.EndsWith("Registration", StringComparison.Ordinal)) {
                CollectCommandRegistration(type, markerContext, commandGroups);
                continue;
            }

            bool hasManifest = HasStaticManifestMember(type);
            MethodInfo? registerMethod = type.GetMethod(
                "RegisterDomain",
                BindingFlags.Public | BindingFlags.Static,
                null,
                [typeof(IFrontComposerRegistry)],
                null);

            if (hasManifest && registerMethod is not null) {
                _ = services.AddSingleton(new DomainRegistrationAction(registerMethod));
                DomainManifest? generatedManifest = ReadStaticManifest(type);
                if (generatedManifest?.Commands is not null) {
                    generatedManifestCommands.UnionWith(generatedManifest.Commands);
                }
            }
            else if (hasManifest || registerMethod is not null) {
                _ = services.AddSingleton(new DomainRegistrationWarning(
                    type.FullName ?? type.Name,
                    hasManifest,
                    registerMethod is not null));
            }

            CollectCommandRegistration(type, markerContext, commandGroups);
        }

        foreach ((string boundedContext, CommandGroup group) in commandGroups) {
            string[] fallbackCommands = [.. group.Commands.Where(command => !generatedManifestCommands.Contains(command))];
            if (fallbackCommands.Length == 0) {
                continue;
            }

            DomainManifest manifest = new(
                group.DisplayName ?? boundedContext,
                boundedContext,
                [],
                fallbackCommands) {
                // Reflection discovery can prove command membership but cannot prove that a
                // matching generated page exists. Fail closed so palette and CTA consumers do
                // not advertise a route that may render a blank or not-found page.
                FullPageCommands = [],
            };

            _ = services.AddSingleton(new DomainRegistrationAction(registry => registry.RegisterDomain(manifest)));
        }

        return services;
    }

    /// <summary>
    /// Registers Fluxor state management, storage services, and all FrontComposer Shell dependencies.
    /// <para>
    /// <b>Important:</b> <c>FrontComposerShell</c> now owns the
    /// <c>&lt;Fluxor.Blazor.Web.StoreInitializer /&gt;</c> placement. Adopters should render
    /// the shell from their layout instead of mounting a second initializer manually.
    /// </para>
    /// </summary>
    /// <remarks>
    /// <para>
    /// DI scope divergence: on Blazor Server, services are scoped per circuit;
    /// on Blazor WebAssembly, services are scoped per application instance.
    /// </para>
    /// <para>
    /// Adopters must call <c>services.AddLocalization()</c> themselves when they use
    /// <see cref="Microsoft.Extensions.Localization.IStringLocalizer{T}"/> for command-form
    /// labels. <see cref="AddHexalithFrontComposerQuickstart"/> is available for hosts that want
    /// the framework-owned localization defaults in a single fluent call.
    /// </para>
    /// </remarks>
    /// <param name="services">The service collection to configure.</param>
    /// <param name="configureFluxor">Optional callback to configure additional Fluxor options (e.g., scan consumer assemblies).</param>
    /// <returns>The service collection for chaining.</returns>
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2026:RequiresUnreferencedCode",
        Justification = "Story 2-4 FcShellOptions is a single concrete type with preserved properties; DataAnnotations validation stays trim-safe.")]
    public static IServiceCollection AddHexalithFrontComposer(
        this IServiceCollection services,
        Action<FluxorOptions>? configureFluxor = null) {
        ArgumentNullException.ThrowIfNull(services);
        _ = services.AddLogging();
        ServiceDescriptor? pageEffectsRegistration = services.LastOrDefault(
            static descriptor => descriptor.ServiceType == typeof(LoadPageEffects) && !descriptor.IsKeyedService);

        // Story 1.1 AC2 — bootstrap fail-fast guard. Append the foundational ordering marker and
        // register the validation gate. Both registrations are idempotent (TryAddEnumerable —
        // AddHostedService uses it under the hood) so calling Quickstart/AddHexalithFrontComposer
        // twice neither double-registers the marker nor double-runs the gate. The gate is also
        // registered by AddHexalithDomain/AddHexalithEventStore so a host that wires ONLY a
        // downstream call (forgetting this foundational one) still fails fast with a named message.
        ValidateNewItemIndicatorRegistration(services);
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IFrontComposerBootstrapMarker>(
            new QuickstartBootstrapMarker(() => ValidateNewItemIndicatorRegistration(services))));
        _ = services.AddHostedService<FrontComposerBootstrapValidationGate>();

        // Story 7-3 Pass 4 — the dispatch decorator and the empty-state CTA region both depend on
        // ASP.NET Core authorization services (IAuthorizationService is needed by the
        // CommandAuthorizationEvaluator that the decorator wraps). AddAuthorizationCore is
        // idempotent (TryAdd under the hood), so chaining it here never collides with an adopter's
        // own call. Spec D4: "Missing/invalid auth services fail closed for protected commands" —
        // we make the framework hard-require authorization services so the fail-closed behaviour
        // is structural rather than dependent on adopter wiring discipline.
        _ = services.AddAuthorizationCore();
        _ = services.AddFluxor(o => {
            _ = o.ScanAssemblies(typeof(FrontComposerThemeState).Assembly);
            configureFluxor?.Invoke(o);
        });
        // Story 3-1 ADR-030 — IStorageService moves from Singleton to Scoped. RemoveAll
        // guarantees no stale descriptor survives even if an adopter pre-registered, then
        // AddScoped (not TryAddScoped — we want the registration to be authoritative) installs
        // LocalStorageService as the default for both Blazor Server and WASM hosts. Test hosts
        // override with InMemoryStorageService via services.Replace.
        // Breaking lifetime change — ships as v0.2.0-preview. Adopters with Singleton captures
        // must migrate to Scoped or capture IServiceScopeFactory; Counter.Web enables
        // ValidateScopes = true on its host builder so future regressions fail at boot.
        _ = services.RemoveAll<IStorageService>();
        _ = services.AddScoped<IStorageService, LocalStorageService>();
        _ = services.AddSingleton<IFrontComposerRegistry, FrontComposerRegistry>();
        // P-27 (DN1-c): EmptyStateCtaResolver throws at construction if the registered
        // IFrontComposerRegistry does not also implement IFrontComposerCommandWriteAccessRegistry.
        // The optional-companion fallback (returning true for every command) silently surfaces
        // read-only Query types as empty-state CTAs in production; adopters MUST opt-in by
        // implementing the companion interface (or by registering a different registry that does).
        services.TryAddScoped<IEmptyStateCtaResolver, EmptyStateCtaResolver>();

        // Default stub command service (ADR-010). Adopters replace it via Story 5.1's AddHexalithEventStore().
        // Story 7-3 Pass 4 DN-7-3-4-2: ICommandService and ICommandServiceWithLifecycle resolve
        // through AuthorizingCommandServiceDecorator so direct callers (palette, MCP bridge,
        // adopter custom code) hit the authorization gate before any side effect runs. The inner
        // concrete is registered separately so the decorator factory can wrap it. TryAddScoped
        // keeps composition with AddHexalithEventStore which calls RemoveStubCommandService and
        // then registers the EventStore concrete — same decorator factory transparently wraps
        // whichever inner is registered.
        services.TryAddScoped<StubCommandService>();
        services.TryAddScoped<ICommandServiceWithLifecycle>(sp =>
            new AuthorizingCommandServiceDecorator(
                sp.GetRequiredService<StubCommandService>(),
                sp.GetRequiredService<ICommandDispatchAuthorizationGate>(),
                sp.GetRequiredService<TimeProvider>(),
                sp.GetRequiredService<IOptions<FcShellOptions>>()));
        services.TryAddScoped<ICommandServiceWithLifecycleObservations>(sp => {
            ICommandServiceWithLifecycle service = sp.GetRequiredService<ICommandServiceWithLifecycle>();
            return service as ICommandServiceWithLifecycleObservations
                ?? new LegacyLifecycleObservationCommandServiceAdapter(
                    service,
                    sp.GetRequiredService<TimeProvider>(),
                    sp.GetRequiredService<IOptions<FcShellOptions>>(),
                    sp.GetService<ILogger<LegacyLifecycleObservationCommandServiceAdapter>>());
        });
        services.TryAddScoped<ICommandService>(sp =>
            sp.GetRequiredService<ICommandServiceWithLifecycle>());
        _ = services.AddOptions<StubCommandServiceOptions>();

        // Story 2-2 Decision D33 — DataGridNav LRU cap is seeded from FcShellOptions.DataGridNavCap
        // into DataGridNavigationState.Cap by DataGridNavigationFeature at first state construction
        // (Group D code review W1 resolution — no mutable process-static).
        // Story 2-4 Task 3.2 / 3.4 — layer ordered-threshold validator AFTER [Range] annotations.
        // Story 15.2 review R5-E17 — ValidateDataAnnotations already registered an
        // IValidateOptions<FcShellOptions>, so TryAddSingleton silently skipped this validator.
        _ = services.AddOptions<FcShellOptions>()
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<FcShellOptions>, FcShellOptionsThresholdValidator>());

        // Story 2-4 — TimeProvider is required by FcLifecycleWrapper + LifecycleThresholdTimer.
        // Register the system provider if the adopter has not already.
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<ISurfaceAnnouncementCoordinator, SurfaceAnnouncementCoordinator>();
        services.TryAddScoped<FreshRowAnnouncementLedger>();

        // Story 2-2 Task 3.5a — dev diagnostic sink (per-circuit scope).
        services.TryAddScoped<IDiagnosticSink, InMemoryDiagnosticSink>();

        // Story 2-2 Decision D31 — default fail-closed IUserContextAccessor; adopters replace
        // this with a real accessor (HTTP-claims / AuthenticationStateProvider / demo stub).
        services.TryAddScoped<IUserContextAccessor, NullUserContextAccessor>();
        AddHexalithTenancy(services);
        services.TryAddScoped<IValidatedPendingScope, ValidatedPendingScope>();
        services.TryAddScoped<AuthenticationStateProvider, NullAuthenticationStateProvider>();
        services.TryAddScoped<ICommandAuthorizationEvaluator, CommandAuthorizationEvaluator>();
        services.TryAddScoped<ICommandDispatchAuthorizationGate, CommandDispatchAuthorizationGate>();
        // Story 7-2 DN1 — production guardrail. See EventStoreServiceExtensions for context.
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<FcShellOptions>, FcShellTenantOptionsValidator>());

        // Story 2-2 Decision D35 — per-circuit subscriber registry (idempotent + lazy).
        services.TryAddScoped<LastUsedSubscriberRegistry>();
        services.TryAddScoped<ILastUsedSubscriberRegistry>(sp => sp.GetRequiredService<LastUsedSubscriberRegistry>());

        // Story 2-3 Decision D2/D3 — ULID factory (Singleton; NUlid wrapper is stateless).
        services.TryAddSingleton<IUlidFactory, UlidFactory>();

        // Story 2-3 — options binding for LifecycleOptions (Chaos CM7 defensive wire-up).
        _ = services.AddOptions<LifecycleOptions>();
        // Validation runs after every host PostConfigure callback and before IOptions.Value escapes.
        _ = services.AddOptions<FrontComposerAuthorizationOptions>().Validate(static options =>
        {
            options.CaptureStartupCatalog();
            return true;
        });
        _ = services.AddHostedService<FrontComposerAuthorizationPolicyCatalogValidator>();

        // Story 2-3 Decision D12 — scoped lifecycle state service (per-circuit / per-user).
        services.TryAddScoped<ILifecycleStateService, LifecycleStateService>();

        // Story 2-3 Decision D5 — per-circuit bridge registry (idempotent + lazy; mirrors D35 pattern).
        services.TryAddScoped<LifecycleBridgeRegistry>();
        services.TryAddScoped<ILifecycleBridgeRegistry>(sp => sp.GetRequiredService<LifecycleBridgeRegistry>());

        // Story 2-2 Decision D25 — cached expand-in-row JS module (scoped, lazy import).
        services.TryAddScoped<IExpandInRowJSModule, ExpandInRowJSModule>();

        // Story 2-2 Decision D37 — at-most-one Shell-owned Inline popover registry.
        // The registry MUST be Scoped (per circuit). Singleton would cross-leak popovers between
        // user circuits because the "currently-open" reference would be process-wide. Reject any
        // pre-existing non-Scoped registration loudly. We scan every matching descriptor (not just
        // the first) so duplicate registrations with mixed lifetimes — e.g. Scoped registered first,
        // Singleton appended later — still trip the throw, since DI resolves the last-registered
        // descriptor.
        ServiceDescriptor? offendingPopoverRegistry = services.FirstOrDefault(
            d => d.ServiceType == typeof(InlinePopoverRegistry)
                && d.Lifetime != ServiceLifetime.Scoped);
        if (offendingPopoverRegistry is not null) {
            throw new InvalidOperationException(
                $"InlinePopoverRegistry must be registered as Scoped (found: {offendingPopoverRegistry.Lifetime}). "
                + "Singleton or Transient registration would cross-leak popovers between user circuits.");
        }

        services.TryAddScoped<InlinePopoverRegistry>(sp =>
            new InlinePopoverRegistry(sp.GetService<ILogger<InlinePopoverRegistry>>()));
        services.TryAddEnumerable(ServiceDescriptor.Scoped<CircuitHandler, InlinePopoverCircuitHandler>());

        // Default no-op ICommandPageContext — adopter-hosted pages override via scoped registration.
        services.TryAddScoped<ICommandPageContext, NullCommandPageContext>();

        // Story 3-4 D2 / Task 1.5 — IShortcutService is Scoped (per-circuit / per-user; mirrors
        // IStorageService ADR-030). The registrar is also Scoped so its idempotency flag (D24) lives
        // for one circuit's lifetime.
        services.TryAddScoped<IShortcutService, ShortcutService>();
        services.TryAddScoped<FrontComposerShortcutRegistrar>();
        services.TryAddScoped<Services.NavigationFailureNotifier>();

        // Story 3-4 — CommandPaletteEffects must be discoverable by Fluxor's effect scan AND
        // available as a concrete instance for IDisposable cleanup on circuit teardown. Scoped per
        // ADR-030 precedent.
        services.TryAddScoped<CommandPaletteEffects>();

        // Story 3-5 D1 / D2 / D3 — badge count producer seam. Consumed via nullable DI by
        // Story 3-4's FcPaletteResultList (activates automatically when this registration lands)
        // and by Story 3-5's FcHomeDirectory + FrontComposerNavigation via Fluxor state.
        services.TryAddSingleton<IActionQueueProjectionCatalog>(sp => new ReflectionActionQueueProjectionCatalog(
                AppDomain.CurrentDomain.GetAssemblies(),
                sp.GetRequiredService<ILogger<ReflectionActionQueueProjectionCatalog>>()));
        services.TryAddScoped<IActionQueueCountReader, NullActionQueueCountReader>();
        _ = services.AddScoped<IBadgeCountService, BadgeCountService>();

        // Story 3-5 D9 / ADR-046 — capability-discovery effects mirror CommandPaletteEffects
        // (Scoped per ADR-030; concrete instance held for IDisposable bridge teardown).
        services.TryAddScoped<CapabilityDiscoveryEffects>();

        // Story 3-6 D20 / ADR-049 — IScopeReadinessGate + ScopeFlipObserverEffect (per-circuit
        // scoped so the Interlocked tiebreaker observes the same "already-dispatched" state
        // across Fluxor's concurrent effect-handler invocations).
        services.TryAddScoped<IScopeReadinessGate>(sp => new ScopeReadinessGate(
            sp.GetRequiredService<IState<FrontComposerNavigationState>>(),
            sp.GetRequiredService<IUserContextAccessor>(),
            sp.GetService<IUlidFactory>(),
            sp.GetRequiredService<ILogger<ScopeReadinessGate>>(),
            sp.GetRequiredService<IValidatedPendingScope>()));
        services.TryAddScoped<ScopeFlipObserverEffect>();
        services.TryAddScoped<ScopeBoundaryService>();

        // Story 3-6 ADR-050 — DataGrid per-view persistence effects (Scoped; concrete instance
        // held for IDisposable cleanup of debounce CTSes on circuit teardown).
        services.TryAddScoped<DataGridNavigationEffects>();

        // Story 4-3 T3 / T6 — filter-surface effects + DataGrid focus-scope service.
        services.TryAddScoped<FilterEffects>();
        services.TryAddScoped<Services.DataGridFocusScope>();

        // Story 4-4 D2 / D3 / D10 — virtualization effects + page-loader boundary (Story 4-4 D16).
        // Default fail-fast loader keeps wiring compilable while surfacing missing adopter paging
        // integration as an explicit LoadPageFailedAction once the server-side lane is needed.
        services.TryAddScoped<LoadedPageReducers>();
        // Select the context-aware constructor for framework types while preserving custom
        // factories, instances, lifetimes and keyed services across repeated Fluxor scans.
        if (pageEffectsRegistration is null || pageEffectsRegistration.ImplementationType == typeof(LoadPageEffects)) {
            pageEffectsRegistration = ServiceDescriptor.Describe(typeof(LoadPageEffects), sp => new LoadPageEffects(
                sp.GetRequiredService<IState<LoadedPageState>>(),
                sp.GetRequiredService<IProjectionPageLoader>(),
                sp.GetRequiredService<ILogger<LoadPageEffects>>(),
                sp.GetRequiredService<IOptionsMonitor<FcShellOptions>>(),
                sp.GetRequiredService<TimeProvider>(),
                sp.GetService<IStringLocalizer<Resources.FcShellResources>>(),
                sp.GetRequiredService<IUserContextAccessor>()), pageEffectsRegistration?.Lifetime ?? ServiceLifetime.Scoped);
        }
        foreach (ServiceDescriptor descriptor in services.Where(static descriptor =>
            descriptor.ServiceType == typeof(LoadPageEffects) && !descriptor.IsKeyedService).ToArray()) {
            services.Remove(descriptor);
        }
        services.Add(pageEffectsRegistration);
        services.TryAddScoped<ScrollPersistenceEffect>();
        services.TryAddScoped<ColumnVisibilityPersistenceEffect>();
        services.TryAddScoped<IProjectionPageLoader, NullProjectionPageLoader>();
        services.TryAddScoped<DataGridScrollInterop>();

        // Story 5-2 T2 — opportunistic ETag cache layered on IStorageService. Scoped per
        // circuit / per user (mirrors LocalStorageService lifetime). Adopters that wire
        // EventStore via AddHexalithEventStore inherit this default automatically.
        services.TryAddScoped<IETagCache, ETagCacheService>();

        // Story 11.15 (M19 cluster 4) — the single Scoped storage scope resolver consumed by the six
        // persisted-feature effects (Theme / Density / Navigation / DataGridNavigation /
        // CapabilityDiscovery / CommandPalette). Consolidates their six formerly-duplicated
        // effect-local TryResolveScope helpers and adopts CommandPalette's throwing-accessor guard so
        // fail-closed resolution is defined once. A factory supplies the categorized ILogger because
        // StorageScopeResolver takes a non-generic ILogger (so an effect can reuse it as a fail-closed
        // fallback in DI-less unit-test fixtures). Depends only on IUserContextAccessor (D31 default
        // above) + ILogger. No EventStore-path parity registration is required: the six consuming
        // effects are registered only on the Quickstart path.
        services.TryAddScoped<IStorageScopeResolver>(sp => new StorageScopeResolver(
            sp.GetService<IUserContextAccessor>(),
            sp.GetRequiredService<ILogger<StorageScopeResolver>>(),
            sp.GetService<IFrontComposerTenantContextAccessor>()));

        // Keep the published effect constructors binary-compatible while production instances consume
        // the exact registered Scoped resolver. Fluxor's assembly scan registers these concrete effect
        // types first; Replace swaps those descriptors for assembly-internal constructor factories.
        services.Replace(ServiceDescriptor.Scoped<ThemeEffects>(sp => new ThemeEffects(
            sp.GetRequiredService<IStorageService>(),
            sp.GetRequiredService<IOptions<FcShellOptions>>(),
            sp.GetRequiredService<IUserContextAccessor>(),
            sp.GetRequiredService<ILogger<ThemeEffects>>(),
            sp.GetService<IThemeService>(),
            sp.GetService<IState<FrontComposerThemeState>>(),
            sp.GetRequiredService<IStorageScopeResolver>())));
        services.Replace(ServiceDescriptor.Scoped<DensityEffects>(sp => new DensityEffects(
            sp.GetRequiredService<IStorageService>(),
            sp.GetRequiredService<IUserContextAccessor>(),
            sp.GetRequiredService<ILogger<DensityEffects>>(),
            sp.GetRequiredService<IState<FrontComposerNavigationState>>(),
            sp.GetRequiredService<IOptions<FcShellOptions>>(),
            sp.GetRequiredService<IState<FrontComposerDensityState>>(),
            sp.GetRequiredService<IStorageScopeResolver>())));
        services.Replace(ServiceDescriptor.Scoped<DataGridNavigationEffects>(sp => new DataGridNavigationEffects(
            sp.GetRequiredService<IStorageService>(),
            sp.GetRequiredService<IUserContextAccessor>(),
            sp.GetRequiredService<ILogger<DataGridNavigationEffects>>(),
            sp.GetRequiredService<IState<DataGridNavigationState>>(),
            sp.GetService<IFrontComposerRegistry>(),
            sp.GetService<TimeProvider>(),
            sp.GetRequiredService<IStorageScopeResolver>())));
        services.Replace(ServiceDescriptor.Scoped<CapabilityDiscoveryEffects>(sp => new CapabilityDiscoveryEffects(
            sp.GetRequiredService<IDispatcher>(),
            sp.GetRequiredService<IStorageService>(),
            sp.GetRequiredService<IUserContextAccessor>(),
            sp.GetRequiredService<IBadgeCountService>(),
            sp.GetRequiredService<IState<FrontComposerCapabilityDiscoveryState>>(),
            sp.GetRequiredService<ILogger<CapabilityDiscoveryEffects>>(),
            sp.GetRequiredService<IStorageScopeResolver>())));

        services.TryAddScoped<IProjectionConnectionState, ProjectionConnectionStateService>();
        services.TryAddScoped<FallbackPageState>();
        services.TryAddScoped<IProjectionFallbackRefreshScheduler>(sp => new ProjectionFallbackRefreshScheduler(
            sp.GetRequiredService<IProjectionConnectionState>(),
            sp.GetRequiredService<IProjectionPageLoader>(),
            sp.GetRequiredService<IDispatcher>(),
            sp.GetRequiredService<FallbackPageState>(),
            sp.GetRequiredService<IOptionsMonitor<FcShellOptions>>(),
            sp.GetRequiredService<ILogger<ProjectionFallbackRefreshScheduler>>(),
            sp.GetService<IFrontComposerTenantContextAccessor>(),
            sp.GetService<TimeProvider>()));
        services.TryAddScoped<IReconnectionReconciliationState, ReconnectionReconciliationStateService>();
        services.TryAddScoped<IReconnectionReconciliationCoordinator, ReconnectionReconciliationCoordinator>();
        services.TryAddScoped<IPendingCommandStateService, PendingCommandStateService>();
        ValidateCommandExecutionAdmissionGateRegistration(services);
        services.TryAddScoped<ICommandExecutionAdmissionGate, CommandExecutionAdmissionGate>();
        RegisterPendingCommandOutcomeServices(services);
        services.TryAddScoped<INewItemIndicatorStateService, NewItemIndicatorStateService>();
        services.TryAddScoped<IPendingCommandStatusQuery, NullPendingCommandStatusQuery>();
        services.TryAddScoped<IPendingCommandPollingCoordinator>(sp => new PendingCommandPollingCoordinator(
            sp.GetRequiredService<IPendingCommandStateService>(),
            sp.GetRequiredService<IPendingCommandOutcomeCoordinator>(),
            sp.GetRequiredService<IPendingCommandStatusQuery>(),
            sp.GetRequiredService<IOptions<FcShellOptions>>(),
            sp.GetService<ILogger<PendingCommandPollingCoordinator>>(),
            sp.GetService<TimeProvider>()) {
            OptionsMonitor = sp.GetService<IOptionsMonitor<FcShellOptions>>(),
            ConnectionState = sp.GetRequiredService<IProjectionConnectionState>(),
        });
        services.TryAddScoped<PendingCommandPollingDriver>();

        // Story 5-2 D8 — fail-fast default IAuthRedirector. Scoped because adopter
        // implementations typically capture per-circuit NavigationManager. The default throws
        // on invocation so 401 responses never silently disappear.
        services.TryAddScoped<IAuthRedirector, NoOpAuthRedirector>();

        // Story 5-2 T5 — framework-owned warning publisher. Scoped per circuit; subscribers
        // detach via the disposable returned by Subscribe. The validation applicator is
        // exposed as a stateless static helper (no DI registration needed).
        services.TryAddScoped<ICommandFeedbackPublisher, CommandFeedbackPublisher>();

        // Story 6-6 P17 / AC2 — singleton aggregator for Major-mismatched contract rejections
        // emitted by the three customization registries during construction. Read by
        // CustomizationContractValidationGate at host startup when the adopter opted into
        // FailClosedOnMajorMismatch. Registered before the registries so their ctors can
        // resolve the optional dependency.
        services.TryAddSingleton<Services.Customization.ICustomizationContractRejectionLog,
            Services.Customization.CustomizationContractRejectionLog>();

        // Story 6-2 T4 — Level 2 projection-template registry. Singleton because descriptors
        // carry only type metadata (no per-tenant / per-user / per-render state — see D15 /
        // AC15). Adopters add per-assembly descriptor sources via AddHexalithProjectionTemplates.
        services.TryAddSingleton<IProjectionTemplateRegistry, ProjectionTemplateRegistry>();

        // Story 6-3 T3 — Level 3 field-slot registry. Singleton because it stores immutable
        // descriptor metadata only. Per-render FieldSlotContext values are constructed by the
        // generated field boundary and never cached here.
        services.TryAddSingleton<IProjectionSlotRegistry, ProjectionSlotRegistry>();

        // Story 6-4 T3 — Level 4 full projection-view replacement registry. Singleton because
        // it stores immutable descriptor metadata only. Per-render ProjectionViewContext values
        // are constructed by the generated body boundary and never cached here.
        services.TryAddSingleton<IProjectionViewOverrideRegistry, ProjectionViewOverrideRegistry>();

        // Story 6-6 P17 / AC2 — startup gate that throws if any Major-mismatched override
        // descriptor was rejected and the adopter opted into FailClosedOnMajorMismatch.
        _ = services.AddHostedService<Services.Customization.CustomizationContractValidationGate>();

        // Story 4-5 D2 / T3.3 — ExpandedRowFeature is auto-discovered by the AddFluxor
        // ScanAssemblies(typeof(FrontComposerThemeState).Assembly) call above (line 158).
        // The static ExpandedRowReducers class is also picked up by the Fluxor reducer
        // scanner; no explicit registration needed for the ephemeral feature.

        // Story 2-2 Decision D24 — register IDerivedValueProvider chain in the exact order:
        // 1. System → 2. ProjectionContext → 3. ExplicitDefault → 4. LastUsed → 5. ConstructorDefault.
        // The constructor fallback keeps defaults for one renderer. A transient registration
        // gives each injected provider chain its own instance, even within the same circuit.
        _ = services.AddScoped<IDerivedValueProvider, SystemValueProvider>();
        _ = services.AddScoped<IDerivedValueProvider, ProjectionContextProvider>();
        _ = services.AddScoped<IDerivedValueProvider, ExplicitDefaultValueProvider>();
        _ = services.AddScoped<LastUsedValueProvider>();
        _ = services.AddScoped<IDerivedValueProvider>(sp => sp.GetRequiredService<LastUsedValueProvider>());
        _ = services.AddScoped<ILastUsedRecorder>(sp => sp.GetRequiredService<LastUsedValueProvider>());
        _ = services.AddTransient<IDerivedValueProvider, ConstructorDefaultValueProvider>();

        return services;
    }

    private static void RegisterPendingCommandOutcomeServices(IServiceCollection services) {
        PendingCommandOutcomeRegistrationMarker[] markers = [.. services
            .Where(static descriptor => descriptor.ServiceType == typeof(PendingCommandOutcomeRegistrationMarker))
            .Select(static descriptor => descriptor.ImplementationInstance)
            .OfType<PendingCommandOutcomeRegistrationMarker>()];
        if (markers.Length > 0) {
            if (markers.Length != 1) {
                throw InvalidPendingOutcomeRegistration("the framework registration marker is duplicated");
            }

            PendingCommandOutcomeRegistrationMarker marker = markers[0];
            ValidateTrackedDescriptor(services, marker.ResolverDescriptor, nameof(IPendingCommandOutcomeResolver));
            ValidateTrackedDescriptor(services, marker.CoordinatorDescriptor, nameof(IPendingCommandOutcomeCoordinator));
            if (marker.ConcreteDescriptor is not null) {
                ValidateTrackedDescriptor(services, marker.ConcreteDescriptor, nameof(PendingCommandOutcomeResolver));
            }

            return;
        }

        ServiceDescriptor[] resolverDescriptors = [.. services.Where(static descriptor =>
            descriptor.ServiceType == typeof(IPendingCommandOutcomeResolver))];
        ServiceDescriptor[] coordinatorDescriptors = [.. services.Where(static descriptor =>
            descriptor.ServiceType == typeof(IPendingCommandOutcomeCoordinator))];
        int customCount = resolverDescriptors.Length + coordinatorDescriptors.Length;
        if (customCount > 1) {
            throw InvalidPendingOutcomeRegistration(
                $"found {customCount} custom interface registrations; register exactly one of "
                + $"{nameof(IPendingCommandOutcomeResolver)} or {nameof(IPendingCommandOutcomeCoordinator)}");
        }

        ServiceDescriptor? custom = resolverDescriptors.SingleOrDefault() ?? coordinatorDescriptors.SingleOrDefault();
        if (custom is not null) {
            ValidateScopedOutcomeDescriptor(custom);
        }

        ServiceDescriptor resolverDescriptor;
        ServiceDescriptor coordinatorDescriptor;
        ServiceDescriptor? concreteDescriptor = null;
        if (custom is null) {
            ServiceDescriptor[] existingConcrete = [.. services.Where(static descriptor =>
                descriptor.ServiceType == typeof(PendingCommandOutcomeResolver))];
            if (existingConcrete.Length > 1) {
                throw InvalidPendingOutcomeRegistration($"found {existingConcrete.Length} {nameof(PendingCommandOutcomeResolver)} registrations");
            }

            if (existingConcrete.Length == 0) {
                concreteDescriptor = ServiceDescriptor.Scoped<PendingCommandOutcomeResolver, PendingCommandOutcomeResolver>();
                services.Add(concreteDescriptor);
            }
            else {
                concreteDescriptor = existingConcrete[0];
                ValidateScopedOutcomeDescriptor(concreteDescriptor);
            }

            coordinatorDescriptor = ServiceDescriptor.Scoped<IPendingCommandOutcomeCoordinator>(sp =>
                sp.GetRequiredService<PendingCommandOutcomeResolver>());
            resolverDescriptor = ServiceDescriptor.Scoped<IPendingCommandOutcomeResolver>(sp =>
                sp.GetRequiredService<IPendingCommandOutcomeCoordinator>());
            services.Add(coordinatorDescriptor);
            services.Add(resolverDescriptor);
        }
        else if (custom.ServiceType == typeof(IPendingCommandOutcomeCoordinator)) {
            coordinatorDescriptor = custom;
            resolverDescriptor = ServiceDescriptor.Scoped<IPendingCommandOutcomeResolver>(sp =>
                sp.GetRequiredService<IPendingCommandOutcomeCoordinator>());
            services.Add(resolverDescriptor);
        }
        else {
            resolverDescriptor = custom;
            coordinatorDescriptor = ServiceDescriptor.Scoped<IPendingCommandOutcomeCoordinator>(sp =>
                sp.GetRequiredService<IPendingCommandOutcomeResolver>() is IPendingCommandOutcomeCoordinator compatible
                    ? compatible
                    : new PendingCommandOutcomeResolver(
                        sp.GetRequiredService<IPendingCommandOutcomeResolver>(),
                        sp.GetRequiredService<IPendingCommandStateService>(),
                        sp.GetService<ILogger<PendingCommandOutcomeResolver>>(),
                        sp.GetService<INewItemIndicatorStateService>(),
                        sp.GetService<TimeProvider>(),
                        sp.GetService<IOptions<FcShellOptions>>(),
                        sp.GetService<IUserContextAccessor>()));
            services.Add(coordinatorDescriptor);
        }

        _ = services.AddSingleton(new PendingCommandOutcomeRegistrationMarker(
            resolverDescriptor,
            coordinatorDescriptor,
            concreteDescriptor));
    }

    private static void ValidateNewItemIndicatorRegistration(IServiceCollection services) {
        ServiceDescriptor? invalid = services.FirstOrDefault(static descriptor =>
            descriptor.ServiceType == typeof(INewItemIndicatorStateService)
            && !descriptor.IsKeyedService
            && descriptor.Lifetime != ServiceLifetime.Scoped);
        if (invalid is not null) {
            throw new InvalidOperationException(
                $"{nameof(INewItemIndicatorStateService)} must be registered as Scoped (found: {invalid.Lifetime}). "
                + "Each circuit needs its own indicator state and timers.");
        }
    }

    private static void ValidateCommandExecutionAdmissionGateRegistration(IServiceCollection services) {
        ServiceDescriptor[] descriptors = [.. services.Where(static descriptor =>
            descriptor.ServiceType == typeof(ICommandExecutionAdmissionGate))];
        if (descriptors.Length == 0) {
            return;
        }

        if (descriptors.Length != 1
            || descriptors[0].IsKeyedService
            || descriptors[0].Lifetime != ServiceLifetime.Scoped) {
            throw new InvalidOperationException(
                $"A pre-registered {nameof(ICommandExecutionAdmissionGate)} topology must contain exactly one "
                + "non-keyed Scoped registration.");
        }
    }

    private static void ValidateTrackedDescriptor(
        IServiceCollection services,
        ServiceDescriptor expected,
        string serviceName) {
        ServiceDescriptor[] current = [.. services.Where(descriptor => descriptor.ServiceType == expected.ServiceType)];
        if (current.Length != 1 || !ReferenceEquals(current[0], expected)) {
            throw InvalidPendingOutcomeRegistration(
                $"{serviceName} was replaced or duplicated after FrontComposer established the producer boundary");
        }

        ValidateScopedOutcomeDescriptor(expected);
    }

    private static void ValidateScopedOutcomeDescriptor(ServiceDescriptor descriptor) {
        if (descriptor.IsKeyedService || descriptor.Lifetime != ServiceLifetime.Scoped) {
            throw InvalidPendingOutcomeRegistration(
                $"{descriptor.ServiceType.Name} must have exactly one non-keyed Scoped registration (found: {descriptor.Lifetime})");
        }
    }

    private static InvalidOperationException InvalidPendingOutcomeRegistration(string detail) =>
        new($"Invalid pending-command outcome producer registration: {detail}. "
            + "A single scoped instance must own accepted association, terminal resolution, and publication.");

    /// <summary>
    /// Chains Shell request-localization defaults into the adopter's DI pipeline (Story 3-1
    /// D24 / AC7). Adopters are expected to have called <c>services.AddLocalization()</c> before
    /// this — the framework deliberately does NOT double-add <see cref="AddLocalization"/> so
    /// adopters retain authoritative control over <see cref="Microsoft.Extensions.Localization.LocalizationOptions"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <c>FcShellResources</c>'s resx files are picked up by the default ASP.NET Core resource
    /// convention (resx BaseName == typeof(T).FullName). Register a different <see cref="IStringLocalizer{T}"/>
    /// implementation via <c>services.Replace</c> if you need to swap sources (e.g. a database-backed
    /// localizer for an enterprise whitelabel deployment).
    /// </para>
    /// <para>
    /// Use the fluent chain:
    /// <code>
    /// services.AddLocalization()
    ///         .AddHexalithShellLocalization()
    ///         .AddHexalithFrontComposer();
    /// </code>
    /// Or use the <see cref="AddHexalithFrontComposerQuickstart"/> sugar for a one-line setup.
    /// </para>
    /// </remarks>
    /// <param name="services">The service collection to configure.</param>
    /// <param name="configure">Optional request-localization customization hook.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddHexalithShellLocalization(
        this IServiceCollection services,
        Action<RequestLocalizationOptions>? configure = null) {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IConfigureOptions<RequestLocalizationOptions>, ShellRequestLocalizationOptionsSetup>());
        if (configure is not null) {
            _ = services.Configure(configure);
        }

        return services;
    }

    /// <summary>
    /// Opt-IN sugar that chains <c>services.AddLocalization()</c> + <see cref="AddHexalithShellLocalization"/>
    /// + <see cref="AddHexalithFrontComposer"/> into a single call (Story 3-1 D28). Intended for
    /// first-time adopters: the granular 3-call path stays the non-deprecated primary API.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Idempotent against duplicate <c>AddLocalization()</c> calls per ASP.NET Core conventions —
    /// the underlying registration uses <c>TryAdd</c> internally so calling it twice is a no-op.
    /// </para>
    /// <para>
    /// Pair with <c>builder.Host.UseDefaultServiceProvider(o =&gt; o.ValidateScopes = true)</c>
    /// so Singleton-captures of <see cref="IStorageService"/> (now Scoped per ADR-030) fail at
    /// boot instead of leaking a single circuit's writes across tenants.
    /// </para>
    /// </remarks>
    /// <param name="services">The service collection to configure.</param>
    /// <param name="configureFluxor">Optional Fluxor configuration (assembly scans etc.).</param>
    /// <param name="configureLocalization">Optional request-localization customization hook.</param>
    /// <returns>The service collection for chaining.</returns>
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2026:RequiresUnreferencedCode",
        Justification = "Quickstart delegates to AddHexalithFrontComposer, which is separately annotated.")]
    public static IServiceCollection AddHexalithFrontComposerQuickstart(
        this IServiceCollection services,
        Action<FluxorOptions>? configureFluxor = null,
        Action<RequestLocalizationOptions>? configureLocalization = null) {
        ArgumentNullException.ThrowIfNull(services);
        // AddLocalization is idempotent (TryAdd under the hood), so chaining it here never collides
        // with an adopter's own call.
        _ = services.AddLocalization();
        // P-26 (DN2-a, Pass-3 review fix): empty-state CTA wraps in <AuthorizeView> per AC2.5.
        // <AuthorizeView> requires IAuthorizationService; without it, an empty-state CTA render
        // throws InvalidOperationException at first user-visible empty grid. AddAuthorizationCore
        // is idempotent (TryAdd) and brings only the contract pieces (no policy evaluation
        // pipeline, no authentication scheme), so a quickstart adopter without auth still gets
        // the anonymous-user fall-through (default <AuthorizeView Policy=null> → user must be
        // authenticated → anonymous skips the CTA gracefully).
        _ = services.AddAuthorizationCore();
        _ = AddHexalithShellLocalization(services, configureLocalization);
        _ = AddHexalithFrontComposer(services, configureFluxor);
        return services;
    }

    /// <summary>
    /// Story 6-2 T4 — registers the SourceTools-emitted Level 2 projection-template manifest
    /// from the assembly containing <typeparamref name="TMarker"/> (Story 6-2 AC3).
    /// </summary>
    /// <remarks>
    /// <para>
    /// The lookup is a single fixed-name <see cref="Type.GetType(string)"/> call against the
    /// generated <c>__FrontComposerProjectionTemplatesRegistration</c> type — no broad
    /// reflection scan. When the assembly contains no Level 2 templates the call is a no-op,
    /// so it is safe to call unconditionally for every consuming Razor/Web project.
    /// </para>
    /// <para>
    /// Multiple invocations with different marker types compose: the registry merges all
    /// resolved descriptors and surfaces duplicate (projection, role) tuples through the same
    /// build-time HFC1037 / runtime ambiguous-slot fail-closed path.
    /// </para>
    /// </remarks>
    /// <typeparam name="TMarker">A type from the consuming Razor/Web assembly whose generated
    /// manifest should be loaded (typically the App component or Program type).</typeparam>
    /// <param name="services">The service collection to configure.</param>
    /// <returns>The service collection for chaining.</returns>
    [RequiresUnreferencedCode("Reads the generated __FrontComposerProjectionTemplatesRegistration type via reflection.")]
    public static IServiceCollection AddHexalithProjectionTemplates<TMarker>(this IServiceCollection services)
        where TMarker : class {
        ArgumentNullException.ThrowIfNull(services);

        IReadOnlyList<ProjectionTemplateDescriptor> descriptors =
            ProjectionTemplateAssemblySource.ResolveDescriptors(typeof(TMarker).Assembly);
        if (descriptors.Count == 0) {
            return services;
        }

        _ = services.AddSingleton(new ProjectionTemplateAssemblySource(descriptors));
        return services;
    }

    /// <summary>
    /// Registers SourceTools-emitted Level 2 projection-template descriptors through a strongly
    /// referenced generated manifest, avoiding runtime lookup of the generated manifest type.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <param name="descriptors">The generated <c>__FrontComposerProjectionTemplatesRegistration.Descriptors</c> list.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddHexalithProjectionTemplates(
        this IServiceCollection services,
        IReadOnlyList<ProjectionTemplateDescriptor> descriptors) {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(descriptors);

        if (descriptors.Count == 0) {
            return services;
        }

        _ = services.AddSingleton(new ProjectionTemplateAssemblySource(descriptors));
        return services;
    }

    /// <summary>
    /// Registers a custom <see cref="IDerivedValueProvider"/> at the HEAD of the chain so it wins
    /// over all built-ins (Story 2-2 ADR-014). Scoped by default; adopter may supply
    /// <see cref="ServiceLifetime.Singleton"/> for pure providers.
    /// </summary>
    public static IServiceCollection AddDerivedValueProvider<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] T>(
        this IServiceCollection services,
        ServiceLifetime lifetime = ServiceLifetime.Scoped)
        where T : class, IDerivedValueProvider {
        ArgumentNullException.ThrowIfNull(services);

        var descriptor = ServiceDescriptor.Describe(typeof(IDerivedValueProvider), typeof(T), lifetime);

        // Prepend so custom providers come first in enumeration order.
        services.Insert(0, descriptor);
        return services;
    }

    private static void CollectCommandRegistration(
        Type type,
        BoundedContextAttribute? markerContext,
        Dictionary<string, CommandGroup> commandGroups) {
        if (type.GetCustomAttribute<CommandAttribute>() is null) {
            return;
        }

        BoundedContextAttribute? commandContext = type.GetCustomAttribute<BoundedContextAttribute>();
        string? boundedContext = commandContext?.Name ?? markerContext?.Name;
        if (string.IsNullOrWhiteSpace(boundedContext)) {
            return;
        }

        if (!commandGroups.TryGetValue(boundedContext, out CommandGroup? group)) {
            group = new CommandGroup(commandContext?.DisplayLabel ?? markerContext?.DisplayLabel);
            commandGroups[boundedContext] = group;
        }

        string commandTypeName = type.FullName ?? type.Name;
        if (!group.Commands.Contains(commandTypeName)) {
            group.Commands.Add(commandTypeName);
        }
    }

    private static bool HasStaticManifestMember(
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)] Type type) {
        PropertyInfo? prop = type.GetProperty("Manifest", BindingFlags.Public | BindingFlags.Static);
        if (prop is not null && prop.PropertyType == typeof(DomainManifest)) {
            return true;
        }

        FieldInfo? field = type.GetField("Manifest", BindingFlags.Public | BindingFlags.Static);
        return field is not null && field.FieldType == typeof(DomainManifest);
    }

    private static DomainManifest? ReadStaticManifest(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)] Type type) {
        PropertyInfo? property = type.GetProperty("Manifest", BindingFlags.Public | BindingFlags.Static);
        if (property?.PropertyType == typeof(DomainManifest)) {
            return property.GetValue(null) as DomainManifest;
        }

        FieldInfo? field = type.GetField("Manifest", BindingFlags.Public | BindingFlags.Static);
        return field?.FieldType == typeof(DomainManifest)
            ? field.GetValue(null) as DomainManifest
            : null;
    }

    private sealed class CommandGroup {

        public CommandGroup(string? displayName) => DisplayName = displayName;

        public List<string> Commands { get; } = [];
        public string? DisplayName { get; }
    }

    private sealed class ShellRequestLocalizationOptionsSetup(IOptions<FcShellOptions> shellOptions)
        : IConfigureOptions<RequestLocalizationOptions> {

        public void Configure(RequestLocalizationOptions options) {
            ArgumentNullException.ThrowIfNull(options);

            FcShellOptions shell = shellOptions.Value;
            CultureInfo defaultCulture = new(shell.DefaultCulture);
            IReadOnlyList<string> configuredCultures = shell.SupportedCultures;
            List<CultureInfo> supportedCultures = [.. configuredCultures.Select(static culture => new CultureInfo(culture))];

            options.DefaultRequestCulture = new RequestCulture(defaultCulture);
            options.SupportedCultures = supportedCultures;
            options.SupportedUICultures = supportedCultures;
        }
    }
}
