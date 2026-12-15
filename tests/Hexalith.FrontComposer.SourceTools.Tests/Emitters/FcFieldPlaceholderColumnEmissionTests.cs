using System.Collections.Immutable;

using Hexalith.FrontComposer.SourceTools.Emitters;
using Hexalith.FrontComposer.SourceTools.Parsing;
using Hexalith.FrontComposer.SourceTools.Transforms;

using Shouldly;

namespace Hexalith.FrontComposer.SourceTools.Tests.Emitters;

public sealed class FcFieldPlaceholderColumnEmissionTests {
    private static readonly EquatableArray<BadgeMappingEntry> EmptyBadges = new(ImmutableArray<BadgeMappingEntry>.Empty);
    private static readonly EquatableArray<string> NoWhenStates = new(ImmutableArray<string>.Empty);

    [Fact]
    public void UnsupportedColumn_EmitsTemplateColumnWithFieldPlaceholder() {
        string output = RazorEmitter.Emit(Model(Unsupported("Metadata", "System.Collections.Generic.Dictionary<string, string>")));

        output.ShouldContain("TemplateColumn<OrderProjection>");
        output.ShouldContain("FcFieldPlaceholder");
        output.ShouldNotContain("PropertyColumn<OrderProjection, string?>");
    }

    [Fact]
    public void UnsupportedColumn_EmitsFieldNameTypeNameAndDevModeParameters() {
        const string unsupportedType = "System.Collections.Generic.Dictionary<string, string>";
        string output = RazorEmitter.Emit(Model(
            Unsupported("Metadata", unsupportedType),
            Col("Name", "Name", TypeCategory.Text)));

        output.ShouldContain("FieldName\", \"Metadata\"");
        output.ShouldContain($"TypeName\", \"{unsupportedType}\"");
        output.ShouldContain("IsDevMode");
        output.ShouldContain("UnsupportedTypeName = fieldName switch");
        output.ShouldContain($"\"Metadata\" => \"{unsupportedType}\",");
        output.ShouldNotContain("\"Name\" => \"System.String\"");
    }

    [Fact]
    public void UnsupportedColumn_StillEmitsResolvedHeaderTitle() {
        string output = RazorEmitter.Emit(Model(Unsupported(
            "Metadata",
            "System.Collections.Generic.Dictionary<string, string>",
            header: "Integration metadata")));

        output.ShouldContain("Title\", \"Integration metadata \" + FcShellLocalizer[\"UnsupportedColumnHeaderSuffix\"].Value");
    }

    [Fact]
    public void UnsupportedColumnUsesLocalizedDescriptionTooltip() {
        string output = RazorEmitter.Emit(Model(Unsupported("Metadata", "System.Object", description: "Integration details")));

        output.ShouldContain("tooltip = FcShellLocalizer[\"UnsupportedColumnHeaderTooltipTemplate\", \"Integration details\", FcShellLocalizer[\"UnsupportedColumnHeaderSuffix\"].Value]");
        output.ShouldContain("tooltip.ResourceNotFound || tooltip.Value == \"UnsupportedColumnHeaderTooltipTemplate\"");
        output.ShouldContain("\"Integration details\" + \" — \" + FcShellLocalizer[\"UnsupportedColumnHeaderSuffix\"].Value : tooltip.Value");
    }

    [Fact]
    public void AllUnsupportedColumns_DoNotCollapseToEmptyStateOnly() {
        string output = RazorEmitter.Emit(Model(
            Unsupported("Metadata", "System.Collections.Generic.Dictionary<string, string>"),
            Unsupported("Tags", "System.ReadOnlyMemory<byte>")));

        // Story 6-3 + FC-TBL: unsupported values are emitted through every runtime branch that can
        // render a field fallback: template body, template detail slot fallback, template detail
        // non-slot branch, grid cell, and grid detail branch. Only one branch executes at runtime,
        // but each unsupported column contributes five generated fallback paths.
        CountOccurrences(output, "FcFieldPlaceholder").ShouldBe(10);
        output.ShouldContain("FluentDataGrid<OrderProjection>");
    }

    [Fact]
    public void UnsupportedColumn_ParticipatesInColumnPrioritizerDescriptorList() {
        ImmutableArray<ColumnModel>.Builder columns = ImmutableArray.CreateBuilder<ColumnModel>();
        for (int i = 0; i < 15; i++) {
            columns.Add(Col("Name" + i.ToString(System.Globalization.CultureInfo.InvariantCulture), "Name " + i.ToString(System.Globalization.CultureInfo.InvariantCulture), TypeCategory.Text));
        }

        columns.Add(Unsupported("Metadata", "System.Collections.Generic.Dictionary<string, string>"));

        string output = RazorEmitter.Emit(Model(new EquatableArray<ColumnModel>(columns.ToImmutable())));

        output.ShouldContain("new global::Hexalith.FrontComposer.Shell.Components.DataGrid.ColumnDescriptor(\"Metadata\", \"Metadata\", (int?)null)");
    }

    [Fact]
    public void UnsupportedColumn_DoesNotEmitFilterCell() {
        string output = RazorEmitter.Emit(Model(Unsupported("Metadata", "System.Collections.Generic.Dictionary<string, string>")));

        output.ShouldNotContain("FcColumnFilterCell");
        output.ShouldNotContain("SortBy");
    }

    private static RazorModel Model(params ColumnModel[] columns)
        => Model(new EquatableArray<ColumnModel>(columns.ToImmutableArray()));

    private static RazorModel Model(EquatableArray<ColumnModel> columns)
        => new(
            "OrderProjection",
            "TestDomain",
            "Orders",
            columns,
            ProjectionRenderStrategy.Default,
            NoWhenStates);

    private static ColumnModel Unsupported(string name, string typeName, string? header = null, string? description = null)
        => new(
            name,
            header ?? name,
            TypeCategory.Unsupported,
            formatHint: null,
            isNullable: false,
            EmptyBadges,
            description: description,
            unsupportedTypeFullyQualifiedName: typeName);

    private static ColumnModel Col(string name, string header, TypeCategory category)
        => new(name, header, category, formatHint: null, isNullable: false, EmptyBadges);

    private static int CountOccurrences(string source, string needle) {
        int count = 0;
        int pos = 0;
        while ((pos = source.IndexOf(needle, pos, StringComparison.Ordinal)) != -1) {
            count++;
            pos += needle.Length;
        }

        return count;
    }
}
