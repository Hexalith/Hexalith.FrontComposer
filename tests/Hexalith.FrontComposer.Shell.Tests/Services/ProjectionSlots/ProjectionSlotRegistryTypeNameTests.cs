using Hexalith.FrontComposer.Contracts.Diagnostics;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Services.Customization;
using Hexalith.FrontComposer.Shell.Services.Diagnostics;
using Hexalith.FrontComposer.Shell.Services.ProjectionSlots;
using Hexalith.FrontComposer.Shell.Tests.Infrastructure.Telemetry;

using Microsoft.Extensions.Logging;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Services.ProjectionSlots;

/// <summary>
/// Verifies that <see cref="ProjectionSlotRegistry"/> handles projection, component, and field
/// types whose <see cref="Type.FullName"/> is <see langword="null"/> — as well as closed and
/// open array types — without throwing, recording empty rejection names, or logging null
/// diagnostic payloads (DW-1242).
/// </summary>
public sealed class ProjectionSlotRegistryTypeNameTests
{
    /// <summary>
    /// Gets special projection CLR types including types whose <see cref="Type.FullName"/> is
    /// <see langword="null"/> alongside their expected deterministic formatted names.
    /// </summary>
    public static TheoryData<Type, string> SpecialProjectionTypes => new()
    {
        { typeof(int).MakeByRefType(), "System.Int32&" },
        { typeof(int).MakePointerType(), "System.Int32*" },
        { typeof(List<>), "System.Collections.Generic.List`1" },
        { typeof(List<>).GetGenericArguments()[0], "T" },
        { typeof(List<>).GetGenericArguments()[0].MakeArrayType(), "T[]" },
        { typeof(List<>).GetGenericArguments()[0].MakeByRefType(), "T&" },
        { typeof(List<>).GetGenericArguments()[0].MakePointerType(), "T*" },
        { typeof(List<>).MakeArrayType(), "System.Collections.Generic.List`1[]" },
        {
            typeof(Dictionary<,>).MakeGenericType(typeof(string), typeof(List<>).GetGenericArguments()[0]),
            "Dictionary`2"
        },
        {
            new NullMetadataDelegatorType(typeof(List<>), fullName: null, name: string.Empty, stringValue: "CustomDelegator"),
            "CustomDelegator"
        },
        {
            new NullMetadataDelegatorType(typeof(List<>), fullName: null, name: string.Empty, stringValue: string.Empty),
            "<unknown>"
        },
    };

    /// <summary>
    /// Verifies Major-version mismatch rejections always record a non-empty deterministic
    /// <see cref="CustomizationContractRejection.ProjectionTypeName"/> even when
    /// <see cref="Type.FullName"/> is <see langword="null"/>.
    /// </summary>
    /// <param name="projectionType">Special or null-FullName projection type.</param>
    /// <param name="expectedName">Expected deterministic formatted type name.</param>
    [Theory]
    [MemberData(nameof(SpecialProjectionTypes), DisableDiscoveryEnumeration = true)]
    public void MajorMismatchRecordsDeterministicProjectionTypeName(Type projectionType, string expectedName)
    {
        CapturingLogger<ProjectionSlotRegistry> logger = new();
        CustomizationContractRejectionLog rejectionLog = new();
        ProjectionSlotDescriptor descriptor = new(
            ProjectionType: projectionType,
            FieldName: nameof(ProjectionSlotRegistryTests.SlotProjection.Priority),
            FieldType: typeof(int),
            Role: null,
            ComponentType: typeof(ProjectionSlotRegistryTests.AnyPrioritySlot),
            ContractVersion: (ProjectionSlotContractVersion.Major + 1) * 1_000_000);

        ProjectionSlotRegistry registry = Should.NotThrow(
            () => new ProjectionSlotRegistry(logger, [new ProjectionSlotDescriptorSource([descriptor])], rejectionLog));

        registry.Descriptors.ShouldBeEmpty();

        CustomizationContractRejection rejection = rejectionLog.Rejections.ShouldHaveSingleItem();
        rejection.ProjectionTypeName.ShouldBe(expectedName);
        rejection.ProjectionTypeName.ShouldNotBeNullOrWhiteSpace();
        rejection.ComponentTypeName.ShouldBe(typeof(ProjectionSlotRegistryTests.AnyPrioritySlot).FullName);

        CustomizationContractMismatchDiagnosticProvider diagnosticProvider = new(rejectionLog);
        CustomizationDiagnostic diagnostic = diagnosticProvider.GetDiagnostics().ShouldHaveSingleItem();
        diagnostic.ProjectionTypeName.ShouldBe(expectedName);

        CapturedLogEntry warning = logger.Entries
            .Where(static candidate => candidate.Level == LogLevel.Warning)
            .ShouldHaveSingleItem();
        warning.EventId.Id.ShouldBe(5825);
        warning.EventId.Name.ShouldBe("ProjectionSlotIncompatibleContractVersion");
    }

    /// <summary>
    /// Verifies Major-version mismatch rejections record a non-empty deterministic
    /// <see cref="CustomizationContractRejection.ComponentTypeName"/> when the component type
    /// also has a <see langword="null"/> <see cref="Type.FullName"/>.
    /// </summary>
    [Fact]
    public void MajorMismatchWithNullFullNameComponentRecordsDeterministicComponentTypeName()
    {
        CapturingLogger<ProjectionSlotRegistry> logger = new();
        CustomizationContractRejectionLog rejectionLog = new();
        Type nullFullNameProjection = typeof(List<>).GetGenericArguments()[0].MakeArrayType();
        Type nullFullNameComponent = typeof(ProjectionSlotRegistryTests.OpenGenericSlot<>)
            .MakeGenericType(typeof(List<>).GetGenericArguments()[0]);
        nullFullNameProjection.FullName.ShouldBeNull();
        nullFullNameComponent.FullName.ShouldBeNull();

        ProjectionSlotDescriptor descriptor = new(
            ProjectionType: nullFullNameProjection,
            FieldName: nameof(ProjectionSlotRegistryTests.SlotProjection.Priority),
            FieldType: typeof(int),
            Role: null,
            ComponentType: nullFullNameComponent,
            ContractVersion: (ProjectionSlotContractVersion.Major + 1) * 1_000_000);

        ProjectionSlotRegistry registry = Should.NotThrow(
            () => new ProjectionSlotRegistry(logger, [new ProjectionSlotDescriptorSource([descriptor])], rejectionLog));

        registry.Descriptors.ShouldBeEmpty();

        CustomizationContractRejection rejection = rejectionLog.Rejections.ShouldHaveSingleItem();
        rejection.ProjectionTypeName.ShouldBe("T[]");
        rejection.ComponentTypeName.ShouldBe("OpenGenericSlot`1");
    }

    /// <summary>
    /// Verifies Minor-version drift diagnostics receive a non-null deterministic projection name
    /// and subsequent invalid-projection validation still rejects the descriptor fail-soft.
    /// </summary>
    /// <param name="projectionType">Special or null-FullName projection type.</param>
    /// <param name="expectedName">Expected deterministic formatted type name.</param>
    [Theory]
    [MemberData(nameof(SpecialProjectionTypes), DisableDiscoveryEnumeration = true)]
    public void MinorDriftLogsDeterministicProjectionTypeNameAndRejectsInvalidProjectionFailSoft(
        Type projectionType,
        string expectedName)
    {
        CapturingLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotDescriptor descriptor = new(
            ProjectionType: projectionType,
            FieldName: nameof(ProjectionSlotRegistryTests.SlotProjection.Priority),
            FieldType: typeof(int),
            Role: null,
            ComponentType: typeof(ProjectionSlotRegistryTests.AnyPrioritySlot),
            ContractVersion: ProjectionSlotContractVersion.Current + 1_000);

        ProjectionSlotRegistry registry = Should.NotThrow(
            () => new ProjectionSlotRegistry(logger, [new ProjectionSlotDescriptorSource([descriptor])]));

        registry.Descriptors.ShouldBeEmpty();

        CapturedLogEntry driftEntry = logger.Entries
            .Where(static candidate => candidate.Level == LogLevel.Information)
            .ShouldHaveSingleItem();
        driftEntry.EventId.Id.ShouldBe(6016);
        driftEntry.EventId.Name.ShouldBe("ProjectionSlotContractVersionDrift");
        driftEntry.State["Projection"].ShouldBe(expectedName);
        driftEntry.Message.ShouldContain(expectedName);
        driftEntry.Message.ShouldNotContain("(null)");

        CapturedLogEntry warning = logger.Entries
            .Where(static candidate => candidate.Level == LogLevel.Warning)
            .ShouldHaveSingleItem();
        warning.EventId.Id.ShouldBe(5826);
        warning.EventId.Name.ShouldBe("ProjectionSlotInvalidComponent");
        warning.Message.ShouldContain("ReasonCategory=InvalidProjectionType.");
    }

    /// <summary>
    /// Verifies current-version descriptors carrying special or null-FullName projection types
    /// are rejected fail-soft with HFC1039 without preventing valid sibling registrations.
    /// </summary>
    /// <param name="projectionType">Special or null-FullName projection type.</param>
    /// <param name="expectedName">Expected deterministic formatted type name (unused beyond theory data alignment).</param>
    [Theory]
    [MemberData(nameof(SpecialProjectionTypes), DisableDiscoveryEnumeration = true)]
    public void CurrentVersionRejectsSpecialProjectionTypeFailSoftAndPreservesValidSibling(
        Type projectionType,
        string expectedName)
    {
        expectedName.ShouldNotBeNullOrWhiteSpace();
        CapturingLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotDescriptor invalid = new(
            ProjectionType: projectionType,
            FieldName: nameof(ProjectionSlotRegistryTests.SlotProjection.Priority),
            FieldType: typeof(int),
            Role: null,
            ComponentType: typeof(ProjectionSlotRegistryTests.AnyPrioritySlot),
            ContractVersion: ProjectionSlotContractVersion.Current);
        ProjectionSlotDescriptor valid = new(
            ProjectionType: typeof(ProjectionSlotRegistryTests.SlotProjection),
            FieldName: nameof(ProjectionSlotRegistryTests.SlotProjection.Priority),
            FieldType: typeof(int),
            Role: null,
            ComponentType: typeof(ProjectionSlotRegistryTests.AnyPrioritySlot),
            ContractVersion: ProjectionSlotContractVersion.Current);

        ProjectionSlotRegistry registry = Should.NotThrow(
            () => new ProjectionSlotRegistry(logger, [new ProjectionSlotDescriptorSource([invalid, valid])]));

        registry.Descriptors.ShouldHaveSingleItem().ShouldBe(valid);
        registry.Resolve(
            typeof(ProjectionSlotRegistryTests.SlotProjection),
            null,
            nameof(ProjectionSlotRegistryTests.SlotProjection.Priority)).ShouldBe(valid);

        CapturedLogEntry warning = logger.Entries
            .Where(static candidate => candidate.Level == LogLevel.Warning)
            .ShouldHaveSingleItem();
        warning.EventId.Id.ShouldBe(5826);
        warning.EventId.Name.ShouldBe("ProjectionSlotInvalidComponent");
        warning.Message.ShouldContain("ReasonCategory=InvalidProjectionType.");
    }

    /// <summary>
    /// Verifies closed array projection types are valid closed generic type arguments for slot
    /// registration, resolution, and diagnostics, whereas open-generic array types are rejected.
    /// </summary>
    /// <param name="arrayProjectionType">Closed array projection type.</param>
    /// <param name="componentType">Matching test slot component type.</param>
    /// <param name="expectedName">Expected CLR full type name.</param>
    [Theory]
    [InlineData(typeof(int[]), typeof(ProjectionSlotTestComponent<int[]>), "System.Int32[]")]
    [InlineData(typeof(string[,]), typeof(ProjectionSlotTestComponent<string[,]>), "System.String[,]")]
    public void ClosedArrayProjectionTypeRegistersResolvesAndLogsDeterministicName(
        Type arrayProjectionType,
        Type componentType,
        string expectedName)
    {
        CapturingLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotDescriptor descriptor = new(
            ProjectionType: arrayProjectionType,
            FieldName: nameof(Array.Length),
            FieldType: typeof(int),
            Role: null,
            ComponentType: componentType,
            ContractVersion: ProjectionSlotContractVersion.Current + 1_000);

        ProjectionSlotRegistry registry = Should.NotThrow(
            () => new ProjectionSlotRegistry(logger, [new ProjectionSlotDescriptorSource([descriptor])]));

        registry.Descriptors.ShouldHaveSingleItem().ShouldBe(descriptor);
        registry.Resolve(arrayProjectionType, null, nameof(Array.Length)).ShouldBe(descriptor);

        CapturedLogEntry driftEntry = logger.Entries
            .Where(static candidate => candidate.Level == LogLevel.Information)
            .ShouldHaveSingleItem();
        driftEntry.EventId.Id.ShouldBe(6016);
        driftEntry.State["Projection"].ShouldBe(expectedName);
        logger.Entries.Where(static candidate => candidate.Level == LogLevel.Warning).ShouldBeEmpty();

        Type openGenericArray = typeof(List<>).GetGenericArguments()[0].MakeArrayType();
        Should.Throw<ArgumentException>(() => registry.Resolve(openGenericArray, null, nameof(Array.Length)))
            .ParamName.ShouldBe("projectionType");
    }

    /// <summary>
    /// Verifies array field types such as <see cref="string"/>[] and <see cref="int"/>[,] on a
    /// valid class projection register and resolve cleanly with zero warnings.
    /// </summary>
    /// <param name="arrayFieldType">Closed array field CLR type.</param>
    /// <param name="componentType">Matching field-slot component type.</param>
    [Theory]
    [InlineData(typeof(string[]), typeof(ProjectionSlotFieldTestComponent<ProjectionSlotRegistryTests.SlotProjection, string[]>))]
    [InlineData(typeof(int[,]), typeof(ProjectionSlotFieldTestComponent<ProjectionSlotRegistryTests.SlotProjection, int[,]>))]
    public void ArrayFieldTypeOnValidProjectionRegistersAndResolvesCleanly(Type arrayFieldType, Type componentType)
    {
        CapturingLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotDescriptor descriptor = new(
            ProjectionType: typeof(ProjectionSlotRegistryTests.SlotProjection),
            FieldName: "Tags",
            FieldType: arrayFieldType,
            Role: null,
            ComponentType: componentType,
            ContractVersion: ProjectionSlotContractVersion.Current);

        ProjectionSlotRegistry registry = Should.NotThrow(
            () => new ProjectionSlotRegistry(logger, [new ProjectionSlotDescriptorSource([descriptor])]));

        registry.Descriptors.ShouldHaveSingleItem().ShouldBe(descriptor);
        registry.Resolve(typeof(ProjectionSlotRegistryTests.SlotProjection), null, "Tags").ShouldBe(descriptor);
        logger.Entries.ShouldBeEmpty();
    }
}
