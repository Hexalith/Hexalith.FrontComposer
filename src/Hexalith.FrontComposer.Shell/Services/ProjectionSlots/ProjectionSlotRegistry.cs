using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

using Hexalith.FrontComposer.Contracts.Attributes;
using Hexalith.FrontComposer.Contracts.DevMode;
using Hexalith.FrontComposer.Contracts.Diagnostics;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Infrastructure.Telemetry;
using Hexalith.FrontComposer.Shell.Services.Customization;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;

namespace Hexalith.FrontComposer.Shell.Services.ProjectionSlots;

/// <summary>
/// Runtime Level 3 field-slot registry. Stores descriptor metadata only and resolves by
/// projection type, role, and field name.
/// </summary>
public sealed class ProjectionSlotRegistry : IProjectionSlotRegistry {
    private const string InvalidProjectionTypeMessage = "Use a closed projection CLR type that is valid as a generic type argument.";

    private readonly ConcurrentDictionary<RegistryKey, RegistryEntry> _entries = new();
    private readonly ILogger<ProjectionSlotRegistry> _logger;
    private readonly ICustomizationContractRejectionLog? _rejectionLog;
    private int _reportedFallbackReasons;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProjectionSlotRegistry"/> class.
    /// </summary>
    public ProjectionSlotRegistry(
        ILogger<ProjectionSlotRegistry> logger,
        IEnumerable<ProjectionSlotDescriptorSource> sources,
        ICustomizationContractRejectionLog? rejectionLog = null) {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(sources);
        _logger = logger;
        _rejectionLog = rejectionLog;

        Dictionary<RegistryKey, HashSet<(Type ComponentType, Type FieldType)>> conflicts = [];
        EnumerateSources(sources, conflicts);
        Conflicts = ReportConflicts(conflicts);

        // GB-P6 — freeze the descriptor snapshot once after constructor enumeration completes
        // so concurrent renders observe a stable immutable view per D16. The underlying
        // ConcurrentDictionary continues to back Resolve, but Descriptors is descriptor-only.
        List<ProjectionSlotDescriptor> visible = [];
        foreach (KeyValuePair<RegistryKey, RegistryEntry> kvp in _entries) {
            if (!kvp.Value.Ambiguous) {
                visible.Add(kvp.Value.Descriptor);
            }
        }

        Descriptors = new ReadOnlyCollection<ProjectionSlotDescriptor>(visible);
    }

    /// <inheritdoc />
    public IReadOnlyCollection<ProjectionSlotDescriptor> Descriptors { get; }

    /// <summary>Gets the registration conflicts captured for development inspection.</summary>
    internal ImmutableArray<ProjectionSlotConflict> Conflicts { get; }

    /// <inheritdoc />
    public ProjectionSlotDescriptor? Resolve(Type projectionType, ProjectionRole? role, string fieldName) {
        ArgumentNullException.ThrowIfNull(projectionType);
        ArgumentException.ThrowIfNullOrWhiteSpace(fieldName);
        if (!CanBeSlotContextTypeArgument(projectionType)) {
            throw new ArgumentException(InvalidProjectionTypeMessage, nameof(projectionType));
        }

        bool found = _entries.TryGetValue(new RegistryKey(projectionType, role, fieldName), out RegistryEntry entry)
            || (role is not null
                && _entries.TryGetValue(new RegistryKey(projectionType, Role: null, fieldName), out entry));
        if (found && !entry.Ambiguous) {
            return entry.Descriptor;
        }

        ProjectionSlotResolutionFallbackReason reason = projectionType switch
        {
            _ when entry.Ambiguous => ProjectionSlotResolutionFallbackReason.Ambiguous,
            { IsInterface: true } or { IsAbstract: true } => ProjectionSlotResolutionFallbackReason.UnsupportedProjectionType,
            _ => ProjectionSlotResolutionFallbackReason.NoMatch,
        };
        ReportFallbackOnce(reason);
        return null;
    }

    private void EnumerateSources(
        IEnumerable<ProjectionSlotDescriptorSource> sources,
        Dictionary<RegistryKey, HashSet<(Type ComponentType, Type FieldType)>> conflicts)
    {
        int sourceIndex = 0;
        try
        {
            using IEnumerator<ProjectionSlotDescriptorSource> enumerator = sources.GetEnumerator();
            while (enumerator.MoveNext())
            {
                ProjectionSlotDescriptorSource? source = enumerator.Current;
                if (source?.Descriptors is null)
                {
                    FrontComposerWarningLog.ProjectionSlotNullSource(_logger, sourceIndex);
                }
                else
                {
                    EnumerateSourceDescriptors(source.Descriptors, sourceIndex, conflicts);
                }

                sourceIndex++;
            }
        }
        catch (Exception ex) when (!ExceptionGuard.IsFatal(ex))
        {
            FrontComposerWarningLog.ProjectionSlotSourceEnumerationFailed(_logger, sourceIndex, ex);
        }
    }

    private void EnumerateSourceDescriptors(
        IReadOnlyList<ProjectionSlotDescriptor> descriptors,
        int sourceIndex,
        Dictionary<RegistryKey, HashSet<(Type ComponentType, Type FieldType)>> conflicts)
    {
        int descriptorIndex = 0;
        try
        {
            using IEnumerator<ProjectionSlotDescriptor> enumerator = descriptors.GetEnumerator();
            while (enumerator.MoveNext())
            {
                ProjectionSlotDescriptor? descriptor = enumerator.Current;
                if (descriptor is null)
                {
                    FrontComposerWarningLog.ProjectionSlotNullDescriptor(_logger, sourceIndex, descriptorIndex);
                }
                else
                {
                    Register(descriptor, conflicts);
                }

                descriptorIndex++;
            }
        }
        catch (Exception ex) when (!ExceptionGuard.IsFatal(ex))
        {
            FrontComposerWarningLog.ProjectionSlotDescriptorEnumerationFailed(_logger, sourceIndex, descriptorIndex, ex);
        }
    }

    private void ReportFallbackOnce(ProjectionSlotResolutionFallbackReason reason)
    {
        // Generated views probe the registry for each field. Keep Debug traffic bounded across circuits.
        int flag = (int)reason;
        if ((Volatile.Read(ref _reportedFallbackReasons) & flag) != 0 || !_logger.IsEnabled(LogLevel.Debug))
        {
            return;
        }

        if ((Interlocked.Or(ref _reportedFallbackReasons, flag) & flag) == 0)
        {
            FrontComposerDiagnosticLog.ProjectionSlotResolutionFallback(_logger, reason);
        }
    }

    private void Register(
        ProjectionSlotDescriptor descriptor,
        Dictionary<RegistryKey, HashSet<(Type ComponentType, Type FieldType)>> conflicts) {
        ArgumentNullException.ThrowIfNull(descriptor);
        ArgumentNullException.ThrowIfNull(descriptor.ProjectionType);
        ArgumentException.ThrowIfNullOrWhiteSpace(descriptor.FieldName);
        ArgumentNullException.ThrowIfNull(descriptor.FieldType);
        ArgumentNullException.ThrowIfNull(descriptor.ComponentType);

        // GB-P5 — distinguish "invalid" (≤ 0) from "incompatible major" so adopters see actionable text.
        if (descriptor.ContractVersion <= 0) {
            FrontComposerWarningLog.ProjectionSlotInvalidContractVersion(
                _logger,
                descriptor.ProjectionType,
                descriptor.FieldName,
                descriptor.ContractVersion);
            return;
        }

        CustomizationContractVersionComparison comparison =
            CustomizationContractVersion.Compare(descriptor.ContractVersion, ProjectionSlotContractVersion.Current);
        if (!comparison.CanSelect) {
            // P13 — branch on Decision so the message identifies the comparison outcome.
            FrontComposerWarningLog.ProjectionSlotIncompatibleContractVersion(
                _logger,
                FcDiagnosticIds.HFC1041_ProjectionSlotContractVersionMismatch,
                descriptor.ProjectionType,
                descriptor.FieldName,
                comparison.Decision,
                comparison.Expected.Major,
                comparison.Expected.Minor,
                comparison.Expected.Build,
                comparison.Actual.Major,
                comparison.Actual.Minor,
                comparison.Actual.Build);
            // P17 / AC2 — record the rejection so the strict-mode validation gate can fail
            // closed at startup when the adopter opted into FailClosedOnMajorMismatch.
            _rejectionLog?.Record(new CustomizationContractRejection(
                Level: CustomizationLevel.Level3,
                ProjectionTypeName: FormatTypeName(descriptor.ProjectionType),
                ComponentTypeName: FormatTypeName(descriptor.ComponentType),
                Role: descriptor.Role?.ToString() ?? "<any>",
                FieldName: descriptor.FieldName,
                Comparison: comparison,
                DiagnosticId: FcDiagnosticIds.HFC1041_ProjectionSlotContractVersionMismatch));
            return;
        }

        // P13 — surface MinorDrift at registry hydration so adopters can see why an override
        // selected against a newer Minor framework version. AC3 (amended): runtime registries
        // emit equivalent log messages naming expected/actual + rebuild guidance.
        if (comparison.ShouldReportDiagnostic
            && comparison.Decision == CustomizationContractVersionDecision.MinorDrift) {
            FrontComposerDiagnosticLog.ProjectionSlotContractVersionDrift(
                _logger,
                FcDiagnosticIds.HFC1041_ProjectionSlotContractVersionMismatch,
                FormatTypeName(descriptor.ProjectionType),
                descriptor.FieldName,
                comparison.Expected.Major,
                comparison.Expected.Minor,
                comparison.Expected.Build,
                comparison.Actual.Major,
                comparison.Actual.Minor,
                comparison.Actual.Build);
        }

        ProjectionSlotDescriptorIssue issue = GetDescriptorIssue(descriptor);
        string? reason = null;
        if (issue != ProjectionSlotDescriptorIssue.None || !IsCompatibleComponent(descriptor, out reason)) {
            FrontComposerWarningLog.ProjectionSlotInvalidComponent(
                _logger,
                descriptor.ProjectionType,
                descriptor.FieldName,
                descriptor.ProjectionType,
                descriptor.FieldType,
                descriptor.ComponentType,
                reason,
                issue);
            return;
        }

        RegistryKey key = new(descriptor.ProjectionType, descriptor.Role, descriptor.FieldName);
        _ = _entries.AddOrUpdate(
            key,
            _ => new RegistryEntry(descriptor, Ambiguous: false),
            (_, existing) => {
                // Both descriptors passed the version check for this key. An otherwise
                // identical registration with compatible drift is not a competing override.
                if (existing.Descriptor.ComponentType == descriptor.ComponentType
                    && existing.Descriptor.FieldType == descriptor.FieldType) {
                    int existingVersion = existing.Descriptor.ContractVersion;
                    int incomingVersion = descriptor.ContractVersion;
                    bool preferIncoming = existingVersion != ProjectionSlotContractVersion.Current
                        && (incomingVersion == ProjectionSlotContractVersion.Current || incomingVersion > existingVersion);
                    return preferIncoming ? existing with { Descriptor = descriptor } : existing;
                }

                if (!conflicts.TryGetValue(key, out HashSet<(Type ComponentType, Type FieldType)>? contenders))
                {
                    contenders = [(existing.Descriptor.ComponentType, existing.Descriptor.FieldType)];
                    conflicts.Add(key, contenders);
                }

                contenders.Add((descriptor.ComponentType, descriptor.FieldType));
                return new RegistryEntry(existing.Descriptor, Ambiguous: true);
            });
    }

    private ImmutableArray<ProjectionSlotConflict> ReportConflicts(
        Dictionary<RegistryKey, HashSet<(Type ComponentType, Type FieldType)>> conflicts)
    {
        if (conflicts.Count == 0)
        {
            return [];
        }

#if DEBUG
        ImmutableArray<ProjectionSlotConflict>.Builder snapshot = ImmutableArray.CreateBuilder<ProjectionSlotConflict>(conflicts.Count);
#endif
        // Retain the structured event, but anchor each warning to the same component
        // regardless of which source first made the slot ambiguous.
        foreach (var (key, contenders) in conflicts
            .OrderBy(static pair => pair.Key.ProjectionType.ToString(), StringComparer.Ordinal)
            .ThenBy(static pair => pair.Key.Role)
            .ThenBy(static pair => pair.Key.FieldName, StringComparer.Ordinal))
        {
#if DEBUG
            snapshot.Add(new ProjectionSlotConflict(key.ProjectionType, key.Role, key.FieldName));
#endif
            Type[] ordered = [.. contenders.Select(static contender => contender.ComponentType)
                .OrderBy(static componentType => componentType.ToString(), StringComparer.Ordinal)];
            for (int i = 1; i < ordered.Length; i++)
            {
                try
                {
                    FrontComposerWarningLog.ProjectionSlotDuplicate(
                        _logger, key.ProjectionType, key.Role, key.FieldName, ordered[0], ordered[i]);
                }
                catch (Exception ex) when (!ExceptionGuard.IsFatal(ex))
                {
                    // Registry state is already final. A broken logging provider must not
                    // abort startup or prevent attempts to report the remaining pairs.
                }
            }
        }

#if DEBUG
        return snapshot.MoveToImmutable();
#else
        return [];
#endif
    }

    private static ProjectionSlotDescriptorIssue GetDescriptorIssue(ProjectionSlotDescriptor descriptor)
    {
        if (!CanBeSlotContextTypeArgument(descriptor.ProjectionType))
        {
            return ProjectionSlotDescriptorIssue.InvalidProjectionType;
        }

        return descriptor.Role is ProjectionRole role && !Enum.IsDefined(role)
            ? ProjectionSlotDescriptorIssue.InvalidRole
            : ProjectionSlotDescriptorIssue.None;
    }

    private static bool CanBeSlotContextTypeArgument(Type type)
        => !type.ContainsGenericParameters
            && type != typeof(void)
            && !type.IsByRef
            && !type.IsByRefLike
            && !type.IsPointer
            && !type.IsFunctionPointer;

    /// <summary>
    /// Attempts to construct a closed slot context type from <paramref name="genericContextDefinition"/>,
    /// <paramref name="projectionType"/>, and <paramref name="fieldType"/>, converting invalid generic
    /// type arguments and reflection constraint failures into a fail-soft rejection reason.
    /// </summary>
    /// <param name="genericContextDefinition">Open generic slot context type definition with two type parameters.</param>
    /// <param name="projectionType">Projection CLR type argument.</param>
    /// <param name="fieldType">Field CLR type argument.</param>
    /// <param name="contextType">The constructed closed context type when successful; otherwise <see langword="null"/>.</param>
    /// <param name="reason">A fixed failure reason when construction fails; otherwise <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the closed context type was constructed; otherwise <see langword="false"/>.</returns>
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2055:MakeGenericType",
        Justification = "Production callers supply typeof(FieldSlotContext<,>), whose type parameters carry no DynamicallyAccessedMembers annotations; the open generic parameter exists so internal tests can exercise generic constraint violations.")]
    internal static bool TryMakeSlotContextType(
        Type genericContextDefinition,
        Type projectionType,
        Type fieldType,
        [NotNullWhen(true)] out Type? contextType,
        [NotNullWhen(false)] out string? reason)
    {
        ArgumentNullException.ThrowIfNull(genericContextDefinition);
        ArgumentNullException.ThrowIfNull(projectionType);
        ArgumentNullException.ThrowIfNull(fieldType);

        if (!genericContextDefinition.IsGenericTypeDefinition
            || genericContextDefinition.GetGenericArguments().Length != 2)
        {
            throw new ArgumentException(
                "Generic context definition must be an open generic type with two type parameters.",
                nameof(genericContextDefinition));
        }

        if (!CanBeSlotContextTypeArgument(projectionType))
        {
            contextType = null;
            reason = "Projection type cannot be used as a generic type argument for FieldSlotContext.";
            return false;
        }

        if (!CanBeSlotContextTypeArgument(fieldType))
        {
            contextType = null;
            reason = "Field type cannot be used as a generic type argument for FieldSlotContext.";
            return false;
        }

        try
        {
            contextType = genericContextDefinition.MakeGenericType(projectionType, fieldType);
            reason = null;
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or TypeLoadException)
        {
            contextType = null;
            reason = "Projection and field types do not satisfy FieldSlotContext generic constraints.";
            return false;
        }
    }

    /// <summary>
    /// Validates that <see cref="ProjectionSlotDescriptor.ComponentType"/> is a concrete Razor component
    /// declaring a public <c>[Parameter]</c> <c>Context</c> property of type
    /// <c>FieldSlotContext&lt;TProjection, TField&gt;</c> with a public setter.
    /// </summary>
    /// <param name="descriptor">Slot descriptor to validate.</param>
    /// <param name="reason">A fixed failure reason when the component is incompatible; otherwise <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the component satisfies all Level 3 slot requirements; otherwise <see langword="false"/>.</returns>
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2075:DynamicallyAccessedMembers",
        Justification = "Slot component types are registered explicitly by adopter startup code or generated registrations; ProjectionSlotDescriptor.ComponentType carries [DynamicallyAccessedMembers(All)] so trim metadata flows through this reflection chain.")]
    internal static bool IsCompatibleComponent(
        ProjectionSlotDescriptor descriptor,
        [NotNullWhen(false)] out string? reason)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        Type componentType = descriptor.ComponentType;

        // GB-P12 — reject open generics, abstract types, and interface types up front so the
        // adopter sees a deterministic registration-time diagnostic instead of an opaque Blazor
        // activation failure.
        if (componentType.ContainsGenericParameters)
        {
            reason = "Component type is open generic.";
            return false;
        }

        if (componentType.IsInterface)
        {
            reason = "Component type is an interface; expected a concrete Razor component class.";
            return false;
        }

        if (componentType.IsAbstract)
        {
            reason = "Component type is abstract; expected a concrete Razor component class.";
            return false;
        }

        if (!typeof(IComponent).IsAssignableFrom(componentType))
        {
            reason = "Component type does not implement IComponent.";
            return false;
        }

        if (!TryMakeSlotContextType(
            typeof(FieldSlotContext<,>),
            descriptor.ProjectionType,
            descriptor.FieldType,
            out Type? expectedContextType,
            out reason))
        {
            return false;
        }

        // GB-P3 — `GetProperty("Context")` throws AmbiguousMatchException when a derived component
        // shadows a base `Context` property via `new`. Catch and convert to HFC1039 fail-soft so
        // the registry constructor cannot be taken down by a malformed adopter component.
        PropertyInfo? contextProperty;
        try
        {
            contextProperty = componentType.GetProperty(
                "Context",
                BindingFlags.Public | BindingFlags.Instance);
        }
        catch (AmbiguousMatchException)
        {
            reason = "Component declares multiple public Context properties (shadowed via 'new').";
            return false;
        }

        if (contextProperty is null)
        {
            try
            {
                if (componentType.GetProperty("Context", BindingFlags.NonPublic | BindingFlags.Instance) is not null)
                {
                    reason = "Context property is non-public; Blazor [Parameter] properties must be public.";
                    return false;
                }
            }
            catch (AmbiguousMatchException)
            {
                reason = "Component declares multiple non-public Context properties; Blazor [Parameter] properties must be public.";
                return false;
            }

            // Type.GetProperty(..., BindingFlags.NonPublic | BindingFlags.Instance) omits private
            // properties declared on base types, so walk the base hierarchy explicitly.
            for (Type? current = componentType.BaseType;
                 current is not null && current != typeof(object);
                 current = current.BaseType)
            {
                try
                {
                    if (current.GetProperty(
                        "Context",
                        BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly) is not null)
                    {
                        reason = "Context property is non-public; Blazor [Parameter] properties must be public.";
                        return false;
                    }
                }
                catch (AmbiguousMatchException)
                {
                    reason = "Component declares multiple non-public Context properties; Blazor [Parameter] properties must be public.";
                    return false;
                }
            }

            try
            {
                if (componentType.GetProperty(
                    "Context",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.FlattenHierarchy) is not null)
                {
                    reason = "Context property is static; Blazor [Parameter] properties must be public instance properties.";
                    return false;
                }
            }
            catch (AmbiguousMatchException)
            {
                reason = "Context property is static; Blazor [Parameter] properties must be public instance properties.";
                return false;
            }

            for (Type? current = componentType.BaseType;
                 current is not null && current != typeof(object);
                 current = current.BaseType)
            {
                try
                {
                    if (current.GetProperty(
                        "Context",
                        BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly) is not null)
                    {
                        reason = "Context property is static; Blazor [Parameter] properties must be public instance properties.";
                        return false;
                    }
                }
                catch (AmbiguousMatchException)
                {
                    reason = "Context property is static; Blazor [Parameter] properties must be public instance properties.";
                    return false;
                }
            }

            reason = "Missing public Context property.";
            return false;
        }

        if (contextProperty.PropertyType != expectedContextType)
        {
            reason = $"Context property type is {FormatTypeName(contextProperty.PropertyType)}.";
            return false;
        }

        // GB-P13 — Blazor parameter binding requires a publicly settable property. A get-only
        // Context (or one with a non-public setter) passes [Parameter] reflection but blows up
        // at parameter set time with a confusing error.
        if (contextProperty.SetMethod is null || !contextProperty.SetMethod.IsPublic)
        {
            reason = "Context property has no public setter.";
            return false;
        }

        if (contextProperty.GetCustomAttribute<ParameterAttribute>() is null)
        {
            reason = "Context property is missing [Parameter].";
            return false;
        }

        reason = null;
        return true;
    }

    private static string FormatTypeName(Type type)
    {
        if (!string.IsNullOrEmpty(type.FullName))
        {
            return type.FullName;
        }

        if (!string.IsNullOrEmpty(type.Name))
        {
            return type.Name;
        }

        string? fallback = type.ToString();
        return string.IsNullOrEmpty(fallback) ? "<unknown>" : fallback;
    }

    private readonly record struct RegistryKey(Type ProjectionType, ProjectionRole? Role, string FieldName)
    {
        /// <inheritdoc />
        public bool Equals(RegistryKey other)
            => EqualityComparer<Type>.Default.Equals(ProjectionType, other.ProjectionType)
                && Role == other.Role
                && StringComparer.Ordinal.Equals(FieldName, other.FieldName);

        /// <inheritdoc />
        public override int GetHashCode()
        {
            HashCode hash = new();
            hash.Add(ProjectionType);
            hash.Add(Role);
            hash.Add(FieldName, StringComparer.Ordinal);
            return hash.ToHashCode();
        }
    }

    private readonly record struct RegistryEntry(ProjectionSlotDescriptor Descriptor, bool Ambiguous);
}
