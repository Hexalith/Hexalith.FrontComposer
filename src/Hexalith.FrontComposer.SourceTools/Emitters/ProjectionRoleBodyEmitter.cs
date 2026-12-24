using System.Globalization;
using System.Text;

using Hexalith.FrontComposer.SourceTools.Parsing;
using Hexalith.FrontComposer.SourceTools.Transforms;

namespace Hexalith.FrontComposer.SourceTools.Emitters;

/// <summary>
/// Story 4-1 T3 / D4 / D5 / ADR-052 — per-role body emitters dispatched from
/// <see cref="RazorEmitter"/> via a switch-expression with throwing default arm.
/// Each <c>Emit{Strategy}Body</c> composes the strategy-specific Data-state
/// rendering inside the view's <c>BuildRenderTree</c>; the shared Loading /
/// Empty shells, subtitle host, and class scaffolding live in
/// <see cref="RazorEmitter"/>.
/// </summary>
/// <remarks>
/// Adding a new strategy requires three coordinated edits: (1) append a member
/// to <see cref="ProjectionRenderStrategy"/>, (2) add a case to the switch in
/// <see cref="RazorEmitter.Emit"/>, (3) add a matching <c>Emit{Name}Body</c>
/// static here. The switch-expression form guarantees the compiler flags any
/// missing dispatch case (ADR-052).
/// </remarks>
public static class ProjectionRoleBodyEmitter {
    internal const string ShellRenderingNamespace = "Hexalith.FrontComposer.Shell.Components.Rendering";
    internal const string ContractsAttributesNamespace = "Hexalith.FrontComposer.Contracts.Attributes";

    /// <summary>
    /// Story 4-1 T3.3 — Default DataGrid body. Mirrors the pre-Story-4-1 Razor
    /// Emitter body: one <see cref="Microsoft.FluentUI.AspNetCore.Components.FluentDataGrid{T}"/>,
    /// one <see cref="Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder"/> per column,
    /// no inline actions, no filter.
    /// </summary>
    public static void EmitDefaultBody(StringBuilder sb, RazorModel model)
    {
        if (sb is null)
        {
            throw new ArgumentNullException(nameof(sb));
        }

        if (model is null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        EmitStandardDataGrid(
            sb,
            model,
            filteredItemsExpression: "state.Items.AsQueryable()",
            emitExpandableRows: true);
    }

    /// <summary>
    /// Story 4-1 T3.4 / D14 / G12 — ActionQueue DataGrid body with inline-action row
    /// cascade + runtime <c>.Where</c> filter over <see cref="RazorModel.WhenStates"/>.
    /// When <c>WhenStates</c> is empty the emission falls through to the default
    /// query-able source. Memoization per D10/C1 uses reference equality on
    /// <c>state.Items</c>. The trailing inline-action <c>TemplateColumn</c>
    /// constructs <c>_rowContext</c> as a per-iteration local (D14 / AC1d / round-4
    /// code-shape invariant) and wraps an empty render fragment in
    /// <c>&lt;CascadingValue Value="_rowContext" IsFixed="true"&gt;</c>; Story 2-2's
    /// inline-command renderer integration will fill that fragment without
    /// touching the emitter.
    /// </summary>
    public static void EmitActionQueueBody(StringBuilder sb, RazorModel model) {
        if (sb is null)
        {
            throw new ArgumentNullException(nameof(sb));
        }

        if (model is null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        string filteredSource = ResolveActionQueueFilteredSource(model);
        string? defaultSortPropertyName = RoleBodyHelpers.ResolveActionQueueSortColumn(model)?.PropertyName;

        _ = sb.AppendLine("        if (!ReferenceEquals(_cachedActionQueueSource, state.Items))");
        _ = sb.AppendLine("        {");
        _ = sb.AppendLine("            _cachedActionQueueSource = state.Items;");
        _ = sb.AppendLine("            _cachedActionQueueItems = " + filteredSource + ".ToList();");
        _ = sb.AppendLine("        }");
        _ = sb.AppendLine();
        _ = sb.AppendLine("        var filteredItems = (_cachedActionQueueItems ?? state.Items).AsQueryable();");
        _ = sb.AppendLine();

        EmitStandardDataGrid(
            sb,
            model,
            filteredItemsExpression: "filteredItems",
            emitRowContextActionColumn: true,
            defaultSortPropertyName: defaultSortPropertyName,
            emitExpandableRows: true);
    }

    private static string ResolveActionQueueFilteredSource(RazorModel model) {
        string? predicate = RoleBodyHelpers.ResolveWhenStateFilterPredicate(model);
        return predicate is null
            ? "state.Items"
            : "state.Items.Where(x => " + predicate + ")";
    }

    /// <summary>
    /// Story 4-1 T3.5 — StatusOverview: group <c>state.Items</c> by the first
    /// status-enum property and render a two-column DataGrid of
    /// (Status, Count) rows, sorted by descending count (stable secondary by
    /// enum member declaration order). Row click dispatches navigation through
    /// <see cref="ShellRenderingNamespace"/><c>.FcProjectionRoutes.StatusFilter</c>
    /// so the URL format stays consumer-replaceable (D11 / H2).
    /// </summary>
    public static void EmitStatusOverviewBody(StringBuilder sb, RazorModel model) {
        if (sb is null)
        {
            throw new ArgumentNullException(nameof(sb));
        }

        if (model is null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        ColumnModel? statusColumn = RoleBodyHelpers.ResolveStatusEnumColumn(model);
        if (statusColumn is null) {
            // D11 fallback — no status enum property → render the Default body.
            EmitDefaultBody(sb, model);
            return;
        }

        string bcRoute = "/" + (model.BoundedContext ?? model.Namespace.Replace('.', '/'));
        string recordTypeName = model.ArtifactName + "StatusOverviewRow";
        string statusProperty = statusColumn.PropertyName;

        _ = sb.AppendLine("        var unfilteredGroupedItems = state.Items");
        _ = sb.AppendLine("            .GroupBy(x => x." + statusProperty + ")");
        _ = sb.AppendLine(
            statusColumn.IsNullable
                ? "            .Select(g => new " + recordTypeName + "(g.Key.HasValue ? (Enum?)(object)g.Key.Value : null, g.Key.HasValue ? HumanizeEnumLabel(g.Key.Value.ToString()) : \"\\u2014\", g.Count(), g.Key.HasValue ? GetEnumSortOrder((Enum?)(object)g.Key.Value) : long.MaxValue, g))"
                : "            .Select(g => new " + recordTypeName + "((Enum?)(object)g.Key, HumanizeEnumLabel(g.Key.ToString()), g.Count(), GetEnumSortOrder((Enum?)(object)g.Key), g))");
        _ = sb.AppendLine("            .OrderByDescending(g => g.Count)");
        _ = sb.AppendLine("            .ThenBy(g => g.SortOrder)");
        _ = sb.AppendLine("            .ToList();");
        _ = sb.AppendLine("        string? _activeStatusFilter = gridSnapshot?.Filters.TryGetValue(\"" + statusProperty + "\", out string? __selectedStatus) == true ? __selectedStatus?.Trim() : null;");
        _ = sb.AppendLine("        var groupedItems = string.IsNullOrWhiteSpace(_activeStatusFilter) ? unfilteredGroupedItems");
        _ = sb.AppendLine("            : unfilteredGroupedItems.Where(group => string.Equals(group.StatusLabel, _activeStatusFilter, StringComparison.OrdinalIgnoreCase)).ToList();");
        _ = sb.AppendLine();
        _ = sb.AppendLine("        // Story 4-5 — resolve expanded-row state for this StatusOverview render pass.");
        _ = sb.AppendLine("        global::Hexalith.FrontComposer.Shell.State.ExpandedRow.ExpandedRowEntry? _expandedEntry = ExpandedRowState.Value.GetEntry(_ephemeralViewKey);");
        _ = sb.AppendLine("        object? _expandedItemKey = _expandedEntry?.ItemKey;");
        _ = sb.AppendLine("        string? _expandedStatusKey = _expandedItemKey as string;");
        _ = sb.AppendLine("        " + recordTypeName + "? _expandedStatusOverviewItem = null;");
        _ = sb.AppendLine("        if (_expandedItemKey is not null)");
        _ = sb.AppendLine("        {");
        _ = sb.AppendLine("            foreach (var __candidate in groupedItems)");
        _ = sb.AppendLine("            {");
        _ = sb.AppendLine("                if (string.Equals(__candidate.StatusKey, _expandedStatusKey, StringComparison.Ordinal))");
        _ = sb.AppendLine("                {");
        _ = sb.AppendLine("                    _expandedStatusOverviewItem = __candidate;");
        _ = sb.AppendLine("                    break;");
        _ = sb.AppendLine("                }");
        _ = sb.AppendLine("            }");
        _ = sb.AppendLine("        }");
        _ = sb.AppendLine("        string _statusResultIdentity = PrimaryCompletedPage()?.Identity.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? state.LastResultCorrelationId ?? \"initial\";");
        _ = sb.AppendLine("        string _statusRequestIdentity = PageRequestIdentity(CurrentGridSnapshot());");
        _ = sb.AppendLine("        if (_statusResultScopeGeneration != LoadedPageState.Value.ScopeGeneration)");
        _ = sb.AppendLine("        {");
        _ = sb.AppendLine("            _statusResultScopeGeneration = LoadedPageState.Value.ScopeGeneration;");
        _ = sb.AppendLine("            _statusLastCompletedResultIdentity = null;");
        _ = sb.AppendLine("            _statusLastCompletedRequestIdentity = null;");
        _ = sb.AppendLine("        }");
        _ = sb.AppendLine("        if (!string.Equals(_statusLastCompletedResultIdentity, _statusResultIdentity, StringComparison.Ordinal))");
        _ = sb.AppendLine("        {");
        _ = sb.AppendLine("            _statusLastCompletedResultIdentity = _statusResultIdentity;");
        _ = sb.AppendLine("            _statusLastCompletedRequestIdentity = _statusRequestIdentity;");
        _ = sb.AppendLine("        }");
        _ = sb.AppendLine("        bool _statusResultSettled = (!LoadedPageState.Value.ActiveRequestIdentityByView.ContainsKey(_viewKey) || PrimaryCompletedPage() is not null)");
        _ = sb.AppendLine("            && string.Equals(_statusLastCompletedRequestIdentity, _statusRequestIdentity, StringComparison.Ordinal);");
        _ = sb.AppendLine("        bool _expandedItemMissing = _expandedStatusKey is not null && _expandedStatusOverviewItem is null;");
        _ = sb.AppendLine("        bool _expandedItemHiddenByFilter = _statusResultSettled && _expandedItemMissing && !string.IsNullOrWhiteSpace(_activeStatusFilter)");
        _ = sb.AppendLine("            && unfilteredGroupedItems.Any(group => string.Equals(group.StatusKey, _expandedStatusKey, StringComparison.Ordinal));");
        _ = sb.AppendLine();
        _ = sb.AppendLine("        builder.OpenComponent<global::Hexalith.FrontComposer.Shell.Components.DataGrid.FcExpandedRowHiddenBanner>(seq++);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"ViewKey\", _viewKey);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"IsHiddenByFilter\", _expandedItemHiddenByFilter);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"IsMissing\", _statusResultSettled && _expandedItemMissing);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"SharedStatusOwner\", true);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"ScopeGeneration\", LoadedPageState.Value.ScopeGeneration);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"ResultSettled\", _statusResultSettled);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"ResultIdentity\", PageRequestIdentity(CurrentGridSnapshot()) + \"|\" + (_expandedItemKey?.ToString() ?? \"none\") + \"|\" + (PrimaryCompletedPage()?.Identity.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? state.LastResultCorrelationId ?? \"initial\"));");
        _ = sb.AppendLine("        builder.CloseComponent();");
        _ = sb.AppendLine("        if (__isFilteredEmpty) { return; }");

        _ = sb.AppendLine("        builder.OpenComponent<FluentDataGrid<" + recordTypeName + ">>(seq++);");
        // Story 4-4 T2.1 / D1 / D20 — Virtualize even at low item count keeps emission shape uniform.
        _ = sb.AppendLine("        builder.SetKey((_density, GridRowHeight));");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"Items\", groupedItems.AsQueryable());");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"Virtualize\", true);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"DisplayMode\", Microsoft.FluentUI.AspNetCore.Components.DataGridDisplayMode.Table);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"Class\", \"fc-projection-grid\");");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"GenerateHeader\", Microsoft.FluentUI.AspNetCore.Components.DataGridGeneratedHeaderType.Sticky);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"ItemSize\", GridRowHeight);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"data-fc-grid-item-size\", GridRowHeight.ToString(System.Globalization.CultureInfo.InvariantCulture));");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"OverscanCount\", 3);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"ItemKey\", (System.Func<" + recordTypeName + ", object>)(static r => (object)r.StatusKey));");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"RowClass\", (System.Func<" + recordTypeName + ", string?>)(row => _expandedItemKey is not null && string.Equals(row.StatusKey, _expandedStatusKey, StringComparison.Ordinal) ? \"fc-row-expanded\" : null));");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"ChildContent\", (RenderFragment)((RenderTreeBuilder b) =>");
        _ = sb.AppendLine("        {");
        _ = sb.AppendLine("            int colSeq = 300;");
        _ = sb.AppendLine();
        string statusHeaderLiteral = "\"" + RoleBodyHelpers.EscapeString(statusColumn.Header) + "\"";
        if (statusColumn.BadgeMappings.Count > 0) {
            // Fluent's PropertyColumn has no ChildContent parameter. Badge cells need a
            // TemplateColumn so the generated StatusOverview can actually render.
            _ = sb.AppendLine("            b.OpenComponent<TemplateColumn<" + recordTypeName + ">>(colSeq++);");
            _ = sb.AppendLine("            b.AddAttribute(colSeq++, \"Title\", " + statusHeaderLiteral + ");");
            EmitStatusOverviewBadgeChildContent(sb, statusColumn, recordTypeName, statusHeaderLiteral);
        }
        else {
            _ = sb.AppendLine("            b.OpenComponent<PropertyColumn<" + recordTypeName + ", string?>>(colSeq++);");
            _ = sb.AppendLine("            b.AddAttribute(colSeq++, \"Title\", " + statusHeaderLiteral + ");");
            _ = sb.AppendLine("            b.AddAttribute(colSeq++, \"Property\", (Expression<Func<" + recordTypeName + ", string?>>)(x => x.StatusLabel));");
        }
        _ = sb.AppendLine("            b.CloseComponent();");
        _ = sb.AppendLine();
        _ = sb.AppendLine("            b.OpenComponent<PropertyColumn<" + recordTypeName + ", string?>>(colSeq++);");
        _ = sb.AppendLine("            b.AddAttribute(colSeq++, \"Title\", \"Count\");");
        _ = sb.AppendLine("            b.AddAttribute(colSeq++, \"Property\", (Expression<Func<" + recordTypeName + ", string?>>)(x => x.Count.ToString(\"N0\", CultureInfo.CurrentCulture)));");
        _ = sb.AppendLine("            b.AddAttribute(colSeq++, \"Class\", \"fc-col-numeric\");");
        _ = sb.AppendLine("            b.CloseComponent();");
        _ = sb.AppendLine();
        EmitStatusOverviewExpandTriggerColumn(sb, recordTypeName);
        _ = sb.AppendLine("        }));");
        _ = sb.AppendLine();
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"OnRowClick\", Microsoft.AspNetCore.Components.EventCallback.Factory.Create<FluentDataGridRow<" + recordTypeName + ">>(this, row =>");
        _ = sb.AppendLine("        {");
        _ = sb.AppendLine("            if (row?.Item?.Status is not Enum status) { return; }");
        _ = sb.AppendLine("            var destination = " + ShellRenderingNamespace + ".FcProjectionRoutes.StatusFilter(\"" + RoleBodyHelpers.EscapeString(bcRoute) + "\", status);");
        _ = sb.AppendLine("            Navigation.NavigateTo(destination);");
        _ = sb.AppendLine("        }));");
        _ = sb.AppendLine("        builder.CloseComponent();");
        _ = sb.AppendLine();
        EmitStatusOverviewDetailPanel(sb, model);
    }

    /// <summary>
    /// Story 4-1 T3.6 — DetailRecord: render a <see cref="Microsoft.FluentUI.AspNetCore.Components.FluentCard"/>
    /// for the first entity in <c>state.Items</c>; primary fields (≤ 6 in declaration order) render
    /// as <c>FluentLabel</c> / <c>FluentText</c> pairs; secondary fields (positions 7+) render inside
    /// a collapsed <c>FluentAccordion</c>. When total supported properties ≤ 6 the accordion is
    /// omitted to avoid empty-accordion DOM noise (D12).
    /// </summary>
    public static void EmitDetailRecordBody(StringBuilder sb, RazorModel model)
        => EmitDetailRecordBody(
            sb,
            model,
            builderName: "builder",
            itemExpression: "state.Items[0]",
            seqStart: 400,
            groupByFieldGroup: true);

    /// <summary>
    /// Story 4-5 T2.2 / D10 — parameterized helper consumed by both Story 4-1's DetailRecord
    /// role body and Story 4-5's expand-in-row host. The defaults (<c>builderName="builder"</c>,
    /// <c>itemExpression="state.Items[0]"</c>, <c>seqStart=400</c>, <c>groupByFieldGroup=true</c>)
    /// produce byte-identical output to the legacy zero-arg overload when no
    /// <c>[ProjectionFieldGroup]</c> annotations are present — protecting Story 4-1's approval
    /// baselines. The 4-5 expand-in-row host calls with <c>itemExpression="_expandedItem"</c>
    /// and <c>seqStart=800</c> to avoid <c>RenderTreeBuilder</c> sequence-number collisions.
    /// </summary>
    public static void EmitDetailRecordBody(
        StringBuilder sb,
        RazorModel model,
        string builderName,
        string itemExpression,
        int seqStart,
        bool groupByFieldGroup) {
        if (sb is null)
        {
            throw new ArgumentNullException(nameof(sb));
        }

        if (model is null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        int primaryCap = 6;
        int supportedCount = model.Columns.Count;
        int primaryCount = Math.Min(primaryCap, supportedCount);
        bool hasSecondary = supportedCount > primaryCap;

        // Detect whether ANY secondary column declares a [ProjectionFieldGroup] annotation.
        // When zero AND groupByFieldGroup is true (the 4-1 default), emit the LEGACY byte-
        // identical single-accordion layout to preserve the 4-1 approval baselines.
        bool anySecondaryGrouped = false;
        if (groupByFieldGroup && hasSecondary) {
            for (int i = primaryCap; i < supportedCount; i++) {
                if (model.Columns[i].FieldGroup is not null) {
                    anySecondaryGrouped = true;
                    break;
                }
            }
        }

        // Bind itemExpression to the "entity" local — the field-emission helpers
        // (EmitDetailField) hardcode "entity" as the item identifier; binding here keeps
        // the helper interface unchanged while letting both call sites pass any item source.
        _ = sb.AppendLine("        var entity = " + itemExpression + ";");
        _ = sb.AppendLine();
        _ = sb.AppendLine("        " + builderName + ".OpenComponent<FluentCard>(seq++);");
        _ = sb.AppendLine("        " + builderName + ".AddAttribute(seq++, \"ChildContent\", (RenderFragment)((RenderTreeBuilder b) =>");
        _ = sb.AppendLine("        {");
        _ = sb.AppendLine("            int fieldSeq = " + seqStart.ToString(System.Globalization.CultureInfo.InvariantCulture) + ";");
        _ = sb.AppendLine();

        for (int i = 0; i < primaryCount; i++) {
            EmitDetailField(sb, model.Columns[i], depth: 3);
        }

        _ = sb.AppendLine("        }));");
        _ = sb.AppendLine("        " + builderName + ".CloseComponent();");

        if (!hasSecondary) {
            return;
        }

        if (!anySecondaryGrouped) {
            // Story 4-1 legacy layout — single FluentAccordionItem, hardcoded sequence numbers
            // 500-503 + secFieldSeq=600. Preserves byte-for-byte parity with 4-1's approval
            // baselines when no [ProjectionFieldGroup] is present (regression gate per D10).
            int legacySecStart = seqStart + 200;
            _ = sb.AppendLine();
            _ = sb.AppendLine("        " + builderName + ".OpenComponent<FluentAccordion>(seq++);");
            _ = sb.AppendLine("        " + builderName + ".AddAttribute(seq++, \"ChildContent\", (RenderFragment)((RenderTreeBuilder b) =>");
            _ = sb.AppendLine("        {");
            _ = sb.AppendLine("            b.OpenComponent<FluentAccordionItem>(" + (seqStart + 100).ToString(System.Globalization.CultureInfo.InvariantCulture) + ");");
            _ = sb.AppendLine("            b.AddAttribute(" + (seqStart + 101).ToString(System.Globalization.CultureInfo.InvariantCulture) + ", \"Expanded\", false);");
            _ = sb.AppendLine("            b.AddAttribute(" + (seqStart + 102).ToString(System.Globalization.CultureInfo.InvariantCulture) + ", \"HeadingLevel\", 3);");
            _ = sb.AppendLine("            b.AddAttribute(" + (seqStart + 103).ToString(System.Globalization.CultureInfo.InvariantCulture) + ", \"ChildContent\", (RenderFragment)((RenderTreeBuilder ib) =>");
            _ = sb.AppendLine("            {");
            _ = sb.AppendLine("                int secFieldSeq = " + legacySecStart.ToString(System.Globalization.CultureInfo.InvariantCulture) + ";");

            for (int i = primaryCap; i < supportedCount; i++) {
                EmitDetailField(sb, model.Columns[i], depth: 4, builderName: "ib", seqName: "secFieldSeq");
            }

            _ = sb.AppendLine("            }));");
            _ = sb.AppendLine("            b.CloseComponent();");
            _ = sb.AppendLine("        }));");
            _ = sb.AppendLine("        " + builderName + ".CloseComponent();");
            return;
        }

        // Story 4-5 D9 / AC5 — grouped emit path. Walk the buckets returned by
        // ResolveFieldGroups; each bucket renders as its own FluentAccordionItem with the
        // group name as Heading (catch-all bucket → FieldGroupCatchAllTitle resource).
        IReadOnlyList<ColumnModel> secondaryColumns = SliceSecondary(model.Columns, primaryCap);
        IReadOnlyList<FieldGroupBucket> buckets = RoleBodyHelpers.ResolveFieldGroups(secondaryColumns);

        int itemSeqCursor = seqStart + 100;
        int innerSeqCursor = seqStart + 200;

        _ = sb.AppendLine();
        _ = sb.AppendLine("        " + builderName + ".OpenComponent<FluentAccordion>(seq++);");
        _ = sb.AppendLine("        " + builderName + ".AddAttribute(seq++, \"ChildContent\", (RenderFragment)((RenderTreeBuilder b) =>");
        _ = sb.AppendLine("        {");

        for (int bi = 0; bi < buckets.Count; bi++) {
            FieldGroupBucket bucket = buckets[bi];
            string headingExpression = bucket.GroupName is null
                ? ColumnEmitter.ShellLocalizerFieldName + "[\"FieldGroupCatchAllTitle\"].Value"
                : "\"" + RoleBodyHelpers.EscapeString(bucket.GroupName) + "\"";

            _ = sb.AppendLine("            b.OpenComponent<FluentAccordionItem>(" + itemSeqCursor++.ToString(System.Globalization.CultureInfo.InvariantCulture) + ");");
            _ = sb.AppendLine("            b.AddAttribute(" + itemSeqCursor++.ToString(System.Globalization.CultureInfo.InvariantCulture) + ", \"Header\", " + headingExpression + ");");
            _ = sb.AppendLine("            b.AddAttribute(" + itemSeqCursor++.ToString(System.Globalization.CultureInfo.InvariantCulture) + ", \"Expanded\", false);");
            _ = sb.AppendLine("            b.AddAttribute(" + itemSeqCursor++.ToString(System.Globalization.CultureInfo.InvariantCulture) + ", \"HeadingLevel\", 3);");
            _ = sb.AppendLine("            b.AddAttribute(" + itemSeqCursor++.ToString(System.Globalization.CultureInfo.InvariantCulture) + ", \"ChildContent\", (RenderFragment)((RenderTreeBuilder ib) =>");
            _ = sb.AppendLine("            {");
            _ = sb.AppendLine("                int secFieldSeq = " + innerSeqCursor.ToString(System.Globalization.CultureInfo.InvariantCulture) + ";");
            innerSeqCursor += 200;

            for (int j = 0; j < bucket.Columns.Count; j++) {
                EmitDetailField(sb, bucket.Columns[j], depth: 4, builderName: "ib", seqName: "secFieldSeq");
            }

            _ = sb.AppendLine("            }));");
            _ = sb.AppendLine("            b.CloseComponent();");
        }

        _ = sb.AppendLine("        }));");
        _ = sb.AppendLine("        " + builderName + ".CloseComponent();");
    }

    private static IReadOnlyList<ColumnModel> SliceSecondary(EquatableArray<ColumnModel> all, int primaryCap) {
        if (all.Count <= primaryCap) {
            return Array.Empty<ColumnModel>();
        }

        var tail = new ColumnModel[all.Count - primaryCap];
        for (int i = primaryCap, k = 0; i < all.Count; i++, k++) {
            tail[k] = all[i];
        }

        return tail;
    }

    /// <summary>
    /// Story 4-5 — returns true when the projection has at least one secondary column
    /// (positions 7+) carrying a <c>[ProjectionFieldGroup]</c> annotation. Drives the
    /// conditional <c>FcShellLocalizer</c> injection so non-grouped projections do not
    /// pick up an unused dependency.
    /// </summary>
    public static bool HasSecondaryFieldGroupAnnotation(RazorModel model) {
        if (model is null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        const int primaryCap = 6;
        if (model.Columns.Count <= primaryCap) {
            return false;
        }

        for (int i = primaryCap; i < model.Columns.Count; i++) {
            if (model.Columns[i].FieldGroup is not null) {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Story 4-1 T3.7 — Timeline: vertical chronological stack ordered by the
    /// first <c>DateTime</c>/<c>DateTimeOffset</c> property descending. If no
    /// DateTime property exists, order falls back to declaration order.
    /// </summary>
    public static void EmitTimelineBody(StringBuilder sb, RazorModel model) {
        if (sb is null)
        {
            throw new ArgumentNullException(nameof(sb));
        }

        if (model is null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        ColumnModel? orderColumn = RoleBodyHelpers.ResolveFirstDateTimeColumn(model);
        string? orderProp = orderColumn?.PropertyName;
        ColumnModel? labelColumn = RoleBodyHelpers.ResolveTimelineLabelColumn(model);
        ColumnModel? statusColumn = RoleBodyHelpers.ResolveStatusEnumColumn(model);

        string orderedSource = orderProp is not null
            ? orderColumn!.IsNullable
                ? "state.Items.OrderByDescending(x => x." + orderProp + " ?? default)"
                : "state.Items.OrderByDescending(x => x." + orderProp + ")"
            : "state.Items";

        _ = sb.AppendLine("        var orderedItems = " + orderedSource + ".ToList();");
        _ = sb.AppendLine();
        _ = sb.AppendLine("        builder.OpenComponent<FluentStack>(seq++);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"Orientation\", Orientation.Vertical);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"ChildContent\", (RenderFragment)((RenderTreeBuilder b) =>");
        _ = sb.AppendLine("        {");
        _ = sb.AppendLine("            int rowSeq = 700;");
        _ = sb.AppendLine("            foreach (var item in orderedItems)");
        _ = sb.AppendLine("            {");
        _ = sb.AppendLine("                b.OpenElement(rowSeq++, \"div\");");
        _ = sb.AppendLine("                b.AddAttribute(rowSeq++, \"class\", \"fc-timeline-row\");");
        if (orderProp is not null) {
            EmitInlineSlotField(sb, orderColumn!, instanceName: "item", builderName: "b", indent: "                ");
            _ = sb.AppendLine("                b.AddMarkupContent(rowSeq++, \" \");");
        }
        if (labelColumn is not null) {
            EmitInlineSlotField(sb, labelColumn, instanceName: "item", builderName: "b", indent: "                ");
            _ = sb.AppendLine("                b.AddMarkupContent(rowSeq++, \" \");");
        }
        if (statusColumn is not null) {
            EmitInlineSlotField(sb, statusColumn, instanceName: "item", builderName: "b", indent: "                ");
        }
        _ = sb.AppendLine("                b.CloseElement();");
        _ = sb.AppendLine("            }");
        _ = sb.AppendLine("        }));");
        _ = sb.AppendLine("        builder.CloseComponent();");
    }

    /// <summary>
    /// Story 4-1 T3.8 / D16 / AC10 — Dashboard delegates to the Default body in v1
    /// (full Dashboard rendering is deferred to Story 6-3). HFC1023 has already
    /// been emitted at Transform; this method is only the render-side fallback.
    /// </summary>
    public static void EmitDashboardBody(StringBuilder sb, RazorModel model) => EmitDefaultBody(sb, model);

    /// <summary>
    /// Shared DataGrid emission helper — the pre-Story-4-1 body shape carried over
    /// into the Default / ActionQueue / Dashboard strategies. Accepts a custom
    /// <paramref name="filteredItemsExpression"/> so ActionQueue can substitute a
    /// filtered <c>state.Items</c> projection. When
    /// <paramref name="emitRowContextActionColumn"/> is <see langword="true"/> the
    /// helper appends a trailing <c>TemplateColumn</c> that constructs
    /// <c>_rowContext</c> per iteration and wraps an empty render fragment in
    /// <c>&lt;CascadingValue Value="_rowContext" IsFixed="true"&gt;</c> (Story 4-1
    /// D14 / AC1 / G12). Default / Dashboard pass <see langword="false"/> per AC5
    /// "no inline-action column" guidance.
    /// </summary>
    internal static void EmitStandardDataGrid(
        StringBuilder sb,
        RazorModel model,
        string filteredItemsExpression,
        bool emitRowContextActionColumn = false,
        string? defaultSortPropertyName = null,
        bool emitExpandableRows = false) {
        bool hasBadgeMappings = HasBadgeMappings(model);
        string effectiveItemsExpression = hasBadgeMappings ? "_gridItems" : filteredItemsExpression;
        string expansionItemsExpression = hasBadgeMappings ? "_statusFilteredItems"
            : model.Strategy == ProjectionRenderStrategy.ActionQueue ? "filteredItems" : "state.Items";

        if (hasBadgeMappings) {
            _ = sb.AppendLine("        var _statusFilteredItems = StatusFilteredItems(" + filteredItemsExpression + ", gridSnapshot).ToList();");
            _ = sb.AppendLine("        var _gridItems = _statusFilteredItems.AsQueryable();");
            _ = sb.AppendLine();
        }

        // Story 4-5 T2.1 / D2 / D4 / D6 / D19 / D22 / AC1 / AC2 / AC8 — the host view computes
        // the per-render expansion state OUTSIDE the FluentDataGrid emission so RowClass /
        // OnRowClick / the trailing TemplateColumn can read coherent fields. Three locals are
        // produced: _expandedItemKey (boxed key from ExpandedRowState), _expandedItem (the
        // typed row that matches that key, null when filter has hidden it), and a derived
        // _expandedItemHiddenByFilter bool that drives FcExpandedRowHiddenBanner.
        if (emitExpandableRows) {
            _ = sb.AppendLine("        // Story 4-5 — resolve expanded-row state for this render pass.");
            _ = sb.AppendLine("        global::Hexalith.FrontComposer.Shell.State.ExpandedRow.ExpandedRowEntry? _expandedEntry = ExpandedRowState.Value.GetEntry(_ephemeralViewKey);");
            _ = sb.AppendLine("        object? _expandedItemKey = _expandedEntry?.ItemKey;");
            _ = sb.AppendLine("        " + model.TypeReference + "? _expandedItem = null;");
            _ = sb.AppendLine("        bool __pagedExpansion = __usePageProvider || (__isFilteredEmpty && __settledFilteredPage is not null);");
            _ = sb.AppendLine("        bool __completeExpansionSource = !__pagedExpansion || __isFilteredEmpty;");
            _ = sb.AppendLine("        if (_expandedItemKey is not null && !__isFilteredEmpty)");
            _ = sb.AppendLine("        {");
            _ = sb.AppendLine("            if (!__pagedExpansion)");
            _ = sb.AppendLine("            {");
            _ = sb.AppendLine("                _expandedItem = " + expansionItemsExpression + ".FirstOrDefault(row => _itemKeyAccessor(row).Equals(_expandedItemKey));");
            _ = sb.AppendLine("            }");
            _ = sb.AppendLine("            else if (LoadedPageState.Value.ActiveRequestIdentityByView.TryGetValue(_viewKey, out var expansionRequest)");
            _ = sb.AppendLine("                && string.Equals(expansionRequest, PageRequestIdentity(gridSnapshot), StringComparison.Ordinal))");
            _ = sb.AppendLine("            {");
            _ = sb.AppendLine("                // An evicted or unvisited page cannot prove that the expanded row was excluded.");
            _ = sb.AppendLine("                long covered = 0;");
            _ = sb.AppendLine("                (bool Fresh, long Read) newestMatch = (false, -1);");
            _ = sb.AppendLine("                foreach (var page in LoadedPageState.Value.PagesByKey.Where(entry => string.Equals(entry.Key.ViewKey, _viewKey, StringComparison.Ordinal)).OrderBy(entry => entry.Key.Skip))");
            _ = sb.AppendLine("                {");
            _ = sb.AppendLine("                    if (LoadedPageState.Value.ResultsByPage.TryGetValue(page.Key, out var result)");
            _ = sb.AppendLine("                        && !string.Equals(result.RequestIdentity, expansionRequest, StringComparison.Ordinal)) { continue; }");
            _ = sb.AppendLine("                    // A stale page can still supply visible detail, but cannot prove a row is missing.");
            _ = sb.AppendLine("                    bool fresh = !LoadedPageState.Value.StalePages.Contains(page.Key);");
            _ = sb.AppendLine("                    if (fresh && page.Key.Skip <= covered)");
            _ = sb.AppendLine("                    { covered = System.Math.Max(covered, (long)page.Key.Skip + page.Value.Count); }");
            _ = sb.AppendLine("                    // Overlapping pages can contain different versions of the same row.");
            _ = sb.AppendLine("                    var freshness = (Fresh: fresh, Read: LoadedPageState.Value.SuccessfulReadSequenceByPage.GetValueOrDefault(page.Key));");
            _ = sb.AppendLine("                    if (freshness.CompareTo(newestMatch) <= 0) { continue; }");
            _ = sb.AppendLine("                    var match = page.Value.OfType<" + model.TypeReference + ">().FirstOrDefault(row => _itemKeyAccessor(row).Equals(_expandedItemKey));");
            _ = sb.AppendLine("                    if (match is not null) { _expandedItem = match; newestMatch = freshness; }");
            _ = sb.AppendLine("                }");
            _ = sb.AppendLine("                __completeExpansionSource = __settledFilteredPage is { Failed: false } && covered >= __settledFilteredPage.TotalCount;");
            _ = sb.AppendLine("            }");
            _ = sb.AppendLine("        }");
            _ = sb.AppendLine("        bool _expandedItemMissing = _expandedItemKey is not null && _expandedItem is null && __completeExpansionSource;");
            _ = sb.AppendLine("        bool _expandedResultSettled = !__awaitingFilterResult && __settledFilteredPage is not { Failed: true };");
            _ = sb.AppendLine("        bool _pagedFilterHidExpanded = __pagedExpansion && _expandedResultSettled && anyRealFilterActive && _expandedItemMissing");
            _ = sb.AppendLine("            && " + (model.Strategy == ProjectionRenderStrategy.ActionQueue ? "filteredItems" : "state.Items") + ".Any(row => _itemKeyAccessor(row).Equals(_expandedItemKey));");
            // ActionQueue's WhenStates predicate is an application rule. Only the
            // subsequent operator badge filter or a settled paged filter can justify Clear Filter feedback.
            _ = sb.AppendLine(hasBadgeMappings
                ? "        bool _expandedItemHiddenByFilter = _pagedFilterHidExpanded || (_expandedResultSettled && _expandedItemMissing && " +
                    (model.Strategy == ProjectionRenderStrategy.ActionQueue ? "filteredItems" : "state.Items") +
                    ".Any(row => _itemKeyAccessor(row).Equals(_expandedItemKey)) && " +
                    "!_statusFilteredItems.Any(row => _itemKeyAccessor(row).Equals(_expandedItemKey)));"
                : "        bool _expandedItemHiddenByFilter = _pagedFilterHidExpanded;");
            _ = sb.AppendLine();

            // Banner above the grid (AC8 breadcrumb).
            _ = sb.AppendLine("        builder.OpenComponent<global::Hexalith.FrontComposer.Shell.Components.DataGrid.FcExpandedRowHiddenBanner>(seq++);");
            _ = sb.AppendLine("        builder.AddAttribute(seq++, \"ViewKey\", _viewKey);");
            _ = sb.AppendLine("        builder.AddAttribute(seq++, \"IsHiddenByFilter\", _expandedItemHiddenByFilter);");
            _ = sb.AppendLine("        builder.AddAttribute(seq++, \"IsMissing\", _expandedResultSettled && _expandedItemMissing);");
            _ = sb.AppendLine("        builder.AddAttribute(seq++, \"SharedStatusOwner\", true);");
            _ = sb.AppendLine("        builder.AddAttribute(seq++, \"ScopeGeneration\", LoadedPageState.Value.ScopeGeneration);");
            _ = sb.AppendLine("        builder.AddAttribute(seq++, \"ResultSettled\", _expandedResultSettled);");
            _ = sb.AppendLine("        builder.AddAttribute(seq++, \"ResultIdentity\", PageRequestIdentity(CurrentGridSnapshot()) + \"|\" + (_expandedItemKey?.ToString() ?? \"none\") + \"|\" + (PrimaryCompletedPage()?.Identity.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? state.LastResultCorrelationId ?? \"initial\"));");
            _ = sb.AppendLine("        builder.CloseComponent();");
            _ = sb.AppendLine();
        }

        _ = sb.AppendLine("        if (__isFilteredEmpty) { return; }");
        _ = sb.AppendLine("        builder.OpenComponent<FluentDataGrid<" + model.TypeReference + ">>(seq++);");
        // Story 4-4 T2.1 / D1 / D20 — Virtualize default ON. @key on density forces a Virtualize remount
        // when the user toggles density (Fluent v5 reads ItemSize at initialisation).
        _ = sb.AppendLine("        builder.SetKey((_density, GridRowHeight, __usePageProvider));");
        _ = sb.AppendLine("        if (__usePageProvider)");
        _ = sb.AppendLine("        {");
        _ = sb.AppendLine("            builder.AddAttribute(seq++, \"ItemsProvider\", (global::Microsoft.FluentUI.AspNetCore.Components.GridItemsProvider<" + model.TypeReference + ">)LoadPageAsync);");
        _ = sb.AppendLine("        }");
        _ = sb.AppendLine("        else");
        _ = sb.AppendLine("        {");
            _ = sb.AppendLine("            builder.AddAttribute(seq++, \"Items\", " + effectiveItemsExpression + ");");
        _ = sb.AppendLine("        }");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"Virtualize\", true);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"DisplayMode\", Microsoft.FluentUI.AspNetCore.Components.DataGridDisplayMode.Table);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"Class\", \"fc-projection-grid\");");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"GenerateHeader\", Microsoft.FluentUI.AspNetCore.Components.DataGridGeneratedHeaderType.Sticky);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"ItemSize\", GridRowHeight);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"data-fc-grid-item-size\", GridRowHeight.ToString(System.Globalization.CultureInfo.InvariantCulture));");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"OverscanCount\", 3);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"ItemKey\", (System.Func<" + model.TypeReference + ", object>)_itemKeyAccessor);");

        // Story 4-5 D14 / AC1 / AC2 — RowClass highlights the expanded row; OnRowClick toggles.
        if (emitExpandableRows) {
            _ = sb.AppendLine("        builder.AddAttribute(seq++, \"RowClass\", (System.Func<" + model.TypeReference + ", string?>)(row => _expandedItemKey is not null && _itemKeyAccessor(row).Equals(_expandedItemKey) ? \"fc-row-expanded\" : null));");
            _ = sb.AppendLine("        builder.AddAttribute(seq++, \"OnRowClick\", global::Microsoft.AspNetCore.Components.EventCallback.Factory.Create<FluentDataGridRow<" + model.TypeReference + ">>(this, row => row?.Item is null ? System.Threading.Tasks.Task.CompletedTask : HandleRowClickAsync(row.Item)));");
        }

        _ = sb.AppendLine();
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"ChildContent\", (RenderFragment)((RenderTreeBuilder b) =>");
        _ = sb.AppendLine("        {");
        _ = sb.AppendLine("            int colSeq = 200;");

        foreach (ColumnModel col in model.Columns) {
            _ = sb.AppendLine();
            if (model.Columns.Count > 15) {
                _ = sb.AppendLine("            if (!hiddenColumnSet.Contains(\"" + RoleBodyHelpers.EscapeString(col.PropertyName) + "\"))");
                _ = sb.AppendLine("            {");
                ColumnEmitter.EmitColumn(sb, col, model.TypeReference, col.PropertyName == defaultSortPropertyName);
                _ = sb.AppendLine("            }");
            }
            else {
                ColumnEmitter.EmitColumn(sb, col, model.TypeReference, col.PropertyName == defaultSortPropertyName);
            }
        }

        if (emitRowContextActionColumn) {
            _ = sb.AppendLine();
            EmitRowContextActionColumn(sb, model);
        }

        // Story 4-5 T2.1 / D11 / D14 / D19 / D21 / AC1 / AC7 — trailing row-action TemplateColumn
        // hosting the chevron toggle button. CSS class fc-row-action-column drives the phone-
        // viewport hide rule; fc-expand-button(--open) drives the chevron rotation.
        if (emitExpandableRows) {
            _ = sb.AppendLine();
            EmitExpandTriggerColumn(sb, model);
        }

        _ = sb.AppendLine("        }));");
        _ = sb.AppendLine();
        _ = sb.AppendLine("        builder.CloseComponent();");

        // Story 4-5 T2.1 / D6 / D7 / D19 / AC1 / AC3 — detail panel renders OUTSIDE the
        // virtualized grid (below it, sibling to the FluentDataGrid) so variable-height
        // expansion does NOT interfere with Virtualize's constant-ItemSize math (D6).
        if (emitExpandableRows) {
            _ = sb.AppendLine();
            EmitExpandInRowDetailPanel(sb, model);
        }
    }

    private static bool HasBadgeMappings(RazorModel model) {
        foreach (ColumnModel col in model.Columns) {
            if (col.BadgeMappings.Count > 0) {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Story 4-5 T2.1 / D11 / D14 / D19 / D21 / AC1 / AC7 — trailing TemplateColumn carrying
    /// <c>Class="fc-row-action-column"</c> (the phone-viewport hide target per UX-DR62) with
    /// a single <c>FluentButton</c> chevron whose CSS modifier <c>fc-expand-button--open</c>
    /// is bound to the per-row expansion state (three-way guard per D19 extended).
    /// </summary>
    internal static void EmitExpandTriggerColumn(StringBuilder sb, RazorModel model) {
        _ = sb.AppendLine("            // Story 4-5 — trailing row-action column hosting the expand chevron.");
        _ = sb.AppendLine("            b.OpenComponent<TemplateColumn<" + model.TypeReference + ">>(colSeq++);");
        _ = sb.AppendLine("            b.AddAttribute(colSeq++, \"Title\", \"\");");
        _ = sb.AppendLine("            b.AddAttribute(colSeq++, \"Class\", \"fc-row-action-column\");");
        _ = sb.AppendLine("            b.AddAttribute(colSeq++, \"Width\", \"40px\");");
        _ = sb.AppendLine("            b.AddAttribute(colSeq++, \"ChildContent\", (RenderFragment<" + model.TypeReference + ">)(item => (RenderTreeBuilder rb) =>");
        _ = sb.AppendLine("            {");
        _ = sb.AppendLine("                bool _isThisRowExpanded = _expandedItemKey is not null && _itemKeyAccessor(item).Equals(_expandedItemKey) && _expandedItem is not null;");
        _ = sb.AppendLine("                string _buttonClass = _isThisRowExpanded ? \"fc-expand-button fc-expand-button--open\" : \"fc-expand-button\";");
        _ = sb.AppendLine("                string _ariaLabelKey = _isThisRowExpanded ? \"CollapseRowButtonAriaLabelTemplate\" : \"ExpandRowButtonAriaLabelTemplate\";");
        _ = sb.AppendLine("                string _ariaLabel = " + ColumnEmitter.ShellLocalizerFieldName + "[_ariaLabelKey, _itemKeyAccessor(item).ToString() ?? string.Empty].Value;");
        _ = sb.AppendLine("                rb.OpenComponent<global::Microsoft.FluentUI.AspNetCore.Components.FluentButton>(0);");
        _ = sb.AppendLine("                rb.AddAttribute(1, \"Appearance\", global::Microsoft.FluentUI.AspNetCore.Components.ButtonAppearance.Subtle);");
        _ = sb.AppendLine("                rb.AddAttribute(2, \"IconStart\", global::Hexalith.FrontComposer.Shell.Components.Icons.FcFluentIcons.ChevronRight20());");
        _ = sb.AppendLine("                rb.AddAttribute(3, \"Class\", _buttonClass);");
        _ = sb.AppendLine("                rb.AddAttribute(4, \"aria-label\", _ariaLabel);");
        _ = sb.AppendLine("                rb.AddAttribute(5, \"aria-expanded\", _isThisRowExpanded ? \"true\" : \"false\");");
        _ = sb.AppendLine("                rb.AddAttribute(6, \"aria-controls\", _expandPanelId);");
        _ = sb.AppendLine("                rb.AddAttribute(7, \"OnClick\", global::Microsoft.AspNetCore.Components.EventCallback.Factory.Create<global::Microsoft.AspNetCore.Components.Web.MouseEventArgs>(this, _ => HandleRowClickAsync(item)));");
        _ = sb.AppendLine("                global::Microsoft.AspNetCore.Components.Web.WebRenderTreeBuilderExtensions.AddEventStopPropagationAttribute(rb, 8, \"onclick\", true);");
        _ = sb.AppendLine("                rb.AddAttribute(9, \"Size\", global::Microsoft.FluentUI.AspNetCore.Components.ButtonSize.Small);");
        _ = sb.AppendLine("                rb.CloseComponent();");
        _ = sb.AppendLine("            }));");
        _ = sb.AppendLine("            b.CloseComponent();");
    }

    private static void EmitStatusOverviewExpandTriggerColumn(StringBuilder sb, string recordTypeName) {
        _ = sb.AppendLine("            // Story 4-5 — trailing row-action column hosting the StatusOverview expand chevron.");
        _ = sb.AppendLine("            b.OpenComponent<TemplateColumn<" + recordTypeName + ">>(colSeq++);");
        _ = sb.AppendLine("            b.AddAttribute(colSeq++, \"Title\", \"\");");
        _ = sb.AppendLine("            b.AddAttribute(colSeq++, \"Class\", \"fc-row-action-column\");");
        _ = sb.AppendLine("            b.AddAttribute(colSeq++, \"Width\", \"40px\");");
        _ = sb.AppendLine("            b.AddAttribute(colSeq++, \"ChildContent\", (RenderFragment<" + recordTypeName + ">)(item => (RenderTreeBuilder rb) =>");
        _ = sb.AppendLine("            {");
        _ = sb.AppendLine("                bool _isThisRowExpanded = _expandedItemKey is not null && string.Equals(item.StatusKey, _expandedStatusKey, StringComparison.Ordinal) && _expandedStatusOverviewItem is not null;");
        _ = sb.AppendLine("                string _buttonClass = _isThisRowExpanded ? \"fc-expand-button fc-expand-button--open\" : \"fc-expand-button\";");
        _ = sb.AppendLine("                string _ariaLabelKey = _isThisRowExpanded ? \"CollapseRowButtonAriaLabelTemplate\" : \"ExpandRowButtonAriaLabelTemplate\";");
        _ = sb.AppendLine("                string _ariaLabel = " + ColumnEmitter.ShellLocalizerFieldName + "[_ariaLabelKey, item.StatusLabel].Value;");
        _ = sb.AppendLine("                rb.OpenComponent<global::Microsoft.FluentUI.AspNetCore.Components.FluentButton>(0);");
        _ = sb.AppendLine("                rb.AddAttribute(1, \"Appearance\", global::Microsoft.FluentUI.AspNetCore.Components.ButtonAppearance.Subtle);");
        _ = sb.AppendLine("                rb.AddAttribute(2, \"IconStart\", global::Hexalith.FrontComposer.Shell.Components.Icons.FcFluentIcons.ChevronRight20());");
        _ = sb.AppendLine("                rb.AddAttribute(3, \"Class\", _buttonClass);");
        _ = sb.AppendLine("                rb.AddAttribute(4, \"aria-label\", _ariaLabel);");
        _ = sb.AppendLine("                rb.AddAttribute(5, \"aria-expanded\", _isThisRowExpanded ? \"true\" : \"false\");");
        _ = sb.AppendLine("                rb.AddAttribute(6, \"aria-controls\", _expandPanelId);");
        _ = sb.AppendLine("                rb.AddAttribute(7, \"OnClick\", global::Microsoft.AspNetCore.Components.EventCallback.Factory.Create<global::Microsoft.AspNetCore.Components.Web.MouseEventArgs>(this, _ => HandleStatusOverviewRowClickAsync(item)));");
        _ = sb.AppendLine("                global::Microsoft.AspNetCore.Components.Web.WebRenderTreeBuilderExtensions.AddEventStopPropagationAttribute(rb, 8, \"onclick\", true);");
        _ = sb.AppendLine("                rb.AddAttribute(9, \"Size\", global::Microsoft.FluentUI.AspNetCore.Components.ButtonSize.Small);");
        _ = sb.AppendLine("                rb.CloseComponent();");
        _ = sb.AppendLine("            }));");
        _ = sb.AppendLine("            b.CloseComponent();");
    }

    /// <summary>
    /// Story 4-5 T2.1 / D6 / D10 / D19 / AC1 / AC3 / AC4 / AC5 — emits the FcExpandInRowDetail
    /// wrapper after the FluentDataGrid closing tag, with the EmitDetailRecordBody output as
    /// its ChildContent. The wrapper's container is always rendered (D19 extended) so the
    /// trigger button's <c>aria-controls</c> always resolves.
    /// </summary>
    internal static void EmitExpandInRowDetailPanel(StringBuilder sb, RazorModel model) {
        _ = sb.AppendLine("        // Story 4-5 — detail panel host; ChildContent is the factored EmitDetailRecordBody output.");
        _ = sb.AppendLine("        builder.OpenComponent<global::Hexalith.FrontComposer.Shell.Components.DataGrid.FcExpandInRowDetail>(seq++);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"ViewKey\", _ephemeralViewKey);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"PanelId\", _expandPanelId);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"HasExpanded\", _expandedItem is not null);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"DetailPanelAriaLabel\", " + ColumnEmitter.ShellLocalizerFieldName + "[\"ExpandInRowDetailPanelAriaLabelTemplate\", _expandedItemKey?.ToString() ?? string.Empty].Value);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"SuppressedAnnouncement\", _expandedItemHiddenByFilter ? " + ColumnEmitter.ShellLocalizerFieldName + "[\"ExpandInRowDetailSuppressedByFilterAnnouncement\"].Value : null);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"SuppressStandaloneAnnouncement\", true);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"ChildContent\", (RenderFragment)((RenderTreeBuilder builder) =>");
        _ = sb.AppendLine("        {");
        _ = sb.AppendLine("            if (_expandedItem is null) { return; }");
        _ = sb.AppendLine("            int seq = 800;");
        bool hasStableRowKey = RoleBodyHelpers.ResolveItemKeyAccessorExpression(model) != "(object)x";
        if (hasStableRowKey) {
            EmitRowDetailRegionStart(sb, "_expandedItemKey");
        }

        EmitDetailRecordBody(
            sb,
            model,
            builderName: "builder",
            itemExpression: "_expandedItem",
            seqStart: 800,
            groupByFieldGroup: true);

        if (hasStableRowKey) {
            _ = sb.AppendLine("            builder.CloseElement();");
        }

        _ = sb.AppendLine("        }));");
        _ = sb.AppendLine("        builder.CloseComponent();");
    }

    private static void EmitRowDetailRegionStart(StringBuilder sb, string rowKey) {
        _ = sb.AppendLine("            builder.OpenElement(seq++, \"div\");");
        _ = sb.AppendLine("            builder.SetKey(" + rowKey + ");");
        _ = sb.AppendLine("            builder.AddAttribute(seq++, \"id\", global::Hexalith.FrontComposer.Shell.Services.DataGridViewOwnership.CreatePanelId(_viewKey, _expandPanelScope, _expandPanelSlot, " + rowKey + "));");
    }

    private static void EmitStatusOverviewDetailPanel(StringBuilder sb, RazorModel model) {
        _ = sb.AppendLine("        // Story 4-5 — StatusOverview detail panel host for the loaded items in the expanded group.");
        _ = sb.AppendLine("        builder.OpenComponent<global::Hexalith.FrontComposer.Shell.Components.DataGrid.FcExpandInRowDetail>(seq++);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"ViewKey\", _ephemeralViewKey);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"PanelId\", _expandPanelId);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"HasExpanded\", _expandedStatusOverviewItem is not null);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"DetailPanelAriaLabel\", " + ColumnEmitter.ShellLocalizerFieldName + "[\"ExpandInRowDetailPanelAriaLabelTemplate\", _expandedStatusOverviewItem?.StatusLabel ?? string.Empty].Value);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"SuppressedAnnouncement\", _expandedItemHiddenByFilter ? " + ColumnEmitter.ShellLocalizerFieldName + "[\"ExpandInRowDetailSuppressedByFilterAnnouncement\"].Value : null);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"SuppressStandaloneAnnouncement\", true);");
        _ = sb.AppendLine("        builder.AddAttribute(seq++, \"ChildContent\", (RenderFragment)((RenderTreeBuilder builder) =>");
        _ = sb.AppendLine("        {");
        _ = sb.AppendLine("            if (_expandedStatusOverviewItem is null) { return; }");
        _ = sb.AppendLine("            int seq = 800;");
        EmitRowDetailRegionStart(sb, "_expandedStatusOverviewItem.StatusKey");
        _ = sb.AppendLine("            builder.OpenComponent<global::Hexalith.FrontComposer.Shell.Components.Rendering.FcStatusOverviewDetails<" + model.TypeReference + ">>(seq++);");
        _ = sb.AppendLine("            builder.AddAttribute(seq++, \"Items\", _expandedStatusOverviewItem.Items);");
        _ = sb.AppendLine("            builder.AddAttribute(seq++, \"ItemCount\", _expandedStatusOverviewItem.Count);");
        _ = sb.AppendLine("            builder.AddAttribute(seq++, \"ItemKey\", _itemKeyAccessor);");
        _ = sb.AppendLine("            builder.AddAttribute(seq++, \"ItemContent\", (RenderFragment<" + model.TypeReference + ">)(item => builder =>");
        _ = sb.AppendLine("            {");
        _ = sb.AppendLine("                int seq = 800;");

        EmitDetailRecordBody(
            sb,
            model,
            builderName: "builder",
            itemExpression: "item",
            seqStart: 800,
            groupByFieldGroup: true);

        _ = sb.AppendLine("            }));");
        _ = sb.AppendLine("            builder.CloseComponent();");
        _ = sb.AppendLine("            builder.CloseElement();");
        _ = sb.AppendLine("        }));");
        _ = sb.AppendLine("        builder.CloseComponent();");
    }

    /// <summary>
    /// Story 4-1 D14 / G12 — emits a trailing <c>TemplateColumn</c> whose
    /// <c>ChildContent</c> constructs the per-row <c>ProjectionContext</c> as a
    /// loop-local (NOT a class field — round-4 code-shape invariant) and wraps an
    /// empty render fragment in <c>&lt;CascadingValue Value="_rowContext" IsFixed="true"&gt;</c>.
    /// Story 2-2's inline-command renderer integration fills the fragment without
    /// touching the generator. The column carries CSS class
    /// <c>fc-row-context-actions</c> so adopter style sheets can size or hide the
    /// trailing action surface as appropriate.
    /// </summary>
    internal static void EmitRowContextActionColumn(StringBuilder sb, RazorModel model) {
        string? aggregateIdProperty = RoleBodyHelpers.ResolveAggregateIdProperty(model);
        string aggregateIdExpression = ResolveAggregateIdExpression(model, aggregateIdProperty);
        string boundedContext = string.IsNullOrEmpty(model.BoundedContext)
            ? model.Namespace
            : model.BoundedContext!;

        _ = sb.AppendLine("            // Story 4-1 D14 / G12 — per-row ProjectionContext cascade for Story 2-2 inline-command renderers");
        _ = sb.AppendLine("            b.OpenComponent<TemplateColumn<" + model.TypeReference + ">>(colSeq++);");
        _ = sb.AppendLine("            b.AddAttribute(colSeq++, \"Title\", \"\");");
        _ = sb.AppendLine("            b.AddAttribute(colSeq++, \"Class\", \"fc-row-context-actions\");");
        _ = sb.AppendLine("            b.AddAttribute(colSeq++, \"ChildContent\", (RenderFragment<" + model.TypeReference + ">)(item => (RenderTreeBuilder rb) =>");
        _ = sb.AppendLine("            {");
        _ = sb.AppendLine("                var _rowContext = new global::Hexalith.FrontComposer.Contracts.Rendering.ProjectionContext(");
        _ = sb.AppendLine("                    projectionTypeFqn: \"" + RoleBodyHelpers.EscapeString(model.ProjectionTypeName) + "\",");
        _ = sb.AppendLine("                    boundedContext: \"" + RoleBodyHelpers.EscapeString(boundedContext) + "\",");
        _ = sb.AppendLine("                    aggregateId: " + aggregateIdExpression + ",");
        _ = sb.AppendLine("                    fields: global::System.Collections.Immutable.ImmutableDictionary.CreateRange<string, object?>(new[]");
        _ = sb.AppendLine("                    {");

        for (int i = 0; i < model.Columns.Count; i++) {
            ColumnModel col = model.Columns[i];
            string trailingComma = i == model.Columns.Count - 1 ? string.Empty : ",";
            _ = sb.AppendLine(
                "                        new global::System.Collections.Generic.KeyValuePair<string, object?>(\""
                + RoleBodyHelpers.EscapeString(col.PropertyName)
                + "\", (object?)item." + col.PropertyName + ")"
                + trailingComma);
        }

        _ = sb.AppendLine("                    }));");
        _ = sb.AppendLine("                rb.OpenComponent<global::Microsoft.AspNetCore.Components.CascadingValue<global::Hexalith.FrontComposer.Contracts.Rendering.ProjectionContext>>(0);");
        _ = sb.AppendLine("                rb.AddAttribute(1, \"Value\", _rowContext);");
        _ = sb.AppendLine("                rb.AddAttribute(2, \"IsFixed\", true);");
        _ = sb.AppendLine("                rb.AddAttribute(3, \"ChildContent\", (RenderFragment)((RenderTreeBuilder ib) =>");
        _ = sb.AppendLine("                {");
        _ = sb.AppendLine("                    // Story 2-2 inline-command renderer integration fills this fragment.");
        _ = sb.AppendLine("                    // 4-1 ships the cascade contract; the visible action surface lands when");
        _ = sb.AppendLine("                    // the destructive-command pipeline embeds buttons here per AC1b.");
        _ = sb.AppendLine("                }));");
        _ = sb.AppendLine("                rb.CloseComponent();");
        _ = sb.AppendLine("            }));");
        _ = sb.AppendLine("            b.CloseComponent();");
    }

    /// <summary>
    /// Story 4-2 D9 / AC6 / RF2 / RF4 — StatusOverview badge child content. The aggregate row
    /// carries <c>Enum? Status</c> + <c>string StatusLabel</c>; after the null-guard, the
    /// shared <see cref="ColumnEmitter.EmitBadgeSwitch"/> dispatches on the enum member name
    /// so the rendered output matches the DataGrid column path byte-for-byte (including the
    /// localised out-of-range fallback via the view-scoped <c>IStringLocalizer</c>). The
    /// <paramref name="headerLiteral"/> carries the real column header metadata so
    /// <c>aria-label</c> reflects per-projection naming (RF4).
    /// </summary>
    private static void EmitStatusOverviewBadgeChildContent(
        StringBuilder sb,
        ColumnModel statusColumn,
        string recordTypeName,
        string headerLiteral) {
        _ = sb.AppendLine("            b.AddAttribute(colSeq++, \"ChildContent\", (RenderFragment<" + recordTypeName + ">)(item => (RenderTreeBuilder rb) =>");
        _ = sb.AppendLine("            {");
        _ = sb.AppendLine("                if (item.Status is null)");
        _ = sb.AppendLine("                {");
        _ = sb.AppendLine("                    rb.AddContent(0, item.StatusLabel);");
        _ = sb.AppendLine("                    return;");
        _ = sb.AppendLine("                }");
        _ = sb.AppendLine();
        _ = sb.AppendLine("                var _memberName = item.Status.ToString();");
        _ = sb.AppendLine("                var _label = item.StatusLabel;");
        ColumnEmitter.EmitBadgeSwitch(sb, statusColumn, headerLiteral, builderName: "rb", indent: "                ");
        _ = sb.AppendLine("            }));");
    }

    private static void EmitInlineSlotField(
        StringBuilder sb,
        ColumnModel col,
        string instanceName,
        string builderName,
        string indent) {
        // GD-P3 (review of Story 6-3 Group D, 2026-05-01) — Mirror DataGrid's HasProjectionSlot
        // gate (ColumnEmitter.EmitSlotColumnBranch) so non-grid roles (Timeline / DetailRecord /
        // StatusOverview / Dashboard / ActionQueue body / Default body) preserve the no-slot
        // baseline (spec line 111) and avoid a per-render FieldSlotContext<,> allocation when
        // the registry has no descriptor for the field.
        string fieldNameLiteral = "\"" + RoleBodyHelpers.EscapeString(col.PropertyName) + "\"";
        _ = sb.AppendLine(indent + "if (HasProjectionSlot(" + fieldNameLiteral + "))");
        _ = sb.AppendLine(indent + "{");
        _ = sb.AppendLine(indent + "    RenderSlotField(" + instanceName + ",");
        _ = sb.AppendLine(indent + "        fieldName: " + fieldNameLiteral + ",");
        _ = sb.AppendLine(indent + "        displayName: \"" + RoleBodyHelpers.EscapeString(col.Header) + "\",");
        _ = sb.AppendLine(indent + "        format: " + SlotStringLiteral(col.FormatHint) + ",");
        _ = sb.AppendLine(indent + "        order: " + SlotNullableIntLiteral(col.Priority) + ",");
        _ = sb.AppendLine(indent + "        isFieldReadOnly: false,");
        _ = sb.AppendLine(indent + "        description: " + SlotStringLiteral(col.Description) + ",");
        _ = sb.AppendLine(indent + "        value: " + instanceName + "." + col.PropertyName + ",");
        string relativeNowArgument = col.DisplayFormat == FieldDisplayFormat.RelativeTime ? ", relativeNow: relativeNow" : string.Empty;
        _ = sb.AppendLine(indent + "        renderDefault: __ctx => RenderTemplateDefaultField(__ctx.Parent, " + fieldNameLiteral + relativeNowArgument + ")" + relativeNowArgument + ")(" + builderName + ");");
        _ = sb.AppendLine(indent + "}");
        _ = sb.AppendLine(indent + "else");
        _ = sb.AppendLine(indent + "{");
        _ = sb.AppendLine(indent + "    RenderTemplateDefaultField(" + instanceName + ", " + fieldNameLiteral + ")(" + builderName + ");");
        _ = sb.AppendLine(indent + "}");
    }

    private static string SlotStringLiteral(string? value)
        => string.IsNullOrEmpty(value)
            ? "(string?)null"
            : "\"" + RoleBodyHelpers.EscapeString(value!) + "\"";

    private static string SlotNullableIntLiteral(int? value)
        => value.HasValue
            ? value.Value.ToString(CultureInfo.InvariantCulture)
            : "(int?)null";

    private static void EmitDetailField(
        StringBuilder sb,
        ColumnModel col,
        int depth,
        string builderName = "b",
        string seqName = "fieldSeq") {
        string indent = new(' ', depth * 4);
        _ = sb.AppendLine(indent + builderName + ".OpenElement(" + seqName + "++, \"div\");");
        _ = sb.AppendLine(indent + builderName + ".AddAttribute(" + seqName + "++, \"class\", \"fc-detail-field\");");
        _ = sb.AppendLine(indent + builderName + ".OpenComponent<FluentLabel>(" + seqName + "++);");
        _ = sb.AppendLine(indent + builderName + ".AddAttribute(" + seqName + "++, \"ChildContent\", (RenderFragment)((RenderTreeBuilder labelBuilder) =>");
        _ = sb.AppendLine(indent + "{");
        _ = sb.AppendLine(indent + "    labelBuilder.AddContent(0, \"" + RoleBodyHelpers.EscapeString(col.Header) + "\");");
        _ = sb.AppendLine(indent + "}));");
        _ = sb.AppendLine(indent + builderName + ".CloseComponent();");

        // GD-P3 (review of Story 6-3 Group D, 2026-05-01) — DetailRecord field gate matches
        // DataGrid's HasProjectionSlot discipline; the no-slot path inlines EmitDetailFieldValue
        // directly so the existing DetailRecord shape is unchanged when no slot is registered.
        string fieldNameLiteral = "\"" + RoleBodyHelpers.EscapeString(col.PropertyName) + "\"";
        _ = sb.AppendLine(indent + "if (HasProjectionSlot(" + fieldNameLiteral + "))");
        _ = sb.AppendLine(indent + "{");
        _ = sb.AppendLine(indent + "    RenderSlotField(entity,");
        _ = sb.AppendLine(indent + "        fieldName: " + fieldNameLiteral + ",");
        _ = sb.AppendLine(indent + "        displayName: \"" + RoleBodyHelpers.EscapeString(col.Header) + "\",");
        _ = sb.AppendLine(indent + "        format: " + SlotStringLiteral(col.FormatHint) + ",");
        _ = sb.AppendLine(indent + "        order: " + SlotNullableIntLiteral(col.Priority) + ",");
        _ = sb.AppendLine(indent + "        isFieldReadOnly: false,");
        _ = sb.AppendLine(indent + "        description: " + SlotStringLiteral(col.Description) + ",");
        _ = sb.AppendLine(indent + "        value: entity." + col.PropertyName + ",");
        _ = sb.AppendLine(indent + "        renderDefault: __ctx => (RenderTreeBuilder slotBuilder) =>");
        _ = sb.AppendLine(indent + "    {");
        _ = sb.AppendLine(indent + "        int slotSeq = 0;");
        EmitDetailFieldValue(sb, col, indent + "        ", builderName: "slotBuilder", seqName: "slotSeq");
        string relativeNowArgument = col.DisplayFormat == FieldDisplayFormat.RelativeTime ? ", relativeNow: relativeNow" : string.Empty;
        _ = sb.AppendLine(indent + "    }" + relativeNowArgument + ")(" + builderName + ");");
        _ = sb.AppendLine(indent + "}");
        _ = sb.AppendLine(indent + "else");
        _ = sb.AppendLine(indent + "{");
        EmitDetailFieldValue(sb, col, indent + "    ", builderName, seqName);
        _ = sb.AppendLine(indent + "}");
        EmitDetailDescription(sb, col, indent, builderName, seqName);
        _ = sb.AppendLine(indent + builderName + ".CloseElement();");
    }

    private static void EmitDetailFieldValue(
        StringBuilder sb,
        ColumnModel col,
        string indent,
        string builderName,
        string seqName) {

        // P-1 (Pass-3 review fix): Unsupported columns flowing into DetailRecord / Timeline /
        // StatusOverview detail surfaces must render FcFieldPlaceholder, NOT a bare em-dash.
        // Story 4-6 reversed the silent-drop in RazorModelTransform but the AC6/FR9 contract
        // ("never silently omit") was only honored on the DataGrid path; non-grid roles fell
        // through to the em-dash default arm of FormatValueExpression. This branch closes that
        // regression.
        if (col.TypeCategory == TypeCategory.Unsupported) {
            string typeNameLiteral = "\"" + RoleBodyHelpers.EscapeString(col.UnsupportedTypeFullyQualifiedName ?? col.PropertyName) + "\"";
            string fieldNameLiteral = "\"" + RoleBodyHelpers.EscapeString(col.PropertyName) + "\"";
            _ = sb.AppendLine(indent + builderName + ".OpenComponent<global::Hexalith.FrontComposer.Shell.Components.Rendering.FcFieldPlaceholder>(" + seqName + "++);");
            _ = sb.AppendLine(indent + builderName + ".AddAttribute(" + seqName + "++, \"FieldName\", " + fieldNameLiteral + ");");
            _ = sb.AppendLine(indent + builderName + ".AddAttribute(" + seqName + "++, \"TypeName\", " + typeNameLiteral + ");");
            _ = sb.AppendLine(indent + builderName + ".AddAttribute(" + seqName + "++, \"IsDevMode\", RenderContext?.IsDevMode == true);");
            _ = sb.AppendLine(indent + builderName + ".CloseComponent();");
            return;
        }

        // Story 4-2 RF1 / Story 8.7 — annotated enum fields dispatch through FcStatusIcon so
        // DetailRecord reaches the same semantic status surface as the DataGrid column path.
        if (col.TypeCategory == TypeCategory.Enum && col.BadgeMappings.Count > 0) {
            ColumnEmitter.EmitInlineEnumRenderFragment(
                sb,
                col,
                instanceName: "entity",
                builderName: builderName,
                seqVariable: seqName,
                indent: indent);
            return;
        }

        _ = sb.AppendLine(indent + builderName + ".OpenComponent<FluentText>(" + seqName + "++);");
        _ = sb.AppendLine(indent + builderName + ".AddAttribute(" + seqName + "++, \"ChildContent\", (RenderFragment)((RenderTreeBuilder textBuilder) =>");
        _ = sb.AppendLine(indent + "{");
        _ = sb.AppendLine(indent + "    textBuilder.AddContent(0, " + FormatValueExpression(col, "entity") + ");");
        _ = sb.AppendLine(indent + "}));");
        _ = sb.AppendLine(indent + builderName + ".CloseComponent();");
    }

    private static void EmitDetailDescription(
        StringBuilder sb,
        ColumnModel col,
        string indent,
        string builderName,
        string seqName) {
        if (string.IsNullOrWhiteSpace(col.Description)) {
            return;
        }

        _ = sb.AppendLine(indent + builderName + ".OpenComponent<FluentText>(" + seqName + "++);");
        _ = sb.AppendLine(indent + builderName + ".AddAttribute(" + seqName + "++, \"Size\", TextSize.Size200);");
        _ = sb.AppendLine(indent + builderName + ".AddAttribute(" + seqName + "++, \"Class\", \"fc-field-description\");");
        _ = sb.AppendLine(indent + builderName + ".AddAttribute(" + seqName + "++, \"ChildContent\", (RenderFragment)((RenderTreeBuilder descBuilder) =>");
        _ = sb.AppendLine(indent + "{");
        _ = sb.AppendLine(indent + "    descBuilder.AddContent(0, \"" + RoleBodyHelpers.EscapeString(col.Description!) + "\");");
        _ = sb.AppendLine(indent + "}));");
        _ = sb.AppendLine(indent + builderName + ".CloseComponent();");
    }

    private static string ResolveAggregateIdExpression(RazorModel model, string? aggregateIdProperty) {
        if (aggregateIdProperty is null) {
            return "(string?)null";
        }

        ColumnModel? aggregateIdColumn = model.Columns.FirstOrDefault(c => c.PropertyName == aggregateIdProperty);
        if (aggregateIdColumn is null) {
            return "item." + aggregateIdProperty + ".ToString()";
        }

        bool isGuidLikeText = aggregateIdColumn.TypeCategory == TypeCategory.Text
            && aggregateIdColumn.FormatHint?.StartsWith("Truncate:") == true;

        if (aggregateIdColumn.TypeCategory == TypeCategory.Text && !isGuidLikeText) {
            return "item." + aggregateIdProperty;
        }

        if (aggregateIdColumn.IsNullable) {
            return "item." + aggregateIdProperty + ".HasValue ? item." + aggregateIdProperty + ".Value.ToString() : (string?)null";
        }

        return "item." + aggregateIdProperty + ".ToString()";
    }

    private static string FormatValueExpression(ColumnModel col, string instanceName) {
        string formatHint = col.FormatHint ?? string.Empty;
        bool isGuid = formatHint.StartsWith("Truncate:", StringComparison.Ordinal);
        string propertyAccess = instanceName + "." + col.PropertyName;
        int relativeTimeWindowDays = col.RelativeTimeWindowDays ?? 7;
        return col.TypeCategory switch {
            TypeCategory.Text when isGuid =>
                col.IsNullable
                    ? propertyAccess + ".HasValue ? " + propertyAccess + ".Value.ToString(\"N\") : \"\\u2014\""
                    : propertyAccess + ".ToString(\"N\")",
            TypeCategory.Text =>
                col.IsNullable
                    ? propertyAccess + " ?? \"\\u2014\""
                    : propertyAccess,
            TypeCategory.Numeric =>
                col.IsNullable
                    ? propertyAccess + ".HasValue ? " + propertyAccess + ".Value.ToString(\"" + (col.FormatHint ?? "N0") + "\", CultureInfo.CurrentCulture) : \"\\u2014\""
                    : propertyAccess + ".ToString(\"" + (col.FormatHint ?? "N0") + "\", CultureInfo.CurrentCulture)",
            TypeCategory.Boolean =>
                col.IsNullable
                    ? propertyAccess + ".HasValue ? (" + propertyAccess + ".Value ? \"Yes\" : \"No\") : \"\\u2014\""
                    : "(" + propertyAccess + " ? \"Yes\" : \"No\")",
            TypeCategory.DateTime => BuildDateTimeExpression(col, propertyAccess, relativeTimeWindowDays),
            TypeCategory.Enum =>
                col.IsNullable
                    ? propertyAccess + ".HasValue ? HumanizeEnumLabel(" + propertyAccess + ".Value.ToString()) : \"\\u2014\""
                    : "HumanizeEnumLabel(" + propertyAccess + ".ToString())",
            TypeCategory.Collection =>
                propertyAccess + " == null ? \"\\u2014\" : (System.Linq.Enumerable.Count(" + propertyAccess + ").ToString() + \" items\")",
            _ => "\"\\u2014\"",
        };
    }

    /// <summary>
    /// Story 6-1 review F6 — extracted from <see cref="FormatValueExpression"/> so the
    /// RelativeTime / FormatHint / nullable matrix is readable. Branches:
    /// <list type="bullet">
    /// <item>RelativeTime + nullable → guarded helper call with dash fallback.</item>
    /// <item>RelativeTime + non-nullable → direct helper call.</item>
    /// <item>Default DateTime + nullable → guarded ToString with dash fallback.</item>
    /// <item>Default DateTime + non-nullable → direct ToString.</item>
    /// </list>
    /// </summary>
    private static string BuildDateTimeExpression(ColumnModel col, string propertyAccess, int relativeTimeWindowDays) {
        string windowLiteral = relativeTimeWindowDays.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string format = col.FormatHint ?? "d";

        if (col.DisplayFormat == FieldDisplayFormat.RelativeTime) {
            return col.IsNullable
                ? propertyAccess + ".HasValue ? FormatRelativeTime(" + propertyAccess + ".Value, relativeNow, " + windowLiteral + ") : \"\\u2014\""
                : "FormatRelativeTime(" + propertyAccess + ", relativeNow, " + windowLiteral + ")";
        }

        return col.IsNullable
            ? propertyAccess + ".HasValue ? " + propertyAccess + ".Value.ToString(\"" + format + "\", CultureInfo.CurrentCulture) : \"\\u2014\""
            : propertyAccess + ".ToString(\"" + format + "\", CultureInfo.CurrentCulture)";
    }
}
