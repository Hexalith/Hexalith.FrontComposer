using System.Collections.Immutable;

using Hexalith.FrontComposer.SourceTools.Emitters;
using Hexalith.FrontComposer.SourceTools.Parsing;
using Hexalith.FrontComposer.SourceTools.Transforms;

using Shouldly;

namespace Hexalith.FrontComposer.SourceTools.Tests.Emitters;

/// <summary>
/// Story 4-5 T2 / D1-D7 — generator shape for expand-in-row detail on grid strategies.
/// </summary>
public sealed class RazorEmitterExpandInRowTests {
    private static readonly EquatableArray<BadgeMappingEntry> _emptyBadges =
        new(ImmutableArray<BadgeMappingEntry>.Empty);

    [Fact]
    public void DefaultGridStrategy_EmitsExpandedRowStateWiring() {
        string src = RazorEmitter.Emit(Model(ProjectionRenderStrategy.Default, Col("Id"), Col("Name")));

        src.ShouldContain("_ephemeralViewKey");
        src.ShouldContain("IState<global::Hexalith.FrontComposer.Shell.State.ExpandedRow.ExpandedRowState>");
        src.ShouldContain("ExpandedRowState.StateChanged += OnStateChanged;");
        src.ShouldContain("ExpandedRowState.Value.GetEntry(_ephemeralViewKey)");
    }

    [Fact]
    public void DefaultGridStrategy_EmitsRowClassRowClickAndHiddenBanner() {
        string src = RazorEmitter.Emit(Model(ProjectionRenderStrategy.Default, Col("Id"), Col("Name")));

        src.ShouldContain("\"RowClass\"");
        src.ShouldContain("\"OnRowClick\"");
        src.ShouldContain("HandleRowClickAsync(row.Item)");
        src.ShouldContain("FcExpandedRowHiddenBanner");
        src.ShouldContain("\"IsHiddenByFilter\", _expandedItemHiddenByFilter");
        src.ShouldContain("bool _expandedItemHiddenByFilter = _pagedFilterHidExpanded;");
        src.ShouldContain("\"IsMissing\", _expandedResultSettled && _expandedItemMissing");
    }

    [Fact]
    public void StatusOverviewUsesCurrentSourceAndExplicitStatusPredicateForFilterReason()
    {
        string src = RazorEmitter.Emit(Model(ProjectionRenderStrategy.StatusOverview,
            Col("Id"), Col("Status", TypeCategory.Enum)));

        src.ShouldContain("unfilteredGroupedItems.Any(group => string.Equals(group.StatusKey, _expandedStatusKey, StringComparison.Ordinal))");
        src.ShouldContain("!string.IsNullOrWhiteSpace(_activeStatusFilter)");
        src.ShouldContain("_statusLastCompletedRequestIdentity");
        src.ShouldNotContain("_expandedStatusHiddenByChangedFilter");
    }

    [Fact]
    public void StatusOverviewWithoutEnumUsesDefaultBodyWithoutUnusedStatusFields() {
        string src = RazorEmitter.Emit(Model(
            ProjectionRenderStrategy.StatusOverview,
            Col("Id"),
            Col("Total", TypeCategory.Numeric)));

        src.ShouldNotContain("private string? _statusLastCompletedResultIdentity;");
        src.ShouldNotContain("private string? _statusLastCompletedRequestIdentity;");
        src.ShouldNotContain("private long _statusResultScopeGeneration");
        src.ShouldContain("state.Items.AsQueryable()");
        src.ShouldNotContain("var unfilteredGroupedItems = state.Items");
    }

    [Fact]
    public void ActionQueueStateRuleAloneDoesNotClaimUserFilter()
    {
        string src = RazorEmitter.Emit(Model(ProjectionRenderStrategy.ActionQueue, Col("Id"), Col("Name")));

        src.ShouldContain("bool _expandedItemHiddenByFilter = _pagedFilterHidExpanded;");
        src.ShouldNotContain("state.Items.Any(row => _itemKeyAccessor(row).Equals(_expandedItemKey))");
    }

    [Fact]
    public void DefaultGridStrategy_EmitsExpandTriggerColumn() {
        string src = RazorEmitter.Emit(Model(ProjectionRenderStrategy.Default, Col("Id"), Col("Name")));

        src.ShouldContain("TemplateColumn<OrderProjection>");
        src.ShouldContain("fc-row-action-column");
        src.ShouldContain("fc-expand-button");
        src.ShouldContain("aria-expanded");
        src.ShouldContain("aria-controls");
        src.ShouldContain("_expandPanelId");
        src.ShouldContain("ExpandRowButtonAriaLabelTemplate");
        src.ShouldContain("CollapseRowButtonAriaLabelTemplate");
        src.ShouldContain("ChevronRight");
        src.ShouldContain("WebRenderTreeBuilderExtensions.AddEventStopPropagationAttribute(rb, 8, \"onclick\", true);");
    }

    [Fact]
    public void DefaultGridStrategy_EmitsDetailWrapperAndFactoredDetailBody() {
        string src = RazorEmitter.Emit(Model(
            ProjectionRenderStrategy.Default,
            Col("Id"),
            Col("Name"),
            Col("Status"),
            Col("CreatedAt"),
            Col("Total"),
            Col("Owner"),
            Col("ShippingStreet", group: "Shipping")));

        RenderTreeSequenceRewriterTests.ShouldUseLiteralRenderTreeSequences(src);
        src.ShouldContain("FcExpandInRowDetail");
        src.ShouldContain("\"PanelId\", _expandPanelId");
        src.ShouldContain("\"HasExpanded\", _expandedItem is not null");
        src.ShouldContain("DetailPanelAriaLabel");
        src.ShouldContain("ExpandInRowDetailPanelAriaLabelTemplate");
        // Story 11.21 ASP0006 — the detail body keeps its own sequence scope; the `int seq = 800`
        // counter it used to declare is now the literal that its first emitted frame carries.
        src.ShouldNotContain("int seq = 800;");
        src.ShouldContain("builder.OpenComponent<FluentCard>(802);");
        src.ShouldContain("if (_expandedItem is null) { return; }");
        src.ShouldContain("var entity = _expandedItem;");
        src.ShouldContain("\"Header\", \"Shipping\"");
    }

    [Fact]
    public void DefaultGridStrategy_ExposesDetailAsTemplateSection() {
        string src = RazorEmitter.Emit(Model(ProjectionRenderStrategy.Default, Col("Id"), Col("Name")));

        src.ShouldContain("new global::Hexalith.FrontComposer.Contracts.Rendering.ProjectionTemplateSectionDescriptor(\"Detail\", \"Detail\", \"Detail\")");
        src.ShouldContain("private global::Microsoft.AspNetCore.Components.RenderFragment RenderTemplateDetailSection(System.Collections.Generic.IReadOnlyList<OrderProjection> items)");
        src.ShouldContain("string.Equals(sectionName, \"Detail\", System.StringComparison.Ordinal) ? RenderTemplateDetailSection(__contextItems) : static _ => { }");
    }

    [Fact]
    public void DefaultGridStrategy_EmitsClickToggleAndDisposeCollapseDispatches() {
        string src = RazorEmitter.Emit(Model(ProjectionRenderStrategy.Default, Col("Id"), Col("Name")));

        src.ShouldContain("private System.Threading.Tasks.Task HandleRowClickAsync(OrderProjection row)");
        src.ShouldContain("CollapseRowAction(_ephemeralViewKey)");
        src.ShouldContain("ExpandRowAction(_ephemeralViewKey, key)");
        src.ShouldContain("public async ValueTask DisposeAsync()");
    }

    [Fact]
    public void StatusOverviewStrategy_EmitsExpandTriggerAndDetailWrapper() {
        string src = RazorEmitter.Emit(Model(
            ProjectionRenderStrategy.StatusOverview,
            Col("Id"),
            Col("Status", TypeCategory.Enum),
            Col("Name")));

        RenderTreeSequenceRewriterTests.ShouldUseLiteralRenderTreeSequences(src);
        src.ShouldContain("OrderProjectionStatusOverviewRow");
        src.ShouldContain("HandleStatusOverviewRowClickAsync");
        src.ShouldContain("Status?.ToString(\"D\") ?? \"null\"");
        src.ShouldContain("object key = row.StatusKey;");
        src.ShouldContain("static r => (object)r.StatusKey");
        src.ShouldContain("string.Equals(item.StatusKey, _expandedStatusKey, StringComparison.Ordinal)");
        src.ShouldContain("TemplateColumn<OrderProjectionStatusOverviewRow>");
        src.ShouldContain("aria-controls\", _expandPanelId");
        src.ShouldContain("WebRenderTreeBuilderExtensions.AddEventStopPropagationAttribute(rb, 8, \"onclick\", true);");
        src.ShouldContain("FcExpandInRowDetail");
        src.ShouldContain("_expandedStatusOverviewItem is not null");
        src.ShouldContain("FcStatusOverviewDetails<OrderProjection>");
        src.ShouldContain("\"Items\", _expandedStatusOverviewItem.Items");
        src.ShouldNotContain("g.FirstOrDefault()");
    }

    [Theory]
    [InlineData(ProjectionRenderStrategy.DetailRecord)]
    [InlineData(ProjectionRenderStrategy.Timeline)]
    public void NonGridDetailStrategies_DoNotEmitExpandInRowMachinery(ProjectionRenderStrategy strategy) {
        string src = RazorEmitter.Emit(Model(strategy, Col("Id"), Col("Name"), Col("CreatedAt", TypeCategory.DateTime)));

        src.ShouldNotContain("FcExpandInRowDetail");
        src.ShouldNotContain("ExpandRowAction");
        src.ShouldNotContain("_ephemeralViewKey");
        src.ShouldNotContain("ExpandedRowState");
    }

    private static RazorModel Model(ProjectionRenderStrategy strategy, params ColumnModel[] columns)
        => new(
            "OrderProjection",
            "TestDomain",
            "Orders",
            new EquatableArray<ColumnModel>(ImmutableArray.Create(columns)),
            strategy);

    private static ColumnModel Col(
        string name,
        TypeCategory category = TypeCategory.Text,
        string? group = null)
        => new(name, name, category, null, false, _emptyBadges, fieldGroup: group);
}
