using System.Collections;

using Hexalith.FrontComposer.Contracts.Rendering;

namespace Hexalith.FrontComposer.Shell.Tests.Services.ProjectionSlots;

/// <summary>
/// Custom <see cref="IReadOnlyList{T}"/> of <see cref="ProjectionSlotDescriptor"/> whose
/// enumerator yields a configured prefix and optionally throws during enumeration lifecycle hooks.
/// </summary>
internal sealed class ThrowingSlotDescriptorList : IReadOnlyList<ProjectionSlotDescriptor>
{
    private readonly IReadOnlyList<ProjectionSlotDescriptor?> _prefix;
    private readonly Func<Exception>? _throwOnGetEnumerator;
    private readonly Func<Exception>? _throwOnMoveNext;
    private readonly Func<Exception>? _throwOnDispose;

    /// <summary>
    /// Initializes a new instance of the <see cref="ThrowingSlotDescriptorList"/> class.
    /// </summary>
    /// <param name="prefix">Descriptors yielded before any deferred failure occurs.</param>
    /// <param name="throwOnGetEnumerator">Optional factory for an exception thrown from <see cref="GetEnumerator"/>.</param>
    /// <param name="throwOnMoveNext">Optional factory for an exception thrown after yielding <paramref name="prefix"/>.</param>
    /// <param name="throwOnDispose">Optional factory for an exception thrown when disposing the enumerator.</param>
    public ThrowingSlotDescriptorList(
        IReadOnlyList<ProjectionSlotDescriptor?> prefix,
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
    public int Count => _prefix.Count;

    /// <inheritdoc />
    public ProjectionSlotDescriptor this[int index] => _prefix[index]!;

    /// <inheritdoc />
    public IEnumerator<ProjectionSlotDescriptor> GetEnumerator()
        => _throwOnGetEnumerator is not null
            ? throw _throwOnGetEnumerator()
            : new ThrowingEnumerator<ProjectionSlotDescriptor>(_prefix, _throwOnMoveNext, _throwOnDispose);

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
