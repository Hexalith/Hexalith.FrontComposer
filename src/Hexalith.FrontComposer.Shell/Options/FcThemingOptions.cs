using Hexalith.FrontComposer.Contracts.Rendering;

namespace Hexalith.FrontComposer.Shell.Options;

/// <summary>Shell settings for theme, density, and locale defaults.</summary>
internal sealed class FcThemingOptions
{
    /// <inheritdoc cref="FcShellOptions.AccentColor"/>
    internal string AccentColor { get; set; } = "#0097A7";

    /// <inheritdoc cref="FcShellOptions.DefaultCulture"/>
    internal string DefaultCulture { get; set; } = "en";

    /// <inheritdoc cref="FcShellOptions.SupportedCultures"/>
    internal IReadOnlyList<string> SupportedCultures { get; set; } = ["en", "fr"];

    /// <inheritdoc cref="FcShellOptions.DefaultDensity"/>
    internal DensityLevel? DefaultDensity { get; set; }
}
