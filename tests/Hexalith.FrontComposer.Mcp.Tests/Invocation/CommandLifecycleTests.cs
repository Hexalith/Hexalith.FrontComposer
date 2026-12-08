using System.Diagnostics;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Mcp.Invocation;
using Hexalith.FrontComposer.Mcp.Tests.Logging;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

public sealed class CommandLifecycleTests {
    private const string MessageId = "01JZ0R5K9N8W4Y7V3Q2P6C1A0B";
    private const string CorrelationId = "01JZ0R5K9N8W4Y7V3Q2P6C1A0C";
    private const string CanonicalMaximum = "7ZZZZZZZZZZZZZZZZZZZZZZZZZ";
    private const string OverflowUlid = "80000000000000000000000000";
    private const string NeverIssuedHandle = "01JZ0R5K9N8W4Y7V3Q2P6C1A0Z";
    private static readonly FrontComposerMcpAgentContext OwnerContext = AgentContext("tenant-a", "agent-a");

    [Fact]
    public void IdempotentOutcome_ControlWrappedWhitespaceUsesCanonicalItemLabel()
    {
        McpTerminalOutcome outcome = McpTerminalOutcome.IdempotentSuccess("\u0001   \u0002");
        outcome.ToJson()["success"]!["message"]!.GetValue<string>()
            .ShouldBe("This item was already updated. No action needed.");
    }

    [Fact]
    public async Task LifecycleOperationsLogOutcomesWithOnlyOpaqueOwnedHandles()
    {
        CapturingLogger<FrontComposerMcpCommandInvoker> invocationLog = new();
        CapturingLogger<FrontComposerMcpLifecycleTracker> lifecycleLog = new();
        FrontComposerMcpCommandInvoker invoker = Build(
            out LifecycleAwareCommandService service, out ServiceProvider provider,
            invocationLogger: invocationLog, lifecycleLogger: lifecycleLog);
        using ServiceProvider ownedProvider = provider;
        service.CompleteSynchronously = false;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();
        Dictionary<string, JsonElement> ownedHandle = Args($$"""{"correlationId":"{{CorrelationId}}"}""");

        (await invoker.InvokeAsync("Billing.PayInvoiceCommand.Execute", Args("""{"Amount":942971}"""), cancellationToken))
            .IsError.ShouldBeFalse();
        (await tracker.ReadAsync(ownedHandle, cancellationToken)).IsError.ShouldBeFalse();
        RecordObserved(provider, CommandLifecycleState.Confirmed, MessageId);
        (await tracker.ReadAsync(ownedHandle, cancellationToken)).IsError.ShouldBeFalse();
        (await tracker.ReadAsync(Args($$"""{"correlationId":"{{NeverIssuedHandle}}"}"""), cancellationToken))
            .IsError.ShouldBeTrue();

        CapturedLogEntry command = invocationLog.Entries.Single(entry => entry.EventId.Name == "McpOperationCompleted");
        command.State["Operation"].ShouldBe("command");
        command.State["Outcome"].ShouldBe("Acknowledged");
        CapturedLogEntry[] lifecycle = [.. lifecycleLog.Entries.Where(entry => entry.EventId.Name == "McpOperationCompleted")];
        lifecycle.Select(entry => entry.State["Operation"]).ShouldBe(["lifecycle", "lifecycle", "lifecycle"]);
        lifecycle.Select(entry => entry.State["Outcome"]).ShouldBe(["InProgress", "confirmed", "UnknownTool"]);

        foreach (string field in new[] { "CorrelationIdDigest", "MessageIdDigest" }) {
            command.State[field].ShouldBeOfType<string>().ShouldStartWith("sha256:");
            lifecycle[0].State[field].ShouldBe(command.State[field]);
            lifecycle[1].State[field].ShouldBe(command.State[field]);
            lifecycle[2].State[field].ShouldBe("unknown");
        }

        foreach (CapturedLogEntry entry in lifecycle.Prepend(command)) {
            entry.State["DescriptorKind"].ShouldBe("command");
            (entry.State["DurationBucket"] is "lt_10ms" or "10_to_99ms" or "100_to_999ms" or "gte_1000ms").ShouldBeTrue();
            entry.Exception.ShouldBeNull();
            string captured = entry.Message + string.Join(" ", entry.State.Values);
            foreach (string sentinel in new[] { CorrelationId, MessageId, NeverIssuedHandle, "tenant-a", "agent-a", "942971", "PayInvoiceCommand" }) {
                captured.ShouldNotContain(sentinel);
            }
        }
    }

    [Fact]
    public async Task InvokeAsync_ValidCommand_ReturnsAcknowledgementWithLifecycleReference() {
        FrontComposerMcpCommandInvoker invoker = Build(out LifecycleAwareCommandService service, out _);

        FrontComposerMcpResult result = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
        _ = result.StructuredContent.ShouldNotBeNull();
        result.StructuredContent!["state"]!.GetValue<string>().ShouldBe("Acknowledged");
        result.StructuredContent!["messageId"]!.GetValue<string>().ShouldBe(MessageId);
        result.StructuredContent!["correlationId"]!.GetValue<string>().ShouldBe(CorrelationId);
        result.StructuredContent!["lifecycle"]!["tool"]!.GetValue<string>().ShouldBe("frontcomposer.lifecycle.subscribe");
        result.StructuredContent!["lifecycle"]!["uri"]!.GetValue<string>().ShouldBe($"frontcomposer://lifecycle/{CorrelationId}");
        result.StructuredContent!.ToJsonString().ShouldNotContain("42");
        result.StructuredContent!.ToJsonString().ShouldNotContain("tenant-a");
        result.StructuredContent!.ToJsonString().ShouldNotContain("agent-a");
        service.DispatchCount.ShouldBe(1);
    }

    [Fact]
    public async Task InvokeAsync_CanonicalMaximumAtAllLifecycleBoundaries_IsStoredAndReadable() {
        FrontComposerMcpCommandInvoker invoker = Build(
            out LifecycleAwareCommandService service,
            out ServiceProvider provider,
            ulidFactory: new StaticUlidFactory(CanonicalMaximum));

        FrontComposerMcpResult acknowledgement = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();
        FrontComposerMcpResult snapshot = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{CanonicalMaximum}}"}"""),
            TestContext.Current.CancellationToken);

        acknowledgement.IsError.ShouldBeFalse();
        acknowledgement.StructuredContent!["messageId"]!.GetValue<string>().ShouldBe(CanonicalMaximum);
        acknowledgement.StructuredContent!["correlationId"]!.GetValue<string>().ShouldBe(CanonicalMaximum);
        acknowledgement.StructuredContent!["lifecycle"]!["uri"]!.GetValue<string>().ShouldEndWith(CanonicalMaximum);
        snapshot.IsError.ShouldBeFalse();
        snapshot.StructuredContent!["messageId"]!.GetValue<string>().ShouldBe(CanonicalMaximum);
        snapshot.StructuredContent!["correlationId"]!.GetValue<string>().ShouldBe(CanonicalMaximum);
        snapshot.StructuredContent!["transitions"]!.ToJsonString().ShouldNotContain(OverflowUlid);
        service.DispatchCount.ShouldBe(1);
    }

    [Fact]
    public async Task InvokeAsync_NullDispatcherCorrelationId_AliasesCanonicalMessageIdAndRemainsReadable() {
        FrontComposerMcpCommandInvoker invoker = Build(out LifecycleAwareCommandService service, out ServiceProvider provider);
        service.OmitCorrelationId = true;

        FrontComposerMcpResult acknowledgement = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        acknowledgement.IsError.ShouldBeFalse();
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();
        string messageId = acknowledgement.StructuredContent!["messageId"]!.GetValue<string>();
        FrontComposerMcpUlid.IsCanonical(messageId).ShouldBeTrue();
        FrontComposerMcpResult snapshot = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{messageId}}"}"""),
            TestContext.Current.CancellationToken);

        acknowledgement.StructuredContent!["correlationId"]!.GetValue<string>().ShouldBe(messageId);
        acknowledgement.StructuredContent!["lifecycle"]!["uri"]!.GetValue<string>().ShouldEndWith(messageId);
        snapshot.IsError.ShouldBeFalse();
        snapshot.StructuredContent!["messageId"]!.GetValue<string>().ShouldBe(messageId);
        snapshot.StructuredContent!["correlationId"]!.GetValue<string>().ShouldBe(messageId);
        service.DispatchCount.ShouldBe(1);
    }

    [Fact]
    public async Task ReadAsyncDispatchCompletesAfterRequestScopeIsDisposedReturnsOneTerminalTransition() {
        _ = Build(out LifecycleAwareCommandService service, out ServiceProvider provider);
        using var root = provider;
        service.CompleteSynchronously = false;
        using (IServiceScope request = root.CreateScope()) {
            var invoker = ActivatorUtilities.CreateInstance<FrontComposerMcpCommandInvoker>(request.ServiceProvider);
            FrontComposerMcpResult ack = await invoker.InvokeAsync("Billing.PayInvoiceCommand.Execute", Args("""{"Amount":42}"""), TestContext.Current.CancellationToken);
            ack.IsError.ShouldBeFalse();
            ack.StructuredContent!["state"]!.GetValue<string>().ShouldBe("Acknowledged");
        }

        using IServiceScope poll = root.CreateScope();
        var tracker = poll.ServiceProvider.GetRequiredService<FrontComposerMcpLifecycleTracker>();
        var handle = Args($$"""{"correlationId":"{{CorrelationId}}"}""");
        var callback = service.DispatchObserver.ShouldNotBeNull();
        callback(CommandLifecycleState.Rejected, NeverIssuedHandle);
        FrontComposerMcpResult pending = await tracker.ReadAsync(handle, TestContext.Current.CancellationToken);
        pending.StructuredContent!["state"]!.GetValue<string>().ShouldBe("Syncing");

        callback(CommandLifecycleState.Confirmed, null);
        callback(CommandLifecycleState.Confirmed, MessageId);
        FrontComposerMcpResult completed = await tracker.ReadAsync(handle, TestContext.Current.CancellationToken);
        completed.IsError.ShouldBeFalse();
        completed.StructuredContent!["terminal"]!.GetValue<bool>().ShouldBeTrue();
        JsonArray history = completed.StructuredContent["transitions"]!.AsArray();
        history.Select(item => item!["state"]!.GetValue<string>()).ShouldBe(["Acknowledged", "Syncing", "Confirmed"]);
        history.Last()!["messageId"]!.GetValue<string>().ShouldBe(MessageId);
    }

    [Fact]
    public void DispatchObserverPreservesTransitionsArrivingDuringAcknowledgement() {
        McpDispatchLifecycleObserver observer = new();
        observer.Observe(CommandLifecycleState.Syncing, MessageId);
        observer.TakePending().ShouldHaveSingleItem().State.ShouldBe(CommandLifecycleState.Syncing);
        observer.Observe(CommandLifecycleState.Degraded, MessageId);
        List<CommandLifecycleState> recorded = [];
        observer.Bind((state, _) => recorded.Add(state));
        observer.StopBuffering();
        observer.Observe(CommandLifecycleState.Confirmed, MessageId);
        recorded.ShouldBe([CommandLifecycleState.Degraded, CommandLifecycleState.Confirmed]);
    }

    [Fact]
    public async Task ReadAsync_KnownLifecycleHandle_ReturnsOrderedTerminalSnapshot() {
        FrontComposerMcpCommandInvoker invoker = Build(out _, out ServiceProvider provider);
        _ = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();

        FrontComposerMcpResult snapshot = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{CorrelationId}}"}"""),
            TestContext.Current.CancellationToken);

        snapshot.IsError.ShouldBeFalse();
        _ = snapshot.StructuredContent.ShouldNotBeNull();
        snapshot.StructuredContent!["state"]!.GetValue<string>().ShouldBe("Confirmed");
        snapshot.StructuredContent!["terminal"]!.GetValue<bool>().ShouldBeTrue();
        snapshot.StructuredContent!["outcome"]!["category"]!.GetValue<string>().ShouldBe("confirmed");
        snapshot.StructuredContent!["outcome"]!["success"]!["message"]!.GetValue<string>()
            .ShouldStartWith("Command completed");
        // AC3: agent-visible history starts at Acknowledged. Submitting and earlier intermediate
        // states are filtered out at the MCP edge so the agent surface starts where the spec says.
        JsonElement transitions = snapshot.StructuredContent!["transitions"]!.Deserialize<JsonElement>();
        transitions.GetArrayLength().ShouldBe(3);
        transitions[0].GetProperty("state").GetString().ShouldBe("Acknowledged");
        transitions[1].GetProperty("state").GetString().ShouldBe("Syncing");
        transitions[2].GetProperty("state").GetString().ShouldBe("Confirmed");
        // Sequence is monotonic regardless of which states are surfaced.
        transitions[0].GetProperty("sequence").GetInt64()
            .ShouldBeLessThan(transitions[2].GetProperty("sequence").GetInt64());
        snapshot.StructuredContent!.ToJsonString().ShouldNotContain("42");
        snapshot.StructuredContent!.ToJsonString().ShouldNotContain("tenant-a");
    }

    [Fact]
    public async Task ReadAsync_TerminalStateIsMonotonic_LateNonTerminalObservationIsIgnored() {
        FrontComposerMcpCommandInvoker invoker = Build(out _, out ServiceProvider provider);
        _ = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();

        // The fake dispatcher already drove the entry to Confirmed via captured callbacks. A later
        // non-terminal observation must not regress the surfaced state (AC18).
        RecordObserved(provider, CommandLifecycleState.Syncing, MessageId);

        FrontComposerMcpResult snapshot = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{CorrelationId}}"}"""),
            TestContext.Current.CancellationToken);

        snapshot.IsError.ShouldBeFalse();
        snapshot.StructuredContent!["state"]!.GetValue<string>().ShouldBe("Confirmed");
        snapshot.StructuredContent!["terminal"]!.GetValue<bool>().ShouldBeTrue();
    }

    [Fact]
    public async Task ReadAsync_DuplicateTerminalObservation_DoesNotProduceTerminalRegression() {
        FrontComposerMcpCommandInvoker invoker = Build(out _, out ServiceProvider provider);
        _ = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();

        // Two extra Confirmed observations must not duplicate the success outcome.
        RecordObserved(provider, CommandLifecycleState.Confirmed, MessageId);
        RecordObserved(provider, CommandLifecycleState.Confirmed, MessageId);

        FrontComposerMcpResult snapshot = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{CorrelationId}}"}"""),
            TestContext.Current.CancellationToken);

        snapshot.StructuredContent!["state"]!.GetValue<string>().ShouldBe("Confirmed");
        snapshot.StructuredContent!["outcome"]!["category"]!.GetValue<string>().ShouldBe("confirmed");
    }

    [Fact]
    public async Task ReadAsync_LifecycleHandle_RejectsUnicodeConfusableAsHiddenUnknown() {
        FrontComposerMcpCommandInvoker invoker = Build(out _, out ServiceProvider provider);
        _ = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();

        // Fullwidth-zero variant of the canonical correlationId — NFKC would fold it back into the
        // canonical alphabet. The MCP layer must reject any non-ASCII before normalization (AC23).
        FrontComposerMcpResult result = await tracker.ReadAsync(
            Args("""{"correlationId":"０01JZ0R5K9N8W4Y7V3Q2P6C1A0C"}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CommandRejectionTraceGroupsRepeatedReasonsWithoutDomainText(bool useTypedCode)
    {
        CapturingLogger<FrontComposerMcpCommandInvoker> logger = new();
        FrontComposerMcpCommandInvoker invoker = Build(
            out LifecycleAwareCommandService service, out ServiceProvider provider, invocationLogger: logger);
        using ServiceProvider ownedProvider = provider;
        service.RejectNext = true;

        string[] reasons = useTypedCode
            ? ["sentinel-reason-a", "sentinel-reason-b", "sentinel-reason-c"]
            : ["sentinel-reason-a", "sentinel-reason-a", "sentinel-reason-b"];
        for (int index = 0; index < reasons.Length; index++) {
            string reason = reasons[index];
            service.RejectionReason = reason;
            service.RejectionErrorCode = useTypedCode ? (index < 2 ? "sentinel-code-a" : "sentinel-code-b") : null;
            FrontComposerMcpResult result = await invoker.InvokeAsync(
                "Billing.PayInvoiceCommand.Execute", Args("""{"Amount":42}"""), TestContext.Current.CancellationToken);
            result.Category.ShouldBe(FrontComposerMcpFailureCategory.CommandRejected);
            result.StructuredContent!.ToJsonString().ShouldNotContain(reason);
        }

        CapturedLogEntry[] traces = [.. logger.Entries.Where(entry => entry.EventId.Name == "McpCommandRejectionObserved")];
        traces.Length.ShouldBe(3);
        CapturedLogEntry[] completions = [.. logger.Entries.Where(entry => entry.EventId.Name == "McpOperationCompleted")];
        completions.Length.ShouldBe(3);
        for (int index = 0; index < traces.Length; index++) {
            CapturedLogEntry entry = traces[index];
            entry.State["CorrelationIdDigest"].ShouldBeOfType<string>().ShouldStartWith("sha256:");
            entry.State["CorrelationIdDigest"].ShouldBe(completions[index].State["CorrelationIdDigest"]);
            entry.Level.ShouldBe(LogLevel.Trace);
            entry.Exception.ShouldBeNull();
            entry.State["RejectionDigest"].ShouldBeOfType<string>().ShouldStartWith("hmac-sha256:");
            string captured = entry.Message + string.Join(" ", entry.State.Values);
            captured.ShouldNotContain("sentinel-reason");
            captured.ShouldNotContain("sentinel-code");
            captured.ShouldNotContain(CorrelationId);
            captured.ShouldNotContain("raw resolution");
        }

        traces[0].State["RejectionDigest"].ShouldBe(traces[1].State["RejectionDigest"]);
        traces[0].State["RejectionDigest"].ShouldNotBe(traces[2].State["RejectionDigest"]);
    }

    [Theory]
    [InlineData(false, FrontComposerMcpFailureCategory.None)]
    [InlineData(true, FrontComposerMcpFailureCategory.CommandRejected)]
    public async Task InvokeAsyncReturnsProtocolResultWhenOptionalTelemetryFails(
        bool rejected, FrontComposerMcpFailureCategory expectedCategory)
    {
        ILogger<FrontComposerMcpCommandInvoker> logger = Substitute.For<ILogger<FrontComposerMcpCommandInvoker>>();
        _ = logger.IsEnabled(Arg.Any<LogLevel>()).Returns(_ => throw new IOException("test log sink unavailable"));
        FrontComposerMcpCommandInvoker invoker = Build(
            out LifecycleAwareCommandService service, out ServiceProvider provider, invocationLogger: logger);
        using ServiceProvider ownedProvider = provider;
        service.RejectNext = rejected;

        FrontComposerMcpResult result = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute", Args("""{"Amount":42}"""), TestContext.Current.CancellationToken);

        result.Category.ShouldBe(expectedCategory);
        result.StructuredContent!["correlationId"]!.GetValue<string>().ShouldBe(rejected ? MessageId : CorrelationId);
        service.DispatchCount.ShouldBe(1);
    }

    [Fact]
    public async Task InvokeAsync_CommandRejected_ReturnsStructuredAgentPayloadWithoutRawExceptionText() {
        FrontComposerMcpCommandInvoker invoker = Build(out LifecycleAwareCommandService service, out _);
        service.RejectNext = true;

        FrontComposerMcpResult result = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.CommandRejected);
        _ = result.StructuredContent.ShouldNotBeNull();
        result.StructuredContent!["state"]!.GetValue<string>().ShouldBe("Rejected");
        result.StructuredContent!["outcome"]!["rejection"]!["errorCode"]!.GetValue<string>().ShouldBe("COMMAND_REJECTED");
        result.StructuredContent!["outcome"]!["rejection"]!["retryAppropriate"]!.GetValue<bool>().ShouldBeFalse();
        result.StructuredContent!["outcome"]!["retryAppropriate"]!.GetValue<bool>().ShouldBeFalse();
        result.StructuredContent!.ToJsonString().ShouldNotContain("raw domain reason");
        result.StructuredContent!.ToJsonString().ShouldNotContain("tenant-a");
        service.DispatchCount.ShouldBe(1);
    }

    [Fact]
    public async Task ReadAsync_AfterPolicyLoss_ReturnsHiddenUnknownShape() {
        MutablePolicyGate policyGate = new() { Allow = true };
        FrontComposerMcpCommandInvoker invoker = Build(out _, out ServiceProvider provider, policyGate);
        _ = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        policyGate.Allow = false;
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();

        FrontComposerMcpResult result = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{CorrelationId}}"}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        _ = result.StructuredContent.ShouldNotBeNull();
        result.StructuredContent!["category"]!.GetValue<string>().ShouldBe("unknown_tool");
        result.StructuredContent!.ToJsonString().ShouldNotContain(CorrelationId);
        result.StructuredContent!.ToJsonString().ShouldNotContain(MessageId);
    }

    [Fact]
    public async Task ReadAsync_AfterTenantVisibilityLoss_ReturnsHiddenUnknownShape() {
        MutableTenantToolGate tenantGate = new() { Visible = true };
        FrontComposerMcpCommandInvoker invoker = Build(out LifecycleAwareCommandService service, out ServiceProvider provider, tenantGate: tenantGate);
        _ = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        tenantGate.Visible = false;
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();

        FrontComposerMcpResult result = await tracker.ReadAsync(
            Args($$"""{"messageId":"{{MessageId}}"}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        result.Text.ShouldBe("Request failed.");
        _ = result.StructuredContent.ShouldNotBeNull();
        result.StructuredContent!["category"]!.GetValue<string>().ShouldBe("unknown_tool");
        result.StructuredContent!.ToJsonString().ShouldNotContain(CorrelationId);
        result.StructuredContent!.ToJsonString().ShouldNotContain(MessageId);
        result.StructuredContent!.ToJsonString().ShouldNotContain("tenant-a");
        service.DispatchCount.ShouldBe(1);
    }

    [Fact]
    public async Task ReadAsync_IdempotencyResolvedTerminal_MapsToIdempotentConfirmedSuccess() {
        FrontComposerMcpCommandInvoker invoker = Build(out LifecycleAwareCommandService service, out ServiceProvider provider);
        service.CompleteSynchronously = false;
        _ = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        RecordObserved(provider, CommandLifecycleState.Confirmed, MessageId, idempotencyResolved: true);
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();

        FrontComposerMcpResult result = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{CorrelationId}}"}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
        _ = result.StructuredContent.ShouldNotBeNull();
        result.StructuredContent!["outcome"]!["category"]!.GetValue<string>().ShouldBe("idempotent_confirmed");
        result.StructuredContent!["outcome"]!["retryAppropriate"]!.GetValue<bool>().ShouldBeFalse();
    }

    [Fact]
    public async Task ReadAsync_InProgressPastConfiguredTimeout_ReturnsTimedOutTerminalSnapshot() {
        // P37: deterministic timer firing via FakeTimeProvider — no wall-clock dependency.
        FakeTimeProvider fakeTime = new(DateTimeOffset.Parse("2026-05-03T00:00:00Z", System.Globalization.CultureInfo.InvariantCulture));
        FrontComposerMcpCommandInvoker invoker = Build(
            out LifecycleAwareCommandService service,
            out ServiceProvider provider,
            configureOptions: o => o.MaxLifecycleInProgressMs = 10,
            timeProvider: fakeTime);
        service.CompleteSynchronously = false;
        _ = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        fakeTime.Advance(TimeSpan.FromMilliseconds(50));
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();

        FrontComposerMcpResult result = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{CorrelationId}}"}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
        _ = result.StructuredContent.ShouldNotBeNull();
        result.StructuredContent!["state"]!.GetValue<string>().ShouldBe("Rejected");
        result.StructuredContent!["terminal"]!.GetValue<bool>().ShouldBeTrue();
        result.StructuredContent!["outcome"]!["category"]!.GetValue<string>().ShouldBe("timed_out");
        // D2.1 (option a): synthetic terminal carries a structured remediation payload so AC6 is met.
        result.StructuredContent!["outcome"]!["rejection"]!["errorCode"]!.GetValue<string>().ShouldBe("LIFECYCLE_TIMED_OUT");
        result.StructuredContent!["outcome"]!["rejection"]!["reasonCategory"]!.GetValue<string>().ShouldBe("timed_out");
        result.StructuredContent!["outcome"]!["rejection"]!["suggestedAction"]!.GetValue<string>().ShouldBe("retry");
        result.StructuredContent!["outcome"]!["retryAppropriate"]!.GetValue<bool>().ShouldBeTrue();
        result.StructuredContent!["outcome"]!["rejection"]!["retryAppropriate"]!.GetValue<bool>().ShouldBeTrue();
        result.StructuredContent!["outcome"]!["rejection"]!["docsCode"]!.GetValue<string>().ShouldBe("HFC-MCP-LIFECYCLE-TIMED-OUT");
        result.StructuredContent!.ToJsonString().ShouldNotContain("tenant-a");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TimeoutRejectsRecursiveObservationBeforeMutatingHistory(bool useDispatcherCallback)
    {
        FakeTimeProvider timerClock = new();
        TimeProvider time = Substitute.For<TimeProvider>();
        time.CreateTimer(Arg.Any<TimerCallback>(), Arg.Any<object>(), Arg.Any<TimeSpan>(), Arg.Any<TimeSpan>())
            .Returns(call => timerClock.CreateTimer(call.ArgAt<TimerCallback>(0), call[1], call.ArgAt<TimeSpan>(2), call.ArgAt<TimeSpan>(3)));
        FrontComposerMcpOptions currentOptions = new() { MaxLifecycleInProgressMs = 10 };
        using FrontComposerMcpLifecycleStore store = new(Options.Create(currentOptions), time);
        McpCommandDescriptor descriptor = Manifest(policyName: null).Commands.Single();
        RecordingLifecycleStateService lifecycle = new();
        McpDispatchLifecycleObserver observer = new();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        _ = store.TrackAcknowledged(
            descriptor, OwnerContext, new CommandResult(MessageId, CommandResultStatus.Accepted, CorrelationId),
            [], lifecycle, cancellationToken, observer);
        int rejectedObservations = 0;
        _ = time.GetUtcNow().Returns(call => {
            InvalidOperationException failure = Should.Throw<InvalidOperationException>(() => {
                if (useDispatcherCallback) {
                    observer.Observe(CommandLifecycleState.Syncing, MessageId);
                }
                else {
                    _ = store.TryRecordObservedTransition(CreateTransition(CorrelationId, MessageId));
                }
            });
            failure.Message.ShouldContain("recursive transition");
            rejectedObservations++;
            return timerClock.GetUtcNow();
        });

        timerClock.Advance(TimeSpan.FromMilliseconds(10));

        rejectedObservations.ShouldBe(1);
        store.TryReadSnapshot(CorrelationId, OwnerContext, currentOptions, out _, out McpLifecycleSnapshot snapshot).ShouldBeTrue();
        snapshot.Outcome!.Kind.ShouldBe(McpTerminalOutcomeKind.TimedOut);
        snapshot.Transitions.Select(transition => transition.State)
            .ShouldBe([CommandLifecycleState.Acknowledged, CommandLifecycleState.Rejected]);
    }

    [Fact]
    public async Task ReadAsyncHistoryTruncatedStaysTrueAfterConfiguredLimitIncreases()
    {
        FrontComposerMcpCommandInvoker invoker = Build(
            out LifecycleAwareCommandService service, out ServiceProvider provider,
            configureOptions: options => options.MaxLifecycleTransitionHistory = 2);
        using ServiceProvider ownedProvider = provider;
        service.CompleteSynchronously = false;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();
        Dictionary<string, JsonElement> handle = Args($$"""{"correlationId":"{{CorrelationId}}"}""");

        (await invoker.InvokeAsync("Billing.PayInvoiceCommand.Execute", Args("""{"Amount":42}"""), cancellationToken))
            .IsError.ShouldBeFalse();
        FrontComposerMcpResult pending = await tracker.ReadAsync(handle, cancellationToken);
        pending.StructuredContent!["historyTruncated"]!.GetValue<bool>().ShouldBeTrue();

        provider.GetRequiredService<IOptions<FrontComposerMcpOptions>>().Value.MaxLifecycleTransitionHistory = 10;
        RecordObserved(provider, CommandLifecycleState.Confirmed, MessageId);
        FrontComposerMcpResult terminal = await tracker.ReadAsync(handle, cancellationToken);

        terminal.StructuredContent!["historyTruncated"]!.GetValue<bool>().ShouldBeTrue();
        terminal.StructuredContent["transitions"]!.AsArray()
            .Select(item => item!["state"]!.GetValue<string>())
            .ShouldBe(["Syncing", "Confirmed"]);
    }

    [Theory]
    [InlineData(2, true)]
    [InlineData(3, false)]
    public async Task ReadAsync_SyntheticTimeoutAtHistoryCapacity_RetainsMostRecentTransitionsInOrder(
        int historyCapacity,
        bool truncatedBeforeTimeout) {
        FakeTimeProvider time = new();
        FrontComposerMcpCommandInvoker invoker = Build(
            out LifecycleAwareCommandService service,
            out ServiceProvider provider,
            configureOptions: options => {
                options.MaxLifecycleInProgressMs = 10;
                options.MaxLifecycleTransitionHistory = historyCapacity;
            },
            timeProvider: time);
        using ServiceProvider ownedProvider = provider;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        service.CompleteSynchronously = false;
        FrontComposerMcpResult invocation = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute", Args("""{"Amount":42}"""), cancellationToken);
        invocation.IsError.ShouldBeFalse();
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();
        Dictionary<string, JsonElement> handle = Args($$"""{"correlationId":"{{CorrelationId}}"}""");

        FrontComposerMcpResult pending = await tracker.ReadAsync(handle, cancellationToken);

        pending.IsError.ShouldBeFalse();
        JsonObject pendingSnapshot = pending.StructuredContent!;
        // The internal Submitting transition counts toward the cap but is omitted from snapshots.
        pendingSnapshot["historyTruncated"]!.GetValue<bool>().ShouldBe(truncatedBeforeTimeout);
        JsonArray pendingHistory = pendingSnapshot["transitions"]!.AsArray();
        pendingHistory.Select(item => item!["state"]!.GetValue<string>()).ShouldBe(["Acknowledged", "Syncing"]);
        long[] pendingSequences = pendingHistory.Select(item => item!["sequence"]!.GetValue<long>()).ToArray();

        time.Advance(TimeSpan.FromMilliseconds(11));
        FrontComposerMcpResult result = await tracker.ReadAsync(handle, cancellationToken);

        result.IsError.ShouldBeFalse();
        JsonObject snapshot = result.StructuredContent!;
        snapshot["terminal"]!.GetValue<bool>().ShouldBeTrue();
        snapshot["outcome"]!["category"]!.GetValue<string>().ShouldBe("timed_out");
        snapshot["historyTruncated"]!.GetValue<bool>().ShouldBeTrue();
        JsonArray finalHistory = snapshot["transitions"]!.AsArray();
        string[] lifecycleStates = ["Acknowledged", "Syncing", "Rejected"];
        finalHistory.Select(item => item!["state"]!.GetValue<string>()).ShouldBe(lifecycleStates.TakeLast(historyCapacity));
        finalHistory.Select(item => item!["sequence"]!.GetValue<long>())
            .ShouldBe(pendingSequences.Append(pendingSequences[^1] + 1).TakeLast(historyCapacity));
    }

    [Fact]
    public async Task ReadAsync_RealConfirmedAfterSyntheticTimedOut_TerminalStaysTimedOut() {
        // P38: synthetic-vs-real terminal monotonicity (AC18). Once a synthetic timeout seals the
        // entry, a late real Confirmed observation must not regress or duplicate the terminal.
        FakeTimeProvider fakeTime = new(DateTimeOffset.Parse("2026-05-03T00:00:00Z", System.Globalization.CultureInfo.InvariantCulture));
        FrontComposerMcpCommandInvoker invoker = Build(
            out LifecycleAwareCommandService service,
            out ServiceProvider provider,
            configureOptions: o => o.MaxLifecycleInProgressMs = 10,
            timeProvider: fakeTime);
        service.CompleteSynchronously = false;
        _ = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        fakeTime.Advance(TimeSpan.FromMilliseconds(50));

        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();

        // Real Confirmed arrives after the synthetic timeout has already terminalized the entry.
        RecordObserved(provider, CommandLifecycleState.Confirmed, MessageId);

        FrontComposerMcpResult result = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{CorrelationId}}"}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
        result.StructuredContent!["state"]!.GetValue<string>().ShouldBe("Rejected");
        result.StructuredContent!["terminal"]!.GetValue<bool>().ShouldBeTrue();
        result.StructuredContent!["outcome"]!["category"]!.GetValue<string>().ShouldBe("timed_out");
        // History must not contain a second terminal row for the late Confirmed.
        JsonElement transitions = result.StructuredContent!["transitions"]!.Deserialize<JsonElement>();
        int terminals = 0;
        for (int i = 0; i < transitions.GetArrayLength(); i++) {
            string? state = transitions[i].GetProperty("state").GetString();
            if (state is "Confirmed" or "Rejected") {
                terminals++;
            }
        }

        terminals.ShouldBe(1);
    }

    [Fact]
    public async Task ReadAsync_RepeatedReadsOfSyntheticTerminal_ReturnIdenticalSnapshots() {
        // P39: AC5/AC18 — repeated lifecycle reads after a synthetic terminal must return the same
        // terminal outcome idempotently with no transition history growth or duplicate registration.
        FakeTimeProvider fakeTime = new(DateTimeOffset.Parse("2026-05-03T00:00:00Z", System.Globalization.CultureInfo.InvariantCulture));
        FrontComposerMcpCommandInvoker invoker = Build(
            out LifecycleAwareCommandService service,
            out ServiceProvider provider,
            configureOptions: o => o.MaxLifecycleInProgressMs = 10,
            timeProvider: fakeTime);
        service.CompleteSynchronously = false;
        _ = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        fakeTime.Advance(TimeSpan.FromMilliseconds(50));
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();

        FrontComposerMcpResult first = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{CorrelationId}}"}"""),
            TestContext.Current.CancellationToken);
        FrontComposerMcpResult second = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{CorrelationId}}"}"""),
            TestContext.Current.CancellationToken);

        first.IsError.ShouldBeFalse();
        second.IsError.ShouldBeFalse();
        first.StructuredContent!.ToJsonString().ShouldBe(second.StructuredContent!.ToJsonString());
    }

    [Fact]
    public async Task ReadAsync_ActiveCapacityEviction_ReturnsNeedsReviewTerminalForOldestHandle() {
        CounterUlidFactory ulids = new();
        FrontComposerMcpCommandInvoker invoker = Build(
            out LifecycleAwareCommandService service,
            out ServiceProvider provider,
            ulidFactory: ulids,
            configureOptions: o => {
                o.MaxActiveLifecycleEntries = 1;
                o.MaxRetainedTerminalLifecycleEntries = 1;
                o.MaxLifecycleInProgressMs = 60_000;
            });
        service.CompleteSynchronously = false;
        _ = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        string firstCorrelationId = service.LastCorrelationId;

        _ = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":43}"""),
            TestContext.Current.CancellationToken);
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();

        FrontComposerMcpResult result = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{firstCorrelationId}}"}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
        _ = result.StructuredContent.ShouldNotBeNull();
        result.StructuredContent!["state"]!.GetValue<string>().ShouldBe("Rejected");
        result.StructuredContent!["terminal"]!.GetValue<bool>().ShouldBeTrue();
        result.StructuredContent!["outcome"]!["category"]!.GetValue<string>().ShouldBe("needs_review");
        // D2.1 (option a): synthetic terminal carries a structured remediation payload so AC6 is met.
        result.StructuredContent!["outcome"]!["rejection"]!["errorCode"]!.GetValue<string>().ShouldBe("LIFECYCLE_NEEDS_REVIEW");
        result.StructuredContent!["outcome"]!["rejection"]!["reasonCategory"]!.GetValue<string>().ShouldBe("needs_review");
        result.StructuredContent!["outcome"]!["rejection"]!["suggestedAction"]!.GetValue<string>().ShouldBe("review");
        result.StructuredContent!["outcome"]!["retryAppropriate"]!.GetValue<bool>().ShouldBeFalse();
        result.StructuredContent!["outcome"]!["rejection"]!["retryAppropriate"]!.GetValue<bool>().ShouldBeFalse();
        result.StructuredContent!["outcome"]!["rejection"]!["docsCode"]!.GetValue<string>().ShouldBe("HFC-MCP-LIFECYCLE-NEEDS-REVIEW");
        service.DispatchCount.ShouldBe(2);
    }

    [Fact]
    public async Task ReadYourWritesBenchmark_CommandLifecycleProjectionP95_IsUnder1500Milliseconds() {
        const int samples = 20;
        List<double> elapsedMs = [];
        FrontComposerMcpCommandInvoker invoker = Build(out _, out ServiceProvider provider);
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        for (int i = 0; i < samples; i++) {
            long started = Stopwatch.GetTimestamp();
            FrontComposerMcpResult ack = await invoker.InvokeAsync(
                "Billing.PayInvoiceCommand.Execute",
                Args("""{"Amount":42}"""),
                TestContext.Current.CancellationToken);
            ack.IsError.ShouldBeFalse();

            FrontComposerMcpResult lifecycle = await tracker.ReadAsync(
                Args($$"""{"correlationId":"{{CorrelationId}}"}"""),
                TestContext.Current.CancellationToken);
            lifecycle.IsError.ShouldBeFalse();
            lifecycle.StructuredContent!["state"]!.GetValue<string>().ShouldBe("Confirmed");

            FrontComposerMcpResult projection = await reader.ReadAsync(
                "frontcomposer://projection/counter",
                TestContext.Current.CancellationToken);
            projection.IsError.ShouldBeFalse();
            projection.Text.ShouldContain("42");
            elapsedMs.Add(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }

        double p95 = elapsedMs.Order().ElementAt((int)Math.Ceiling(samples * 0.95) - 1);
        p95.ShouldBeLessThan(1_500.0);
    }

    [Theory]
    [InlineData("correlationId", "")]
    [InlineData("correlationId", "01jz0r5k9n8w4y7v3q2p6c1a0c")]
    [InlineData("correlationId", "../01JZ0R5K9N8W4Y7V3Q2P6C1A0C")]
    [InlineData("correlationId", "01JZ0R5K9N8W4Y7V3Q2P6C1A0C-extra")]
    // P41 + P17: oversized, percent-encoded, near-match (24/25 chars), whitespace-padded.
    [InlineData("correlationId", "01JZ0R5K9N8W4Y7V3Q2P6C1A0")] // 25 chars (one short)
    [InlineData("correlationId", "01JZ0R5K9N8W4Y7V3Q2P6C1A")] // 24 chars (two short)
    [InlineData("correlationId", "%3001JZ0R5K9N8W4Y7V3Q2P6C1A0C")] // percent-encoded prefix
    [InlineData("correlationId", " 01JZ0R5K9N8W4Y7V3Q2P6C1A0C")] // leading ASCII space
    [InlineData("correlationId", "01JZ0R5K9N8W4Y7V3Q2P6C1A0C ")] // trailing ASCII space
    [InlineData("correlationId", "01JZ0R5K9N8W4Y7V3Q2P6C1A0C\\t")] // trailing tab (escaped in JSON)
    [InlineData("correlationId", "80000000000000000000000000")]
    [InlineData("correlationId", "ZZZZZZZZZZZZZZZZZZZZZZZZZZ")]
    [InlineData("messageId", "80000000000000000000000000")]
    [InlineData("messageId", "ZZZZZZZZZZZZZZZZZZZZZZZZZZ")]
    public async Task ReadAsync_MalformedLifecycleHandle_FailsAsHiddenUnknownWithoutStoreLookup(
        string handleName,
        string handle) {
        FrontComposerMcpCommandInvoker invoker = Build(out _, out ServiceProvider provider);
        _ = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();

        FrontComposerMcpResult result = await tracker.ReadAsync(
            Args($$"""{"{{handleName}}":"{{handle}}"}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        result.Text.ShouldBe("Request failed.");
        _ = result.StructuredContent.ShouldNotBeNull();
        result.StructuredContent!["category"]!.GetValue<string>().ShouldBe("unknown_tool");
        result.StructuredContent!.ToJsonString().ShouldNotContain(CorrelationId);
        if (!string.IsNullOrEmpty(handle)) {
            result.StructuredContent!.ToJsonString().ShouldNotContain(handle);
        }
    }

    [Fact]
    public async Task ReadAsync_OversizedLifecycleHandle_FailsAsHiddenUnknownWithoutStoreLookup() {
        FrontComposerMcpCommandInvoker invoker = Build(out _, out ServiceProvider provider);
        _ = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();
        // 1024-char identifier — must be rejected before any store lookup (AC23 / T8 line 138).
        string oversized = new('A', 1024);

        FrontComposerMcpResult result = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{oversized}}"}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        result.StructuredContent!["category"]!.GetValue<string>().ShouldBe("unknown_tool");
    }

    [Fact]
    public async Task ReadAsync_BothCorrelationAndMessageId_FailsAsHiddenUnknown() {
        // P17 / AC23: the schema's `oneOf` is enforced at runtime by `arguments.Count != 1`;
        // pinning the behavior here prevents future schema/runtime drift.
        FrontComposerMcpCommandInvoker invoker = Build(out _, out ServiceProvider provider);
        _ = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();

        FrontComposerMcpResult result = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{CorrelationId}}","messageId":"{{MessageId}}"}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"correlationId":null}""")]
    [InlineData("""{"correlationId":123}""")]
    [InlineData("""{"correlationId":true}""")]
    [InlineData("""{"correlationId":{}}""")]
    [InlineData("""{"correlationId":[]}""")]
    [InlineData("""{"messageId":null}""")]
    [InlineData("""{"messageId":123}""")]
    [InlineData("""{"messageId":false}""")]
    [InlineData("""{"messageId":{}}""")]
    [InlineData("""{"messageId":[]}""")]
    public async Task ReadAsync_LifecycleHandleMustBeExactlyOneStringArgument(string json) {
        FrontComposerMcpCommandInvoker invoker = Build(out LifecycleAwareCommandService service, out ServiceProvider provider);
        _ = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();

        FrontComposerMcpResult result = await tracker.ReadAsync(
            Args(json),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        _ = result.StructuredContent.ShouldNotBeNull();
        result.StructuredContent!["category"]!.GetValue<string>().ShouldBe("unknown_tool");
        result.StructuredContent!.ToJsonString().ShouldNotContain(CorrelationId);
        result.StructuredContent!.ToJsonString().ShouldNotContain(MessageId);
        service.DispatchCount.ShouldBe(1);
    }

    [Fact]
    public async Task ReadAsync_ParallelReadsAfterTerminal_AllReturnSameTerminalSnapshot() {
        // AC18 / P4: simultaneous lifecycle reads against a terminal entry must converge to the
        // same idempotent terminal snapshot without duplicate registration or duplicate dispatch.
        FrontComposerMcpCommandInvoker invoker = Build(out LifecycleAwareCommandService service, out ServiceProvider provider);
        _ = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();

        Task<FrontComposerMcpResult>[] reads = Enumerable.Range(0, 16).Select(_ => Task.Run(() =>
            tracker.ReadAsync(Args($$"""{"correlationId":"{{CorrelationId}}"}"""), CancellationToken.None))).ToArray();
        FrontComposerMcpResult[] results = await Task.WhenAll(reads);

        results.Length.ShouldBe(16);
        foreach (FrontComposerMcpResult result in results) {
            result.IsError.ShouldBeFalse();
            result.StructuredContent!["state"]!.GetValue<string>().ShouldBe("Confirmed");
            result.StructuredContent!["terminal"]!.GetValue<bool>().ShouldBeTrue();
        }

        // Dispatch must have run exactly once even though 16 readers raced.
        service.DispatchCount.ShouldBe(1);
    }

    [Fact]
    public async Task ReadAsync_OutOfOrderObserverDelivery_PreservesMonotonicSequence() {
        // AC21 / P18: out-of-order observer enqueue must still produce a Sequence-ordered snapshot.
        // The MCP edge orders by source-of-truth Sequence, not by arrival/clock.
        FrontComposerMcpCommandInvoker invoker = Build(
            out _,
            out ServiceProvider provider,
            configureOptions: o => o.MaxLifecycleTransitionHistory = 32);
        _ = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();

        FrontComposerMcpResult snapshot = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{CorrelationId}}"}"""),
            TestContext.Current.CancellationToken);

        snapshot.IsError.ShouldBeFalse();
        JsonElement transitions = snapshot.StructuredContent!["transitions"]!.Deserialize<JsonElement>();
        // Every transition must carry a strictly increasing sequence regardless of delivery order.
        long previous = 0;
        for (int i = 0; i < transitions.GetArrayLength(); i++) {
            long seq = transitions[i].GetProperty("sequence").GetInt64();
            seq.ShouldBeGreaterThan(previous);
            previous = seq;
        }
    }

    [Fact]
    public async Task ReadAsync_DuplicateConfirmedRedelivery_DoesNotGrowAgentHistory() {
        // P52: same-state Confirmed re-delivery must not append additional rows to the bounded
        // history — otherwise the truncation loop would eventually evict the original Acknowledged.
        FrontComposerMcpCommandInvoker invoker = Build(out _, out ServiceProvider provider);
        _ = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();

        FrontComposerMcpResult before = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{CorrelationId}}"}"""),
            TestContext.Current.CancellationToken);
        int beforeCount = before.StructuredContent!["transitions"]!.AsArray().Count;

        for (int i = 0; i < 5; i++) {
            RecordObserved(provider, CommandLifecycleState.Confirmed, MessageId);
        }

        FrontComposerMcpResult after = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{CorrelationId}}"}"""),
            TestContext.Current.CancellationToken);

        after.StructuredContent!["transitions"]!.AsArray().Count.ShouldBe(beforeCount);
        after.StructuredContent!["state"]!.GetValue<string>().ShouldBe("Confirmed");
    }

    [Fact]
    public async Task ReadAsync_LateIdempotencyFlagCannotReviseFirstConfirmedTerminal() {
        FrontComposerMcpCommandInvoker invoker = Build(out LifecycleAwareCommandService service, out ServiceProvider provider);
        service.CompleteSynchronously = false;
        _ = await invoker.InvokeAsync("Billing.PayInvoiceCommand.Execute", Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();

        RecordObserved(provider, CommandLifecycleState.Confirmed, MessageId);
        FrontComposerMcpResult first = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{CorrelationId}}"}"""), TestContext.Current.CancellationToken);
        string original = first.StructuredContent!.ToJsonString();
        first.StructuredContent["outcome"]!["category"]!.GetValue<string>().ShouldBe("confirmed");

        RecordObserved(provider, CommandLifecycleState.Confirmed, MessageId, idempotencyResolved: true);
        RecordObserved(provider, CommandLifecycleState.Rejected, MessageId);
        FrontComposerMcpResult after = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{CorrelationId}}"}"""), TestContext.Current.CancellationToken);
        after.StructuredContent!.ToJsonString().ShouldBe(original);
    }

    [Fact]
    public async Task InvokeAsync_CommandRejected_RejectionEnvelopeIncludesMessageAndCorrelationId() {
        // D8: agents must be able to correlate a synchronous rejection with the dispatched handle.
        FrontComposerMcpCommandInvoker invoker = Build(out LifecycleAwareCommandService service, out _);
        service.RejectNext = true;

        FrontComposerMcpResult result = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.StructuredContent!["messageId"]!.GetValue<string>().ShouldBe(MessageId);
        // Activity may be unset, in which case CorrelationId falls back to the messageId.
        string emittedCorrelationId = result.StructuredContent!["correlationId"]!.GetValue<string>();
        emittedCorrelationId.ShouldNotBeNullOrWhiteSpace();
        result.StructuredContent!["outcome"]!["category"]!.GetValue<string>().ShouldBe("rejected");
    }

    [Fact]
    public async Task InvokeAsync_ValidationFailure_OutcomeCategoryIsValidation() {
        // P49: validation failures from the dispatcher must use a distinct outer envelope
        // category so agents can branch on outcome.category between protocol-layer validation and
        // domain rejection. (Schema-level malformed-input checks short-circuit earlier with
        // FrontComposerMcpFailureCategory.ValidationFailed and no structured payload.)
        FrontComposerMcpCommandInvoker invoker = Build(out LifecycleAwareCommandService service, out _);
        service.ValidateRejectNext = true;

        FrontComposerMcpResult result = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.ValidationFailed);
        _ = result.StructuredContent.ShouldNotBeNull();
        result.StructuredContent!["outcome"]!["category"]!.GetValue<string>().ShouldBe("validation");
        result.StructuredContent!["outcome"]!["rejection"]!["reasonCategory"]!.GetValue<string>().ShouldBe("validation");
        result.StructuredContent!["outcome"]!["rejection"]!["errorCode"]!.GetValue<string>().ShouldBe("COMMAND_VALIDATION_FAILED");
    }

    [Fact]
    public async Task ReadAsync_ReplayAfterRejected_PreservesRejectedTerminal() {
        // AC19 / P5: replay after terminal Rejected must preserve the rejection terminal for
        // authorized lifecycle reads; a duplicate Confirmed delivery cannot upgrade the outcome.
        FrontComposerMcpCommandInvoker invoker = Build(out LifecycleAwareCommandService service, out ServiceProvider provider);
        service.CompleteSynchronously = false;
        _ = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();

        RecordObserved(provider, CommandLifecycleState.Rejected, MessageId);
        // Replay (idempotent re-delivery of the rejection) must not regress.
        RecordObserved(provider, CommandLifecycleState.Rejected, MessageId);
        // A late Confirmed cannot upgrade the rejection (terminal regression guard).
        RecordObserved(provider, CommandLifecycleState.Confirmed, MessageId);

        FrontComposerMcpResult result1 = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{CorrelationId}}"}"""),
            TestContext.Current.CancellationToken);
        FrontComposerMcpResult result2 = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{CorrelationId}}"}"""),
            TestContext.Current.CancellationToken);

        result1.StructuredContent!["state"]!.GetValue<string>().ShouldBe("Rejected");
        result2.StructuredContent!["state"]!.GetValue<string>().ShouldBe("Rejected");
        // Repeated reads return the identical snapshot.
        result1.StructuredContent!.ToJsonString().ShouldBe(result2.StructuredContent!.ToJsonString());
    }

    [Fact]
    public async Task ReadAsync_ReplayAfterIdempotentConfirmed_StaysIdempotentConfirmed() {
        // AC19 / D3: idempotency-resolved Confirmed survives subsequent same-key reads; the
        // outcome category remains idempotent_confirmed.
        FrontComposerMcpCommandInvoker invoker = Build(out LifecycleAwareCommandService service, out ServiceProvider provider);
        service.CompleteSynchronously = false;
        _ = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();

        RecordObserved(provider, CommandLifecycleState.Confirmed, MessageId, idempotencyResolved: true);
        // Replay re-delivery should not regress the IdempotentConfirmed outcome.
        RecordObserved(provider, CommandLifecycleState.Confirmed, MessageId, idempotencyResolved: true);

        FrontComposerMcpResult result = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{CorrelationId}}"}"""),
            TestContext.Current.CancellationToken);

        result.StructuredContent!["outcome"]!["category"]!.GetValue<string>().ShouldBe("idempotent_confirmed");
    }

    [Fact]
    public async Task TrackAcknowledged_RetryAfterIsCarriedToSnapshot() {
        // P48: snapshot retry hint matches the dispatcher-supplied (clamped) value, not the
        // configured default. The fake dispatcher emits RetryAfter=250ms.
        FrontComposerMcpCommandInvoker invoker = Build(
            out _,
            out ServiceProvider provider,
            configureOptions: o => {
                o.DefaultLifecycleRetryAfterMs = 999;
                o.MinLifecycleRetryAfterMs = 1;
                o.MaxLifecycleRetryAfterMs = 10_000;
            });
        _ = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();

        FrontComposerMcpResult snapshot = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{CorrelationId}}"}"""),
            TestContext.Current.CancellationToken);

        // Dispatcher emitted 250 ms; this must beat the configured default of 999 ms.
        snapshot.StructuredContent!["retry"]!["retryAfterMs"]!.GetValue<int>().ShouldBe(250);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void TrackAcknowledgedRejectsInvalidTimeoutBeforeStoringEntry(int timeout)
    {
        FrontComposerMcpOptions currentOptions = new() { MaxLifecycleInProgressMs = timeout };
        using FrontComposerMcpLifecycleStore store = new(Options.Create(currentOptions));
        McpCommandDescriptor descriptor = Manifest(policyName: null).Commands.Single();
        ILifecycleStateService lifecycle = Substitute.For<ILifecycleStateService>();

        _ = Should.Throw<ArgumentOutOfRangeException>(() => store.TrackAcknowledged(
            descriptor, OwnerContext, new CommandResult(MessageId, CommandResultStatus.Accepted, CorrelationId),
            [], lifecycle, TestContext.Current.CancellationToken));

        lifecycle.ReceivedCalls().ShouldBeEmpty();
        store.TryReadSnapshot(CorrelationId, OwnerContext, currentOptions, out _, out _).ShouldBeFalse();
        store.TryReadSnapshot(MessageId, OwnerContext, currentOptions, out _, out _).ShouldBeFalse();
    }

    [Theory]
    [InlineData(OverflowUlid, CorrelationId)]
    [InlineData(MessageId, OverflowUlid)]
    [InlineData("", CorrelationId)]
    [InlineData(" ", CorrelationId)]
    [InlineData(MessageId, "")]
    [InlineData(MessageId, " ")]
    public void TrackAcknowledged_OverflowDispatcherHandle_RejectsBeforeSubscriptionOrStorage(
        string messageId,
        string correlationId) {
        FrontComposerMcpOptions currentOptions = new();
        using FrontComposerMcpLifecycleStore store = new(Options.Create(currentOptions));
        using RecordingLifecycleStateService lifecycle = new();

        FrontComposerMcpException exception = Should.Throw<FrontComposerMcpException>(() => store.TrackAcknowledged(
            Manifest(policyName: null).Commands.Single(),
            OwnerContext,
            new CommandResult(messageId, CommandResultStatus.Accepted, correlationId),
            [],
            lifecycle,
            TestContext.Current.CancellationToken));

        exception.Category.ShouldBe(FrontComposerMcpFailureCategory.UnsupportedSchema);
        exception.Message.ShouldBe(nameof(FrontComposerMcpFailureCategory.UnsupportedSchema));
        lifecycle.SubscriptionCount.ShouldBe(0);
        lifecycle.TransitionCount.ShouldBe(0);
        store.TryReadSnapshot(MessageId, OwnerContext, currentOptions, out _, out _).ShouldBeFalse();
        store.TryReadSnapshot(CorrelationId, OwnerContext, currentOptions, out _, out _).ShouldBeFalse();
    }

    [Theory]
    [InlineData(OverflowUlid)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(NeverIssuedHandle)]
    public void TrackAcknowledged_OverflowPendingTransition_RejectsBeforeSubscriptionOrStorage(string transitionMessageId) {
        FrontComposerMcpOptions currentOptions = new();
        using FrontComposerMcpLifecycleStore store = new(Options.Create(currentOptions));
        using RecordingLifecycleStateService lifecycle = new();

        FrontComposerMcpException exception = Should.Throw<FrontComposerMcpException>(() => store.TrackAcknowledged(
            Manifest(policyName: null).Commands.Single(),
            OwnerContext,
            new CommandResult(MessageId, CommandResultStatus.Accepted, CorrelationId),
            [(CommandLifecycleState.Syncing, transitionMessageId)],
            lifecycle,
            TestContext.Current.CancellationToken));

        exception.Category.ShouldBe(FrontComposerMcpFailureCategory.UnsupportedSchema);
        exception.Message.ShouldBe(nameof(FrontComposerMcpFailureCategory.UnsupportedSchema));
        lifecycle.SubscriptionCount.ShouldBe(0);
        lifecycle.TransitionCount.ShouldBe(0);
        store.TryReadSnapshot(MessageId, OwnerContext, currentOptions, out _, out _).ShouldBeFalse();
        store.TryReadSnapshot(CorrelationId, OwnerContext, currentOptions, out _, out _).ShouldBeFalse();
    }

    [Fact]
    public void TryRecordObservedTransition_OverflowHandle_IsRejectedWithoutSnapshotMutation() {
        FrontComposerMcpOptions currentOptions = new();
        using FrontComposerMcpLifecycleStore store = new(Options.Create(currentOptions));
        using RecordingLifecycleStateService lifecycle = new();
        _ = store.TrackAcknowledged(
            Manifest(policyName: null).Commands.Single(),
            OwnerContext,
            new CommandResult(MessageId, CommandResultStatus.Accepted, CorrelationId),
            [],
            lifecycle,
            TestContext.Current.CancellationToken);
        store.TryReadSnapshot(CorrelationId, OwnerContext, currentOptions, out _, out McpLifecycleSnapshot before).ShouldBeTrue();

        store.TryRecordObservedTransition(CreateTransition(OverflowUlid, MessageId)).ShouldBeFalse();
        store.TryRecordObservedTransition(CreateTransition(CorrelationId, OverflowUlid)).ShouldBeFalse();

        store.TryReadSnapshot(CorrelationId, OwnerContext, currentOptions, out _, out McpLifecycleSnapshot after).ShouldBeTrue();
        after.ToJson().ToJsonString().ShouldBe(before.ToJson().ToJsonString());
        after.ToJson().ToJsonString().ShouldNotContain(OverflowUlid);
    }

    [Theory]
    [InlineData(CorrelationId, OverflowUlid, OverflowUlid)]
    [InlineData(CorrelationId, NeverIssuedHandle, NeverIssuedHandle)]
    [InlineData("01JZ0R5K9N8W4Y7V3Q2P6C1A0D", MessageId, "01JZ0R5K9N8W4Y7V3Q2P6C1A0D")]
    public void TrackAcknowledged_SubscriptionReplayWithOverflowMessageId_DoesNotMutateOrDiscloseSnapshot(
        string replayCorrelationId,
        string replayMessageId,
        string discardedIdentifier) {
        FrontComposerMcpOptions currentOptions = new();
        using FrontComposerMcpLifecycleStore baselineStore = new(Options.Create(currentOptions));
        using FrontComposerMcpLifecycleStore replayStore = new(Options.Create(currentOptions));
        using RecordingLifecycleStateService baselineLifecycle = new();
        using ReplayingLifecycleStateService replayLifecycle = new(CreateTransition(replayCorrelationId, replayMessageId));
        CommandResult result = new(MessageId, CommandResultStatus.Accepted, CorrelationId);
        McpCommandDescriptor descriptor = Manifest(policyName: null).Commands.Single();
        FrontComposerMcpUlid.IsCanonical(replayCorrelationId).ShouldBeTrue();
        _ = baselineStore.TrackAcknowledged(
            descriptor,
            OwnerContext,
            result,
            [],
            baselineLifecycle,
            TestContext.Current.CancellationToken);
        _ = replayStore.TrackAcknowledged(
            descriptor,
            OwnerContext,
            result,
            [],
            replayLifecycle,
            TestContext.Current.CancellationToken);
        baselineStore.TryReadSnapshot(CorrelationId, OwnerContext, currentOptions, out _, out McpLifecycleSnapshot baseline).ShouldBeTrue();
        replayStore.TryReadSnapshot(CorrelationId, OwnerContext, currentOptions, out _, out McpLifecycleSnapshot replayed).ShouldBeTrue();

        replayLifecycle.ReplayCount.ShouldBe(1);
        replayed.ToJson().ToJsonString().ShouldBe(baseline.ToJson().ToJsonString());
        replayed.ToJson().ToJsonString().ShouldNotContain(discardedIdentifier);
    }

    [Theory]
    [InlineData("TENANT-A", "agent-a")]
    [InlineData("Tenant-a", "agent-a")]
    [InlineData("tenant-a", "AGENT-A")]
    [InlineData("tenant-a ", "agent-a")]
    [InlineData("tenant-a", " agent-a")]
    public void StoreReadByCaseOrPaddingVariantPrincipalMissesLikeNeverIssuedHandle(string tenantId, string userId) {
        // E14R-AI-1: ownership is an exact ordinal match on both identifiers, never a normalized one.
        FrontComposerMcpOptions currentOptions = new();
        using FrontComposerMcpLifecycleStore store = new(Options.Create(currentOptions));
        using RecordingLifecycleStateService lifecycle = new();
        _ = store.TrackAcknowledged(
            Manifest(policyName: null).Commands.Single(),
            OwnerContext,
            new CommandResult(MessageId, CommandResultStatus.Accepted, CorrelationId),
            [],
            lifecycle,
            TestContext.Current.CancellationToken);

        AssertStoreMissesLikeNeverIssuedHandle(store, AgentContext(tenantId, userId), currentOptions);
        store.TryReadSnapshot(CorrelationId, OwnerContext, currentOptions, out _, out _).ShouldBeTrue();
        store.TryReadSnapshot(MessageId, OwnerContext, currentOptions, out _, out _).ShouldBeTrue();
    }

    [Theory]
    [InlineData("", "agent-a")]
    [InlineData(" ", "agent-a")]
    [InlineData("tenant-a", "")]
    [InlineData("tenant-a", "\t")]
    [InlineData("", "")]
    public void StoreReadByBlankPrincipalMissesLikeNeverIssuedHandle(string tenantId, string userId) {
        FrontComposerMcpOptions currentOptions = new();
        using FrontComposerMcpLifecycleStore store = new(Options.Create(currentOptions));
        using RecordingLifecycleStateService lifecycle = new();
        _ = store.TrackAcknowledged(
            Manifest(policyName: null).Commands.Single(),
            OwnerContext,
            new CommandResult(MessageId, CommandResultStatus.Accepted, CorrelationId),
            [],
            lifecycle,
            TestContext.Current.CancellationToken);

        AssertStoreMissesLikeNeverIssuedHandle(store, AgentContext(tenantId, userId), currentOptions);
        store.TryReadSnapshot(CorrelationId, OwnerContext, currentOptions, out _, out _).ShouldBeTrue();
    }

    [Theory]
    [InlineData("", "agent-a")]
    [InlineData(" ", "agent-a")]
    [InlineData("tenant-a", "")]
    [InlineData("tenant-a", "\t")]
    public void StoreAcknowledgementWithoutIdentifiedCreatorFailsClosedBeforeStorage(string tenantId, string userId) {
        // An entry without an owner could never be read back, so it is refused before it is stored.
        FrontComposerMcpOptions currentOptions = new();
        using FrontComposerMcpLifecycleStore store = new(Options.Create(currentOptions));
        using RecordingLifecycleStateService lifecycle = new();

        FrontComposerMcpException exception = Should.Throw<FrontComposerMcpException>(() => store.TrackAcknowledged(
            Manifest(policyName: null).Commands.Single(),
            AgentContext(tenantId, userId),
            new CommandResult(MessageId, CommandResultStatus.Accepted, CorrelationId),
            [(CommandLifecycleState.Confirmed, MessageId)],
            lifecycle,
            TestContext.Current.CancellationToken));

        exception.Category.ShouldBe(FrontComposerMcpFailureCategory.UnsupportedSchema);
        lifecycle.SubscriptionCount.ShouldBe(0);
        lifecycle.TransitionCount.ShouldBe(0);
        AssertStoreMissesLikeNeverIssuedHandle(store, OwnerContext, currentOptions);

        // Nothing was stored for the refused creator, so the same handles remain free for a real owner.
        McpCommandAcknowledgement acknowledgement = store.TrackAcknowledged(
            Manifest(policyName: null).Commands.Single(),
            OwnerContext,
            new CommandResult(MessageId, CommandResultStatus.Accepted, CorrelationId),
            [],
            lifecycle,
            TestContext.Current.CancellationToken);
        acknowledgement.CorrelationId.ShouldBe(CorrelationId);
        store.TryReadSnapshot(CorrelationId, OwnerContext, currentOptions, out _, out _).ShouldBeTrue();
    }

    [Theory]
    [InlineData("tenant-a", "agent-b")]
    [InlineData("tenant-b", "agent-b")]
    [InlineData("tenant-b", "agent-a")]
    [InlineData("TENANT-A", "agent-a")]
    public void StoreReacknowledgementOwnedByAnotherPrincipalFailsClosedWithoutMutation(string tenantId, string userId) {
        // E14R-AI-1 D3: a dispatcher that hands back handles owned by another principal must not reach,
        // mutate, or disclose the owner's entry.
        const string ForeignMessageId = "01JZ0R5K9N8W4Y7V3Q2P6C1A0E";
        const string ForeignCorrelationId = "01JZ0R5K9N8W4Y7V3Q2P6C1A0F";
        FrontComposerMcpOptions currentOptions = new();
        using FrontComposerMcpLifecycleStore store = new(Options.Create(currentOptions));
        using RecordingLifecycleStateService ownerLifecycle = new();
        using RecordingLifecycleStateService foreignLifecycle = new();
        McpCommandDescriptor descriptor = Manifest(policyName: null).Commands.Single();
        FrontComposerMcpAgentContext foreign = AgentContext(tenantId, userId);
        _ = store.TrackAcknowledged(
            descriptor,
            OwnerContext,
            new CommandResult(MessageId, CommandResultStatus.Accepted, CorrelationId, RetryAfter: TimeSpan.FromMilliseconds(250)),
            [],
            ownerLifecycle,
            TestContext.Current.CancellationToken);
        store.TryReadSnapshot(CorrelationId, OwnerContext, currentOptions, out _, out McpLifecycleSnapshot before).ShouldBeTrue();

        FrontComposerMcpException correlationCollision = Should.Throw<FrontComposerMcpException>(() => store.TrackAcknowledged(
            descriptor,
            foreign,
            new CommandResult(ForeignMessageId, CommandResultStatus.Accepted, CorrelationId, RetryAfter: TimeSpan.FromMilliseconds(4_000)),
            [(CommandLifecycleState.Confirmed, ForeignMessageId)],
            foreignLifecycle,
            TestContext.Current.CancellationToken));
        FrontComposerMcpException messageCollision = Should.Throw<FrontComposerMcpException>(() => store.TrackAcknowledged(
            descriptor,
            foreign,
            new CommandResult(MessageId, CommandResultStatus.Accepted, ForeignCorrelationId, RetryAfter: TimeSpan.FromMilliseconds(4_000)),
            [(CommandLifecycleState.Confirmed, MessageId)],
            foreignLifecycle,
            TestContext.Current.CancellationToken));

        correlationCollision.Category.ShouldBe(FrontComposerMcpFailureCategory.UnsupportedSchema);
        messageCollision.Category.ShouldBe(FrontComposerMcpFailureCategory.UnsupportedSchema);
        foreignLifecycle.SubscriptionCount.ShouldBe(0);
        foreignLifecycle.TransitionCount.ShouldBe(0);
        store.TryReadSnapshot(CorrelationId, OwnerContext, currentOptions, out _, out McpLifecycleSnapshot after).ShouldBeTrue();
        after.ToJson().ToJsonString().ShouldBe(before.ToJson().ToJsonString());
        after.ToJson().ToJsonString().ShouldNotContain(ForeignMessageId);
        store.TryReadSnapshot(ForeignMessageId, OwnerContext, currentOptions, out _, out _).ShouldBeFalse();
        store.TryReadSnapshot(ForeignCorrelationId, OwnerContext, currentOptions, out _, out _).ShouldBeFalse();
        store.TryReadSnapshot(ForeignCorrelationId, foreign, currentOptions, out _, out _).ShouldBeFalse();
        AssertStoreMissesLikeNeverIssuedHandle(store, foreign, currentOptions);
    }

    [Fact]
    public void StoreReacknowledgementBySamePrincipalReusesOwnedEntry() {
        // Ownership compares identifier values, so an equal context from a later request scope still owns the entry.
        FrontComposerMcpOptions currentOptions = new();
        using FrontComposerMcpLifecycleStore store = new(Options.Create(currentOptions));
        using RecordingLifecycleStateService lifecycle = new();
        McpCommandDescriptor descriptor = Manifest(policyName: null).Commands.Single();
        CommandResult result = new(MessageId, CommandResultStatus.Accepted, CorrelationId);
        _ = store.TrackAcknowledged(descriptor, OwnerContext, result, [], lifecycle, TestContext.Current.CancellationToken);

        McpCommandAcknowledgement acknowledgement = store.TrackAcknowledged(
            descriptor,
            AgentContext("tenant-a", "agent-a"),
            result,
            [(CommandLifecycleState.Confirmed, MessageId)],
            lifecycle,
            TestContext.Current.CancellationToken);

        acknowledgement.CorrelationId.ShouldBe(CorrelationId);
        store.TryReadSnapshot(MessageId, AgentContext("tenant-a", "agent-a"), currentOptions, out _, out McpLifecycleSnapshot snapshot)
            .ShouldBeTrue();
        snapshot.State.ShouldBe(CommandLifecycleState.Confirmed);
    }

    [Theory]
    [InlineData("auth-failed")]
    [InlineData("tenant-missing")]
    [InlineData("blank-tenant")]
    [InlineData("blank-user")]
    [InlineData("unauthenticated")]
    public async Task ReadByFailingOrBlankReaderMatchesNeverIssuedHandle(string readerState) {
        // E14R-AI-1 D2: the reader is resolved before the handle lookup, so an unusable reader gets the same
        // hidden-unknown result for an issued handle as for a handle that was never issued.
        Func<FrontComposerMcpAgentContext> currentContext = () => OwnerContext;
        IFrontComposerMcpAgentContextAccessor accessor = Substitute.For<IFrontComposerMcpAgentContextAccessor>();
        _ = accessor.GetContext().Returns(_ => currentContext());
        FrontComposerMcpCommandInvoker invoker = Build(out _, out ServiceProvider provider, accessor: accessor);
        FrontComposerMcpResult acknowledgement = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);
        acknowledgement.IsError.ShouldBeFalse();
        FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();

        currentContext = readerState switch {
            "auth-failed" => () => throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.AuthFailed),
            "tenant-missing" => () => throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.TenantMissing),
            "blank-tenant" => () => AgentContext(" ", "agent-a"),
            "blank-user" => () => AgentContext("tenant-a", ""),
            "unauthenticated" => () => new FrontComposerMcpAgentContext("tenant-a", "agent-a", new ClaimsPrincipal(new ClaimsIdentity())),
            _ => throw new ArgumentOutOfRangeException(nameof(readerState), readerState, null),
        };
        FrontComposerMcpResult byCorrelation = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{CorrelationId}}"}"""),
            TestContext.Current.CancellationToken);
        FrontComposerMcpResult byMessage = await tracker.ReadAsync(
            Args($$"""{"messageId":"{{MessageId}}"}"""),
            TestContext.Current.CancellationToken);
        FrontComposerMcpResult neverIssued = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{NeverIssuedHandle}}"}"""),
            TestContext.Current.CancellationToken);

        neverIssued.IsError.ShouldBeTrue();
        neverIssued.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        neverIssued.StructuredContent!["category"]!.GetValue<string>().ShouldBe("unknown_tool");
        Serialize(byCorrelation).ShouldBe(Serialize(neverIssued));
        Serialize(byMessage).ShouldBe(Serialize(neverIssued));
        Serialize(byCorrelation).ShouldNotContain(CorrelationId);
        Serialize(byMessage).ShouldNotContain(MessageId);

        currentContext = () => OwnerContext;
        FrontComposerMcpResult owner = await tracker.ReadAsync(
            Args($$"""{"correlationId":"{{CorrelationId}}"}"""),
            TestContext.Current.CancellationToken);
        owner.IsError.ShouldBeFalse();
        owner.StructuredContent!["correlationId"]!.GetValue<string>().ShouldBe(CorrelationId);
    }

    private static void AssertStoreMissesLikeNeverIssuedHandle(
        FrontComposerMcpLifecycleStore store,
        FrontComposerMcpAgentContext reader,
        FrontComposerMcpOptions currentOptions) {
        foreach (string handle in new[] { CorrelationId, MessageId, NeverIssuedHandle }) {
            store.TryReadSnapshot(handle, reader, currentOptions, out McpCommandDescriptor descriptor, out McpLifecycleSnapshot snapshot)
                .ShouldBeFalse();
            descriptor.ShouldBeNull();
            snapshot.ShouldBeNull();
        }
    }

    [Theory]
    [InlineData("message")]
    [InlineData("protocol")]
    [InlineData("type")]
    [InlineData("context")]
    [InlineData("title")]
    [InlineData("description")]
    [InlineData("policy")]
    [InlineData("parameter")]
    [InlineData("enum")]
    [InlineData("badge")]
    [InlineData("derivable")]
    [InlineData("fingerprint")]
    public void StoreConflictingRetryRefusesBeforeMutation(string change) {
        FrontComposerMcpOptions currentOptions = new();
        using FrontComposerMcpLifecycleStore store = new(Options.Create(currentOptions));
        using RecordingLifecycleStateService lifecycle = new();
        McpCommandDescriptor descriptor = Manifest(null).Commands.Single();
        CommandResult result = new(MessageId, CommandResultStatus.Accepted, CorrelationId, RetryAfter: TimeSpan.FromMilliseconds(250));
        _ = store.TrackAcknowledged(descriptor, OwnerContext, result, [], lifecycle, TestContext.Current.CancellationToken);
        store.TryReadSnapshot(CorrelationId, OwnerContext, currentOptions, out _, out McpLifecycleSnapshot before).ShouldBeTrue();
        McpCommandDescriptor changed = change switch {
            "protocol" => descriptor with { ProtocolName = "Billing.Other.Execute" },
            "type" => descriptor with { CommandTypeName = "Other" },
            "context" => descriptor with { BoundedContext = "Other" },
            "title" => descriptor with { Title = "Other" },
            "description" => descriptor with { Description = "Other" },
            "policy" => descriptor with { AuthorizationPolicyName = "Other" },
            "parameter" => descriptor with { Parameters = [descriptor.Parameters[0] with { IsRequired = false }] },
            "enum" => descriptor with { Parameters = [descriptor.Parameters[0] with { EnumValues = ["Other"] }] },
            "badge" => descriptor with { Parameters = [descriptor.Parameters[0] with { BadgeMappings = new Dictionary<string, string> { ["Other"] = "Danger" } }] },
            "derivable" => descriptor with { DerivablePropertyNames = ["TenantId"] },
            "fingerprint" => descriptor with { Fingerprint = new Hexalith.FrontComposer.Contracts.Schema.SchemaFingerprint("sha256-canonical-json-v1", "other") },
            _ => descriptor,
        };
        using RecordingLifecycleStateService retryLifecycle = new();
        FrontComposerMcpException failure = Should.Throw<FrontComposerMcpException>(() => store.TrackAcknowledged(
            changed, OwnerContext,
            result with { MessageId = change == "message" ? NeverIssuedHandle : MessageId, RetryAfter = TimeSpan.FromSeconds(4) },
            [(CommandLifecycleState.Confirmed, MessageId)], retryLifecycle, TestContext.Current.CancellationToken));
        failure.Category.ShouldBe(FrontComposerMcpFailureCategory.UnsupportedSchema);
        retryLifecycle.SubscriptionCount.ShouldBe(0);
        retryLifecycle.TransitionCount.ShouldBe(0);
        store.TryReadSnapshot(CorrelationId, OwnerContext, currentOptions, out _, out McpLifecycleSnapshot after).ShouldBeTrue();
        after.ToJson().ToJsonString().ShouldBe(before.ToJson().ToJsonString());
        store.TryReadSnapshot(NeverIssuedHandle, OwnerContext, currentOptions, out _, out _).ShouldBeFalse();
    }

    [Fact]
    public void StoreStructurallyEqualDescriptorRetrySucceeds() {
        FrontComposerMcpOptions currentOptions = new();
        using FrontComposerMcpLifecycleStore store = new(Options.Create(currentOptions));
        using RecordingLifecycleStateService lifecycle = new();
        McpCommandDescriptor descriptor = Manifest(null).Commands.Single() with {
            Parameters = [Manifest(null).Commands.Single().Parameters[0] with {
                EnumValues = ["a", "b"], BadgeMappings = new Dictionary<string, string> { ["a"] = "Success", ["b"] = "Danger" } }],
        };
        CommandResult result = new(MessageId, CommandResultStatus.Accepted, CorrelationId);
        _ = store.TrackAcknowledged(descriptor, OwnerContext, result, [], lifecycle, TestContext.Current.CancellationToken);
        McpCommandDescriptor equal = descriptor with {
            Parameters = [descriptor.Parameters[0] with {
                EnumValues = ["a", "b"], BadgeMappings = new Dictionary<string, string> { ["b"] = "Danger", ["a"] = "Success" } }],
            DerivablePropertyNames = descriptor.DerivablePropertyNames.ToArray(),
        };
        _ = store.TrackAcknowledged(equal, OwnerContext, result, [], lifecycle, TestContext.Current.CancellationToken);
        lifecycle.TransitionCount.ShouldBe(2);
        store.TryReadSnapshot(MessageId, OwnerContext, currentOptions, out _, out McpLifecycleSnapshot snapshot).ShouldBeTrue();
        snapshot.MessageId.ShouldBe(MessageId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void StoreRetryTreatsOmittedAndEmptyBadgeMappingsAsEqual(bool omitInitialMapping) {
        FrontComposerMcpOptions currentOptions = new();
        using FrontComposerMcpLifecycleStore store = new(Options.Create(currentOptions));
        using RecordingLifecycleStateService lifecycle = new();
        McpCommandDescriptor descriptor = Manifest(null).Commands.Single();
        McpParameterDescriptor parameter = descriptor.Parameters[0];
        Dictionary<string, string> empty = new(StringComparer.Ordinal);
        McpCommandDescriptor initial = descriptor with {
            Parameters = [parameter with { BadgeMappings = omitInitialMapping ? null : empty }],
        };
        McpCommandDescriptor retry = descriptor with {
            Parameters = [parameter with { BadgeMappings = omitInitialMapping ? empty : null }],
        };
        CommandResult result = new(MessageId, CommandResultStatus.Accepted, CorrelationId);

        McpCommandAcknowledgement original = store.TrackAcknowledged(
            initial, OwnerContext, result, [], lifecycle, TestContext.Current.CancellationToken);
        McpCommandAcknowledgement repeated = store.TrackAcknowledged(
            retry, OwnerContext, result, [], lifecycle, TestContext.Current.CancellationToken);

        repeated.ShouldBe(original);
        lifecycle.TransitionCount.ShouldBe(2);
        store.TryReadSnapshot(MessageId, OwnerContext, currentOptions, out McpCommandDescriptor retained, out McpLifecycleSnapshot snapshot).ShouldBeTrue();
        snapshot.MessageId.ShouldBe(MessageId);
        if (omitInitialMapping) {
            retained.Parameters[0].BadgeMappings.ShouldBeNull();
        }
        else {
            retained.Parameters[0].BadgeMappings.ShouldNotBeNull().ShouldBeEmpty();
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void StoreRetryRejectsPopulatedMapAndEmptyMapAsDifferent(bool populatedInitially) {
        FrontComposerMcpOptions currentOptions = new();
        using FrontComposerMcpLifecycleStore store = new(Options.Create(currentOptions));
        using RecordingLifecycleStateService lifecycle = new();
        using RecordingLifecycleStateService retryLifecycle = new();
        McpCommandDescriptor descriptor = Manifest(null).Commands.Single();
        McpParameterDescriptor parameter = descriptor.Parameters[0];
        Dictionary<string, string> empty = new(StringComparer.Ordinal);
        Dictionary<string, string> mapped = new(StringComparer.Ordinal) { ["original"] = "Success" };
        McpCommandDescriptor initial = descriptor with {
            Parameters = [parameter with { BadgeMappings = populatedInitially ? mapped : empty }],
        };
        McpCommandDescriptor retry = descriptor with {
            Parameters = [parameter with { BadgeMappings = populatedInitially ? empty : mapped }],
        };
        CommandResult result = new(MessageId, CommandResultStatus.Accepted, CorrelationId);

        _ = store.TrackAcknowledged(initial, OwnerContext, result, [], lifecycle, TestContext.Current.CancellationToken);
        Should.Throw<FrontComposerMcpException>(() => store.TrackAcknowledged(
            retry, OwnerContext, result, [(CommandLifecycleState.Confirmed, MessageId)], retryLifecycle, TestContext.Current.CancellationToken))
            .Category.ShouldBe(FrontComposerMcpFailureCategory.UnsupportedSchema);

        retryLifecycle.SubscriptionCount.ShouldBe(0);
        store.TryReadSnapshot(MessageId, OwnerContext, currentOptions, out McpCommandDescriptor retained, out McpLifecycleSnapshot snapshot).ShouldBeTrue();
        snapshot.State.ShouldBe(CommandLifecycleState.Acknowledged);
        retained.Parameters[0].BadgeMappings.ShouldNotBeNull().Count.ShouldBe(populatedInitially ? 1 : 0);
    }

    [Fact]
    public void StoreRetryDetectsMutationOfCallerOwnedDescriptorCollections() {
        List<string> enumValues = ["original"];
        Dictionary<string, string> badges = new(StringComparer.Ordinal) { ["original"] = "Success" };
        McpCommandDescriptor descriptor = Manifest(null).Commands.Single();
        descriptor = descriptor with { Parameters = [descriptor.Parameters[0] with { EnumValues = enumValues, BadgeMappings = badges }] };
        FrontComposerMcpOptions currentOptions = new();
        using FrontComposerMcpLifecycleStore store = new(Options.Create(currentOptions));
        using RecordingLifecycleStateService lifecycle = new();
        CommandResult result = new(MessageId, CommandResultStatus.Accepted, CorrelationId);
        _ = store.TrackAcknowledged(descriptor, OwnerContext, result, [], lifecycle, TestContext.Current.CancellationToken);
        enumValues.Add("changed");
        badges["original"] = "Danger";
        using RecordingLifecycleStateService retry = new();
        Should.Throw<FrontComposerMcpException>(() => store.TrackAcknowledged(descriptor, OwnerContext, result,
            [(CommandLifecycleState.Confirmed, MessageId)], retry, TestContext.Current.CancellationToken))
            .Category.ShouldBe(FrontComposerMcpFailureCategory.UnsupportedSchema);
        retry.SubscriptionCount.ShouldBe(0);
        store.TryReadSnapshot(MessageId, OwnerContext, currentOptions, out McpCommandDescriptor retained, out McpLifecycleSnapshot snapshot).ShouldBeTrue();
        retained.Parameters[0].EnumValues.ShouldBe(["original"]);
        retained.Parameters[0].BadgeMappings!["original"].ShouldBe("Success");
        snapshot.State.ShouldBe(CommandLifecycleState.Acknowledged);
    }

    [Theory]
    [InlineData("parameters")]
    [InlineData("derivable")]
    public void StoreRetryDetectsMutationOfCallerOwnedTopLevelCollections(string collection) {
        McpCommandDescriptor original = Manifest(null).Commands.Single();
        List<McpParameterDescriptor> parameters = [.. original.Parameters];
        List<string> derivable = [.. original.DerivablePropertyNames];
        McpCommandDescriptor descriptor = original with { Parameters = parameters, DerivablePropertyNames = derivable };
        FrontComposerMcpOptions currentOptions = new();
        using FrontComposerMcpLifecycleStore store = new(Options.Create(currentOptions));
        using RecordingLifecycleStateService initial = new();
        CommandResult result = new(MessageId, CommandResultStatus.Accepted, CorrelationId);
        _ = store.TrackAcknowledged(descriptor, OwnerContext, result, [], initial, TestContext.Current.CancellationToken);
        if (collection == "parameters") { parameters.Add(parameters[0] with { Name = "Additional" }); }
        else { derivable.Add("Additional"); }
        using RecordingLifecycleStateService retry = new();
        Should.Throw<FrontComposerMcpException>(() => store.TrackAcknowledged(descriptor, OwnerContext, result,
            [(CommandLifecycleState.Confirmed, MessageId)], retry, TestContext.Current.CancellationToken))
            .Category.ShouldBe(FrontComposerMcpFailureCategory.UnsupportedSchema);
        retry.SubscriptionCount.ShouldBe(0);
        retry.TransitionCount.ShouldBe(0);
        store.TryReadSnapshot(MessageId, OwnerContext, currentOptions, out McpCommandDescriptor retained, out McpLifecycleSnapshot snapshot).ShouldBeTrue();
        retained.Parameters.Count.ShouldBe(original.Parameters.Count);
        retained.Parameters[0].Name.ShouldBe(original.Parameters[0].Name);
        retained.DerivablePropertyNames.ShouldBe(original.DerivablePropertyNames);
        snapshot.State.ShouldBe(CommandLifecycleState.Acknowledged);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void StoreCrossAliasCollisionRefusesWithoutShadowing(bool reverse, bool foreignOwner) {
        FrontComposerMcpOptions currentOptions = new();
        using FrontComposerMcpLifecycleStore store = new(Options.Create(currentOptions));
        using RecordingLifecycleStateService lifecycle = new();
        McpCommandDescriptor descriptor = Manifest(null).Commands.Single();
        _ = store.TrackAcknowledged(descriptor, OwnerContext, new CommandResult(MessageId, CommandResultStatus.Accepted, CorrelationId), [], lifecycle, TestContext.Current.CancellationToken);
        store.TryReadSnapshot(MessageId, OwnerContext, currentOptions, out _, out McpLifecycleSnapshot before).ShouldBeTrue();
        using RecordingLifecycleStateService conflicting = new();
        FrontComposerMcpException failure = Should.Throw<FrontComposerMcpException>(() => store.TrackAcknowledged(
            descriptor, foreignOwner ? AgentContext("foreign", "foreign") : OwnerContext,
            new CommandResult(reverse ? CorrelationId : NeverIssuedHandle, CommandResultStatus.Accepted, reverse ? NeverIssuedHandle : MessageId),
            [], conflicting, TestContext.Current.CancellationToken));
        failure.Category.ShouldBe(FrontComposerMcpFailureCategory.UnsupportedSchema);
        conflicting.SubscriptionCount.ShouldBe(0);
        conflicting.TransitionCount.ShouldBe(0);
        store.TryReadSnapshot(MessageId, OwnerContext, currentOptions, out _, out McpLifecycleSnapshot after).ShouldBeTrue();
        after.ToJson().ToJsonString().ShouldBe(before.ToJson().ToJsonString());
        store.TryReadSnapshot(NeverIssuedHandle, OwnerContext, currentOptions, out _, out _).ShouldBeFalse();
        AssertStoreMissesLikeNeverIssuedHandle(store, AgentContext("foreign", "foreign"), currentOptions);
    }

    [Fact]
    public async Task StoreRacingCrossAliasesReserveOneEntryAtomically() {
        FrontComposerMcpOptions currentOptions = new() { MaxActiveLifecycleEntries = 1, MaxRetainedTerminalLifecycleEntries = 1 };
        using FrontComposerMcpLifecycleStore store = new(Options.Create(currentOptions));
        McpCommandDescriptor descriptor = Manifest(null).Commands.Single();
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var arrived = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int arrivalCount = 0;
        Task<bool>[] contenders = [.. Enumerable.Range(0, 16).Select(index => Task.Run(async () => {
            if (Interlocked.Increment(ref arrivalCount) == 16) { arrived.TrySetResult(); }
            await ready.Task.WaitAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);
            using RecordingLifecycleStateService lifecycle = new();
            try {
                _ = store.TrackAcknowledged(descriptor, index % 2 == 0 ? OwnerContext : AgentContext("other", "other"),
                    new CommandResult(index % 2 == 0 ? MessageId : CorrelationId, CommandResultStatus.Accepted, index % 2 == 0 ? CorrelationId : MessageId),
                    [], lifecycle, TestContext.Current.CancellationToken);
                return true;
            }
            catch (FrontComposerMcpException exception) {
                exception.Category.ShouldBe(FrontComposerMcpFailureCategory.UnsupportedSchema);
                lifecycle.SubscriptionCount.ShouldBe(0);
                return false;
            }
        }, TestContext.Current.CancellationToken))];
        await arrived.Task.WaitAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);
        ready.SetResult();
        bool[] accepted = await Task.WhenAll(contenders);
        accepted.Count(value => value).ShouldBe(8);
        FrontComposerMcpAgentContext winner = accepted[0] ? OwnerContext : AgentContext("other", "other");
        FrontComposerMcpAgentContext loser = accepted[0] ? AgentContext("other", "other") : OwnerContext;
        store.TryReadSnapshot(MessageId, winner, currentOptions, out _, out McpLifecycleSnapshot byMessage).ShouldBeTrue();
        store.TryReadSnapshot(CorrelationId, winner, currentOptions, out _, out McpLifecycleSnapshot byCorrelation).ShouldBeTrue();
        byMessage.ToJson().ToJsonString().ShouldBe(byCorrelation.ToJson().ToJsonString());
        byMessage.State.ShouldBe(CommandLifecycleState.Acknowledged);
        AssertStoreMissesLikeNeverIssuedHandle(store, loser, currentOptions);
        using RecordingLifecycleStateService nextLifecycle = new();
        _ = store.TrackAcknowledged(descriptor, OwnerContext, new CommandResult(NeverIssuedHandle, CommandResultStatus.Accepted, NeverIssuedHandle), [], nextLifecycle, TestContext.Current.CancellationToken);
        store.TryReadSnapshot(MessageId, winner, currentOptions, out _, out McpLifecycleSnapshot retired).ShouldBeTrue();
        retired.State.ShouldBe(CommandLifecycleState.Rejected);
        retired.ToJson()["outcome"]!["category"]!.GetValue<string>().ShouldBe("needs_review");
        store.TryReadSnapshot(NeverIssuedHandle, OwnerContext, currentOptions, out _, out McpLifecycleSnapshot active).ShouldBeTrue();
        active.State.ShouldBe(CommandLifecycleState.Acknowledged);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StoreRacingConflictingRetriesPreserveTheOriginalSnapshot(bool changeDescriptor) {
        FrontComposerMcpOptions currentOptions = new() { MaxActiveLifecycleEntries = 1 };
        using FrontComposerMcpLifecycleStore store = new(Options.Create(currentOptions));
        using RecordingLifecycleStateService initial = new();
        McpCommandDescriptor descriptor = Manifest(null).Commands.Single();
        CommandResult original = new(MessageId, CommandResultStatus.Accepted, CorrelationId);
        _ = store.TrackAcknowledged(descriptor, OwnerContext, original, [], initial, TestContext.Current.CancellationToken);
        store.TryReadSnapshot(CorrelationId, OwnerContext, currentOptions, out _, out McpLifecycleSnapshot before).ShouldBeTrue();
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var arrived = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int arrivalCount = 0;
        Task<bool>[] retries = [.. Enumerable.Range(0, 16).Select(index => Task.Run(async () => {
            if (Interlocked.Increment(ref arrivalCount) == 16) { arrived.TrySetResult(); }
            await ready.Task.WaitAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);
            bool conflict = index % 2 != 0;
            using RecordingLifecycleStateService lifecycle = new();
            try {
                _ = store.TrackAcknowledged(conflict && changeDescriptor ? descriptor with { Title = "changed" } : descriptor,
                    OwnerContext, conflict ? original with {
                        MessageId = changeDescriptor ? MessageId : NeverIssuedHandle,
                        RetryAfter = TimeSpan.FromSeconds(4),
                    } : original, conflict ? [(CommandLifecycleState.Confirmed, MessageId)] : [],
                    lifecycle, TestContext.Current.CancellationToken);
                return true;
            }
            catch (FrontComposerMcpException exception) {
                exception.Category.ShouldBe(FrontComposerMcpFailureCategory.UnsupportedSchema);
                lifecycle.SubscriptionCount.ShouldBe(0);
                lifecycle.TransitionCount.ShouldBe(0);
                return false;
            }
        }, TestContext.Current.CancellationToken))];
        await arrived.Task.WaitAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);
        ready.SetResult();
        (await Task.WhenAll(retries)).Count(accepted => accepted).ShouldBe(8);
        store.TryReadSnapshot(MessageId, OwnerContext, currentOptions, out _, out McpLifecycleSnapshot after).ShouldBeTrue();
        after.ToJson().ToJsonString().ShouldBe(before.ToJson().ToJsonString());
        store.TryReadSnapshot(NeverIssuedHandle, OwnerContext, currentOptions, out _, out _).ShouldBeFalse();
        using RecordingLifecycleStateService next = new();
        _ = store.TrackAcknowledged(descriptor, OwnerContext, new CommandResult(NeverIssuedHandle, CommandResultStatus.Accepted, NeverIssuedHandle), [], next, TestContext.Current.CancellationToken);
        store.TryReadSnapshot(MessageId, OwnerContext, currentOptions, out _, out McpLifecycleSnapshot retired).ShouldBeTrue();
        retired.State.ShouldBe(CommandLifecycleState.Rejected);
        store.TryReadSnapshot(NeverIssuedHandle, OwnerContext, currentOptions, out _, out McpLifecycleSnapshot active).ShouldBeTrue();
        active.State.ShouldBe(CommandLifecycleState.Acknowledged);
    }

    [Fact]
    public void LateCallbackAfterAliasesAreReissuedCannotCompleteAnotherOwnersCommand() {
        FrontComposerMcpOptions options = new() { MaxRetainedTerminalLifecycleEntries = 1 };
        using FrontComposerMcpLifecycleStore store = new(Options.Create(options));
        using RecordingLifecycleStateService lifecycle = new();
        McpCommandDescriptor descriptor = Manifest(null).Commands.Single();
        CommandResult original = new(MessageId, CommandResultStatus.Accepted, CorrelationId);
        McpDispatchLifecycleObserver oldObserver = new();
        _ = store.TrackAcknowledged(descriptor, OwnerContext, original, [], lifecycle, TestContext.Current.CancellationToken, oldObserver);
        oldObserver.Observe(CommandLifecycleState.Confirmed, MessageId);
        _ = store.TrackAcknowledged(descriptor, OwnerContext, new CommandResult(NeverIssuedHandle, CommandResultStatus.Accepted),
            [(CommandLifecycleState.Confirmed, NeverIssuedHandle)], lifecycle, TestContext.Current.CancellationToken);

        FrontComposerMcpAgentContext newOwner = AgentContext("other", "other");
        using RecordingLifecycleStateService newScope = new();
        _ = store.TrackAcknowledged(descriptor, newOwner, original, [], newScope, TestContext.Current.CancellationToken);
        oldObserver.Observe(CommandLifecycleState.Rejected, MessageId);
        store.TryReadSnapshot(MessageId, newOwner, options, out _, out McpLifecycleSnapshot reused).ShouldBeTrue();
        reused.State.ShouldBe(CommandLifecycleState.Acknowledged);
        store.TryReadSnapshot(CorrelationId, OwnerContext, options, out _, out _).ShouldBeFalse();
    }

    [Fact]
    public void ActiveCapacityAfterTerminalEvictionAndAliasReuseRetiresTheOldestActiveCommand() {
        FrontComposerMcpOptions options = new() { MaxActiveLifecycleEntries = 2, MaxRetainedTerminalLifecycleEntries = 1 };
        using FrontComposerMcpLifecycleStore store = new(Options.Create(options));
        McpCommandDescriptor descriptor = Manifest(null).Commands.Single();
        const string newest = "01JZ0R5K9N8W4Y7V3Q2P6C1A0D";

        void Track(string handle, bool complete = false) {
            using RecordingLifecycleStateService lifecycle = new();
            _ = store.TrackAcknowledged(descriptor, OwnerContext, new CommandResult(handle, CommandResultStatus.Accepted, handle),
                complete ? [(CommandLifecycleState.Confirmed, handle)] : [], lifecycle, TestContext.Current.CancellationToken);
        }

        Track(MessageId, complete: true);
        Track(CorrelationId, complete: true);
        Track(NeverIssuedHandle);
        Track(MessageId);
        Track(newest);

        store.TryReadSnapshot(NeverIssuedHandle, OwnerContext, options, out _, out McpLifecycleSnapshot retired).ShouldBeTrue();
        retired.ToJson()["outcome"]!["category"]!.GetValue<string>().ShouldBe("needs_review");
        store.TryReadSnapshot(MessageId, OwnerContext, options, out _, out McpLifecycleSnapshot reused).ShouldBeTrue();
        reused.State.ShouldBe(CommandLifecycleState.Acknowledged);
        store.TryReadSnapshot(newest, OwnerContext, options, out _, out McpLifecycleSnapshot last).ShouldBeTrue();
        last.State.ShouldBe(CommandLifecycleState.Acknowledged);
    }

    [Fact]
    public void StoreEvictionReleasesBothAliasesForReuseIncludingEqualAliases() {
        FrontComposerMcpOptions currentOptions = new() { MaxRetainedTerminalLifecycleEntries = 1 };
        using FrontComposerMcpLifecycleStore store = new(Options.Create(currentOptions));
        using RecordingLifecycleStateService lifecycle = new();
        McpCommandDescriptor descriptor = Manifest(null).Commands.Single();
        _ = store.TrackAcknowledged(descriptor, OwnerContext, new CommandResult(MessageId, CommandResultStatus.Accepted, CorrelationId), [(CommandLifecycleState.Confirmed, MessageId)], lifecycle, TestContext.Current.CancellationToken);
        _ = store.TrackAcknowledged(descriptor, OwnerContext, new CommandResult(NeverIssuedHandle, CommandResultStatus.Accepted, NeverIssuedHandle), [(CommandLifecycleState.Confirmed, NeverIssuedHandle)], lifecycle, TestContext.Current.CancellationToken);
        store.TryReadSnapshot(MessageId, OwnerContext, currentOptions, out _, out _).ShouldBeFalse();
        store.TryReadSnapshot(CorrelationId, OwnerContext, currentOptions, out _, out _).ShouldBeFalse();
        FrontComposerMcpAgentContext other = AgentContext("other", "other");
        _ = store.TrackAcknowledged(descriptor, other, new CommandResult(CorrelationId, CommandResultStatus.Accepted, MessageId), [], lifecycle, TestContext.Current.CancellationToken);
        store.TryReadSnapshot(MessageId, other, currentOptions, out _, out McpLifecycleSnapshot reused).ShouldBeTrue();
        reused.MessageId.ShouldBe(CorrelationId);
        store.TryReadSnapshot(CorrelationId, other, currentOptions, out _, out _).ShouldBeTrue();
        store.TryReadSnapshot(MessageId, OwnerContext, currentOptions, out _, out _).ShouldBeFalse();
        store.TryReadSnapshot(CorrelationId, OwnerContext, currentOptions, out _, out _).ShouldBeFalse();
    }

    [Theory]
    [InlineData("foreign")]
    [InlineData("unauthenticated")]
    [InlineData("auth-failed")]
    public async Task LifecycleReadBindsAdmissionToTheValidatedReader(string nextState) {
        int reads = 0;
        bool changing = false;
        IFrontComposerMcpAgentContextAccessor accessor = Substitute.For<IFrontComposerMcpAgentContextAccessor>();
        _ = accessor.GetContext().Returns(_ => {
            if (!changing || Interlocked.Increment(ref reads) == 1) { return OwnerContext; }
            return nextState switch {
                "foreign" => AgentContext("other", "other"),
                "unauthenticated" => new FrontComposerMcpAgentContext("tenant-a", "agent-a", new ClaimsPrincipal(new ClaimsIdentity())),
                _ => throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.AuthFailed),
            };
        });
        IFrontComposerMcpTenantToolGate gate = Substitute.For<IFrontComposerMcpTenantToolGate>();
        _ = gate.IsVisibleAsync(Arg.Any<McpCommandDescriptor>(), Arg.Any<FrontComposerMcpAgentContext>(), Arg.Any<CancellationToken>())
            .Returns(call => ReferenceEquals(call.Arg<FrontComposerMcpAgentContext>(), OwnerContext));
        FrontComposerMcpCommandInvoker invoker = Build(out _, out ServiceProvider provider, tenantGate: gate, accessor: accessor);
        using (provider) {
            (await invoker.InvokeAsync("Billing.PayInvoiceCommand.Execute", Args("{\"Amount\":42}"), TestContext.Current.CancellationToken)).IsError.ShouldBeFalse();
            changing = true;
            FrontComposerMcpResult result = await provider.GetRequiredService<FrontComposerMcpLifecycleTracker>()
                .ReadAsync(Args($$"""{"correlationId":"{{CorrelationId}}"}"""), TestContext.Current.CancellationToken);
            result.IsError.ShouldBeFalse();
            reads.ShouldBe(1);
        }
    }

    [Fact]
    public async Task LifecycleReadSchemaRefusalRemainsHiddenUnknown() {
        IFrontComposerMcpAgentContextAccessor accessor = Substitute.For<IFrontComposerMcpAgentContextAccessor>();
        _ = accessor.GetContext().Returns(OwnerContext);
        FrontComposerMcpCommandInvoker invoker = Build(out _, out ServiceProvider provider, accessor: accessor);
        using (provider) {
            (await invoker.InvokeAsync("Billing.PayInvoiceCommand.Execute", Args("{\"Amount\":42}"), TestContext.Current.CancellationToken)).IsError.ShouldBeFalse();
            _ = accessor.ClientFingerprintHint.Returns(new Hexalith.FrontComposer.Contracts.Schema.SchemaFingerprint("unsupported", "hash"));
            FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();
            FrontComposerMcpResult known = await tracker.ReadAsync(Args($$"""{"correlationId":"{{CorrelationId}}"}"""), TestContext.Current.CancellationToken);
            FrontComposerMcpResult unknown = await tracker.ReadAsync(Args($$"""{"correlationId":"{{NeverIssuedHandle}}"}"""), TestContext.Current.CancellationToken);
            known.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
            Serialize(known).ShouldBe(Serialize(unknown));
        }
    }

    private static string Serialize(FrontComposerMcpResult result)
        => new JsonObject {
            ["isError"] = result.IsError,
            ["category"] = result.Category.ToString(),
            ["text"] = result.Text,
            ["structuredContent"] = result.StructuredContent?.DeepClone(),
        }.ToJsonString();

    [Theory]
    [InlineData(CommandLifecycleState.IdempotentConfirmed, "idempotent_confirmed")]
    [InlineData(CommandLifecycleState.NeedsReview, "needs_review")]
    [InlineData(CommandLifecycleState.Warning, "warning")]
    [InlineData(CommandLifecycleState.DegradedExhausted, "degraded_exhausted")]
    public async Task AppendedTerminalSnapshotRemainsTruthfulClosedAndStable(CommandLifecycleState terminal, string category)
    {
        ArgumentNullException.ThrowIfNull(category);
        FakeTimeProvider time = new();
        FrontComposerMcpCommandInvoker invoker = Build(out LifecycleAwareCommandService service, out ServiceProvider provider,
            configureOptions: options => options.MaxLifecycleInProgressMs = 1000, timeProvider: time);
        using (provider)
        {
            service.CompleteSynchronously = false;
            _ = await invoker.InvokeAsync("Billing.PayInvoiceCommand.Execute", Args("{\"Amount\":42}"), TestContext.Current.CancellationToken);
            RecordObserved(provider, terminal, MessageId);
            FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();
            var first = await tracker.ReadAsync(Args($$"""{"correlationId":"{{CorrelationId}}"}"""), TestContext.Current.CancellationToken);
            JsonObject snapshot = first.StructuredContent!;
            snapshot["state"]!.GetValue<string>().ShouldBe(terminal.ToString());
            snapshot["terminal"]!.GetValue<bool>().ShouldBeTrue();
            snapshot["outcome"]!["category"]!.GetValue<string>().ShouldBe(category);
            if (terminal == CommandLifecycleState.IdempotentConfirmed)
            {
                snapshot["outcome"]!["success"]!["message"]!.GetValue<string>().ShouldContain("already updated");
            }
            else
            {
                string payload = snapshot["outcome"]!.ToJsonString();
                payload.ShouldContain("unknown");
                payload.ShouldNotContain("were applied");
                payload.ShouldNotContain("domain rules");
                snapshot["outcome"]!["retryAppropriate"]!.GetValue<bool>().ShouldBeFalse();
                snapshot["outcome"]!["rejection"]!["retryAppropriate"]!.GetValue<bool>().ShouldBeFalse();
                snapshot["outcome"]!["rejection"]!["suggestedAction"]!.GetValue<string>().ShouldBe("review");
                snapshot["outcome"]!["rejection"]!["errorCode"]!.GetValue<string>().ShouldBe("LIFECYCLE_" + category.ToUpperInvariant());
                if (terminal == CommandLifecycleState.NeedsReview)
                {
                    snapshot["outcome"]!["rejection"]!["docsCode"]!.GetValue<string>()
                        .ShouldBe("HFC-MCP-LIFECYCLE-NEEDS-REVIEW");
                }
                if (terminal == CommandLifecycleState.Warning)
                {
                    snapshot["outcome"]!["rejection"]!["message"]!.GetValue<string>()
                        .ShouldBe("Command completed with a warning. Review the details. Data impact is unknown.");
                    snapshot["outcome"]!["rejection"]!["dataImpact"]!.GetValue<string>()
                        .ShouldBe("Data impact is unknown.");
                }
            }
            RecordObserved(provider, CommandLifecycleState.Confirmed, MessageId);
            RecordObserved(provider, CommandLifecycleState.Rejected, MessageId);
            RecordObserved(provider, terminal, MessageId);
            time.Advance(TimeSpan.FromSeconds(2));
            var later = await tracker.ReadAsync(Args($$"""{"correlationId":"{{CorrelationId}}"}"""), TestContext.Current.CancellationToken);
            later.StructuredContent!.ToJsonString().ShouldBe(snapshot.ToJsonString());
        }
    }

    [Fact]
    public async Task ReadAsyncHiddenAndUnknownOutcomesShareExactShapeAndByteLengthParity()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        MutablePolicyGate policyGate = new() { Allow = true };
        MutableTenantToolGate tenantGate = new() { Visible = true };
        Func<FrontComposerMcpAgentContext> currentContext = () => OwnerContext;
        Hexalith.FrontComposer.Contracts.Schema.SchemaFingerprint? clientFingerprint = null;
        IFrontComposerMcpAgentContextAccessor accessor = Substitute.For<IFrontComposerMcpAgentContextAccessor>();
        _ = accessor.GetContext().Returns(_ => currentContext());
        _ = accessor.ClientFingerprintHint.Returns(_ => clientFingerprint);

        FrontComposerMcpCommandInvoker invoker = Build(
            out LifecycleAwareCommandService service,
            out ServiceProvider provider,
            policyGate: policyGate,
            tenantGate: tenantGate,
            ulidFactory: new CounterUlidFactory(),
            configureOptions: options =>
            {
                options.MaxRetainedTerminalLifecycleEntries = 1;
                options.MaxActiveLifecycleEntries = 4;
            },
            accessor: accessor);
        using (provider)
        {
            service.CompleteSynchronously = true;
            FrontComposerMcpResult evictedAck = await invoker.InvokeAsync(
                "Billing.PayInvoiceCommand.Execute",
                Args("""{"Amount":942971}"""),
                cancellationToken);
            evictedAck.IsError.ShouldBeFalse();
            string evictedCorrelationId = evictedAck.StructuredContent!["correlationId"]!.GetValue<string>();
            string evictedMessageId = evictedAck.StructuredContent!["messageId"]!.GetValue<string>();

            // A second terminal command evicts the first terminal entry (MaxRetainedTerminalLifecycleEntries = 1).
            FrontComposerMcpResult retainedAck = await invoker.InvokeAsync(
                "Billing.PayInvoiceCommand.Execute",
                Args("""{"Amount":942971}"""),
                cancellationToken);
            retainedAck.IsError.ShouldBeFalse();
            string activeCorrelationId = retainedAck.StructuredContent!["correlationId"]!.GetValue<string>();
            string activeMessageId = retainedAck.StructuredContent!["messageId"]!.GetValue<string>();

            FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();
            FrontComposerMcpResult baseline = await tracker.ReadAsync(
                Args($$"""{"correlationId":"{{NeverIssuedHandle}}"}"""),
                cancellationToken);
            string baselineJson = baseline.StructuredContent!.ToJsonString();
            int baselineStructuredBytes = Encoding.UTF8.GetByteCount(baselineJson);
            string baselineEnvelope = Serialize(baseline);
            byte[] baselineProtocolBytes = JsonSerializer.SerializeToUtf8Bytes(
                FrontComposerMcpProtocolMapper.ToCallToolResult(baseline));
            string[] expectedHiddenKeys = ["category", "docsCode", "suggestion", "visibleTools"];

            baseline.IsError.ShouldBeTrue();
            baseline.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
            baseline.Text.ShouldBe("Request failed.");
            SortedKeys(baseline.StructuredContent!).ShouldBe(expectedHiddenKeys);
            baselineStructuredBytes.ShouldBeGreaterThan(0);
            baselineStructuredBytes.ShouldBeLessThanOrEqualTo(128);

            List<(string Scenario, FrontComposerMcpResult Result)> outcomes =
            [
                ("unknown-message-id", await tracker.ReadAsync(Args($$"""{"messageId":"{{NeverIssuedHandle}}"}"""), cancellationToken)),
                ("evicted-correlation-id", await tracker.ReadAsync(Args($$"""{"correlationId":"{{evictedCorrelationId}}"}"""), cancellationToken)),
                ("evicted-message-id", await tracker.ReadAsync(Args($$"""{"messageId":"{{evictedMessageId}}"}"""), cancellationToken)),
                ("malformed-empty", await tracker.ReadAsync(Args("""{"correlationId":""}"""), cancellationToken)),
                ("malformed-lowercase", await tracker.ReadAsync(Args($$"""{"correlationId":"{{activeCorrelationId.ToLowerInvariant()}}"}"""), cancellationToken)),
                ("malformed-unicode-confusable", await tracker.ReadAsync(Args($$"""{"correlationId":"０{{activeCorrelationId}}"}"""), cancellationToken)),
                ("malformed-path-traversal", await tracker.ReadAsync(Args($$"""{"correlationId":"../{{activeCorrelationId}}"}"""), cancellationToken)),
                ("malformed-oversized", await tracker.ReadAsync(Args($$"""{"correlationId":"{{new string('A', 1024)}}"}"""), cancellationToken)),
                ("malformed-both-keys", await tracker.ReadAsync(Args($$"""{"correlationId":"{{activeCorrelationId}}","messageId":"{{activeMessageId}}"}"""), cancellationToken)),
                ("malformed-missing-key", await tracker.ReadAsync(Args("""{}"""), cancellationToken)),
                ("malformed-non-string", await tracker.ReadAsync(Args("""{"correlationId":123}"""), cancellationToken)),
            ];

            // Cross-tenant and cross-user reads against an existing retained handle.
            foreach ((string label, FrontComposerMcpAgentContext foreign) in new (string, FrontComposerMcpAgentContext)[]
            {
                ("cross-tenant-same-user", AgentContext("tenant-b", "agent-a")),
                ("cross-tenant-other-user", AgentContext("tenant-b", "agent-b")),
                ("cross-tenant-case-variant", AgentContext("TENANT-A", "agent-a")),
                ("cross-user-same-tenant", AgentContext("tenant-a", "agent-b")),
                ("unauthenticated-reader", new FrontComposerMcpAgentContext("tenant-a", "agent-a", new ClaimsPrincipal(new ClaimsIdentity()))),
                ("blank-tenant-reader", AgentContext(" ", "agent-a")),
            })
            {
                currentContext = () => foreign;
                outcomes.Add((label + "-correlation", await tracker.ReadAsync(Args($$"""{"correlationId":"{{activeCorrelationId}}"}"""), cancellationToken)));
                outcomes.Add((label + "-message", await tracker.ReadAsync(Args($$"""{"messageId":"{{activeMessageId}}"}"""), cancellationToken)));
            }

            currentContext = () => throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.AuthFailed);
            outcomes.Add(("auth-failed-reader", await tracker.ReadAsync(Args($$"""{"correlationId":"{{activeCorrelationId}}"}"""), cancellationToken)));
            currentContext = () => OwnerContext;

            // Policy loss on existing owned handle.
            policyGate.Allow = false;
            outcomes.Add(("policy-hidden", await tracker.ReadAsync(Args($$"""{"correlationId":"{{activeCorrelationId}}"}"""), cancellationToken)));
            policyGate.Allow = true;

            // Tenant gate returning false and throwing secret error text on existing owned handle.
            tenantGate.Visible = false;
            outcomes.Add(("tenant-hidden", await tracker.ReadAsync(Args($$"""{"correlationId":"{{activeCorrelationId}}"}"""), cancellationToken)));
            tenantGate.Visible = true;
            tenantGate.ThrowSecretError = true;
            outcomes.Add(("tenant-gate-throwing", await tracker.ReadAsync(Args($$"""{"correlationId":"{{activeCorrelationId}}"}"""), cancellationToken)));
            tenantGate.ThrowSecretError = false;

            // Schema refusal on existing owned handle.
            clientFingerprint = new Hexalith.FrontComposer.Contracts.Schema.SchemaFingerprint("unsupported-algo", "deadbeef");
            outcomes.Add(("schema-refused", await tracker.ReadAsync(Args($$"""{"correlationId":"{{activeCorrelationId}}"}"""), cancellationToken)));
            clientFingerprint = null;

            string[] forbiddenSecrets =
            [
                evictedCorrelationId,
                evictedMessageId,
                activeCorrelationId,
                activeMessageId,
                NeverIssuedHandle,
                "tenant-a",
                "tenant-b",
                "agent-a",
                "agent-b",
                "LifecyclePolicy",
                "942971",
                "tenant-gate-secret-error",
                "unsupported-algo",
            ];

            foreach ((string scenario, FrontComposerMcpResult result) in outcomes)
            {
                result.IsError.ShouldBeTrue(scenario);
                result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool, scenario);
                result.Text.ShouldBe("Request failed.", scenario);
                JsonObject content = result.StructuredContent.ShouldNotBeNull(scenario);
                SortedKeys(content).ShouldBe(expectedHiddenKeys, customMessage: scenario);
                string json = content.ToJsonString();
                json.ShouldBe(baselineJson, scenario);
                Encoding.UTF8.GetByteCount(json).ShouldBe(baselineStructuredBytes, scenario);
                Serialize(result).ShouldBe(baselineEnvelope, scenario);
                byte[] protocolBytes = JsonSerializer.SerializeToUtf8Bytes(
                    FrontComposerMcpProtocolMapper.ToCallToolResult(result));
                protocolBytes.Length.ShouldBe(baselineProtocolBytes.Length, scenario);
                protocolBytes.ShouldBe(baselineProtocolBytes, scenario);

                string wireText = Encoding.UTF8.GetString(protocolBytes);
                foreach (string secret in forbiddenSecrets)
                {
                    wireText.ShouldNotContain(secret, Case.Insensitive, $"{scenario} leaked {secret}");
                }
            }

            // Non-vacuity: the owner still reads the retained handle after restoring visibility.
            FrontComposerMcpResult ownerResult = await tracker.ReadAsync(
                Args($$"""{"correlationId":"{{activeCorrelationId}}"}"""),
                cancellationToken);
            ownerResult.IsError.ShouldBeFalse();
            ownerResult.StructuredContent!["correlationId"]!.GetValue<string>().ShouldBe(activeCorrelationId);
        }
    }

    [Fact]
    public async Task ReadAsyncSizeClassBoundsHoldAcrossHiddenInProgressAndTerminalOutcomes()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        const int historyCap = 4;
        const int minRetryAfterMs = 100;
        const int maxRetryAfterMs = 500;
        const int maxLongPollMs = 1_000;
        const int maxInProgressMs = 50;
        string oversizedTitle = "Invoice\u0001\t   " + new string('X', 2_048);

        void ConfigureLifecycleOptions(FrontComposerMcpOptions options)
        {
            options.MaxLifecycleTransitionHistory = historyCap;
            options.MinLifecycleRetryAfterMs = minRetryAfterMs;
            options.MaxLifecycleRetryAfterMs = maxRetryAfterMs;
            options.DefaultLifecycleRetryAfterMs = 250;
            options.MaxLifecycleLongPollMs = maxLongPollMs;
            options.MaxLifecycleInProgressMs = maxInProgressMs;
            options.MaxActiveLifecycleEntries = 2;
            options.MaxRetainedTerminalLifecycleEntries = 4;
        }

        string[] expectedHiddenKeys = ["category", "docsCode", "suggestion", "visibleTools"];
        string[] expectedInProgressKeys =
        [
            "correlationId",
            "historyTruncated",
            "messageId",
            "retry",
            "state",
            "terminal",
            "transitions",
        ];
        string[] expectedTerminalKeys =
        [
            "correlationId",
            "historyTruncated",
            "messageId",
            "outcome",
            "retry",
            "state",
            "terminal",
            "transitions",
        ];

        // 1. Hidden/unknown baseline + in-progress (minimal and history-saturated under heavy churn).
        int hiddenStructuredBytes;
        int hiddenProtocolBytes;
        int inProgressMinimalBytes;
        int inProgressSaturatedFirstBytes;
        int inProgressSaturatedAfterMoreChurnBytes;
        {
            FakeTimeProvider time = new(DateTimeOffset.Parse("2026-05-03T00:00:00Z", CultureInfo.InvariantCulture));
            FrontComposerMcpCommandInvoker invoker = Build(
                out LifecycleAwareCommandService service,
                out ServiceProvider provider,
                configureOptions: ConfigureLifecycleOptions,
                timeProvider: time);
            using (provider)
            {
                service.CompleteSynchronously = false;
                service.RetryAfter = TimeSpan.FromHours(1); // Must clamp to maxRetryAfterMs (500).
                (await invoker.InvokeAsync("Billing.PayInvoiceCommand.Execute", Args("""{"Amount":942971}"""), cancellationToken))
                    .IsError.ShouldBeFalse();
                FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();

                FrontComposerMcpResult hidden = await tracker.ReadAsync(
                    Args($$"""{"correlationId":"{{NeverIssuedHandle}}"}"""),
                    cancellationToken);
                hidden.IsError.ShouldBeTrue();
                hidden.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
                SortedKeys(hidden.StructuredContent!).ShouldBe(expectedHiddenKeys);
                hiddenStructuredBytes = Utf8ByteCount(hidden.StructuredContent!);
                hiddenProtocolBytes = ProtocolUtf8ByteCount(hidden);
                hiddenStructuredBytes.ShouldBeLessThanOrEqualTo(128);
                hiddenProtocolBytes.ShouldBeLessThanOrEqualTo(256);

                FrontComposerMcpResult inProgressMinimal = await tracker.ReadAsync(
                    Args($$"""{"correlationId":"{{CorrelationId}}"}"""),
                    cancellationToken);
                AssertSnapshotEnvelope(
                    inProgressMinimal,
                    expectedInProgressKeys,
                    expectedTerminal: false,
                    expectedRetryAfterMs: maxRetryAfterMs,
                    expectedMaxLongPollMs: maxLongPollMs,
                    historyCap: historyCap);
                inProgressMinimal.StructuredContent!["transitions"]!.AsArray().Count.ShouldBe(2);
                inProgressMinimal.StructuredContent!["historyTruncated"]!.GetValue<bool>().ShouldBeFalse();
                inProgressMinimalBytes = Utf8ByteCount(inProgressMinimal.StructuredContent!);

                // Churn 40 non-terminal transitions to saturate history and verify byte size stays bounded.
                for (int i = 0; i < 40; i++)
                {
                    RecordObserved(
                        provider,
                        i % 2 == 0 ? CommandLifecycleState.Degraded : CommandLifecycleState.Syncing,
                        MessageId);
                }

                FrontComposerMcpResult saturatedFirst = await tracker.ReadAsync(
                    Args($$"""{"correlationId":"{{CorrelationId}}"}"""),
                    cancellationToken);
                AssertSnapshotEnvelope(
                    saturatedFirst,
                    expectedInProgressKeys,
                    expectedTerminal: false,
                    expectedRetryAfterMs: maxRetryAfterMs,
                    expectedMaxLongPollMs: maxLongPollMs,
                    historyCap: historyCap);
                saturatedFirst.StructuredContent!["transitions"]!.AsArray().Count.ShouldBe(historyCap);
                saturatedFirst.StructuredContent!["historyTruncated"]!.GetValue<bool>().ShouldBeTrue();
                inProgressSaturatedFirstBytes = Utf8ByteCount(saturatedFirst.StructuredContent!);

                // Churn 40 more transitions: serialized byte size must remain bounded at the history cap.
                for (int i = 0; i < 40; i++)
                {
                    RecordObserved(
                        provider,
                        i % 2 == 0 ? CommandLifecycleState.Syncing : CommandLifecycleState.Degraded,
                        MessageId);
                }

                FrontComposerMcpResult saturatedLater = await tracker.ReadAsync(
                    Args($$"""{"correlationId":"{{CorrelationId}}"}"""),
                    cancellationToken);
                AssertSnapshotEnvelope(
                    saturatedLater,
                    expectedInProgressKeys,
                    expectedTerminal: false,
                    expectedRetryAfterMs: maxRetryAfterMs,
                    expectedMaxLongPollMs: maxLongPollMs,
                    historyCap: historyCap);
                saturatedLater.StructuredContent!["transitions"]!.AsArray().Count.ShouldBe(historyCap);
                saturatedLater.StructuredContent!["historyTruncated"]!.GetValue<bool>().ShouldBeTrue();
                inProgressSaturatedAfterMoreChurnBytes = Utf8ByteCount(saturatedLater.StructuredContent!);

                inProgressSaturatedFirstBytes.ShouldBeLessThanOrEqualTo(1_024);
                inProgressSaturatedAfterMoreChurnBytes.ShouldBeLessThanOrEqualTo(1_024);
                Math.Abs(inProgressSaturatedAfterMoreChurnBytes - inProgressSaturatedFirstBytes).ShouldBeLessThanOrEqualTo(32);
                ProtocolUtf8ByteCount(saturatedLater).ShouldBeLessThanOrEqualTo(1_280);
            }
        }

        // 2. Every terminal lifecycle outcome class (including oversized descriptor title and synthetic terminals).
        async Task<(string Name, FrontComposerMcpResult Result)> CaptureTerminalAsync(
            string name,
            Action<ServiceProvider, FakeTimeProvider> driveTerminal,
            string? commandTitle = null)
        {
            FakeTimeProvider time = new(DateTimeOffset.Parse("2026-05-03T00:00:00Z", CultureInfo.InvariantCulture));
            FrontComposerMcpCommandInvoker invoker = Build(
                out LifecycleAwareCommandService service,
                out ServiceProvider provider,
                configureOptions: ConfigureLifecycleOptions,
                timeProvider: time,
                commandTitle: commandTitle);
            using (provider)
            {
                service.CompleteSynchronously = false;
                service.RetryAfter = TimeSpan.FromHours(1);
                (await invoker.InvokeAsync("Billing.PayInvoiceCommand.Execute", Args("""{"Amount":942971}"""), cancellationToken)
                    .ConfigureAwait(false))
                    .IsError.ShouldBeFalse();
                driveTerminal(provider, time);
                FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();
                FrontComposerMcpResult result = await tracker.ReadAsync(
                    Args($$"""{"correlationId":"{{CorrelationId}}"}"""),
                    cancellationToken).ConfigureAwait(false);
                return (name, result);
            }
        }

        List<(string Name, FrontComposerMcpResult Result)> terminals =
        [
            await CaptureTerminalAsync("confirmed", (p, _) => RecordObserved(p, CommandLifecycleState.Confirmed, MessageId)),
            await CaptureTerminalAsync("idempotent-confirmed-default", (p, _) => RecordObserved(p, CommandLifecycleState.Confirmed, MessageId, idempotencyResolved: true)),
            await CaptureTerminalAsync(
                "idempotent-confirmed-oversized-title",
                (p, _) => RecordObserved(p, CommandLifecycleState.IdempotentConfirmed, MessageId, idempotencyResolved: true),
                commandTitle: oversizedTitle),
            await CaptureTerminalAsync("rejected", (p, _) => RecordObserved(p, CommandLifecycleState.Rejected, MessageId)),
            await CaptureTerminalAsync("timed-out", (_, t) => t.Advance(TimeSpan.FromMilliseconds(maxInProgressMs + 10))),
            await CaptureTerminalAsync("observed-needs-review", (p, _) => RecordObserved(p, CommandLifecycleState.NeedsReview, MessageId)),
            await CaptureTerminalAsync("warning", (p, _) => RecordObserved(p, CommandLifecycleState.Warning, MessageId)),
            await CaptureTerminalAsync("degraded-exhausted", (p, _) => RecordObserved(p, CommandLifecycleState.DegradedExhausted, MessageId)),
        ];

        // Synthetic needs_review from active-capacity eviction.
        {
            FakeTimeProvider time = new(DateTimeOffset.Parse("2026-05-03T00:00:00Z", CultureInfo.InvariantCulture));
            FrontComposerMcpCommandInvoker invoker = Build(
                out LifecycleAwareCommandService service,
                out ServiceProvider provider,
                ulidFactory: new CounterUlidFactory(),
                configureOptions: options =>
                {
                    ConfigureLifecycleOptions(options);
                    options.MaxActiveLifecycleEntries = 1;
                },
                timeProvider: time);
            using (provider)
            {
                service.CompleteSynchronously = false;
                service.RetryAfter = TimeSpan.FromHours(1);
                FrontComposerMcpResult firstAck = await invoker.InvokeAsync(
                    "Billing.PayInvoiceCommand.Execute", Args("""{"Amount":942971}"""), cancellationToken);
                firstAck.IsError.ShouldBeFalse();
                string evictedActiveCorrelationId = firstAck.StructuredContent!["correlationId"]!.GetValue<string>();
                (await invoker.InvokeAsync("Billing.PayInvoiceCommand.Execute", Args("""{"Amount":942971}"""), cancellationToken))
                    .IsError.ShouldBeFalse();

                FrontComposerMcpLifecycleTracker tracker = provider.GetRequiredService<FrontComposerMcpLifecycleTracker>();
                FrontComposerMcpResult evictedNeedsReview = await tracker.ReadAsync(
                    Args($$"""{"correlationId":"{{evictedActiveCorrelationId}}"}"""),
                    cancellationToken);
                terminals.Add(("evicted-needs-review", evictedNeedsReview));
            }
        }

        List<int> terminalStructuredSizes = [];
        string oversizedTitleTail = new('X', 120);
        foreach ((string name, FrontComposerMcpResult result) in terminals)
        {
            AssertSnapshotEnvelope(
                result,
                expectedTerminalKeys,
                expectedTerminal: true,
                expectedRetryAfterMs: maxRetryAfterMs,
                expectedMaxLongPollMs: maxLongPollMs,
                historyCap: historyCap);

            int structuredBytes = Utf8ByteCount(result.StructuredContent!);
            int protocolBytes = ProtocolUtf8ByteCount(result);
            terminalStructuredSizes.Add(structuredBytes);

            // Size-class parity discipline:
            // - Hidden/unknown is strictly smaller and fixed-size.
            // - Terminal outcomes sit in a single compact size class bounded closely above the
            //   equivalent in-progress snapshot (no raw payloads, long errors, or unbounded titles).
            structuredBytes.ShouldBeGreaterThan(hiddenStructuredBytes, name);
            structuredBytes.ShouldBeLessThanOrEqualTo(1_280, name);
            (structuredBytes - inProgressMinimalBytes).ShouldBeLessThanOrEqualTo(640, name);
            protocolBytes.ShouldBeGreaterThan(hiddenProtocolBytes, name);
            protocolBytes.ShouldBeLessThanOrEqualTo(1_536, name);

            string wire = Encoding.UTF8.GetString(
                JsonSerializer.SerializeToUtf8Bytes(FrontComposerMcpProtocolMapper.ToCallToolResult(result)));
            wire.ShouldNotContain("942971", customMessage: name);
            wire.ShouldNotContain("tenant-a", Case.Insensitive, name);
            wire.ShouldNotContain("agent-a", Case.Insensitive, name);
            wire.ShouldNotContain(oversizedTitleTail, customMessage: name);
            wire.ShouldNotContain("\u0001", customMessage: name);
        }

        // All terminal variants (confirmed, idempotent even with 2 KiB title, rejected, timed_out,
        // needs_review, warning, degraded_exhausted) remain in one tight size band.
        (terminalStructuredSizes.Max() - terminalStructuredSizes.Min()).ShouldBeLessThanOrEqualTo(384);
    }

    [Fact]
    public async Task InvokeAsyncRejectedEnvelopeDoesNotInflateWithOversizedRawDomainError()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        FrontComposerMcpCommandInvoker invoker = Build(out LifecycleAwareCommandService service, out ServiceProvider provider);
        using (provider)
        {
            service.RejectNext = true;
            service.RejectionReason = "short";
            FrontComposerMcpResult shortFailure = await invoker.InvokeAsync(
                "Billing.PayInvoiceCommand.Execute",
                Args("""{"Amount":42}"""),
                cancellationToken);

            service.RejectionReason = "secret-tenant-a-reason-" + new string('R', 4_096);
            service.RejectionErrorCode = "RAW_INTERNAL_ERROR_" + new string('E', 512);
            FrontComposerMcpResult hugeFailure = await invoker.InvokeAsync(
                "Billing.PayInvoiceCommand.Execute",
                Args("""{"Amount":42}"""),
                cancellationToken);

            shortFailure.IsError.ShouldBeTrue();
            shortFailure.Category.ShouldBe(FrontComposerMcpFailureCategory.CommandRejected);
            hugeFailure.IsError.ShouldBeTrue();
            hugeFailure.Category.ShouldBe(FrontComposerMcpFailureCategory.CommandRejected);

            string shortJson = shortFailure.StructuredContent!.ToJsonString();
            string hugeJson = hugeFailure.StructuredContent!.ToJsonString();
            hugeJson.ShouldBe(shortJson);
            Utf8ByteCount(hugeFailure.StructuredContent!).ShouldBe(Utf8ByteCount(shortFailure.StructuredContent!));
            Utf8ByteCount(hugeFailure.StructuredContent!).ShouldBeLessThanOrEqualTo(512);
            ProtocolUtf8ByteCount(hugeFailure).ShouldBe(ProtocolUtf8ByteCount(shortFailure));
            hugeJson.ShouldNotContain("secret-tenant-a-reason");
            hugeJson.ShouldNotContain("RAW_INTERNAL_ERROR_");
        }
    }

    private static void AssertSnapshotEnvelope(
        FrontComposerMcpResult result,
        string[] expectedTopLevelKeys,
        bool expectedTerminal,
        int expectedRetryAfterMs,
        int expectedMaxLongPollMs,
        int historyCap)
    {
        result.IsError.ShouldBeFalse();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.None);
        result.Text.ShouldBe("Lifecycle snapshot.");
        JsonObject content = result.StructuredContent.ShouldNotBeNull();
        SortedKeys(content).ShouldBe(expectedTopLevelKeys);
        content["terminal"]!.GetValue<bool>().ShouldBe(expectedTerminal);
        content["retry"]!["retryAfterMs"]!.GetValue<int>().ShouldBe(expectedRetryAfterMs);
        content["retry"]!["maxLongPollMs"]!.GetValue<int>().ShouldBe(expectedMaxLongPollMs);
        content["transitions"]!.AsArray().Count.ShouldBeLessThanOrEqualTo(historyCap);
    }

    private static string[] SortedKeys(JsonObject obj)
        => [.. obj.Select(pair => pair.Key).OrderBy(key => key, StringComparer.Ordinal)];

    private static int Utf8ByteCount(JsonObject obj)
        => Encoding.UTF8.GetByteCount(obj.ToJsonString());

    private static int ProtocolUtf8ByteCount(FrontComposerMcpResult result)
        => JsonSerializer.SerializeToUtf8Bytes(FrontComposerMcpProtocolMapper.ToCallToolResult(result)).Length;


    private static FrontComposerMcpCommandInvoker Build(
        out LifecycleAwareCommandService commandService,
        out ServiceProvider provider,
        IFrontComposerMcpCommandPolicyGate? policyGate = null,
        IFrontComposerMcpTenantToolGate? tenantGate = null,
        IUlidFactory? ulidFactory = null,
        Action<FrontComposerMcpOptions>? configureOptions = null,
        TimeProvider? timeProvider = null,
        IFrontComposerMcpAgentContextAccessor? accessor = null,
        ILogger<FrontComposerMcpCommandInvoker>? invocationLogger = null,
        ILogger<FrontComposerMcpLifecycleTracker>? lifecycleLogger = null,
        string? commandTitle = null) {
        commandService = new LifecycleAwareCommandService();
        ServiceCollection services = new();
        _ = services.AddSingleton<ICommandService>(commandService);
        _ = services.AddSingleton<IQueryService, FastQueryService>();
        _ = services.AddScoped<ILifecycleStateService, RecordingLifecycleStateService>();
        _ = services.AddSingleton(ulidFactory ?? new FixedUlidFactory());
        if (timeProvider is not null) {
            _ = services.AddSingleton(timeProvider);
        }

        _ = services.Configure<FrontComposerMcpOptions>(o => {
            o.Manifests.Add(Manifest(policyGate is null ? null : "LifecyclePolicy", commandTitle));
            configureOptions?.Invoke(o);
        });
        _ = services.AddSingleton<FrontComposerMcpDescriptorRegistry>();
        _ = services.AddScoped<FrontComposerMcpToolAdmissionService>();
        _ = services.AddSingleton<FrontComposerMcpLifecycleStore>();
        _ = services.AddScoped<FrontComposerMcpLifecycleTracker>();
        _ = services.AddScoped<FrontComposerMcpProjectionReader>();
        _ = services.AddSingleton(tenantGate ?? new AllowAllMcpTenantToolGate());
        _ = services.AddSingleton<IFrontComposerMcpResourceVisibilityGate, AllowAllResourceVisibilityGate>();
        if (policyGate is not null) {
            _ = services.AddSingleton(policyGate);
        }

        _ = services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        if (invocationLogger is not null) {
            _ = services.AddSingleton(invocationLogger);
        }

        if (lifecycleLogger is not null) {
            _ = services.AddSingleton(lifecycleLogger);
        }

        _ = services.AddScoped<IFrontComposerMcpAgentContextAccessor>(_ => accessor ?? new StaticAccessor());
        provider = services.BuildServiceProvider();
        return ActivatorUtilities.CreateInstance<FrontComposerMcpCommandInvoker>(provider);
    }

    private static McpManifest Manifest(string? policyName, string? commandTitle = null)
        => new("frontcomposer.mcp.v1", [
            new McpCommandDescriptor(
                "Billing.PayInvoiceCommand.Execute",
                typeof(PayInvoiceCommand).FullName!,
                "Billing",
                commandTitle ?? "Pay invoice",
                null,
                policyName,
                [new McpParameterDescriptor("Amount", "Int32", "number", true, false, "Amount", null, [], false)],
                ["TenantId", "UserId", "MessageId", "CorrelationId"]),
        ], [
            new McpResourceDescriptor(
                "frontcomposer://projection/counter",
                "counter-status",
                typeof(CounterProjection).FullName!,
                "Billing",
                "Counter status",
                "Synthetic read-your-writes benchmark projection.",
                [new McpParameterDescriptor("Count", "Int32", "integer", false, false, "Count", null, [], false)]),
        ]);

    private static FrontComposerMcpAgentContext AgentContext(string tenantId, string userId)
        => new(tenantId, userId, new ClaimsPrincipal(new ClaimsIdentity("test")));

    private static Dictionary<string, JsonElement> Args(string json)
        => JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json)!;

    private static void RecordObserved(
        ServiceProvider provider,
        CommandLifecycleState state,
        string? messageId,
        bool idempotencyResolved = false) {
        FrontComposerMcpLifecycleStore store = provider.GetRequiredService<FrontComposerMcpLifecycleStore>();
        store.TryRecordObservedTransition(new CommandLifecycleTransition(
            CorrelationId,
            CommandLifecycleState.Idle,
            state,
            messageId,
            DateTimeOffset.Parse("2026-05-02T00:00:00Z", System.Globalization.CultureInfo.InvariantCulture),
            DateTimeOffset.Parse("2026-05-02T00:00:00Z", System.Globalization.CultureInfo.InvariantCulture),
            idempotencyResolved)).ShouldBeTrue();
    }

    private static CommandLifecycleTransition CreateTransition(string correlationId, string? messageId)
        => new(
            correlationId,
            CommandLifecycleState.Acknowledged,
            CommandLifecycleState.Syncing,
            messageId,
            DateTimeOffset.Parse("2026-05-02T00:00:00Z", System.Globalization.CultureInfo.InvariantCulture),
            DateTimeOffset.Parse("2026-05-02T00:00:00Z", System.Globalization.CultureInfo.InvariantCulture),
            IdempotencyResolved: false);

    public sealed class PayInvoiceCommand {
        public string MessageId { get; set; } = "";
        public string CorrelationId { get; set; } = "";
        public string TenantId { get; set; } = "";
        public string UserId { get; set; } = "";
        public int Amount { get; set; }
    }

    public sealed record CounterProjection(int Count);

    private sealed class LifecycleAwareCommandService : ICommandServiceWithLifecycle {
        public int DispatchCount { get; private set; }
        public Action<CommandLifecycleState, string?>? DispatchObserver { get; private set; }
        public bool RejectNext { get; set; }
        public string RejectionReason { get; set; } = "raw domain reason with tenant-a and amount 42";
        public string? RejectionErrorCode { get; set; }
        public bool ValidateRejectNext { get; set; }
        public bool CompleteSynchronously { get; set; } = true;
        public bool OmitCorrelationId { get; set; }
        public TimeSpan? RetryAfter { get; set; } = TimeSpan.FromMilliseconds(250);
        public string LastCorrelationId { get; private set; } = "";

        public Task<CommandResult> DispatchAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default)
            where TCommand : class
            => DispatchAsync(command, null, cancellationToken);

        public Task<CommandResult> DispatchAsync<TCommand>(
            TCommand command,
            Action<CommandLifecycleState, string?>? onLifecycleChange,
            CancellationToken cancellationToken = default)
            where TCommand : class {
            DispatchCount++;
            if (ValidateRejectNext) {
                throw new CommandValidationException(ProblemDetailsPayload.Empty);
            }

            if (RejectNext) {
                throw new CommandRejectedException(RejectionReason, "raw resolution",
                    CommandRejectionDetails.FromOptional(RejectionErrorCode, null, null, null));
            }

            string messageId = ReadString(command, nameof(PayInvoiceCommand.MessageId)) ?? MessageId;
            string correlationId = ReadString(command, nameof(PayInvoiceCommand.CorrelationId)) ?? CorrelationId;
            if (string.Equals(messageId, MessageId, StringComparison.Ordinal)
                && string.Equals(correlationId, MessageId, StringComparison.Ordinal)) {
                correlationId = CorrelationId;
            }

            LastCorrelationId = correlationId;
            DispatchObserver = onLifecycleChange;
            onLifecycleChange?.Invoke(CommandLifecycleState.Syncing, messageId);
            if (CompleteSynchronously) {
                onLifecycleChange?.Invoke(CommandLifecycleState.Confirmed, messageId);
            }

            return Task.FromResult(new CommandResult(
                messageId,
                "Accepted",
                OmitCorrelationId ? null : correlationId,
                RetryAfter: RetryAfter));
        }

        private static string? ReadString<TCommand>(TCommand command, string propertyName)
            where TCommand : class
            => command.GetType().GetProperty(propertyName)?.GetValue(command) as string;
    }

    private sealed class RecordingLifecycleStateService : ILifecycleStateService {
        private readonly Dictionary<string, List<Action<CommandLifecycleTransition>>> _subscribers = new(StringComparer.Ordinal);
        private readonly Dictionary<string, CommandLifecycleState> _states = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string?> _messages = new(StringComparer.Ordinal);

        public int SubscriptionCount { get; private set; }

        public int TransitionCount { get; private set; }

        public IDisposable Subscribe(string correlationId, Action<CommandLifecycleTransition> onTransition) {
            SubscriptionCount++;
            if (!_subscribers.TryGetValue(correlationId, out List<Action<CommandLifecycleTransition>>? callbacks)) {
                callbacks = [];
                _subscribers[correlationId] = callbacks;
            }

            callbacks.Add(onTransition);
            return new DisposableAction(() => callbacks.Remove(onTransition));
        }

        public CommandLifecycleState GetState(string correlationId)
            => _states.GetValueOrDefault(correlationId, CommandLifecycleState.Idle);

        public string? GetMessageId(string correlationId)
            => _messages.GetValueOrDefault(correlationId);

        public IEnumerable<string> GetActiveCorrelationIds() => _states.Keys.ToArray();

        public void Transition(string correlationId, CommandLifecycleState newState, string? messageId = null)
            => Transition(correlationId, newState, messageId, false);

        public void Transition(string correlationId, CommandLifecycleState newState, string? messageId, bool idempotencyResolved) {
            TransitionCount++;
            CommandLifecycleState previous = GetState(correlationId);
            _states[correlationId] = newState;
            if (!string.IsNullOrWhiteSpace(messageId)) {
                _messages[correlationId] = messageId;
            }

            if (!_subscribers.TryGetValue(correlationId, out List<Action<CommandLifecycleTransition>>? callbacks)) {
                return;
            }

            CommandLifecycleTransition transition = new(
                correlationId,
                previous,
                newState,
                messageId,
                DateTimeOffset.Parse("2026-05-02T00:00:00Z", System.Globalization.CultureInfo.InvariantCulture),
                DateTimeOffset.Parse("2026-05-02T00:00:00Z", System.Globalization.CultureInfo.InvariantCulture),
                idempotencyResolved);
            foreach (Action<CommandLifecycleTransition> callback in callbacks.ToArray()) {
                callback(transition);
            }
        }

        public void Dispose() {
            _subscribers.Clear();
            _states.Clear();
            _messages.Clear();
        }
    }

    private sealed class ReplayingLifecycleStateService(CommandLifecycleTransition replay) : ILifecycleStateService {
        private readonly RecordingLifecycleStateService _inner = new();

        public int ReplayCount { get; private set; }

        public IDisposable Subscribe(string correlationId, Action<CommandLifecycleTransition> onTransition) {
            IDisposable subscription = _inner.Subscribe(correlationId, onTransition);
            onTransition(replay);
            ReplayCount++;
            return subscription;
        }

        public CommandLifecycleState GetState(string correlationId) => _inner.GetState(correlationId);

        public string? GetMessageId(string correlationId) => _inner.GetMessageId(correlationId);

        public IEnumerable<string> GetActiveCorrelationIds() => _inner.GetActiveCorrelationIds();

        public void Transition(string correlationId, CommandLifecycleState newState, string? messageId = null)
            => _inner.Transition(correlationId, newState, messageId);

        public void Transition(string correlationId, CommandLifecycleState newState, string? messageId, bool idempotencyResolved)
            => _inner.Transition(correlationId, newState, messageId, idempotencyResolved);

        public void Dispose() => _inner.Dispose();
    }

    private sealed class FixedUlidFactory : IUlidFactory {
        public string NewUlid() => MessageId;
    }

    private sealed class StaticUlidFactory(string value) : IUlidFactory {
        public string NewUlid() => value;
    }

    private sealed class CounterUlidFactory : IUlidFactory {
        private int _next;

        // P40: the prior fallback formatted `value % 10` as a 1-character suffix, producing 25-char
        // strings that fail the canonical 26-char ULID regex. Throw instead of silently emitting
        // invalid IDs so any future test that exceeds the table size fails loudly.
        public string NewUlid() {
            int value = Interlocked.Increment(ref _next);
            return value switch {
                1 => "01JZ0R5K9N8W4Y7V3Q2P6C1A0C",
                2 => "01JZ0R5K9N8W4Y7V3Q2P6C1A0D",
                3 => "01JZ0R5K9N8W4Y7V3Q2P6C1A0E",
                4 => "01JZ0R5K9N8W4Y7V3Q2P6C1A0F",
                _ => throw new InvalidOperationException(
                    "CounterUlidFactory only supports value <= 4; extend the table for additional handles."),
            };
        }
    }

    private sealed class FastQueryService : IQueryService {
        public Task<QueryResult<T>> QueryAsync<T>(QueryRequest request, CancellationToken cancellationToken = default) {
            object[] items = typeof(T) == typeof(CounterProjection)
                ? [new CounterProjection(42)]
                : [];
            return Task.FromResult(new QueryResult<T>(items.Cast<T>().ToArray(), items.Length, "etag-a"));
        }
    }

    private sealed class StaticAccessor : IFrontComposerMcpAgentContextAccessor {
        public FrontComposerMcpAgentContext GetContext()
            => new("tenant-a", "agent-a", new ClaimsPrincipal(new ClaimsIdentity("test")));
    }

    private sealed class MutablePolicyGate : IFrontComposerMcpCommandPolicyGate {
        public bool Allow { get; set; }

        public ValueTask<bool> EvaluateAsync(string policyName, FrontComposerMcpAgentContext context, CancellationToken cancellationToken)
            => ValueTask.FromResult(Allow);
    }

    private sealed class MutableTenantToolGate : IFrontComposerMcpTenantToolGate {
        public bool Visible { get; set; }

        public bool ThrowSecretError { get; set; }

        public ValueTask<bool> IsVisibleAsync(
            McpCommandDescriptor descriptor,
            FrontComposerMcpAgentContext context,
            CancellationToken cancellationToken)
        {
            if (ThrowSecretError)
            {
                throw new InvalidOperationException("tenant-gate-secret-error-" + new string('Z', 512));
            }

            return ValueTask.FromResult(Visible);
        }
    }

    private sealed class DisposableAction(Action action) : IDisposable {
        public void Dispose() => action();
    }
}
