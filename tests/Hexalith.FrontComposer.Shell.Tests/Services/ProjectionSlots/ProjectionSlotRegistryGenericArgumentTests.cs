using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Services.ProjectionSlots;
using Hexalith.FrontComposer.Shell.Tests.Infrastructure.Telemetry;

using Microsoft.Extensions.Logging;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Services.ProjectionSlots;

/// <summary>
/// Verifies that <see cref="ProjectionSlotRegistry"/> rejects invalid generic context arguments
/// and generic constraint reflection failures fail-soft with HFC1039 instead of throwing.
/// </summary>
public sealed class ProjectionSlotRegistryGenericArgumentTests
{
    /// <summary>Gets CLR types that cannot be used as closed generic arguments for <see cref="FieldSlotContext{TProjection, TField}"/>.</summary>
    public static TheoryData<Type> InvalidGenericArgumentTypes => new()
    {
        typeof(void),
        typeof(List<>),
        typeof(Dictionary<,>).MakeGenericType(typeof(string), typeof(List<>).GetGenericArguments()[0]),
        typeof(List<>).GetGenericArguments()[0],
        typeof(List<>).MakeArrayType(),
        typeof(int).MakeByRefType(),
        typeof(int).MakePointerType(),
        typeof(Span<char>),
    };

    /// <summary>Verifies invalid field types log HFC1039 fail-soft and do not prevent subsequent valid registrations.</summary>
    /// <param name="fieldType">Invalid generic argument type supplied as the descriptor field type.</param>
    [Theory]
    [MemberData(nameof(InvalidGenericArgumentTypes), DisableDiscoveryEnumeration = true)]
    public void RegistrationLogsHfc1039AndSkipsInvalidFieldType(Type fieldType)
    {
        ArgumentNullException.ThrowIfNull(fieldType);

        CapturingLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotDescriptor invalid = new(
            ProjectionType: typeof(ProjectionSlotRegistryTests.SlotProjection),
            FieldName: "InvalidField",
            FieldType: fieldType,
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
        registry.Resolve(typeof(ProjectionSlotRegistryTests.SlotProjection), null, nameof(ProjectionSlotRegistryTests.SlotProjection.Priority))
            .ShouldBe(valid);
        registry.Resolve(typeof(ProjectionSlotRegistryTests.SlotProjection), null, "InvalidField").ShouldBeNull();

        CapturedLogEntry entry = logger.Entries
            .Where(static candidate => candidate.Level == LogLevel.Warning)
            .ShouldHaveSingleItem();
        entry.EventId.Id.ShouldBe(5826);
        entry.EventId.Name.ShouldBe("ProjectionSlotInvalidComponent");
        entry.Message.ShouldContain("HFC1039");
        ((string)entry.State["ReasonCategory"]!).ShouldStartWith("sha256:");
        if (!string.IsNullOrEmpty(fieldType.FullName))
        {
            entry.Message.ShouldNotContain(fieldType.FullName, Case.Sensitive);
        }
    }

    /// <summary>Verifies <see cref="ProjectionSlotRegistry.TryMakeSlotContextType"/> succeeds for valid closed types.</summary>
    [Fact]
    public void TryMakeSlotContextTypeConstructsClosedFieldSlotContextForValidTypes()
    {
        bool created = ProjectionSlotRegistry.TryMakeSlotContextType(
            typeof(FieldSlotContext<,>),
            typeof(ProjectionSlotRegistryTests.SlotProjection),
            typeof(int),
            out Type? contextType,
            out string? reason);

        created.ShouldBeTrue();
        contextType.ShouldBe(typeof(FieldSlotContext<ProjectionSlotRegistryTests.SlotProjection, int>));
        reason.ShouldBeNull();
    }

    /// <summary>Verifies <see cref="ProjectionSlotRegistry.TryMakeSlotContextType"/> succeeds when generic constraints are satisfied.</summary>
    [Fact]
    public void TryMakeSlotContextTypeConstructsClosedConstrainedContextWhenConstraintsSatisfied()
    {
        bool created = ProjectionSlotRegistry.TryMakeSlotContextType(
            typeof(ConstrainedFieldSlotContext<,>),
            typeof(ProjectionSlotRegistryTests.SlotProjection),
            typeof(int),
            out Type? contextType,
            out string? reason);

        created.ShouldBeTrue();
        contextType.ShouldBe(typeof(ConstrainedFieldSlotContext<ProjectionSlotRegistryTests.SlotProjection, int>));
        reason.ShouldBeNull();
    }

    /// <summary>Verifies field-type generic constraint violations return false with a fixed safe reason instead of throwing.</summary>
    [Fact]
    public void TryMakeSlotContextTypeRejectsFieldGenericConstraintViolation()
    {
        bool created = ProjectionSlotRegistry.TryMakeSlotContextType(
            typeof(ConstrainedFieldSlotContext<,>),
            typeof(ProjectionSlotRegistryTests.SlotProjection),
            typeof(string),
            out Type? contextType,
            out string? reason);

        created.ShouldBeFalse();
        contextType.ShouldBeNull();
        reason.ShouldNotBeNullOrWhiteSpace();
        reason.ShouldNotContain(typeof(string).FullName!, Case.Sensitive);
        reason.ShouldNotContain(nameof(ProjectionSlotRegistryTests.SlotProjection), Case.Sensitive);
    }

    /// <summary>Verifies projection-type generic constraint violations return false with a fixed safe reason instead of throwing.</summary>
    [Fact]
    public void TryMakeSlotContextTypeRejectsProjectionGenericConstraintViolation()
    {
        bool created = ProjectionSlotRegistry.TryMakeSlotContextType(
            typeof(ConstrainedFieldSlotContext<,>),
            typeof(int),
            typeof(int),
            out Type? contextType,
            out string? reason);

        created.ShouldBeFalse();
        contextType.ShouldBeNull();
        reason.ShouldNotBeNullOrWhiteSpace();
        reason.ShouldNotContain(typeof(int).FullName!, Case.Sensitive);
    }

    /// <summary>Verifies invalid projection types fail soft in <see cref="ProjectionSlotRegistry.TryMakeSlotContextType"/>.</summary>
    /// <param name="projectionType">Invalid generic argument type supplied as projection type.</param>
    [Theory]
    [MemberData(nameof(InvalidGenericArgumentTypes), DisableDiscoveryEnumeration = true)]
    public void TryMakeSlotContextTypeRejectsInvalidProjectionType(Type projectionType)
    {
        bool created = ProjectionSlotRegistry.TryMakeSlotContextType(
            typeof(FieldSlotContext<,>),
            projectionType,
            typeof(int),
            out Type? contextType,
            out string? reason);

        created.ShouldBeFalse();
        contextType.ShouldBeNull();
        reason.ShouldNotBeNullOrWhiteSpace();
    }

    /// <summary>Verifies invalid field types fail soft in <see cref="ProjectionSlotRegistry.TryMakeSlotContextType"/>.</summary>
    /// <param name="fieldType">Invalid generic argument type supplied as field type.</param>
    [Theory]
    [MemberData(nameof(InvalidGenericArgumentTypes), DisableDiscoveryEnumeration = true)]
    public void TryMakeSlotContextTypeRejectsInvalidFieldType(Type fieldType)
    {
        bool created = ProjectionSlotRegistry.TryMakeSlotContextType(
            typeof(FieldSlotContext<,>),
            typeof(ProjectionSlotRegistryTests.SlotProjection),
            fieldType,
            out Type? contextType,
            out string? reason);

        created.ShouldBeFalse();
        contextType.ShouldBeNull();
        reason.ShouldNotBeNullOrWhiteSpace();
    }

    /// <summary>Verifies reflection failures such as <see cref="NotSupportedException"/> and <see cref="TypeLoadException"/> fail soft without leaking exception text.</summary>
    /// <param name="useTypeLoadException">When <see langword="true"/>, throws <see cref="TypeLoadException"/>; otherwise throws <see cref="NotSupportedException"/>.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TryMakeSlotContextTypeHandlesNotSupportedAndTypeLoadExceptions(bool useTypeLoadException)
    {
        const string sensitiveDetail = "sensitive-internal-reflection-detail";
        ThrowingGenericContextType throwingDefinition = new(
            () => useTypeLoadException
                ? new TypeLoadException(sensitiveDetail)
                : new NotSupportedException(sensitiveDetail));

        bool created = ProjectionSlotRegistry.TryMakeSlotContextType(
            throwingDefinition,
            typeof(ProjectionSlotRegistryTests.SlotProjection),
            typeof(int),
            out Type? contextType,
            out string? reason);

        created.ShouldBeFalse();
        contextType.ShouldBeNull();
        reason.ShouldNotBeNullOrWhiteSpace();
        reason.ShouldNotContain(sensitiveDetail, Case.Sensitive);
    }

    /// <summary>Verifies unexpected exceptions from <see cref="Type.MakeGenericType(Type[])"/> are not swallowed.</summary>
    [Fact]
    public void TryMakeSlotContextTypePropagatesUnexpectedReflectionExceptions()
    {
        ThrowingGenericContextType throwingDefinition = new(() => new InvalidOperationException("unexpected"));

        _ = Should.Throw<InvalidOperationException>(() =>
            ProjectionSlotRegistry.TryMakeSlotContextType(
                throwingDefinition,
                typeof(ProjectionSlotRegistryTests.SlotProjection),
                typeof(int),
                out _,
                out _));
    }

    /// <summary>Verifies programmer-error arguments to <see cref="ProjectionSlotRegistry.TryMakeSlotContextType"/> still fail fast.</summary>
    [Fact]
    public void TryMakeSlotContextTypeThrowsForInvalidGenericContextDefinition()
    {
        _ = Should.Throw<ArgumentNullException>(() =>
            ProjectionSlotRegistry.TryMakeSlotContextType(null!, typeof(ProjectionSlotRegistryTests.SlotProjection), typeof(int), out _, out _));
        _ = Should.Throw<ArgumentNullException>(() =>
            ProjectionSlotRegistry.TryMakeSlotContextType(typeof(FieldSlotContext<,>), null!, typeof(int), out _, out _));
        _ = Should.Throw<ArgumentNullException>(() =>
            ProjectionSlotRegistry.TryMakeSlotContextType(typeof(FieldSlotContext<,>), typeof(ProjectionSlotRegistryTests.SlotProjection), null!, out _, out _));
        _ = Should.Throw<ArgumentException>(() =>
            ProjectionSlotRegistry.TryMakeSlotContextType(typeof(string), typeof(ProjectionSlotRegistryTests.SlotProjection), typeof(int), out _, out _));
        _ = Should.Throw<ArgumentException>(() =>
            ProjectionSlotRegistry.TryMakeSlotContextType(typeof(List<>), typeof(ProjectionSlotRegistryTests.SlotProjection), typeof(int), out _, out _));
    }
}
