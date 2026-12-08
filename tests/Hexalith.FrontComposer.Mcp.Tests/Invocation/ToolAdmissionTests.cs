using System.Diagnostics;
using System.Security.Claims;
using System.Text.Json;

using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Contracts.Schema;
using Hexalith.FrontComposer.Mcp.Invocation;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

public sealed class ToolAdmissionTests {
    [Fact]
    public async Task UnknownTool_ReturnsVisibleSuggestion_WithoutDispatch() {
        FrontComposerMcpCommandInvoker invoker = BuildInvoker(out RecordingCommandService service);

        FrontComposerMcpResult result = await invoker.InvokeAsync(
            "billing-payinvoicecommand-execute",
            null,
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        _ = result.StructuredContent.ShouldNotBeNull();
        result.StructuredContent!["category"]!.GetValue<string>().ShouldBe("unknown_tool");
        // Fail-closed parity (AC3): the unknown-tool envelope must not echo the requested name,
        // otherwise an absent tool would be distinguishable from a tenant/policy-hidden one.
        result.StructuredContent!["requestedToolName"].ShouldBeNull();
        result.StructuredContent!["suggestion"]!.GetValue<string>().ShouldBe("Billing.PayInvoiceCommand.Execute");
        result.StructuredContent!["visibleTools"]!.AsArray().Select(v => v!["name"]!.GetValue<string>())
            .ShouldBe(["Billing.PayInvoiceCommand.Execute", "Catalog.LabelProductCommand.Execute"]);
        service.Dispatched.ShouldBeNull();
    }

    [Fact]
    public async Task CaseVariantCanonicalToolName_IsSuggestedButNotExecuted() {
        FrontComposerMcpCommandInvoker invoker = BuildInvoker(out RecordingCommandService service);

        FrontComposerMcpResult result = await invoker.InvokeAsync(
            "billing.payinvoicecommand.execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        result.StructuredContent!["suggestion"]!.GetValue<string>().ShouldBe("Billing.PayInvoiceCommand.Execute");
        service.Dispatched.ShouldBeNull();
    }

    [Fact]
    public async Task PolicyHiddenNearMatch_DoesNotInfluenceSuggestionOrVisibleList() {
        FrontComposerMcpCommandInvoker invoker = BuildInvoker(
            out RecordingCommandService service,
            services => services.AddSingleton<IFrontComposerMcpCommandPolicyGate>(new DenyingPolicyGate()));

        FrontComposerMcpResult result = await invoker.InvokeAsync(
            "Billing.RestrictedCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        string json = result.StructuredContent!.ToJsonString();
        json.ShouldNotContain("RestrictedPolicy");
        result.StructuredContent!["visibleTools"]!.AsArray().Select(v => v!["name"]!.GetValue<string>())
            .ShouldNotContain("Billing.RestrictedCommand.Execute");
        service.Dispatched.ShouldBeNull();
    }

    [Fact]
    public async Task TenantHiddenNearMatch_DoesNotInfluenceSuggestionOrVisibleList() {
        FrontComposerMcpCommandInvoker invoker = BuildInvoker(
            out RecordingCommandService service,
            services => services.AddSingleton<IFrontComposerMcpTenantToolGate>(
                new TenantBoundedContextGate(new Dictionary<string, string>(StringComparer.Ordinal) {
                    ["Billing"] = "tenant-a",
                    ["Catalog"] = "tenant-b",
                })));

        FrontComposerMcpResult result = await invoker.InvokeAsync(
            "catalog-labelproductcommand-execute",
            Args("""{"Label":"Widget"}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        string json = result.StructuredContent!.ToJsonString();
        json.ShouldContain("Billing.PayInvoiceCommand.Execute");
        json.ShouldNotContain("Catalog.LabelProductCommand.Execute");
        service.Dispatched.ShouldBeNull();
    }

    [Fact]
    public async Task CanonicalTenantHiddenTool_ReturnsUnknownToolEnvelopeWithoutSensitiveContent() {
        FrontComposerMcpCommandInvoker invoker = BuildInvoker(
            out RecordingCommandService service,
            services => services.AddSingleton<IFrontComposerMcpTenantToolGate>(
                new TenantBoundedContextGate(new Dictionary<string, string>(StringComparer.Ordinal) {
                    ["Billing"] = "tenant-a",
                    ["Catalog"] = "tenant-b",
                })));

        FrontComposerMcpResult result = await invoker.InvokeAsync(
            "Catalog.LabelProductCommand.Execute",
            Args("""{"Label":"secret-api-key-value"}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        result.Text.ShouldBe("Request failed.");
        string json = result.StructuredContent!.ToJsonString();
        json.ShouldContain("unknown_tool");
        json.ShouldNotContain("Catalog.LabelProductCommand.Execute");
        json.ShouldNotContain("secret-api-key-value");
        json.ShouldNotContain("tenant-a");
        json.ShouldNotContain("agent-a");
        service.Dispatched.ShouldBeNull();
    }

    [Fact]
    public async Task HiddenTool_AndAbsentTool_ProduceStructurallyIdenticalUnknownEnvelope() {
        // AC3 / FC-MCP-SECURITY: a tenant-hidden real command and a never-existed command must yield
        // the same public unknown-tool envelope. A property that appears for one but not the other
        // (notably requestedToolName) is a tool-existence oracle, so the property-name sets must
        // match exactly and requestedToolName must be absent from both.
        FrontComposerMcpCommandInvoker invoker = BuildInvoker(
            out _,
            services => services.AddSingleton<IFrontComposerMcpTenantToolGate>(
                new TenantBoundedContextGate(new Dictionary<string, string>(StringComparer.Ordinal) {
                    ["Billing"] = "tenant-a",
                    ["Catalog"] = "tenant-b",
                })));

        FrontComposerMcpResult hidden = await invoker.InvokeAsync(
            "Catalog.LabelProductCommand.Execute",
            Args("""{"Label":"Widget"}"""),
            TestContext.Current.CancellationToken);
        FrontComposerMcpResult absent = await invoker.InvokeAsync(
            "Catalog.GhostCommand.Execute",
            Args("""{"Label":"Widget"}"""),
            TestContext.Current.CancellationToken);

        hidden.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        absent.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);

        string[] hiddenKeys = [.. hidden.StructuredContent!.Select(kvp => kvp.Key).Order(StringComparer.Ordinal)];
        string[] absentKeys = [.. absent.StructuredContent!.Select(kvp => kvp.Key).Order(StringComparer.Ordinal)];
        hiddenKeys.ShouldBe(absentKeys);
        hiddenKeys.ShouldNotContain("requestedToolName");
        hidden.Text.ShouldBe(absent.Text);
        hidden.StructuredContent!.ToJsonString().ShouldBe(absent.StructuredContent!.ToJsonString());
    }

    [Fact]
    public async Task HiddenTool_WithStaleSchemaFingerprint_StillUsesUnknownToolEnvelope() {
        FrontComposerMcpCommandInvoker invoker = BuildInvoker(
            out RecordingCommandService service,
            services => {
                _ = services.AddScoped<IFrontComposerMcpAgentContextAccessor>(_ =>
                    new StaticAccessor(clientFingerprintHint: SchemaHintFor("stale-client")));
                _ = services.AddSingleton<IFrontComposerMcpTenantToolGate>(
                    new TenantBoundedContextGate(new Dictionary<string, string>(StringComparer.Ordinal) {
                        ["Billing"] = "tenant-a",
                        ["Catalog"] = "tenant-b",
                    }));
            });

        FrontComposerMcpResult hidden = await invoker.InvokeAsync(
            "Catalog.LabelProductCommand.Execute",
            Args("""{"Label":"Widget"}"""),
            TestContext.Current.CancellationToken);
        FrontComposerMcpResult absent = await invoker.InvokeAsync(
            "Catalog.GhostCommand.Execute",
            Args("""{"Label":"Widget"}"""),
            TestContext.Current.CancellationToken);

        hidden.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        absent.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        hidden.StructuredContent!.ToJsonString().ShouldNotContain("schema-mismatch");
        hidden.StructuredContent.ToJsonString().ShouldNotContain("HFC-SCHEMA-");
        hidden.StructuredContent.ToJsonString().ShouldNotContain("Catalog.LabelProductCommand.Execute");
        hidden.StructuredContent.Select(kvp => kvp.Key).Order(StringComparer.Ordinal)
            .ShouldBe(absent.StructuredContent!.Select(kvp => kvp.Key).Order(StringComparer.Ordinal));
        service.Dispatched.ShouldBeNull();
    }

    [Fact]
    public async Task PolicyHiddenTool_WithStaleSchemaFingerprint_DoesNotExposeSchemaDetails() {
        FrontComposerMcpCommandInvoker invoker = BuildInvoker(
            out RecordingCommandService service,
            services => {
                _ = services.AddScoped<IFrontComposerMcpAgentContextAccessor>(_ =>
                    new StaticAccessor(clientFingerprintHint: SchemaHintFor("stale-client")));
                _ = services.AddSingleton<IFrontComposerMcpCommandPolicyGate>(new DenyingPolicyGate());
            });

        FrontComposerMcpResult result = await invoker.InvokeAsync(
            "Billing.RestrictedCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);

        result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        string json = result.StructuredContent!.ToJsonString();
        json.ShouldNotContain("schema-mismatch");
        json.ShouldNotContain("HFC-SCHEMA-");
        json.ShouldNotContain("RestrictedPolicy");
        json.ShouldNotContain("Billing.RestrictedCommand.Execute");
        service.Dispatched.ShouldBeNull();
    }

    [Fact]
    public async Task CanonicalPolicyHiddenTool_ReturnsUnknownToolEnvelopeWithoutPolicyOrArguments() {
        FrontComposerMcpCommandInvoker invoker = BuildInvoker(
            out RecordingCommandService service,
            services => services.AddSingleton<IFrontComposerMcpCommandPolicyGate>(new DenyingPolicyGate()));

        FrontComposerMcpResult result = await invoker.InvokeAsync(
            "Billing.RestrictedCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        string json = result.StructuredContent!.ToJsonString();
        json.ShouldNotContain("Billing.RestrictedCommand.Execute");
        json.ShouldNotContain("RestrictedPolicy");
        json.ShouldNotContain("42");
        json.ShouldNotContain("tenant-a");
        json.ShouldNotContain("agent-a");
        service.Dispatched.ShouldBeNull();
    }

    [Fact]
    public async Task AllowedPolicy_ExecutesAfterAdmissionAndValidation() {
        FrontComposerMcpCommandInvoker invoker = BuildInvoker(
            out RecordingCommandService service,
            services => services.AddSingleton<IFrontComposerMcpCommandPolicyGate>(new AllowingPolicyGate()));

        FrontComposerMcpResult result = await invoker.InvokeAsync(
            "Billing.RestrictedCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
        _ = service.Dispatched.ShouldBeOfType<RestrictedCommand>();
    }

    [Fact]
    public async Task InvalidPrimitiveType_IsRejectedBeforeCommandConstruction() {
        FrontComposerMcpCommandInvoker invoker = BuildInvoker(out RecordingCommandService service);

        FrontComposerMcpResult result = await invoker.InvokeAsync(
            "Billing.PayInvoiceCommand.Execute",
            Args("""{"Amount":"not-a-number"}"""),
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.ValidationFailed);
        service.Dispatched.ShouldBeNull();
    }

    [Fact]
    public async Task UnknownTool_SanitizesControlCharactersAndTruncatesVisibleList() {
        FrontComposerMcpCommandInvoker invoker = BuildInvoker(
            out _,
            configureOptions: o => o.MaxVisibleToolListItems = 1);

        FrontComposerMcpResult result = await invoker.InvokeAsync(
            "Bad\u0001Name",
            null,
            TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        string json = result.StructuredContent!.ToJsonString();
        // Fail-closed parity (AC3): the requested name is never echoed into the envelope, so neither
        // the readable remainder nor the control character (raw or escaped) may appear. The requested
        // name is still sanitized internally on the resolution — covered by Story11_5ResolutionTests.
        json.ShouldNotContain("BadName");
        json.ShouldNotContain("");
        json.ShouldNotContain("\\u0001");
        json.ShouldContain("visible-list-truncated");
        result.StructuredContent!["visibleTools"]!.AsArray().Count.ShouldBe(1);
        json.ShouldNotContain("tenant-a");
        json.ShouldNotContain("agent-a");
    }

    [Fact]
    public async Task ContextSensitiveDescriptorText_IsHiddenFromVisibleCatalog() {
        FrontComposerMcpCommandInvoker invoker = BuildInvoker(
            out RecordingCommandService service,
            configureOptions: o => o.Manifests.Add(new McpManifest("frontcomposer.mcp.v1", [
                new McpCommandDescriptor(
                    "Billing.tenant-a.SecretCommand.Execute",
                    typeof(PayInvoiceCommand).FullName!,
                    "Billing",
                    "tenant-a secret",
                    "Do not show agent-a internals.",
                    null,
                    [new McpParameterDescriptor("Amount", "Int32", "number", true, false, "Amount", null, [], false)],
                    ["TenantId", "UserId", "MessageId"]),
            ], [])));

        FrontComposerMcpResult result = await invoker.InvokeAsync(
            "Billing.tenant-a.SecretCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);

        result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        string json = result.StructuredContent!.ToJsonString();
        json.ShouldNotContain("tenant-a secret");
        json.ShouldNotContain("agent-a internals");
        service.Dispatched.ShouldBeNull();
    }

    [Fact]
    public async Task FreshPolicySnapshot_PreventsReplayOfPreviouslyVisibleTool() {
        TogglePolicyGate gate = new(allowed: true);
        FrontComposerMcpCommandInvoker invoker = BuildInvoker(
            out RecordingCommandService service,
            services => services.AddSingleton<IFrontComposerMcpCommandPolicyGate>(gate));

        FrontComposerMcpResult first = await invoker.InvokeAsync(
            "Billing.RestrictedCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);

        first.IsError.ShouldBeFalse();
        gate.Allowed = false;

        FrontComposerMcpResult replay = await invoker.InvokeAsync(
            "Billing.RestrictedCommand.Execute",
            Args("""{"Amount":42}"""),
            TestContext.Current.CancellationToken);

        replay.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        service.DispatchCount.ShouldBe(1);
    }

    [Fact]
    public async Task BuildVisibleCatalogAsync_ListsGeneratedCommandTools_WithPerDescriptorSchemaInputs() {
        FrontComposerMcpToolAdmissionService admission = BuildAdmission(
            services => services.AddSingleton<IFrontComposerMcpCommandPolicyGate>(new AllowingPolicyGate()));

        McpVisibleToolCatalog catalog = await admission.BuildVisibleCatalogAsync(TestContext.Current.CancellationToken);

        catalog.Tools.Select(t => t.Name).ShouldBe([
            "Billing.PayInvoiceCommand.Execute",
            "Billing.RestrictedCommand.Execute",
            "Catalog.LabelProductCommand.Execute",
        ]);
        McpVisibleToolCatalogEntry entry = catalog.Tools.Single(t => t.Name == "Billing.PayInvoiceCommand.Execute");
        ModelContextProtocol.Protocol.Tool protocol = FrontComposerMcpProtocolMapper.ToProtocolTool(entry);
        protocol.InputSchema.GetProperty("additionalProperties").GetBoolean().ShouldBeFalse();
        JsonElement properties = protocol.InputSchema.GetProperty("properties");
        properties.TryGetProperty("Amount", out JsonElement amount).ShouldBeTrue();
        amount.GetProperty("type").GetString().ShouldBe("number");
        properties.TryGetProperty("TenantId", out _).ShouldBeFalse();
        properties.TryGetProperty("UserId", out _).ShouldBeFalse();
        properties.TryGetProperty("MessageId", out _).ShouldBeFalse();
        properties.TryGetProperty("CommandId", out _).ShouldBeFalse();
        properties.TryGetProperty("CorrelationId", out _).ShouldBeFalse();
        properties.TryGetProperty("UnsupportedPayload", out _).ShouldBeFalse();

        ModelContextProtocol.Protocol.Tool lifecycle = FrontComposerMcpProtocolMapper.ToLifecycleTool(new FrontComposerMcpOptions());
        lifecycle.Name.ShouldBe("frontcomposer.lifecycle.subscribe");
    }

    /// <summary>
    /// Verifies the AC12 unknown-tool rejection P95 latency budget after deterministic registry and JIT warm-up
    /// across visible, policy-hidden, and cross-tenant near-match query buckets without leaking hidden tool names.
    /// </summary>
    [Fact]
    public async Task UnknownToolRejection_P95_IsBelowOneHundredMilliseconds() {
        const double p95BudgetMs = 100.0;
        const int samplesPerBucket = 30;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        await using ServiceProvider provider = BuildMultiTenantBenchmarkFixture(
            out FrontComposerMcpCommandInvoker invoker,
            out FrontComposerMcpDescriptorRegistry registry,
            out FrontComposerMcpToolAdmissionService admission,
            out RecordingCommandService service,
            out StaticAccessor accessor);

        string absentBaselineJson = await WarmUpBenchmarkFixtureAsync(
            invoker,
            registry,
            admission,
            service,
            accessor,
            cancellationToken);

        List<double> visibleElapsedMs = new(samplesPerBucket);
        List<double> policyHiddenElapsedMs = new(samplesPerBucket);
        List<double> crossTenantElapsedMs = new(samplesPerBucket);

        for (int i = 0; i < samplesPerBucket; i++) {
            string visibleQuery = (i % 3) switch {
                0 => $"Visible.OrderActon{i:D3}.Execute",
                1 => $"visible-orderaction{i:D3}-execute",
                _ => $"Visible.OrderAction{i:D3}.Execut",
            };
            long visibleStartedAt = Stopwatch.GetTimestamp();
            FrontComposerMcpResult visibleResult = await invoker.InvokeAsync(visibleQuery, null, cancellationToken);
            visibleElapsedMs.Add(Stopwatch.GetElapsedTime(visibleStartedAt).TotalMilliseconds);

            visibleResult.IsError.ShouldBeTrue();
            visibleResult.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
            visibleResult.StructuredContent!["requestedToolName"].ShouldBeNull();
            visibleResult.StructuredContent["suggestion"]!.GetValue<string>().ShouldBe($"Visible.OrderAction{i:D3}.Execute");

            string policyHiddenQuery = (i % 3) switch {
                0 => $"Restricted.SecretAction{i:D3}.Execute",
                1 => $"Restricted.SecretActon{i:D3}.Execute",
                _ => $"restricted-secretaction{i:D3}-execute",
            };
            long policyHiddenStartedAt = Stopwatch.GetTimestamp();
            FrontComposerMcpResult policyHiddenResult = await invoker.InvokeAsync(policyHiddenQuery, null, cancellationToken);
            policyHiddenElapsedMs.Add(Stopwatch.GetElapsedTime(policyHiddenStartedAt).TotalMilliseconds);

            AssertHiddenUnknownParity(policyHiddenResult, absentBaselineJson);

            string crossTenantQuery = (i % 3) switch {
                0 => $"ForeignTenant.PartnerAction{i:D3}.Execute",
                1 => $"ForeignTenant.PartnerActon{i:D3}.Execute",
                _ => $"foreigntenant-partneraction{i:D3}-execute",
            };
            long crossTenantStartedAt = Stopwatch.GetTimestamp();
            FrontComposerMcpResult crossTenantResult = await invoker.InvokeAsync(crossTenantQuery, null, cancellationToken);
            crossTenantElapsedMs.Add(Stopwatch.GetElapsedTime(crossTenantStartedAt).TotalMilliseconds);

            AssertHiddenUnknownParity(crossTenantResult, absentBaselineJson);
        }

        service.Dispatched.ShouldBeNull();
        service.DispatchCount.ShouldBe(0);

        ComputeP95(visibleElapsedMs).ShouldBeLessThan(p95BudgetMs);
        ComputeP95(policyHiddenElapsedMs).ShouldBeLessThan(p95BudgetMs);
        ComputeP95(crossTenantElapsedMs).ShouldBeLessThan(p95BudgetMs);
        ComputeP95([.. visibleElapsedMs, .. policyHiddenElapsedMs, .. crossTenantElapsedMs]).ShouldBeLessThan(p95BudgetMs);
    }

    /// <summary>
    /// Verifies that exact and near-match queries against policy-hidden and cross-tenant tools (including
    /// descriptors within edit distance of a visible tool) never leak hidden names and produce envelopes
    /// structurally and content-wise identical to absent probes.
    /// </summary>
    [Fact]
    public async Task HiddenAndCrossTenantNearMatchesPreserveUnknownEnvelopeParityWithoutLeakageAsync() {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        McpManifest shadowManifest = new("frontcomposer.mcp.v1", [
            new McpCommandDescriptor(
                "Billing.PayInvoiceCommandAdmin.Execute",
                typeof(RestrictedCommand).FullName!,
                "Billing",
                "Pay invoice admin",
                "Policy-restricted invoice command.",
                "RestrictedPolicy",
                [new McpParameterDescriptor("Amount", "Int32", "number", true, false, "Amount", null, [], false)],
                ["TenantId", "UserId", "MessageId"]),
            new McpCommandDescriptor(
                "Billing.PayInvoiceCommandPeer.Execute",
                typeof(PayInvoiceCommand).FullName!,
                "ForeignTenant",
                "Pay invoice peer",
                "Cross-tenant invoice command.",
                null,
                [new McpParameterDescriptor("Amount", "Int32", "number", true, false, "Amount", null, [], false)],
                ["TenantId", "UserId", "MessageId"]),
        ], []);

        await using ServiceProvider provider = BuildMultiTenantBenchmarkFixture(
            out FrontComposerMcpCommandInvoker invoker,
            out _,
            out FrontComposerMcpToolAdmissionService admission,
            out RecordingCommandService service,
            out StaticAccessor accessor,
            extraManifest: shadowManifest);

        accessor.TenantId = "tenant-b";
        McpVisibleToolCatalog tenantBCatalog = await admission.BuildVisibleCatalogAsync(cancellationToken);
        string[] tenantBToolNames = [.. tenantBCatalog.Tools.Select(t => t.Name)];
        tenantBToolNames.ShouldContain("Billing.PayInvoiceCommandPeer.Execute");
        tenantBToolNames.ShouldContain("ForeignTenant.PartnerAction000.Execute");
        tenantBToolNames.ShouldNotContain("Billing.PayInvoiceCommand.Execute");
        tenantBToolNames.ShouldNotContain("Billing.PayInvoiceCommandAdmin.Execute");

        accessor.TenantId = "tenant-a";
        McpVisibleToolCatalog tenantACatalog = await admission.BuildVisibleCatalogAsync(cancellationToken);
        string[] tenantAToolNames = [.. tenantACatalog.Tools.Select(t => t.Name)];
        tenantAToolNames.ShouldContain("Billing.PayInvoiceCommand.Execute");
        tenantAToolNames.ShouldContain("Visible.OrderAction000.Execute");
        tenantAToolNames.ShouldNotContain("Billing.PayInvoiceCommandAdmin.Execute");
        tenantAToolNames.ShouldNotContain("Billing.PayInvoiceCommandPeer.Execute");
        tenantAToolNames.ShouldNotContain("Restricted.SecretAction007.Execute");
        tenantAToolNames.ShouldNotContain("ForeignTenant.PartnerAction007.Execute");

        FrontComposerMcpResult farAbsent = await invoker.InvokeAsync("Absent.NeverRegistered007.Execute", null, cancellationToken);
        farAbsent.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        string farAbsentJson = farAbsent.StructuredContent!.ToJsonString();

        string[] farHiddenProbes = [
            "Restricted.SecretAction007.Execute",
            "Restricted.SecretActon007.Execute",
            "restricted-secretaction007-execute",
            "ForeignTenant.PartnerAction007.Execute",
            "ForeignTenant.PartnerActon007.Execute",
            "foreigntenant-partneraction007-execute",
        ];

        foreach (string probe in farHiddenProbes) {
            FrontComposerMcpResult result = await invoker.InvokeAsync(probe, null, cancellationToken);
            AssertHiddenUnknownParity(result, farAbsentJson);
        }

        FrontComposerMcpResult closeAbsent = await invoker.InvokeAsync("Billing.PayInvoiceCommandGhost.Execute", null, cancellationToken);
        closeAbsent.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        closeAbsent.StructuredContent!["suggestion"]!.GetValue<string>().ShouldBe("Billing.PayInvoiceCommand.Execute");
        string closeAbsentJson = closeAbsent.StructuredContent.ToJsonString();

        string[] closeHiddenProbes = [
            "Billing.PayInvoiceCommandAdmin.Execute",
            "billing-payinvoicecommandadmin-execute",
            "Billing.PayInvoiceCommandPeer.Execute",
            "billing-payinvoicecommandpeer-execute",
        ];

        foreach (string probe in closeHiddenProbes) {
            FrontComposerMcpResult result = await invoker.InvokeAsync(probe, null, cancellationToken);
            result.IsError.ShouldBeTrue();
            result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
            result.Text.ShouldBe("Request failed.");
            result.StructuredContent!["requestedToolName"].ShouldBeNull();
            result.StructuredContent["suggestion"]!.GetValue<string>().ShouldBe("Billing.PayInvoiceCommand.Execute");

            string json = result.StructuredContent.ToJsonString();
            json.ShouldBe(closeAbsentJson);
            json.ShouldNotContain("PayInvoiceCommandAdmin");
            json.ShouldNotContain("PayInvoiceCommandPeer");
            json.ShouldNotContain("RestrictedPolicy");
            json.ShouldNotContain("ForeignTenant");
            json.ShouldNotContain("tenant-a");
            json.ShouldNotContain("tenant-b");
            json.ShouldNotContain("agent-a");
        }

        service.Dispatched.ShouldBeNull();
        service.DispatchCount.ShouldBe(0);
    }

    private static FrontComposerMcpCommandInvoker BuildInvoker(
        out RecordingCommandService service,
        Action<IServiceCollection>? configureServices = null,
        Action<FrontComposerMcpOptions>? configureOptions = null) {
        service = new RecordingCommandService();
        ServiceCollection sc = new();
        _ = sc.AddSingleton<ICommandService>(service);
        _ = sc.AddSingleton<IUlidFactory, FixedUlidFactory>();
        _ = sc.Configure<FrontComposerMcpOptions>(o => {
            o.Manifests.Add(Manifest());
            configureOptions?.Invoke(o);
        });
        _ = sc.AddSingleton<FrontComposerMcpDescriptorRegistry>();
        _ = sc.AddSingleton<FrontComposerMcpToolAdmissionService>();
        _ = sc.AddSingleton<IFrontComposerMcpTenantToolGate, AllowAllMcpTenantToolGate>();
        _ = sc.AddSingleton<IFrontComposerMcpResourceVisibilityGate, AllowAllResourceVisibilityGate>();
        _ = sc.AddSingleton(typeof(Microsoft.Extensions.Logging.ILogger<>), typeof(NullLogger<>));
        _ = sc.AddScoped<IFrontComposerMcpAgentContextAccessor>(_ => new StaticAccessor());
        configureServices?.Invoke(sc);
        ServiceProvider provider = sc.BuildServiceProvider();
        return ActivatorUtilities.CreateInstance<FrontComposerMcpCommandInvoker>(provider);
    }

    private static FrontComposerMcpToolAdmissionService BuildAdmission(Action<IServiceCollection>? configureServices = null) {
        ServiceCollection sc = new();
        _ = sc.Configure<FrontComposerMcpOptions>(o => o.Manifests.Add(Manifest()));
        _ = sc.AddSingleton<FrontComposerMcpDescriptorRegistry>();
        _ = sc.AddSingleton<FrontComposerMcpToolAdmissionService>();
        _ = sc.AddSingleton<IFrontComposerMcpTenantToolGate, AllowAllMcpTenantToolGate>();
        _ = sc.AddSingleton<IFrontComposerMcpResourceVisibilityGate, AllowAllResourceVisibilityGate>();
        _ = sc.AddSingleton(typeof(Microsoft.Extensions.Logging.ILogger<>), typeof(NullLogger<>));
        _ = sc.AddScoped<IFrontComposerMcpAgentContextAccessor>(_ => new StaticAccessor());
        configureServices?.Invoke(sc);
        ServiceProvider provider = sc.BuildServiceProvider();
        return provider.GetRequiredService<FrontComposerMcpToolAdmissionService>();
    }

    private static Dictionary<string, JsonElement> Args(string json)
        => JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json)!;

    private static SchemaFingerprint SchemaHintFor(string scenario)
        => new(SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1, scenario.PadRight(64, 'x')[..64]);

    private static McpManifest Manifest()
        => new("frontcomposer.mcp.v1", [
            new McpCommandDescriptor(
                "Billing.PayInvoiceCommand.Execute",
                typeof(PayInvoiceCommand).FullName!,
                "Billing",
                "Pay invoice",
                "Pay invoice.",
                null,
                [
                    new McpParameterDescriptor("Amount", "Int32", "number", true, false, "Amount", null, [], false),
                    new McpParameterDescriptor("UnsupportedPayload", "Object", "object", false, true, "Unsupported payload", null, [], true),
                ],
                ["TenantId", "UserId", "MessageId", "CommandId", "CorrelationId"]),
            new McpCommandDescriptor(
                "Billing.RestrictedCommand.Execute",
                typeof(RestrictedCommand).FullName!,
                "Billing",
                "Restricted command",
                "Runs a restricted command.",
                "RestrictedPolicy",
                [new McpParameterDescriptor("Amount", "Int32", "number", true, false, "Amount", null, [], false)],
                ["TenantId", "UserId", "MessageId"]),
            new McpCommandDescriptor(
                "Catalog.LabelProductCommand.Execute",
                typeof(LabelProductCommand).FullName!,
                "Catalog",
                "Label product",
                "Labels a product.",
                null,
                [new McpParameterDescriptor("Label", "String", "string", true, false, "Label", null, [], false)],
                ["TenantId", "UserId", "MessageId"]),
        ], []);

    private static ServiceProvider BuildMultiTenantBenchmarkFixture(
        out FrontComposerMcpCommandInvoker invoker,
        out FrontComposerMcpDescriptorRegistry registry,
        out FrontComposerMcpToolAdmissionService admission,
        out RecordingCommandService service,
        out StaticAccessor accessor,
        McpManifest? extraManifest = null) {
        service = new RecordingCommandService();
        accessor = new StaticAccessor(tenantId: "tenant-a");
        StaticAccessor capturedAccessor = accessor;
        ServiceCollection sc = new();
        _ = sc.AddSingleton<ICommandService>(service);
        _ = sc.AddSingleton<IUlidFactory, FixedUlidFactory>();
        _ = sc.Configure<FrontComposerMcpOptions>(o => {
            o.Manifests.Add(Manifest());
            o.Manifests.Add(MultiTenantBenchmarkManifest(visibleCount: 49, policyHiddenCount: 50, crossTenantCount: 50));
            if (extraManifest is not null) {
                o.Manifests.Add(extraManifest);
            }
        });
        _ = sc.AddSingleton<FrontComposerMcpDescriptorRegistry>();
        _ = sc.AddSingleton<FrontComposerMcpToolAdmissionService>();
        _ = sc.AddSingleton<IFrontComposerMcpTenantToolGate>(
            new TenantBoundedContextGate(new Dictionary<string, string>(StringComparer.Ordinal) {
                ["Billing"] = "tenant-a",
                ["Visible"] = "tenant-a",
                ["Catalog"] = "tenant-b",
                ["ForeignTenant"] = "tenant-b",
            }));
        _ = sc.AddSingleton<IFrontComposerMcpCommandPolicyGate>(new DenyingPolicyGate());
        _ = sc.AddSingleton<IFrontComposerMcpResourceVisibilityGate, AllowAllResourceVisibilityGate>();
        _ = sc.AddSingleton(typeof(Microsoft.Extensions.Logging.ILogger<>), typeof(NullLogger<>));
        _ = sc.AddScoped<IFrontComposerMcpAgentContextAccessor>(_ => capturedAccessor);

        ServiceProvider provider = sc.BuildServiceProvider();
        registry = provider.GetRequiredService<FrontComposerMcpDescriptorRegistry>();
        admission = provider.GetRequiredService<FrontComposerMcpToolAdmissionService>();
        invoker = ActivatorUtilities.CreateInstance<FrontComposerMcpCommandInvoker>(provider);
        return provider;
    }

    private static async Task<string> WarmUpBenchmarkFixtureAsync(
        FrontComposerMcpCommandInvoker invoker,
        FrontComposerMcpDescriptorRegistry registry,
        FrontComposerMcpToolAdmissionService admission,
        RecordingCommandService service,
        StaticAccessor accessor,
        CancellationToken cancellationToken) {
        // Hydrate registry normalization map and prove multi-tenant catalog isolation before timing starts.
        registry.Commands.Count.ShouldBe(152);
        registry.GetNormalizedName(registry.Commands[0]).ShouldNotBeEmpty();

        accessor.TenantId = "tenant-b";
        McpVisibleToolCatalog tenantBCatalog = await admission.BuildVisibleCatalogAsync(cancellationToken).ConfigureAwait(false);
        string[] tenantBToolNames = [.. tenantBCatalog.Tools.Select(t => t.Name)];
        tenantBToolNames.ShouldContain("Catalog.LabelProductCommand.Execute");
        tenantBToolNames.ShouldContain("ForeignTenant.PartnerAction000.Execute");
        tenantBToolNames.ShouldNotContain("Visible.OrderAction000.Execute");
        tenantBToolNames.ShouldNotContain("Restricted.SecretAction000.Execute");

        accessor.TenantId = "tenant-a";
        McpVisibleToolCatalog tenantACatalog = await admission.BuildVisibleCatalogAsync(cancellationToken).ConfigureAwait(false);
        tenantACatalog.IsTruncated.ShouldBeFalse();
        tenantACatalog.Tools.Count.ShouldBe(50);
        string[] tenantAToolNames = [.. tenantACatalog.Tools.Select(t => t.Name)];
        tenantAToolNames.ShouldContain("Billing.PayInvoiceCommand.Execute");
        tenantAToolNames.ShouldContain("Visible.OrderAction000.Execute");
        tenantAToolNames.ShouldNotContain("Restricted.SecretAction000.Execute");
        tenantAToolNames.ShouldNotContain("ForeignTenant.PartnerAction000.Execute");

        // Deterministic JIT and path warm-up across visible, policy-hidden, cross-tenant, and absent queries.
        string[] warmUpQueries = [
            "Visible.OrderActon000.Execute",
            "Restricted.SecretAction000.Execute",
            "Restricted.SecretActon000.Execute",
            "ForeignTenant.PartnerAction000.Execute",
            "ForeignTenant.PartnerActon000.Execute",
            "Absent.NeverRegistered000.Execute",
        ];

        FrontComposerMcpResult? absentBaseline = null;
        for (int pass = 0; pass < 3; pass++) {
            foreach (string query in warmUpQueries) {
                FrontComposerMcpResult warmUpResult = await invoker.InvokeAsync(query, null, cancellationToken).ConfigureAwait(false);
                warmUpResult.IsError.ShouldBeTrue();
                warmUpResult.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
                if (string.Equals(query, "Absent.NeverRegistered000.Execute", StringComparison.Ordinal)) {
                    absentBaseline = warmUpResult;
                }
            }
        }

        service.Dispatched.ShouldBeNull();
        service.DispatchCount.ShouldBe(0);
        _ = absentBaseline.ShouldNotBeNull();
        absentBaseline!.StructuredContent!["requestedToolName"].ShouldBeNull();
        absentBaseline.StructuredContent["suggestion"].ShouldBeNull();
        absentBaseline.StructuredContent["visibleTools"]!.AsArray().Count.ShouldBe(50);
        return absentBaseline.StructuredContent.ToJsonString();
    }

    private static void AssertHiddenUnknownParity(FrontComposerMcpResult result, string absentBaselineJson) {
        result.IsError.ShouldBeTrue();
        result.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        result.Text.ShouldBe("Request failed.");
        _ = result.StructuredContent.ShouldNotBeNull();
        result.StructuredContent!["requestedToolName"].ShouldBeNull();
        result.StructuredContent["suggestion"].ShouldBeNull();

        string json = result.StructuredContent.ToJsonString();
        json.ShouldBe(absentBaselineJson);
        json.ShouldNotContain("Restricted.");
        json.ShouldNotContain("SecretAction");
        json.ShouldNotContain("RestrictedPolicy");
        json.ShouldNotContain("ForeignTenant.");
        json.ShouldNotContain("PartnerAction");
        json.ShouldNotContain("Catalog.LabelProductCommand.Execute");
        json.ShouldNotContain("tenant-a");
        json.ShouldNotContain("tenant-b");
        json.ShouldNotContain("agent-a");
    }

    private static double ComputeP95(List<double> samples) {
        samples.Count.ShouldBeGreaterThan(0);
        double[] ordered = [.. samples.Order()];
        int index = Math.Clamp((int)Math.Ceiling(ordered.Length * 0.95) - 1, 0, ordered.Length - 1);
        return ordered[index];
    }

    private static McpManifest MultiTenantBenchmarkManifest(int visibleCount, int policyHiddenCount, int crossTenantCount) {
        List<McpCommandDescriptor> commands = new(visibleCount + policyHiddenCount + crossTenantCount);

        for (int i = 0; i < visibleCount; i++) {
            commands.Add(new McpCommandDescriptor(
                $"Visible.OrderAction{i:D3}.Execute",
                typeof(PayInvoiceCommand).FullName!,
                "Visible",
                $"Visible order action {i:D3}",
                "Visible benchmark test tool.",
                null,
                [new McpParameterDescriptor("Amount", "Int32", "number", true, false, "Amount", null, [], false)],
                ["TenantId", "UserId", "MessageId"]));
        }

        for (int i = 0; i < policyHiddenCount; i++) {
            commands.Add(new McpCommandDescriptor(
                $"Restricted.SecretAction{i:D3}.Execute",
                typeof(RestrictedCommand).FullName!,
                "Visible",
                $"Restricted secret action {i:D3}",
                "Policy-hidden benchmark test tool.",
                "RestrictedPolicy",
                [new McpParameterDescriptor("Amount", "Int32", "number", true, false, "Amount", null, [], false)],
                ["TenantId", "UserId", "MessageId"]));
        }

        for (int i = 0; i < crossTenantCount; i++) {
            commands.Add(new McpCommandDescriptor(
                $"ForeignTenant.PartnerAction{i:D3}.Execute",
                typeof(LabelProductCommand).FullName!,
                "ForeignTenant",
                $"Foreign tenant partner action {i:D3}",
                "Cross-tenant benchmark test tool.",
                null,
                [new McpParameterDescriptor("Label", "String", "string", true, false, "Label", null, [], false)],
                ["TenantId", "UserId", "MessageId"]));
        }

        return new McpManifest("frontcomposer.mcp.v1", commands, []);
    }

    public sealed class PayInvoiceCommand {
        public string MessageId { get; set; } = "";
        public string TenantId { get; set; } = "";
        public string UserId { get; set; } = "";
        public int Amount { get; set; }
    }

    public sealed class RestrictedCommand {
        public string MessageId { get; set; } = "";
        public string TenantId { get; set; } = "";
        public string UserId { get; set; } = "";
        public int Amount { get; set; }
    }

    public sealed class LabelProductCommand {
        public string MessageId { get; set; } = "";
        public string TenantId { get; set; } = "";
        public string UserId { get; set; } = "";
        public string Label { get; set; } = "";
    }

    private sealed class RecordingCommandService : ICommandService {
        public object? Dispatched { get; private set; }
        public int DispatchCount { get; private set; }

        public Task<CommandResult> DispatchAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default)
            where TCommand : class {
            Dispatched = command;
            DispatchCount++;
            return Task.FromResult(new CommandResult(
                "01JZ0R5K9N8W4Y7V3Q2P6C1A0C",
                "Accepted",
                "01JZ0R5K9N8W4Y7V3Q2P6C1A0D"));
        }
    }

    private sealed class StaticAccessor(
        SchemaFingerprint? clientFingerprintHint = null,
        string tenantId = "tenant-a") : IFrontComposerMcpAgentContextAccessor {
        public string TenantId { get; set; } = tenantId;

        public FrontComposerMcpAgentContext GetContext()
            => new(TenantId, "agent-a", new ClaimsPrincipal(new ClaimsIdentity("test")));

        public SchemaFingerprint? ClientFingerprintHint => clientFingerprintHint;
    }

    private sealed class FixedUlidFactory : IUlidFactory {
        private int _next;

        public string NewUlid() {
            int value = Interlocked.Increment(ref _next);
            return value switch {
                1 => "01JZ0R5K9N8W4Y7V3Q2P6C1A0C",
                2 => "01JZ0R5K9N8W4Y7V3Q2P6C1A0D",
                _ => "01JZ0R5K9N8W4Y7V3Q2P6C1A0E",
            };
        }
    }

    private sealed class AllowingPolicyGate : IFrontComposerMcpCommandPolicyGate {
        public ValueTask<bool> EvaluateAsync(string policyName, FrontComposerMcpAgentContext context, CancellationToken cancellationToken)
            => ValueTask.FromResult(true);
    }

    private sealed class DenyingPolicyGate : IFrontComposerMcpCommandPolicyGate {
        public ValueTask<bool> EvaluateAsync(string policyName, FrontComposerMcpAgentContext context, CancellationToken cancellationToken)
            => ValueTask.FromResult(false);
    }

    private sealed class TogglePolicyGate(bool allowed) : IFrontComposerMcpCommandPolicyGate {
        public bool Allowed { get; set; } = allowed;

        public ValueTask<bool> EvaluateAsync(string policyName, FrontComposerMcpAgentContext context, CancellationToken cancellationToken)
            => ValueTask.FromResult(Allowed);
    }

    private sealed class TenantBoundedContextGate(IReadOnlyDictionary<string, string> tenants) : IFrontComposerMcpTenantToolGate {
        public ValueTask<bool> IsVisibleAsync(
            McpCommandDescriptor descriptor,
            FrontComposerMcpAgentContext context,
            CancellationToken cancellationToken)
            => ValueTask.FromResult(
                tenants.TryGetValue(descriptor.BoundedContext, out string? tenant)
                && string.Equals(tenant, context.TenantId, StringComparison.Ordinal));
    }
}
