using System.Diagnostics;

using Hexalith.FrontComposer.Contracts.Telemetry;
using Hexalith.FrontComposer.Shell.Infrastructure.Telemetry;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Infrastructure.Telemetry;

[Trait("Category", "Governance")]
public sealed class FrontComposerTelemetryTests {
    [Fact]
    public void ActivitySource_UsesContractNameAndVersion() {
        FrontComposerTelemetry.Source.Name.ShouldBe(FrontComposerActivitySource.Name);
        FrontComposerTelemetry.Source.Version.ShouldBe(FrontComposerActivitySource.Version);
    }

    [Fact]
    public void StartActivity_NoListenerPath_DoesNotThrow() {
        // F37 — exercise the no-listener path with a deterministic ActivitySource that has no
        // listener attached. We instrument a short-lived helper source whose StartActivity will
        // return null, and assert downstream tag setters tolerate the null without throwing.
        using ActivitySource isolatedSource = new("Hexalith.FrontComposer.Tests.NoListener");
        Activity? noListener = isolatedSource.StartActivity("noop");
        noListener.ShouldBeNull();

        // All public helpers must accept a null activity without throwing.
        Should.NotThrow(() => FrontComposerTelemetry.SetOutcome(noListener, "ok"));
        Should.NotThrow(() => FrontComposerTelemetry.SetFailure(noListener, "category"));
        Should.NotThrow(() => FrontComposerTelemetry.SetCorrelation(noListener, "corr-1"));
        Should.NotThrow(() => FrontComposerTelemetry.SetHttpStatus(noListener, 200));
        Should.NotThrow(() => FrontComposerTelemetry.SetElapsed(noListener, TimeSpan.FromMilliseconds(5)));
    }

    [Fact]
    public void TagDerivation_FailureModes_AreFailOpenAndSideEffectFree() {
        // F36 / D14 — Telemetry helpers must not throw when inputs are degenerate. Derivation
        // failures (null, whitespace, unrepresentable) must produce a no-op or bounded marker
        // without affecting caller behaviour.
        using var capture = ActivityCapture.Start();

        using (Activity? activity = FrontComposerTelemetry.StartCommandDispatch(
            string.Empty,
            string.Empty,
            FrontComposerTelemetry.TenantMarker(null))) {
            FrontComposerTelemetry.SetCorrelation(activity, null);
            FrontComposerTelemetry.SetCorrelation(activity, "   ");
            FrontComposerTelemetry.SetFailure(activity, null);
            FrontComposerTelemetry.SetOutcome(activity, null);
        }

        // The activity exists (listener attached) but tag setters with degenerate inputs must
        // not crash. We can't assert tag absence reliably (other tests may set them) but the
        // absence of an exception is the contract.
        FrontComposerTelemetry.SafeIdentifierOrAbsent(null).ShouldBe("absent");
        FrontComposerTelemetry.SafeIdentifierOrAbsent(string.Empty).ShouldBe("absent");
        FrontComposerTelemetry.SafeIdentifierOrAbsent("   ").ShouldBe("absent");
        FrontComposerTelemetry.SafeIdentifierOrAbsent("01HXAB-CORR_1.").ShouldBe("01HXAB-CORR_1.");
    }

    [Fact]
    public void CommandDispatchActivity_UsesApprovedNameAndSanitizedTags() {
        using var capture = ActivityCapture.Start();
        const string messageId = "01HX-CORR_123-telemetry-test";

        using (Activity? activity = FrontComposerTelemetry.StartCommandDispatch(
            "Orders.ShipOrderCommand",
            messageId,
            FrontComposerTelemetry.TenantMarker("tenant-secret"))) {
            FrontComposerTelemetry.SetCorrelation(activity, "corr-1");
            FrontComposerTelemetry.SetOutcome(activity, "accepted");
        }

        Activity recorded = capture.Single(
            FrontComposerTelemetry.CommandDispatchOperation,
            activity => string.Equals(
                activity.GetTagItem(FrontComposerTelemetry.MessageIdTag) as string,
                messageId,
                StringComparison.Ordinal));
        recorded.Source.Name.ShouldBe(FrontComposerActivitySource.Name);
        recorded.GetTagItem(FrontComposerTelemetry.CommandTypeTag).ShouldBe("Orders.ShipOrderCommand");
        recorded.GetTagItem(FrontComposerTelemetry.TenantMarkerTag).ShouldBe("present");
        recorded.GetTagItem(FrontComposerTelemetry.CorrelationIdTag).ShouldBe("corr-1");
        recorded.Tags.Select(static tag => tag.Value).ShouldNotContain("tenant-secret");
    }

    [Fact]
    public void NestedActivities_ParentUnderCurrentActivity() {
        using var capture = ActivityCapture.Start("test-parent");
        using ActivitySource unrelatedSource = new("Hexalith.FrontComposer.Tests.UnrelatedSource");
        unrelatedSource.HasListeners().ShouldBeFalse();
        using ActivitySource parentSource = new("test-parent");
        using Activity? parent = parentSource.StartActivity("parent");
        const string correlationId = "corr-parent-test-unique";

        using (Activity? child = FrontComposerTelemetry.StartLifecycleTransition(
            "Confirmed",
            correlationId,
            "msg-1",
            idempotencyResolved: true)) {
            child.ShouldNotBeNull();
        }

        Activity recorded = capture.Single(
            FrontComposerTelemetry.LifecycleTransitionOperation,
            activity => string.Equals(
                activity.GetTagItem(FrontComposerTelemetry.CorrelationIdTag) as string,
                correlationId,
                StringComparison.Ordinal));
        recorded.ParentSpanId.ShouldBe(parent!.SpanId);
    }

    [Fact]
    public void FailureCategory_IsBoundedAndSanitized() => FrontComposerTelemetry.BoundCategory("bad value\r\nwith spaces and a very very very very very long suffix")
            .ShouldBe("bad_value__with_spaces_and_a_very_very_very_very_very_long_suffi");

    [Theory]
    [InlineData(64)]
    [InlineData(65)]
    [InlineData(128)]
    [InlineData(129)]
    [InlineData(4096)]
    public void IdentifierDiagnosticsPreserveSupportedLengthAndMarkOverflow(int length) {
        string value = new string('a', length - 1) + "z";
        string expected = length <= 128 ? value : "~";

        FrontComposerTelemetry.SafeIdentifier(value).ShouldBe(expected);
        FrontComposerTelemetry.SafeIdentifierOrAbsent(value).ShouldBe(expected);
    }

    [Fact]
    public void IdentifierDiagnosticsReserveTruncationMarkerAndSanitizeControls() {
        FrontComposerTelemetry.SafeIdentifier("  id+~\r\n-end  ").ShouldBe("id____-end");
    }

    [Fact]
    public void ProjectionFallbackPollHelpersSanitizeAndTolerateDegenerateInputs()
    {
        using ActivitySource isolatedSource = new("Hexalith.FrontComposer.Tests.NoListenerFallback");
        Activity? noListener = isolatedSource.StartActivity("noop");
        noListener.ShouldBeNull();
        Should.NotThrow(() => FrontComposerTelemetry.SetProjectionType(noListener, "OrdersProjection"));

        using var parent = new Activity(nameof(ProjectionFallbackPollHelpersSanitizeAndTolerateDegenerateInputs))
            .SetIdFormat(ActivityIdFormat.W3C)
            .Start();
        using var capture = ActivityCapture.Start();

        using (Activity? sweep = FrontComposerTelemetry.StartProjectionFallbackPoll())
        {
            sweep.ShouldNotBeNull();
            FrontComposerTelemetry.SetProjectionType(sweep, null);
            FrontComposerTelemetry.SetProjectionType(sweep, "   ");
            sweep.GetTagItem(FrontComposerTelemetry.ProjectionTypeTag).ShouldBeNull();

            using (Activity? lane = FrontComposerTelemetry.StartProjectionFallbackPollLane(
                "Orders\r\nProjection+Nested",
                FrontComposerTelemetry.TenantMarker("tenant-secret")))
            {
                lane.ShouldNotBeNull();
                FrontComposerTelemetry.SetOutcome(lane, "refreshed");
            }

            FrontComposerTelemetry.SetProjectionType(sweep, "Orders\r\nProjection+Nested");
            FrontComposerTelemetry.SetOutcome(sweep, "refreshed");
        }

        Activity recordedSweep = capture.Single(
            FrontComposerTelemetry.ProjectionFallbackPollOperation,
            activity => activity.TraceId == parent.TraceId);
        recordedSweep.GetTagItem(FrontComposerTelemetry.TransportTag).ShouldBe("polling");
        recordedSweep.GetTagItem(FrontComposerTelemetry.ProjectionTypeTag).ShouldBe("Orders__Projection+Nested");
        recordedSweep.GetTagItem(FrontComposerTelemetry.OutcomeTag).ShouldBe("refreshed");

        Activity recordedLane = capture.Single(
            FrontComposerTelemetry.ProjectionFallbackPollLaneOperation,
            activity => activity.TraceId == parent.TraceId);
        recordedLane.ParentSpanId.ShouldBe(recordedSweep.SpanId);
        recordedLane.GetTagItem(FrontComposerTelemetry.ProjectionTypeTag).ShouldBe("Orders__Projection+Nested");
        recordedLane.GetTagItem(FrontComposerTelemetry.TenantMarkerTag).ShouldBe("present");
        recordedLane.GetTagItem(FrontComposerTelemetry.TransportTag).ShouldBe("polling");
        recordedLane.GetTagItem(FrontComposerTelemetry.OutcomeTag).ShouldBe("refreshed");
        recordedLane.Tags.Select(static tag => tag.Value).ShouldNotContain("tenant-secret");
    }

    private sealed class ActivityCapture : IDisposable {
        private readonly ActivityListener _listener;
        private readonly List<Activity> _activities = [];
        private readonly object _sync = new();

        private ActivityCapture(string? additionalSourceName) {
            _listener = new ActivityListener {
                ShouldListenTo = source =>
                    string.Equals(source.Name, FrontComposerActivitySource.Name, StringComparison.Ordinal)
                    || (additionalSourceName is not null
                        && string.Equals(source.Name, additionalSourceName, StringComparison.Ordinal)),
                Sample = static (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
                ActivityStopped = activity => {
                    lock (_sync) {
                        _activities.Add(activity);
                    }
                },
            };
            ActivitySource.AddActivityListener(_listener);
        }

        public static ActivityCapture Start(string? additionalSourceName = null) => new(additionalSourceName);

        public Activity Single(string operationName)
            => Single(operationName, static _ => true);

        public Activity Single(string operationName, Func<Activity, bool> predicate) {
            Activity[] snapshot;
            lock (_sync) {
                snapshot = [.. _activities];
            }

            return snapshot.Single(activity => activity.OperationName == operationName && predicate(activity));
        }

        public void Dispose() => _listener.Dispose();
    }
}
