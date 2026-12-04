using Hexalith.FrontComposer.Contracts.Lifecycle;

using NUlid.Rng;

namespace Hexalith.FrontComposer.Shell.Services.Lifecycle;

/// <summary>
/// Default <see cref="IUlidFactory"/> that generates ULIDs from UTC time and random entropy.
/// Public construction uses cryptographic entropy for the 80-bit random portion of the
/// 128-bit Crockford Base32 identifier (Decision D3 / ADR-018).
/// </summary>
public sealed class UlidFactory : IUlidFactory
{
    private static readonly CSUlidRng _cryptographicEntropy = new();
    private readonly TimeProvider _timeProvider;

    /// <summary>Initializes a factory with the default cryptographic entropy source.</summary>
    public UlidFactory()
        : this(_cryptographicEntropy)
    {
    }

    /// <summary>Initializes a factory with an explicit entropy source and optional clock.</summary>
    /// <param name="entropySource">The source of the ULID's random bytes.</param>
    /// <param name="timeProvider">The source of UTC timestamps. Defaults to the system clock.</param>
    internal UlidFactory(IUlidRng entropySource, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(entropySource);
        EntropySource = entropySource;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>Gets the entropy source used to construct each ULID.</summary>
    internal IUlidRng EntropySource { get; }

    /// <inheritdoc/>
    public string NewUlid() => NUlid.Ulid.NewUlid(_timeProvider.GetUtcNow(), EntropySource).ToString();
}
