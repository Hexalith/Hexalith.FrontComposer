using Hexalith.FrontComposer.Contracts.Lifecycle;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Canonical ULID factory spy that records every identity allocation made by MCP command dispatch.
/// </summary>
internal sealed class SpyUlidFactory : IUlidFactory
{
    private const string CrockfordAlphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
    private int _allocationCount;
    private int _sequence;

    /// <summary>Gets the number of ULID allocations observed since construction or last reset.</summary>
    internal int AllocationCount => Volatile.Read(ref _allocationCount);

    /// <summary>Resets the observed allocation counter while keeping issued ULIDs monotonic and unique.</summary>
    internal void ResetCounter() => Interlocked.Exchange(ref _allocationCount, 0);

    /// <inheritdoc />
    public string NewUlid()
    {
        _ = Interlocked.Increment(ref _allocationCount);
        int next = Interlocked.Increment(ref _sequence);
        char high = CrockfordAlphabet[(next / CrockfordAlphabet.Length) % CrockfordAlphabet.Length];
        char low = CrockfordAlphabet[next % CrockfordAlphabet.Length];
        return $"01JZ0R5K9N8W4Y7V3Q2P6C1A{high}{low}";
    }
}
