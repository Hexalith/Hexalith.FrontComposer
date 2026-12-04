using System.Diagnostics.CodeAnalysis;

namespace Hexalith.FrontComposer.Shell.Tests.Components.Feedback;

/// <summary>Metadata specimens for distinctions not represented on every feedback member.</summary>
internal sealed class FcFeedbackPublicApiMetadataFixture
{
    /// <summary>Initializes an instance and satisfies the required contract.</summary>
    [SetsRequiredMembers]
    public FcFeedbackPublicApiMetadataFixture() => InitOnly = string.Empty;

    /// <summary>Gets a property with no setter.</summary>
    public string GetOnly { get; } = string.Empty;

    /// <summary>Gets a property with a private setter.</summary>
    public string PrivateSetter { get; private set; } = string.Empty;

    /// <summary>Gets an init-only property.</summary>
    public required string InitOnly { get; init; }

    /// <summary>Sets a property with no getter.</summary>
    public string WriteOnly { set => PrivateSetter = value; }

    /// <summary>Gets or sets a property with an internal getter.</summary>
    public string InternalGetter { internal get; set; } = string.Empty;

    /// <summary>Reports whether a value is present.</summary>
    /// <param name="value">The value to check.</param>
    /// <returns>Whether the value is present.</returns>
    public static bool HasValue([NotNullWhen(true)] string? value) => value is not null;

    /// <summary>Returns the input without changing its null state.</summary>
    /// <param name="value">The input value.</param>
    /// <returns>The input value.</returns>
    [return: NotNullIfNotNull(nameof(value))]
    public static string? Echo(string? value) => value;

    /// <summary>Reads the fixture as a nullable string.</summary>
    /// <param name="fixture">The optional fixture.</param>
    public static implicit operator string?(FcFeedbackPublicApiMetadataFixture? fixture) => fixture?.GetOnly;
}
