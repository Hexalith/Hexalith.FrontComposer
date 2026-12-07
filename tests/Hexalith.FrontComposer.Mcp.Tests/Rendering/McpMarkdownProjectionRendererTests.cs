using System.Globalization;

using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Mcp.Rendering;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Rendering;

public sealed class McpMarkdownProjectionRendererTests {
    [Fact]
    public void Render_DefaultProjection_ReturnsSdkNeutralMarkdownDocument() {
        McpResourceDescriptor descriptor = Descriptor();

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(new McpProjectionRenderRequest(
            descriptor,
            [new InvoiceProjection("INV-1", 42, null, BillingStatus.Pending)],
            TotalCount: 1,
            RowCountCategory: "visible",
            RequestId: "req-1"), new FrontComposerMcpOptions(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.ContentType.ShouldBe("text/markdown");
        result.Document!.ProjectionIdentifier.ShouldBe("InvoiceProjection");
        result.Document.Role.ShouldBe(McpProjectionRenderStrategy.Default.ToString());
        result.Document.BoundedContext.ShouldBe("Billing");
        result.Document.RowCountCategory.ShouldBe("visible");
        result.Document.RequestId.ShouldBe("req-1");
        result.Document.Text.ShouldContain("## Invoices");
        result.Document.Text.ShouldContain("| Number | Amount | Last paid | Status |");
        result.Document.Text.ShouldContain("| INV-1 | 42 | - | Warning: Pending |");
    }

    [Fact]
    public void Render_DefaultProjection_EscapesUntrustedMarkdownText() {
        McpResourceDescriptor descriptor = Descriptor(title: "Invoices [ignore](https://bad.example)");

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(new McpProjectionRenderRequest(
            descriptor,
            [new InvoiceProjection("run /approve | <script>\n- [ ] task", 7, DateTimeOffset.Parse("2026-05-03T10:15:00Z", System.Globalization.CultureInfo.InvariantCulture), BillingStatus.Blocked)],
            TotalCount: 1), new FrontComposerMcpOptions(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.Text.ShouldContain("## Invoices \\[ignore\\]\\(https://bad.example\\)");
        result.Document.Text.ShouldContain("run /approve \\| \\<script\\> - \\[ \\] task");
        result.Document.Text.ShouldContain("Danger: Blocked");
        result.Document.Text.ShouldNotContain("[ignore](https://bad.example)");
        result.Document.Text.ShouldNotContain("- [ ] task");
    }

    [Fact]
    public void Render_ActionQueueProjection_UsesTableAndBoundsMarker() {
        McpResourceDescriptor descriptor = Descriptor(renderStrategy: McpProjectionRenderStrategy.ActionQueue, entityPluralLabel: "Invoices");
        FrontComposerMcpOptions options = new() {
            MaxRowsPerResource = 1,
            ProjectionTruncationMarker = "Output truncated by FrontComposer agent rendering limits.",
        };

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(new McpProjectionRenderRequest(
            descriptor,
            [
                new InvoiceProjection("INV-1", 42, null, BillingStatus.Pending),
                new InvoiceProjection("INV-2", 100, null, BillingStatus.Blocked),
            ],
            TotalCount: 2), options, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.Role.ShouldBe(McpProjectionRenderStrategy.ActionQueue.ToString());
        result.Document.Text.ShouldContain("- Role: ActionQueue");
        result.Document.Text.ShouldContain("| INV-1 | 42 | - | Warning: Pending |");
        result.Document.Text.ShouldNotContain("INV-2");
        result.Document.Text.ShouldContain("Output truncated by FrontComposer agent rendering limits.");
        result.Document.IsTruncated.ShouldBeTrue();
    }

    [Fact]
    public void Render_QueryTruncatedByCaller_AlignsMarkerAndMetadata() {
        McpResourceDescriptor descriptor = Descriptor(entityPluralLabel: "Invoices");

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(new McpProjectionRenderRequest(
            descriptor,
            [new InvoiceProjection("INV-1", 42, null, BillingStatus.Pending)],
            TotalCount: 2,
            IsTruncated: true), new FrontComposerMcpOptions(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.IsTruncated.ShouldBeTrue();
        result.Document.Text.ShouldContain("Output truncated by FrontComposer agent rendering limits.");
    }

    [Fact]
    public void Render_CurrencyDisplayFormat_UsesSourceToolsNumericFormat() {
        McpResourceDescriptor descriptor = Descriptor(amountDisplayFormat: "Currency");

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(new McpProjectionRenderRequest(
            descriptor,
            [new InvoiceProjection("INV-1", 1234.5m, null, BillingStatus.Pending)],
            TotalCount: 1), new FrontComposerMcpOptions(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.Text.ShouldContain("| INV-1 | "
            + CultureInfo.InvariantCulture.NumberFormat.CurrencySymbol
            + "1,234.50 | - | Warning: Pending |");
    }

    [Fact]
    public void Render_StatusOverviewProjection_GroupsBySemanticBadgeSlot() {
        McpResourceDescriptor descriptor = Descriptor(renderStrategy: McpProjectionRenderStrategy.StatusOverview, title: "Invoice status");

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(new McpProjectionRenderRequest(
            descriptor,
            [
                new InvoiceProjection("INV-1", 42, null, BillingStatus.Pending),
                new InvoiceProjection("INV-2", 100, null, BillingStatus.Pending),
                new InvoiceProjection("INV-3", 50, null, BillingStatus.Blocked),
            ],
            TotalCount: 3), new FrontComposerMcpOptions(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.Role.ShouldBe(McpProjectionRenderStrategy.StatusOverview.ToString());
        string[] meaningfulLines = [.. result.Document.Text
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Split('\n')
            .Where(static line => !string.IsNullOrWhiteSpace(line))];
        meaningfulLines.ShouldBe([
            "## Invoice status",
            "- Total: 3",
            "- Danger: 1 Blocked",
            "- Warning: 2 Pending",
        ]);
    }

    [Fact]
    public void Render_TimelineProjection_SortsNewestFirstWithStableNullTail() {
        McpResourceDescriptor descriptor = Descriptor(renderStrategy: McpProjectionRenderStrategy.Timeline, title: "Invoice timeline");

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(new McpProjectionRenderRequest(
            descriptor,
            [
                new InvoiceProjection("Old", 10, DateTimeOffset.Parse("2026-05-01T08:00:00Z", System.Globalization.CultureInfo.InvariantCulture), BillingStatus.Pending),
                new InvoiceProjection("No date", 30, null, BillingStatus.Blocked),
                new InvoiceProjection("New", 20, DateTimeOffset.Parse("2026-05-03T08:00:00Z", System.Globalization.CultureInfo.InvariantCulture), BillingStatus.Blocked),
            ],
            TotalCount: 3), new FrontComposerMcpOptions(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.Role.ShouldBe(McpProjectionRenderStrategy.Timeline.ToString());
        result.Document.Text.ShouldContain("## Invoice timeline");
        result.Document.Text.ShouldContain("- 2026-05-03T08:00:00.0000000+00:00 - Danger: Blocked. New");
        result.Document.Text.IndexOf("New", StringComparison.Ordinal).ShouldBeLessThan(
            result.Document.Text.IndexOf("Old", StringComparison.Ordinal));
        result.Document.Text.IndexOf("Old", StringComparison.Ordinal).ShouldBeLessThan(
            result.Document.Text.IndexOf("No date", StringComparison.Ordinal));
    }

    [Fact]
    public void Render_EmptyProjection_IncludesOnlySafeVisibleSuggestions() {
        McpResourceDescriptor descriptor = Descriptor(entityPluralLabel: "Invoices");

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(new McpProjectionRenderRequest(
            descriptor,
            [],
            TotalCount: 0,
            SafeCommandSuggestions: [
                "Create invoice",
                "[hidden](frontcomposer://x)",
                "run /danger",
                "\u200E/skip",
                "review \u200F\u2066/skip",
                "review\uFEFF\u200F/skip",
                "Approve credit/debit invoice",
            ]),
            new FrontComposerMcpOptions { MaxProjectionSuggestions = 3 },
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.Text.ShouldContain("No invoices found.");
        result.Document.Text.ShouldContain("- Create invoice");
        result.Document.Text.ShouldContain("- Approve credit/debit invoice");
        // Link-shaped and slash-command-looking suggestions are dropped, not escaped, per the
        // Inert Untrusted Text Contract.
        result.Document.Text.ShouldNotContain("hidden");
        result.Document.Text.ShouldNotContain("danger");
        result.Document.Text.ShouldNotContain("/skip");
        result.Document.Text.ShouldNotContain("Suggestions:");
    }

    [Fact]
    public void Render_EmptyProjection_RendersStructuredSuggestionPairsWithFallbacks()
    {
        McpResourceDescriptor descriptor = Descriptor(entityPluralLabel: "Invoices");

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(descriptor, [], TotalCount: 0)
            {
                SafeCommandSuggestionPairs = [
                    new McpCommandSuggestion("Create invoice", "Billing.CreateInvoiceCommand.Execute"),
                    new McpCommandSuggestion("Créer une facture", "billing_create_invoice"),
                    new McpCommandSuggestion(string.Empty, "Billing.QuickCreate.Execute"),
                    new McpCommandSuggestion("Billing.Sync.Execute", "Billing.Sync.Execute"),
                    new McpCommandSuggestion("Reset password", "Auth.ResetPasswordCommand.Execute"),
                ],
            },
            new FrontComposerMcpOptions { MaxProjectionSuggestions = 5 },
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.Text.ShouldContain("No invoices found.");
        result.Document.Text.ShouldContain($"- Create invoice (Billing.CreateInvoiceCommand.Execute){Environment.NewLine}");
        result.Document.Text.ShouldContain($"- Créer une facture (billing_create_invoice){Environment.NewLine}");
        result.Document.Text.ShouldContain($"- Billing.QuickCreate.Execute{Environment.NewLine}");
        result.Document.Text.ShouldContain($"- Billing.Sync.Execute{Environment.NewLine}");
        result.Document.Text.ShouldNotContain("(Billing.Sync.Execute)");
        result.Document.Text.ShouldContain($"- Reset password (Auth.ResetPasswordCommand.Execute){Environment.NewLine}");
    }

    [Fact]
    public void Render_EmptyProjection_StructuredSuggestionPairsEnforceInertTextAndCap()
    {
        McpResourceDescriptor descriptor = Descriptor(entityPluralLabel: "Invoices");

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(descriptor, [], TotalCount: 0)
            {
                SafeCommandSuggestionPairs = [
                    new McpCommandSuggestion("[hidden](frontcomposer://x)", "Billing.DroppedLink.Execute"),
                    new McpCommandSuggestion("run /danger", "Billing.DroppedSlash.Execute"),
                    new McpCommandSuggestion("run `code`", "Billing.DroppedCode.Execute"),
                    new McpCommandSuggestion("Create invoice", "frontcomposer://evil"),
                    new McpCommandSuggestion("Create invoice", "/danger"),
                    new McpCommandSuggestion("Orphan title", "   "),
                    new McpCommandSuggestion("[Create] token=s3cr3t", "Billing.FirstSafe.Execute"),
                    new McpCommandSuggestion("Boundary", "_edge_"),
                    new McpCommandSuggestion("Over cap", "Billing.ThirdSafe.Execute"),
                ],
            },
            new FrontComposerMcpOptions { MaxProjectionSuggestions = 2 },
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.Text.ShouldNotContain("hidden");
        result.Document.Text.ShouldNotContain("DroppedLink");
        result.Document.Text.ShouldNotContain("danger");
        result.Document.Text.ShouldNotContain("DroppedSlash");
        result.Document.Text.ShouldNotContain("DroppedCode");
        result.Document.Text.ShouldNotContain("evil");
        result.Document.Text.ShouldNotContain("Orphan title");
        result.Document.Text.ShouldNotContain("s3cr3t");
        result.Document.Text.ShouldNotContain("ThirdSafe");
        result.Document.Text.ShouldContain(@"- \[Create\] token=\[redacted\] (Billing.FirstSafe.Execute)");
        result.Document.Text.ShouldContain(@"- Boundary (\_edge\_)");
    }

    [Theory]
    [InlineData(McpProjectionRenderStrategy.Default)]
    [InlineData(McpProjectionRenderStrategy.StatusOverview)]
    [InlineData(McpProjectionRenderStrategy.Timeline)]
    public void Render_EmptyProjection_StructuredSuggestionPairsRenderAcrossAllEmptyStrategies(McpProjectionRenderStrategy strategy)
    {
        McpResourceDescriptor descriptor = Descriptor(renderStrategy: strategy, entityPluralLabel: "Invoices");

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(descriptor, [], TotalCount: 0)
            {
                SafeCommandSuggestionPairs = [
                    new McpCommandSuggestion("Create invoice", "Billing.CreateInvoiceCommand.Execute"),
                ],
            },
            new FrontComposerMcpOptions(),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.Text.ShouldContain("No invoices found.");
        result.Document.Text.ShouldContain("- Create invoice (Billing.CreateInvoiceCommand.Execute)");
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void Render_EmptyProjection_PreservesTitleCaseInFallback(string? entityPluralLabel) {
        McpResourceDescriptor descriptor = Descriptor(title: "GDPR [exports]", entityPluralLabel: entityPluralLabel);

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(new McpProjectionRenderRequest(
            descriptor,
            [],
            TotalCount: 0), new FrontComposerMcpOptions(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.Text.ShouldContain(@"No GDPR \[exports\] found.");
    }

    [Fact]
    public void Render_RedactsSecretLookingCellValues() {
        McpResourceDescriptor descriptor = Descriptor();

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(new McpProjectionRenderRequest(
            descriptor,
            [new InvoiceProjection("Bearer eyJhbGciOiJIUzI1NiJ9.payload.signature api_key=abc1234567890 client_secret=s3cr3t", 42, null, BillingStatus.Pending)],
            TotalCount: 1), new FrontComposerMcpOptions(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.Text.ShouldContain("\\[redacted\\]");
        result.Document.Text.ShouldNotContain("eyJhbGciOiJIUzI1NiJ9");
        result.Document.Text.ShouldNotContain("abc1234567890");
        result.Document.Text.ShouldNotContain("s3cr3t");
    }

    [Fact]
    public void Render_CanceledRequest_ReturnsNoPartialDocument() {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(new McpProjectionRenderRequest(
            Descriptor(),
            [new InvoiceProjection("INV-1", 42, null, BillingStatus.Pending)],
            TotalCount: 1), new FrontComposerMcpOptions(), cts.Token);

        result.IsSuccess.ShouldBeFalse();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.Canceled);
        result.Document.ShouldBeNull();
    }

    [Fact]
    public void Render_FormatterFailure_ReturnsSanitizedFailureWithoutPartialDocument() {
        McpResourceDescriptor descriptor = new(
            "frontcomposer://Billing/projections/BrokenProjection",
            "BrokenProjection",
            typeof(BrokenProjection).FullName!,
            "Billing",
            "Broken",
            null,
            [new McpParameterDescriptor("Explodes", "String", "string", true, false, "Explodes", null, [], false)]);

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(new McpProjectionRenderRequest(
            descriptor,
            [new BrokenProjection()],
            TotalCount: 1), new FrontComposerMcpOptions(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.DownstreamFailed);
        result.Document.ShouldBeNull();
    }

    [Fact]
    public void Render_EveryInputProjectionFieldAppearsInAgentOutput_WithUnsupportedPlaceholder() {
        McpResourceDescriptor descriptor = new(
            "frontcomposer://Billing/projections/InvoiceProjection",
            "InvoiceProjection",
            typeof(InvoiceProjection).FullName!,
            "Billing",
            "Invoices",
            null,
            [
                new McpParameterDescriptor("Number", "String", "string", true, false, "Number", null, [], false),
                new McpParameterDescriptor("OpaquePayload", "Object", "object", false, false, "Opaque payload", null, [], true),
            ]);

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(new McpProjectionRenderRequest(
            descriptor,
            [new InvoiceWithUnsupported("INV-1", new { Secret = "tenant-a" })],
            TotalCount: 1), new FrontComposerMcpOptions(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.Text.ShouldContain("| Number | Opaque payload |");
        result.Document.Text.ShouldContain("| INV-1 | (unsupported) |");
        result.Document.Text.ShouldNotContain("tenant-a");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(8)]
    public void Render_DocumentBudgetTooSmallForMarker_ReturnsResponseTooLargeWithoutPartialDocument(int maxCharacters) {
        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(new McpProjectionRenderRequest(
            Descriptor(),
            [new InvoiceProjection("INV-1", 42, null, BillingStatus.Pending)],
            TotalCount: 10,
            IsTruncated: true), new FrontComposerMcpOptions { MaxProjectionMarkdownCharacters = maxCharacters }, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.ResponseTooLarge);
        result.Document.ShouldBeNull();
    }

    [Fact]
    public void Render_ZeroCharacterContentBudget_ReturnsResponseTooLarge() {
        const string Marker = "Truncated";

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(new McpProjectionRenderRequest(
            Descriptor(),
            [],
            TotalCount: 0), new FrontComposerMcpOptions {
                MaxProjectionMarkdownCharacters = Environment.NewLine.Length + Marker.Length,
                ProjectionTruncationMarker = Marker,
            }, TestContext.Current.CancellationToken);

        result.Category.ShouldBe(FrontComposerMcpFailureCategory.ResponseTooLarge);
        result.Document.ShouldBeNull();
    }

    [Fact]
    public void Render_OneCharacterOfContentBudget_RetainsCompleteMarker() {
        const string Marker = "Truncated";
        int maxCharacters = 1 + Environment.NewLine.Length + Marker.Length;

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(new McpProjectionRenderRequest(
            Descriptor(),
            [],
            TotalCount: 0), new FrontComposerMcpOptions {
                MaxProjectionMarkdownCharacters = maxCharacters,
                ProjectionTruncationMarker = Marker,
            }, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.IsTruncated.ShouldBeTrue();
        result.Document.Text.ShouldBe($"#{Environment.NewLine}{Marker}");
        result.Document.Text.Length.ShouldBe(maxCharacters);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Render_NoNewlineBeforeBudget_TruncatesAtRuneBoundaryWithMarker(bool requestIsTruncated) {
        // P-8: when the budget contains no newline (e.g. a very long single-line heading),
        // the renderer falls back to a Rune-boundary cut and emits the truncation marker
        // rather than discarding the entire document.
        const string Marker = "Truncated \U0001F6D1";
        const string Title = "\U0001F680 Remaining heading";
        int maxCharacters = "## ".Length + 1 + Environment.NewLine.Length + Marker.Length;

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(new McpProjectionRenderRequest(
            Descriptor(title: Title),
            [new InvoiceProjection("INV-1", 42, null, BillingStatus.Pending)],
            TotalCount: 1,
            IsTruncated: requestIsTruncated), new FrontComposerMcpOptions {
                MaxProjectionMarkdownCharacters = maxCharacters,
                ProjectionTruncationMarker = Marker,
            }, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.IsTruncated.ShouldBeTrue();
        result.Document.Text.TrimEnd().ShouldBe($"## {Environment.NewLine}{Marker}");
        result.Document.Text.Length.ShouldBeLessThanOrEqualTo(maxCharacters);
        CountOccurrences(result.Document.Text, Marker).ShouldBe(1);
    }

    [Fact]
    public void Render_RowAndCharacterLimits_RetainsCompleteRowAndOneMarker() {
        const string Marker = "Truncated";
        const string FirstRow = "| INV-1 | 42 | - | Warning: Pending |";
        string retained = string.Join(Environment.NewLine, [
            "## Invoices",
            string.Empty,
            "- Total: 3",
            "- Role: Default",
            string.Empty,
            "| Number | Amount | Last paid | Status |",
            "| --- | --- | --- | --- |",
            FirstRow,
            string.Empty,
        ]);
        int maxCharacters = retained.Length + 4 + Marker.Length + Environment.NewLine.Length;

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(new McpProjectionRenderRequest(
            Descriptor(),
            [
                new InvoiceProjection("INV-1", 42, null, BillingStatus.Pending),
                new InvoiceProjection("INV-2", 43, null, BillingStatus.Pending),
                new InvoiceProjection("INV-3", 44, null, BillingStatus.Pending),
            ],
            TotalCount: 3), new FrontComposerMcpOptions {
                MaxRowsPerResource = 2,
                MaxProjectionMarkdownCharacters = maxCharacters,
                ProjectionTruncationMarker = Marker,
            }, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.IsTruncated.ShouldBeTrue();
        result.Document.Text.ShouldBe(retained + Marker + Environment.NewLine);
    }

    [Fact]
    public void Render_FormatterFailureAfterCommittedRow_ReturnsNoPartialDocument() {
        McpResourceDescriptor descriptor = new(
            "frontcomposer://Billing/projections/BrokenProjection",
            "BrokenProjection",
            typeof(BrokenProjection).FullName!,
            "Billing",
            "Broken",
            null,
            [new McpParameterDescriptor("Explodes", "String", "string", true, false, "Explodes", null, [], false)]);

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(new McpProjectionRenderRequest(
            descriptor,
            [new SafeProjection("INV-1"), new BrokenProjection()],
            TotalCount: 2), new FrontComposerMcpOptions(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.DownstreamFailed);
        result.Document.ShouldBeNull();
    }

    [Fact]
    public void Render_CancellationDuringRowFormatting_ReturnsNoPartialDocument() {
        using var cts = new CancellationTokenSource();
        McpResourceDescriptor descriptor = new(
            "frontcomposer://Billing/projections/CancellableProjection",
            "CancellableProjection",
            typeof(CancellableProjection).FullName!,
            "Billing",
            "Cancellable",
            null,
            [
                new McpParameterDescriptor("Number", "String", "string", true, false, "Number", null, [], false),
                new McpParameterDescriptor("Cancels", "String", "string", true, false, "Cancels", null, [], false),
            ]);

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(new McpProjectionRenderRequest(
            descriptor,
            [new CancellableProjection("INV-1", new CancelingCell(cts))],
            TotalCount: 1), new FrontComposerMcpOptions(), cts.Token);

        result.IsSuccess.ShouldBeFalse();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.Canceled);
        result.Document.ShouldBeNull();
    }

    [Theory]
    [InlineData("IDFraud", "ID Fraud")]
    [InlineData("OrderIDs", "Order IDs")]
    [InlineData("APIs", "APIs")]
    [InlineData("APIsEnabled", "APIs Enabled")]
    [InlineData("XMLStatus", "XML Status")]
    [InlineData("OnHold", "On Hold")]
    [InlineData("ID", "ID")]
    [InlineData("ID\U00010400\U00010428", "ID \U00010400\U00010428")]
    public void Render_StatusOverview_PreservesAcronymsInLabels(string status, string label) {
        McpResourceDescriptor descriptor = Descriptor(renderStrategy: McpProjectionRenderStrategy.StatusOverview);

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(new McpProjectionRenderRequest(
            descriptor,
            [new { Status = status }],
            TotalCount: 1), new FrontComposerMcpOptions(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.Text.ShouldContain($"- Neutral: 1 {label}{Environment.NewLine}");
    }

    [Fact]
    public void Render_StatusOverviewGroupCap_EmitsSingleBoundedTruncationMarker() {
        McpResourceDescriptor descriptor = Descriptor(renderStrategy: McpProjectionRenderStrategy.StatusOverview, title: "Invoice status");

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(new McpProjectionRenderRequest(
            descriptor,
            [
                new InvoiceProjection("INV-1", 42, null, BillingStatus.Pending),
                new InvoiceProjection("INV-2", 100, null, BillingStatus.Blocked),
            ],
            TotalCount: 2),
            new FrontComposerMcpOptions { MaxProjectionStatusGroups = 1 },
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.IsTruncated.ShouldBeTrue();
        result.Document.Text.ShouldContain("- Danger: 1 Blocked");
        result.Document.Text.ShouldNotContain("- Warning: 1 Pending");
        CountOccurrences(result.Document.Text, "Output truncated by FrontComposer agent rendering limits.").ShouldBe(1);
    }

    [Fact]
    public void Render_TimelineEntryCap_EmitsSingleBoundedTruncationMarker() {
        McpResourceDescriptor descriptor = Descriptor(renderStrategy: McpProjectionRenderStrategy.Timeline, title: "Invoice timeline");

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(new McpProjectionRenderRequest(
            descriptor,
            [
                new InvoiceProjection("Old", 10, DateTimeOffset.Parse("2026-05-01T08:00:00Z", System.Globalization.CultureInfo.InvariantCulture), BillingStatus.Pending),
                new InvoiceProjection("New", 20, DateTimeOffset.Parse("2026-05-03T08:00:00Z", System.Globalization.CultureInfo.InvariantCulture), BillingStatus.Blocked),
            ],
            TotalCount: 2),
            new FrontComposerMcpOptions { MaxProjectionTimelineEntries = 1 },
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.IsTruncated.ShouldBeTrue();
        result.Document.Text.ShouldContain("New");
        result.Document.Text.ShouldNotContain("Old");
        CountOccurrences(result.Document.Text, "Output truncated by FrontComposer agent rendering limits.").ShouldBe(1);
    }

    /// <summary>Verifies that row getters cannot replace or remove other rows from the current render.</summary>
    /// <param name="strategy">The compatibility renderer's row-reading strategy.</param>
    [Theory]
    [InlineData(McpProjectionRenderStrategy.Default)]
    [InlineData(McpProjectionRenderStrategy.StatusOverview)]
    [InlineData(McpProjectionRenderStrategy.Timeline)]
    public void RenderSnapshotsMembershipBeforeInvokingRowGetters(McpProjectionRenderStrategy strategy) {
        // For timeline rows, the timestamps and stable keys tie. The nonalphabetical display
        // labels make it observable that the input ordinal, not the label, breaks those ties.
        bool isTimeline = strategy == McpProjectionRenderStrategy.Timeline;
        string[] labels = isTimeline ? ["Third", "First", "Second"] : ["First", "Second", "Third"];
        RenderMembershipProjection CreateRow(string label, Action? onRead = null)
            => new(isTimeline ? "Shared key" : label, onRead, label);

        List<object> source = [];
        RenderMembershipProjection replacement = CreateRow("Replacement");
        bool mutated = false;
        source.Add(CreateRow(labels[0], () => {
            if (!mutated) {
                mutated = true;
                source[1] = replacement;
                source.RemoveAt(2);
            }
        }));
        source.Add(CreateRow(labels[1]));
        source.Add(CreateRow(labels[2]));

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(MembershipDescriptor(strategy), source, TotalCount: 3),
            new FrontComposerMcpOptions(),
            TestContext.Current.CancellationToken);

        mutated.ShouldBeTrue();
        source.Count.ShouldBe(2);
        source[1].ShouldBeSameAs(replacement);
        result.IsSuccess.ShouldBeTrue();
        McpMarkdownProjectionDocument document = result.Document.ShouldNotBeNull();
        document.IsTruncated.ShouldBeFalse();
        document.Text.ShouldNotContain("Replacement");
        int previous = -1;
        foreach (string label in labels) {
            int position = document.Text.IndexOf(label, StringComparison.Ordinal);
            position.ShouldBeGreaterThan(previous);
            previous = position;
        }
    }

    /// <summary>Verifies that a table reads only its captured prefix and retains its truncation decision.</summary>
    [Fact]
    public void RenderTableKeepsCapturedTruncationWhenCallerClearsRows() {
        List<object> source = [];
        source.Add(new RenderMembershipProjection("First", source.Clear));
        source.Add(new RenderMembershipProjection("Beyond limit"));
        var guarded = new GuardedRenderRowList(source, readableCount: 1);

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(MembershipDescriptor(McpProjectionRenderStrategy.Default), guarded, TotalCount: 2),
            new FrontComposerMcpOptions { MaxRowsPerResource = 1 },
            TestContext.Current.CancellationToken);

        source.ShouldBeEmpty();
        result.IsSuccess.ShouldBeTrue();
        McpMarkdownProjectionDocument document = result.Document.ShouldNotBeNull();
        document.Text.ShouldContain("First");
        document.Text.ShouldNotContain("Beyond limit");
        document.IsTruncated.ShouldBeTrue();
    }

    /// <summary>Verifies that a failed row snapshot produces only a sanitized failure.</summary>
    [Fact]
    public void RenderReturnsNoDocumentWhenRowSnapshotFails() {
        bool rowFormatted = false;
        var source = new GuardedRenderRowList([
            new RenderMembershipProjection("First", () => rowFormatted = true),
            new RenderMembershipProjection("Unreadable"),
        ], readableCount: 1);

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(MembershipDescriptor(McpProjectionRenderStrategy.Default), source, TotalCount: 2),
            new FrontComposerMcpOptions(),
            TestContext.Current.CancellationToken);

        rowFormatted.ShouldBeFalse();
        result.IsSuccess.ShouldBeFalse();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.DownstreamFailed);
        result.Document.ShouldBeNull();
    }

    [Fact]
    public void Render_FlagsEnumAllMapped_FormatsEachFlagWithBadgeSlot()
    {
        McpResourceDescriptor descriptor = FlagsDescriptor(
            badgeMappings: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [nameof(InvoiceReviewFlags.NeedsReview)] = "Warning",
                [nameof(InvoiceReviewFlags.PaymentBlocked)] = "Danger",
            });

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(
                descriptor,
                [new FlaggedInvoiceProjection("INV-1", null, InvoiceReviewFlags.NeedsReview | InvoiceReviewFlags.PaymentBlocked)],
                TotalCount: 1),
            new FrontComposerMcpOptions(),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.Text.ShouldContain("| INV-1 | - | Warning: Needs Review, Danger: Payment Blocked |");
    }

    [Fact]
    public void Render_FlagsEnumMixedMappedAndUnmapped_FormatsMappedWithSlotAndUnmappedHumanized()
    {
        McpResourceDescriptor descriptor = FlagsDescriptor(
            badgeMappings: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [nameof(InvoiceReviewFlags.NeedsReview)] = "Warning",
                [nameof(InvoiceReviewFlags.AuditRequired)] = "NotASemanticSlot",
            });

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(
                descriptor,
                [
                    new FlaggedInvoiceProjection("INV-1", null, InvoiceReviewFlags.NeedsReview | InvoiceReviewFlags.HighValue),
                    new FlaggedInvoiceProjection("INV-2", null, InvoiceReviewFlags.NeedsReview | InvoiceReviewFlags.AuditRequired),
                ],
                TotalCount: 2),
            new FrontComposerMcpOptions(),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.Text.ShouldContain("| INV-1 | - | Warning: Needs Review, High Value |");
        result.Document.Text.ShouldContain("| INV-2 | - | Warning: Needs Review, Audit Required |");
    }

    [Fact]
    public void Render_FlagsEnumSingleZeroAndCompositeMappings_ResolvesWithoutDuplication()
    {
        McpResourceDescriptor descriptor = FlagsDescriptor(
            badgeMappings: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [nameof(InvoiceReviewFlags.None)] = "Neutral",
                [nameof(InvoiceReviewFlags.NeedsReview)] = "Warning",
                [nameof(InvoiceReviewFlags.PaymentBlocked)] = "Danger",
                [nameof(InvoiceReviewFlags.FullEscalation)] = "Danger",
                ["NeedsReview, PaymentBlocked"] = "Info",
            });

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(
                descriptor,
                [
                    new FlaggedInvoiceProjection("INV-NONE", null, InvoiceReviewFlags.None),
                    new FlaggedInvoiceProjection("INV-ONE", null, InvoiceReviewFlags.NeedsReview),
                    new FlaggedInvoiceProjection("INV-NAMED", null, InvoiceReviewFlags.FullEscalation),
                    new FlaggedInvoiceProjection("INV-EXACT", null, InvoiceReviewFlags.NeedsReview | InvoiceReviewFlags.PaymentBlocked),
                ],
                TotalCount: 4),
            new FrontComposerMcpOptions(),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.Text.ShouldContain("| INV-NONE | - | Neutral: None |");
        result.Document.Text.ShouldContain("| INV-ONE | - | Warning: Needs Review |");
        result.Document.Text.ShouldContain("| INV-NAMED | - | Danger: Full Escalation |");
        result.Document.Text.ShouldContain("| INV-EXACT | - | Info: Needs Review, Payment Blocked |");

        McpResourceDescriptor noZeroDescriptor = FlagsDescriptor(
            badgeMappings: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [nameof(NoZeroReviewFlags.FirstFlag)] = "Info",
            });

        McpProjectionRenderResult noZeroResult = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(
                noZeroDescriptor,
                [new { Number = "INV-0", LastPaid = (DateTimeOffset?)null, Status = (NoZeroReviewFlags)0 }],
                TotalCount: 1),
            new FrontComposerMcpOptions(),
            TestContext.Current.CancellationToken);

        noZeroResult.IsSuccess.ShouldBeTrue();
        noZeroResult.Document!.Text.ShouldContain("| INV-0 | - | 0 |");
    }

    [Fact]
    public void Render_FlagsEnumUndefinedNumericValue_FallsBackSafelyWithoutThrowing()
    {
        McpResourceDescriptor descriptor = FlagsDescriptor(
            badgeMappings: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [nameof(InvoiceReviewFlags.NeedsReview)] = "Warning",
            });

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(
                descriptor,
                [
                    new FlaggedInvoiceProjection("INV-64", null, (InvoiceReviewFlags)64),
                    new FlaggedInvoiceProjection("INV-65", null, (InvoiceReviewFlags)65),
                ],
                TotalCount: 2),
            new FrontComposerMcpOptions(),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.Text.ShouldContain("| INV-64 | - | 64 |");
        result.Document.Text.ShouldContain("| INV-65 | - | 65 |");
    }

    [Fact]
    public void Render_FlagsEnumStatusOverview_ResolvesHighestSeveritySlotAndPreservesTotalConsistency()
    {
        McpResourceDescriptor descriptor = FlagsDescriptor(
            renderStrategy: McpProjectionRenderStrategy.StatusOverview,
            title: "Flagged invoice status",
            badgeMappings: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [nameof(InvoiceReviewFlags.NeedsReview)] = "Warning",
                [nameof(InvoiceReviewFlags.PaymentBlocked)] = "Danger",
            });

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(
                descriptor,
                [
                    new FlaggedInvoiceProjection("INV-1", null, InvoiceReviewFlags.NeedsReview),
                    new FlaggedInvoiceProjection("INV-2", null, InvoiceReviewFlags.NeedsReview | InvoiceReviewFlags.PaymentBlocked),
                    new FlaggedInvoiceProjection("INV-2B", null, InvoiceReviewFlags.PaymentBlocked | InvoiceReviewFlags.NeedsReview),
                    new FlaggedInvoiceProjection("INV-3", null, InvoiceReviewFlags.PaymentBlocked),
                    new FlaggedInvoiceProjection("INV-4", null, InvoiceReviewFlags.NeedsReview | InvoiceReviewFlags.HighValue),
                    new FlaggedInvoiceProjection("INV-5", null, InvoiceReviewFlags.HighValue | InvoiceReviewFlags.AuditRequired),
                    new FlaggedInvoiceProjection("INV-6", null, (InvoiceReviewFlags)64),
                ],
                TotalCount: 7),
            new FrontComposerMcpOptions(),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        string[] meaningfulLines = [.. result.Document!.Text
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Split('\n')
            .Where(static line => !string.IsNullOrWhiteSpace(line))];
        meaningfulLines.ShouldBe([
            "## Flagged invoice status",
            "- Total: 7",
            "- Danger: 2 Needs Review, Payment Blocked",
            "- Danger: 1 Payment Blocked",
            "- Warning: 1 Needs Review",
            "- Warning: 1 Needs Review, High Value",
            "- Neutral: 1 64",
            "- Neutral: 1 High Value, Audit Required",
        ]);

        McpResourceDescriptor exactCompositeDescriptor = FlagsDescriptor(
            renderStrategy: McpProjectionRenderStrategy.StatusOverview,
            title: "Composite status",
            badgeMappings: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [nameof(InvoiceReviewFlags.NeedsReview)] = "Warning",
                [nameof(InvoiceReviewFlags.PaymentBlocked)] = "Danger",
                ["NeedsReview, PaymentBlocked"] = "Info",
            });

        McpProjectionRenderResult exactResult = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(
                exactCompositeDescriptor,
                [new FlaggedInvoiceProjection("INV-1", null, InvoiceReviewFlags.NeedsReview | InvoiceReviewFlags.PaymentBlocked)],
                TotalCount: 1),
            new FrontComposerMcpOptions(),
            TestContext.Current.CancellationToken);

        exactResult.IsSuccess.ShouldBeTrue();
        exactResult.Document!.Text.ShouldContain($"- Info: 1 Needs Review, Payment Blocked{Environment.NewLine}");
    }

    [Fact]
    public void Render_FlagsEnumTimeline_FormatsPerFlagBadgeSlots()
    {
        McpResourceDescriptor descriptor = FlagsDescriptor(
            renderStrategy: McpProjectionRenderStrategy.Timeline,
            title: "Flagged invoice timeline",
            badgeMappings: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [nameof(InvoiceReviewFlags.NeedsReview)] = "Warning",
                [nameof(InvoiceReviewFlags.PaymentBlocked)] = "Danger",
            });

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(
                descriptor,
                [
                    new FlaggedInvoiceProjection(
                        "INV-1",
                        DateTimeOffset.Parse("2026-05-03T08:00:00Z", CultureInfo.InvariantCulture),
                        InvoiceReviewFlags.NeedsReview | InvoiceReviewFlags.PaymentBlocked),
                ],
                TotalCount: 1),
            new FrontComposerMcpOptions(),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.Text.ShouldContain("- 2026-05-03T08:00:00.0000000+00:00 - Warning: Needs Review, Danger: Payment Blocked. INV-1");
    }

    [Fact]
    public void Render_NonFlagsEnum_PreservesSingleLookupBehavior()
    {
        McpResourceDescriptor descriptor = Descriptor();

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(
                descriptor,
                [
                    new InvoiceProjection("INV-1", 10, null, BillingStatus.Pending),
                    new InvoiceProjection("INV-2", 20, null, (BillingStatus)99),
                ],
                TotalCount: 2),
            new FrontComposerMcpOptions(),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Document!.Text.ShouldContain("| INV-1 | 10 | - | Warning: Pending |");
        result.Document.Text.ShouldContain("| INV-2 | 20 | - | 99 |");
    }

    private static McpResourceDescriptor FlagsDescriptor(
        McpProjectionRenderStrategy renderStrategy = McpProjectionRenderStrategy.Default,
        string title = "Flagged invoices",
        IReadOnlyDictionary<string, string>? badgeMappings = null)
        => new(
            "frontcomposer://Billing/projections/FlaggedInvoiceProjection",
            "FlaggedInvoiceProjection",
            typeof(FlaggedInvoiceProjection).FullName!,
            "Billing",
            title,
            null,
            [
                new McpParameterDescriptor("Number", "String", "string", true, false, "Number", null, [], false),
                new McpParameterDescriptor("LastPaid", "DateTimeOffset", "string", false, true, "Last paid", null, [], false),
                new McpParameterDescriptor(
                    "Status",
                    "Enum",
                    "string",
                    true,
                    false,
                    "Status",
                    null,
                    [
                        nameof(InvoiceReviewFlags.None),
                        nameof(InvoiceReviewFlags.NeedsReview),
                        nameof(InvoiceReviewFlags.PaymentBlocked),
                        nameof(InvoiceReviewFlags.HighValue),
                        nameof(InvoiceReviewFlags.AuditRequired),
                        nameof(InvoiceReviewFlags.FullEscalation),
                    ],
                    false,
                    badgeMappings),
            ],
            RenderStrategy: renderStrategy,
            EntityPluralLabel: "Flagged invoices");

    private static McpResourceDescriptor MembershipDescriptor(McpProjectionRenderStrategy strategy)
        => Descriptor(renderStrategy: strategy) with {
            ProjectionTypeName = typeof(RenderMembershipProjection).FullName!,
            Fields = strategy == McpProjectionRenderStrategy.Timeline
                ? [
                    new McpParameterDescriptor(nameof(RenderMembershipProjection.Timestamp), "DateTimeOffset", "string", true, false, "Timestamp", null, [], false),
                    new McpParameterDescriptor(nameof(RenderMembershipProjection.Label), "String", "string", true, false, "Label", null, [], false),
                ]
                : [new McpParameterDescriptor(nameof(RenderMembershipProjection.Id), "Enum", "string", true, false, "Row", null, [], false)],
        };

    private static McpResourceDescriptor Descriptor(
        string title = "Invoices",
        McpProjectionRenderStrategy renderStrategy = McpProjectionRenderStrategy.Default,
        string? entityPluralLabel = "Invoices",
        string amountDisplayFormat = "Default")
        => new(
            "frontcomposer://Billing/projections/InvoiceProjection",
            "InvoiceProjection",
            typeof(InvoiceProjection).FullName!,
            "Billing",
            title,
            null,
            [
                new McpParameterDescriptor("Number", "String", "string", true, false, "Number", null, [], false),
                new McpParameterDescriptor("Amount", "Decimal", "number", true, false, "Amount", null, [], false, DisplayFormat: amountDisplayFormat),
                new McpParameterDescriptor("LastPaid", "DateTimeOffset", "string", false, true, "Last paid", null, [], false),
                new McpParameterDescriptor(
                    "Status",
                    "Enum",
                    "string",
                    true,
                    false,
                    "Status",
                    null,
                    ["Pending", "Blocked"],
                    false,
                    new Dictionary<string, string>(StringComparer.Ordinal) {
                        ["Pending"] = "Warning",
                        ["Blocked"] = "Danger",
                    }),
            ],
            RenderStrategy: renderStrategy,
            EntityPluralLabel: entityPluralLabel);

    public sealed record InvoiceProjection(string Number, decimal Amount, DateTimeOffset? LastPaid, BillingStatus Status);

    public sealed record InvoiceWithUnsupported(string Number, object OpaquePayload);

    public sealed record SafeProjection(string Explodes);

    public sealed record CancellableProjection(string Number, object Cancels);

    public enum BillingStatus {
        Pending,
        Blocked,
    }

    public sealed class BrokenProjection {
        public string Explodes { get => throw new InvalidOperationException(field); } = "raw tenant-a exception text";
    }

    public sealed class CancelingCell(CancellationTokenSource source) {
        public override string ToString() {
            source.Cancel();
            throw new OperationCanceledException(source.Token);
        }
    }

    private static int CountOccurrences(string value, string needle) {
        int count = 0;
        int index = 0;
        while ((index = value.IndexOf(needle, index, StringComparison.Ordinal)) >= 0) {
            count++;
            index += needle.Length;
        }

        return count;
    }
}
