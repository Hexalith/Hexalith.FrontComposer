namespace Hexalith.FrontComposer.Shell.Options;

/// <summary>Shell settings for form presentation, defaults, and interaction settings.</summary>
internal sealed class FcFormOptions
{
    /// <inheritdoc cref="FcShellOptions.FullPageFormMaxWidth"/>
    internal string FullPageFormMaxWidth { get; set; } = "720px";

    /// <inheritdoc cref="FcShellOptions.EmbeddedBreadcrumb"/>
    internal bool EmbeddedBreadcrumb { get; set; } = true;

    /// <inheritdoc cref="FcShellOptions.LastUsedDisabled"/>
    internal bool LastUsedDisabled { get; set; }

    /// <inheritdoc cref="FcShellOptions.FormAbandonmentThresholdSeconds"/>
    internal int FormAbandonmentThresholdSeconds { get; set; } = 30;

    /// <inheritdoc cref="FcShellOptions.CommandTargetResolutionTimeoutMs"/>
    internal int CommandTargetResolutionTimeoutMs { get; set; } = 500;
}
