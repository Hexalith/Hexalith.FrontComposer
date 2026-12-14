using System.Linq.Expressions;
using System.Reflection;

using Hexalith.FrontComposer.Contracts.Attributes;
using Hexalith.FrontComposer.Contracts.Diagnostics;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Extensions;
using Hexalith.FrontComposer.Shell.Services.ProjectionSlots;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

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

    /// <summary>Concurrent first resolutions must see the final conflict and all valid slots on one singleton.</summary>
    [Fact]
    public async Task Resolve_ConcurrentFirstRequests_PublishesOnlyCompleteSlotRegistry()
    {
        const string field = nameof(SlotProjection.Priority);
        CancellationToken cancellation = TestContext.Current.CancellationToken;
        TimeSpan timeout = TimeSpan.FromSeconds(15);
        TaskCompletionSource registering = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Thread?[] contenders = new Thread?[3];
        bool observedContention = false;
        int enumerations = 0;

        bool AllReadersWaiting()
        {
            cancellation.ThrowIfCancellationRequested();
            for (int i = 0; i < contenders.Length; i++)
            {
                Thread? reader = Volatile.Read(ref contenders[i]);
                if (reader is null || (reader.ThreadState & ThreadState.WaitSleepJoin) == 0)
                {
                    return false;
                }
            }

            return true;
        }

        // Pause inside the constructor after the initial exact slot is registered but before
        // its conflicting descriptor and the final Timeline slot have been processed.
        IEnumerable<ProjectionSlotDescriptor> ConflictingDescriptors()
        {
            Interlocked.Increment(ref enumerations);
            registering.TrySetResult();
            // The dedicated readers publish their threads only around GetRequiredService.
            // Wait for actual blocking inside DI, not merely a signal before the call.
            observedContention = SpinWait.SpinUntil(AllReadersWaiting, timeout);

            yield return new ProjectionSlotDescriptor(typeof(SlotProjection), field, typeof(int),
                ProjectionRole.DetailRecord, typeof(SecondPrioritySlot), ProjectionSlotContractVersion.Current);
        }

        ServiceCollection services = NewServices();
        _ = services.AddSlotOverride<SlotProjection, int, AnyPrioritySlot>(p => p.Priority);
        _ = services.AddSlotOverride<SlotProjection, int, AnyPrioritySlot>(p => p.Priority, ProjectionRole.DetailRecord);
        var delayed = Substitute.For<IReadOnlyList<ProjectionSlotDescriptor>>();
        delayed.GetEnumerator().Returns(_ => ConflictingDescriptors().GetEnumerator());
        _ = services.AddSingleton(ProjectionSlotDescriptorSource.FromRawDescriptors(delayed));
        _ = services.AddSlotOverride<SlotProjection, int, SecondPrioritySlot>(p => p.Priority, ProjectionRole.Timeline);
        using ServiceProvider provider = services.BuildServiceProvider();

        IProjectionSlotRegistry ResolveAndCheck(int index)
        {
            if (index >= 0)
            {
                Volatile.Write(ref contenders[index], Thread.CurrentThread);
            }

            IProjectionSlotRegistry registry = provider.GetRequiredService<IProjectionSlotRegistry>();
            if (index >= 0)
            {
                Volatile.Write(ref contenders[index], null);
            }

            registry.Resolve(typeof(SlotProjection), ProjectionRole.DetailRecord, field).ShouldBeNull();
            registry.Resolve(typeof(SlotProjection), ProjectionRole.Timeline, field)
                .ShouldNotBeNull().ComponentType.ShouldBe(typeof(SecondPrioritySlot));
            registry.Resolve(typeof(SlotProjection), ProjectionRole.ActionQueue, field)
                .ShouldNotBeNull().ComponentType.ShouldBe(typeof(AnyPrioritySlot));
            registry.Descriptors.Count.ShouldBe(2);
            registry.Descriptors.ShouldContain(new ProjectionSlotDescriptor(typeof(SlotProjection), field, typeof(int),
                null, typeof(AnyPrioritySlot), ProjectionSlotContractVersion.Current));
            registry.Descriptors.ShouldContain(new ProjectionSlotDescriptor(typeof(SlotProjection), field, typeof(int),
                ProjectionRole.Timeline, typeof(SecondPrioritySlot), ProjectionSlotContractVersion.Current));
            return registry;
        }

        Task<IProjectionSlotRegistry> first = Task.Run(() => ResolveAndCheck(-1), cancellation);
        await registering.Task.WaitAsync(timeout, cancellation).ConfigureAwait(true);
        Task<IProjectionSlotRegistry>[] readers = Enumerable.Range(0, contenders.Length)
            .Select(index => Task.Factory.StartNew(() => ResolveAndCheck(index),
                cancellation, TaskCreationOptions.LongRunning, TaskScheduler.Default))
            .ToArray();
        IProjectionSlotRegistry[] results = await Task.WhenAll(readers.Prepend(first)).ConfigureAwait(true);

        observedContention.ShouldBeTrue();
        enumerations.ShouldBe(1);
        results.ShouldAllBe(registry => ReferenceEquals(registry, results[0]));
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

    [Fact]
    public void AddSlotOverrideRejectsWriteOnlyAndNonPublicPropertiesBeforeRegisteringServices()
    {
        ServiceCollection services = [];
        PropertyInfo writeOnlyProperty = new WriteOnlyDelegatingPropertyInfo(
            typeof(RestrictedSlotProjection).GetProperty(
                nameof(RestrictedSlotProjection.WriteOnly),
                BindingFlags.Instance | BindingFlags.Public)!);
        ParameterExpression parameter = Expression.Parameter(typeof(RestrictedSlotProjection), "projection");
        Expression<Func<RestrictedSlotProjection, string>> writeOnlySelector = Expression.Lambda<Func<RestrictedSlotProjection, string>>(
            Expression.Property(parameter, writeOnlyProperty),
            parameter);

        AssertHfc1038Rejection(Should.Throw<ProjectionSlotSelectorException>(() =>
            services.AddSlotOverride<RestrictedSlotProjection, string, RestrictedStringSlot>(writeOnlySelector)));
        AssertHfc1038Rejection(Should.Throw<ProjectionSlotSelectorException>(() =>
            services.AddSlotOverride(writeOnlySelector, typeof(RestrictedStringSlot))));

        AssertHfc1038Rejection(Should.Throw<ProjectionSlotSelectorException>(() =>
            services.AddSlotOverride<RestrictedSlotProjection, string, RestrictedStringSlot>(
                RestrictedSlotProjection.CreatePrivateGetterSelector())));
        AssertHfc1038Rejection(Should.Throw<ProjectionSlotSelectorException>(() =>
            services.AddSlotOverride(
                RestrictedSlotProjection.CreatePrivateGetterSelector(),
                typeof(RestrictedStringSlot))));

        AssertHfc1038Rejection(Should.Throw<ProjectionSlotSelectorException>(() =>
            services.AddSlotOverride<RestrictedSlotProjection, string, RestrictedStringSlot>(
                projection => projection.InternalGetter)));
        AssertHfc1038Rejection(Should.Throw<ProjectionSlotSelectorException>(() =>
            services.AddSlotOverride<RestrictedSlotProjection, string>(
                projection => projection.InternalGetter,
                typeof(RestrictedStringSlot))));

        AssertHfc1038Rejection(Should.Throw<ProjectionSlotSelectorException>(() =>
            services.AddSlotOverride<RestrictedSlotProjection, int, RestrictedIntSlot>(
                projection => projection.InternalPriority)));
        AssertHfc1038Rejection(Should.Throw<ProjectionSlotSelectorException>(() =>
            services.AddSlotOverride<RestrictedSlotProjection, int>(
                projection => projection.InternalPriority,
                typeof(RestrictedIntSlot))));

        services.ShouldBeEmpty();
    }

    [Fact]
    public void AddSlotOverrideAcceptsInheritedGetOnlyAndInitOnlyPublicProperties()
    {
        ServiceCollection services = NewServices();
        _ = services.AddSlotOverride<DerivedSlotProjection, string, DerivedStringSlot>(
            projection => projection.InheritedTitle);
        _ = services.AddSlotOverride<DerivedSlotProjection, string, DerivedStringSlot>(
            projection => projection.ReadOnlySummary);
        _ = services.AddSlotOverride<DerivedSlotProjection, int, DerivedIntSlot>(
            projection => projection.InitOnlyPriority);

        using ServiceProvider provider = services.BuildServiceProvider();
        IProjectionSlotRegistry registry = provider.GetRequiredService<IProjectionSlotRegistry>();

        registry.Resolve(typeof(DerivedSlotProjection), null, nameof(BaseSlotProjection.InheritedTitle))
            ?.ComponentType.ShouldBe(typeof(DerivedStringSlot));
        registry.Resolve(typeof(DerivedSlotProjection), null, nameof(DerivedSlotProjection.ReadOnlySummary))
            ?.ComponentType.ShouldBe(typeof(DerivedStringSlot));
        registry.Resolve(typeof(DerivedSlotProjection), null, nameof(DerivedSlotProjection.InitOnlyPriority))
            ?.ComponentType.ShouldBe(typeof(DerivedIntSlot));
    }

    private static void AssertHfc1038Rejection(ProjectionSlotSelectorException exception)
    {
        const string expectedLink = "https://hexalith.github.io/FrontComposer/diagnostics/HFC1038";
        exception.Message.ShouldStartWith(FcDiagnosticIds.HFC1038_ProjectionSlotSelectorInvalid);
        exception.Message.ShouldContain(expectedLink);
        exception.HelpLink.ShouldBe(expectedLink);
    }

    private sealed class WriteOnlyDelegatingPropertyInfo(PropertyInfo inner) : PropertyInfo
    {
        public override PropertyAttributes Attributes => inner.Attributes;

        public override bool CanRead => true;

        public override bool CanWrite => inner.CanWrite;

        public override Type? DeclaringType => inner.DeclaringType;

        public override string Name => inner.Name;

        public override Type PropertyType => inner.PropertyType;

        public override Type? ReflectedType => inner.ReflectedType;

        public override MethodInfo[] GetAccessors(bool nonPublic) => inner.GetAccessors(nonPublic);

        public override object[] GetCustomAttributes(bool inherit) => inner.GetCustomAttributes(inherit);

        public override object[] GetCustomAttributes(Type attributeType, bool inherit) => inner.GetCustomAttributes(attributeType, inherit);

        public override MethodInfo? GetGetMethod(bool nonPublic) => inner.GetGetMethod(nonPublic);

        public override ParameterInfo[] GetIndexParameters() => inner.GetIndexParameters();

        public override MethodInfo? GetSetMethod(bool nonPublic) => inner.GetSetMethod(nonPublic);

        public override object? GetValue(object? obj, BindingFlags invokeAttr, Binder? binder, object?[]? index, System.Globalization.CultureInfo? culture)
            => inner.GetValue(obj, invokeAttr, binder, index, culture);

        public override bool IsDefined(Type attributeType, bool inherit) => inner.IsDefined(attributeType, inherit);

        public override void SetValue(object? obj, object? value, BindingFlags invokeAttr, Binder? binder, object?[]? index, System.Globalization.CultureInfo? culture)
            => inner.SetValue(obj, value, invokeAttr, binder, index, culture);
    }

    private static ServiceCollection NewServices() {
        ServiceCollection services = [];
        _ = services.AddSingleton<Microsoft.Extensions.Logging.ILoggerFactory>(NullLoggerFactory.Instance);
        _ = services.AddSingleton(typeof(Microsoft.Extensions.Logging.ILogger<>), typeof(NullLogger<>));
        return services;
    }

    public sealed record SlotProjection(int Priority);

    public class BaseSlotProjection
    {
        public string InheritedTitle { get; init; } = "Title";
    }

    public sealed class DerivedSlotProjection : BaseSlotProjection
    {
        public string ReadOnlySummary => InheritedTitle;

        public int InitOnlyPriority { get; init; }
    }

    public sealed class RestrictedSlotProjection
    {
        private string _writeOnly = string.Empty;

        public string ReadOnlyMirror => _writeOnly;

        public string WriteOnly
        {
            set => _writeOnly = value;
        }

        public string PrivateGetter { private get; set; } = "Secret";

        public string InternalGetter { internal get; set; } = "Internal";

        internal int InternalPriority { get; init; }

        public static Expression<Func<RestrictedSlotProjection, string>> CreatePrivateGetterSelector()
            => projection => projection.PrivateGetter;
    }

    public sealed class AnyPrioritySlot : ComponentBase {
        [Parameter]
        public FieldSlotContext<SlotProjection, int> Context { get; set; } = default!;
    }

    public sealed class SecondPrioritySlot : ComponentBase {
        [Parameter]
        public FieldSlotContext<SlotProjection, int> Context { get; set; } = default!;
    }

    public sealed class RestrictedStringSlot : ComponentBase
    {
        [Parameter]
        public FieldSlotContext<RestrictedSlotProjection, string> Context { get; set; } = default!;
    }

    public sealed class RestrictedIntSlot : ComponentBase
    {
        [Parameter]
        public FieldSlotContext<RestrictedSlotProjection, int> Context { get; set; } = default!;
    }

    public sealed class DerivedStringSlot : ComponentBase
    {
        [Parameter]
        public FieldSlotContext<DerivedSlotProjection, string> Context { get; set; } = default!;
    }

    public sealed class DerivedIntSlot : ComponentBase
    {
        [Parameter]
        public FieldSlotContext<DerivedSlotProjection, int> Context { get; set; } = default!;
    }
}
