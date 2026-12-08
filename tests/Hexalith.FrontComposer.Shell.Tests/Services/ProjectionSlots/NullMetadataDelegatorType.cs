using System.Reflection;

namespace Hexalith.FrontComposer.Shell.Tests.Services.ProjectionSlots;

/// <summary>
/// Delegating <see cref="Type"/> test double whose <see cref="FullName"/>, <see cref="Name"/>,
/// and <see cref="ToString"/> values can be controlled to exercise fallback formatting paths.
/// </summary>
internal sealed class NullMetadataDelegatorType(
    Type underlyingType,
    string? fullName,
    string name,
    string stringValue) : TypeDelegator(underlyingType)
{
    /// <inheritdoc />
    public override bool ContainsGenericParameters => typeImpl.ContainsGenericParameters;

    /// <inheritdoc />
    public override string? FullName => fullName;

    /// <inheritdoc />
    public override string Name => name;

    /// <inheritdoc />
    public override string ToString() => stringValue;
}
