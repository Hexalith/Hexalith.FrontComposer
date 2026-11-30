using System.Globalization;
using System.Text;

using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.DevMode;
using Hexalith.FrontComposer.Contracts.Diagnostics;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Infrastructure.Telemetry;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hexalith.FrontComposer.Shell.Services.Customization;

/// <summary>
/// Story 6-6 P17 / AC2. Hosted service that runs after the three customization registries
/// have hydrated their descriptors. When
/// <see cref="FcShellOptions.CustomizationContractValidation"/> is
/// <see cref="CustomizationContractValidationMode.FailClosedOnMajorMismatch"/>, throws if any
/// Major-mismatched descriptor was rejected by Level 2 / 3 / 4 registries during their
/// constructor pass. In <see cref="CustomizationContractValidationMode.LogAndSkip"/> (default),
/// this service is a no-op — the per-registry warning logs already surfaced the rejections.
/// </summary>
/// <remarks>
/// This service depends on the registry interfaces so registrations are forced to
/// instantiate (and therefore hydrate) before this gate runs. The dependency on
/// <see cref="ICustomizationContractRejectionLog"/> aggregates the rejection records emitted
/// by all three registries.
/// </remarks>
internal sealed class CustomizationContractValidationGate : IHostedService {
    private static readonly CompositeFormat _diagnosticLinkFormat = CompositeFormat.Parse(FcDiagnosticLinks.Format);

    private readonly IOptions<FcShellOptions> _options;
    private readonly ICustomizationContractRejectionLog _rejectionLog;
    private readonly ILogger<CustomizationContractValidationGate> _logger;

    public CustomizationContractValidationGate(
        IOptions<FcShellOptions> options,
        ICustomizationContractRejectionLog rejectionLog,
        ILogger<CustomizationContractValidationGate> logger,
        // Force-resolve registries so their constructors hydrate before validation.
        IProjectionTemplateRegistry templateRegistry,
        IProjectionSlotRegistry slotRegistry,
        IProjectionViewOverrideRegistry viewOverrideRegistry) {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(rejectionLog);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(templateRegistry);
        ArgumentNullException.ThrowIfNull(slotRegistry);
        ArgumentNullException.ThrowIfNull(viewOverrideRegistry);
        _options = options;
        _rejectionLog = rejectionLog;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken) {
        FcShellOptions options = _options.Value;
        IReadOnlyList<CustomizationContractRejection> rejections = _rejectionLog.Rejections;

        if (options.CustomizationContractValidation == CustomizationContractValidationMode.LogAndSkip) {
            return Task.CompletedTask;
        }

        if (rejections.Count == 0) {
            return Task.CompletedTask;
        }

        StringBuilder message = new();
        _ = message.Append(
            "FrontComposer customization-contract validation is in FailClosedOnMajorMismatch mode and detected ");
        _ = message.Append(rejections.Count.ToString(CultureInfo.InvariantCulture));
        _ = message.Append(" Major-mismatched override registration");
        _ = message.Append(rejections.Count == 1 ? "" : "s");
        _ = message.Append(". Adopters opting into strict validation must rebuild the affected ");
        _ = message.Append("templates / slot components / view replacements against the installed framework, ");
        _ = message.Append("or set FcShellOptions.CustomizationContractValidation = LogAndSkip.\n\n");

        for (int i = 0; i < rejections.Count; i++) {
            CustomizationContractRejection rejection = rejections[i];
            // The generic host can log this exception. Keep only framework diagnostic codes
            // and version information from the registration rejection.
            string diagnosticId = (rejection.Level, rejection.DiagnosticId) switch
            {
                (CustomizationLevel.Level2, FcDiagnosticIds.HFC1035_ProjectionTemplateContractVersionMismatch)
                    or (CustomizationLevel.Level3, FcDiagnosticIds.HFC1041_ProjectionSlotContractVersionMismatch)
                    or (CustomizationLevel.Level4, FcDiagnosticIds.HFC1045_ProjectionViewOverrideContractVersionMismatch) => rejection.DiagnosticId,
                _ => FcDiagnosticIds.HFC1601_ManifestInvalid,
            };

            _ = message.Append('[').Append(i + 1).Append("] ");
            _ = message.Append(diagnosticId).Append(' ');
            _ = message.Append(rejection.Level).Append(' ');
            _ = message.Append("decision=").Append(rejection.Comparison.Decision).Append(' ');
            _ = message.Append("expected=")
                .Append(rejection.Comparison.Expected.Major).Append('.')
                .Append(rejection.Comparison.Expected.Minor).Append('.')
                .Append(rejection.Comparison.Expected.Build).Append(' ');
            _ = message.Append("actual=")
                .Append(rejection.Comparison.Actual.Major).Append('.')
                .Append(rejection.Comparison.Actual.Minor).Append('.')
                .Append(rejection.Comparison.Actual.Build).Append(' ');
            _ = message.Append("docs=")
                .AppendFormat(CultureInfo.InvariantCulture, _diagnosticLinkFormat, diagnosticId)
                .Append('\n');
        }

        string final = message.ToString();
        FrontComposerWarningLog.CustomizationValidationFailed(
            _logger,
            FcDiagnosticIds.HFC1601_ManifestInvalid,
            rejections.Count,
            final);
        throw new InvalidOperationException(final);
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
