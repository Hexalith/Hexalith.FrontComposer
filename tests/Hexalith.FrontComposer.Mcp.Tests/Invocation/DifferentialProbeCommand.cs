using System.ComponentModel.DataAnnotations;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Test command implementing <see cref="IValidatableObject"/> that reports construction and
/// contract-validation activity to an ambient <see cref="AsyncLocal{T}"/> counter scope.
/// </summary>
internal sealed class DifferentialProbeCommand : IValidatableObject
{
    private static readonly AsyncLocal<DifferentialProbeCounters?> AmbientCounters = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="DifferentialProbeCommand"/> class and
    /// records construction when an ambient counter scope is active.
    /// </summary>
    public DifferentialProbeCommand()
    {
        AmbientCounters.Value?.RecordConstruction();
    }

    /// <summary>Gets or sets the server-injected message identifier.</summary>
    public string MessageId { get; set; } = string.Empty;

    /// <summary>Gets or sets the server-injected command identifier.</summary>
    public string CommandId { get; set; } = string.Empty;

    /// <summary>Gets or sets the server-injected correlation identifier.</summary>
    public string CorrelationId { get; set; } = string.Empty;

    /// <summary>Gets or sets the server-injected tenant identifier.</summary>
    public string TenantId { get; set; } = string.Empty;

    /// <summary>Gets or sets the server-injected user identifier.</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>Gets or sets the bounded command amount (valid range 1..100 when supplied).</summary>
    public int Amount { get; set; } = 1;

    /// <summary>Gets or sets an optional text label.</summary>
    public string? Label { get; set; }

    /// <summary>
    /// Activates <paramref name="counters"/> for the current async execution flow and returns
    /// an <see cref="IDisposable"/> that restores the previous counter scope.
    /// </summary>
    /// <param name="counters">The per-probe counter instance to activate.</param>
    /// <returns>A scope token that restores the prior ambient counter value on disposal.</returns>
    internal static IDisposable BeginScope(DifferentialProbeCounters counters)
    {
        ArgumentNullException.ThrowIfNull(counters);
        DifferentialProbeCounters? previous = AmbientCounters.Value;
        AmbientCounters.Value = counters;
        return new SpyCallbackDisposable(() => AmbientCounters.Value = previous);
    }

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        AmbientCounters.Value?.RecordValidation();

        if (Amount is < 1 or > 100)
        {
            yield return new ValidationResult("Amount must be between 1 and 100.", [nameof(Amount)]);
        }
    }
}
