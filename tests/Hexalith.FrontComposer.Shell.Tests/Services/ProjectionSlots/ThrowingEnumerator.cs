using System.Collections;

namespace Hexalith.FrontComposer.Shell.Tests.Services.ProjectionSlots;

/// <summary>
/// Test <see cref="IEnumerator{T}"/> that yields a prefix sequence and optionally throws on
/// <see cref="MoveNext"/> or <see cref="Dispose"/>.
/// </summary>
/// <typeparam name="T">Element type produced by the enumerator.</typeparam>
internal sealed class ThrowingEnumerator<T> : IEnumerator<T>
{
    private readonly IReadOnlyList<T?> _prefix;
    private readonly Func<Exception>? _throwOnMoveNext;
    private readonly Func<Exception>? _throwOnDispose;
    private int _index = -1;

    /// <summary>
    /// Initializes a new instance of the <see cref="ThrowingEnumerator{T}"/> class.
    /// </summary>
    /// <param name="prefix">Items yielded before any deferred <see cref="MoveNext"/> failure.</param>
    /// <param name="throwOnMoveNext">Optional factory for an exception thrown after yielding <paramref name="prefix"/>.</param>
    /// <param name="throwOnDispose">Optional factory for an exception thrown from <see cref="Dispose"/>.</param>
    public ThrowingEnumerator(
        IReadOnlyList<T?> prefix,
        Func<Exception>? throwOnMoveNext = null,
        Func<Exception>? throwOnDispose = null)
    {
        ArgumentNullException.ThrowIfNull(prefix);
        _prefix = prefix;
        _throwOnMoveNext = throwOnMoveNext;
        _throwOnDispose = throwOnDispose;
    }

    /// <inheritdoc />
    public T Current => _index >= 0 && _index < _prefix.Count ? _prefix[_index]! : default!;

    /// <inheritdoc />
    object? IEnumerator.Current => Current;

    /// <inheritdoc />
    public bool MoveNext()
    {
        _index++;
        if (_index < _prefix.Count)
        {
            return true;
        }

        if (_throwOnMoveNext is not null)
        {
            throw _throwOnMoveNext();
        }

        return false;
    }

    /// <inheritdoc />
    public void Reset() => _index = -1;

    /// <inheritdoc />
    public void Dispose()
    {
        if (_throwOnDispose is not null)
        {
            throw _throwOnDispose();
        }
    }
}
