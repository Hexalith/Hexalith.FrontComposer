using System.Collections.Immutable;

using Hexalith.FrontComposer.SourceTools.Emitters;
using Hexalith.FrontComposer.SourceTools.Parsing;
using Hexalith.FrontComposer.SourceTools.Transforms;

using Microsoft.CodeAnalysis.CSharp;

using Shouldly;

namespace Hexalith.FrontComposer.SourceTools.Tests.Emitters;

public sealed class DevModeAnnotationInjectionTests {
    private static readonly EquatableArray<BadgeMappingEntry> EmptyBadges = new(ImmutableArray<BadgeMappingEntry>.Empty);

    [Fact]
    public void ProjectionView_EmitsDebugOnlyDevModeAnnotation() {
        string source = RazorEmitter.Emit(Model(Col("Name", TypeCategory.Text)));

        source.ShouldContain("#if DEBUG");
        source.ShouldContain("IServiceProvider DevModeServices");
        source.ShouldContain("DevModeServices.GetService(typeof(global::Hexalith.FrontComposer.Shell.Services.DevMode.IDevModeOverlayController))");
        source.ShouldContain("FcDevModeAnnotation");
        source.ShouldContain("ComponentTreeNode");
        source.ShouldContain("ComponentTreeContractVersion.Current");
    }

    [Fact]
    public void UnsupportedPlaceholder_EmitsUnsupportedDevModeAnnotationSibling() {
        const string unsupportedType = "System.Collections.Generic.Dictionary<string, string>";
        ColumnModel metadata = Unsupported("Metadata", unsupportedType);
        string source = RazorEmitter.Emit(Model(Col("Name", TypeCategory.Text), metadata));

        source.ShouldContain("FcFieldPlaceholder");
        source.ShouldContain("RenderTemplateDefaultField(__ctx.Parent, \"Metadata\", includeUnsupportedAnnotation: false)");
        source.ShouldContain(": RenderTemplateDefaultField(row, \"Metadata\");");
        source.ShouldContain("bool includeUnsupportedAnnotation = true");
        source.ShouldContain("if (includeUnsupportedAnnotation && DevModeServices.GetService");

        int columnMarker = source.IndexOf("foreach (var __fcColumn in _templateColumnsDescriptor)", StringComparison.Ordinal);
        columnMarker.ShouldBeGreaterThan(source.IndexOf("builder.OpenComponent<FluentDataGrid<", StringComparison.Ordinal));
        string markerSource = source[columnMarker..];
        markerSource.ShouldContain("\"Metadata\" when !HasProjectionSlot(__fcColumn.PropertyName) => \"" + unsupportedType + "\"");
        markerSource.ShouldNotContain("\"Name\" when");
        markerSource.ShouldContain("_ => null,");
        markerSource.ShouldContain("Convention: __fcUnsupportedType is null ?");
        markerSource.ShouldContain("\"Generated grid column.\", \"Use field annotations to configure the column.\"");
        markerSource.ShouldContain("IsUnsupported: __fcUnsupportedType is not null");
        source.ShouldContain("ProjectionSlotRegistry.Resolve(typeof(OrderProjection), (Hexalith.FrontComposer.Contracts.Attributes.ProjectionRole?)null, fieldName) is not null");
        markerSource.ShouldContain("ContractTypeName: __fcUnsupportedType ?? __fcProjectionName");
        markerSource.ShouldContain(".Level3 :");
        markerSource.ShouldContain("\"Use a Level 3 slot override.\"");
        markerSource.ShouldContain("\"CssClass\", \"fc-devmode-unsupported\"");

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        CSharpParseOptions debug = CSharpParseOptions.Default.WithPreprocessorSymbols("DEBUG");
        CSharpSyntaxTree.ParseText(source, debug, cancellationToken: cancellationToken)
            .GetDiagnostics(cancellationToken)
            .ShouldBeEmpty();
    }

    [Fact]
    public void ProjectionViewAnnotatesGridColumnsAndEmptyState()
    {
        ColumnModel prioritized = new("Name", "Name", TypeCategory.Text, null, false, EmptyBadges, priority: 1);
        ColumnModel described = new("Count", "Count", TypeCategory.Numeric, null, false, EmptyBadges, description: "Total items");
        string source = RazorEmitter.Emit(Model(prioritized, described));

        source.ShouldContain("foreach (var __fcColumn in _templateColumnsDescriptor)");
        source.ShouldContain("(__fcColumn.PropertyName is \"Name\" or \"Count\") ? global::Hexalith.FrontComposer.Contracts.DevMode.CustomizationLevel.Level1");
        source.ShouldContain("FieldAccessor: __fcColumn.PropertyName");
        source.ShouldContain("AnnotationKey: \"OrderProjection-empty-state\"");
        source.ShouldContain("AnnotationKey: \"OrderProjection-Count-template-field\"");
        source.ShouldContain("private static global::Microsoft.AspNetCore.Components.RenderFragment RenderTemplateDefaultField(");

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        CSharpParseOptions debug = CSharpParseOptions.Default.WithPreprocessorSymbols("DEBUG");
        CSharpSyntaxTree.ParseText(source, debug, cancellationToken: cancellationToken)
            .GetDiagnostics(cancellationToken)
            .ShouldBeEmpty();
    }

    [Fact]
    public void StatusOverviewAnnotatesTheRenderedStatusAndAggregateCount()
    {
        ColumnModel status = new("Status", "Status", TypeCategory.Enum, null, false,
            new EquatableArray<BadgeMappingEntry>([new BadgeMappingEntry("Active", "Success")]));
        ColumnModel hidden = new("Ignored", "Ignored", TypeCategory.Text, null, false, EmptyBadges, description: "Other property");
        RazorModel model = new("OrderProjection", "TestDomain", "Orders",
            new EquatableArray<ColumnModel>([status, hidden]), ProjectionRenderStrategy.StatusOverview);

        string source = RazorEmitter.Emit(model);

        source.ShouldContain("if (__fcColumn.PropertyName != \"Status\") { continue; }");
        source.ShouldContain("(__fcColumn.PropertyName is \"Status\") ? global::Hexalith.FrontComposer.Contracts.DevMode.CustomizationLevel.Level1");
        source.ShouldContain("AnnotationKey: \"OrderProjection-status-group-count\"");
        source.ShouldContain("Generated count of rows in each status group.");
    }

    [Fact]
    public void DevModeAnnotationInjection_ParsesAsValidCSharp() {
        string source = RazorEmitter.Emit(Model(Col("Name", TypeCategory.Text)));

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        CSharpSyntaxTree.ParseText(source, cancellationToken: cancellationToken)
            .GetDiagnostics(cancellationToken)
            .ShouldBeEmpty();
    }

    private static RazorModel Model(params ColumnModel[] columns)
        => new(
            "OrderProjection",
            "TestDomain",
            "Orders",
            new EquatableArray<ColumnModel>(columns.ToImmutableArray()));

    private static ColumnModel Col(string name, TypeCategory category)
        => new(name, name, category, formatHint: null, isNullable: false, EmptyBadges);

    private static ColumnModel Unsupported(string name, string typeName)
        => new(
            name,
            name,
            TypeCategory.Unsupported,
            formatHint: null,
            isNullable: false,
            EmptyBadges,
            unsupportedTypeFullyQualifiedName: typeName);
}
