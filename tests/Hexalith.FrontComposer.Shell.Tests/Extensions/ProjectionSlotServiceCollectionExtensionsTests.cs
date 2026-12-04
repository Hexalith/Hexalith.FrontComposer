using Hexalith.FrontComposer.Contracts.Attributes;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Extensions;
using Hexalith.FrontComposer.Shell.Services.ProjectionSlots;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Extensions;

/// <summary>
/// Story 6-3 GB-P17 — public <see cref="ProjectionSlotServiceCollectionExtensions"/> behavior:
/// AC1 refactor-safe registration, descriptor-source DI shape, registry self-registration
/// (GB-P15), idempotent re-registration via record equality, and typed-component overload
/// constraints (GB-P10).
/// </summary>
public sealed class ProjectionSlotServiceCollectionExtensionsTests {
    [Fact]
    public void AddSlotOverride_RegistersOneDescriptorSource_AndSelfRegistersRegistry() {
        ServiceCollection services = NewServices();

        _ = services.AddSlotOverride<SlotProjection, int, AnyPrioritySlot>(p => p.Priority);

        services.ShouldContain(d => d.ServiceType == typeof(IProjectionSlotRegistry));
        services.Count(d => d.ServiceType == typeof(ProjectionSlotDescriptorSource)).ShouldBe(1);
    }

    [Fact]
    public void AddSlotOverrideAggregatesBothOverloadsInRegistrationOrder()
    {
        ServiceCollection services = NewServices();

        _ = services.AddSlotOverride<SlotProjection, int, AnyPrioritySlot>(p => p.Priority);
        ProjectionSlotDescriptorSource keyed = new([]);
        _ = services.AddKeyedSingleton("independent", keyed);
        _ = services.AddSlotOverride<SlotProjection, int>(p => p.Priority, typeof(SecondPrioritySlot), ProjectionRole.DetailRecord);

        using ServiceProvider provider = services.BuildServiceProvider();
        ProjectionSlotDescriptorSource source = provider.GetServices<ProjectionSlotDescriptorSource>().ShouldHaveSingleItem();
        source.Descriptors.Select(descriptor => descriptor.ComponentType).ShouldBe([typeof(AnyPrioritySlot), typeof(SecondPrioritySlot)]);
        provider.GetRequiredKeyedService<ProjectionSlotDescriptorSource>("independent").ShouldBeSameAs(keyed);

        IProjectionSlotRegistry registry = provider.GetRequiredService<IProjectionSlotRegistry>();
        registry.Resolve(typeof(SlotProjection), null, nameof(SlotProjection.Priority))?.ComponentType.ShouldBe(typeof(AnyPrioritySlot));
        registry.Resolve(typeof(SlotProjection), ProjectionRole.DetailRecord, nameof(SlotProjection.Priority))?.ComponentType.ShouldBe(typeof(SecondPrioritySlot));
    }

    [Fact]
    public void AddSlotOverridePreservesSeparateSourceOrderAndConflicts()
    {
        ServiceCollection services = NewServices();
        _ = services.AddSlotOverride<SlotProjection, int, AnyPrioritySlot>(p => p.Priority);
        ProjectionSlotDescriptorSource explicitSource = new([
            new ProjectionSlotDescriptor(typeof(SlotProjection), nameof(SlotProjection.Priority), typeof(int), null,
                typeof(SecondPrioritySlot), ProjectionSlotContractVersion.Current),
        ]);
        _ = services.AddSingleton(_ => explicitSource);
        _ = services.AddSlotOverride<SlotProjection, int, SecondPrioritySlot>(p => p.Priority, ProjectionRole.DetailRecord);
        _ = services.AddSlotOverride<SlotProjection, int, AnyPrioritySlot>(p => p.Priority, ProjectionRole.Timeline);

        using ServiceProvider provider = services.BuildServiceProvider();
        ProjectionSlotDescriptorSource[] sources = provider.GetServices<ProjectionSlotDescriptorSource>().ToArray();
        sources.Length.ShouldBe(3);
        sources[0].Descriptors.ShouldHaveSingleItem().ComponentType.ShouldBe(typeof(AnyPrioritySlot));
        sources[1].ShouldBeSameAs(explicitSource);
        sources[2].Descriptors.Select(descriptor => descriptor.Role).ShouldBe(new ProjectionRole?[] { ProjectionRole.DetailRecord, ProjectionRole.Timeline });
        provider.GetRequiredService<ProjectionSlotDescriptorSource>().ShouldBeSameAs(sources[2]);

        IProjectionSlotRegistry registry = provider.GetRequiredService<IProjectionSlotRegistry>();
        registry.Resolve(typeof(SlotProjection), null, nameof(SlotProjection.Priority)).ShouldBeNull();
        registry.Resolve(typeof(SlotProjection), ProjectionRole.DetailRecord, nameof(SlotProjection.Priority))?.ComponentType.ShouldBe(typeof(SecondPrioritySlot));
    }

    [Fact]
    public void AddSlotOverrideKeepsAnAmbiguousExactRoleFromFallingBack()
    {
        ServiceCollection services = NewServices();
        _ = services.AddSlotOverride<SlotProjection, int, AnyPrioritySlot>(p => p.Priority);
        _ = services.AddSlotOverride<SlotProjection, int, AnyPrioritySlot>(p => p.Priority, ProjectionRole.DetailRecord);
        _ = services.AddSlotOverride<SlotProjection, int, SecondPrioritySlot>(p => p.Priority, ProjectionRole.DetailRecord);

        using ServiceProvider provider = services.BuildServiceProvider();
        provider.GetServices<ProjectionSlotDescriptorSource>().ShouldHaveSingleItem().Descriptors.Count.ShouldBe(3);

        IProjectionSlotRegistry registry = provider.GetRequiredService<IProjectionSlotRegistry>();
        registry.Resolve(typeof(SlotProjection), ProjectionRole.DetailRecord, nameof(SlotProjection.Priority)).ShouldBeNull();
        registry.Resolve(typeof(SlotProjection), ProjectionRole.ActionQueue, nameof(SlotProjection.Priority))?.ComponentType.ShouldBe(typeof(AnyPrioritySlot));
    }

    [Fact]
    public void AddSlotOverrideKeepsAnExplicitlyReusedSourceSeparate()
    {
        ServiceCollection originalServices = NewServices();
        _ = originalServices.AddSlotOverride<SlotProjection, int, AnyPrioritySlot>(p => p.Priority);
        using ServiceProvider original = originalServices.BuildServiceProvider();
        ProjectionSlotDescriptorSource reusedSource = original.GetRequiredService<ProjectionSlotDescriptorSource>();

        ServiceCollection services = NewServices();
        _ = services.AddSingleton(reusedSource);
        _ = services.AddSlotOverride<SlotProjection, int, SecondPrioritySlot>(p => p.Priority, ProjectionRole.DetailRecord);

        using ServiceProvider provider = services.BuildServiceProvider();
        ProjectionSlotDescriptorSource[] sources = provider.GetServices<ProjectionSlotDescriptorSource>().ToArray();
        sources.Length.ShouldBe(2);
        sources[0].ShouldBeSameAs(reusedSource);
        sources[1].Descriptors.ShouldHaveSingleItem().Role.ShouldBe(ProjectionRole.DetailRecord);
    }

    [Fact]
    public void AddSlotOverrideKeepsAnEarlierProviderSnapshot()
    {
        ServiceCollection services = NewServices();
        _ = services.AddSlotOverride<SlotProjection, int, AnyPrioritySlot>(p => p.Priority);
        using ServiceProvider earlier = services.BuildServiceProvider();

        _ = services.AddSlotOverride<SlotProjection, int, SecondPrioritySlot>(p => p.Priority, ProjectionRole.DetailRecord);
        using ServiceProvider later = services.BuildServiceProvider();

        earlier.GetRequiredService<ProjectionSlotDescriptorSource>().Descriptors.ShouldHaveSingleItem().Role.ShouldBeNull();
        later.GetRequiredService<ProjectionSlotDescriptorSource>().Descriptors.Count.ShouldBe(2);

        IProjectionSlotRegistry earlierRegistry = earlier.GetRequiredService<IProjectionSlotRegistry>();
        IProjectionSlotRegistry laterRegistry = later.GetRequiredService<IProjectionSlotRegistry>();
        earlierRegistry.Resolve(typeof(SlotProjection), ProjectionRole.DetailRecord, nameof(SlotProjection.Priority))?.ComponentType.ShouldBe(typeof(AnyPrioritySlot));
        laterRegistry.Resolve(typeof(SlotProjection), ProjectionRole.DetailRecord, nameof(SlotProjection.Priority))?.ComponentType.ShouldBe(typeof(SecondPrioritySlot));
    }

    [Fact]
    public void AddSlotOverride_RegistersDescriptorWithExpectedShape() {
        ServiceCollection services = NewServices();
        _ = services.AddSlotOverride<SlotProjection, int, AnyPrioritySlot>(
            p => p.Priority,
            ProjectionRole.DetailRecord);

        ServiceProvider provider = services.BuildServiceProvider();
        ProjectionSlotDescriptorSource source = provider.GetRequiredService<ProjectionSlotDescriptorSource>();
        ProjectionSlotDescriptor descriptor = source.Descriptors.ShouldHaveSingleItem();

        descriptor.ProjectionType.ShouldBe(typeof(SlotProjection));
        descriptor.FieldName.ShouldBe("Priority");
        descriptor.FieldType.ShouldBe(typeof(int));
        descriptor.Role.ShouldBe(ProjectionRole.DetailRecord);
        descriptor.ComponentType.ShouldBe(typeof(AnyPrioritySlot));
        descriptor.ContractVersion.ShouldBe(ProjectionSlotContractVersion.Current);
    }

    [Fact]
    public void AddSlotOverride_ResolvesViaRegistry() {
        ServiceCollection services = NewServices();
        _ = services.AddSlotOverride<SlotProjection, int, AnyPrioritySlot>(p => p.Priority);

        ServiceProvider provider = services.BuildServiceProvider();
        IProjectionSlotRegistry registry = provider.GetRequiredService<IProjectionSlotRegistry>();
        ProjectionSlotDescriptor? resolved = registry.Resolve(typeof(SlotProjection), null, "Priority");
        resolved.ShouldNotBeNull();
        resolved!.ComponentType.ShouldBe(typeof(AnyPrioritySlot));
    }

    [Fact]
    public void AddSlotOverride_InvalidSelector_ThrowsAtCallSite() {
        ServiceCollection services = NewServices();
        Should.Throw<ProjectionSlotSelectorException>(() =>
            services.AddSlotOverride<SlotProjection, int, AnyPrioritySlot>(p => p.Priority + 1));
    }

    [Fact]
    public void AddSlotOverrideRejectsUndefinedRoleBeforeRegisteringServices()
    {
        ServiceCollection services = [];
        const ProjectionRole role = (ProjectionRole)(-1);

        Should.Throw<ArgumentOutOfRangeException>(() =>
            services.AddSlotOverride<SlotProjection, int, AnyPrioritySlot>(p => p.Priority, role))
            .ParamName.ShouldBe(nameof(role));
        Should.Throw<ArgumentOutOfRangeException>(() =>
            services.AddSlotOverride<SlotProjection, int>(p => p.Priority, typeof(AnyPrioritySlot), role))
            .ParamName.ShouldBe(nameof(role));

        services.ShouldBeEmpty();
    }

    [Fact]
    public void AddSlotOverride_DuplicateIdenticalCall_DedupsViaRecordEquality_NoHfc1040() {
        ServiceCollection services = NewServices();
        _ = services.AddSlotOverride<SlotProjection, int, AnyPrioritySlot>(p => p.Priority);
        _ = services.AddSlotOverride<SlotProjection, int, AnyPrioritySlot>(p => p.Priority);

        ServiceProvider provider = services.BuildServiceProvider();
        IProjectionSlotRegistry registry = provider.GetRequiredService<IProjectionSlotRegistry>();
        registry.Resolve(typeof(SlotProjection), null, "Priority").ShouldNotBeNull();
    }

    [Fact]
    public void AddSlotOverride_DuplicateDifferentComponent_FailsClosed() {
        ServiceCollection services = NewServices();
        _ = services.AddSlotOverride<SlotProjection, int, AnyPrioritySlot>(p => p.Priority);
        _ = services.AddSlotOverride<SlotProjection, int, SecondPrioritySlot>(p => p.Priority);

        ServiceProvider provider = services.BuildServiceProvider();
        IProjectionSlotRegistry registry = provider.GetRequiredService<IProjectionSlotRegistry>();
        registry.Resolve(typeof(SlotProjection), null, "Priority").ShouldBeNull();
    }

    [Fact]
    public void AddSlotOverride_TypedOverload_PassesComponentTypeToDescriptor() {
        ServiceCollection services = NewServices();
        _ = services.AddSlotOverride<SlotProjection, int, AnyPrioritySlot>(p => p.Priority);

        ServiceProvider provider = services.BuildServiceProvider();
        ProjectionSlotDescriptorSource source = provider.GetRequiredService<ProjectionSlotDescriptorSource>();
        source.Descriptors.Single().ComponentType.ShouldBe(typeof(AnyPrioritySlot));
    }

    [Fact]
    public void AddSlotOverride_NonTypedOverload_AcceptsRuntimeComponentType() {
        ServiceCollection services = NewServices();
        _ = services.AddSlotOverride<SlotProjection, int>(p => p.Priority, typeof(AnyPrioritySlot));

        ServiceProvider provider = services.BuildServiceProvider();
        ProjectionSlotDescriptorSource source = provider.GetRequiredService<ProjectionSlotDescriptorSource>();
        source.Descriptors.Single().ComponentType.ShouldBe(typeof(AnyPrioritySlot));
    }

    private static ServiceCollection NewServices() {
        ServiceCollection services = [];
        _ = services.AddSingleton<Microsoft.Extensions.Logging.ILoggerFactory>(NullLoggerFactory.Instance);
        _ = services.AddSingleton(typeof(Microsoft.Extensions.Logging.ILogger<>), typeof(NullLogger<>));
        return services;
    }

    public sealed record SlotProjection(int Priority);

    public sealed class AnyPrioritySlot : ComponentBase {
        [Parameter]
        public FieldSlotContext<SlotProjection, int> Context { get; set; } = default!;
    }

    public sealed class SecondPrioritySlot : ComponentBase {
        [Parameter]
        public FieldSlotContext<SlotProjection, int> Context { get; set; } = default!;
    }
}
