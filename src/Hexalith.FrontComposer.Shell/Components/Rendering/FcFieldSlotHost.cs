using Hexalith.FrontComposer.Contracts.Attributes;
using Hexalith.FrontComposer.Contracts.DevMode;
using Hexalith.FrontComposer.Contracts.Diagnostics;
using Hexalith.FrontComposer.Contracts.Rendering;
#if DEBUG
using Hexalith.FrontComposer.Shell.Components.DevMode;
#endif
using Hexalith.FrontComposer.Shell.Components.Diagnostics;
using Hexalith.FrontComposer.Shell.Infrastructure.Telemetry;
using Hexalith.FrontComposer.Shell.Services;
using Hexalith.FrontComposer.Shell.Services.Diagnostics;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Hexalith.FrontComposer.Shell.Components.Rendering;

/// <summary>
/// Hosts a Level 3 field-slot component for one generated projection field.
/// </summary>
/// <typeparam name="TProjection">Projection type owning the field.</typeparam>
/// <typeparam name="TField">Selected field type.</typeparam>
public sealed class FcFieldSlotHost<TProjection, TField> : ComponentBase {
    private static readonly bool IsNonNullableValueField =
        typeof(TField).IsValueType && Nullable.GetUnderlyingType(typeof(TField)) is null;
#if DEBUG
    private readonly string _annotationInstanceKey = Guid.NewGuid().ToString("N");
#endif
    private FcCustomizationErrorBoundary? _boundary;
    private bool _publishedFault;
    private bool _hasParentParameter;

    /// <summary>Gets or sets the registry used to resolve slot descriptors.</summary>
    [Inject]
    public IProjectionSlotRegistry SlotRegistry { get; set; } = default!;

    /// <summary>Gets or sets the logger used for runtime diagnostics (HFC2120 / HFC1039).</summary>
    [Inject]
    public ILogger<FcFieldSlotHost<TProjection, TField>> Logger { get; set; } = default!;

    /// <summary>Gets or sets the diagnostic sink used by dev-mode overlays and panels.</summary>
    [Inject]
    public IServiceProvider Services { get; set; } = default!;

    /// <summary>Gets or sets the parent projection row.</summary>
    [Parameter, EditorRequired]
    public TProjection Parent { get; set; } = default!;

    /// <summary>
    /// Gets or sets the selected field value.
    /// </summary>
    /// <remarks>
    /// Because <typeparamref name="TField"/> is unconstrained, <c>TField?</c> represents
    /// <see cref="Nullable{T}"/> only when <typeparamref name="TField"/> is itself a nullable
    /// value type (for example <c>int?</c> or <c>DateTimeOffset?</c>). When
    /// <typeparamref name="TField"/> is a non-nullable value type (for example <c>int</c>,
    /// <c>DateTime</c>, <c>decimal</c>, or a custom <c>struct</c>), the CLR parameter type is
    /// <typeparamref name="TField"/>.
    /// <list type="bullet">
    /// <item>
    /// <description>For <see cref="Nullable{T}"/> field types, <see langword="null"/>
    /// (<c>HasValue == false</c>) and <c>default(T)</c> (for example <c>0</c>,
    /// <c>HasValue == true</c>) remain distinct and flow verbatim into
    /// <see cref="FieldSlotContext{TProjection, TField}.Value"/>.</description>
    /// </item>
    /// <item>
    /// <description>For non-nullable value-type fields, passing an explicit <see langword="null"/>
    /// in <see cref="ParameterView"/> safely resets <see cref="Value"/> to
    /// <see langword="default"/>(<typeparamref name="TField"/>) in
    /// <see cref="SetParametersAsync(ParameterView)"/> without throwing or retaining a stale
    /// previous value. Partial parameter updates that omit <see cref="Value"/> preserve the
    /// existing value.</description>
    /// </item>
    /// <item>
    /// <description>Slot resolution matches <c>typeof(TField)</c> exactly, so a descriptor
    /// registered for <c>T</c> does not match a <c>Nullable&lt;T&gt;</c> host (or vice versa) and
    /// fails soft to <see cref="RenderDefault"/> with <c>HFC1039</c>.</description>
    /// </item>
    /// </list>
    /// </remarks>
    [Parameter]
    public TField? Value { get; set; }

    /// <summary>Gets or sets generated field metadata.</summary>
    [Parameter, EditorRequired]
    public FieldDescriptor Field { get; set; } = default!;

    /// <summary>Gets or sets the current render context.</summary>
    [Parameter, EditorRequired]
    public RenderContext RenderContext { get; set; } = default!;

    /// <summary>Gets or sets the projection role.</summary>
    [Parameter]
    public ProjectionRole? ProjectionRole { get; set; }

    /// <summary>Gets or sets the default generated field renderer. This bypasses slot lookup.</summary>
    [Parameter]
    public RenderFragment<FieldSlotContext<TProjection, TField>>? RenderDefault { get; set; }

    /// <summary>Gets or sets the optional render-tree key used to anchor the slot host across
    /// virtualized row reuse (Story 6-3 D17). Generated emitters supply
    /// <c>(rowKey, fieldName)</c> so a re-rendered row does not leak slot component state to a
    /// neighbour row.</summary>
    [Parameter]
    public object? Key { get; set; }

    /// <inheritdoc />
    public override Task SetParametersAsync(ParameterView parameters)
    {
        bool previousHasParentParameter = _hasParentParameter;
        if (parameters.TryGetValue<object?>(nameof(Parent), out object? rawParent))
        {
            _hasParentParameter = rawParent is TProjection;
        }

        // DW-1255 — because TField is unconstrained, a non-nullable value-type TField has CLR
        // parameter type TField (not Nullable<TField>). When a caller explicitly passes null in
        // ParameterView for a non-nullable value-type TField, deterministically reset Value to
        // default(TField) without retaining a stale previous value, while preserving exact
        // null vs default(T) semantics for Nullable<T> and partial parameter updates omitting Value.
        TField? previousValue = Value;
        bool resetNonNullableValueToDefault = IsNonNullableValueField
            && parameters.TryGetValue<object?>(nameof(Value), out object? rawValue)
            && rawValue is null;
        if (resetNonNullableValueToDefault)
        {
            Value = default!;
        }

        try
        {
            Task result = base.SetParametersAsync(parameters);
            if (resetNonNullableValueToDefault)
            {
                Value = default!;
            }

            return result;
        }
        catch
        {
            _hasParentParameter = previousHasParentParameter;
            if (resetNonNullableValueToDefault)
            {
                Value = previousValue;
            }

            throw;
        }
    }

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder) {
        ArgumentNullException.ThrowIfNull(builder);

        // GB-P1 / DW-1253 — surface generator/adopter wiring bugs that omit required parameters or
        // leave them null instead of silently rendering an empty cell or an uninitialized
        // default(TProjection) struct. We cannot construct a valid FieldSlotContext without these
        // values so RenderDefault cannot be invoked either; the only safe fallback is to log and
        // render nothing.
        bool parentMissing = Parent is null || !_hasParentParameter;
        if (parentMissing || Field is null || RenderContext is null) {
            FrontComposerWarningLog.FieldSlotMissingParameters(
                Logger,
                FcDiagnosticIds.HFC2120_ProjectionSlotHostMissingParameter,
                typeof(TProjection),
                typeof(TField),
                parentMissing,
                Field is null,
                RenderContext is null);
            return;
        }

        FieldSlotContext<TProjection, TField> context = new(
            value: Value,
            parent: Parent,
            field: Field,
            renderContext: RenderContext,
            projectionRole: ProjectionRole,
            densityLevel: RenderContext.DensityLevel,
            isReadOnly: RenderContext.IsReadOnly || Field.IsReadOnly,
            isDevMode: RenderContext.IsDevMode,
            renderDefault: RenderDefault);

        ProjectionSlotDescriptor? descriptor = SlotRegistry.Resolve(
            typeof(TProjection),
            ProjectionRole,
            Field.Name);

        // GB-P14 — guard against descriptor type-arity drift (hand-built descriptor whose FieldType
        // is not the host's TField). Without this check the Blazor parameter cast would throw
        // InvalidCastException at OpenComponent time and abort the row render.
        if (descriptor is not null && descriptor.FieldType != typeof(TField)) {
            FrontComposerWarningLog.FieldSlotTypeMismatch(
                Logger,
                FcDiagnosticIds.HFC1039_ProjectionSlotComponentInvalid,
                typeof(TProjection),
                Field.Name,
                descriptor.FieldType,
                typeof(TField));
            descriptor = null;
        }

        if (descriptor is null) {
            // Keep the fragment's sequence numbers inside a region separate from the slot boundary.
            builder.AddContent(4, RenderDefault?.Invoke(context));
            return;
        }

        builder.OpenComponent<FcCustomizationErrorBoundary>(0);
        builder.AddAttribute(1, "ChildContent", (RenderFragment)(slotBuilder => RenderSlot(slotBuilder, descriptor, context)));
        builder.AddAttribute(2, "ErrorContent", (RenderFragment<Exception>)(exception => RenderFailure(exception, descriptor, context)));
        builder.AddComponentReferenceCapture(3, component => _boundary = (FcCustomizationErrorBoundary)component);
        builder.CloseComponent();
    }

    private void RenderSlot(
        RenderTreeBuilder builder,
        ProjectionSlotDescriptor descriptor,
        FieldSlotContext<TProjection, TField> context) {
        builder.OpenComponent(0, descriptor.ComponentType);
        if (Key is not null) {
            builder.SetKey(Key);
        }

        builder.AddAttribute(1, "Context", context);
        builder.CloseComponent();
#if DEBUG
        builder.AddContent(2, (RenderFragment)(annotation => RenderAnnotation(annotation, descriptor, context.Field.Name)));
#endif
    }

#if DEBUG
    private void RenderAnnotation(
        RenderTreeBuilder builder,
        ProjectionSlotDescriptor descriptor,
        string fieldName,
        string? diagnosticId = null)
        => DevModeOverrideAnnotation.Render(
            builder, Services, _annotationInstanceKey, typeof(TProjection), descriptor.ComponentType,
            ProjectionRole, descriptor.Role, CustomizationLevel.Level3, fieldName, diagnosticId, fieldType: typeof(TField));
#endif

    private RenderFragment RenderFailure(
        Exception exception,
        ProjectionSlotDescriptor descriptor,
        FieldSlotContext<TProjection, TField> context)
        => builder => {
            CustomizationDiagnostic diagnostic = CreateDiagnostic(exception, descriptor);
            if (!_publishedFault) {
                // P15 — defensive null-conditional: the RenderFailure lambda is captured by
                // ErrorBoundary and may be invoked after parameter teardown clears Field.
                FrontComposerWarningLog.FieldSlotRenderFailed(
                    Logger,
                    diagnostic.Id,
                    typeof(TProjection),
                    descriptor.ComponentType,
                    ProjectionRole,
                    Field?.Name,
                    exception);
                if (CustomizationDiagnosticPublisher.IsEnabled(Services))
                {
                    CustomizationDiagnosticPublisher.Publish(Services?.GetService<IDiagnosticSink>(), diagnostic);
                }
                _publishedFault = true;
            }

            if (CustomizationDiagnosticPublisher.IsEnabled(Services))
            {
                builder.OpenComponent<FcCustomizationDiagnosticPanel>(0);
                builder.AddAttribute(1, "Diagnostic", diagnostic);
                builder.AddAttribute(2, "CanRetry", true);
                builder.AddAttribute(3, "OnRetry", EventCallback.Factory.Create(this, Recover));
                builder.CloseComponent();
            }

            builder.OpenComponent<FcCustomizationFallbackBoundary>(4);
            builder.AddAttribute(5, "ChildContent", (RenderFragment)(fallback =>
                fallback.AddContent(0, RenderDefault?.Invoke(context))));
            builder.CloseComponent();
#if DEBUG
            builder.AddContent(6, (RenderFragment)(annotation => RenderAnnotation(annotation, descriptor, context.Field.Name, diagnostic.Id)));
#endif
        };

    private void Recover() {
        _publishedFault = false;
        _boundary?.Recover();
    }

    private CustomizationDiagnostic CreateDiagnostic(Exception exception, ProjectionSlotDescriptor descriptor)
        => CustomizationDiagnostic.Create(
            id: FcDiagnosticIds.HFC2115_CustomizationOverrideRenderFault,
            severity: CustomizationDiagnosticSeverity.Warning,
            phase: CustomizationDiagnosticPhase.Runtime,
            level: CustomizationLevel.Level3,
            projectionTypeName: typeof(TProjection).FullName,
            componentTypeName: descriptor.ComponentType.FullName,
            role: ProjectionRole?.ToString(),
            fieldName: Field?.Name,
            what: "A Level 3 field-slot override threw while rendering.",
            expected: "The slot renders without taking down the row, shell, or sibling fields.",
            got: exception.GetType().Name,
            fix: "Fix the slot component markup or companion code, then retry the affected field.",
            fallback: "Generated field rendering remains available through the lower-level path.",
            docsLink: "https://hexalith.github.io/FrontComposer/diagnostics/HFC2115",
            properties: new Dictionary<string, string> {
                ["exceptionType"] = exception.GetType().Name,
                ["category"] = "RenderFault",
            });
}
