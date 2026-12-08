using System.Runtime.CompilerServices;

using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Services.ProjectionSlots;
using Hexalith.FrontComposer.Shell.Tests.Infrastructure.Telemetry;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Services.ProjectionSlots;

/// <summary>
/// Verifies that <see cref="ProjectionSlotRegistry"/> handles pathological deferred source queries,
/// failing descriptor enumerators, and null source or descriptor entries fail-soft while preserving
/// valid registrations and sanitized diagnostics (DW-1257).
/// </summary>
public sealed class ProjectionSlotRegistrySourceEnumerationTests
{
    private const string SensitiveExceptionMessage = "tenant-secret-token /var/private/slot-config";

    /// <summary>
    /// Verifies a deferred source sequence throwing on the first <c>MoveNext</c> completes
    /// construction with an empty descriptor set and logs a sanitized warning.
    /// </summary>
    [Fact]
    public void DeferredSourcesThrowingBeforeFirstElementFailSoftAndLogSanitizedWarning()
    {
        CapturingLogger<ProjectionSlotRegistry> logger = new();
        ThrowingSlotSourceSequence sources = new(
            prefix: [],
            throwOnMoveNext: static () => new InvalidOperationException(SensitiveExceptionMessage));

        ProjectionSlotRegistry registry = Should.NotThrow(() => new ProjectionSlotRegistry(logger, sources));

        registry.Descriptors.ShouldBeEmpty();
        registry.Resolve(typeof(ProjectionSlotRegistryTests.SlotProjection), null, nameof(ProjectionSlotRegistryTests.SlotProjection.Priority))
            .ShouldBeNull();

        CapturedLogEntry entry = logger.Entries
            .Where(static candidate => candidate.Level == LogLevel.Warning)
            .ShouldHaveSingleItem();
        entry.EventId.Id.ShouldBe(5860);
        entry.EventId.Name.ShouldBe("ProjectionSlotSourceEnumerationFailed");
        entry.Exception.ShouldBeNull();
        entry.State["Index"].ShouldBe(0);
        entry.State["ExceptionType"].ShouldBe(typeof(InvalidOperationException).FullName);
        entry.Message.ShouldNotContain(SensitiveExceptionMessage, Case.Sensitive);
    }

    /// <summary>
    /// Verifies a deferred source sequence throwing after yielding a valid source retains
    /// previously registered descriptors and logs a sanitized warning for the failing index.
    /// </summary>
    [Fact]
    public void DeferredSourcesThrowingAfterValidSourceRetainPriorDescriptors()
    {
        CapturingLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotDescriptor priority = CreatePriorityDescriptor();
        ThrowingSlotSourceSequence sources = new(
            prefix: [new ProjectionSlotDescriptorSource([priority])],
            throwOnMoveNext: static () => new InvalidOperationException(SensitiveExceptionMessage));

        ProjectionSlotRegistry registry = Should.NotThrow(() => new ProjectionSlotRegistry(logger, sources));

        registry.Descriptors.ShouldHaveSingleItem().ShouldBe(priority);
        registry.Resolve(typeof(ProjectionSlotRegistryTests.SlotProjection), null, nameof(ProjectionSlotRegistryTests.SlotProjection.Priority))
            .ShouldBe(priority);

        CapturedLogEntry entry = logger.Entries
            .Where(static candidate => candidate.Level == LogLevel.Warning)
            .ShouldHaveSingleItem();
        entry.EventId.Id.ShouldBe(5860);
        entry.EventId.Name.ShouldBe("ProjectionSlotSourceEnumerationFailed");
        entry.Exception.ShouldBeNull();
        entry.State["Index"].ShouldBe(1);
        entry.State["ExceptionType"].ShouldBe(typeof(InvalidOperationException).FullName);
        entry.Message.ShouldNotContain(SensitiveExceptionMessage, Case.Sensitive);
    }

    /// <summary>
    /// Verifies source sequences throwing from <c>GetEnumerator</c> or <c>Dispose</c> fail soft
    /// with sanitized diagnostics and preserve already-registered descriptors.
    /// </summary>
    /// <param name="failOnDispose">When <see langword="true"/>, throws on enumerator disposal after yielding a valid source; otherwise throws on <c>GetEnumerator</c>.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DeferredSourcesThrowingOnGetEnumeratorOrDisposeFailSoft(bool failOnDispose)
    {
        CapturingLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotDescriptor priority = CreatePriorityDescriptor();
        ThrowingSlotSourceSequence sources = failOnDispose
            ? new(
                prefix: [new ProjectionSlotDescriptorSource([priority])],
                throwOnDispose: static () => new NotSupportedException(SensitiveExceptionMessage))
            : new(
                prefix: [],
                throwOnGetEnumerator: static () => new NotSupportedException(SensitiveExceptionMessage));

        ProjectionSlotRegistry registry = Should.NotThrow(() => new ProjectionSlotRegistry(logger, sources));

        if (failOnDispose)
        {
            registry.Descriptors.ShouldHaveSingleItem().ShouldBe(priority);
            registry.Resolve(typeof(ProjectionSlotRegistryTests.SlotProjection), null, nameof(ProjectionSlotRegistryTests.SlotProjection.Priority))
                .ShouldBe(priority);
        }
        else
        {
            registry.Descriptors.ShouldBeEmpty();
        }

        CapturedLogEntry entry = logger.Entries
            .Where(static candidate => candidate.Level == LogLevel.Warning)
            .ShouldHaveSingleItem();
        entry.EventId.Id.ShouldBe(5860);
        entry.EventId.Name.ShouldBe("ProjectionSlotSourceEnumerationFailed");
        entry.Exception.ShouldBeNull();
        entry.State["Index"].ShouldBe(failOnDispose ? 1 : 0);
        entry.State["ExceptionType"].ShouldBe(typeof(NotSupportedException).FullName);
        entry.Message.ShouldNotContain(SensitiveExceptionMessage, Case.Sensitive);
    }

    /// <summary>
    /// Verifies fatal exceptions thrown during source enumeration are never swallowed.
    /// </summary>
    [Fact]
    public void DeferredSourcesThrowingFatalExceptionPropagate()
    {
        ThrowingSlotSourceSequence sources = new(
            prefix: [],
            throwOnMoveNext: static () => (OutOfMemoryException)Activator.CreateInstance(typeof(OutOfMemoryException), "fatal")!);

        _ = Should.Throw<OutOfMemoryException>(
            () => new ProjectionSlotRegistry(NullLogger<ProjectionSlotRegistry>.Instance, sources));
    }

    /// <summary>
    /// Verifies a source whose descriptor enumerator throws mid-enumeration retains prior valid
    /// descriptors, continues registering subsequent sources, and logs a sanitized warning.
    /// </summary>
    [Fact]
    public void DescriptorSequenceThrowingMidEnumerationRetainsPriorDescriptorsAndContinuesToNextSource()
    {
        CapturingLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotDescriptor priority = CreatePriorityDescriptor();
        ProjectionSlotDescriptor name = CreateNameDescriptor();

        ProjectionSlotDescriptorSource failingSource = ProjectionSlotDescriptorSource.FromRawDescriptors(
            new ThrowingSlotDescriptorList(
                prefix: [priority],
                throwOnMoveNext: static () => new InvalidOperationException(SensitiveExceptionMessage)));
        ProjectionSlotDescriptorSource subsequentSource = new([name]);

        ProjectionSlotRegistry registry = Should.NotThrow(
            () => new ProjectionSlotRegistry(logger, [failingSource, subsequentSource]));

        registry.Descriptors.Count.ShouldBe(2);
        registry.Resolve(typeof(ProjectionSlotRegistryTests.SlotProjection), null, nameof(ProjectionSlotRegistryTests.SlotProjection.Priority))
            .ShouldBe(priority);
        registry.Resolve(typeof(ProjectionSlotRegistryTests.SlotProjection), null, nameof(ProjectionSlotRegistryTests.SlotProjection.Name))
            .ShouldBe(name);

        CapturedLogEntry entry = logger.Entries
            .Where(static candidate => candidate.Level == LogLevel.Warning)
            .ShouldHaveSingleItem();
        entry.EventId.Id.ShouldBe(5861);
        entry.EventId.Name.ShouldBe("ProjectionSlotDescriptorEnumerationFailed");
        entry.Exception.ShouldBeNull();
        entry.State["SourceIndex"].ShouldBe(0);
        entry.State["DescriptorIndex"].ShouldBe(1);
        entry.State["ExceptionType"].ShouldBe(typeof(InvalidOperationException).FullName);
        entry.Message.ShouldNotContain(SensitiveExceptionMessage, Case.Sensitive);
    }

    /// <summary>
    /// Verifies a source whose descriptor list throws on <c>GetEnumerator</c> fails soft and
    /// allows subsequent sources to register cleanly.
    /// </summary>
    [Fact]
    public void DescriptorSequenceThrowingOnGetEnumeratorContinuesToSubsequentSources()
    {
        CapturingLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotDescriptor name = CreateNameDescriptor();

        ProjectionSlotDescriptorSource failingSource = ProjectionSlotDescriptorSource.FromRawDescriptors(
            new ThrowingSlotDescriptorList(
                prefix: [],
                throwOnGetEnumerator: static () => new InvalidOperationException(SensitiveExceptionMessage)));
        ProjectionSlotDescriptorSource validSource = new([name]);

        ProjectionSlotRegistry registry = Should.NotThrow(
            () => new ProjectionSlotRegistry(logger, [failingSource, validSource]));

        registry.Descriptors.ShouldHaveSingleItem().ShouldBe(name);
        registry.Resolve(typeof(ProjectionSlotRegistryTests.SlotProjection), null, nameof(ProjectionSlotRegistryTests.SlotProjection.Name))
            .ShouldBe(name);

        CapturedLogEntry entry = logger.Entries
            .Where(static candidate => candidate.Level == LogLevel.Warning)
            .ShouldHaveSingleItem();
        entry.EventId.Id.ShouldBe(5861);
        entry.EventId.Name.ShouldBe("ProjectionSlotDescriptorEnumerationFailed");
        entry.State["SourceIndex"].ShouldBe(0);
        entry.State["DescriptorIndex"].ShouldBe(0);
        entry.State["ExceptionType"].ShouldBe(typeof(InvalidOperationException).FullName);
        entry.Message.ShouldNotContain(SensitiveExceptionMessage, Case.Sensitive);
    }

    /// <summary>
    /// Verifies fatal exceptions thrown during descriptor enumeration propagate out of the constructor.
    /// </summary>
    [Fact]
    public void DescriptorSequenceThrowingFatalExceptionPropagates()
    {
        ProjectionSlotDescriptorSource failingSource = ProjectionSlotDescriptorSource.FromRawDescriptors(
            new ThrowingSlotDescriptorList(
                prefix: [],
                throwOnMoveNext: static () => (OutOfMemoryException)Activator.CreateInstance(typeof(OutOfMemoryException), "fatal")!));

        _ = Should.Throw<OutOfMemoryException>(
            () => new ProjectionSlotRegistry(NullLogger<ProjectionSlotRegistry>.Instance, [failingSource]));
    }

    /// <summary>
    /// Verifies null <see cref="ProjectionSlotDescriptorSource"/> entries in <c>sources</c> are
    /// skipped fail-soft with a warning while surrounding valid sources still register.
    /// </summary>
    [Fact]
    public void NullSourceElementIsSkippedAndLogsWarningWhilePreservingOtherSources()
    {
        CapturingLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotDescriptor priority = CreatePriorityDescriptor();
        ProjectionSlotDescriptor name = CreateNameDescriptor();
        ProjectionSlotDescriptorSource?[] sources =
        [
            new ProjectionSlotDescriptorSource([priority]),
            null,
            new ProjectionSlotDescriptorSource([name]),
        ];

        ProjectionSlotRegistry registry = Should.NotThrow(
            () => new ProjectionSlotRegistry(logger, sources!));

        registry.Descriptors.Count.ShouldBe(2);
        registry.Resolve(typeof(ProjectionSlotRegistryTests.SlotProjection), null, nameof(ProjectionSlotRegistryTests.SlotProjection.Priority))
            .ShouldBe(priority);
        registry.Resolve(typeof(ProjectionSlotRegistryTests.SlotProjection), null, nameof(ProjectionSlotRegistryTests.SlotProjection.Name))
            .ShouldBe(name);

        CapturedLogEntry entry = logger.Entries
            .Where(static candidate => candidate.Level == LogLevel.Warning)
            .ShouldHaveSingleItem();
        entry.EventId.Id.ShouldBe(5859);
        entry.EventId.Name.ShouldBe("ProjectionSlotNullSource");
        entry.Exception.ShouldBeNull();
        entry.State["Index"].ShouldBe(1);
    }

    /// <summary>
    /// Verifies a source whose <see cref="ProjectionSlotDescriptorSource.Descriptors"/> property is
    /// <see langword="null"/> is skipped fail-soft and subsequent sources still register.
    /// </summary>
    [Fact]
    public void SourceWithNullDescriptorsCollectionIsSkippedAndLogsWarning()
    {
        CapturingLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotDescriptor name = CreateNameDescriptor();
        var uninitializedSource = (ProjectionSlotDescriptorSource)RuntimeHelpers.GetUninitializedObject(
            typeof(ProjectionSlotDescriptorSource));

        ProjectionSlotRegistry registry = Should.NotThrow(
            () => new ProjectionSlotRegistry(logger, [uninitializedSource, new ProjectionSlotDescriptorSource([name])]));

        registry.Descriptors.ShouldHaveSingleItem().ShouldBe(name);
        registry.Resolve(typeof(ProjectionSlotRegistryTests.SlotProjection), null, nameof(ProjectionSlotRegistryTests.SlotProjection.Name))
            .ShouldBe(name);

        CapturedLogEntry entry = logger.Entries
            .Where(static candidate => candidate.Level == LogLevel.Warning)
            .ShouldHaveSingleItem();
        entry.EventId.Id.ShouldBe(5859);
        entry.EventId.Name.ShouldBe("ProjectionSlotNullSource");
        entry.State["Index"].ShouldBe(0);
    }

    /// <summary>
    /// Verifies a null descriptor yielded by an unvalidated descriptor list is skipped fail-soft
    /// with a warning while surrounding valid descriptors in the same source still register.
    /// </summary>
    [Fact]
    public void NullDescriptorInRawSourceIsSkippedAndLogsWarningWhilePreservingNeighbors()
    {
        CapturingLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotDescriptor priority = CreatePriorityDescriptor();
        ProjectionSlotDescriptor name = CreateNameDescriptor();
        ProjectionSlotDescriptorSource source = ProjectionSlotDescriptorSource.FromRawDescriptors(
            new ThrowingSlotDescriptorList([priority, null, name]));

        ProjectionSlotRegistry registry = Should.NotThrow(
            () => new ProjectionSlotRegistry(logger, [source]));

        registry.Descriptors.Count.ShouldBe(2);
        registry.Resolve(typeof(ProjectionSlotRegistryTests.SlotProjection), null, nameof(ProjectionSlotRegistryTests.SlotProjection.Priority))
            .ShouldBe(priority);
        registry.Resolve(typeof(ProjectionSlotRegistryTests.SlotProjection), null, nameof(ProjectionSlotRegistryTests.SlotProjection.Name))
            .ShouldBe(name);

        CapturedLogEntry entry = logger.Entries
            .Where(static candidate => candidate.Level == LogLevel.Warning)
            .ShouldHaveSingleItem();
        entry.EventId.Id.ShouldBe(5862);
        entry.EventId.Name.ShouldBe("ProjectionSlotNullDescriptor");
        entry.Exception.ShouldBeNull();
        entry.State["SourceIndex"].ShouldBe(0);
        entry.State["DescriptorIndex"].ShouldBe(1);
    }

    /// <summary>
    /// Verifies existing constructor argument guards remain intact for null logger, null sources,
    /// and public descriptor sources containing null elements.
    /// </summary>
    [Fact]
    public void ConstructorGuardsRemainIntactForNullArgumentsAndNullPublicDescriptorEntries()
    {
        _ = Should.Throw<ArgumentNullException>(
            () => new ProjectionSlotRegistry(logger: null!, sources: []));
        _ = Should.Throw<ArgumentNullException>(
            () => new ProjectionSlotRegistry(NullLogger<ProjectionSlotRegistry>.Instance, sources: null!));
        _ = Should.Throw<ArgumentException>(
            () => new ProjectionSlotDescriptorSource([null!]));
    }

    private static ProjectionSlotDescriptor CreatePriorityDescriptor()
        => new(
            ProjectionType: typeof(ProjectionSlotRegistryTests.SlotProjection),
            FieldName: nameof(ProjectionSlotRegistryTests.SlotProjection.Priority),
            FieldType: typeof(int),
            Role: null,
            ComponentType: typeof(ProjectionSlotRegistryTests.AnyPrioritySlot),
            ContractVersion: ProjectionSlotContractVersion.Current);

    private static ProjectionSlotDescriptor CreateNameDescriptor()
        => new(
            ProjectionType: typeof(ProjectionSlotRegistryTests.SlotProjection),
            FieldName: nameof(ProjectionSlotRegistryTests.SlotProjection.Name),
            FieldType: typeof(string),
            Role: null,
            ComponentType: typeof(ProjectionSlotRegistryTests.NameSlot),
            ContractVersion: ProjectionSlotContractVersion.Current);
}
