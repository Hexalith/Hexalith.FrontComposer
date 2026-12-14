using System.Globalization;

using Bunit;

using Hexalith.FrontComposer.Shell.Components.EventStore;
using Hexalith.FrontComposer.Shell.State.PendingCommands;
using Hexalith.FrontComposer.Shell.Tests.Components.Layout;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Components.EventStore;

public sealed class FcPendingCommandSummaryTests : LayoutComponentTestBase {
    private readonly IConfigurationRoot _configuration = new ConfigurationBuilder().AddInMemoryCollection().Build();

    public FcPendingCommandSummaryTests() {
        CultureInfo.CurrentUICulture = new CultureInfo("en");
        CultureInfo.CurrentCulture = new CultureInfo("en");
        Services.Configure<FcShellOptions>(_configuration);
        EnsureStoreInitialized();
    }

    [Fact]
    public void RendersBoundedCountsBeforeDetails() {
        PendingCommandEntry[] entries = [
            Entry("m0", PendingCommandStatus.Pending),
            Entry("m1", PendingCommandStatus.Confirmed),
            Entry("m2", PendingCommandStatus.Rejected, "Save failed", "No data changed."),
            Entry("m3", PendingCommandStatus.IdempotentConfirmed),
            Entry("m4", PendingCommandStatus.NeedsReview),
        ];

        IRenderedComponent<FcPendingCommandSummary> cut = Render<FcPendingCommandSummary>(parameters => parameters
            .Add(p => p.Entries, entries)
            .Add(p => p.MaxDetails, 2));

        cut.Markup.ShouldContain("1 pending, 2 confirmed, 1 rejected, 1 needs review");
        cut.Markup.ShouldContain("additional command updates");
        cut.Markup.ShouldContain("aria-live=\"off\"");
        cut.Markup.ShouldContain("Increment is still pending");
    }

    [Fact]
    public void RejectedOutcomeUsesDangerMessageBarAndDoesNotAutoDismiss() {
        PendingCommandEntry[] entries = [
            Entry("m2", PendingCommandStatus.Rejected, "Save failed", "No data changed."),
        ];

        IRenderedComponent<FcPendingCommandSummary> cut = Render<FcPendingCommandSummary>(parameters => parameters
            .Add(p => p.Entries, entries));

        cut.Markup.ShouldContain("intent=\"error\"", Case.Insensitive);
        cut.Markup.ShouldContain("data-allow-dismiss=\"false\"", Case.Insensitive);
        cut.Markup.ShouldContain("Save failed: No data changed.");
        cut.Find("fluent-message-bar").GetAttribute("aria-live").ShouldBe("off");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SnapshotSourceIncludesPendingEntriesWhenEntriesParameterIsEmpty(bool supplyEmptyEntries) {
        IPendingCommandStateService state = Services.GetRequiredService<IPendingCommandStateService>();
        _ = state.Register(new PendingCommandRegistration(
            CorrelationId: "01H00000000000000000000000",
            MessageId: "01H00000000000000000000001",
            CommandTypeName: "Counter.Increment"));

        PendingCommandEntry[] emptyEntries = Array.Empty<PendingCommandEntry>();
        IRenderedComponent<FcPendingCommandSummary> cut = supplyEmptyEntries
            ? Render<FcPendingCommandSummary>(p => p.Add(c => c.Entries, emptyEntries))
            : Render<FcPendingCommandSummary>();

        cut.Markup.ShouldContain("Increment is still pending");
        cut.Markup.ShouldContain("aria-live=\"off\"");

        cut.Render(p => p.Add(c => c.UseSnapshotWhenEntriesEmpty, false));
        cut.FindAll(".fc-pending-command-summary").ShouldBeEmpty();

        PendingCommandEntry[] callerEntries = [Entry("caller", PendingCommandStatus.Pending) with {
            CommandTypeName = "Orders.PlaceOrder",
        }];
        cut.Render(p => p.Add(c => c.Entries, callerEntries));
        cut.Markup.ShouldContain("PlaceOrder is still pending");
        cut.Markup.ShouldNotContain("Increment is still pending");
    }

    [Theory]
    [InlineData(nameof(FcShellOptions.PendingCommandPollingIntervalMs))]
    [InlineData(nameof(FcShellOptions.MaxPendingCommandPollingPerTick))]
    public void MountedSummary_PollingOptionsChange_UpdatesBothEntries(string disabledOption) {
        PendingCommandEntry[] entries = [
            Entry("pending", PendingCommandStatus.Pending),
            Entry("expired", PendingCommandStatus.DegradedExhausted),
        ];
        IRenderedComponent<FcPendingCommandSummary> cut = Render<FcPendingCommandSummary>(p => p.Add(c => c.Entries, entries));
        cut.FindAll(".fc-pending-command-summary__row").Select(node => node.TextContent).ShouldBe([
            "Increment is still pending. EventStore accepted it and FrontComposer is checking status.",
            "Increment: status check expired. Review the current data before retrying.",
        ]);

        _configuration[disabledOption] = "0";
        _configuration.Reload();
        cut.WaitForAssertion(() => {
            cut.Find("[data-testid='fc-pending-command-summary']").GetAttribute("aria-live").ShouldBe("off");
            cut.FindAll(".fc-pending-command-summary__row").Select(node => node.TextContent).ShouldBe([
                "Increment is still pending. EventStore accepted it. The outcome remains unconfirmed.",
                "Increment: confirmation was not received. Review the current data before retrying.",
            ]);
        });

        _configuration[disabledOption] = "1";
        _configuration.Reload();
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("FrontComposer is checking status."));
        cut.Instance.Dispose();
        _configuration[disabledOption] = "0";
        Should.NotThrow(_configuration.Reload);
    }

    [Fact]
    public void WarningAndExhaustionHaveDistinctCountsAndDescriptions() {
        PendingCommandEntry[] entries = [
            Entry("warning", PendingCommandStatus.Warning),
            Entry("expired", PendingCommandStatus.DegradedExhausted),
        ];

        IRenderedComponent<FcPendingCommandSummary> cut = Render<FcPendingCommandSummary>(parameters => parameters.Add(p => p.Entries, entries));

        cut.Markup.ShouldContain("1 warnings, 1 expired");
        cut.Markup.ShouldContain("Increment: warning.");
        cut.Markup.ShouldContain("Increment: status check expired.");
        cut.Markup.ShouldNotContain("Increment: confirmed.");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void TruncationKeepsOlderWarningAndExhaustionAheadOfNewerConfirmations(int maxDetails)
    {
        DateTimeOffset older = new(2026, 4, 26, 12, 0, 0, TimeSpan.Zero);
        PendingCommandEntry[] entries = [
            Entry("warning", PendingCommandStatus.Warning) with { TerminalAt = older },
            Entry("expired", PendingCommandStatus.DegradedExhausted) with { TerminalAt = older.AddSeconds(1) },
            Entry("confirmed", PendingCommandStatus.Confirmed) with { TerminalAt = older.AddHours(1) },
            Entry("confirmed-later", PendingCommandStatus.Confirmed) with { TerminalAt = older.AddHours(2) },
        ];

        IRenderedComponent<FcPendingCommandSummary> cut = Render<FcPendingCommandSummary>(parameters => parameters
            .Add(p => p.Entries, entries)
            .Add(p => p.MaxDetails, maxDetails));

        cut.Markup.ShouldContain("status check expired");
        cut.Markup.ShouldNotContain("Increment: confirmed.");
        if (maxDetails == 2)
        {
            cut.Markup.ShouldContain("Increment: warning.");
        }
    }

    private static PendingCommandEntry Entry(
        string messageId,
        PendingCommandStatus status,
        string? title = null,
        string? detail = null) =>
        new(
            CorrelationId: string.Concat("corr-", messageId),
            MessageId: messageId,
            CommandTypeName: "Counter.Increment",
            ProjectionTypeName: "Counter.Count",
            LaneKey: "counter-counts",
            EntityKey: "counter-1",
            ExpectedStatusSlot: "Approved",
            PriorStatusSlot: "Draft",
            SubmittedAt: new DateTimeOffset(2026, 4, 26, 12, 0, 0, TimeSpan.Zero),
            Status: status,
            RejectionTitle: title,
            RejectionDetail: detail,
            TerminalAt: new DateTimeOffset(2026, 4, 26, 12, 0, 1, TimeSpan.Zero));
}
