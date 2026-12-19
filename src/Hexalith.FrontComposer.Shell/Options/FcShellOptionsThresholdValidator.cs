using Hexalith.FrontComposer.Contracts;

using Microsoft.Extensions.Options;

namespace Hexalith.FrontComposer.Shell.Options;

/// <summary>
/// Story 2-4 Decision D12 + Story 2-5 Decision D6 — cross-property validator for lifecycle + form
/// thresholds on <see cref="FcShellOptions"/>. <c>[Range]</c> attributes cover per-property bounds;
/// this validator enforces:
/// <list type="bullet">
///   <item><description><c>SyncPulse &lt; StillSyncing &lt; TimeoutAction</c> (Story 2-4).</description></item>
///   <item><description><c>FormAbandonmentThresholdSeconds * 1000 &gt; StillSyncingThresholdMs</c> (Story 2-5) — abandonment must not fire before "Still syncing…" has had a chance to show.</description></item>
///   <item><description><c>IdempotentInfoToastDurationMs &lt;= ConfirmedToastDurationMs</c> (Story 2-5) — Info dismisses no later than Success for UX consistency.</description></item>
///   <item><description><c>MaxPendingCommandPollingDurationMs</c> must exceed both <c>TimeoutActionThresholdMs</c>
///   and the fixed 10,000 ms degraded threshold, even with polling disabled.</description></item>
/// </list>
/// </summary>
/// <remarks>
/// Registered <c>AFTER</c> <see cref="OptionsBuilderDataAnnotationsExtensions.ValidateDataAnnotations{TOptions}"/>
/// so <c>[Range]</c> failures surface first (Amelia review 2026-04-16 Medium 2).
/// </remarks>
public sealed class FcShellOptionsThresholdValidator : IValidateOptions<FcShellOptions> {
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, FcShellOptions options) {
        ArgumentNullException.ThrowIfNull(options);

        FcLifecycleOptions lifecycle = options.Lifecycle;
        FcFormOptions form = options.Form;
        FcThemingOptions theming = options.Theming;

        List<string>? failures = null;
        if (lifecycle.SyncPulseThresholdMs >= lifecycle.StillSyncingThresholdMs) {
            failures = [$"FcShellOptions.SyncPulseThresholdMs ({lifecycle.SyncPulseThresholdMs}) must be strictly less than StillSyncingThresholdMs ({lifecycle.StillSyncingThresholdMs})."];
        }

        if (lifecycle.StillSyncingThresholdMs >= lifecycle.TimeoutActionThresholdMs) {
            (failures ??= []).Add($"FcShellOptions.StillSyncingThresholdMs ({lifecycle.StillSyncingThresholdMs}) must be strictly less than TimeoutActionThresholdMs ({lifecycle.TimeoutActionThresholdMs}).");
        }

        if (form.FormAbandonmentThresholdSeconds * 1000L <= lifecycle.StillSyncingThresholdMs) {
            (failures ??= []).Add($"FcShellOptions.FormAbandonmentThresholdSeconds ({form.FormAbandonmentThresholdSeconds}s = {form.FormAbandonmentThresholdSeconds * 1000}ms) must exceed StillSyncingThresholdMs ({lifecycle.StillSyncingThresholdMs}ms) so abandonment cannot fire before the still-syncing badge has had a chance to show.");
        }

        if (lifecycle.IdempotentInfoToastDurationMs > lifecycle.ConfirmedToastDurationMs) {
            (failures ??= []).Add($"FcShellOptions.IdempotentInfoToastDurationMs ({lifecycle.IdempotentInfoToastDurationMs}) must not exceed ConfirmedToastDurationMs ({lifecycle.ConfirmedToastDurationMs}); the idempotent Info bar must dismiss no later than the Success bar.");
        }

        // Story 3-1 D14 / AC7 — SupportedCultures must include DefaultCulture, otherwise request
        // localization silently falls back to the invariant culture and our EN/FR resource files
        // never resolve. Non-OrdinalIgnoreCase (plain Ordinal) so "en" and "EN" are distinct — BCP-47
        // convention uses lowercase language tags which the RegularExpression on DefaultCulture enforces.
        if (theming.SupportedCultures is not null
            && !theming.SupportedCultures.Contains(theming.DefaultCulture, StringComparer.Ordinal)) {
            (failures ??= []).Add($"FcShellOptions.SupportedCultures must include DefaultCulture ('{theming.DefaultCulture}'); currently contains [{string.Join(", ", theming.SupportedCultures)}].");
        }

        // Story 4-4 D10 — the server-side virtualization lane must trigger strictly BEFORE the
        // unfiltered cap, otherwise a projection hitting the cap would full-render (client-side lane)
        // before the ItemsProvider path had a chance to page.
        if (options.VirtualizationServerSideThreshold >= options.MaxUnfilteredItems) {
            (failures ??= []).Add($"FcShellOptions.VirtualizationServerSideThreshold ({options.VirtualizationServerSideThreshold}) must be strictly less than MaxUnfilteredItems ({options.MaxUnfilteredItems}).");
        }

        // Story 5-2 D2 — the ETag cache is bounded by LocalStorageMaxEntries because it shares the
        // same browser localStorage budget. Otherwise a busy ETag cache could evict unrelated
        // persisted state (theme, density, navigation, DataGrid preferences).
        if (options.MaxETagCacheEntries > options.LocalStorageMaxEntries) {
            (failures ??= []).Add($"FcShellOptions.MaxETagCacheEntries ({options.MaxETagCacheEntries}) must not exceed LocalStorageMaxEntries ({options.LocalStorageMaxEntries}).");
        }

        // Story 5-5 P19 / Story 11.7 DW-0470 — pending-command polling can never tick more
        // entries than the pending-entry cap allows to remain addressable in client state.
        // Otherwise the poller could spend budget on entries the client has already evicted
        // and could never apply the provider response to.
        if (options.MaxPendingCommandPollingPerTick > options.MaxPendingCommandEntries) {
            (failures ??= []).Add($"FcShellOptions.MaxPendingCommandPollingPerTick ({options.MaxPendingCommandPollingPerTick}) must not exceed MaxPendingCommandEntries ({options.MaxPendingCommandEntries}).");
        }

        if (options.PendingCommandPollingIntervalMs > 0
            && options.PendingCommandPollingIntervalMs > options.MaxPendingCommandPollingDurationMs) {
            (failures ??= []).Add($"FcShellOptions.PendingCommandPollingIntervalMs ({options.PendingCommandPollingIntervalMs}) must not exceed MaxPendingCommandPollingDurationMs ({options.MaxPendingCommandPollingDurationMs}) when command-status polling is enabled.");
        }

        if (options.MaxPendingCommandPollingDurationMs <= lifecycle.TimeoutActionThresholdMs) {
            (failures ??= []).Add($"FcShellOptions.MaxPendingCommandPollingDurationMs ({options.MaxPendingCommandPollingDurationMs}) must be greater than TimeoutActionThresholdMs ({lifecycle.TimeoutActionThresholdMs}) so degraded UI can surface before polling expiry resolves the command to DegradedExhausted.");
        }

        if (options.MaxPendingCommandPollingDurationMs <= FcLifecycleOptions.DegradedAfterAcceptanceMs) {
            (failures ??= []).Add($"FcShellOptions.MaxPendingCommandPollingDurationMs ({options.MaxPendingCommandPollingDurationMs}) must exceed the degraded threshold ({FcLifecycleOptions.DegradedAfterAcceptanceMs} ms) even when the action prompt starts earlier.");
        }

        if (options.CommandDispatchRetryAttempts > 0
            && options.CommandDispatchRetryDelayMs > options.MaxPendingCommandPollingDurationMs) {
            (failures ??= []).Add($"FcShellOptions.CommandDispatchRetryDelayMs ({options.CommandDispatchRetryDelayMs}) must not exceed MaxPendingCommandPollingDurationMs ({options.MaxPendingCommandPollingDurationMs}) when command dispatch retry is enabled.");
        }

        return failures is null ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
