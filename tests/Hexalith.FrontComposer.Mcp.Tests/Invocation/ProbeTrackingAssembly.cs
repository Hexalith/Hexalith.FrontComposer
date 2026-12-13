using System.Reflection;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Test <see cref="Assembly"/> double that records <see cref="GetType(string, bool, bool)"/> probe counts
/// and optionally throws a configured load/unloading exception.
/// </summary>
internal sealed class ProbeTrackingAssembly : Assembly
{
    private readonly Exception? _exceptionToThrow;
    private readonly Type? _resolvedType;
    private int _probeCount;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProbeTrackingAssembly"/> class.
    /// </summary>
    /// <param name="resolvedType">Optional type returned when probed.</param>
    /// <param name="exceptionToThrow">Optional exception thrown on each probe.</param>
    internal ProbeTrackingAssembly(Type? resolvedType = null, Exception? exceptionToThrow = null)
    {
        _resolvedType = resolvedType;
        _exceptionToThrow = exceptionToThrow;
    }

    /// <summary>Gets the number of times <see cref="GetType(string, bool, bool)"/> was invoked.</summary>
    internal int ProbeCount => Volatile.Read(ref _probeCount);

    /// <inheritdoc />
    public override Type? GetType(string name, bool throwOnError, bool ignoreCase)
    {
        _ = Interlocked.Increment(ref _probeCount);
        if (_exceptionToThrow is not null)
        {
            throw _exceptionToThrow;
        }

        return _resolvedType;
    }
}
