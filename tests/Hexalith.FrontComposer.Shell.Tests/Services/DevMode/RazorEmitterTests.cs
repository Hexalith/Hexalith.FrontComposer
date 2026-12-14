using System.Collections.Immutable;
using System.Globalization;

using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.Attributes;
using Hexalith.FrontComposer.Contracts.DevMode;
#if DEBUG
using Hexalith.FrontComposer.Shell.Extensions;
#endif
using Hexalith.FrontComposer.Shell.Services.DevMode;

#if DEBUG
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
#endif
using Microsoft.Extensions.Options;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Services.DevMode;

public sealed class RazorEmitterTests {
    [Theory]
    [InlineData(CustomizationLevel.Level2, "ProjectionViewContext<Counter.Contracts.CounterProjection>", "AddProjectionTemplate")]
    [InlineData(CustomizationLevel.Level3, "FieldSlotContext<Counter.Contracts.CounterProjection, string>", "AddSlotOverride<Counter.Contracts.CounterProjection, string, CounterProjectionNameSlot>")]
    [InlineData(CustomizationLevel.Level4, "ProjectionViewContext<Counter.Contracts.CounterProjection>", "AddViewOverride<Counter.Contracts.CounterProjection")]
    public void EmitStarterTemplate_ProducesLevelSpecificRazorAndRegistrationSnippet(CustomizationLevel level, string contextText, string registrationText) {
        RazorEmitter emitter = new();
        ComponentTreeNode node = CreateNode(level);

        string source = emitter.EmitStarterTemplate(node, level);

        source.ShouldStartWith("// Generated for FrontComposer contract v");
        source.ShouldContain("HFC1049");
        source.ShouldContain("Projection: Counter.Contracts.CounterProjection");
        source.ShouldContain("DescriptorHash: sha256:abc");
        source.ShouldContain(contextText);
        source.ShouldContain(registrationText);
        source.ShouldContain("Generated DataGrid");
        source.ShouldContain($"@* Component tree snapshot:{Environment.NewLine}- counter-grid ({level}){Environment.NewLine}*@");
    }

    [Fact]
    public void EmitStarterTemplate_SuppliedSnapshotVisitor_RendersVisitorOutput()
    {
        const int MaxNodeDepth = 12;
        const int MaxFanOut = 9;
        ComponentTreeNode node = CreateNode(CustomizationLevel.Level2);
        IOptions<FcShellOptions> options = Microsoft.Extensions.Options.Options.Create(new FcShellOptions
        {
            DevMode = new FcShellDevModeOptions { MaxNodeDepth = MaxNodeDepth, MaxFanOut = MaxFanOut },
        });
        IDevModeAnnotationSnapshotTraversal traversal = Substitute.For<IDevModeAnnotationSnapshotTraversal>();
        traversal.When(v => v.Visit(
                node,
                MaxNodeDepth,
                MaxFanOut,
                Arg.Any<Action<int, string, CustomizationLevel>>(),
                Arg.Any<Action<int, string>>(),
                Arg.Any<Action<int, int>>(),
                Arg.Any<Action<int, int>>()))
            .Do(call => call.Arg<Action<int, string, CustomizationLevel>>()(0, "visitor-node", CustomizationLevel.Level2));

#if DEBUG
        IHostEnvironment environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(Environments.Development);
        ServiceCollection services = [];
        services.AddSingleton(options);
        services.AddScoped(_ => traversal);
        services.AddFrontComposerDevMode(environment);
        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();
        IRazorEmitter emitter = scope.ServiceProvider.GetRequiredService<IRazorEmitter>();
#else
        RazorEmitter emitter = new(options, logger: null, snapshotTraversal: traversal);
#endif

        string source = emitter.EmitStarterTemplate(node, CustomizationLevel.Level2);

        source.ShouldContain($"@* Component tree snapshot:{Environment.NewLine}- visitor-node (Level2){Environment.NewLine}*@");
    }

#if DEBUG
    [Fact]
    public void EmitStarterTemplate_LegacyMarkerDependsOnEmitter_ResolvesBothServices()
    {
        IHostEnvironment environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(Environments.Development);
        IDevModeAnnotationSnapshotVisitor marker = Substitute.For<IDevModeAnnotationSnapshotVisitor>();
        IRazorEmitter? emitterSeenByMarker = null;
        bool markerActivated = false;
        ServiceCollection services = [];
        services.AddScoped<IDevModeAnnotationSnapshotVisitor>(provider =>
        {
            markerActivated.ShouldBeFalse();
            markerActivated = true;
            emitterSeenByMarker = provider.GetRequiredService<IRazorEmitter>();
            return marker;
        });
        services.AddFrontComposerDevMode(environment);
        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        IRazorEmitter emitter = scope.ServiceProvider.GetRequiredService<IRazorEmitter>();
        string source = emitter.EmitStarterTemplate(CreateNode(CustomizationLevel.Level2), CustomizationLevel.Level2);

        markerActivated.ShouldBeFalse();
        source.ShouldContain($"@* Component tree snapshot:{Environment.NewLine}- counter-grid (Level2){Environment.NewLine}*@");
        scope.ServiceProvider.GetRequiredService<IDevModeAnnotationSnapshotVisitor>().ShouldBeSameAs(marker);
        emitterSeenByMarker.ShouldBeSameAs(emitter);
    }
#endif

    [Theory]
    [InlineData(CustomizationLevel.Level3)]
    [InlineData(CustomizationLevel.Level4)]
    public void StarterRegistrationUsesDescriptorScopeRatherThanRenderedRole(CustomizationLevel level)
    {
        RazorEmitter emitter = new();
        ComponentTreeNode node = CreateNode(level);
        emitter.EmitStarterTemplate(node, level).ShouldNotContain("role:");

        node = node with { Role = ProjectionRole.DetailRecord };
        string source = emitter.EmitStarterTemplate(node, level);
        source.ShouldContain("role: Hexalith.FrontComposer.Contracts.Attributes.ProjectionRole.DetailRecord");
        source.ShouldNotContain("role: Hexalith.FrontComposer.Contracts.Attributes.ProjectionRole.StatusOverview");
    }

    [Fact]
    public void EmitStarterTemplate_InvalidLevel_ReturnsSafeStub() {
        RazorEmitter emitter = new();

        string source = emitter.EmitStarterTemplate(CreateNode(CustomizationLevel.Level2), CustomizationLevel.Level4);

        source.ShouldContain("Starter template unavailable");
        source.ShouldContain("requested level does not match");
    }

    [Fact]
    public void EmitStarterTemplate_StaleNode_ReturnsSafeStub() {
        RazorEmitter emitter = new();
        ComponentTreeNode node = CreateNode(
            CustomizationLevel.Level3,
            staleReasons: [ComponentTreeStaleReason.DescriptorHashMismatch]);

        string source = emitter.EmitStarterTemplate(node, CustomizationLevel.Level3);

        source.ShouldContain("Starter template unavailable");
        source.ShouldContain("stale metadata");
        source.ShouldContain("DescriptorHashMismatch");
    }

    [Fact]
    public void EmitStarterTemplate_TruncatesDeepAndWideTrees() {
        // P15 — `depth >= MaxNodeDepth` truncates AT the bound. With MaxNodeDepth=2, root (depth 0)
        // and first-level children (depth 1) render; depth 2 (grandchild) hits the truncation
        // sentinel. MaxFanOut=1 caps the first level to one child, so child-b is replaced by the
        // fan-out truncation marker.
        FcShellOptions narrow = new() {
            DevMode = new FcShellDevModeOptions {
                MaxNodeDepth = 2,
                MaxFanOut = 1,
            },
        };
        RazorEmitter emitter = new(Microsoft.Extensions.Options.Options.Create(narrow));
        ComponentTreeNode node = CreateNode(
            CustomizationLevel.Level2,
            children: [
                CreateNode(CustomizationLevel.Level1, annotationKey: "child-a", children: [CreateNode(CustomizationLevel.Level1, annotationKey: "grandchild")]),
                CreateNode(CustomizationLevel.Level1, annotationKey: "child-b"),
            ]);

        string source = emitter.EmitStarterTemplate(node, CustomizationLevel.Level2);

        source.ShouldContain(string.Join(
            Environment.NewLine,
            "@* Component tree snapshot:",
            "- counter-grid (Level2)",
            "  - child-a (Level1)",
            "    - Component tree truncated at MaxNodeDepth=2",
            "  - Component tree fan-out truncated after 1 children",
            "*@"));
        source.ShouldNotContain("child-b");
        source.ShouldNotContain("grandchild");
    }

    [Fact]
    public void Visit_RequestedDepthExceedsSupportedLimit_TruncatesAtSupportedLimit()
    {
        ComponentTreeNode root = CreateNode(CustomizationLevel.Level1, annotationKey: "leaf");
        for (int index = 0; index < 600; index++)
        {
            root = CreateNode(CustomizationLevel.Level1, annotationKey: index.ToString(CultureInfo.InvariantCulture), children: [root]);
        }

        int visited = 0;
        List<(int Depth, int Limit)> depthLimits = [];
        DevModeAnnotationSnapshotVisitor visitor = new();
        visitor.Visit(
            root,
            int.MaxValue,
            maxFanOut: 1,
            (_, _, _) => visited++,
            (_, _) => { },
            (depth, limit) => depthLimits.Add((depth, limit)),
            (_, _) => { });

        visited.ShouldBe(512);
        depthLimits.ShouldHaveSingleItem().ShouldBe((512, 512));
    }

    [Theory]
    [InlineData("shared-child", "shared-child")]
    [InlineData("", "CounterProjection.* @Default")]
    [InlineData("  ", "CounterProjection.* @Default")]
    public void EmitStarterTemplate_RecordsRepeatedChildGraphsWithoutReemittingSubtree(string annotationKey, string expectedLabel) {
        RazorEmitter emitter = new();
        ComponentTreeNode repeated = CreateNode(
            CustomizationLevel.Level1,
            annotationKey: annotationKey,
            children: [CreateNode(CustomizationLevel.Default, annotationKey: "first-child")]) with {
            SourceComponentIdentity = "CounterProjection.*@Default",
        };
        ComponentTreeNode node = CreateNode(
            CustomizationLevel.Level2,
            children: [
                repeated,
                repeated with { Children = [CreateNode(CustomizationLevel.Default, annotationKey: "repeated-child")] },
            ]);

        string source = emitter.EmitStarterTemplate(node, CustomizationLevel.Level2);

        source.ShouldContain(string.Join(
            Environment.NewLine,
            "@* Component tree snapshot:",
            "- counter-grid (Level2)",
            $"  - {expectedLabel} (Level1)",
            "    - first-child (Default)",
            $"  - Component tree reference already emitted: {expectedLabel}",
            "*@"));
        source.ShouldNotContain("repeated-child");
    }

    [Fact]
    public void EmitStarterTemplate_GenericArityProducesDistinctStarterNames() {
        RazorEmitter emitter = new();
        ComponentTreeNode arityOne = CreateNode(
            CustomizationLevel.Level2,
            annotationKey: "generic-one",
            projectionTypeName: "Acme.Domain.Generic`1[[Acme.Domain.Customer]]");
        ComponentTreeNode arityTwo = CreateNode(
            CustomizationLevel.Level2,
            annotationKey: "generic-two",
            projectionTypeName: "Acme.Domain.Generic`2[[Acme.Domain.Customer],[Acme.Domain.Region]]");

        string sourceOne = emitter.EmitStarterTemplate(arityOne, CustomizationLevel.Level2);
        string sourceTwo = emitter.EmitStarterTemplate(arityTwo, CustomizationLevel.Level2);

        sourceOne.ShouldContain("Generic_Arity1_CustomerTemplate");
        sourceTwo.ShouldContain("Generic_Arity2_Customer_RegionTemplate");
        sourceOne.ShouldNotContain("Generic_Arity2_Customer_RegionTemplate");
        sourceTwo.ShouldNotContain("Generic_Arity1_CustomerTemplate");
    }

    private static ComponentTreeNode CreateNode(
        CustomizationLevel level,
        string annotationKey = "counter-grid",
        string projectionTypeName = "Counter.Contracts.CounterProjection",
        ImmutableArray<ComponentTreeNode> children = default,
        ImmutableArray<ComponentTreeStaleReason> staleReasons = default)
        => new(
            AnnotationKey: annotationKey,
            Convention: new ConventionDescriptor("Generated DataGrid", "Generated grid body.", "Use the lowest viable override.", level),
            ContractTypeName: level == CustomizationLevel.Level3 ? "string" : projectionTypeName,
            CurrentLevel: level,
            OriginatingProjectionTypeName: projectionTypeName,
            Role: null,
            FieldAccessor: "Name",
            Children: children,
            RenderEpoch: 42,
            ComponentTreeContractVersion: ComponentTreeContractVersion.Current,
            DescriptorHash: "sha256:abc",
            SourceComponentIdentity: "CounterProjection.Default",
            StaleReasons: staleReasons);
}
