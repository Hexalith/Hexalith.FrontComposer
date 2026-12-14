using Bunit;

using Counter.Domain;

using Hexalith.FrontComposer.Contracts.Attributes;
using Hexalith.FrontComposer.Contracts.Diagnostics;
using Hexalith.FrontComposer.Contracts.DevMode;
using Hexalith.FrontComposer.Shell.Services.DevMode;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Components.DevMode;
#if DEBUG
using Hexalith.FrontComposer.Shell.Components.Diagnostics;
#endif
using Hexalith.FrontComposer.Shell.Components.Rendering;
using Hexalith.FrontComposer.Shell.Services;
using Hexalith.FrontComposer.Shell.Services.ProjectionSlots;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;

using NSubstitute;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.FluentUI.AspNetCore.Components;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Components.Rendering;

/// <summary>
/// Story 6-3 GB-P2 — bUnit coverage of <see cref="FcFieldSlotHost{TProjection,TField}"/>:
/// descriptor-resolved render path, RenderDefault fallback path, null-parameter early-return
/// + diagnostic, and FieldType vs typeof(TField) re-validation (GB-P14).
/// </summary>
public sealed class FcFieldSlotHostTests : BunitContext {
    private readonly ListLogger<FcFieldSlotHost<SlotProjection, int>> _logger = new();

    public FcFieldSlotHostTests() {
        _ = Services.AddLogging();
        // P1 / P2 — diagnostic panel injects IStringLocalizer<FcShellResources> and uses
        // Fluent UI primitives. Register localization + Fluent UI services so the panel
        // can render in the test bUnit context.
        IHostEnvironment environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns("Development");
        Services.AddSingleton(environment);
        JSInterop.Mode = JSRuntimeMode.Loose;
        _ = Services.AddFluentUIComponents();
        _ = Services.AddLocalization();
        Services.Replace(ServiceDescriptor.Singleton<ILogger<FcFieldSlotHost<SlotProjection, int>>>(_logger));
    }

    [Fact]
    public void Render_WithRegisteredSlot_RendersSlotComponentAndPassesContext() {
        ProjectionSlotRegistry registry = new(
            NullLogger<ProjectionSlotRegistry>.Instance,
            [new ProjectionSlotDescriptorSource([
                new ProjectionSlotDescriptor(
                    ProjectionType: typeof(SlotProjection),
                    FieldName: "Priority",
                    FieldType: typeof(int),
                    Role: null,
                    ComponentType: typeof(EchoPrioritySlot),
                    ContractVersion: ProjectionSlotContractVersion.Current),
            ])]);
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(registry));

        IRenderedComponent<FcFieldSlotHost<SlotProjection, int>> cut = Render<FcFieldSlotHost<SlotProjection, int>>(parameters => parameters
            .Add(p => p.Parent, new SlotProjection(7, "Bob"))
            .Add(p => p.Value, 7)
            .Add(p => p.Field, NewField("Priority"))
            .Add(p => p.RenderContext, NewRenderContext()));

        cut.Markup.ShouldContain("priority=7");
    }

#if DEBUG
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OverlayInspectsSlotSelectionAndRenderFailure(bool throwsOnRender)
    {
        DevModeOverlayController controller = new();
        Services.AddSingleton<IDevModeOverlayController>(controller);
        ProjectionSlotRegistry registry = new(
            NullLogger<ProjectionSlotRegistry>.Instance,
            [new ProjectionSlotDescriptorSource([
                new ProjectionSlotDescriptor(
                    typeof(SlotProjection), nameof(SlotProjection.Priority), typeof(int), null,
                    throwsOnRender ? typeof(ThrowingPrioritySlot) : typeof(EchoPrioritySlot),
                    ProjectionSlotContractVersion.Current)])]);
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(registry));

        IRenderedComponent<FcFieldSlotHost<SlotProjection, int>> cut = Render<FcFieldSlotHost<SlotProjection, int>>(parameters => parameters
            .Add(p => p.Parent, new SlotProjection(7, "Row content"))
            .Add(p => p.Value, 7)
            .Add(p => p.Field, NewField(nameof(SlotProjection.Priority)))
            .Add(p => p.ProjectionRole, ProjectionRole.DetailRecord)
            .Add(p => p.RenderContext, NewRenderContext())
            .Add(p => p.RenderDefault, _ => builder => builder.AddContent(0, "Generated slot fallback")));

        cut.FindAll(".fc-devmode-annotation").ShouldBeEmpty();
        controller.Toggle();
        cut.WaitForAssertion(() => cut.FindAll(".fc-devmode-annotation").Count.ShouldBe(1));
        cut.Find(".fc-devmode-annotation").Click();

        ComponentTreeNode node = controller.SelectedNode.ShouldNotBeNull();
        node.CurrentLevel.ShouldBe(CustomizationLevel.Level3);
        node.Role.ShouldBeNull();
        node.FieldAccessor.ShouldBe(nameof(SlotProjection.Priority));
        node.HasActiveOverride.ShouldBe(!throwsOnRender);
        node.DiagnosticId.ShouldBe(throwsOnRender ? FcDiagnosticIds.HFC2115_CustomizationOverrideRenderFault : null);
        cut.Markup.ShouldContain(throwsOnRender ? "Generated slot fallback" : "priority=7");

        if (!throwsOnRender)
        {
            cut.Find(".fc-devmode-annotation-host").ParentElement
                .ShouldBeSameAs(cut.Find("[data-priority]").ParentElement);
            using IRenderedComponent<FcFieldSlotHost<SlotProjection, int>> second = Render<FcFieldSlotHost<SlotProjection, int>>(parameters => parameters
                .Add(p => p.Parent, new SlotProjection(8, "Another row"))
                .Add(p => p.Value, 8)
                .Add(p => p.Field, NewField(nameof(SlotProjection.Priority)))
                .Add(p => p.ProjectionRole, ProjectionRole.DetailRecord)
                .Add(p => p.RenderContext, NewRenderContext()));
            second.Find(".fc-devmode-annotation").Click();
            ComponentTreeNode otherNode = controller.SelectedNode.ShouldNotBeNull();
            otherNode.AnnotationKey.ShouldNotBe(node.AnnotationKey);
            otherNode.SourceComponentIdentity.ShouldBe(node.SourceComponentIdentity);
            otherNode.DescriptorHash.ShouldBe(node.DescriptorHash);
            cut.Find(".fc-devmode-annotation").Click();
            controller.SelectedNode.ShouldBe(node);
        }

        controller.Toggle();
        cut.WaitForAssertion(() => cut.FindAll(".fc-devmode-annotation").ShouldBeEmpty());
    }

    [Theory]
    [InlineData(ProjectionRole.DetailRecord, "en-US", "role DetailRecord, field Priority", "default rendering")]
    [InlineData(null, "en-US", "role any, field Priority", "default rendering")]
    [InlineData(null, "fr-FR", "rôle indifférent et le champ Priority", "rendu par défaut")]
    public void Overlay_AmbiguousSlot_ShowsConflictWithoutFieldSlotHost(
        ProjectionRole? registrationRole, string cultureName, string slotLabel, string fallbackLabel)
    {
        using CultureScope culture = new(cultureName);
        DevModeOverlayController controller = new();
        Services.AddSingleton<IDevModeOverlayController>(controller);
        ProjectionSlotRegistry registry = new(
            NullLogger<ProjectionSlotRegistry>.Instance,
            [new ProjectionSlotDescriptorSource([
                NewPrioritySlot<EchoPrioritySlot>(registrationRole),
                NewPrioritySlot<ThrowingPrioritySlot>(registrationRole),
            ])]);
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(registry));

        // Generated views use this lookup to decide whether to mount the slot host.
        registry.Resolve(typeof(SlotProjection), ProjectionRole.DetailRecord, nameof(SlotProjection.Priority)).ShouldBeNull();
        using IRenderedComponent<FcDevModeOverlay> overlay = Render<FcDevModeOverlay>();
        overlay.Markup.ShouldNotContain(FcDiagnosticIds.HFC1040_ProjectionSlotDuplicate);

        controller.Toggle();
        overlay.WaitForAssertion(() =>
        {
            string message = overlay.FindAll(".fc-devmode-slot-conflict").ShouldHaveSingleItem().TextContent;
            message.ShouldContain(FcDiagnosticIds.HFC1040_ProjectionSlotDuplicate);
            message.ShouldContain(typeof(SlotProjection).ToString());
            message.ShouldContain(slotLabel);
            message.ShouldContain(fallbackLabel);
        });

        using IRenderedComponent<FcFieldSlotHost<SlotProjection, int>> field = Render<FcFieldSlotHost<SlotProjection, int>>(parameters => parameters
            .Add(p => p.Parent, new SlotProjection(7, "Row content"))
            .Add(p => p.Value, 7)
            .Add(p => p.Field, NewField(nameof(SlotProjection.Priority)))
            .Add(p => p.ProjectionRole, ProjectionRole.DetailRecord)
            .Add(p => p.RenderContext, NewRenderContext())
            .Add(p => p.RenderDefault, _ => builder => builder.AddContent(0, "Generated slot fallback")));

        field.Markup.ShouldBe("Generated slot fallback");
        ComponentTreeNode node = GeneratedFieldNode(typeof(SlotProjection), ProjectionRole.DetailRecord, nameof(SlotProjection.Priority));
        using IDisposable registration = controller.Register(node);
        controller.Open(node.AnnotationKey).ShouldBeTrue();
        overlay.WaitForAssertion(() =>
            overlay.Find(".fc-devmode-drawer .fc-devmode-slot-conflict").TextContent.ShouldContain(FcDiagnosticIds.HFC1040_ProjectionSlotDuplicate));
        controller.Toggle();
        overlay.WaitForAssertion(() => overlay.Markup.ShouldNotContain(FcDiagnosticIds.HFC1040_ProjectionSlotDuplicate));
    }

    [Fact]
    public void Overlay_AnyRoleConflict_PreservesExactRoleOverride()
    {
        using CultureScope culture = new("en-US");
        DevModeOverlayController controller = new();
        Services.AddSingleton<IDevModeOverlayController>(controller);
        ProjectionSlotRegistry registry = new(
            NullLogger<ProjectionSlotRegistry>.Instance,
            [new ProjectionSlotDescriptorSource([
                NewPrioritySlot<EchoPrioritySlot>(role: null),
                NewPrioritySlot<ThrowingPrioritySlot>(role: null),
                NewPrioritySlot<EchoPrioritySlot>(ProjectionRole.DetailRecord),
            ])]);
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(registry));

        controller.Toggle();
        using IRenderedComponent<FcDevModeOverlay> overlay = Render<FcDevModeOverlay>();
        string message = overlay.FindAll(".fc-devmode-slot-conflict").ShouldHaveSingleItem().TextContent;
        message.ShouldContain(FcDiagnosticIds.HFC1040_ProjectionSlotDuplicate);
        message.ShouldContain($"role any, field {nameof(SlotProjection.Priority)}");

        using IRenderedComponent<FcFieldSlotHost<SlotProjection, int>> field = Render<FcFieldSlotHost<SlotProjection, int>>(parameters => parameters
            .Add(p => p.Parent, new SlotProjection(7, "Row content"))
            .Add(p => p.Value, 7)
            .Add(p => p.Field, NewField(nameof(SlotProjection.Priority)))
            .Add(p => p.ProjectionRole, ProjectionRole.DetailRecord)
            .Add(p => p.RenderContext, NewRenderContext())
            .Add(p => p.RenderDefault, _ => builder => builder.AddContent(0, "Generated slot fallback")));

        field.Markup.ShouldContain("priority=7");
        field.Markup.ShouldNotContain("Generated slot fallback");
        field.Find(".fc-devmode-annotation").Click();
        overlay.WaitForAssertion(() =>
            overlay.Find(".fc-devmode-drawer .fc-devmode-slot-conflict").TextContent.ShouldContain(FcDiagnosticIds.HFC1040_ProjectionSlotDuplicate));
    }

    [Theory]
    [InlineData("Priority\u0001Control", "Priority_Control")]
    [InlineData(null, "~")]
    public void Overlay_UnsafeSlotName_BoundsDisplayAndMatchesRawField(string? registrationField, string displayField)
    {
        using CultureScope culture = new("en-US");
        string fieldName = registrationField ?? new string('x', 300);
        DevModeOverlayController controller = new();
        Services.AddSingleton<IDevModeOverlayController>(controller);
        ProjectionSlotRegistry registry = new(
            NullLogger<ProjectionSlotRegistry>.Instance,
            [new ProjectionSlotDescriptorSource([
                NewPrioritySlot<EchoPrioritySlot>(role: null, fieldName),
                NewPrioritySlot<ThrowingPrioritySlot>(role: null, fieldName),
            ])]);
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(registry));

        controller.Toggle();
        using IRenderedComponent<FcDevModeOverlay> overlay = Render<FcDevModeOverlay>();
        ComponentTreeNode node = GeneratedFieldNode(typeof(SlotProjection), ProjectionRole.DetailRecord, fieldName);
        using IDisposable registration = controller.Register(node);
        controller.Open(node.AnnotationKey).ShouldBeTrue();
        overlay.WaitForAssertion(() =>
        {
            string message = overlay.Find(".fc-devmode-drawer .fc-devmode-slot-conflict").TextContent;
            message.ShouldContain($"field {displayField}.");
            message.ShouldNotContain(fieldName);
        });
    }

    private static ComponentTreeNode GeneratedFieldNode(Type projectionType, ProjectionRole? role, string fieldName)
    {
        string projectionName = projectionType.FullName ?? projectionType.Name;
        return new ComponentTreeNode(
            AnnotationKey: $"{projectionName}:{role}:{fieldName}",
            Convention: new ConventionDescriptor("Generated field", "Generated field rendering.", "Use a field slot.", CustomizationLevel.Level3),
            ContractTypeName: projectionName,
            CurrentLevel: CustomizationLevel.Level3,
            OriginatingProjectionTypeName: projectionName,
            Role: role,
            FieldAccessor: fieldName,
            Children: [],
            RenderEpoch: 0,
            ComponentTreeContractVersion: ComponentTreeContractVersion.Current,
            DescriptorHash: "generated-field",
            SourceComponentIdentity: projectionName);
    }
#endif

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    [InlineData(null)]
    public void Overlay_DirectMount_GatesConflictsByBuildAndEnvironment(string? environmentName)
    {
        Services.RemoveAll<IHostEnvironment>();
        if (environmentName is not null)
        {
            IHostEnvironment environment = Substitute.For<IHostEnvironment>();
            environment.EnvironmentName.Returns(environmentName);
            Services.AddSingleton(environment);
        }

        IDevModeOverlayController controller = Substitute.For<IDevModeOverlayController>();
        controller.IsActive.Returns(true);
        Services.AddSingleton(controller);
        ListLogger<ProjectionSlotRegistry> logger = new();
        ProjectionSlotRegistry registry = new(logger, [new ProjectionSlotDescriptorSource([
            NewPrioritySlot<EchoPrioritySlot>(role: null),
            NewPrioritySlot<ThrowingPrioritySlot>(role: null),
        ])]);
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(registry));

        using IRenderedComponent<FcDevModeOverlay> overlay = Render<FcDevModeOverlay>();
        overlay.Find(".fc-devmode-overlay").ShouldNotBeNull();
        logger.Entries.ShouldHaveSingleItem().Message.ShouldContain(FcDiagnosticIds.HFC1040_ProjectionSlotDuplicate);
#if DEBUG
        registry.Conflicts.ShouldHaveSingleItem();
        overlay.FindAll(".fc-devmode-slot-conflict").Count.ShouldBe(environmentName == "Development" ? 1 : 0);
#else
        registry.Conflicts.ShouldBeEmpty();
        overlay.FindAll(".fc-devmode-slot-conflict").ShouldBeEmpty();
#endif
    }

    private static ProjectionSlotDescriptor NewPrioritySlot<TSlot>(ProjectionRole? role, string fieldName = nameof(SlotProjection.Priority))
        where TSlot : ComponentBase
        => new(typeof(SlotProjection), fieldName, typeof(int), role,
            typeof(TSlot), ProjectionSlotContractVersion.Current);

#if DEBUG
    [Theory]
    [InlineData(typeof(int?), "System.Nullable<System.Int32>")]
    [InlineData(typeof(Dictionary<string, int?[]>), "System.Collections.Generic.Dictionary<System.String, System.Nullable<System.Int32>[]>")]
    public void CopiedSlotStarterUsesTheActualFieldContract(Type fieldType, string expectedType)
    {
        DevModeOverlayController controller = new();
        Services.AddSingleton<IDevModeOverlayController>(controller);
        controller.Toggle();
        IServiceProvider services = Services;
        IRenderedComponent<IComponent> cut = Render(builder => DevModeOverrideAnnotation.Render(
            builder, services, "field", typeof(CounterProjection), typeof(FcDevModeAnnotation),
            role: null, registrationRole: null, CustomizationLevel.Level3, "Count", diagnosticId: null, fieldType));
        cut.Find(".fc-devmode-annotation").Click();

        ComponentTreeNode node = controller.SelectedNode.ShouldNotBeNull();
        node.ContractTypeName.ShouldBe(expectedType);
        string starter = new RazorEmitter().EmitStarterTemplate(node, CustomizationLevel.Level3);
        starter.ShouldContain("FieldSlotContext<Counter.Domain.CounterProjection, " + expectedType + ">");
        starter.ShouldContain("AddSlotOverride<Counter.Domain.CounterProjection, " + expectedType + ", CounterProjectionCountSlot>");
    }
#endif

    [Fact]
    public void Render_NoDescriptor_FallsBackToRenderDefault() {
        const ProjectionRole requestedRole = ProjectionRole.StatusOverview;
#if DEBUG
        ProjectionSlotRegistry registry = new(
            NullLogger<ProjectionSlotRegistry>.Instance,
            [new ProjectionSlotDescriptorSource([
                NewPrioritySlot<EchoPrioritySlot>(ProjectionRole.DetailRecord),
                NewPrioritySlot<ThrowingPrioritySlot>(ProjectionRole.DetailRecord),
            ])]);
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(registry));
        DevModeOverlayController controller = new();
        Services.AddSingleton<IDevModeOverlayController>(controller);
        controller.Toggle();
#else
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(EmptyRegistry()));
#endif

        RenderFragment defaultFragment(FieldSlotContext<SlotProjection, int> ctx) => builder => {
            builder.OpenElement(0, "span");
            builder.AddAttribute(1, "data-default", "true");
            builder.AddContent(2, $"v={ctx.Value}");
            builder.CloseElement();
        };

        IRenderedComponent<FcFieldSlotHost<SlotProjection, int>> cut = Render<FcFieldSlotHost<SlotProjection, int>>(parameters => parameters
            .Add(p => p.Parent, new SlotProjection(3, "Sue"))
            .Add(p => p.Value, 3)
            .Add(p => p.Field, NewField("Priority"))
            .Add(p => p.ProjectionRole, requestedRole)
            .Add(p => p.RenderContext, NewRenderContext())
            .Add(p => p.RenderDefault, defaultFragment));

        cut.Markup.ShouldContain("data-default=\"true\"");
        cut.Markup.ShouldContain("v=3");
#if DEBUG
        using IRenderedComponent<FcDevModeOverlay> overlay = Render<FcDevModeOverlay>();
        overlay.FindAll(".fc-devmode-slot-conflict").ShouldHaveSingleItem();
        ComponentTreeNode[] unrelatedFields =
        [
            GeneratedFieldNode(typeof(SlotProjection), requestedRole, nameof(SlotProjection.Priority)),
            GeneratedFieldNode(typeof(SlotProjection), ProjectionRole.DetailRecord, nameof(SlotProjection.Name)),
            GeneratedFieldNode(typeof(CounterProjection), ProjectionRole.DetailRecord, nameof(SlotProjection.Priority)),
        ];
        foreach (ComponentTreeNode node in unrelatedFields)
        {
            using IDisposable registration = controller.Register(node);
            controller.Open(node.AnnotationKey).ShouldBeTrue();
            overlay.WaitForAssertion(() =>
            {
                overlay.Find(".fc-devmode-drawer").ShouldNotBeNull();
                overlay.Markup.ShouldNotContain(FcDiagnosticIds.HFC1040_ProjectionSlotDuplicate);
            });
        }
#endif
    }

    [Fact]
    public void InterfaceProjectionParentUsesGeneratedFallback()
        => AssertGeneratedFallback<IReadOnlyCollection<int>>(new List<int> { 7 }, nameof(IReadOnlyCollection<int>.Count));

    [Fact]
    public void AbstractProjectionParentUsesGeneratedFallback()
        => AssertGeneratedFallback<System.Text.Encoding>(System.Text.Encoding.UTF8, nameof(System.Text.Encoding.CodePage));

    [Fact]
    public void NullDefaultFragmentRendersNothing()
    {
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(EmptyRegistry()));

        int renderCount = 0;
        RenderFragment DefaultFragment(FieldSlotContext<SlotProjection, int> _)
        {
            renderCount++;
            return null!;
        }

        IRenderedComponent<FcFieldSlotHost<SlotProjection, int>> cut = Render<FcFieldSlotHost<SlotProjection, int>>(parameters => parameters
            .Add(p => p.Parent, new SlotProjection(3, "Sue"))
            .Add(p => p.Value, 3)
            .Add(p => p.Field, NewField("Priority"))
            .Add(p => p.RenderContext, NewRenderContext())
            .Add(p => p.RenderDefault, DefaultFragment));

        renderCount.ShouldBe(1);
        cut.Markup.ShouldBeEmpty();
    }

    [Fact]
    public void RoleSwitchIsolatesDefaultAndOverrideBoundaries()
    {
        ProjectionSlotRegistry registry = new(
            NullLogger<ProjectionSlotRegistry>.Instance,
            [new ProjectionSlotDescriptorSource([
                new ProjectionSlotDescriptor(
                    ProjectionType: typeof(SlotProjection),
                    FieldName: nameof(SlotProjection.Priority),
                    FieldType: typeof(int),
                    Role: ProjectionRole.DetailRecord,
                    ComponentType: typeof(EchoPrioritySlot),
                    ContractVersion: ProjectionSlotContractVersion.Current),
            ])]);
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(registry));
        IErrorBoundaryLogger boundaryLogger = Substitute.For<IErrorBoundaryLogger>();
        Services.AddSingleton(boundaryLogger);

        RenderFragment defaultChild = builder =>
        {
            builder.OpenComponent<ThrowingGeneratedFallback>(0);
            builder.CloseComponent();
        };
        RenderFragment<Exception> defaultError = _ => builder => builder.AddContent(0, "Generated field fault");
        RenderFragment DefaultFragment(FieldSlotContext<SlotProjection, int> _) => builder =>
        {
            builder.OpenComponent<ErrorBoundary>(0);
            builder.AddAttribute(1, nameof(ErrorBoundary.ChildContent), defaultChild);
            builder.AddAttribute(2, nameof(ErrorBoundary.ErrorContent), defaultError);
            builder.CloseComponent();
        };

        IRenderedComponent<FcFieldSlotHost<SlotProjection, int>> cut = Render<FcFieldSlotHost<SlotProjection, int>>(parameters => parameters
            .Add(p => p.Parent, new SlotProjection(7, "Bob"))
            .Add(p => p.Value, 7)
            .Add(p => p.Field, NewField(nameof(SlotProjection.Priority)))
            .Add(p => p.RenderContext, NewRenderContext())
            .Add(p => p.ProjectionRole, ProjectionRole.StatusOverview)
            .Add(p => p.RenderDefault, DefaultFragment));

        cut.Markup.ShouldBe("Generated field fault");
        _ = boundaryLogger.ReceivedCalls().ShouldHaveSingleItem();

        cut.Render(parameters => parameters.Add(p => p.ProjectionRole, ProjectionRole.DetailRecord));

        cut.Markup.ShouldContain("priority=7");
        cut.Markup.ShouldNotContain("Generated field fault");

        cut.Render(parameters => parameters.Add(p => p.ProjectionRole, ProjectionRole.StatusOverview));

        cut.Markup.ShouldBe("Generated field fault");
    }

    [Fact]
    public void Render_NullParent_LogsHfc2120_And_RendersNothing() {
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(EmptyRegistry()));

        IRenderedComponent<FcFieldSlotHost<SlotProjection, int>> cut = Render<FcFieldSlotHost<SlotProjection, int>>(parameters => parameters
            .Add(p => p.Parent, null!)
            .Add(p => p.Field, NewField("Priority"))
            .Add(p => p.RenderContext, NewRenderContext()));

        cut.Markup.Trim().ShouldBeEmpty();
        _logger.Entries.ShouldContain(e => e.Level == LogLevel.Warning
            && e.EventId.Id == 5806
            && e.EventId.Name == "FieldSlotMissingParameters"
            && e.Message.Contains("HFC2120")
            && e.Message.Contains("ParentNull=True"));
    }

    [Fact]
    public void OmittedStructParentLogsHfc2120AndRendersNothing()
    {
        ListLogger<FcFieldSlotHost<StructProjection, int>> structLogger = new();
        Services.Replace(ServiceDescriptor.Singleton<ILogger<FcFieldSlotHost<StructProjection, int>>>(structLogger));
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(CreateStructSlotRegistry()));

        bool defaultInvoked = false;
        RenderFragment DefaultFragment(FieldSlotContext<StructProjection, int> _) => builder =>
        {
            defaultInvoked = true;
            builder.AddContent(0, "should-not-render");
        };

        IRenderedComponent<FcFieldSlotHost<StructProjection, int>> cut = Render<FcFieldSlotHost<StructProjection, int>>(parameters => parameters
            .Add(p => p.Value, 7)
            .Add(p => p.Field, NewField(nameof(StructProjection.Priority)))
            .Add(p => p.RenderContext, NewRenderContext())
            .Add(p => p.RenderDefault, DefaultFragment));

        cut.Markup.Trim().ShouldBeEmpty();
        defaultInvoked.ShouldBeFalse();
        structLogger.Entries.ShouldContain(e => e.Level == LogLevel.Warning
            && e.EventId.Id == 5806
            && e.EventId.Name == "FieldSlotMissingParameters"
            && e.Message.Contains("HFC2120")
            && e.Message.Contains("ParentNull=True")
            && e.Message.Contains("FieldNull=False")
            && e.Message.Contains("RenderContextNull=False"));
    }

    [Fact]
    public void ExplicitDefaultStructParentRendersSlotWithoutHfc2120()
    {
        ListLogger<FcFieldSlotHost<StructProjection, int>> structLogger = new();
        Services.Replace(ServiceDescriptor.Singleton<ILogger<FcFieldSlotHost<StructProjection, int>>>(structLogger));
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(CreateStructSlotRegistry()));

        IRenderedComponent<FcFieldSlotHost<StructProjection, int>> cut = Render<FcFieldSlotHost<StructProjection, int>>(parameters => parameters
            .Add(p => p.Parent, default(StructProjection))
            .Add(p => p.Value, 0)
            .Add(p => p.Field, NewField(nameof(StructProjection.Priority)))
            .Add(p => p.RenderContext, NewRenderContext()));

        cut.Markup.ShouldContain("struct-priority=0");
        cut.Markup.ShouldContain("parent-priority=0");
        structLogger.Entries.ShouldBeEmpty();
    }

    [Fact]
    public void ExplicitDefaultStructParentFallsBackToRenderDefaultWithoutHfc2120()
    {
        ListLogger<FcFieldSlotHost<StructProjection, int>> structLogger = new();
        Services.Replace(ServiceDescriptor.Singleton<ILogger<FcFieldSlotHost<StructProjection, int>>>(structLogger));
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(EmptyRegistry()));

        IRenderedComponent<FcFieldSlotHost<StructProjection, int>> cut = Render<FcFieldSlotHost<StructProjection, int>>(parameters => parameters
            .Add(p => p.Parent, default(StructProjection))
            .Add(p => p.Value, 5)
            .Add(p => p.Field, NewField(nameof(StructProjection.Priority)))
            .Add(p => p.RenderContext, NewRenderContext())
            .Add(p => p.RenderDefault, ctx => builder => builder.AddContent(0, $"default={ctx.Value};parent={ctx.Parent.Priority}")));

        cut.Markup.ShouldBe("default=5;parent=0");
        structLogger.Entries.ShouldBeEmpty();
    }

    [Fact]
    public void NonDefaultStructParentSurvivesPartialParameterUpdateWithoutRePassingParent()
    {
        ListLogger<FcFieldSlotHost<StructProjection, int>> structLogger = new();
        Services.Replace(ServiceDescriptor.Singleton<ILogger<FcFieldSlotHost<StructProjection, int>>>(structLogger));
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(CreateStructSlotRegistry()));

        IRenderedComponent<FcFieldSlotHost<StructProjection, int>> cut = Render<FcFieldSlotHost<StructProjection, int>>(parameters => parameters
            .Add(p => p.Parent, new StructProjection(7, "Bob"))
            .Add(p => p.Value, 7)
            .Add(p => p.Field, NewField(nameof(StructProjection.Priority)))
            .Add(p => p.RenderContext, NewRenderContext()));

        cut.Markup.ShouldContain("struct-priority=7");
        cut.Markup.ShouldContain("parent-priority=7");

        cut.Render(parameters => parameters.Add(p => p.Value, 99));

        cut.Markup.ShouldContain("struct-priority=99");
        cut.Markup.ShouldContain("parent-priority=7");
        structLogger.Entries.ShouldBeEmpty();
    }

    [Fact]
    public void OmittedStructParentRecoversWhenParentIsSuppliedOnSubsequentRender()
    {
        ListLogger<FcFieldSlotHost<StructProjection, int>> structLogger = new();
        Services.Replace(ServiceDescriptor.Singleton<ILogger<FcFieldSlotHost<StructProjection, int>>>(structLogger));
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(CreateStructSlotRegistry()));

        IRenderedComponent<FcFieldSlotHost<StructProjection, int>> cut = Render<FcFieldSlotHost<StructProjection, int>>(parameters => parameters
            .Add(p => p.Value, 42)
            .Add(p => p.Field, NewField(nameof(StructProjection.Priority)))
            .Add(p => p.RenderContext, NewRenderContext()));

        cut.Markup.Trim().ShouldBeEmpty();
        structLogger.Entries.Count.ShouldBe(1);
        structLogger.Entries[0].Message.ShouldContain("HFC2120");
        structLogger.Entries[0].Message.ShouldContain("ParentNull=True");

        cut.Render(parameters => parameters.Add(p => p.Parent, new StructProjection(42, "Recovered")));

        cut.Markup.ShouldContain("struct-priority=42");
        cut.Markup.ShouldContain("parent-priority=42");
        structLogger.Entries.Count.ShouldBe(1);
    }

    [Fact]
    public void NullableStructParentWithNullLogsHfc2120AndRendersNothing()
    {
        ListLogger<FcFieldSlotHost<StructProjection?, int>> nullableStructLogger = new();
        Services.Replace(ServiceDescriptor.Singleton<ILogger<FcFieldSlotHost<StructProjection?, int>>>(nullableStructLogger));
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(EmptyRegistry()));

        int renderDefaultCalls = 0;
        RenderFragment DefaultFragment(FieldSlotContext<StructProjection?, int> ctx) => builder =>
        {
            renderDefaultCalls++;
            builder.AddContent(0, $"nullable={ctx.Value};parent={ctx.Parent!.Value.Priority}");
        };

        IRenderedComponent<FcFieldSlotHost<StructProjection?, int>> cut = Render<FcFieldSlotHost<StructProjection?, int>>(parameters => parameters
            .Add(p => p.Parent, null)
            .Add(p => p.Value, 5)
            .Add(p => p.Field, NewField(nameof(StructProjection.Priority)))
            .Add(p => p.RenderContext, NewRenderContext())
            .Add(p => p.RenderDefault, DefaultFragment));

        cut.Markup.Trim().ShouldBeEmpty();
        renderDefaultCalls.ShouldBe(0);
        nullableStructLogger.Entries.Count.ShouldBe(1);
        nullableStructLogger.Entries[0].Message.ShouldContain("HFC2120");
        nullableStructLogger.Entries[0].Message.ShouldContain("ParentNull=True");

        cut.Render(parameters => parameters.Add(p => p.Parent, new StructProjection(5, "Valid")));

        cut.Markup.ShouldBe("nullable=5;parent=5");
        renderDefaultCalls.ShouldBe(1);

        cut.Render(parameters => parameters.Add(p => p.Parent, null));

        cut.Markup.Trim().ShouldBeEmpty();
        renderDefaultCalls.ShouldBe(1);
        nullableStructLogger.Entries.Count.ShouldBe(2);
        nullableStructLogger.Entries[1].Message.ShouldContain("HFC2120");
        nullableStructLogger.Entries[1].Message.ShouldContain("ParentNull=True");
    }

    [Fact]
    public void ReferenceParentTransitioningToNullLogsHfc2120AndRendersNothing()
    {
        ProjectionSlotRegistry registry = new(
            NullLogger<ProjectionSlotRegistry>.Instance,
            [new ProjectionSlotDescriptorSource([
                new ProjectionSlotDescriptor(
                    ProjectionType: typeof(SlotProjection),
                    FieldName: nameof(SlotProjection.Priority),
                    FieldType: typeof(int),
                    Role: null,
                    ComponentType: typeof(EchoPrioritySlot),
                    ContractVersion: ProjectionSlotContractVersion.Current),
            ])]);
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(registry));

        IRenderedComponent<FcFieldSlotHost<SlotProjection, int>> cut = Render<FcFieldSlotHost<SlotProjection, int>>(parameters => parameters
            .Add(p => p.Parent, new SlotProjection(7, "Bob"))
            .Add(p => p.Value, 7)
            .Add(p => p.Field, NewField(nameof(SlotProjection.Priority)))
            .Add(p => p.RenderContext, NewRenderContext()));

        cut.Markup.ShouldContain("priority=7");
        _logger.Entries.ShouldBeEmpty();

        cut.Render(parameters => parameters.Add(p => p.Parent, null!));

        cut.Markup.Trim().ShouldBeEmpty();
        _logger.Entries.ShouldContain(e => e.Level == LogLevel.Warning
            && e.EventId.Id == 5806
            && e.EventId.Name == "FieldSlotMissingParameters"
            && e.Message.Contains("HFC2120")
            && e.Message.Contains("ParentNull=True"));
    }

    [Fact]
    public void ParentComponentOmittingStructParentLogsHfc2120AndRecoversWhenAdded()
    {
        ListLogger<FcFieldSlotHost<StructProjection, int>> structLogger = new();
        Services.Replace(ServiceDescriptor.Singleton<ILogger<FcFieldSlotHost<StructProjection, int>>>(structLogger));
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(CreateStructSlotRegistry()));

        IRenderedComponent<ConditionalStructParentHost> cut = Render<ConditionalStructParentHost>(parameters => parameters
            .Add(p => p.IncludeParent, false)
            .Add(p => p.ParentValue, new StructProjection(11, "Row"))
            .Add(p => p.Field, NewField(nameof(StructProjection.Priority)))
            .Add(p => p.RenderContext, NewRenderContext()));

        cut.Markup.Trim().ShouldBeEmpty();
        structLogger.Entries.ShouldContain(e => e.Level == LogLevel.Warning
            && e.EventId.Id == 5806
            && e.EventId.Name == "FieldSlotMissingParameters"
            && e.Message.Contains("HFC2120")
            && e.Message.Contains("ParentNull=True"));

        cut.Render(parameters => parameters.Add(p => p.IncludeParent, true));

        cut.Markup.ShouldContain("struct-priority=11");
        cut.Markup.ShouldContain("parent-priority=11");
        structLogger.Entries.Count.ShouldBe(1);
    }

    [Fact]
    public void ExplicitNullBoxedStructParentLogsHfc2120AndRendersNothing()
    {
        ListLogger<FcFieldSlotHost<StructProjection, int>> structLogger = new();
        Services.Replace(ServiceDescriptor.Singleton<ILogger<FcFieldSlotHost<StructProjection, int>>>(structLogger));
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(CreateStructSlotRegistry()));

        IRenderedComponent<ConditionalStructParentHost> cut = Render<ConditionalStructParentHost>(parameters => parameters
            .Add(p => p.IncludeParent, true)
            .Add(p => p.PassBoxedNullParent, false)
            .Add(p => p.ParentValue, new StructProjection(11, "Row"))
            .Add(p => p.Field, NewField(nameof(StructProjection.Priority)))
            .Add(p => p.RenderContext, NewRenderContext()));

        cut.Markup.ShouldContain("struct-priority=11");
        structLogger.Entries.ShouldBeEmpty();

        cut.Render(parameters => parameters.Add(p => p.PassBoxedNullParent, true));

        cut.Markup.Trim().ShouldBeEmpty();
        structLogger.Entries.ShouldContain(e => e.Level == LogLevel.Warning
            && e.EventId.Id == 5806
            && e.EventId.Name == "FieldSlotMissingParameters"
            && e.Message.Contains("HFC2120")
            && e.Message.Contains("ParentNull=True"));
    }

    [Fact]
    public void Render_NullField_LogsHfc2120_And_RendersNothing() {
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(EmptyRegistry()));

        IRenderedComponent<FcFieldSlotHost<SlotProjection, int>> cut = Render<FcFieldSlotHost<SlotProjection, int>>(parameters => parameters
            .Add(p => p.Parent, new SlotProjection(1, "x"))
            .Add(p => p.Field, null!)
            .Add(p => p.RenderContext, NewRenderContext()));

        cut.Markup.Trim().ShouldBeEmpty();
        _logger.Entries.ShouldContain(e => e.Level == LogLevel.Warning
            && e.EventId.Id == 5806
            && e.EventId.Name == "FieldSlotMissingParameters"
            && e.Message.Contains("HFC2120")
            && e.Message.Contains("FieldNull=True"));
    }

    [Fact]
    public void Render_DescriptorFieldTypeMismatch_LogsHfc1039_And_FallsBackToRenderDefault() {
        ProjectionSlotRegistry registry = new(
            NullLogger<ProjectionSlotRegistry>.Instance,
            [new ProjectionSlotDescriptorSource([
                // Descriptor declares FieldType=string, but the host's TField is int.
                // Hand-built to simulate generator drift; AddSlotOverride users cannot reach this.
                new ProjectionSlotDescriptor(
                    ProjectionType: typeof(SlotProjection),
                    FieldName: "Priority",
                    FieldType: typeof(string),
                    Role: null,
                    ComponentType: typeof(StringContextSlot),
                    ContractVersion: ProjectionSlotContractVersion.Current),
            ])]);
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(registry));

        bool defaultInvoked = false;
        RenderFragment defaultFragment(FieldSlotContext<SlotProjection, int> _) => builder => {
            defaultInvoked = true;
            builder.OpenElement(0, "span");
            builder.AddAttribute(1, "data-fallback", "true");
            builder.CloseElement();
        };

        IRenderedComponent<FcFieldSlotHost<SlotProjection, int>> cut = Render<FcFieldSlotHost<SlotProjection, int>>(parameters => parameters
            .Add(p => p.Parent, new SlotProjection(2, "y"))
            .Add(p => p.Value, 2)
            .Add(p => p.Field, NewField("Priority"))
            .Add(p => p.RenderContext, NewRenderContext())
            .Add(p => p.RenderDefault, defaultFragment));

        defaultInvoked.ShouldBeTrue();
        cut.Markup.ShouldContain("data-fallback=\"true\"");
        _logger.Entries.ShouldContain(e => e.Level == LogLevel.Warning && e.Message.Contains("HFC1039"));
    }

    [Fact]
    public void NullableValueTypeFieldPreservesNullDefaultAndNonDefaultValuesInCustomSlot()
    {
        ListLogger<FcFieldSlotHost<NullableFieldProjection, int?>> nullableLogger = new();
        Services.Replace(ServiceDescriptor.Singleton<ILogger<FcFieldSlotHost<NullableFieldProjection, int?>>>(nullableLogger));
        ProjectionSlotRegistry registry = new(
            NullLogger<ProjectionSlotRegistry>.Instance,
            [new ProjectionSlotDescriptorSource([
                new ProjectionSlotDescriptor(
                    ProjectionType: typeof(NullableFieldProjection),
                    FieldName: nameof(NullableFieldProjection.OptionalPriority),
                    FieldType: typeof(int?),
                    Role: null,
                    ComponentType: typeof(EchoNullablePrioritySlot),
                    ContractVersion: ProjectionSlotContractVersion.Current),
            ])]);
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(registry));

        FieldDescriptor field = NewNullableField(nameof(NullableFieldProjection.OptionalPriority), "System.Nullable`1[[System.Int32]]");
        RenderContext renderContext = NewRenderContext();

        using IRenderedComponent<FcFieldSlotHost<NullableFieldProjection, int?>> initialNull =
            Render<FcFieldSlotHost<NullableFieldProjection, int?>>(parameters => parameters
                .Add(p => p.Parent, new NullableFieldProjection(null, null))
                .Add(p => p.Value, null)
                .Add(p => p.Field, field)
                .Add(p => p.RenderContext, renderContext));
        initialNull.Markup.ShouldContain("hasValue=False;value=null");

        using IRenderedComponent<FcFieldSlotHost<NullableFieldProjection, int?>> initialZero =
            Render<FcFieldSlotHost<NullableFieldProjection, int?>>(parameters => parameters
                .Add(p => p.Parent, new NullableFieldProjection(0, null))
                .Add(p => p.Value, 0)
                .Add(p => p.Field, field)
                .Add(p => p.RenderContext, renderContext));
        initialZero.Markup.ShouldContain("hasValue=True;value=0");

        IRenderedComponent<FcFieldSlotHost<NullableFieldProjection, int?>> cut =
            Render<FcFieldSlotHost<NullableFieldProjection, int?>>(parameters => parameters
                .Add(p => p.Parent, new NullableFieldProjection(42, null))
                .Add(p => p.Value, 42)
                .Add(p => p.Field, field)
                .Add(p => p.RenderContext, renderContext));
        cut.Markup.ShouldContain("hasValue=True;value=42");

        cut.Render(parameters => parameters.Add(p => p.Value, null));
        cut.Markup.ShouldContain("hasValue=False;value=null");

        cut.Render(parameters => parameters.Add(p => p.Value, 0));
        cut.Markup.ShouldContain("hasValue=True;value=0");

        nullableLogger.Entries.ShouldBeEmpty();
    }

    [Fact]
    public void NullableValueTypeFieldPreservesNullDefaultAndNonDefaultValuesInRenderDefault()
    {
        ListLogger<FcFieldSlotHost<NullableFieldProjection, int?>> nullableLogger = new();
        Services.Replace(ServiceDescriptor.Singleton<ILogger<FcFieldSlotHost<NullableFieldProjection, int?>>>(nullableLogger));
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(EmptyRegistry()));

        RenderFragment DefaultFragment(FieldSlotContext<NullableFieldProjection, int?> ctx) => builder =>
            builder.AddContent(0, ctx.Value.HasValue ? $"hasValue=True;value={ctx.Value.Value}" : "hasValue=False;value=null");

        IRenderedComponent<FcFieldSlotHost<NullableFieldProjection, int?>> cut =
            Render<FcFieldSlotHost<NullableFieldProjection, int?>>(parameters => parameters
                .Add(p => p.Parent, new NullableFieldProjection(42, null))
                .Add(p => p.Value, 42)
                .Add(p => p.Field, NewNullableField(nameof(NullableFieldProjection.OptionalPriority), "System.Nullable`1[[System.Int32]]"))
                .Add(p => p.RenderContext, NewRenderContext())
                .Add(p => p.RenderDefault, DefaultFragment));

        cut.Markup.ShouldBe("hasValue=True;value=42");

        cut.Render(parameters => parameters.Add(p => p.Value, null));
        cut.Markup.ShouldBe("hasValue=False;value=null");

        cut.Render(parameters => parameters.Add(p => p.Value, 0));
        cut.Markup.ShouldBe("hasValue=True;value=0");

        nullableLogger.Entries.ShouldBeEmpty();
    }

    [Fact]
    public void NullableDateTimeOffsetFieldDistinguishesNullAndDefaultTimestamp()
    {
        ListLogger<FcFieldSlotHost<NullableFieldProjection, DateTimeOffset?>> timestampLogger = new();
        Services.Replace(ServiceDescriptor.Singleton<ILogger<FcFieldSlotHost<NullableFieldProjection, DateTimeOffset?>>>(timestampLogger));
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(EmptyRegistry()));

        DateTimeOffset nonDefaultTimestamp = new(2026, 12, 13, 12, 30, 0, TimeSpan.Zero);
        RenderFragment DefaultFragment(FieldSlotContext<NullableFieldProjection, DateTimeOffset?> ctx) => builder =>
            builder.AddContent(0, ctx.Value.HasValue ? $"hasValue=True;ticks={ctx.Value.Value.UtcTicks}" : "hasValue=False;ticks=null");

        IRenderedComponent<FcFieldSlotHost<NullableFieldProjection, DateTimeOffset?>> cut =
            Render<FcFieldSlotHost<NullableFieldProjection, DateTimeOffset?>>(parameters => parameters
                .Add(p => p.Parent, new NullableFieldProjection(null, nonDefaultTimestamp))
                .Add(p => p.Value, nonDefaultTimestamp)
                .Add(p => p.Field, NewNullableField(nameof(NullableFieldProjection.OptionalTimestamp), "System.Nullable`1[[System.DateTimeOffset]]"))
                .Add(p => p.RenderContext, NewRenderContext())
                .Add(p => p.RenderDefault, DefaultFragment));

        cut.Markup.ShouldBe($"hasValue=True;ticks={nonDefaultTimestamp.UtcTicks}");

        cut.Render(parameters => parameters.Add(p => p.Value, null));
        cut.Markup.ShouldBe("hasValue=False;ticks=null");

        cut.Render(parameters => parameters.Add(p => p.Value, default(DateTimeOffset)));
        cut.Markup.ShouldBe("hasValue=True;ticks=0");

        timestampLogger.Entries.ShouldBeEmpty();
    }

    [Fact]
    public void NonNullableValueTypeFieldWithExplicitNullInitialParameterCoercesToDefaultWithoutThrowing()
    {
        ProjectionSlotRegistry registry = new(
            NullLogger<ProjectionSlotRegistry>.Instance,
            [new ProjectionSlotDescriptorSource([
                new ProjectionSlotDescriptor(
                    ProjectionType: typeof(SlotProjection),
                    FieldName: nameof(SlotProjection.Priority),
                    FieldType: typeof(int),
                    Role: null,
                    ComponentType: typeof(EchoPrioritySlot),
                    ContractVersion: ProjectionSlotContractVersion.Current),
            ])]);
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(registry));

        IRenderedComponent<BoxedValueFieldSlotHost<int>> cut = Render<BoxedValueFieldSlotHost<int>>(parameters => parameters
            .Add(p => p.ParentValue, new SlotProjection(7, "Bob"))
            .Add(p => p.BoxedValue, null)
            .Add(p => p.Field, NewField(nameof(SlotProjection.Priority)))
            .Add(p => p.RenderContext, NewRenderContext()));

        cut.Markup.ShouldContain("priority=0");
        _logger.Entries.ShouldBeEmpty();
    }

    [Fact]
    public void NonNullableValueTypeFieldTransitionFromNonDefaultToExplicitNullResetsToDefault()
    {
        ProjectionSlotRegistry registry = new(
            NullLogger<ProjectionSlotRegistry>.Instance,
            [new ProjectionSlotDescriptorSource([
                new ProjectionSlotDescriptor(
                    ProjectionType: typeof(SlotProjection),
                    FieldName: nameof(SlotProjection.Priority),
                    FieldType: typeof(int),
                    Role: null,
                    ComponentType: typeof(EchoPrioritySlot),
                    ContractVersion: ProjectionSlotContractVersion.Current),
            ])]);
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(registry));

        IRenderedComponent<BoxedValueFieldSlotHost<int>> cut = Render<BoxedValueFieldSlotHost<int>>(parameters => parameters
            .Add(p => p.ParentValue, new SlotProjection(42, "Bob"))
            .Add(p => p.BoxedValue, 42)
            .Add(p => p.Field, NewField(nameof(SlotProjection.Priority)))
            .Add(p => p.RenderContext, NewRenderContext()));

        cut.Markup.ShouldContain("priority=42");

        cut.Render(parameters => parameters.Add(p => p.BoxedValue, null));
        cut.Markup.ShouldContain("priority=0");
        cut.Markup.ShouldNotContain("priority=42");

        cut.Render(parameters => parameters.Add(p => p.BoxedValue, 99));
        cut.Markup.ShouldContain("priority=99");
        _logger.Entries.ShouldBeEmpty();
    }

    [Fact]
    public void NonNullableCustomStructFieldTransitionToExplicitNullResetsToDefault()
    {
        ListLogger<FcFieldSlotHost<SlotProjection, ValueFieldAmount>> amountLogger = new();
        Services.Replace(ServiceDescriptor.Singleton<ILogger<FcFieldSlotHost<SlotProjection, ValueFieldAmount>>>(amountLogger));
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(EmptyRegistry()));

        RenderFragment DefaultFragment(FieldSlotContext<SlotProjection, ValueFieldAmount> ctx) => builder =>
            builder.AddContent(0, $"amount={ctx.Value.Units};code={ctx.Value.Currency ?? "null"}");

        IRenderedComponent<BoxedValueFieldSlotHost<ValueFieldAmount>> cut = Render<BoxedValueFieldSlotHost<ValueFieldAmount>>(parameters => parameters
            .Add(p => p.ParentValue, new SlotProjection(1, "Bob"))
            .Add(p => p.BoxedValue, new ValueFieldAmount(25m, "USD"))
            .Add(p => p.Field, new FieldDescriptor(Name: "Amount", TypeName: typeof(ValueFieldAmount).FullName!, IsNullable: false, DisplayName: "Amount", Order: 0))
            .Add(p => p.RenderContext, NewRenderContext())
            .Add(p => p.RenderDefault, DefaultFragment));

        cut.Markup.ShouldBe("amount=25;code=USD");

        cut.Render(parameters => parameters.Add(p => p.BoxedValue, null));
        cut.Markup.ShouldBe("amount=0;code=null");
        amountLogger.Entries.ShouldBeEmpty();
    }

    [Fact]
    public void NonNullableValueTypeFieldWithDefaultZeroRendersNormally()
    {
        ProjectionSlotRegistry registry = new(
            NullLogger<ProjectionSlotRegistry>.Instance,
            [new ProjectionSlotDescriptorSource([
                new ProjectionSlotDescriptor(
                    ProjectionType: typeof(SlotProjection),
                    FieldName: nameof(SlotProjection.Priority),
                    FieldType: typeof(int),
                    Role: null,
                    ComponentType: typeof(EchoPrioritySlot),
                    ContractVersion: ProjectionSlotContractVersion.Current),
            ])]);
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(registry));

        IRenderedComponent<FcFieldSlotHost<SlotProjection, int>> cut = Render<FcFieldSlotHost<SlotProjection, int>>(parameters => parameters
            .Add(p => p.Parent, new SlotProjection(0, "Zero"))
            .Add(p => p.Value, 0)
            .Add(p => p.Field, NewField(nameof(SlotProjection.Priority)))
            .Add(p => p.RenderContext, NewRenderContext()));

        cut.Markup.ShouldContain("priority=0");
        _logger.Entries.ShouldBeEmpty();
    }

    [Fact]
    public void NonNullableValueTypeFieldPreservesExistingValueOnPartialParameterUpdate()
    {
        ProjectionSlotRegistry registry = new(
            NullLogger<ProjectionSlotRegistry>.Instance,
            [new ProjectionSlotDescriptorSource([
                new ProjectionSlotDescriptor(
                    ProjectionType: typeof(SlotProjection),
                    FieldName: nameof(SlotProjection.Priority),
                    FieldType: typeof(int),
                    Role: null,
                    ComponentType: typeof(EchoPrioritySlot),
                    ContractVersion: ProjectionSlotContractVersion.Current),
            ])]);
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(registry));

        IRenderedComponent<FcFieldSlotHost<SlotProjection, int>> cut = Render<FcFieldSlotHost<SlotProjection, int>>(parameters => parameters
            .Add(p => p.Parent, new SlotProjection(42, "Initial"))
            .Add(p => p.Value, 42)
            .Add(p => p.Field, NewField(nameof(SlotProjection.Priority)))
            .Add(p => p.RenderContext, NewRenderContext()));

        cut.Markup.ShouldContain("priority=42");

        cut.Render(parameters => parameters.Add(p => p.Parent, new SlotProjection(99, "Updated")));

        cut.Markup.ShouldContain("priority=42");
        _logger.Entries.ShouldBeEmpty();
    }

    [Fact]
    public void NullableFieldHostWithNonNullableSlotDescriptorLogsHfc1039AndFallsBackToRenderDefault()
    {
        ListLogger<FcFieldSlotHost<NullableFieldProjection, int?>> nullableLogger = new();
        Services.Replace(ServiceDescriptor.Singleton<ILogger<FcFieldSlotHost<NullableFieldProjection, int?>>>(nullableLogger));
        ProjectionSlotRegistry registry = new(
            NullLogger<ProjectionSlotRegistry>.Instance,
            [new ProjectionSlotDescriptorSource([
                new ProjectionSlotDescriptor(
                    ProjectionType: typeof(NullableFieldProjection),
                    FieldName: nameof(NullableFieldProjection.OptionalPriority),
                    FieldType: typeof(int),
                    Role: null,
                    ComponentType: typeof(EchoNonNullableForNullableProjectionSlot),
                    ContractVersion: ProjectionSlotContractVersion.Current),
            ])]);
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(registry));

        RenderFragment DefaultFragment(FieldSlotContext<NullableFieldProjection, int?> ctx) => builder =>
            builder.AddContent(0, ctx.Value.HasValue ? $"fallback={ctx.Value.Value}" : "fallback=null");

        IRenderedComponent<FcFieldSlotHost<NullableFieldProjection, int?>> cut =
            Render<FcFieldSlotHost<NullableFieldProjection, int?>>(parameters => parameters
                .Add(p => p.Parent, new NullableFieldProjection(null, null))
                .Add(p => p.Value, null)
                .Add(p => p.Field, NewNullableField(nameof(NullableFieldProjection.OptionalPriority), "System.Nullable`1[[System.Int32]]"))
                .Add(p => p.RenderContext, NewRenderContext())
                .Add(p => p.RenderDefault, DefaultFragment));

        cut.Markup.ShouldBe("fallback=null");
        nullableLogger.Entries.ShouldContain(e => e.Level == LogLevel.Warning
            && e.EventId.Id == 5807
            && e.EventId.Name == "FieldSlotTypeMismatch"
            && e.Message.Contains("HFC1039"));

        cut.Render(parameters => parameters.Add(p => p.Value, 0));
        cut.Markup.ShouldBe("fallback=0");
    }

    [Fact]
    public void NonNullableFieldHostWithNullableSlotDescriptorLogsHfc1039AndFallsBackToRenderDefault()
    {
        ProjectionSlotRegistry registry = new(
            NullLogger<ProjectionSlotRegistry>.Instance,
            [new ProjectionSlotDescriptorSource([
                new ProjectionSlotDescriptor(
                    ProjectionType: typeof(SlotProjection),
                    FieldName: nameof(SlotProjection.Priority),
                    FieldType: typeof(int?),
                    Role: null,
                    ComponentType: typeof(EchoNullableForSlotProjectionSlot),
                    ContractVersion: ProjectionSlotContractVersion.Current),
            ])]);
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(registry));

        IRenderedComponent<FcFieldSlotHost<SlotProjection, int>> cut = Render<FcFieldSlotHost<SlotProjection, int>>(parameters => parameters
            .Add(p => p.Parent, new SlotProjection(7, "Mismatch"))
            .Add(p => p.Value, 7)
            .Add(p => p.Field, NewField(nameof(SlotProjection.Priority)))
            .Add(p => p.RenderContext, NewRenderContext())
            .Add(p => p.RenderDefault, ctx => builder => builder.AddContent(0, $"fallback={ctx.Value}")));

        cut.Markup.ShouldBe("fallback=7");
        _logger.Entries.ShouldContain(e => e.Level == LogLevel.Warning
            && e.EventId.Id == 5807
            && e.EventId.Name == "FieldSlotTypeMismatch"
            && e.Message.Contains("HFC1039"));
    }

    [Fact]
    public async Task ExplicitNullValueRollbackPreservesPreviousValueWhenAnotherParameterFailsBinding()
    {
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(EmptyRegistry()));

        IRenderedComponent<FcFieldSlotHost<SlotProjection, int>> cut = Render<FcFieldSlotHost<SlotProjection, int>>(parameters => parameters
            .Add(p => p.Parent, new SlotProjection(42, "Rollback"))
            .Add(p => p.Value, 42)
            .Add(p => p.Field, NewField(nameof(SlotProjection.Priority)))
            .Add(p => p.RenderContext, NewRenderContext())
            .Add(p => p.RenderDefault, ctx => builder => builder.AddContent(0, $"v={ctx.Value}")));

        cut.Markup.ShouldBe("v=42");

        ParameterView invalidParameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            [nameof(FcFieldSlotHost<SlotProjection, int>.Value)] = null,
            [nameof(FcFieldSlotHost<SlotProjection, int>.Field)] = "not-a-field-descriptor",
        });

        _ = await Should.ThrowAsync<InvalidOperationException>(
            () => cut.InvokeAsync(() => cut.Instance.SetParametersAsync(invalidParameters))).ConfigureAwait(true);

        cut.Instance.Value.ShouldBe(42);
    }

    [Fact]
    public async Task Render_ThrowingSlot_IsolatesFault_DoesNotLeakItemPayloadOrException() {
        IErrorBoundaryLogger boundaryLogger = Substitute.For<IErrorBoundaryLogger>();
        Services.AddSingleton(boundaryLogger);
        // P7 — Level 3 redaction adversarial test (mirrors Level 4 pattern). The slot
        // component throws with sensitive-looking text and the parent projection carries a
        // value that must not appear in the diagnostic panel or log output.
        ProjectionSlotRegistry registry = new(
            NullLogger<ProjectionSlotRegistry>.Instance,
            [new ProjectionSlotDescriptorSource([
                new ProjectionSlotDescriptor(
                    ProjectionType: typeof(SlotProjection),
                    FieldName: "Priority",
                    FieldType: typeof(int),
                    Role: null,
                    ComponentType: typeof(ThrowingPrioritySlot),
                    ContractVersion: ProjectionSlotContractVersion.Current),
            ])]);
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(registry));
        InMemoryDiagnosticSink sink = new(capacity: 4);
        Services.AddSingleton<IDiagnosticSink>(sink);

        IRenderedComponent<FcFieldSlotHost<SlotProjection, int>> cut = Render<FcFieldSlotHost<SlotProjection, int>>(parameters => parameters
            .Add(p => p.Parent, new SlotProjection(42, "PayloadValueMustNotLog"))
            .Add(p => p.Value, 42)
            .Add(p => p.Field, NewField("Priority"))
            .Add(p => p.RenderContext, NewRenderContext())
            .Add(p => p.RenderDefault, _ => builder => builder.AddContent(0, "Generated field fallback")));

        cut.Markup.ShouldContain("Generated field fallback");
        // Diagnostic panel renders inside the bounded host.
        AssertDiagnosticVisibility(cut.Markup, FcDiagnosticIds.HFC2115_CustomizationOverrideRenderFault);
        AssertDiagnosticVisibility(cut.Markup, "role=\"alert\"");

        // Log entry redaction.
        var (_, _, Message, Exception) = _logger.Entries
            .Where(e => e.Message.Contains(FcDiagnosticIds.HFC2115_CustomizationOverrideRenderFault))
            .ShouldHaveSingleItem();
        Message.ShouldContain("HFC2115");
        Message.ShouldNotContain("PayloadValueMustNotLog");
        Message.ShouldNotContain("raw slot exception");
        Exception.ShouldBeNull();
        await boundaryLogger.DidNotReceive().LogErrorAsync(Arg.Any<Exception>()).ConfigureAwait(true);

        // Sink event redaction.
#if DEBUG
        DevDiagnosticEvent evt = sink.RecentEvents.ShouldHaveSingleItem();
        evt.Code.ShouldBe(FcDiagnosticIds.HFC2115_CustomizationOverrideRenderFault);
        evt.Message.ShouldContain("What:");
        evt.Message.ShouldContain("Expected:");
        evt.Message.ShouldContain("Got:");
        evt.Message.ShouldContain("Fix:");
        evt.Message.ShouldContain("DocsLink:");
        evt.Message.ShouldNotContain("PayloadValueMustNotLog");
        evt.Message.ShouldNotContain("raw slot exception");

        await cut.InvokeAsync(() => cut.FindComponent<FcCustomizationDiagnosticPanel>().Instance.OnRetry.InvokeAsync()).ConfigureAwait(true);
        _logger.Entries.Count.ShouldBe(2);
        _logger.Entries.ShouldAllBe(warning => warning.Exception == null
            && !warning.Message.Contains("raw slot exception", StringComparison.Ordinal));
        sink.RecentEvents.Count.ShouldBe(2);
        sink.RecentEvents.ShouldAllBe(diagnostic => !diagnostic.Message.Contains("raw slot exception", StringComparison.Ordinal));
        boundaryLogger.ReceivedCalls().ShouldBeEmpty();
#else
        sink.RecentEvents.ShouldBeEmpty();
#endif
    }

    [Fact]
    public void Render_ThrowingSlot_PublishesDiagnosticOnce_OnRepeatedRenders() {
        // P18 — publish-once / no-dup-on-rerender. Repeated parent re-renders within a
        // single fault episode must not flood IDiagnosticSink with duplicate entries.
        ProjectionSlotRegistry registry = new(
            NullLogger<ProjectionSlotRegistry>.Instance,
            [new ProjectionSlotDescriptorSource([
                new ProjectionSlotDescriptor(
                    ProjectionType: typeof(SlotProjection),
                    FieldName: "Priority",
                    FieldType: typeof(int),
                    Role: null,
                    ComponentType: typeof(ThrowingPrioritySlot),
                    ContractVersion: ProjectionSlotContractVersion.Current),
            ])]);
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(registry));
        InMemoryDiagnosticSink sink = new(capacity: 8);
        Services.AddSingleton<IDiagnosticSink>(sink);

        IRenderedComponent<FcFieldSlotHost<SlotProjection, int>> cut = Render<FcFieldSlotHost<SlotProjection, int>>(parameters => parameters
            .Add(p => p.Parent, new SlotProjection(1, "v1"))
            .Add(p => p.Value, 1)
            .Add(p => p.Field, NewField("Priority"))
            .Add(p => p.RenderContext, NewRenderContext()));

        sink.RecentEvents.Count.ShouldBe(ExpectedDiagnosticCount);

        // Repeated re-renders with the same descriptor / context: no fresh diagnostics.
        for (int i = 2; i <= 5; i++) {
            int iteration = i;
            cut.Render(parameters => parameters
                .Add(p => p.Parent, new SlotProjection(iteration, $"v{iteration}"))
                .Add(p => p.Value, iteration)
                .Add(p => p.Field, NewField("Priority"))
                .Add(p => p.RenderContext, NewRenderContext()));
        }

        sink.RecentEvents.Count.ShouldBe(ExpectedDiagnosticCount);
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    [InlineData("Staging")]
    [InlineData(null)]
    public void Render_FieldFault_RetainsGeneratedFieldInEveryEnvironment(string? environmentName)
    {
        Services.RemoveAll<IHostEnvironment>();
        InMemoryDiagnosticSink sink = new(capacity: 4);
        Services.AddSingleton<IDiagnosticSink>(sink);
        if (environmentName is not null)
        {
            IHostEnvironment environment = Substitute.For<IHostEnvironment>();
            environment.EnvironmentName.Returns(environmentName);
            Services.AddSingleton(environment);
        }
        ProjectionSlotRegistry registry = new(NullLogger<ProjectionSlotRegistry>.Instance,
            [new ProjectionSlotDescriptorSource([new ProjectionSlotDescriptor(typeof(SlotProjection), "Priority", typeof(int), null,
                typeof(ThrowingPrioritySlot), ProjectionSlotContractVersion.Current)])]);
        Services.AddSingleton<IProjectionSlotRegistry>(registry);
        IRenderedComponent<FcFieldSlotHost<SlotProjection, int>> cut = Render<FcFieldSlotHost<SlotProjection, int>>(parameters => parameters
            .Add(p => p.Parent, new SlotProjection(42, "SensitivePayloadSentinel"))
            .Add(p => p.Value, 42).Add(p => p.Field, NewField("Priority"))
            .Add(p => p.RenderContext, NewRenderContext())
            .Add(p => p.RenderDefault, context => builder => builder.AddContent(0, "Generated field " + context.Value)));
        cut.Markup.ShouldContain("Generated field 42");
        cut.Markup.ShouldNotContain("SensitivePayloadSentinel");
        cut.Markup.ShouldNotContain("test-tenant");
        cut.Markup.ShouldNotContain("test-user");
        cut.Markup.ShouldNotContain("raw slot exception");
        bool visible = false;
#if DEBUG
        visible = environmentName == "Development";
#endif
        cut.FindAll("[data-fc-diagnostic]").Count.ShouldBe(visible ? 1 : 0);
        sink.RecentEvents.Count.ShouldBe(visible ? 1 : 0);

        cut.Render(parameters => parameters
            .Add(p => p.Value, 84)
            .Add(p => p.RenderDefault, context => builder => builder.AddContent(0, "Refreshed generated field " + context.Value)));

        cut.Markup.ShouldContain("Refreshed generated field 84");
        cut.Markup.ShouldNotContain("Generated field 42");
        cut.Markup.ShouldNotContain("SensitivePayloadSentinel");
        cut.Markup.ShouldNotContain("test-tenant");
        cut.Markup.ShouldNotContain("test-user");
        cut.Markup.ShouldNotContain("raw slot exception");
        cut.FindAll("[data-fc-diagnostic]").Count.ShouldBe(visible ? 1 : 0);
        sink.RecentEvents.Count.ShouldBe(visible ? 1 : 0);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Render_ThrowingGeneratedFallback_IsContainedWithoutRecursiveRecovery(bool childThrows)
    {
        IErrorBoundaryLogger boundaryLogger = Substitute.For<IErrorBoundaryLogger>();
        Services.AddSingleton(boundaryLogger);
        InMemoryDiagnosticSink sink = new(capacity: 8);
        Services.AddSingleton<IDiagnosticSink>(sink);
        ProjectionSlotRegistry registry = new(NullLogger<ProjectionSlotRegistry>.Instance,
            [new ProjectionSlotDescriptorSource([new ProjectionSlotDescriptor(typeof(SlotProjection), "Priority", typeof(int), null,
                typeof(ThrowingPrioritySlot), ProjectionSlotContractVersion.Current)])]);
        Services.AddSingleton<IProjectionSlotRegistry>(registry);
        int attempts = 0;
        RenderFragment<FieldSlotContext<SlotProjection, int>> fallback = _ =>
        {
            attempts++;
            if (!childThrows)
            {
                throw new InvalidOperationException("SensitiveFallbackPayload token stack trace");
            }
            return builder =>
            {
                builder.OpenComponent<ThrowingGeneratedFallback>(0);
                builder.CloseComponent();
            };
        };
        IRenderedComponent<FcFieldSlotHost<SlotProjection, int>> cut = Render<FcFieldSlotHost<SlotProjection, int>>(parameters => parameters
            .Add(p => p.Parent, new SlotProjection(42, "SensitiveRow"))
            .Add(p => p.Value, 42).Add(p => p.Field, NewField("Priority"))
            .Add(p => p.RenderContext, NewRenderContext()).Add(p => p.RenderDefault, fallback));
        cut.Render();
        attempts.ShouldBe(1);
        cut.Markup.ShouldContain("Data could not be loaded.");
        cut.Markup.ShouldNotContain("SensitiveFallbackPayload");
        cut.Markup.ShouldNotContain("SensitiveRow");
        var warning = _logger.Entries.ShouldHaveSingleItem();
        warning.Exception.ShouldBeNull();
        warning.Message.ShouldNotContain("raw slot exception");
        warning.Message.ShouldNotContain("SensitiveFallbackPayload");
        boundaryLogger.ReceivedCalls().ShouldBeEmpty();
        sink.RecentEvents.Count.ShouldBe(ExpectedDiagnosticCount);
        sink.RecentEvents.ShouldAllBe(entry => !entry.Message.Contains("SensitiveFallbackPayload", StringComparison.Ordinal)
            && !entry.Message.Contains("raw slot exception", StringComparison.Ordinal));
    }

    private static int ExpectedDiagnosticCount
    {
        get
        {
#if DEBUG
            return 1;
#else
            return 0;
#endif
        }
    }

    private static void AssertDiagnosticVisibility(string markup, string diagnostic)
    {
#if DEBUG
        markup.ShouldContain(diagnostic);
#else
        markup.ShouldNotContain(diagnostic);
#endif
    }

    private void AssertGeneratedFallback<TProjection>(TProjection parent, string fieldName)
        where TProjection : class
    {
        Services.Replace(ServiceDescriptor.Singleton<IProjectionSlotRegistry>(EmptyRegistry()));

        IRenderedComponent<FcFieldSlotHost<TProjection, int>> cut = Render<FcFieldSlotHost<TProjection, int>>(parameters => parameters
            .Add(p => p.Parent, parent)
            .Add(p => p.Field, NewField(fieldName))
            .Add(p => p.RenderContext, NewRenderContext())
            .Add(p => p.RenderDefault, context => builder =>
            {
                context.Parent.ShouldBeSameAs(parent);
                builder.AddContent(0, "generated fallback");
            }));

        cut.Markup.ShouldBe("generated fallback");
    }

    private static FieldDescriptor NewField(string name)
        => new(Name: name, TypeName: "System.Int32", IsNullable: false, DisplayName: name, Order: 0);

    private static FieldDescriptor NewNullableField(string name, string typeName)
        => new(Name: name, TypeName: typeName, IsNullable: true, DisplayName: name, Order: 0);

    private static RenderContext NewRenderContext()
        => new(TenantId: "test-tenant", UserId: "test-user", Mode: FcRenderMode.Server, DensityLevel: DensityLevel.Comfortable, IsReadOnly: false);

    private static ProjectionSlotRegistry EmptyRegistry()
        => new(NullLogger<ProjectionSlotRegistry>.Instance, []);

    private static ProjectionSlotRegistry CreateStructSlotRegistry()
        => new(
            NullLogger<ProjectionSlotRegistry>.Instance,
            [new ProjectionSlotDescriptorSource([
                new ProjectionSlotDescriptor(
                    ProjectionType: typeof(StructProjection),
                    FieldName: nameof(StructProjection.Priority),
                    FieldType: typeof(int),
                    Role: null,
                    ComponentType: typeof(EchoStructPrioritySlot),
                    ContractVersion: ProjectionSlotContractVersion.Current),
            ])]);

    public sealed record SlotProjection(int Priority, string Name);

    public sealed record NullableFieldProjection(int? OptionalPriority, DateTimeOffset? OptionalTimestamp);

    public readonly record struct ValueFieldAmount(decimal Units, string? Currency);

    public readonly record struct StructProjection(int Priority, string Name);

    public sealed class BoxedValueFieldSlotHost<TField> : ComponentBase
    {
        [Parameter]
        public SlotProjection ParentValue { get; set; } = default!;

        [Parameter]
        public object? BoxedValue { get; set; }

        [Parameter]
        public FieldDescriptor Field { get; set; } = default!;

        [Parameter]
        public RenderContext RenderContext { get; set; } = default!;

        [Parameter]
        public RenderFragment<FieldSlotContext<SlotProjection, TField>>? RenderDefault { get; set; }

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);
            builder.OpenComponent<FcFieldSlotHost<SlotProjection, TField>>(0);
            builder.AddAttribute(1, nameof(FcFieldSlotHost<SlotProjection, TField>.Parent), ParentValue);
            builder.AddAttribute(2, nameof(FcFieldSlotHost<SlotProjection, TField>.Value), BoxedValue);
            builder.AddAttribute(3, nameof(FcFieldSlotHost<SlotProjection, TField>.Field), Field);
            builder.AddAttribute(4, nameof(FcFieldSlotHost<SlotProjection, TField>.RenderContext), RenderContext);
            if (RenderDefault is not null)
            {
                builder.AddAttribute(5, nameof(FcFieldSlotHost<SlotProjection, TField>.RenderDefault), RenderDefault);
            }

            builder.CloseComponent();
        }
    }

    public sealed class EchoNullablePrioritySlot : ComponentBase
    {
        [Parameter]
        public FieldSlotContext<NullableFieldProjection, int?> Context { get; set; } = default!;

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);
            builder.OpenElement(0, "span");
            string valueText = Context.Value.HasValue
                ? $"hasValue=True;value={Context.Value.Value}"
                : "hasValue=False;value=null";
            builder.AddContent(1, valueText);
            builder.CloseElement();
        }
    }

    public sealed class EchoNonNullableForNullableProjectionSlot : ComponentBase
    {
        [Parameter]
        public FieldSlotContext<NullableFieldProjection, int> Context { get; set; } = default!;
    }

    public sealed class EchoNullableForSlotProjectionSlot : ComponentBase
    {
        [Parameter]
        public FieldSlotContext<SlotProjection, int?> Context { get; set; } = default!;
    }

    public sealed class EchoStructPrioritySlot : ComponentBase
    {
        [Parameter]
        public FieldSlotContext<StructProjection, int> Context { get; set; } = default!;

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);
            builder.OpenElement(0, "span");
            builder.AddContent(1, $"struct-priority={Context.Value};parent-priority={Context.Parent.Priority}");
            builder.CloseElement();
        }
    }

    public sealed class ConditionalStructParentHost : ComponentBase
    {
        [Parameter]
        public bool IncludeParent { get; set; }

        [Parameter]
        public bool PassBoxedNullParent { get; set; }

        [Parameter]
        public StructProjection ParentValue { get; set; }

        [Parameter]
        public FieldDescriptor Field { get; set; } = default!;

        [Parameter]
        public RenderContext RenderContext { get; set; } = default!;

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);
            builder.OpenComponent<FcFieldSlotHost<StructProjection, int>>(0);
            if (PassBoxedNullParent)
            {
                builder.AddAttribute(1, nameof(FcFieldSlotHost<StructProjection, int>.Parent), (object?)null);
            }
            else if (IncludeParent)
            {
                builder.AddAttribute(1, nameof(FcFieldSlotHost<StructProjection, int>.Parent), ParentValue);
            }

            builder.AddAttribute(2, nameof(FcFieldSlotHost<StructProjection, int>.Value), ParentValue.Priority);
            builder.AddAttribute(3, nameof(FcFieldSlotHost<StructProjection, int>.Field), Field);
            builder.AddAttribute(4, nameof(FcFieldSlotHost<StructProjection, int>.RenderContext), RenderContext);
            builder.CloseComponent();
        }
    }

    public sealed class EchoPrioritySlot : ComponentBase {
        [Parameter]
        public FieldSlotContext<SlotProjection, int> Context { get; set; } = default!;

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder) {
            ArgumentNullException.ThrowIfNull(builder);
            builder.OpenElement(0, "span");
            builder.AddAttribute(1, "data-priority", Context.Value);
            builder.AddContent(2, $"priority={Context.Value}");
            builder.CloseElement();
        }
    }

    public sealed class StringContextSlot : ComponentBase {
        [Parameter]
        public FieldSlotContext<SlotProjection, string> Context { get; set; } = default!;
    }

    public sealed class ThrowingPrioritySlot : ComponentBase {
        [Parameter]
        public FieldSlotContext<SlotProjection, int> Context { get; set; } = default!;

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
            => throw new InvalidOperationException("raw slot exception");
    }

    private sealed class ListLogger<T> : ILogger<T> {
        public List<(LogLevel Level, EventId EventId, string Message, Exception? Exception)> Entries { get; } = [];

        public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
            => Entries.Add((logLevel, eventId, formatter(state, exception), exception));

        private sealed class NullScope : IDisposable {
            public static readonly NullScope Instance = new();

            public void Dispose() {
            }
        }
    }
}
