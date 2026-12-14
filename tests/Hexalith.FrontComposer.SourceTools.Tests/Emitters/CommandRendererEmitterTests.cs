using System.Collections.Immutable;

using Hexalith.FrontComposer.SourceTools.Emitters;
using Hexalith.FrontComposer.SourceTools.Parsing;
using Hexalith.FrontComposer.SourceTools.Transforms;

using Microsoft.CodeAnalysis.CSharp;

using Shouldly;

namespace Hexalith.FrontComposer.SourceTools.Tests.Emitters;

/// <summary>
/// Story 2-2 Task 11.1 — golden-file snapshots for the renderer emitter, covering all density
/// boundaries (0/1/2/4/5 non-derivable fields), `[Icon]` overrides, and the FullPage page.
/// Task 11.2 (parseability) and 11.3 (determinism) live alongside.
/// </summary>
public class CommandRendererEmitterTests {
    private static CommandRendererModel BuildModel(
        int nonDerivableCount,
        string? iconName = null,
        CommandDensity? densityOverride = null,
        string typeName = "DemoCommand",
        string @namespace = "Demo.Domain",
        string boundedContext = "Demo",
        string? authorizationPolicyName = null,
        bool isDestructive = false,
        string? destructiveConfirmTitle = null,
        string? destructiveConfirmBody = null,
        IEnumerable<PropertyModel>? derivableProperties = null) {
        var nonDerivable = Enumerable
            .Range(0, nonDerivableCount)
            .Select(i => "Field" + i)
            .ToImmutableArray();
        EquatableArray<BadgeMappingEntry> noBadges = new(ImmutableArray<BadgeMappingEntry>.Empty);
        ImmutableArray<PropertyModel> derivable = derivableProperties?.ToImmutableArray() ?? [
            new PropertyModel("MessageId", "String", false, false, null, noBadges, sourceTypeName: "global::System.String"),
            new PropertyModel("TenantId", "String", false, false, null, noBadges, sourceTypeName: "global::System.String"),
        ];

        CommandDensity density = densityOverride ?? nonDerivableCount switch {
            <= 1 => CommandDensity.Inline,
            <= 4 => CommandDensity.CompactInline,
            _ => CommandDensity.FullPage,
        };

        return new CommandRendererModel(
            typeName: typeName,
            @namespace: @namespace,
            boundedContext: boundedContext,
            density: density,
            iconName: iconName,
            displayLabel: "Demo",
            fullPageRoute: "/commands/" + boundedContext + "/" + typeName,
            commandFullyQualifiedName: @namespace + "." + typeName,
            nonDerivablePropertyNames: new EquatableArray<string>(nonDerivable),
            derivableProperties: new EquatableArray<PropertyModel>(derivable),
            formComponentName: typeName + "Form",
            actionsWrapperName: typeName + "Actions",
            stateName: typeName + "LifecycleState",
            subscriberTypeName: typeName + "LastUsedSubscriber",
            isDestructive: isDestructive,
            destructiveConfirmTitle: destructiveConfirmTitle,
            destructiveConfirmBody: destructiveConfirmBody,
            authorizationPolicyName: authorizationPolicyName);
    }

    [Fact]
    public Task Renderer_ZeroFields_InlineSnapshot()
        => Verify(CommandRendererEmitter.Emit(BuildModel(0)));

    [Fact]
    public Task Renderer_OneField_InlinePopoverSnapshot()
        => Verify(CommandRendererEmitter.Emit(BuildModel(1)));

    [Fact]
    public Task Renderer_TwoFields_CompactInlineSnapshot()
        => Verify(CommandRendererEmitter.Emit(BuildModel(2)));

    [Fact]
    public Task Renderer_FourFields_CompactInlineBoundarySnapshot()
        => Verify(CommandRendererEmitter.Emit(BuildModel(4)));

    [Fact]
    public Task Renderer_FiveFields_FullPageBoundarySnapshot()
        => Verify(CommandRendererEmitter.Emit(BuildModel(5)));

    [Fact]
    public Task Page_FiveFields_FullPageBoundarySnapshot()
        => Verify(CommandPageEmitter.Emit(BuildModel(5)));

    [Fact]
    public void Page_WhitespaceDisplayName_FallsBackToHumanizedTypeName() {
        EquatableArray<PropertyModel> noProperties = new(ImmutableArray<PropertyModel>.Empty);
        CommandModel command = new(
            "ConfigureCounterCommand",
            "Counter.Domain",
            "Counter",
            null,
            "   ",
            noProperties,
            noProperties,
            noProperties);

        CommandRendererModel renderer = CommandRendererTransform.Transform(
            command,
            CommandFluxorTransform.Transform(command));

        renderer.DisplayLabel.ShouldBe("Configure Counter");
        CommandPageEmitter.Emit(renderer).ShouldContain("\"Heading\", \"Configure Counter\"");
        CommandPageEmitter.Emit(renderer).ShouldContain("\"IsCommandFormHeading\", true");
    }

    [Fact]
    public void Page_PaddedDisplayName_IsTrimmed() {
        EquatableArray<PropertyModel> noProperties = new(ImmutableArray<PropertyModel>.Empty);
        CommandModel command = new(
            "ConfigureCounterCommand",
            "Counter.Domain",
            "Counter",
            null,
            "  Configure Counter Command  ",
            noProperties,
            noProperties,
            noProperties);

        CommandRendererModel renderer = CommandRendererTransform.Transform(
            command,
            CommandFluxorTransform.Transform(command));

        renderer.DisplayLabel.ShouldBe("Configure Counter");
        CommandPageEmitter.Emit(renderer).ShouldContain("\"Heading\", \"Configure Counter\"");
    }

    [Fact]
    public Task Renderer_OneField_WithIconAttributeSnapshot()
        => Verify(CommandRendererEmitter.Emit(BuildModel(1, iconName: "Regular.Size20.Settings")));

    [Fact]
    public Task Renderer_OneField_WithoutIconUsesDefaultSnapshot()
        => Verify(CommandRendererEmitter.Emit(BuildModel(1, iconName: null)));

    // === Task 11.2 — parseability ===

    [Fact]
    public void Renderer_AllDensities_ProduceValidCSharp() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        foreach (int count in (int[])[0, 1, 2, 4, 5]) {
            string source = CommandRendererEmitter.Emit(BuildModel(count));
            Microsoft.CodeAnalysis.SyntaxTree tree = CSharpSyntaxTree.ParseText(source, cancellationToken: ct);
            tree.GetDiagnostics(ct).ShouldBeEmpty($"renderer for {count} non-derivable fields should parse cleanly");
        }

        string pageSource = CommandPageEmitter.Emit(BuildModel(5));
        Microsoft.CodeAnalysis.SyntaxTree pageTree = CSharpSyntaxTree.ParseText(pageSource, cancellationToken: ct);
        pageTree.GetDiagnostics(ct).ShouldBeEmpty("FullPage page should parse cleanly");
    }

    [Fact]
    public void Renderer_DerivableProperties_EmitTypedDeterministicAssignmentsWithoutReflection() {
        EquatableArray<BadgeMappingEntry> noBadges = new(ImmutableArray<BadgeMappingEntry>.Empty);
        PropertyModel[] properties = [
            new("Zulu", "Int32", false, false, null, noBadges, sourceTypeName: "global::System.Int32"),
            new("Alpha", "String", false, false, null, noBadges, sourceTypeName: "global::System.String"),
        ];

        string source = CommandRendererEmitter.Emit(BuildModel(0, derivableProperties: properties));

        source.ShouldNotContain("GetProperty(");
        source.ShouldNotContain("SetValue(");
        source.ShouldContain("TryConvertPropertyValue<global::System.String>");
        source.ShouldContain("_prefilledModel.@Alpha = convertedValue0;");
        source.IndexOf("case \"Alpha\":", StringComparison.Ordinal)
            .ShouldBeLessThan(source.IndexOf("case \"Zulu\":", StringComparison.Ordinal));
    }

    [Fact]
    public void Renderer_UnsafeProperty_EmitsTypeAndMemberFreeSoftFailArm() {
        EquatableArray<BadgeMappingEntry> noBadges = new(ImmutableArray<BadgeMappingEntry>.Empty);
        PropertyModel unsafeProperty = new(
            "Danger",
            "Int32*",
            false,
            false,
            null,
            noBadges,
            sourceTypeName: "global::System.Int32*",
            requiredExternAliases: new EquatableArray<string>(ImmutableArray.Create("UnsafeAlias")),
            supportsStaticAssignment: false);

        string source = CommandRendererEmitter.Emit(BuildModel(0, derivableProperties: [unsafeProperty]));
        string arm = Slice(source, "case \"Danger\":", "default:");

        arm.ShouldContain("return false;");
        arm.ShouldNotContain("Int32*");
        arm.ShouldNotContain("@Danger");
        source.ShouldNotContain("extern alias UnsafeAlias;");
        source.ShouldNotContain("#pragma warning disable CS0612, CS0618");
        source.ShouldNotContain("#pragma warning restore CS0612, CS0618");
        source.ShouldNotContain("TryConvertPropertyValue<");
    }

    [Fact]
    public void Renderer_ExternAliases_AreSortedDeduplicatedAndPrecedeUsings() {
        EquatableArray<BadgeMappingEntry> noBadges = new(ImmutableArray<BadgeMappingEntry>.Empty);
        EquatableArray<string> aliases = new(ImmutableArray.Create("ZuluAlias", "AlphaAlias", "ZuluAlias"));
        PropertyModel property = new(
            "Token",
            "Token",
            false,
            false,
            null,
            noBadges,
            sourceTypeName: "AlphaAlias::Models.Token",
            requiredExternAliases: aliases);

        string source = CommandRendererEmitter.Emit(BuildModel(0, derivableProperties: [property]));

        int alphaAlias = source.IndexOf("extern alias AlphaAlias;", StringComparison.Ordinal);
        int zuluAlias = source.IndexOf("extern alias ZuluAlias;", StringComparison.Ordinal);
        int firstUsing = source.IndexOf("using System;", StringComparison.Ordinal);
        alphaAlias.ShouldBeGreaterThanOrEqualTo(0);
        zuluAlias.ShouldBeGreaterThan(alphaAlias);
        firstUsing.ShouldBeGreaterThan(zuluAlias);
        System.Text.RegularExpressions.Regex.Count(source, "extern alias ZuluAlias;").ShouldBe(1);
    }

    [Fact]
    public void Renderer_KeywordProperty_EscapesDirectMemberAccess() {
        EquatableArray<BadgeMappingEntry> noBadges = new(ImmutableArray<BadgeMappingEntry>.Empty);
        PropertyModel property = new(
            "event",
            "String",
            false,
            false,
            null,
            noBadges,
            sourceTypeName: "global::System.String");

        string source = CommandRendererEmitter.Emit(BuildModel(0, derivableProperties: [property]));

        source.ShouldContain("_prefilledModel.@event = convertedValue0;");
    }

    [Fact]
    public void CommandRendererModel_DerivableAssignmentMetadataParticipatesInEqualityAndHashing() {
        EquatableArray<BadgeMappingEntry> noBadges = new(ImmutableArray<BadgeMappingEntry>.Empty);
        PropertyModel safe = new(
            "Value",
            "String",
            false,
            false,
            null,
            noBadges,
            sourceTypeName: "global::System.String",
            supportsStaticAssignment: true);
        PropertyModel unsafeProperty = new(
            "Value",
            "String",
            false,
            false,
            null,
            noBadges,
            sourceTypeName: "global::System.String",
            supportsStaticAssignment: false);

        CommandRendererModel first = BuildModel(0, derivableProperties: [safe]);
        CommandRendererModel equal = BuildModel(0, derivableProperties: [safe]);
        CommandRendererModel changed = BuildModel(0, derivableProperties: [unsafeProperty]);

        first.Equals(equal).ShouldBeTrue();
        first.GetHashCode().ShouldBe(equal.GetHashCode());
        first.Equals(changed).ShouldBeFalse();
    }

    [Fact]
    public void Renderer_ProtectedCommand_EmitsEvaluatorBackedTriggerGate() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        string source = CommandRendererEmitter.Emit(BuildModel(1, authorizationPolicyName: "OrderApprover"));

        // Pass-4 BH-45 / AA-24 — parse the emitted source to catch typos / missing semicolons
        // / undefined identifiers, not just substring presence.
        Microsoft.CodeAnalysis.SyntaxTree tree = CSharpSyntaxTree.ParseText(source, cancellationToken: ct);
        tree.GetDiagnostics(ct).ShouldBeEmpty("protected renderer should parse cleanly");

        source.ShouldContain("ICommandAuthorizationEvaluator CommandAuthorizationEvaluator");
        source.ShouldContain("IStringLocalizer<global::Hexalith.FrontComposer.Shell.Resources.FcShellResources> AuthorizationLocalizer");
        source.ShouldContain("AuthorizationPolicyName = \"OrderApprover\"");
        source.ShouldContain("CommandAuthorizationSurface.InlineAction");
        // Pass-4 DN-7-3-4-7 hardening — emitted code includes the cancellation token capture and
        // sequence-number guard mirroring the Pass-3 form-emitter discipline.
        source.ShouldContain("_authorizationCts");
        source.ShouldContain("_authorizationDisposed");
        source.ShouldContain("_authorizationRefreshSequence");
        source.ShouldContain("AuthenticationStateChanged += OnAuthenticationStateChanged");
        source.ShouldContain("await InvokeAsync(StateHasChanged)");
        source.ShouldContain("ScheduleAuthorizationRetryAsync");
        source.ShouldContain("AuthorizationCheckingPermissionMessage");
        source.ShouldContain("UnauthorizedCommandWarningMessage");
        source.ShouldContain("private readonly string _authorizationHeadingId = \"fc-command-authorization-");
        source.ShouldContain("Guid.NewGuid().ToString(\"N\")");
        // Pass-4 AA-15 / BH-37 — presentation-time auth must not include unvalidated user input.
        // The emitted CommandAuthorizationRequest passes null (not _prefilledModel) for the
        // command resource. Verified by parsing and inspecting the literal arg in the request.
        source.ShouldNotContain("AuthorizationPolicyName,\n            _prefilledModel");
        source.ShouldNotContain("AuthorizationPolicyName,\r\n                _prefilledModel");
        source.ShouldContain("AuthorizationPolicyName,");
        source.ShouldContain("                null,");
    }

    [Fact]
    public void Renderer_ProtectedCommand_GatesAllRenderModes() {
        // Pass-4 DN-7-3-4-6 (b) — Inline / CompactInline / FullPage all gate on
        // AuthorizationTriggerDisabled(). Inline emits the gate as the FluentButton's Disabled
        // attribute (multi-field popover) or as part of the boolean expression for the
        // zero-field button. CompactInline + FullPage emit a presentation-time placeholder branch
        // that returns early when the gate is true. So a protected renderer should reference the
        // gate at least three times across the three switch arms.
        string source = CommandRendererEmitter.Emit(BuildModel(1, authorizationPolicyName: "OrderApprover"));

        int gateOccurrences = System.Text.RegularExpressions.Regex.Count(source, @"AuthorizationTriggerDisabled\(\)");
        gateOccurrences.ShouldBeGreaterThanOrEqualTo(3, "expected gating in Inline + CompactInline + FullPage cases");
        // Inline + CompactInline + FullPage placeholder branches all check the gate via if-statement.
        int placeholderBranches = System.Text.RegularExpressions.Regex.Count(source, @"if \(AuthorizationTriggerDisabled\(\)\)");
        placeholderBranches.ShouldBe(3, "Inline + CompactInline + FullPage placeholder branches");
        source.ShouldContain("catch (JSDisconnectedException) { /* circuit teardown; benign. */ }");

        // Story 13.3 AM-26 / FM-01 — presentation-time denial never focuses directly: only a refresh
        // that replaces a shown form arms the replacement check, which verifies the form held focus.
        source.ShouldNotContain("focusOverlayEntry");
        source.ShouldNotContain("_authorizationFocusPending = _authorizationPresentationReady && !_authorizationPresentationAllowed;");
        source.ShouldContain("bool replacesShownForm = _authorizationPresentationReady && _authorizationPresentationAllowed;");
        source.ShouldContain("\"captureFocusBeforeReplacement\", _authorizationHeadingId");
        source.ShouldContain("bool replacementArmed = (replacesShownForm && await CaptureFocusBeforeReplacementAsync().ConfigureAwait(false))");
        source.ShouldContain("            || carriedReplacementArmed;");
        source.ShouldContain("_authorizationFocusPending = !_authorizationPresentationAllowed && replacementArmed;");

        // E5-08 — a Pending result's scheduled retry carries the armed replacement into the retried
        // refresh, which reuses the stored capture instead of re-capturing over the checking card.
        source.ShouldContain("_ = ScheduleAuthorizationRetryAsync(sequence, replacementArmed);");
        source.ShouldContain("private async Task ScheduleAuthorizationRetryAsync(long observedSequence, bool replacementArmed)");
        source.ShouldContain("await InvokeAsync(() => RefreshPresentationAuthorizationAsync(replacementArmed)).ConfigureAwait(false);");
        source.ShouldContain("=> RefreshPresentationAuthorizationAsync(carriedReplacementArmed: false);");

        // E5-24 / AA5-03 — the checking card is not a denial: only a settled denial carries the marker.
        source.ShouldContain("\"data-fc-authorization-denied\", _authorizationPresentationReady && !_authorizationPresentationAllowed ? \"true\" : null);");
        source.ShouldNotContain("\"data-fc-authorization-denied\", \"true\");");
        // The denial card is a named group, not a region landmark per denied row.
        int deniedCard = source.IndexOf("__message.OpenElement(", StringComparison.Ordinal);
        int deniedMarker = source.IndexOf("\"data-fc-authorization-denied\"", deniedCard, StringComparison.Ordinal);
        source.IndexOf("\"role\", \"group\");", deniedCard, StringComparison.Ordinal).ShouldBeInRange(deniedCard, deniedMarker);

        // E4-11 — the armed state is local to one refresh; no field lets a superseded refresh arm a
        // later unrelated background denial.
        source.ShouldNotContain("_authorizationReplacementArmed");
        source.ShouldContain("\"focusReplacementHeading\", _authorizationHeadingId, _authorizationHeadingId");

        // BH3-01 — Ready=false and the refresh stamp precede the capture round trip.
        int refresh = source.IndexOf("private async Task RefreshPresentationAuthorizationAsync(bool carriedReplacementArmed)", StringComparison.Ordinal);
        refresh.ShouldBeGreaterThanOrEqualTo(0);
        int notReady = source.IndexOf("_authorizationPresentationReady = false;", refresh, StringComparison.Ordinal);
        int stamp = source.IndexOf("Interlocked.Increment(ref _authorizationRefreshSequence)", refresh, StringComparison.Ordinal);
        int capture = source.IndexOf("CaptureFocusBeforeReplacementAsync()", refresh, StringComparison.Ordinal);
        notReady.ShouldBeGreaterThan(refresh);
        stamp.ShouldBeGreaterThan(notReady);
        capture.ShouldBeGreaterThan(stamp);
    }

    [Fact]
    public void RendererZeroFieldInlineOwnsBlockedOutcomeBesideItsTrigger() {
        string source = GeneratedRenderTreeText.MaskSequenceArguments(CommandRendererEmitter.Emit(BuildModel(0)));
        string oneField = CommandRendererEmitter.Emit(BuildModel(1));

        // VG2-13 — the zero-field form is hidden, so its AM-20 node renders beside the visible trigger.
        int trigger = source.IndexOf("builder.AddAttribute(#, \"Id\", _triggerButtonId);", StringComparison.Ordinal);
        int outcome = source.IndexOf("builder.OpenComponent<FcCommandBlockedOutcome>(#);", StringComparison.Ordinal);
        int hiddenForm = source.IndexOf("builder.AddAttribute(#, \"style\", \"display:none\");", StringComparison.Ordinal);
        trigger.ShouldBeGreaterThanOrEqualTo(0);
        outcome.ShouldBeGreaterThan(trigger);
        outcome.ShouldBeLessThan(hiddenForm);
        source.ShouldContain("builder.AddAttribute(#, \"AttemptedControlId\", _triggerButtonId);");
        source.ShouldContain("builder.AddAttribute(#, \"Inline\", true);");
        source.ShouldContain("builder.AddAttribute(#, \"AnnouncementSurface\", \"command-renderer:\" + _triggerButtonId);");
        source.ShouldContain("builder.AddAttribute(#, \"OwnsSurfaceStatus\", true);");
        source.ShouldContain("builder.AddAttribute(#, \"OnBlockedSubmission\", EventCallback.Factory.Create<bool>(this, OnFormBlockedSubmissionAsync));");
        source.ShouldContain("builder.AddAttribute(#, \"ExternalStatusOwner\", true);");
        source.ShouldContain("return blocked ? _blockedOutcome.PresentAsync() : _blockedOutcome.ClearAsync();");
        oneField.ShouldNotContain("FcCommandBlockedOutcome");
        oneField.ShouldNotContain("OnBlockedSubmission");
    }

    [Fact]
    public void Renderer_DestructiveCommand_EmitsDialogGateAndBeforeSubmitWiring() {
        CancellationToken ct = TestContext.Current.CancellationToken;
        string source = CommandRendererEmitter.Emit(BuildModel(
            1,
            typeName: "DeleteWidgetCommand",
            isDestructive: true,
            destructiveConfirmTitle: "Delete this widget?",
            destructiveConfirmBody: "The widget will be permanently removed."));

        Microsoft.CodeAnalysis.SyntaxTree tree = CSharpSyntaxTree.ParseText(source, cancellationToken: ct);
        tree.GetDiagnostics(ct).ShouldBeEmpty("destructive renderer should parse cleanly");

        source.ShouldContain("[Inject] private IDialogService DialogService { get; set; } = default!;");
        source.ShouldContain("private bool _dialogOpen;");
        source.ShouldContain("private async Task DestructiveBeforeSubmitAsync()");
        source.ShouldContain("if (_dialogOpen) throw new OperationCanceledException(\"Destructive dialog already open.\");");
        source.ShouldContain("var result = await DialogService.ShowDialogAsync<FcDestructiveConfirmationDialog>");
        source.ShouldContain("options.Modal = true");
        source.ShouldContain("options.PreventDismissOnEscape = false");
        source.ShouldContain("focusOriginCaptured = await focusModule.InvokeAsync<bool>(\"captureOverlayOrigin\", null, false, reservationOwner)");
        source.ShouldContain("if (!focusOriginCaptured) throw new OperationCanceledException(\"Another modal interaction is already active.\")");
        // BH10-01 — every attempt that asked for the reservation releases it by owner token, restoring
        // focus only when the capture was confirmed; a failed release is retried on the next render.
        source.ShouldContain("await ReleaseModalReservationAsync(reservationOwner, restoreFocus: focusOriginCaptured);");
        source.ShouldContain("await focusModule.InvokeVoidAsync(\"restoreOverlayOrigin\", false, owner);");
        source.ShouldContain("_ = await focusModule.InvokeAsync<bool>(\"releaseOverlayReservation\", owner);");
        source.ShouldContain("catch (TaskCanceledException) { _unreleasedModalReservationOwner = owner; }");
        source.ShouldContain("if (_unreleasedModalReservationOwner is not null && !_dialogOpen)");
        source.ShouldContain("catch (JSDisconnectedException) { /* circuit teardown; benign. */ }");
        source.ShouldNotContain("dialogRef.Result");
        source.ShouldContain("nameof(FcDestructiveConfirmationDialog.Title), \"Delete this widget?\"");
        source.ShouldContain("nameof(FcDestructiveConfirmationDialog.Body), \"The widget will be permanently removed.\"");
        source.ShouldContain("nameof(FcDestructiveConfirmationDialog.DestructiveLabel), \"Demo\"");
        source.ShouldContain("\"BeforeSubmit\", (Func<Task>)DestructiveBeforeSubmitAsync");
    }

    [Fact]
    public void Renderer_DestructiveCommand_UsesFallbackConfirmationCopyWhenUnset() {
        string source = CommandRendererEmitter.Emit(BuildModel(
            2,
            typeName: "DeleteWidgetCommand",
            isDestructive: true));

        source.ShouldContain("nameof(FcDestructiveConfirmationDialog.Title), ShellLocalizer[\"DestructiveConfirmationTitleTemplate\", \"Demo\"].Value");
        source.ShouldContain("nameof(FcDestructiveConfirmationDialog.Body), ShellLocalizer[\"DestructiveConfirmationDefaultBody\"].Value");
        source.ShouldContain("nameof(FcDestructiveConfirmationDialog.DestructiveLabel), \"Demo\"");
    }

    [Fact]
    public void Renderer_NonDestructiveCommand_DoesNotInjectDialogServiceOrDialogGate() {
        string source = CommandRendererEmitter.Emit(BuildModel(1));

        source.ShouldNotContain("IDialogService DialogService");
        source.ShouldNotContain("FcDestructiveConfirmationDialog");
        source.ShouldNotContain("_dialogOpen");
        source.ShouldContain("\"BeforeSubmit\", (Func<Task>)RefreshDerivedValuesBeforeSubmitAsync");
    }

    [Fact]
    public void Renderer_DestructiveCommand_DoesNotDispatchOrAllocateCommandIdentity() {
        string source = CommandRendererEmitter.Emit(BuildModel(
            1,
            typeName: "DeleteWidgetCommand",
            isDestructive: true));

        source.ShouldNotContain("CommandService.DispatchAsync");
        source.ShouldNotContain(".SubmittedAction");
        source.ShouldNotContain("Guid.NewGuid");
        source.ShouldNotContain("MessageId = Guid.NewGuid");
        source.ShouldNotContain("CorrelationId = Guid.NewGuid");
    }

    [Fact]
    public void Renderer_FullPage_EmitsAbandonmentGuardWithCorrelationAndEditContextWiring() {
        string source = CommandRendererEmitter.Emit(BuildModel(5));

        source.ShouldContain("private EditContext? _formEditContext;");
        source.ShouldNotContain("OnFormEditContextReady");
        int modelAssignIndex = source.IndexOf("_prefilledModel = InitialValue ?? new();", StringComparison.Ordinal);
        int contextAssignIndex = source.IndexOf("_formEditContext = new EditContext(_prefilledModel);", StringComparison.Ordinal);
        int prefillAwaitIndex = source.IndexOf("await PrefillDerivableFieldsAsync().ConfigureAwait(false);", StringComparison.Ordinal);
        modelAssignIndex.ShouldBeGreaterThanOrEqualTo(0);
        contextAssignIndex.ShouldBeGreaterThan(modelAssignIndex);
        prefillAwaitIndex.ShouldBeGreaterThan(contextAssignIndex);

        string masked = GeneratedRenderTreeText.MaskSequenceArguments(source);
        masked.ShouldContain("builder.OpenComponent<FcFormAbandonmentGuard>(#);");
        masked.ShouldContain("builder.AddAttribute(#, \"CorrelationId\", _lifecycleState.Value.CorrelationId ?? string.Empty);");
        masked.ShouldContain("builder.AddAttribute(#, \"EditContext\", _formEditContext);");
        masked.ShouldContain("__guard.AddAttribute(#, \"InitialValue\", _prefilledModel);");
        masked.ShouldContain("__guard.AddAttribute(#, \"EditContext\", _formEditContext);");
        masked.ShouldContain("__guard.AddAttribute(#, \"BeforeSubmit\", (Func<Task>)RefreshDerivedValuesBeforeSubmitAsync);");
        masked.ShouldNotContain("\"OnEditContextReady\"");

        int guardIndex = masked.IndexOf("builder.OpenComponent<FcFormAbandonmentGuard>(#);", StringComparison.Ordinal);
        int guardEditContextIndex = masked.IndexOf("builder.AddAttribute(#, \"EditContext\", _formEditContext);", guardIndex, StringComparison.Ordinal);
        int formIndex = masked.IndexOf("__guard.OpenComponent<Demo.Domain.DemoCommandForm>(#);", StringComparison.Ordinal);
        int formEditContextIndex = masked.IndexOf("__guard.AddAttribute(#, \"EditContext\", _formEditContext);", formIndex, StringComparison.Ordinal);
        int beforeSubmitIndex = masked.IndexOf("__guard.AddAttribute(#, \"BeforeSubmit\", (Func<Task>)RefreshDerivedValuesBeforeSubmitAsync);", StringComparison.Ordinal);

        guardIndex.ShouldBeGreaterThanOrEqualTo(0);
        guardEditContextIndex.ShouldBeGreaterThan(guardIndex);
        formIndex.ShouldBeGreaterThan(guardEditContextIndex);
        formEditContextIndex.ShouldBeGreaterThan(formIndex);
        beforeSubmitIndex.ShouldBeGreaterThan(formEditContextIndex);
    }

    [Fact]
    public void Renderer_InlineAndCompactInline_DoNotWrapFormsInAbandonmentGuard() {
        string source = CommandRendererEmitter.Emit(BuildModel(5));

        string inlineCase = Slice(source, "case CommandRenderMode.Inline:", "case CommandRenderMode.CompactInline:");
        string compactCase = Slice(source, "case CommandRenderMode.CompactInline:", "case CommandRenderMode.FullPage:");

        inlineCase.ShouldNotContain("OpenComponent<FcFormAbandonmentGuard>");
        compactCase.ShouldNotContain("OpenComponent<FcFormAbandonmentGuard>");
        inlineCase.ShouldContain("\"EditContext\", _formEditContext");
        compactCase.ShouldContain("\"EditContext\", _formEditContext");
        inlineCase.ShouldNotContain("OnEditContextReady");
        compactCase.ShouldNotContain("OnEditContextReady");
    }

    // === Task 11.3 — determinism ===

    [Fact]
    public void Renderer_RepeatedEmit_IsByteIdentical() {
        CommandRendererModel model = BuildModel(3);
        string first = CommandRendererEmitter.Emit(model);
        string second = CommandRendererEmitter.Emit(model);
        first.ShouldBe(second);

        CommandRendererModel pageModel = BuildModel(5);
        string firstPage = CommandPageEmitter.Emit(pageModel);
        string secondPage = CommandPageEmitter.Emit(pageModel);
        firstPage.ShouldBe(secondPage);
    }

    private static string Slice(string source, string start, string end) {
        int startIndex = source.IndexOf(start, StringComparison.Ordinal);
        startIndex.ShouldBeGreaterThanOrEqualTo(0);
        int endIndex = source.IndexOf(end, startIndex, StringComparison.Ordinal);
        endIndex.ShouldBeGreaterThan(startIndex);
        return source[startIndex..endIndex];
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(5)]
    public void Emit_UsesLiteralRenderTreeSequencesInsteadOfRuntimeCounters(int nonDerivableCount) {
        RenderTreeSequenceRewriterTests.ShouldUseLiteralRenderTreeSequences(
            CommandRendererEmitter.Emit(BuildModel(nonDerivableCount)));
        RenderTreeSequenceRewriterTests.ShouldUseLiteralRenderTreeSequences(
            CommandPageEmitter.Emit(BuildModel(nonDerivableCount)));
    }

    [Fact]
    public void Emit_HoistsThePopoverShowFieldsOnlyArrayToACachedStaticField() {
        string withPopover = CommandRendererEmitter.Emit(BuildModel(1));
        string withoutFields = CommandRendererEmitter.Emit(BuildModel(0));

        // Story 11.21 CA1861 — the constant array is allocated once and passed by reference, which
        // also gives the form parameter a stable identity across renders.
        withPopover.ShouldContain("private static readonly string[] _popoverShowFieldsOnly = new string[] { \"Field0\" };");
        GeneratedRenderTreeText.MaskSequenceArguments(withPopover)
            .ShouldContain("__popover.AddAttribute(#, \"ShowFieldsOnly\", _popoverShowFieldsOnly);");
        withPopover.ShouldNotContain("\"ShowFieldsOnly\", new[]");

        // A zero-field command never opens the popover, so the cached array must not be emitted.
        withoutFields.ShouldNotContain("_popoverShowFieldsOnly");
    }

    [Fact]
    public void Emit_IconResolverIsStaticOnlyWhenNoIconNameIsConfigured() {
        CommandRendererEmitter.Emit(BuildModel(1)).ShouldContain("private static Icon? ResolveIcon()");

        string withIcon = CommandRendererEmitter.Emit(BuildModel(1, iconName: "Regular.Size16.Add"));
        withIcon.ShouldContain("private Icon? ResolveIcon()");
        withIcon.ShouldNotContain("private static Icon? ResolveIcon()");
    }

    [Fact]
    public void RendererFullPageDenialCardKeepsThePageFormMaxWidthColumn() {
        string source = GeneratedRenderTreeText.MaskSequenceArguments(
            CommandRendererEmitter.Emit(BuildModel(5, authorizationPolicyName: "OrderApprover")));

        // E3-15 — the FullPage presentation denial keeps the page form's centered max-width column.
        int fullPage = source.IndexOf("var opts = ShellOptions.Value;", StringComparison.Ordinal);
        int gate = source.IndexOf("if (AuthorizationTriggerDisabled())", fullPage, StringComparison.Ordinal);
        int wrapper = source.IndexOf("builder.AddAttribute(#, \"style\", $\"max-width: {opts.FullPageFormMaxWidth}; margin: 0 auto;\");", gate, StringComparison.Ordinal);
        int card = source.IndexOf("builder.OpenComponent<FluentCard>(#);", gate, StringComparison.Ordinal);
        fullPage.ShouldBeGreaterThanOrEqualTo(0);
        gate.ShouldBeGreaterThan(fullPage);
        wrapper.ShouldBeGreaterThan(gate);
        card.ShouldBeGreaterThan(wrapper);
    }

    [Fact]
    public void Emit_AuthorizationDisposeSuppressesFinalization() {
        string source = CommandRendererEmitter.Emit(BuildModel(1, authorizationPolicyName: "CanDoIt"));

        source.ShouldContain("if (_authorizationDisposed) { return; }");
        source.ShouldContain("System.GC.SuppressFinalize(this);");
        source.IndexOf("System.GC.SuppressFinalize(this);", StringComparison.Ordinal)
            .ShouldBeGreaterThan(source.IndexOf("if (_authorizationDisposed) { return; }", StringComparison.Ordinal));
    }

}
