namespace Hexalith.FrontComposer.Shell.Options;

/// <summary>Shell settings for lifecycle feedback thresholds and toast durations.</summary>
internal sealed class FcLifecycleOptions
{
    /// <summary>Fixed AM-17 threshold, independent of the configurable action prompt.</summary>
    internal const int DegradedAfterAcceptanceMs = 10_000;

    /// <inheritdoc cref="FcShellOptions.SyncPulseThresholdMs"/>
    internal int SyncPulseThresholdMs { get; set; } = 300;

    /// <inheritdoc cref="FcShellOptions.StillSyncingThresholdMs"/>
    internal int StillSyncingThresholdMs { get; set; } = 2_000;

    /// <inheritdoc cref="FcShellOptions.TimeoutActionThresholdMs"/>
    internal int TimeoutActionThresholdMs { get; set; } = 10_000;

    /// <inheritdoc cref="FcShellOptions.ConfirmedToastDurationMs"/>
    internal int ConfirmedToastDurationMs { get; set; } = 5_000;

    /// <inheritdoc cref="FcShellOptions.IdempotentInfoToastDurationMs"/>
    internal int IdempotentInfoToastDurationMs { get; set; } = 5_000;
}
