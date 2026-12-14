using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json.Nodes;

using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Mcp.Invocation;
using Hexalith.FrontComposer.Mcp.Rendering;
using Hexalith.FrontComposer.Mcp.Tests.Logging;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using NSubstitute;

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
        result.Document!.Text.ShouldContain("## Invoices \\[ignore\\](https://bad.example)");
        result.Document.Text.ShouldContain("run /approve \\| \\<script\\> - \\[ \\] task");
        result.Document.Text.ShouldContain("Danger: Blocked");
        result.Document.Text.ShouldNotContain("[ignore](https://bad.example)");
        result.Document.Text.ShouldNotContain("- [ ] task");
    }

    [Fact]
    public void Render_ParenthesizedProseAndUnsupportedValues_PreservesParenthesesWithoutBackslashNoise()
    {
        McpResourceDescriptor descriptor = new(
            "frontcomposer://Billing/projections/InvoiceWithTags",
            "InvoiceWithTags",
            typeof(InvoiceWithTags).FullName!,
            "Billing",
            "Invoices (USD)",
            null,
            [
                new McpParameterDescriptor("Number", "String", "string", true, false, "Customer (2026)", null, [], false),
                new McpParameterDescriptor("Tags", "Array", "array", false, false, "Tags (Raw)", null, [], false),
                new McpParameterDescriptor(
                    "Status",
                    "Enum",
                    "string",
                    true,
                    false,
                    "Status",
                    null,
                    [nameof(BillingStatus.Pending)],
                    false,
                    new Dictionary<string, string>(StringComparer.Ordinal)
                    {
                        [nameof(BillingStatus.Pending)] = "Warning",
                    })
                {
                    EnumDisplayNames = new Dictionary<string, string>(StringComparer.Ordinal)
                    {
                        [nameof(BillingStatus.Pending)] = "Invoice (Draft)",
                    },
                },
            ],
            EntityPluralLabel: "Invoices (USD)");

        McpProjectionRenderResult tableResult = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(
                descriptor,
                [new InvoiceWithTags("Acme (West)", ["a", "b"], BillingStatus.Pending)],
                TotalCount: 1),
            new FrontComposerMcpOptions(),
            TestContext.Current.CancellationToken);

        tableResult.IsSuccess.ShouldBeTrue();
        tableResult.Document!.Text.ShouldContain("## Invoices (USD)");
        tableResult.Document.Text.ShouldContain("| Customer (2026) | Tags (Raw) | Status |");
        tableResult.Document.Text.ShouldContain("| Acme (West) | (unsupported) | Warning: Invoice (Draft) |");
        tableResult.Document.Text.ShouldNotContain("\\(");
        tableResult.Document.Text.ShouldNotContain("\\)");

        McpProjectionRenderResult emptyResult = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(
                descriptor,
                [],
                TotalCount: 0,
                SafeCommandSuggestions: ["Create invoice (Draft)"]),
            new FrontComposerMcpOptions(),
            TestContext.Current.CancellationToken);

        emptyResult.IsSuccess.ShouldBeTrue();
        emptyResult.Document!.Text.ShouldContain("No invoices (usd) found.");
        emptyResult.Document.Text.ShouldContain("- Create invoice (Draft)");
        emptyResult.Document.Text.ShouldNotContain("\\(");
        emptyResult.Document.Text.ShouldNotContain("\\)");
    }

    [Theory]
    [InlineData("(USD)", "(USD)")]
    [InlineData("Invoice (Draft)", "Invoice (Draft)")]
    [InlineData("(unsupported)", "(unsupported)")]
    [InlineData("[click](https://evil.example)", @"\[click\](https://evil.example)")]
    [InlineData("![img](https://evil.example/x.png)", @"\!\[img\](https://evil.example/x.png)")]
    [InlineData("[x][1]", @"\[x\]\[1\]")]
    [InlineData("<https://evil.example>", @"\<https://evil.example\>")]
    [InlineData("<a href=\"https://evil.example\">click</a>", @"\<a href=""https://evil.example""\>click\</a\>")]
    [InlineData(@"\[click](https://evil.example)", @"\\\[click\](https://evil.example)")]
    [InlineData(@"\\[click](https://evil.example)", @"\\\\\[click\](https://evil.example)")]
    public void EscapeMarkdownText_LinkImageHtmlAndBackslashTricks_RemainInertWithoutEscapingParentheses(
        string input,
        string expected)
    {
        string actual = McpMarkdownProjectionRenderer.EscapeMarkdownText(input);

        actual.ShouldBe(expected);
        actual.ShouldNotContain("[click](");
        actual.ShouldNotContain("![img](");
        actual.ShouldNotContain("[x][1]");

        for (int i = 0; i < actual.Length; i++)
        {
            if (actual[i] is '[' or ']' or '!' or '<' or '>' or '`')
            {
                int backslashes = 0;
                for (int j = i - 1; j >= 0 && actual[j] == '\\'; j--)
                {
                    backslashes++;
                }

                (backslashes % 2).ShouldBe(1, $"Delimiter '{actual[i]}' at index {i} in '{actual}' must remain backslash-escaped.");
            }
        }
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
        result.ContentType.ShouldBeNull();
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
        result.ContentType.ShouldBeNull();
        result.Document.ShouldBeNull();
        result.ToString().ShouldNotContain("raw tenant-a exception text");
        result.ToString().ShouldNotContain("tenant-a");
    }

    /// <summary>
    /// Verifies that formatter and getter failures carrying outer and inner canary secrets never leak into
    /// <see cref="McpProjectionRenderResult"/> across single-item, collection, summary, and timeline strategies.
    /// </summary>
    /// <param name="strategy">The render strategy under test.</param>
    /// <param name="throwFromFormatter">Whether the exception originates in cell formatting rather than property access.</param>
    /// <param name="includeCommittedRow">Whether a safe row precedes the failing row.</param>
    [Theory]
    [InlineData(McpProjectionRenderStrategy.Default, false, false)]
    [InlineData(McpProjectionRenderStrategy.Default, true, true)]
    [InlineData(McpProjectionRenderStrategy.DetailRecord, false, false)]
    [InlineData(McpProjectionRenderStrategy.DetailRecord, true, false)]
    [InlineData(McpProjectionRenderStrategy.StatusOverview, false, false)]
    [InlineData(McpProjectionRenderStrategy.StatusOverview, true, true)]
    [InlineData(McpProjectionRenderStrategy.Timeline, false, false)]
    [InlineData(McpProjectionRenderStrategy.Timeline, true, true)]
    public void RenderFormatterFailureSanitizesDirectAndInnerExceptionCanariesAcrossStrategies(
        McpProjectionRenderStrategy strategy,
        bool throwFromFormatter,
        bool includeCommittedRow)
    {
        const string OuterCanary = "CANARY_OUTER_TENANT_9f2a8c_SECRET";
        const string InnerCanary = "CANARY_INNER_PII_4b7e1d_TOKEN";
        const string SafeRowMarker = "SAFE-COMMITTED-ROW";
        McpResourceDescriptor descriptor = CanaryDescriptor(strategy);
        CanaryThrowingProjection failingRow = new(
            () => new InvalidOperationException(
                $"Formatter failed for {OuterCanary}",
                new FormatException($"Inner detail {InnerCanary}")),
            throwFromFormatter);
        object[] items = includeCommittedRow
            ? [new CanaryThrowingProjection(safeValue: SafeRowMarker), failingRow]
            : [failingRow];

        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(descriptor, items, TotalCount: items.Length),
            new FrontComposerMcpOptions(),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.DownstreamFailed);
        result.ContentType.ShouldBeNull();
        result.Document.ShouldBeNull();
        string renderedResult = result.ToString();
        renderedResult.ShouldNotContain(OuterCanary);
        renderedResult.ShouldNotContain(InnerCanary);
        renderedResult.ShouldNotContain(SafeRowMarker);
    }

    /// <summary>
    /// Verifies end-to-end through <see cref="FrontComposerMcpProjectionReader.ReadAsync"/> that default-renderer
    /// formatter failures return a sanitized failure envelope and never leak outer or inner canary secrets into logs.
    /// </summary>
    /// <param name="strategy">The render strategy under test.</param>
    /// <param name="throwFromFormatter">Whether the exception originates in cell formatting rather than property access.</param>
    /// <param name="includeInnerException">Whether the thrown exception carries a nested inner exception canary.</param>
    /// <param name="includeCommittedRow">Whether a safe row precedes the failing row.</param>
    [Theory]
    [InlineData(McpProjectionRenderStrategy.Default, false, false, true)]
    [InlineData(McpProjectionRenderStrategy.Default, true, true, true)]
    [InlineData(McpProjectionRenderStrategy.DetailRecord, false, true, false)]
    [InlineData(McpProjectionRenderStrategy.StatusOverview, true, true, false)]
    [InlineData(McpProjectionRenderStrategy.Timeline, true, true, true)]
    public async Task ReadAsyncDefaultRendererFormatterFailureSanitizesEnvelopeAndLogsNoSecretsAsync(
        McpProjectionRenderStrategy strategy,
        bool throwFromFormatter,
        bool includeInnerException,
        bool includeCommittedRow)
    {
        const string OuterCanary = "CANARY_READER_OUTER_8e3d1a_SECRET";
        const string InnerCanary = "CANARY_READER_INNER_2c6f9b_PII";
        const string SafeRowMarker = "SAFE-COMMITTED-ROW";
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        McpResourceDescriptor descriptor = CanaryDescriptor(strategy);
        CanaryThrowingProjection failingRow = new(
            () => includeInnerException
                ? new InvalidOperationException(
                    $"Formatter failed for {OuterCanary}",
                    new FormatException($"Inner detail {InnerCanary}"))
                : new InvalidOperationException($"Formatter failed for {OuterCanary}"),
            throwFromFormatter);
        CanaryThrowingProjection[] items = includeCommittedRow
            ? [new CanaryThrowingProjection(safeValue: SafeRowMarker), failingRow]
            : [failingRow];
        CapturingLogger<FrontComposerMcpProjectionReader> logger = new();

        await using ServiceProvider provider = BuildCanaryReaderServices(
            descriptor,
            items,
            logger,
            cancellationToken);
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult result = await reader.ReadAsync(descriptor.ProtocolUri, cancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.DownstreamFailed);
        result.Text.ShouldBe("Projection data is temporarily unavailable.");
        result.Text.ShouldNotContain(OuterCanary);
        result.Text.ShouldNotContain(InnerCanary);
        result.Text.ShouldNotContain(SafeRowMarker);
        result.Text.ShouldNotContain("tenant-canary-scope");
        result.Text.ShouldNotContain("agent-canary-scope");

        JsonObject payload = result.StructuredContent.ShouldNotBeNull();
        payload["category"]?.GetValue<string>().ShouldBe("downstream_failed");
        payload["message"]?.GetValue<string>().ShouldBe("Projection data is temporarily unavailable.");
        payload["docsCode"]?.GetValue<string>().ShouldBe("HFC-MCP-PROJECTION-DOWNSTREAM-FAILED");
        string payloadJson = payload.ToJsonString();
        payloadJson.ShouldNotContain(OuterCanary);
        payloadJson.ShouldNotContain(InnerCanary);
        payloadJson.ShouldNotContain(SafeRowMarker);
        payloadJson.ShouldNotContain("tenant-canary-scope");
        payloadJson.ShouldNotContain("agent-canary-scope");

        logger.Entries.ShouldBeEmpty();
    }

    /// <summary>
    /// Verifies end-to-end through <see cref="FrontComposerMcpProjectionReader.ReadAsync"/> that an escaping
    /// renderer or formatter exception activates the logger spy, logs only bounded failure metadata with a null
    /// exception object, and never leaks outer or inner canary secrets into logs or the returned failure envelope.
    /// </summary>
    /// <param name="strategy">The render strategy under test.</param>
    /// <param name="wrapInTargetInvocation">Whether the escaping exception is wrapped in a <see cref="TargetInvocationException"/>.</param>
    /// <param name="includeInnerException">Whether the failure carries a nested inner exception canary.</param>
    /// <param name="includeCommittedRow">Whether multiple projection rows are supplied.</param>
    [Theory]
    [InlineData(McpProjectionRenderStrategy.DetailRecord, false, false, false)]
    [InlineData(McpProjectionRenderStrategy.Default, false, true, true)]
    [InlineData(McpProjectionRenderStrategy.StatusOverview, false, true, false)]
    [InlineData(McpProjectionRenderStrategy.Timeline, true, true, true)]
    public async Task ReadAsyncEscapingRendererFailureLogsSanitizedWarningWithoutCanaryLeakAsync(
        McpProjectionRenderStrategy strategy,
        bool wrapInTargetInvocation,
        bool includeInnerException,
        bool includeCommittedRow)
    {
        const string OuterCanary = "CANARY_LOG_OUTER_7a4c2e_SECRET";
        const string InnerCanary = "CANARY_LOG_INNER_5d9b1f_PII";
        const string SafeRowMarker = "SAFE-COMMITTED-ROW";
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        McpResourceDescriptor descriptor = CanaryDescriptor(strategy);
        CanaryThrowingProjection[] items = includeCommittedRow
            ? [new CanaryThrowingProjection(safeValue: SafeRowMarker), new CanaryThrowingProjection(safeValue: "ROW-2")]
            : [new CanaryThrowingProjection(safeValue: SafeRowMarker)];
        Exception exceptionToThrow = includeInnerException
            ? new InvalidOperationException(
                $"Formatter failed for {OuterCanary}",
                new FormatException($"Inner detail {InnerCanary}"))
            : new InvalidOperationException($"Formatter failed for {OuterCanary}");
        if (wrapInTargetInvocation)
        {
            exceptionToThrow = new TargetInvocationException($"Wrapper {OuterCanary}", exceptionToThrow);
        }

        IFrontComposerMcpProjectionRenderer escapingRenderer = Substitute.For<IFrontComposerMcpProjectionRenderer>();
        _ = escapingRenderer.Render(
                Arg.Any<McpProjectionRenderRequest>(),
                Arg.Any<FrontComposerMcpOptions>(),
                cancellationToken)
            .Returns(_ => throw exceptionToThrow);

        CapturingLogger<FrontComposerMcpProjectionReader> logger = new();
        await using ServiceProvider provider = BuildCanaryReaderServices(
            descriptor,
            items,
            logger,
            cancellationToken,
            escapingRenderer);
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult result = await reader.ReadAsync(descriptor.ProtocolUri, cancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.DownstreamFailed);
        result.Text.ShouldBe("Projection data is temporarily unavailable.");
        result.Text.ShouldNotContain(OuterCanary);
        result.Text.ShouldNotContain(InnerCanary);
        result.Text.ShouldNotContain(SafeRowMarker);
        result.Text.ShouldNotContain("tenant-canary-scope");
        result.Text.ShouldNotContain("agent-canary-scope");

        JsonObject payload = result.StructuredContent.ShouldNotBeNull();
        payload["category"]?.GetValue<string>().ShouldBe("downstream_failed");
        payload["message"]?.GetValue<string>().ShouldBe("Projection data is temporarily unavailable.");
        payload["docsCode"]?.GetValue<string>().ShouldBe("HFC-MCP-PROJECTION-DOWNSTREAM-FAILED");
        string payloadJson = payload.ToJsonString();
        payloadJson.ShouldNotContain(OuterCanary);
        payloadJson.ShouldNotContain(InnerCanary);
        payloadJson.ShouldNotContain(SafeRowMarker);
        payloadJson.ShouldNotContain("tenant-canary-scope");
        payloadJson.ShouldNotContain("agent-canary-scope");

        CapturedLogEntry entry = logger.Entries.ShouldHaveSingleItem();
        entry.Level.ShouldBe(LogLevel.Warning);
        entry.EventId.Id.ShouldBe(8312);
        entry.Exception.ShouldBeNull();
        entry.State["Category"].ShouldBe(nameof(FrontComposerMcpFailureCategory.DownstreamFailed));
        entry.State["ExceptionType"].ShouldBe(exceptionToThrow.GetType().FullName);
        entry.Message.ShouldContain("MCP projection reader failed closed");
        entry.Message.ShouldNotContain(OuterCanary);
        entry.Message.ShouldNotContain(InnerCanary);
        entry.Message.ShouldNotContain(SafeRowMarker);
        entry.Message.ShouldNotContain("tenant-canary-scope");
        entry.Message.ShouldNotContain("agent-canary-scope");
        foreach (KeyValuePair<string, object?> pair in entry.State)
        {
            pair.Key.ShouldNotContain(OuterCanary);
            pair.Key.ShouldNotContain(InnerCanary);
            string renderedValue = pair.Value?.ToString() ?? string.Empty;
            renderedValue.ShouldNotContain(OuterCanary);
            renderedValue.ShouldNotContain(InnerCanary);
            renderedValue.ShouldNotContain(SafeRowMarker);
            renderedValue.ShouldNotContain("tenant-canary-scope");
            renderedValue.ShouldNotContain("agent-canary-scope");
        }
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
        result.ContentType.ShouldBeNull();
        result.Document.ShouldBeNull();
    }

    [Theory]
    [InlineData(FrontComposerMcpFailureCategory.UnsupportedRender)]
    [InlineData(FrontComposerMcpFailureCategory.Canceled)]
    [InlineData(FrontComposerMcpFailureCategory.ResponseTooLarge)]
    [InlineData(FrontComposerMcpFailureCategory.DownstreamFailed)]
    public void McpProjectionRenderResult_Failure_SetsNullContentTypeAndDocument(FrontComposerMcpFailureCategory category)
    {
        McpProjectionRenderResult result = McpProjectionRenderResult.Failure(category);

        result.IsSuccess.ShouldBeFalse();
        result.Category.ShouldBe(category);
        result.ContentType.ShouldBeNull();
        result.Document.ShouldBeNull();
    }

    [Fact]
    public void McpProjectionRenderResult_Success_SetsMarkdownContentTypeAndRejectsNullDocument()
    {
        McpMarkdownProjectionDocument document = new(
            "InvoiceProjection",
            McpProjectionRenderStrategy.Default.ToString(),
            "Billing",
            "visible",
            IsTruncated: false,
            RequestId: "req-1",
            CorrelationId: null,
            Text: "## Invoices");

        McpProjectionRenderResult result = McpProjectionRenderResult.Success(document);

        result.IsSuccess.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.None);
        result.ContentType.ShouldBe("text/markdown");
        result.Document.ShouldBeSameAs(document);
        _ = Should.Throw<ArgumentNullException>(() => McpProjectionRenderResult.Success(null!));
    }

    [Fact]
    public void Render_UnsupportedRenderStrategy_ReturnsNullContentTypeAndDocument()
    {
        McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(
                Descriptor(renderStrategy: McpProjectionRenderStrategy.Dashboard),
                [new InvoiceProjection("INV-1", 42, null, BillingStatus.Pending)],
                TotalCount: 1),
            new FrontComposerMcpOptions(),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnsupportedRender);
        result.ContentType.ShouldBeNull();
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
        result.ContentType.ShouldBeNull();
        result.Document.ShouldBeNull();
        result.ToString().ShouldNotContain("raw tenant-a exception text");
        result.ToString().ShouldNotContain("tenant-a");
        result.ToString().ShouldNotContain("INV-1");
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
        result.ContentType.ShouldBeNull();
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
        result.ContentType.ShouldBeNull();
        result.Document.ShouldBeNull();
    }

    /// <summary>
    /// Verifies case-insensitive badge lookup survives snapshotting and subsequent source mutations.
    /// </summary>
    [Fact]
    public void ProjectionSnapshot_CaseInsensitiveBadges_RendersAfterSourceMutation()
    {
        StringComparer comparer = StringComparer.OrdinalIgnoreCase;
        Dictionary<string, string> original = new(comparer) { ["needsreview"] = "Warning" };
        IReadOnlyDictionary<string, string>[] mappings =
        [
            original,
            new ConcurrentDictionary<string, string>(original, comparer),
            new OrderedDictionary<string, string>(original, comparer),
            new SortedDictionary<string, string>(original, comparer),
            new SortedList<string, string>(original, comparer),
            original.ToFrozenDictionary(comparer),
            original.ToImmutableDictionary(comparer),
            original.ToImmutableSortedDictionary(comparer),
            original.ToImmutableDictionary(comparer).ToBuilder(),
            original.ToImmutableSortedDictionary(comparer).ToBuilder(),
        ];

        foreach (IReadOnlyDictionary<string, string> mapping in mappings)
        {
            McpResourceDescriptor descriptor = FlagsDescriptor(badgeMappings: mapping);
            McpResourceDescriptor snapshot = FrontComposerMcpProjectionDescriptorSnapshot.FromDescriptor(descriptor).ToDescriptor();
            mapping[nameof(InvoiceReviewFlags.NeedsReview)].ShouldBe("Warning");
            snapshot.Fields[^1].BadgeMappings.ShouldNotBeNull()[nameof(InvoiceReviewFlags.NeedsReview)].ShouldBe("Warning");
            if (mapping is IDictionary<string, string> { IsReadOnly: false } mutable)
            {
                mutable.Clear();
            }

            McpProjectionRenderResult result = McpMarkdownProjectionRenderer.Render(
                new McpProjectionRenderRequest(
                    snapshot,
                    [new FlaggedInvoiceProjection("INV-1", null, InvoiceReviewFlags.NeedsReview)],
                    TotalCount: 1),
                new FrontComposerMcpOptions(),
                TestContext.Current.CancellationToken);

            result.IsSuccess.ShouldBeTrue();
            result.Document!.Text.ShouldContain("Warning: Needs Review");
        }
    }

    /// <summary>
    /// Verifies ordinal keys stay distinct and opaque dictionaries retain the ordinal fallback.
    /// </summary>
    [Fact]
    public void ProjectionSnapshot_OrdinalAndOpaqueMaps_UsesOrdinalLookups()
    {
        Dictionary<string, string> ordinal = new(StringComparer.Ordinal)
        {
            ["NeedsReview"] = "Warning",
            ["needsreview"] = "Danger",
        };
        McpResourceDescriptor descriptor = FlagsDescriptor(badgeMappings: ordinal);
        IReadOnlyDictionary<string, string> copy = FrontComposerMcpProjectionDescriptorSnapshot
            .FromDescriptor(descriptor).Fields[^1].BadgeMappings.ShouldNotBeNull();
        copy["NeedsReview"].ShouldBe("Warning");
        copy["needsreview"].ShouldBe("Danger");

        Dictionary<string, string> source = new(StringComparer.OrdinalIgnoreCase) { ["needsreview"] = "Warning" };
        descriptor = FlagsDescriptor(badgeMappings: new ReadOnlyDictionary<string, string>(source));
        copy = FrontComposerMcpProjectionDescriptorSnapshot.FromDescriptor(descriptor).Fields[^1].BadgeMappings.ShouldNotBeNull();
        source.Clear();
        copy["needsreview"].ShouldBe("Warning");
        copy.ContainsKey("NeedsReview").ShouldBeFalse();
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

    [Fact]
    public void Render_EnumDisplayNames_HonorsConfiguredAndRuntimeDisplayAttributesAcrossStrategies()
    {
        McpResourceDescriptor tableDescriptor = DisplayEnumDescriptor(
            renderStrategy: McpProjectionRenderStrategy.Default,
            badgeMappings: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [nameof(DisplayAnnotatedStatus.PendingReview)] = "Warning",
                [nameof(DisplayAnnotatedStatus.Approved)] = "Success",
                [nameof(DisplayAnnotatedStatus.ManuallyOverridden)] = "Info",
            },
            enumDisplayNames: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [nameof(DisplayAnnotatedStatus.ManuallyOverridden)] = "Descriptor Override Label",
                [nameof(DisplayAnnotatedStatus.PendingReview)] = "   ",
            });

        McpProjectionRenderResult tableResult = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(
                tableDescriptor,
                [
                    new DisplayEnumProjection("ORD-1", DateTimeOffset.Parse("2026-05-03T08:00:00Z", CultureInfo.InvariantCulture), DisplayAnnotatedStatus.PendingReview),
                    new DisplayEnumProjection("ORD-2", DateTimeOffset.Parse("2026-05-03T09:00:00Z", CultureInfo.InvariantCulture), DisplayAnnotatedStatus.Approved),
                    new DisplayEnumProjection("ORD-3", DateTimeOffset.Parse("2026-05-03T10:00:00Z", CultureInfo.InvariantCulture), DisplayAnnotatedStatus.ManuallyOverridden),
                    new DisplayEnumProjection("ORD-4", DateTimeOffset.Parse("2026-05-03T11:00:00Z", CultureInfo.InvariantCulture), DisplayAnnotatedStatus.PlainFallbackState),
                    new DisplayEnumProjection("ORD-5", DateTimeOffset.Parse("2026-05-03T12:00:00Z", CultureInfo.InvariantCulture), (DisplayAnnotatedStatus)999),
                ],
                TotalCount: 5),
            new FrontComposerMcpOptions(),
            TestContext.Current.CancellationToken);

        tableResult.IsSuccess.ShouldBeTrue();
        tableResult.Document!.Text.ShouldContain("| ORD-1 | 2026-05-03T08:00:00.0000000+00:00 | Warning: Awaiting Manager Review |");
        tableResult.Document.Text.ShouldContain("| ORD-2 | 2026-05-03T09:00:00.0000000+00:00 | Success: Ready to Ship |");
        tableResult.Document.Text.ShouldContain("| ORD-3 | 2026-05-03T10:00:00.0000000+00:00 | Info: Descriptor Override Label |");
        tableResult.Document.Text.ShouldContain("| ORD-4 | 2026-05-03T11:00:00.0000000+00:00 | Plain Fallback State |");
        tableResult.Document.Text.ShouldContain("| ORD-5 | 2026-05-03T12:00:00.0000000+00:00 | 999 |");

        McpResourceDescriptor timelineDescriptor = tableDescriptor with { RenderStrategy = McpProjectionRenderStrategy.Timeline };
        McpProjectionRenderResult timelineResult = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(
                timelineDescriptor,
                [
                    new DisplayEnumProjection("ORD-1", DateTimeOffset.Parse("2026-05-03T08:00:00Z", CultureInfo.InvariantCulture), DisplayAnnotatedStatus.PendingReview),
                    new DisplayEnumProjection("ORD-3", DateTimeOffset.Parse("2026-05-03T10:00:00Z", CultureInfo.InvariantCulture), DisplayAnnotatedStatus.ManuallyOverridden),
                ],
                TotalCount: 2),
            new FrontComposerMcpOptions(),
            TestContext.Current.CancellationToken);

        timelineResult.IsSuccess.ShouldBeTrue();
        timelineResult.Document!.Text.ShouldContain("- 2026-05-03T10:00:00.0000000+00:00 - Info: Descriptor Override Label. ORD-3");
        timelineResult.Document.Text.ShouldContain("- 2026-05-03T08:00:00.0000000+00:00 - Warning: Awaiting Manager Review. ORD-1");

        McpResourceDescriptor statusDescriptor = tableDescriptor with { RenderStrategy = McpProjectionRenderStrategy.StatusOverview };
        McpProjectionRenderResult statusResult = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(
                statusDescriptor,
                [
                    new DisplayEnumProjection("ORD-1", null, DisplayAnnotatedStatus.PendingReview),
                    new DisplayEnumProjection("ORD-1B", null, DisplayAnnotatedStatus.PendingReview),
                    new DisplayEnumProjection("ORD-2", null, DisplayAnnotatedStatus.Approved),
                    new DisplayEnumProjection("ORD-3", null, DisplayAnnotatedStatus.ManuallyOverridden),
                    new DisplayEnumProjection("ORD-4", null, DisplayAnnotatedStatus.PlainFallbackState),
                ],
                TotalCount: 5),
            new FrontComposerMcpOptions(),
            TestContext.Current.CancellationToken);

        statusResult.IsSuccess.ShouldBeTrue();
        statusResult.Document!.Text.ShouldContain("- Warning: 2 Awaiting Manager Review");
        statusResult.Document.Text.ShouldContain("- Success: 1 Ready to Ship");
        statusResult.Document.Text.ShouldContain("- Info: 1 Descriptor Override Label");
        statusResult.Document.Text.ShouldContain("- Neutral: 1 Plain Fallback State");
    }

    [Fact]
    public void Render_EnumDisplayResourceType_ResolvesDynamicallyByCultureAndFallsBackOnResourceErrors()
    {
        McpResourceDescriptor descriptor = new(
            "frontcomposer://Billing/projections/LocalizedEnumProjection",
            "LocalizedEnumProjection",
            typeof(LocalizedEnumProjection).FullName!,
            "Billing",
            "Localized orders",
            null,
            [
                new McpParameterDescriptor("Number", "String", "string", true, false, "Number", null, [], false),
                new McpParameterDescriptor(
                    "Status",
                    "Enum",
                    "string",
                    true,
                    false,
                    "Status",
                    null,
                    [
                        nameof(LocalizedOrderStatus.PendingApproval),
                        nameof(LocalizedOrderStatus.MissingResourceKey),
                        nameof(LocalizedOrderStatus.EmptyResourceValue),
                        nameof(LocalizedOrderStatus.ThrowingResourceGetter),
                    ],
                    false,
                    new Dictionary<string, string>(StringComparer.Ordinal)
                    {
                        [nameof(LocalizedOrderStatus.PendingApproval)] = "Warning",
                    }),
            ],
            RenderStrategy: McpProjectionRenderStrategy.Default,
            EntityPluralLabel: "Localized orders");

        CultureInfo previousUi = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
            McpProjectionRenderResult english = McpMarkdownProjectionRenderer.Render(
                new McpProjectionRenderRequest(
                    descriptor,
                    [
                        new LocalizedEnumProjection("ORD-1", LocalizedOrderStatus.PendingApproval),
                        new LocalizedEnumProjection("ORD-2", LocalizedOrderStatus.MissingResourceKey),
                        new LocalizedEnumProjection("ORD-3", LocalizedOrderStatus.EmptyResourceValue),
                        new LocalizedEnumProjection("ORD-4", LocalizedOrderStatus.ThrowingResourceGetter),
                    ],
                    TotalCount: 4),
                new FrontComposerMcpOptions(),
                TestContext.Current.CancellationToken);

            english.IsSuccess.ShouldBeTrue();
            english.Document!.Text.ShouldContain("| ORD-1 | Warning: Pending Approval English |");
            english.Document.Text.ShouldContain("| ORD-2 | Missing Resource Key |");
            english.Document.Text.ShouldContain("| ORD-3 | Empty Resource Value |");
            english.Document.Text.ShouldContain("| ORD-4 | Throwing Resource Getter |");

            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-FR");
            McpProjectionRenderResult french = McpMarkdownProjectionRenderer.Render(
                new McpProjectionRenderRequest(
                    descriptor,
                    [new LocalizedEnumProjection("ORD-1", LocalizedOrderStatus.PendingApproval)],
                    TotalCount: 1),
                new FrontComposerMcpOptions(),
                TestContext.Current.CancellationToken);

            french.IsSuccess.ShouldBeTrue();
            french.Document!.Text.ShouldContain("| ORD-1 | Warning: En attente d'approbation |");

            McpResourceDescriptor frenchOverviewDescriptor = descriptor with { RenderStrategy = McpProjectionRenderStrategy.StatusOverview };
            McpProjectionRenderResult frenchOverview = McpMarkdownProjectionRenderer.Render(
                new McpProjectionRenderRequest(
                    frenchOverviewDescriptor,
                    [
                        new LocalizedEnumProjection("ORD-1", LocalizedOrderStatus.PendingApproval),
                        new LocalizedEnumProjection("ORD-2", LocalizedOrderStatus.MissingResourceKey),
                    ],
                    TotalCount: 2),
                new FrontComposerMcpOptions(),
                TestContext.Current.CancellationToken);

            frenchOverview.IsSuccess.ShouldBeTrue();
            frenchOverview.Document!.Text.ShouldContain("- Warning: 1 En attente d'approbation");
            frenchOverview.Document.Text.ShouldContain("- Neutral: 1 Missing Resource Key");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousUi;
        }
    }

    [Fact]
    public void Render_FlagsEnumWithDisplayAttributes_CombinesPerFlagLabelsAndBadgeMappings()
    {
        Dictionary<string, string> badges = new(StringComparer.Ordinal)
        {
            [nameof(DisplayAnnotatedMarkers.NeedsReview)] = "Warning",
            [nameof(DisplayAnnotatedMarkers.PaymentBlocked)] = "Danger",
        };
        McpResourceDescriptor descriptor = new(
            "frontcomposer://Billing/projections/DisplayFlaggedProjection",
            "DisplayFlaggedProjection",
            typeof(DisplayFlaggedProjection).FullName!,
            "Billing",
            "Flagged display invoices",
            null,
            [
                new McpParameterDescriptor("Number", "String", "string", true, false, "Number", null, [], false),
                new McpParameterDescriptor("OccurredAt", "DateTimeOffset", "string", false, true, "Occurred at", null, [], false),
                new McpParameterDescriptor(
                    "Flags",
                    "Enum",
                    "string",
                    true,
                    false,
                    "Flags",
                    null,
                    [
                        nameof(DisplayAnnotatedMarkers.None),
                        nameof(DisplayAnnotatedMarkers.NeedsReview),
                        nameof(DisplayAnnotatedMarkers.PaymentBlocked),
                        nameof(DisplayAnnotatedMarkers.HighValue),
                    ],
                    false,
                    badges)
                {
                    EnumDisplayNames = new Dictionary<string, string>(StringComparer.Ordinal)
                    {
                        [nameof(DisplayAnnotatedMarkers.HighValue)] = "VIP Amount",
                    },
                },
            ],
            RenderStrategy: McpProjectionRenderStrategy.Default,
            EntityPluralLabel: "Flagged display invoices");

        DateTimeOffset ts = DateTimeOffset.Parse("2026-05-03T08:00:00Z", CultureInfo.InvariantCulture);
        DisplayFlaggedProjection[] rows =
        [
            new DisplayFlaggedProjection("INV-1", ts, DisplayAnnotatedMarkers.NeedsReview | DisplayAnnotatedMarkers.PaymentBlocked | DisplayAnnotatedMarkers.HighValue),
        ];

        McpProjectionRenderResult table = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(descriptor, rows, TotalCount: 1),
            new FrontComposerMcpOptions(),
            TestContext.Current.CancellationToken);

        table.IsSuccess.ShouldBeTrue();
        table.Document!.Text.ShouldContain("| INV-1 | 2026-05-03T08:00:00.0000000+00:00 | Warning: Awaiting Review, Danger: Payment On Hold, VIP Amount |");

        McpProjectionRenderResult timeline = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(descriptor with { RenderStrategy = McpProjectionRenderStrategy.Timeline }, rows, TotalCount: 1),
            new FrontComposerMcpOptions(),
            TestContext.Current.CancellationToken);

        timeline.IsSuccess.ShouldBeTrue();
        timeline.Document!.Text.ShouldContain("- 2026-05-03T08:00:00.0000000+00:00 - Warning: Awaiting Review, Danger: Payment On Hold, VIP Amount. INV-1");

        McpProjectionRenderResult overview = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(descriptor with { RenderStrategy = McpProjectionRenderStrategy.StatusOverview }, rows, TotalCount: 1),
            new FrontComposerMcpOptions(),
            TestContext.Current.CancellationToken);

        overview.IsSuccess.ShouldBeTrue();
        overview.Document!.Text.ShouldContain("- Danger: 1 Awaiting Review, Payment On Hold, VIP Amount");
    }

    [Fact]
    public void Render_EnumDisplayLabelsWithSensitiveOrMarkdownContent_RedactsAndEscapesInTableAndStatusOverview()
    {
        McpResourceDescriptor descriptor = DisplayEnumDescriptor(
            renderStrategy: McpProjectionRenderStrategy.Default,
            badgeMappings: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [nameof(DisplayAnnotatedStatus.AdversarialDisplay)] = "Danger",
            },
            enumDisplayNames: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [nameof(DisplayAnnotatedStatus.PendingReview)] = "Hold | [click](https://evil.example) api_key=topsecret123",
            });

        DisplayEnumProjection[] rows =
        [
            new DisplayEnumProjection("ORD-1", null, DisplayAnnotatedStatus.PendingReview),
            new DisplayEnumProjection("ORD-2", null, DisplayAnnotatedStatus.AdversarialDisplay),
        ];

        McpProjectionRenderResult table = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(descriptor, rows, TotalCount: 2),
            new FrontComposerMcpOptions(),
            TestContext.Current.CancellationToken);

        table.IsSuccess.ShouldBeTrue();
        table.Document!.Text.ShouldNotContain("topsecret123");
        table.Document.Text.ShouldNotContain("secret-jwt-value");
        table.Document.Text.ShouldNotContain("[click](https://evil.example)");
        table.Document.Text.ShouldContain("api\\_key=\\[redacted\\]");
        table.Document.Text.ShouldContain("Bearer \\[redacted\\]");
        table.Document.Text.ShouldContain("\\|");

        McpProjectionRenderResult overview = McpMarkdownProjectionRenderer.Render(
            new McpProjectionRenderRequest(descriptor with { RenderStrategy = McpProjectionRenderStrategy.StatusOverview }, rows, TotalCount: 2),
            new FrontComposerMcpOptions(),
            TestContext.Current.CancellationToken);

        overview.IsSuccess.ShouldBeTrue();
        overview.Document!.Text.ShouldNotContain("topsecret123");
        overview.Document.Text.ShouldNotContain("secret-jwt-value");
        overview.Document.Text.ShouldNotContain("[click](https://evil.example)");
        overview.Document.Text.ShouldContain("api\\_key=\\[redacted\\]");
        overview.Document.Text.ShouldContain("Bearer \\[redacted\\]");
        overview.Document.Text.ShouldContain("\\|");
    }

    private static McpResourceDescriptor CanaryDescriptor(McpProjectionRenderStrategy strategy)
        => new(
            "frontcomposer://Billing/projections/CanaryThrowingProjection",
            "CanaryThrowingProjection",
            typeof(CanaryThrowingProjection).FullName!,
            "Billing",
            "Canary invoices",
            null,
            [
                new McpParameterDescriptor("Explodes", "String", "string", true, false, "Explodes", null, [], false),
                new McpParameterDescriptor("OccurredAt", "DateTimeOffset", "string", true, false, "Occurred at", null, [], false),
                new McpParameterDescriptor(
                    "Status",
                    "Enum",
                    "string",
                    true,
                    false,
                    "Status",
                    null,
                    ["Pending"],
                    false,
                    new Dictionary<string, string>(StringComparer.Ordinal)
                    {
                        ["Pending"] = "Warning",
                    }),
            ],
            RenderStrategy: strategy,
            EntityPluralLabel: "Canary invoices");

    private static ServiceProvider BuildCanaryReaderServices(
        McpResourceDescriptor descriptor,
        CanaryThrowingProjection[] items,
        CapturingLogger<FrontComposerMcpProjectionReader> logger,
        CancellationToken cancellationToken,
        IFrontComposerMcpProjectionRenderer? renderer = null)
    {
        IQueryService query = Substitute.For<IQueryService>();
        _ = query.QueryAsync<CanaryThrowingProjection>(Arg.Any<QueryRequest>(), cancellationToken)
            .Returns(new QueryResult<CanaryThrowingProjection>(items, items.Length, null));
        IFrontComposerMcpAgentContextAccessor contextAccessor = Substitute.For<IFrontComposerMcpAgentContextAccessor>();
        _ = contextAccessor.GetContext().Returns(new FrontComposerMcpAgentContext(
            "tenant-canary-scope",
            "agent-canary-scope",
            new ClaimsPrincipal(new ClaimsIdentity(authenticationType: "test"))));

        ServiceCollection services = [];
        _ = services.AddSingleton(query);
        _ = services.Configure<FrontComposerMcpOptions>(options =>
            options.Manifests.Add(new McpManifest("frontcomposer.mcp.v1", [], [descriptor])));
        _ = services.AddSingleton<FrontComposerMcpDescriptorRegistry>();
        _ = services.AddScoped<IFrontComposerMcpAgentContextAccessor>(_ => contextAccessor);
        _ = services.AddScoped<FrontComposerMcpProjectionReader>();
        _ = services.AddSingleton<IFrontComposerMcpResourceVisibilityGate, AllowAllResourceVisibilityGate>();
        _ = services.AddSingleton<ILogger<FrontComposerMcpProjectionReader>>(logger);
        if (renderer is not null)
        {
            _ = services.AddSingleton(renderer);
        }
        else
        {
            _ = services.AddSingleton<IFrontComposerMcpProjectionRenderer, DefaultFrontComposerMcpProjectionRenderer>();
        }

        return services.BuildServiceProvider();
    }

    private static McpResourceDescriptor DisplayEnumDescriptor(
        McpProjectionRenderStrategy renderStrategy,
        IReadOnlyDictionary<string, string>? badgeMappings = null,
        IReadOnlyDictionary<string, string>? enumDisplayNames = null)
        => new(
            "frontcomposer://Billing/projections/DisplayEnumProjection",
            "DisplayEnumProjection",
            typeof(DisplayEnumProjection).FullName!,
            "Billing",
            "Display orders",
            null,
            [
                new McpParameterDescriptor("Number", "String", "string", true, false, "Number", null, [], false),
                new McpParameterDescriptor("OccurredAt", "DateTimeOffset", "string", false, true, "Occurred at", null, [], false),
                new McpParameterDescriptor(
                    "Status",
                    "Enum",
                    "string",
                    true,
                    false,
                    "Status",
                    null,
                    [
                        nameof(DisplayAnnotatedStatus.PendingReview),
                        nameof(DisplayAnnotatedStatus.Approved),
                        nameof(DisplayAnnotatedStatus.ManuallyOverridden),
                        nameof(DisplayAnnotatedStatus.PlainFallbackState),
                        nameof(DisplayAnnotatedStatus.AdversarialDisplay),
                    ],
                    false,
                    badgeMappings)
                {
                    EnumDisplayNames = enumDisplayNames,
                },
            ],
            RenderStrategy: renderStrategy,
            EntityPluralLabel: "Display orders");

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

    public sealed record InvoiceWithTags(string Number, IReadOnlyList<string> Tags, BillingStatus Status);

    public sealed record SafeProjection(string Explodes);

    public sealed record CancellableProjection(string Number, object Cancels);

    public enum BillingStatus {
        Pending,
        Blocked,
    }

    public sealed record DisplayEnumProjection(string Number, DateTimeOffset? OccurredAt, DisplayAnnotatedStatus Status);

    public enum DisplayAnnotatedStatus
    {
        [Display(Name = "Awaiting Manager Review")]
        PendingReview,

        [Display(Name = "  Ready to Ship  ")]
        Approved,

        [Display(Name = "Runtime Label Should Be Overridden")]
        ManuallyOverridden,

        PlainFallbackState,

        [Display(Name = "Escalated | Bearer secret-jwt-value [run](https://evil.example)")]
        AdversarialDisplay,
    }

    public sealed record LocalizedEnumProjection(string Number, LocalizedOrderStatus Status);

    public static class LocalizedEnumResources
    {
        public static string PendingApprovalLabel
            => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fr"
                ? "En attente d'approbation"
                : "Pending Approval English";

        public static string EmptyLabel => "   ";

        public static string ThrowingLabel => throw new InvalidOperationException("Resource load failed");
    }

    public enum LocalizedOrderStatus
    {
        [Display(Name = nameof(LocalizedEnumResources.PendingApprovalLabel), ResourceType = typeof(LocalizedEnumResources))]
        PendingApproval,

        [Display(Name = "NonExistentResourceProperty", ResourceType = typeof(LocalizedEnumResources))]
        MissingResourceKey,

        [Display(Name = nameof(LocalizedEnumResources.EmptyLabel), ResourceType = typeof(LocalizedEnumResources))]
        EmptyResourceValue,

        [Display(Name = nameof(LocalizedEnumResources.ThrowingLabel), ResourceType = typeof(LocalizedEnumResources))]
        ThrowingResourceGetter,
    }

    public sealed record DisplayFlaggedProjection(string Number, DateTimeOffset? OccurredAt, DisplayAnnotatedMarkers Flags);

    [Flags]
    public enum DisplayAnnotatedMarkers
    {
        None = 0,

        [Display(Name = "Awaiting Review")]
        NeedsReview = 1,

        [Display(Name = "Payment On Hold")]
        PaymentBlocked = 2,

        HighValue = 4,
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
