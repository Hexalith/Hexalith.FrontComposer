using System.Collections;

using Hexalith.FrontComposer.Shell.Services.ProjectionSlots;

namespace Hexalith.FrontComposer.Shell.Tests.Services.ProjectionSlots;

/// <summary>
/// Custom deferred <see cref="IEnumerable{T}"/> of <see cref="ProjectionSlotDescriptorSource"/>
/// that yields a configured prefix and optionally throws during enumeration lifecycle hooks.
/// </summary>
internal sealed class ThrowingSlotSourceSequence : IEnumerable<ProjectionSlotDescriptorSource>
{
    private readonly IReadOnlyList<ProjectionSlotDescriptorSource?> _prefix;
    private readonly Func<Exception>? _throwOnGetEnumerator;
    private readonly Func<Exception>? _throwOnMoveNext;
    private readonly Func<Exception>? _throwOnDispose;

    /// <summary>
    /// Initializes a new instance of the <see cref="ThrowingSlotSourceSequence"/> class.
    /// </summary>
    /// <param name="prefix">Sources yielded before any deferred failure occurs.</param>
    /// <param name="throwOnGetEnumerator">Optional factory for an exception thrown from <see cref="GetEnumerator"/>.</param>
    /// <param name="throwOnMoveNext">Optional factory for an exception thrown after yielding <paramref name="prefix"/>.</param>
    /// <param name="throwOnDispose">Optional factory for an exception thrown when disposing the enumerator.</param>
    public ThrowingSlotSourceSequence(
        IReadOnlyList<ProjectionSlotDescriptorSource?> prefix,
        Func<Exception>? throwOnGetEnumerator = null,
        Func<Exception>? throwOnMoveNext = null,
        Func<Exception>? throwOnDispose = null)
    {
        ArgumentNullException.ThrowIfNull(prefix);
        _prefix = prefix;
        _throwOnGetEnumerator = throwOnGetEnumerator;
        _throwOnMoveNext = throwOnMoveNext;
        _throwOnDispose = throwOnDispose;
    }

    /// <inheritdoc />
    public IEnumerator<ProjectionSlotDescriptorSource> GetEnumerator()
        => _throwOnGetEnumerator is not null
            ? throw _throwOnGetEnumerator()
            : new ThrowingEnumerator<ProjectionSlotDescriptorSource>(_prefix, _throwOnMoveNext, _throwOnDispose);

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
