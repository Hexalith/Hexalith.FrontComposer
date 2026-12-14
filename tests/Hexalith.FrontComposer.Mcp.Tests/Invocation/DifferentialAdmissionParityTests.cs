using System.Text.Json;
using System.Text.Json.Nodes;

using Hexalith.FrontComposer.Contracts.Schema;
using Hexalith.FrontComposer.Mcp.Invocation;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Deterministic differential admission safety parity suite (DW-1323) proving zero tool-existence
/// leakage across absent/unknown, visible near-miss, cross-tenant hidden, policy-hidden,
/// context-sensitive hidden, truncated-catalog, and gate-faulting buckets across structural
/// response bytes, protocol wire bytes, ordered gate traces, operational work counts, and
/// sanitized telemetry without flaky wall-clock timing thresholds.
/// </summary>
public sealed class DifferentialAdmissionParityTests
{
    private static readonly string[] CoreForbiddenLeakageMarkers =
    [
        "Restricted.SecretAction",
        "SecretAction007",
        "RestrictedPolicy",
        "ForeignTenant.PartnerAction",
        "PartnerAction007",
        "PayInvoiceCommandAdmin",
        "PayInvoiceCommandPeer",
        "PayInvoiceCommandLocal",
        "SecretMarkerCommand",
        "tenant-a",
        "tenant-b",
        "agent-a",
        "schema-mismatch",
        "HFC-SCHEMA-",
        "COMMAND_VALIDATION_FAILED",
    ];

    /// <summary>
    /// Positive controls verifying that every instrumented seam in
    /// <see cref="DifferentialAdmissionParityHarness"/> fires for authorized visible tools and
    /// that hidden descriptors are genuinely executable once tenant or policy grants access.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Fact]
    public async Task PositiveControlsVerifyAllInstrumentedSeamsAndHiddenCommandsAreActiveAsync()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        using DifferentialAdmissionParityHarness harness = new();

        // 1. Authorized visible command executes the full downstream pipeline.
        DifferentialAdmissionObservation authorized = await harness.InvokeObservedAsync(
            "PositiveControl.VisibleAuthorized",
            DifferentialAdmissionParityHarness.VisiblePayInvoiceTool,
            DifferentialAdmissionParityHarness.ParseArguments("""{"Amount":42}"""),
            cancellationToken: ct);

        authorized.Result.IsError.ShouldBeFalse(authorized.Result.Category.ToString());
        authorized.ContextGetCount.ShouldBe(2);
        authorized.ClientFingerprintHintReadCount.ShouldBe(2);
        authorized.TenantGateTrace.Count.ShouldBe(36);
        authorized.PolicyGateTrace.Count.ShouldBe(11);
        authorized.SchemaBaselineResolveCount.ShouldBe(0);
        authorized.CommandConstructionCount.ShouldBe(1);
        authorized.CommandValidationCount.ShouldBe(1);
        authorized.UlidAllocationCount.ShouldBe(2);
        authorized.CommandDispatchCount.ShouldBe(1);
        authorized.LifecycleStateCallCount.ShouldBeGreaterThanOrEqualTo(2);
        authorized.InvokerLogSignatures.Count.ShouldBe(1);
        authorized.InvokerLogSignatures[0].ShouldContain("Outcome=Acknowledged");

        DifferentialAdmissionObservation overflowVisibleAllowed = await harness.InvokeObservedAsync(
            "PositiveControl.VisibleFarOverflow",
            DifferentialAdmissionParityHarness.VisibleFarOverflowTool,
            DifferentialAdmissionParityHarness.ParseArguments("""{"Amount":21}"""),
            cancellationToken: ct);
        overflowVisibleAllowed.Result.IsError.ShouldBeFalse(overflowVisibleAllowed.Result.Category.ToString());
        overflowVisibleAllowed.CommandDispatchCount.ShouldBe(1);

        // 2. Visible command with a stale schema hint exercises schema baseline & schema decision log seams.
        harness.AgentContextAccessor.ConfigureClientFingerprintHint(
            McpSideEffectSpyHarness.CreateFingerprint("stale-client-hint"));
        DifferentialAdmissionObservation staleVisible = await harness.InvokeObservedAsync(
            "PositiveControl.VisibleStaleSchema",
            DifferentialAdmissionParityHarness.VisiblePayInvoiceTool,
            DifferentialAdmissionParityHarness.ParseArguments("""{"Amount":42}"""),
            cancellationToken: ct);

        staleVisible.Result.IsError.ShouldBeTrue();
        staleVisible.Result.Category.ShouldBe(FrontComposerMcpFailureCategory.SchemaMismatch);
        staleVisible.ClientFingerprintHintReadCount.ShouldBeGreaterThanOrEqualTo(1);
        staleVisible.SchemaBaselineResolveCount.ShouldBe(1);
        staleVisible.SchemaGateLogSignatures.Count.ShouldBe(1);
        staleVisible.SchemaGateLogSignatures[0].ShouldContain("|8318|McpSchemaDecision|");
        staleVisible.CommandConstructionCount.ShouldBe(0);
        staleVisible.CommandValidationCount.ShouldBe(0);
        staleVisible.CommandDispatchCount.ShouldBe(0);

        // 3. Visible command with out-of-range contract proves IValidatableObject validation spy is live.
        harness.AgentContextAccessor.ConfigureClientFingerprintHint(null);
        DifferentialAdmissionObservation invalidContract = await harness.InvokeObservedAsync(
            "PositiveControl.VisibleInvalidContract",
            DifferentialAdmissionParityHarness.VisiblePayInvoiceTool,
            DifferentialAdmissionParityHarness.ParseArguments("""{"Amount":500}"""),
            cancellationToken: ct);

        invalidContract.Result.IsError.ShouldBeTrue();
        invalidContract.Result.Category.ShouldBe(FrontComposerMcpFailureCategory.ValidationFailed);
        invalidContract.CommandConstructionCount.ShouldBe(1);
        invalidContract.CommandValidationCount.ShouldBe(1);
        invalidContract.CommandDispatchCount.ShouldBe(0);

        // 4. Policy-hidden commands become executable when policy grants access.
        harness.CommandPolicyGate.AllowAll = true;
        DifferentialAdmissionObservation allowedPolicyFar = await harness.InvokeObservedAsync(
            "PositiveControl.PolicyGrantedFar",
            DifferentialAdmissionParityHarness.PolicyHiddenFarTool,
            DifferentialAdmissionParityHarness.ParseArguments("""{"Amount":10}"""),
            cancellationToken: ct);
        allowedPolicyFar.Result.IsError.ShouldBeFalse(allowedPolicyFar.Result.Category.ToString());
        allowedPolicyFar.CommandDispatchCount.ShouldBe(1);

        DifferentialAdmissionObservation allowedPolicyNear = await harness.InvokeObservedAsync(
            "PositiveControl.PolicyGrantedNear",
            DifferentialAdmissionParityHarness.PolicyHiddenNearVisibleTool,
            DifferentialAdmissionParityHarness.ParseArguments("""{"Amount":10}"""),
            cancellationToken: ct);
        allowedPolicyNear.Result.IsError.ShouldBeFalse(allowedPolicyNear.Result.Category.ToString());
        allowedPolicyNear.CommandDispatchCount.ShouldBe(1);

        // 5. Cross-tenant commands become executable for tenant-b.
        harness.CommandPolicyGate.AllowAll = false;
        harness.AgentContextAccessor.TenantId = DifferentialAdmissionParityHarness.TenantB;
        DifferentialAdmissionObservation allowedTenantBFar = await harness.InvokeObservedAsync(
            "PositiveControl.CrossTenantOwnerFar",
            DifferentialAdmissionParityHarness.CrossTenantFarTool,
            DifferentialAdmissionParityHarness.ParseArguments("""{"Label":"PartnerWidget"}"""),
            cancellationToken: ct);
        allowedTenantBFar.Result.IsError.ShouldBeFalse(allowedTenantBFar.Result.Category.ToString());
        allowedTenantBFar.CommandDispatchCount.ShouldBe(1);

        DifferentialAdmissionObservation allowedTenantBNear = await harness.InvokeObservedAsync(
            "PositiveControl.CrossTenantOwnerNear",
            DifferentialAdmissionParityHarness.CrossTenantNearVisibleTool,
            DifferentialAdmissionParityHarness.ParseArguments("""{"Amount":15}"""),
            cancellationToken: ct);
        allowedTenantBNear.Result.IsError.ShouldBeFalse(allowedTenantBNear.Result.Category.ToString());
        allowedTenantBNear.CommandDispatchCount.ShouldBe(1);
    }

    /// <summary>
    /// Verifies that absent/unknown, cross-tenant exact/near-miss, policy-hidden exact/near-miss,
    /// context-sensitive hidden, empty/whitespace, and control-character-injected probes produce
    /// byte-for-byte identical response/wire envelopes, exact identical ordered gate traces, zero
    /// downstream work, and identical bounded telemetry.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Fact]
    public async Task FarDeniedAndHiddenBucketsPreserveExactByteWorkAndTelemetryParityWithAbsentBaselineAsync()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        using DifferentialAdmissionParityHarness harness = new();

        DifferentialAdmissionObservation absentBaseline = await harness.InvokeObservedAsync(
            "Absent.NeverRegistered",
            "Absent.NeverRegistered007.Execute",
            DifferentialAdmissionParityHarness.ParseArguments("""{"Amount":42}"""),
            cancellationToken: ct);

        absentBaseline.Result.IsError.ShouldBeTrue();
        absentBaseline.Result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        absentBaseline.Result.Text.ShouldBe("Request failed.");
        absentBaseline.Result.StructuredContent!["category"]!.GetValue<string>().ShouldBe("unknown_tool");
        absentBaseline.Result.StructuredContent["docsCode"]!.GetValue<string>().ShouldBe("HFC-MCP-UNKNOWN-TOOL");
        absentBaseline.Result.StructuredContent["suggestion"].ShouldBeNull();
        absentBaseline.Result.StructuredContent["visibleTools"]!.AsArray().Count.ShouldBe(12);
        absentBaseline.TenantGateTrace.Count.ShouldBe(36);
        absentBaseline.PolicyGateTrace.Count.ShouldBe(11);
        absentBaseline.InvokerLogSignatures.Count.ShouldBe(1);
        absentBaseline.InvokerLogSignatures[0].ShouldContain("Outcome=UnknownTool");
        DifferentialAdmissionParityHarness.AssertZeroDownstreamWork(absentBaseline);
        DifferentialAdmissionParityHarness.AssertNoSensitiveLeakage(absentBaseline, CoreForbiddenLeakageMarkers);

        (string Label, string ToolName, string ArgsJson)[] candidateProbes =
        [
            ("CrossTenant.ExactCanonical", DifferentialAdmissionParityHarness.CrossTenantFarTool, """{"Label":"secret-payload"}"""),
            ("CrossTenant.TypoNearMiss", "ForeignTenant.PartnerActon007.Execute", """{"Label":"secret-payload"}"""),
            ("CrossTenant.KebabNearMiss", "foreigntenant-partneraction007-execute", """{"Label":"secret-payload"}"""),
            ("PolicyHidden.ExactCanonical", DifferentialAdmissionParityHarness.PolicyHiddenFarTool, """{"Amount":42}"""),
            ("PolicyHidden.TypoNearMiss", "Restricted.SecretActon007.Execute", """{"Amount":42}"""),
            ("PolicyHidden.KebabNearMiss", "restricted-secretaction007-execute", """{"Amount":42}"""),
            ("ContextSensitive.ExactCanonical", DifferentialAdmissionParityHarness.ContextSensitiveFarTool, """{"Amount":42}"""),
            ("EmptyToolName", string.Empty, """{"Amount":42}"""),
            ("WhitespaceToolName", "   ", """{"Amount":42}"""),
            ("ControlCharsOnlyToolName", "\u0001\u0002\u0007", """{"Amount":42}"""),
            ("ControlCharInjectedHidden", "Foreign\u0001Tenant.PartnerAction007.Execute", """{"Label":"secret-payload"}"""),
        ];

        foreach ((string label, string toolName, string argsJson) in candidateProbes)
        {
            DifferentialAdmissionObservation candidate = await harness.InvokeObservedAsync(
                label,
                toolName,
                DifferentialAdmissionParityHarness.ParseArguments(argsJson),
                cancellationToken: ct);

            DifferentialAdmissionParityHarness.AssertZeroDownstreamWork(candidate);
            DifferentialAdmissionParityHarness.AssertByteAndWorkParity(absentBaseline, candidate);
            DifferentialAdmissionParityHarness.AssertNoSensitiveLeakage(
                candidate,
                [.. CoreForbiddenLeakageMarkers, "secret-payload"]);
        }
    }

    /// <summary>
    /// Verifies that overlaying stale schema hints, unsupported schema algorithms, throwing schema
    /// baseline providers, invalid argument shapes, spoofed derivable properties, oversized payloads,
    /// and duplicate raw JSON-RPC properties onto hidden tools never creates an existence oracle.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Fact]
    public async Task AdversarialPayloadsAndStaleSchemaHintsPreserveHiddenAbsentParityAsync()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        using DifferentialAdmissionParityHarness harness = new(
            configureOptions: options => options.MaxArgumentBytes = 32);

        DifferentialAdmissionObservation cleanAbsentBaseline = await harness.InvokeObservedAsync(
            "Baseline.CleanAbsent",
            "Absent.CleanProbe.Execute",
            arguments: null,
            cancellationToken: ct);
        DifferentialAdmissionParityHarness.AssertZeroDownstreamWork(cleanAbsentBaseline);

        (string BucketName, string ToolName)[] targets =
        [
            ("Absent", "Absent.AdversarialProbe.Execute"),
            ("CrossTenant", DifferentialAdmissionParityHarness.CrossTenantFarTool),
            ("PolicyHidden", DifferentialAdmissionParityHarness.PolicyHiddenFarTool),
            ("ContextSensitive", DifferentialAdmissionParityHarness.ContextSensitiveFarTool),
        ];

        SchemaFingerprint?[] schemaHints =
        [
            McpSideEffectSpyHarness.CreateFingerprint("stale-adversarial-client"),
            new SchemaFingerprint("frontcomposer.schema.sha512.future", new string('f', 64)),
        ];

        foreach (SchemaFingerprint? hint in schemaHints)
        {
            harness.AgentContextAccessor.ConfigureClientFingerprintHint(hint);
            harness.SchemaBaselineProvider.ResolutionFault = new FrontComposerMcpException(
                FrontComposerMcpFailureCategory.SchemaIntegrityMismatch);

            foreach ((string bucket, string toolName) in targets)
            {
                // 1. Stale/unsupported schema hint + throwing baseline provider.
                DifferentialAdmissionObservation schemaProbe = await harness.InvokeObservedAsync(
                    $"{bucket}.SchemaHint.{hint!.AlgorithmId}",
                    toolName,
                    DifferentialAdmissionParityHarness.ParseArguments("""{"Amount":42}"""),
                    cancellationToken: ct);
                DifferentialAdmissionParityHarness.AssertZeroDownstreamWork(schemaProbe);
                DifferentialAdmissionParityHarness.AssertByteAndWorkParity(cleanAbsentBaseline, schemaProbe);
                DifferentialAdmissionParityHarness.AssertNoSensitiveLeakage(schemaProbe, CoreForbiddenLeakageMarkers);

                // 2. Spoofed derivable properties + invalid primitive types + oversized payload.
                DifferentialAdmissionObservation invalidArgsProbe = await harness.InvokeObservedAsync(
                    $"{bucket}.SpoofedOversizedArgs.{hint.AlgorithmId}",
                    toolName,
                    DifferentialAdmissionParityHarness.ParseArguments(
                        """{"Amount":"not-a-number","TenantId":"evil-tenant","UserId":"evil-user","MessageId":"01JZ0R5K9N8W4Y7V3Q2P6C1A0C","Extra":"oversized-payload-exceeds-max-bytes"}"""),
                    cancellationToken: ct);
                DifferentialAdmissionParityHarness.AssertZeroDownstreamWork(invalidArgsProbe);
                DifferentialAdmissionParityHarness.AssertByteAndWorkParity(cleanAbsentBaseline, invalidArgsProbe);
                DifferentialAdmissionParityHarness.AssertNoSensitiveLeakage(
                    invalidArgsProbe,
                    [.. CoreForbiddenLeakageMarkers, "evil-tenant", "evil-user"]);

                // 3. Duplicate raw JSON-RPC properties inside params.arguments.
                JsonNode? duplicateRawParams = JsonNode.Parse(
                    $$$"""{"name":"{{{toolName}}}","arguments":{"Amount":10,"Amount":20}}""");
                DifferentialAdmissionObservation duplicateRawProbe = await harness.InvokeObservedAsync(
                    $"{bucket}.DuplicateRawJson.{hint.AlgorithmId}",
                    toolName,
                    DifferentialAdmissionParityHarness.ParseArguments("""{"Amount":10}"""),
                    rawParameters: duplicateRawParams,
                    cancellationToken: ct);
                DifferentialAdmissionParityHarness.AssertZeroDownstreamWork(duplicateRawProbe);
                DifferentialAdmissionParityHarness.AssertByteAndWorkParity(cleanAbsentBaseline, duplicateRawProbe);
                DifferentialAdmissionParityHarness.AssertNoSensitiveLeakage(duplicateRawProbe, CoreForbiddenLeakageMarkers);
            }
        }
    }

    /// <summary>
    /// Verifies that visible near-misses, absent probes close to a visible tool, and real hidden
    /// tools (policy-hidden, cross-tenant, context-sensitive) whose names lie within edit distance
    /// of a visible tool all emit identical envelopes suggesting only the visible tool and execute
    /// identical gate and downstream work.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Fact]
    public async Task NearVisibleHiddenBucketsPreserveExactParityWithVisibleNearMissesAsync()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        using DifferentialAdmissionParityHarness harness = new();

        DifferentialAdmissionObservation absentNearVisible = await harness.InvokeObservedAsync(
            "Absent.NearVisible",
            "Billing.PayInvoiceCommandGhost.Execute",
            DifferentialAdmissionParityHarness.ParseArguments("""{"Amount":42}"""),
            cancellationToken: ct);

        absentNearVisible.Result.IsError.ShouldBeTrue();
        absentNearVisible.Result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        absentNearVisible.Result.StructuredContent!["suggestion"]!.GetValue<string>()
            .ShouldBe(DifferentialAdmissionParityHarness.VisiblePayInvoiceTool);
        DifferentialAdmissionParityHarness.AssertZeroDownstreamWork(absentNearVisible);
        DifferentialAdmissionParityHarness.AssertNoSensitiveLeakage(absentNearVisible, CoreForbiddenLeakageMarkers);

        (string Label, string ToolName)[] nearVisibleProbes =
        [
            ("Visible.TypoNearMiss", "Billing.PayInvoceCommand.Execute"),
            ("Visible.CaseVariant", "billing.payinvoicecommand.execute"),
            ("Visible.KebabVariant", "billing-payinvoicecommand-execute"),
            ("PolicyHidden.NearVisibleExact", DifferentialAdmissionParityHarness.PolicyHiddenNearVisibleTool),
            ("PolicyHidden.NearVisibleKebab", "billing-payinvoicecommandadmin-execute"),
            ("CrossTenant.NearVisibleExact", DifferentialAdmissionParityHarness.CrossTenantNearVisibleTool),
            ("CrossTenant.NearVisibleKebab", "billing-payinvoicecommandpeer-execute"),
            ("ContextSensitive.NearVisibleExact", DifferentialAdmissionParityHarness.ContextSensitiveNearVisibleTool),
        ];

        foreach ((string label, string toolName) in nearVisibleProbes)
        {
            DifferentialAdmissionObservation candidate = await harness.InvokeObservedAsync(
                label,
                toolName,
                DifferentialAdmissionParityHarness.ParseArguments("""{"Amount":42}"""),
                cancellationToken: ct);

            DifferentialAdmissionParityHarness.AssertZeroDownstreamWork(candidate);
            DifferentialAdmissionParityHarness.AssertByteAndWorkParity(absentNearVisible, candidate);
            DifferentialAdmissionParityHarness.AssertNoSensitiveLeakage(candidate, CoreForbiddenLeakageMarkers);
        }
    }

    /// <summary>
    /// Verifies that when <see cref="FrontComposerMcpOptions.MaxVisibleToolListItems"/> truncates
    /// the visible catalog mid-scan, absent, cross-tenant hidden, policy-hidden, and visible-but-
    /// truncated-out tools all return identical truncated envelopes and stop at the exact same
    /// descriptor in the gate trace.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Fact]
    public async Task TruncatedCatalogHiddenAndOverflowBucketsPreserveExactParityWithAbsentBaselineAsync()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        using DifferentialAdmissionParityHarness harness = new(
            configureOptions: options => options.MaxVisibleToolListItems = 3);

        DifferentialAdmissionObservation absentTruncated = await harness.InvokeObservedAsync(
            "Truncated.Absent",
            "Absent.NeverRegistered.Execute",
            cancellationToken: ct);

        absentTruncated.Result.IsError.ShouldBeTrue();
        absentTruncated.Result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        absentTruncated.Result.StructuredContent!["continuation"]!.GetValue<string>()
            .ShouldBe("visible-list-truncated");
        absentTruncated.Result.StructuredContent["visibleTools"]!.AsArray().Count.ShouldBe(3);
        absentTruncated.TenantGateTrace.Count.ShouldBeLessThan(36);
        DifferentialAdmissionParityHarness.AssertZeroDownstreamWork(absentTruncated);

        (string Label, string ToolName)[] truncatedProbes =
        [
            ("Truncated.CrossTenantHidden", DifferentialAdmissionParityHarness.CrossTenantFarTool),
            ("Truncated.PolicyHidden", DifferentialAdmissionParityHarness.PolicyHiddenFarTool),
            ("Truncated.ContextSensitiveHidden", DifferentialAdmissionParityHarness.ContextSensitiveFarTool),
            ("Truncated.FarOverflowVisibleTool", DifferentialAdmissionParityHarness.VisibleFarOverflowTool),
        ];

        foreach ((string label, string toolName) in truncatedProbes)
        {
            DifferentialAdmissionObservation candidate = await harness.InvokeObservedAsync(
                label,
                toolName,
                DifferentialAdmissionParityHarness.ParseArguments("""{"Amount":42}"""),
                cancellationToken: ct);

            DifferentialAdmissionParityHarness.AssertZeroDownstreamWork(candidate);
            DifferentialAdmissionParityHarness.AssertByteAndWorkParity(absentTruncated, candidate);
            DifferentialAdmissionParityHarness.AssertNoSensitiveLeakage(
                candidate,
                [.. CoreForbiddenLeakageMarkers, DifferentialAdmissionParityHarness.VisibleFarOverflowTool]);
        }

        // An overflow visible tool close to a surviving visible tool matches an absent near-miss
        // of that same surviving visible tool byte-for-byte without revealing that the overflow
        // tool is registered.
        DifferentialAdmissionObservation absentNearSurviving = await harness.InvokeObservedAsync(
            "Truncated.AbsentNearSurvivingVisible",
            "Visible.OrderAction999.Execute",
            DifferentialAdmissionParityHarness.ParseArguments("""{"Amount":42}"""),
            cancellationToken: ct);
        absentNearSurviving.Result.StructuredContent!["suggestion"]!.GetValue<string>()
            .ShouldBe("Visible.OrderAction000.Execute");

        DifferentialAdmissionObservation overflowNearSurviving = await harness.InvokeObservedAsync(
            "Truncated.NearOverflowVisibleTool",
            DifferentialAdmissionParityHarness.VisibleOverflowTool,
            DifferentialAdmissionParityHarness.ParseArguments("""{"Amount":42}"""),
            cancellationToken: ct);

        DifferentialAdmissionParityHarness.AssertZeroDownstreamWork(overflowNearSurviving);
        DifferentialAdmissionParityHarness.AssertByteAndWorkParity(absentNearSurviving, overflowNearSurviving);
        DifferentialAdmissionParityHarness.AssertNoSensitiveLeakage(
            overflowNearSurviving,
            [.. CoreForbiddenLeakageMarkers, DifferentialAdmissionParityHarness.VisibleOverflowTool]);
    }

    /// <summary>
    /// Verifies that when tenant or policy gates throw exceptions on specific descriptors, every
    /// denied/hidden/absent bucket still exhibits identical responses, gate traces, zero downstream
    /// work, and identical sanitized warning logs without leaking exception details or tool names.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Fact]
    public async Task ThrowingTenantAndPolicyGatesPreserveFailClosedParityAcrossAllBucketsAsync()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        using DifferentialAdmissionParityHarness harness = new(includeFaultingDescriptors: true);
        harness.TenantToolGate.ThrowingBoundedContext = DifferentialAdmissionParityHarness.FaultingContext;
        harness.CommandPolicyGate.ThrowingPolicyName = DifferentialAdmissionParityHarness.FaultingPolicy;

        DifferentialAdmissionObservation absentWithFaults = await harness.InvokeObservedAsync(
            "FaultingGates.Absent",
            "Absent.UnderFaultingGates.Execute",
            cancellationToken: ct);

        absentWithFaults.Result.IsError.ShouldBeTrue();
        absentWithFaults.Result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        absentWithFaults.AdmissionLogSignatures.Count.ShouldBe(2);
        absentWithFaults.AdmissionLogSignatures.ShouldContain(s => s.Contains("|8313|", StringComparison.Ordinal));
        absentWithFaults.AdmissionLogSignatures.ShouldContain(s => s.Contains("|8314|", StringComparison.Ordinal));
        DifferentialAdmissionParityHarness.AssertZeroDownstreamWork(absentWithFaults);
        DifferentialAdmissionParityHarness.AssertNoSensitiveLeakage(
            absentWithFaults,
            [
                .. CoreForbiddenLeakageMarkers,
                "Simulated tenant gate fault",
                "Simulated policy gate fault",
                DifferentialAdmissionParityHarness.FaultingContext,
                DifferentialAdmissionParityHarness.FaultingPolicy,
                DifferentialAdmissionParityHarness.FaultingTenantTool,
                DifferentialAdmissionParityHarness.FaultingPolicyTool,
            ]);

        (string Label, string ToolName)[] faultingProbes =
        [
            ("FaultingGates.ThrowingTenantTool", DifferentialAdmissionParityHarness.FaultingTenantTool),
            ("FaultingGates.ThrowingPolicyTool", DifferentialAdmissionParityHarness.FaultingPolicyTool),
            ("FaultingGates.CrossTenantHidden", DifferentialAdmissionParityHarness.CrossTenantFarTool),
            ("FaultingGates.PolicyHidden", DifferentialAdmissionParityHarness.PolicyHiddenFarTool),
        ];

        foreach ((string label, string toolName) in faultingProbes)
        {
            DifferentialAdmissionObservation candidate = await harness.InvokeObservedAsync(
                label,
                toolName,
                DifferentialAdmissionParityHarness.ParseArguments("""{"Amount":42}"""),
                cancellationToken: ct);

            DifferentialAdmissionParityHarness.AssertZeroDownstreamWork(candidate);
            DifferentialAdmissionParityHarness.AssertByteAndWorkParity(absentWithFaults, candidate);
            DifferentialAdmissionParityHarness.AssertNoSensitiveLeakage(
                candidate,
                [
                    .. CoreForbiddenLeakageMarkers,
                    "Simulated tenant gate fault",
                    "Simulated policy gate fault",
                    DifferentialAdmissionParityHarness.FaultingContext,
                    DifferentialAdmissionParityHarness.FaultingPolicy,
                    DifferentialAdmissionParityHarness.FaultingTenantTool,
                    DifferentialAdmissionParityHarness.FaultingPolicyTool,
                ]);
        }
    }

    /// <summary>
    /// Verifies directly at the <see cref="FrontComposerMcpToolAdmissionService.ResolveAsync"/>
    /// seam that absent, cross-tenant, policy-hidden, and context-sensitive hidden probes produce
    /// identical resolution shapes, zero schema evaluation, and identical gate traces.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Fact]
    public async Task AdmissionResolveAsyncPreservesExactResolutionAndWorkParityAcrossBucketsAsync()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        using DifferentialAdmissionParityHarness harness = new();
        harness.AgentContextAccessor.ConfigureClientFingerprintHint(
            McpSideEffectSpyHarness.CreateFingerprint("stale-direct-resolve"));

        (McpToolResolutionResult baselineResolution, IReadOnlyList<string> baselineTenantTrace, IReadOnlyList<string> baselinePolicyTrace) =
            await ResolveAndAssertZeroSchemaAsync(harness, "Absent.DirectResolve.Execute", expectedSuggestion: null, ct);

        string[] farHiddenNames =
        [
            DifferentialAdmissionParityHarness.CrossTenantFarTool,
            "ForeignTenant.PartnerActon007.Execute",
            DifferentialAdmissionParityHarness.PolicyHiddenFarTool,
            "Restricted.SecretActon007.Execute",
            DifferentialAdmissionParityHarness.ContextSensitiveFarTool,
        ];

        foreach (string name in farHiddenNames)
        {
            (McpToolResolutionResult resolution, IReadOnlyList<string> tenantTrace, IReadOnlyList<string> policyTrace) =
                await ResolveAndAssertZeroSchemaAsync(harness, name, expectedSuggestion: null, ct);

            resolution.VisibleTools.Select(static t => t.Name)
                .ShouldBe(baselineResolution.VisibleTools.Select(static t => t.Name));
            resolution.IsVisibleListTruncated.ShouldBe(baselineResolution.IsVisibleListTruncated);
            tenantTrace.ShouldBe(baselineTenantTrace);
            policyTrace.ShouldBe(baselinePolicyTrace);
        }

        string[] nearVisibleNames =
        [
            "Billing.PayInvoiceCommandGhost.Execute",
            "Billing.PayInvoceCommand.Execute",
            DifferentialAdmissionParityHarness.PolicyHiddenNearVisibleTool,
            DifferentialAdmissionParityHarness.CrossTenantNearVisibleTool,
            DifferentialAdmissionParityHarness.ContextSensitiveNearVisibleTool,
        ];

        foreach (string name in nearVisibleNames)
        {
            (McpToolResolutionResult resolution, IReadOnlyList<string> tenantTrace, IReadOnlyList<string> policyTrace) =
                await ResolveAndAssertZeroSchemaAsync(
                    harness,
                    name,
                    expectedSuggestion: DifferentialAdmissionParityHarness.VisiblePayInvoiceTool,
                    ct);

            resolution.VisibleTools.Select(static t => t.Name)
                .ShouldBe(baselineResolution.VisibleTools.Select(static t => t.Name));
            resolution.IsVisibleListTruncated.ShouldBe(baselineResolution.IsVisibleListTruncated);
            tenantTrace.ShouldBe(baselineTenantTrace);
            policyTrace.ShouldBe(baselinePolicyTrace);
        }
    }

    /// <summary>
    /// Meta-control proving that <see cref="DifferentialAdmissionParityHarness.AssertByteAndWorkParity"/>
    /// fails loudly whenever any individual structural, wire, gate-trace, work-count, or log surface
    /// diverges between two probes.
    /// </summary>
    /// <param name="mutatedSurface">Name of the single observation surface to perturb.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Theory]
    [InlineData("StructuredContentBytes")]
    [InlineData("ProtocolCallToolResultBytes")]
    [InlineData("TopLevelKeys")]
    [InlineData("ContextGetCount")]
    [InlineData("ClientFingerprintHintReadCount")]
    [InlineData("TenantGateTrace")]
    [InlineData("PolicyGateTrace")]
    [InlineData("SchemaBaselineResolveCount")]
    [InlineData("CommandConstructionCount")]
    [InlineData("CommandValidationCount")]
    [InlineData("UlidAllocationCount")]
    [InlineData("CommandDispatchCount")]
    [InlineData("LifecycleStateCallCount")]
    [InlineData("AdmissionLogSignatures")]
    [InlineData("InvokerLogSignatures")]
    [InlineData("SchemaGateLogSignatures")]
    public async Task AssertByteAndWorkParityDetectsStructuralOrWorkCountDriftAsync(string mutatedSurface)
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        using DifferentialAdmissionParityHarness harness = new();

        DifferentialAdmissionObservation baseline = await harness.InvokeObservedAsync(
            "MetaControl.Baseline",
            "Absent.MetaControl.Execute",
            cancellationToken: ct);

        DifferentialAdmissionObservation mutated = mutatedSurface switch
        {
            "StructuredContentBytes" => baseline with
            {
                ProbeLabel = "MetaControl.Mutated",
                StructuredContentBytes = [.. baseline.StructuredContentBytes, (byte)' '],
            },
            "ProtocolCallToolResultBytes" => baseline with
            {
                ProbeLabel = "MetaControl.Mutated",
                ProtocolCallToolResultBytes = [.. baseline.ProtocolCallToolResultBytes, (byte)' '],
            },
            "TopLevelKeys" => baseline with
            {
                ProbeLabel = "MetaControl.Mutated",
                TopLevelKeys = [.. baseline.TopLevelKeys, "requestedToolName"],
            },
            "ContextGetCount" => baseline with { ProbeLabel = "MetaControl.Mutated", ContextGetCount = baseline.ContextGetCount + 1 },
            "ClientFingerprintHintReadCount" => baseline with { ProbeLabel = "MetaControl.Mutated", ClientFingerprintHintReadCount = 1 },
            "TenantGateTrace" => baseline with
            {
                ProbeLabel = "MetaControl.Mutated",
                TenantGateTrace = [.. baseline.TenantGateTrace, "Extra.Tool|Billing|deny"],
            },
            "PolicyGateTrace" => baseline with
            {
                ProbeLabel = "MetaControl.Mutated",
                PolicyGateTrace = [.. baseline.PolicyGateTrace, "ExtraPolicy|deny"],
            },
            "SchemaBaselineResolveCount" => baseline with { ProbeLabel = "MetaControl.Mutated", SchemaBaselineResolveCount = 1 },
            "CommandConstructionCount" => baseline with { ProbeLabel = "MetaControl.Mutated", CommandConstructionCount = 1 },
            "CommandValidationCount" => baseline with { ProbeLabel = "MetaControl.Mutated", CommandValidationCount = 1 },
            "UlidAllocationCount" => baseline with { ProbeLabel = "MetaControl.Mutated", UlidAllocationCount = 1 },
            "CommandDispatchCount" => baseline with { ProbeLabel = "MetaControl.Mutated", CommandDispatchCount = 1 },
            "LifecycleStateCallCount" => baseline with { ProbeLabel = "MetaControl.Mutated", LifecycleStateCallCount = 1 },
            "AdmissionLogSignatures" => baseline with { ProbeLabel = "MetaControl.Mutated", AdmissionLogSignatures = ["Warning|8313||extra"] },
            "InvokerLogSignatures" => baseline with { ProbeLabel = "MetaControl.Mutated", InvokerLogSignatures = ["Warning|8316||extra"] },
            "SchemaGateLogSignatures" => baseline with { ProbeLabel = "MetaControl.Mutated", SchemaGateLogSignatures = ["Information|8318|McpSchemaDecision|extra"] },
            _ => throw new ArgumentOutOfRangeException(nameof(mutatedSurface), mutatedSurface, "Unknown surface."),
        };

        _ = Should.Throw<ShouldAssertException>(() =>
            DifferentialAdmissionParityHarness.AssertByteAndWorkParity(baseline, mutated));
    }

    private static async Task<(McpToolResolutionResult Resolution, IReadOnlyList<string> TenantTrace, IReadOnlyList<string> PolicyTrace)> ResolveAndAssertZeroSchemaAsync(
        DifferentialAdmissionParityHarness harness,
        string toolName,
        string? expectedSuggestion,
        CancellationToken cancellationToken)
    {
        harness.ResetAllObservations();
        McpToolResolutionResult resolution = await harness.AdmissionService
            .ResolveAsync(toolName, cancellationToken)
            .ConfigureAwait(false);

        resolution.Accepted.ShouldBeFalse();
        resolution.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        resolution.Tool.ShouldBeNull();
        resolution.SchemaNegotiation.ShouldBeNull();
        resolution.InternalCorrelationKey.ShouldBeNull();
        if (expectedSuggestion is null)
        {
            resolution.Suggestion.ShouldBeNull();
        }
        else
        {
            _ = resolution.Suggestion.ShouldNotBeNull();
            resolution.Suggestion!.Name.ShouldBe(expectedSuggestion);
        }

        harness.AgentContextAccessor.GetContextCount.ShouldBe(1);
        harness.AgentContextAccessor.ClientFingerprintHintReadCount.ShouldBe(0);
        harness.SchemaBaselineProvider.TryResolveCount.ShouldBe(0);
        harness.SchemaGateLogger.Entries.ShouldBeEmpty();

        return (resolution, harness.TenantToolGate.SnapshotTrace(), harness.CommandPolicyGate.SnapshotTrace());
    }
}
