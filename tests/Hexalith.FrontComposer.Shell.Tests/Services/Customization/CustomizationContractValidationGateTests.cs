using Hexalith.FrontComposer.Contracts.DevMode;
using Hexalith.FrontComposer.Contracts.Diagnostics;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Options;
using Hexalith.FrontComposer.Shell.Services.Customization;
using Hexalith.FrontComposer.Shell.Tests.Infrastructure.Telemetry;
using Hexalith.FrontComposer.Shell.Tests.Services.Diagnostics;

using Microsoft.Extensions.Logging;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Services.Customization;

public sealed class CustomizationContractValidationGateTests
{
    [Theory]
    [InlineData(CustomizationLevel.Level2, FcDiagnosticIds.HFC1035_ProjectionTemplateContractVersionMismatch, FcDiagnosticIds.HFC1035_ProjectionTemplateContractVersionMismatch)]
    [InlineData(CustomizationLevel.Level3, FcDiagnosticIds.HFC1041_ProjectionSlotContractVersionMismatch, FcDiagnosticIds.HFC1041_ProjectionSlotContractVersionMismatch)]
    [InlineData(CustomizationLevel.Level4, FcDiagnosticIds.HFC1045_ProjectionViewOverrideContractVersionMismatch, FcDiagnosticIds.HFC1045_ProjectionViewOverrideContractVersionMismatch)]
    [InlineData(CustomizationLevel.Level3, FcDiagnosticIds.HFC1045_ProjectionViewOverrideContractVersionMismatch, FcDiagnosticIds.HFC1601_ManifestInvalid)]
    [InlineData(CustomizationLevel.Level3, "UnrecognizedDiagnostic", FcDiagnosticIds.HFC1601_ManifestInvalid)]
    public async Task StartAsync_WhenStrictValidationRejectsRegistration_LogsBeforeThrowing(
        CustomizationLevel level,
        string rejectionDiagnosticId,
        string expectedDiagnosticId)
    {
        CustomizationContractRejection rejection = CustomizationContractMismatchDiagnosticProviderTests.NewRejection() with
        {
            Level = level,
            FieldName = "SensitiveProjectionField",
            DiagnosticId = rejectionDiagnosticId,
        };
        CustomizationContractRejectionLog rejectionLog = new();
        rejectionLog.Record(rejection);
        CapturingLogger<CustomizationContractValidationGate> logger = new();
        CustomizationContractValidationGate sut = new(
            Microsoft.Extensions.Options.Options.Create(new FcShellOptions
            {
                CustomizationContractValidation = CustomizationContractValidationMode.FailClosedOnMajorMismatch,
            }),
            rejectionLog,
            logger,
            Substitute.For<IProjectionTemplateRegistry>(),
            Substitute.For<IProjectionSlotRegistry>(),
            Substitute.For<IProjectionViewOverrideRegistry>());

        InvalidOperationException exception = await Should.ThrowAsync<InvalidOperationException>(
            () => sut.StartAsync(TestContext.Current.CancellationToken));

        CapturedLogEntry entry = logger.Entries.ShouldHaveSingleItem();
        entry.Level.ShouldBe(LogLevel.Error);
        entry.EventId.Id.ShouldBe(5822);
        entry.EventId.Name.ShouldBe("CustomizationValidationFailed");
        entry.Exception.ShouldBeNull();
        entry.State["DiagnosticId"].ShouldBe(FcDiagnosticIds.HFC1601_ManifestInvalid);
        entry.State["RejectionCount"].ShouldBe(1);
        ((string)entry.State["MessageDigest"]!).ShouldStartWith("sha256:");
        string hostLogText = exception.ToString();
        string[] sensitiveValues = [rejection.ProjectionTypeName, rejection.ComponentTypeName, rejection.Role, rejection.FieldName!];
        foreach (string sensitiveValue in sensitiveValues)
        {
            entry.Message.ShouldNotContain(sensitiveValue);
            hostLogText.ShouldNotContain(sensitiveValue);
        }

        hostLogText.ShouldNotContain("UnrecognizedDiagnostic");
        exception.Message.ShouldContain("detected 1 Major-mismatched override registration.");
        exception.Message.ShouldContain($"{expectedDiagnosticId} {level} decision=MajorMismatch");
        exception.Message.ShouldContain("expected=2.0.0 actual=1.0.0");
        exception.Message.ShouldContain("FcShellOptions.CustomizationContractValidation = LogAndSkip");
        exception.Message.ShouldContain($"https://hexalith.github.io/FrontComposer/diagnostics/{expectedDiagnosticId}");
    }
}
