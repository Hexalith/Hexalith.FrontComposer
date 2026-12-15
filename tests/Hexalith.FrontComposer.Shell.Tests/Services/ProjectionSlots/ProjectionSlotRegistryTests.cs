using System.Linq.Expressions;
using System.Security.Cryptography;
using System.Text;

using Hexalith.FrontComposer.Contracts.Attributes;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Extensions;
using Hexalith.FrontComposer.Shell.Services.ProjectionSlots;
using Hexalith.FrontComposer.Shell.Tests.Infrastructure.Telemetry;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Services.ProjectionSlots;

/// <summary>
/// Story 6-3 T3/T4/T7/T11 — runtime slot descriptor registry semantics.
/// </summary>
public sealed class ProjectionSlotRegistryTests {
    [Fact]
    public void Resolve_ExactRoleMatch_WinsOverAnyRoleSlot() {
        ProjectionSlotRegistry registry = NewRegistry(
            Descriptor("Priority", typeof(int), ProjectionRole.DetailRecord, typeof(DetailPrioritySlot)),
            Descriptor("Priority", typeof(int), null, typeof(AnyPrioritySlot)));

        ProjectionSlotDescriptor? resolved = registry.Resolve(typeof(SlotProjection), ProjectionRole.DetailRecord, "Priority");

        resolved.ShouldNotBeNull();
        resolved!.ComponentType.ShouldBe(typeof(DetailPrioritySlot));
        registry.Resolve((SlotProjection projection) => projection.Priority, ProjectionRole.DetailRecord)
            .ShouldBeSameAs(resolved);
    }

    [Fact]
    public void Resolve_FallsBackToAnyRoleSlot_WhenExactRoleMissing() {
        ListLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotRegistry registry = new(logger,
        [
            new ProjectionSlotDescriptorSource([
                Descriptor("Priority", typeof(int), null, typeof(AnyPrioritySlot)),
            ]),
        ]);

        ProjectionSlotDescriptor? resolved = registry.Resolve(typeof(SlotProjection), ProjectionRole.Timeline, "Priority");

        resolved.ShouldNotBeNull();
        resolved!.ComponentType.ShouldBe(typeof(AnyPrioritySlot));
        registry.Resolve<SlotProjection, object?>(projection => projection.Priority, ProjectionRole.Timeline)
            .ShouldBeSameAs(resolved);
        logger.Entries.ShouldBeEmpty();
    }

    [Fact]
    public void Resolve_DifferentField_ReturnsNull() {
        ProjectionSlotRegistry registry = NewRegistry(
            Descriptor("Priority", typeof(int), null, typeof(AnyPrioritySlot)));

        registry.Resolve(typeof(SlotProjection), null, "Name").ShouldBeNull();
        registry.Resolve((SlotProjection projection) => projection.Name).ShouldBeNull();
    }

    [Fact]
    public void Resolve_InvalidSelector_ThrowsSameValidationAsRegistration()
    {
        Expression<Func<SlotProjection, int>> field = projection => projection.Name.Length;
        ServiceCollection services = new();
        IProjectionSlotRegistry registry = NewRegistry();

        ProjectionSlotSelectorException registrationError = Should.Throw<ProjectionSlotSelectorException>(
            () => services.AddSlotOverride<SlotProjection, int, AnyPrioritySlot>(field));
        ProjectionSlotSelectorException lookupError = Should.Throw<ProjectionSlotSelectorException>(
            () => registry.Resolve(field));

        lookupError.Message.ShouldBe(registrationError.Message);
        lookupError.ParamName.ShouldBe(registrationError.ParamName);
        lookupError.HelpLink.ShouldBe(registrationError.HelpLink);
    }

    [Fact]
    public void ResolveKeepsExactAndRoleAgnosticSlotsIndependentAcrossFields()
    {
        ProjectionSlotDescriptor detailPriority = Descriptor(
            nameof(SlotProjection.Priority), typeof(int), ProjectionRole.DetailRecord, typeof(DetailPrioritySlot));
        ProjectionSlotDescriptor anyName = Descriptor(
            nameof(SlotProjection.Name), typeof(string), null, typeof(NameSlot));
        ProjectionSlotRegistry registry = new(
            NullLogger<ProjectionSlotRegistry>.Instance,
            [new ProjectionSlotDescriptorSource([detailPriority]), new ProjectionSlotDescriptorSource([anyName])]);

        registry.Resolve(typeof(SlotProjection), ProjectionRole.DetailRecord, nameof(SlotProjection.Priority)).ShouldBe(detailPriority);
        registry.Resolve(typeof(SlotProjection), ProjectionRole.DetailRecord, nameof(SlotProjection.Name)).ShouldBe(anyName);

        registry.Resolve(typeof(SlotProjection), ProjectionRole.Timeline, nameof(SlotProjection.Priority)).ShouldBeNull();
        registry.Resolve(typeof(SlotProjection), ProjectionRole.Timeline, nameof(SlotProjection.Name)).ShouldBe(anyName);

        registry.Resolve(typeof(SlotProjection), null, nameof(SlotProjection.Priority)).ShouldBeNull();
        registry.Resolve(typeof(SlotProjection), null, nameof(SlotProjection.Name)).ShouldBe(anyName);
    }

    [Fact]
    public void MissingSlotsLogOneFallbackReason()
    {
        // A registry with no conflicts must not ask the provider to enable warnings.
        ListLogger<ProjectionSlotRegistry> logger = new() { ThrowOnWarningProbe = true };
        ProjectionSlotRegistry registry = new(logger, []);

        registry.Resolve(typeof(SlotProjection), ProjectionRole.Timeline, "clientField\r\nexample").ShouldBeNull();
        registry.Resolve(typeof(SlotProjection), ProjectionRole.DetailRecord, "otherField").ShouldBeNull();

        var entry = logger.Entries.ShouldHaveSingleItem();
        entry.Level.ShouldBe(LogLevel.Debug);
        entry.EventId.Id.ShouldBe(6073);
        entry.EventId.Name.ShouldBe("ProjectionSlotResolutionFallback");
        entry.Message.ShouldBe("No Level 3 projection slot selected. Generated field rendering applies. Reason=NoMatch.");
    }

    [Fact]
    public void DisabledDebugLoggingPreservesFallbackSample()
    {
        ListLogger<ProjectionSlotRegistry> logger = new() { DebugEnabled = false };
        ProjectionSlotRegistry registry = new(logger, []);

        registry.Resolve(typeof(SlotProjection), null, "Name").ShouldBeNull();
        logger.Entries.ShouldBeEmpty();

        logger.DebugEnabled = true;
        registry.Resolve(typeof(SlotProjection), null, "Name").ShouldBeNull();

        logger.Entries.ShouldHaveSingleItem().EventId.Id.ShouldBe(6073);
    }

    [Theory]
    [InlineData(null, ProjectionRole.Timeline)]
    [InlineData(ProjectionRole.DetailRecord, ProjectionRole.DetailRecord)]
    public void AmbiguousSlotLogsFallbackAtDebugLevel(ProjectionRole? slotRole, ProjectionRole requestedRole)
    {
        ListLogger<ProjectionSlotRegistry> logger = new();
        List<ProjectionSlotDescriptor> descriptors =
        [
            Descriptor("Priority", typeof(int), slotRole, typeof(DetailPrioritySlot)),
            Descriptor("Priority", typeof(int), slotRole, typeof(SecondPrioritySlot)),
        ];
        if (slotRole is not null)
        {
            descriptors.Add(Descriptor("Priority", typeof(int), null, typeof(AnyPrioritySlot)));
        }

        ProjectionSlotRegistry registry = new(logger, [new ProjectionSlotDescriptorSource(descriptors)]);

        registry.Resolve(typeof(SlotProjection), requestedRole, "Name").ShouldBeNull();
        registry.Resolve(typeof(SlotProjection), requestedRole, "Priority").ShouldBeNull();
        registry.Resolve((SlotProjection projection) => projection.Priority, requestedRole).ShouldBeNull();

        var entries = logger.Entries.Where(static entry => entry.Level == LogLevel.Debug).ToArray();
        entries.Select(static entry => entry.EventId.Id).ShouldBe([6073, 6073]);
        entries.ShouldAllBe(static entry => entry.EventId.Name == "ProjectionSlotResolutionFallback");
        entries[0].Message.ShouldBe("No Level 3 projection slot selected. Generated field rendering applies. Reason=NoMatch.");
        entries[1].Message.ShouldBe("No Level 3 projection slot selected. Generated field rendering applies. Reason=Ambiguous.");
    }

    [Fact]
    public void FieldNamesUseOrdinalCaseSensitiveMatching()
    {
        ProjectionSlotDescriptor canonical = Descriptor(
            nameof(SlotProjection.Priority), typeof(int), null, typeof(AnyPrioritySlot));
        ProjectionSlotDescriptor lowercase = Descriptor(
            "priority", typeof(int), null, typeof(SecondPrioritySlot));
        ProjectionSlotRegistry registry = NewRegistry(canonical, lowercase);

        registry.Resolve(typeof(SlotProjection), null, nameof(SlotProjection.Priority)).ShouldBe(canonical);
        registry.Resolve((SlotProjection projection) => projection.Priority).ShouldBeSameAs(canonical);
        registry.Resolve(typeof(SlotProjection), null, "priority").ShouldBe(lowercase);
        registry.Resolve(typeof(SlotProjection), null, "PRIORITY").ShouldBeNull();
    }

    [Theory]
    [InlineData(false, false, 2)]
    [InlineData(false, true, 1)]
    [InlineData(true, false, 0)]
    public void Resolve_DuplicateExactSlot_FailsClosed(
        bool throwOnWarningProbe,
        bool throwOnFirstConflict,
        int expectedWarnings)
    {
        string priority = nameof(SlotProjection.Priority);
        string name = nameof(SlotProjection.Name);
        ProjectionSlotDescriptor unaffected = Descriptor(name, typeof(string), null, typeof(NameSlot));
        ListLogger<ProjectionSlotRegistry> logger = new()
        {
            ThrowOnWarningProbe = throwOnWarningProbe,
            ThrowOnFirstEventId = throwOnFirstConflict ? 5827 : null,
        };
        ProjectionSlotRegistry registry = new(logger,
        [
            new ProjectionSlotDescriptorSource([
                Descriptor(priority, typeof(int), null, typeof(AnyPrioritySlot)),
                Descriptor(priority, typeof(int), null, typeof(SecondPrioritySlot)),
                Descriptor(priority, typeof(int), null, typeof(DetailPrioritySlot)),
                unaffected,
            ]),
        ]);

        registry.Resolve(typeof(SlotProjection), null, priority).ShouldBeNull();
        registry.Resolve(typeof(SlotProjection), null, name).ShouldBe(unaffected);
        registry.Descriptors.ShouldHaveSingleItem().ShouldBe(unaffected);
        logger.Entries.Count(static entry => entry.EventId.Id == 5827).ShouldBe(expectedWarnings);
    }

    [Fact]
    public void Resolve_IncompatibleComponent_FallsBackToDefault() {
        ProjectionSlotRegistry registry = NewRegistry(
            Descriptor("Priority", typeof(int), null, typeof(WrongContextSlot)));

        registry.Resolve(typeof(SlotProjection), null, "Priority").ShouldBeNull();
        registry.Resolve((SlotProjection projection) => projection.Priority).ShouldBeNull();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Resolve_OpenGenericComponent_FallsBackToDefault(bool useOpenConstructedType)
    {
        Type componentType = useOpenConstructedType
            ? typeof(OpenGenericSlot<>).MakeGenericType(typeof(List<>))
            : typeof(OpenGenericSlot<>);
        CapturingLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotDescriptor descriptor = Descriptor(
            nameof(SlotProjection.Priority), typeof(int), null, componentType);
        ProjectionSlotRegistry registry = new(logger, [new ProjectionSlotDescriptorSource([descriptor])]);

        CapturedLogEntry entry = logger.Entries.ShouldHaveSingleItem();
        entry.Level.ShouldBe(LogLevel.Warning);
        entry.EventId.Id.ShouldBe(5826);
        entry.EventId.Name.ShouldBe("ProjectionSlotInvalidComponent");
        // This digest represents the registration reason "Component type is open generic."
        entry.State["ReasonCategory"].ShouldBe("sha256:6e56c444cd6ae90c");

        registry.Resolve(typeof(SlotProjection), null, nameof(SlotProjection.Priority)).ShouldBeNull();
    }

    [Fact]
    public void Descriptors_ExposeOnlyValidNonAmbiguousDescriptors() {
        ProjectionSlotRegistry registry = NewRegistry(
            Descriptor("Priority", typeof(int), null, typeof(AnyPrioritySlot)),
            Descriptor("Name", typeof(int), null, typeof(WrongContextSlot)));

        registry.Descriptors.Single().FieldName.ShouldBe("Priority");
    }

    // GB-P8 — argument-guard coverage.

    [Fact]
    public void Constructor_NullSources_Throws()
        => Should.Throw<ArgumentNullException>(
            () => new ProjectionSlotRegistry(NullLogger<ProjectionSlotRegistry>.Instance, sources: null!));

    [Fact]
    public void Resolve_NullProjectionType_Throws() {
        ProjectionSlotRegistry registry = NewRegistry();
        Should.Throw<ArgumentNullException>(() => registry.Resolve(null!, null, "Priority"));
    }

    /// <summary>Gets invalid generic argument types for registry checks.</summary>
    public static TheoryData<Type> InvalidProjectionTypes => new()
    {
        typeof(List<>),
        typeof(void),
        typeof(int).MakeByRefType(),
        typeof(int).MakePointerType(),
        typeof(Span<int>),
    };

    [Theory]
    [MemberData(nameof(InvalidProjectionTypes), DisableDiscoveryEnumeration = true)]
    public void ResolveRejectsInvalidProjectionType(Type projectionType) {
        ProjectionSlotRegistry registry = NewRegistry();

        Should.Throw<ArgumentException>(() => registry.Resolve(projectionType, null, "Priority"))
            .ParamName.ShouldBe(nameof(projectionType));
    }

    [Fact]
    public void Resolve_WhitespaceFieldName_Throws() {
        ProjectionSlotRegistry registry = NewRegistry();
        Should.Throw<ArgumentException>(() => registry.Resolve(typeof(SlotProjection), null, "   "));
    }

    // GB-P9 — diagnostic emission verification via capturing logger.

    [Fact]
    public void Register_IncompatibleContractVersionMajor_LogsHfc1041_And_DescriptorIsIgnored() {
        ListLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotDescriptor mismatched = new(
            ProjectionType: typeof(SlotProjection),
            FieldName: "Priority",
            FieldType: typeof(int),
            Role: null,
            ComponentType: typeof(AnyPrioritySlot),
            ContractVersion: (ProjectionSlotContractVersion.Major + 1) * 1_000_000);

        ProjectionSlotRegistry registry = new(logger, [new ProjectionSlotDescriptorSource([mismatched])]);

        registry.Resolve(typeof(SlotProjection), null, "Priority").ShouldBeNull();
        logger.Entries.ShouldContain(e => e.Level == LogLevel.Warning && e.Message.Contains("HFC1041") && e.Message.Contains("incompatible contract version"));
    }

    [Fact]
    public void Register_InvalidContractVersionZero_LogsHfc1041Invalid_And_DescriptorIsIgnored() {
        ListLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotDescriptor invalid = new(
            ProjectionType: typeof(SlotProjection),
            FieldName: "Priority",
            FieldType: typeof(int),
            Role: null,
            ComponentType: typeof(AnyPrioritySlot),
            ContractVersion: 0);

        ProjectionSlotRegistry registry = new(logger, [new ProjectionSlotDescriptorSource([invalid])]);

        registry.Resolve(typeof(SlotProjection), null, "Priority").ShouldBeNull();
        logger.Entries.ShouldContain(e => e.Level == LogLevel.Warning && e.Message.Contains("HFC1041") && e.Message.Contains("invalid contract version"));
    }

    [Fact]
    public void Register_MinorContractVersionDrift_LogsHfc1041Information_And_DescriptorIsAccepted() {
        ListLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotDescriptor minorDrift = new(
            ProjectionType: typeof(SlotProjection),
            FieldName: "Priority",
            FieldType: typeof(int),
            Role: null,
            ComponentType: typeof(AnyPrioritySlot),
            ContractVersion: ProjectionSlotContractVersion.Current + 1_000);

        ProjectionSlotRegistry registry = new(logger, [new ProjectionSlotDescriptorSource([minorDrift])]);

        ProjectionSlotDescriptor? resolved = registry.Resolve(typeof(SlotProjection), null, "Priority");
        resolved.ShouldNotBeNull();
        resolved!.ComponentType.ShouldBe(typeof(AnyPrioritySlot));
        logger.Entries.ShouldContain(e => e.Level == LogLevel.Information
            && e.Message.Contains("HFC1041")
            && e.Message.Contains("Override accepted"));
    }

    [Theory]
    [InlineData(0, 1, false)]
    [InlineData(0, 1, true)]
    [InlineData(0, 1_000, false)]
    [InlineData(0, 1_000, true)]
    [InlineData(1, 1_000, false)]
    [InlineData(1, 1_000, true)]
    public void Register_EquivalentSlotVersions_ResolvesPreferredDescriptor(
        int firstOffset, int secondOffset, bool reverse)
    {
        string field = nameof(SlotProjection.Priority);
        ProjectionSlotDescriptor first = Descriptor(field, typeof(int), null, typeof(AnyPrioritySlot)) with
        {
            ContractVersion = ProjectionSlotContractVersion.Current + firstOffset,
        };
        ProjectionSlotDescriptor second = first with
        {
            ContractVersion = ProjectionSlotContractVersion.Current + secondOffset,
        };
        ListLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotRegistry registry = new(logger,
        [
            new ProjectionSlotDescriptorSource([reverse ? second : first]),
            new ProjectionSlotDescriptorSource([reverse ? first : second]),
        ]);

        ProjectionSlotDescriptor expected = firstOffset == 0 ? first : second;
        registry.Resolve(typeof(SlotProjection), null, field).ShouldBe(expected);
        registry.Descriptors.ShouldHaveSingleItem().ShouldBe(expected);
        logger.Entries.ShouldNotContain(static entry => entry.EventId.Name == "ProjectionSlotDuplicate");
        if (secondOffset == 1_000)
        {
            logger.Entries.ShouldHaveSingleItem().EventId.Name.ShouldBe("ProjectionSlotContractVersionDrift");
        }
        else
        {
            logger.Entries.ShouldBeEmpty();
        }
    }

    [Fact]
    public void Register_CompatibleVersionAfterConflictingComponent_PreservesAmbiguity()
    {
        string field = nameof(SlotProjection.Priority);
        ProjectionSlotDescriptor first = Descriptor(field, typeof(int), null, typeof(AnyPrioritySlot)) with
        {
            ContractVersion = ProjectionSlotContractVersion.Current + 1,
        };
        ProjectionSlotDescriptor conflict = Descriptor(field, typeof(int), null, typeof(SecondPrioritySlot));
        ProjectionSlotDescriptor exact = first with { ContractVersion = ProjectionSlotContractVersion.Current };
        ListLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotRegistry registry = new(logger, [new ProjectionSlotDescriptorSource([first, conflict, exact])]);

        registry.Resolve(typeof(SlotProjection), null, field).ShouldBeNull();
        registry.Descriptors.ShouldBeEmpty();
        logger.Entries.Count(static entry => entry.EventId.Name == "ProjectionSlotDuplicate").ShouldBe(1);
    }

    [Theory]
    [MemberData(nameof(InvalidProjectionTypes), DisableDiscoveryEnumeration = true)]
    public void RegistrationLogsHfc1039AndSkipsInvalidProjectionType(Type projectionType) {
        ListLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotDescriptor invalid = new(
            ProjectionType: projectionType,
            FieldName: "Priority",
            FieldType: typeof(int),
            Role: null,
            ComponentType: typeof(AnyPrioritySlot),
            ContractVersion: ProjectionSlotContractVersion.Current);

        ProjectionSlotRegistry registry = new(logger, [new ProjectionSlotDescriptorSource([invalid])]);

        registry.Descriptors.ShouldBeEmpty();
        var entry = logger.Entries.ShouldHaveSingleItem();
        entry.EventId.Id.ShouldBe(5826);
        entry.Message.ShouldContain("ReasonCategory=InvalidProjectionType.");
    }

    [Theory]
    [InlineData(typeof(IReadOnlyCollection<int>), nameof(IReadOnlyCollection<int>.Count), typeof(ProjectionSlotTestComponent<IReadOnlyCollection<int>>))]
    [InlineData(typeof(System.Text.Encoding), nameof(System.Text.Encoding.CodePage), typeof(ProjectionSlotTestComponent<System.Text.Encoding>))]
    public void NonConcreteProjectionTypeResolvesExplicitRegistration(Type projectionType, string fieldName, Type componentType)
    {
        ListLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotDescriptor descriptor = new(
            ProjectionType: projectionType,
            FieldName: fieldName,
            FieldType: typeof(int),
            Role: null,
            ComponentType: componentType,
            ContractVersion: ProjectionSlotContractVersion.Current);
        ProjectionSlotRegistry registry = new(logger, [new ProjectionSlotDescriptorSource([descriptor])]);

        registry.Resolve(projectionType, ProjectionRole.Timeline, fieldName).ShouldBe(descriptor);
        logger.Entries.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(typeof(IReadOnlyCollection<int>))]
    [InlineData(typeof(System.Text.Encoding))]
    public void UnregisteredNonConcreteProjectionTypeLogsBoundedDebugReason(Type projectionType)
    {
        ListLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotRegistry registry = new(logger, []);

        registry.Resolve(projectionType, null, "clientField\r\nexample").ShouldBeNull();

        var entry = logger.Entries.ShouldHaveSingleItem();
        entry.Level.ShouldBe(LogLevel.Debug);
        entry.EventId.Id.ShouldBe(6073);
        entry.Message.ShouldBe("No Level 3 projection slot selected. Generated field rendering applies. Reason=UnsupportedProjectionType.");
    }

    [Fact]
    public void UndefinedRegistrationRoleLogsHfc1039AndPreservesAnyRoleFallback()
    {
        ListLogger<ProjectionSlotRegistry> logger = new();
        const ProjectionRole undefinedRole = (ProjectionRole)(-123_456_789);
        ProjectionSlotDescriptor invalid = Descriptor(
            nameof(SlotProjection.Priority), typeof(int), undefinedRole, typeof(DetailPrioritySlot));
        ProjectionSlotDescriptor anyRole = Descriptor(
            nameof(SlotProjection.Priority), typeof(int), null, typeof(AnyPrioritySlot));
        ProjectionSlotRegistry registry = new(logger, [new ProjectionSlotDescriptorSource([invalid, anyRole])]);

        registry.Descriptors.ShouldHaveSingleItem().ShouldBe(anyRole);
        registry.Resolve(typeof(SlotProjection), undefinedRole, nameof(SlotProjection.Priority)).ShouldBe(anyRole);

        var entry = logger.Entries.ShouldHaveSingleItem();
        entry.Level.ShouldBe(LogLevel.Warning);
        entry.Message.ShouldContain("HFC1039");
        entry.Message.ShouldContain("ReasonCategory=InvalidRole.");
        entry.Message.ShouldNotContain("-123456789");
    }

    [Fact]
    public void Register_IncompatibleComponent_LogsHfc1039_WithSupportSafeShape()
    {
        CapturingLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotRegistry registry = new(
            logger,
            [new ProjectionSlotDescriptorSource([Descriptor("Priority", typeof(int), null, typeof(WrongContextSlot))])]);

        CapturedLogEntry entry = logger.Entries.ShouldHaveSingleItem();
        entry.Level.ShouldBe(LogLevel.Warning);
        entry.EventId.Id.ShouldBe(5826);
        entry.EventId.Name.ShouldBe("ProjectionSlotInvalidComponent");

        string projectionDigest = entry.State["ProjectionTypeDigest"].ShouldBeOfType<string>();
        projectionDigest.ShouldStartWith("sha256:");
        entry.State["ExpectedProjectionTypeDigest"].ShouldBe(projectionDigest);

        entry.Message.ShouldContain("HFC1039");
        entry.Message.ShouldContain($"ExpectedProjectionTypeDigest={projectionDigest}");
        entry.Message.AsSpan().Count(projectionDigest.AsSpan()).ShouldBe(1);
        entry.Message.ShouldContain("ComponentTypeDigest=sha256:");
        entry.Message.ShouldContain("ReasonCategory=sha256:");
        entry.Message.ShouldContain("https://hexalith.github.io/FrontComposer/diagnostics/HFC1039");
        entry.Message.ShouldNotContain(typeof(SlotProjection).FullName!);
        entry.Message.ShouldNotContain(typeof(WrongContextSlot).FullName!);

        registry.Resolve(typeof(SlotProjection), null, "Priority").ShouldBeNull();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Register_DuplicateExactSlot_LogsHfc1040_WithBothComponentTypes(bool includeThirdComponent)
    {
        string field = nameof(SlotProjection.Priority);
        ProjectionSlotDescriptor first = Descriptor(field, typeof(int), null, typeof(AnyPrioritySlot));
        ProjectionSlotDescriptor second = Descriptor(field, typeof(int), null, typeof(SecondPrioritySlot));
        ProjectionSlotDescriptor third = Descriptor(field, typeof(int), null, typeof(DetailPrioritySlot));
        ProjectionSlotDescriptor compatible = first with { ContractVersion = ProjectionSlotContractVersion.Current + 1 };
        ProjectionSlotDescriptor[][] registrations = includeThirdComponent
            ? [[first, second, third], [third, second, compatible, first], [second, first, third, compatible]]
            : [[first, second], [second, compatible, first]];

        string[]? expected = null;
        foreach (ProjectionSlotDescriptor[] order in registrations)
        {
            ListLogger<ProjectionSlotRegistry> logger = new();
            ProjectionSlotRegistry registry = new(logger, order.Select(static descriptor => new ProjectionSlotDescriptorSource([descriptor])));

            registry.Resolve(typeof(SlotProjection), null, field).ShouldBeNull();
            registry.Descriptors.ShouldBeEmpty();
            var warnings = logger.Entries.Where(static entry => entry.Level == LogLevel.Warning).ToArray();
            warnings.Length.ShouldBe(includeThirdComponent ? 2 : 1);
            warnings.ShouldAllBe(static entry => entry.EventId.Id == 5827 && entry.EventId.Name == "ProjectionSlotDuplicate"
                && entry.Message.Contains("HFC1040")
                && entry.Message.Contains("ExistingComponentDigest=sha256:")
                && entry.Message.Contains("NewComponentDigest=sha256:")
                && !entry.Message.Contains(typeof(AnyPrioritySlot).FullName!, StringComparison.Ordinal)
                && !entry.Message.Contains(typeof(SecondPrioritySlot).FullName!, StringComparison.Ordinal)
                && !entry.Message.Contains(typeof(DetailPrioritySlot).FullName!, StringComparison.Ordinal));

            string[] messages = [.. warnings.Select(static entry => entry.Message)];
            messages.Distinct(StringComparer.Ordinal).Count().ShouldBe(warnings.Length);
            expected ??= messages;
            messages.ShouldBe(expected);
        }
    }

    // GB-P12 — abstract / interface component rejection.

    [Fact]
    public void Register_AbstractComponent_FallsBackToDefault() {
        ProjectionSlotRegistry registry = NewRegistry(
            Descriptor("Priority", typeof(int), null, typeof(AbstractPrioritySlot)));
        registry.Resolve(typeof(SlotProjection), null, "Priority").ShouldBeNull();
    }

    [Fact]
    public void Register_InterfaceComponent_FallsBackToDefault() {
        ProjectionSlotRegistry registry = NewRegistry(
            Descriptor("Priority", typeof(int), null, typeof(IComponent)));
        registry.Resolve(typeof(SlotProjection), null, "Priority").ShouldBeNull();
    }

    // GB-P13 — public-setter requirement on Context property.

    [Fact]
    public void Register_GetOnlyContextProperty_FallsBackToDefault() {
        ProjectionSlotRegistry registry = NewRegistry(
            Descriptor("Priority", typeof(int), null, typeof(GetOnlyContextSlot)));
        registry.Resolve(typeof(SlotProjection), null, "Priority").ShouldBeNull();
    }

    [Fact]
    public void DescriptorSource_DefensiveCopiesInputList() {
        ProjectionSlotDescriptor original = Descriptor("Priority", typeof(int), null, typeof(AnyPrioritySlot));
        ProjectionSlotDescriptor replacement = Descriptor("Name", typeof(string), null, typeof(NameSlot));
        List<ProjectionSlotDescriptor> descriptors = [original];

        ProjectionSlotDescriptorSource source = new(descriptors);
        descriptors[0] = replacement;

        source.Descriptors.ShouldHaveSingleItem().ShouldBe(original);
        ProjectionSlotRegistry registry = new(NullLogger<ProjectionSlotRegistry>.Instance, [source]);
        registry.Resolve(typeof(SlotProjection), null, "Priority").ShouldNotBeNull();
        registry.Resolve(typeof(SlotProjection), null, "Name").ShouldBeNull();
    }

    // DW-1254 — actionable diagnostics for non-public, shadowed non-public, and static Context properties.

    [Fact]
    public void InternalContextPropertyIsRejectedWithNonPublicReason()
    {
        const string expectedReason = "Context property is non-public; Blazor [Parameter] properties must be public.";
        AssertInvalidComponentReason(typeof(InternalContextSlot), expectedReason);
    }

    [Theory]
    [InlineData(typeof(PrivateContextSlot))]
    [InlineData(typeof(DerivedFromPrivateContextBaseSlot))]
    public void PrivateContextPropertyIsRejectedWithNonPublicReason(Type componentType)
    {
        const string expectedReason = "Context property is non-public; Blazor [Parameter] properties must be public.";
        AssertInvalidComponentReason(componentType, expectedReason);
    }

    [Theory]
    [InlineData(typeof(ProtectedContextSlot))]
    [InlineData(typeof(DerivedFromProtectedContextBaseSlot))]
    public void ProtectedContextPropertyIsRejectedWithNonPublicReason(Type componentType)
    {
        const string expectedReason = "Context property is non-public; Blazor [Parameter] properties must be public.";
        AssertInvalidComponentReason(componentType, expectedReason);
    }

    [Theory]
    [InlineData(
        typeof(ShadowedDifferentTypeProtectedContextSlot),
        "Component declares multiple non-public Context properties; Blazor [Parameter] properties must be public.")]
    [InlineData(
        typeof(ShadowedSameTypeProtectedContextSlot),
        "Context property is non-public; Blazor [Parameter] properties must be public.")]
    public void ShadowedNonPublicContextPropertyIsRejectedFailSoft(Type componentType, string expectedReason)
        => AssertInvalidComponentReason(componentType, expectedReason);

    [Theory]
    [InlineData(typeof(PublicStaticContextSlot))]
    [InlineData(typeof(DerivedFromPrivateStaticContextBaseSlot))]
    public void StaticContextPropertyIsRejectedWithStaticReason(Type componentType)
    {
        const string expectedReason = "Context property is static; Blazor [Parameter] properties must be public instance properties.";
        AssertInvalidComponentReason(componentType, expectedReason);
    }

    [Fact]
    public void MissingContextPropertyStillEmitsMissingPublicContextReason()
    {
        const string expectedReason = "Missing public Context property.";
        AssertInvalidComponentReason(typeof(MissingContextSlot), expectedReason);
    }

    [Theory]
    [InlineData(typeof(AnyPrioritySlot))]
    [InlineData(typeof(PublicContextOverPrivateBaseSlot))]
    public void PublicContextParameterRegistersAndResolvesNormally(Type componentType)
    {
        CapturingLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotDescriptor descriptor = Descriptor(
            nameof(SlotProjection.Priority),
            typeof(int),
            null,
            componentType);

        ProjectionSlotRegistry.IsCompatibleComponent(descriptor, out string? reason).ShouldBeTrue();
        reason.ShouldBeNull();

        ProjectionSlotRegistry registry = new(logger, [new ProjectionSlotDescriptorSource([descriptor])]);

        registry.Descriptors.ShouldHaveSingleItem().ShouldBe(descriptor);
        registry.Resolve(typeof(SlotProjection), null, nameof(SlotProjection.Priority)).ShouldBe(descriptor);
        logger.Entries.ShouldBeEmpty();
    }

    private static void AssertInvalidComponentReason(Type componentType, string expectedReason)
    {
        const string missingContextReason = "Missing public Context property.";
        CapturingLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotDescriptor descriptor = Descriptor(
            nameof(SlotProjection.Priority),
            typeof(int),
            null,
            componentType);

        bool compatible = Should.NotThrow(() => ProjectionSlotRegistry.IsCompatibleComponent(descriptor, out string? actualReason)
            ? (true, (string?)null)
            : (false, actualReason)) switch
        {
            var (result, actualReason) => AssertReasonMatches(result, actualReason, expectedReason),
        };
        compatible.ShouldBeFalse();

        ProjectionSlotRegistry registry = Should.NotThrow(
            () => new ProjectionSlotRegistry(logger, [new ProjectionSlotDescriptorSource([descriptor])]));

        registry.Descriptors.ShouldBeEmpty();
        registry.Resolve(typeof(SlotProjection), null, nameof(SlotProjection.Priority)).ShouldBeNull();

        CapturedLogEntry entry = logger.Entries
            .Where(static candidate => candidate.Level == LogLevel.Warning)
            .ShouldHaveSingleItem();
        entry.EventId.Id.ShouldBe(5826);
        entry.EventId.Name.ShouldBe("ProjectionSlotInvalidComponent");
        entry.Message.ShouldContain("HFC1039");

        string expectedDigest = ComputeReasonDigest(expectedReason);
        entry.State["ReasonCategory"].ShouldBe(expectedDigest);
        if (!string.Equals(expectedReason, missingContextReason, StringComparison.Ordinal))
        {
            entry.State["ReasonCategory"].ShouldNotBe(ComputeReasonDigest(missingContextReason));
        }
    }

    private static bool AssertReasonMatches(bool compatible, string? actualReason, string expectedReason)
    {
        actualReason.ShouldBe(expectedReason);
        return compatible;
    }

    private static string ComputeReasonDigest(string reason)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(reason.Trim()));
        return "sha256:" + Convert.ToHexString(hash.AsSpan(0, 8)).ToLowerInvariant();
    }

    private static ProjectionSlotRegistry NewRegistry(params ProjectionSlotDescriptor[] descriptors)
        => new(
            NullLogger<ProjectionSlotRegistry>.Instance,
            descriptors.Length == 0 ? [] : [new ProjectionSlotDescriptorSource(descriptors)]);

    private static ProjectionSlotDescriptor Descriptor(
        string fieldName,
        Type fieldType,
        ProjectionRole? role,
        Type componentType)
        => new(
            ProjectionType: typeof(SlotProjection),
            FieldName: fieldName,
            FieldType: fieldType,
            Role: role,
            ComponentType: componentType,
            ContractVersion: ProjectionSlotContractVersion.Current);

    public sealed record SlotProjection(int Priority, string Name);

    public sealed class AnyPrioritySlot : ComponentBase {
        [Parameter]
        public FieldSlotContext<SlotProjection, int> Context { get; set; } = default!;
    }

    public sealed class DetailPrioritySlot : ComponentBase {
        [Parameter]
        public FieldSlotContext<SlotProjection, int> Context { get; set; } = default!;
    }

    public sealed class SecondPrioritySlot : ComponentBase {
        [Parameter]
        public FieldSlotContext<SlotProjection, int> Context { get; set; } = default!;
    }

    public sealed class NameSlot : ComponentBase {
        [Parameter]
        public FieldSlotContext<SlotProjection, string> Context { get; set; } = default!;
    }

    public sealed class WrongContextSlot : ComponentBase {
        [Parameter]
        public FieldSlotContext<SlotProjection, string> Context { get; set; } = default!;
    }

    public sealed class OpenGenericSlot<T> : ComponentBase {
        [Parameter]
        public FieldSlotContext<SlotProjection, T> Context { get; set; } = default!;
    }

    public abstract class AbstractPrioritySlot : ComponentBase {
        [Parameter]
        public FieldSlotContext<SlotProjection, int> Context { get; set; } = default!;
    }

#pragma warning disable BL0001 // BL0001 enforces public setter on [Parameter]; suppressed in test fixture so we can verify the registry's GB-P13 runtime check.
    public sealed class GetOnlyContextSlot : ComponentBase {
        [Parameter]
        public FieldSlotContext<SlotProjection, int> Context { get; } = default!;
    }
#pragma warning restore BL0001

    public sealed class InternalContextSlot : ComponentBase
    {
        internal FieldSlotContext<SlotProjection, int> Context { get; set; } = default!;
    }

    public sealed class PrivateContextSlot : ComponentBase
    {
        private FieldSlotContext<SlotProjection, int> Context { get; set; } = default!;
    }

    public abstract class PrivateContextBaseSlot : ComponentBase
    {
        private FieldSlotContext<SlotProjection, int> Context { get; set; } = default!;
    }

    public sealed class DerivedFromPrivateContextBaseSlot : PrivateContextBaseSlot;

    public class ProtectedContextSlot : ComponentBase
    {
        protected FieldSlotContext<SlotProjection, int> Context { get; set; } = default!;
    }

    public sealed class DerivedFromProtectedContextBaseSlot : ProtectedContextSlot;

    public abstract class ProtectedStringContextBaseSlot : ComponentBase
    {
        protected FieldSlotContext<SlotProjection, string> Context { get; set; } = default!;
    }

    public class ShadowedDifferentTypeProtectedContextSlot : ProtectedStringContextBaseSlot
    {
        protected new FieldSlotContext<SlotProjection, int> Context { get; set; } = default!;
    }

    public class ShadowedSameTypeProtectedContextSlot : ProtectedContextSlot
    {
        protected new FieldSlotContext<SlotProjection, int> Context { get; set; } = default!;
    }

    public sealed class PublicStaticContextSlot : ComponentBase
    {
        public static FieldSlotContext<SlotProjection, int> Context { get; set; } = default!;
    }

    public abstract class PrivateStaticContextBaseSlot : ComponentBase
    {
        private static FieldSlotContext<SlotProjection, int> Context { get; set; } = default!;
    }

    public sealed class DerivedFromPrivateStaticContextBaseSlot : PrivateStaticContextBaseSlot;

    public sealed class MissingContextSlot : ComponentBase;

    public abstract class PrivateNonParameterContextBaseSlot : ComponentBase
    {
        private string Context { get; set; } = string.Empty;
    }

    public sealed class PublicContextOverPrivateBaseSlot : PrivateNonParameterContextBaseSlot
    {
        [Parameter]
        public FieldSlotContext<SlotProjection, int> Context { get; set; } = default!;
    }

    private sealed class ListLogger<T> : ILogger<T> {
        public List<(LogLevel Level, EventId EventId, string Message)> Entries { get; } = [];

        public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

        public bool DebugEnabled { get; set; } = true;

        public bool ThrowOnWarningProbe { get; set; }

        public int? ThrowOnFirstEventId { get; set; }

        public bool IsEnabled(LogLevel logLevel)
        {
            if (logLevel == LogLevel.Warning && ThrowOnWarningProbe)
            {
                throw new InvalidOperationException("Warning probe failed.");
            }

            return logLevel != LogLevel.Debug || DebugEnabled;
        }

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (ThrowOnFirstEventId == eventId.Id)
            {
                ThrowOnFirstEventId = null;
                throw new InvalidOperationException("Event logging failed.");
            }

            Entries.Add((logLevel, eventId, formatter(state, exception)));
        }

        private sealed class NullScope : IDisposable {
            public static readonly NullScope Instance = new();

            public void Dispose() {
            }
        }
    }
}
