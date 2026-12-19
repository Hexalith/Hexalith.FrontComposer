using System.ComponentModel.DataAnnotations;

using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Extensions;
using Hexalith.FrontComposer.Shell.Options;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Options;

/// <summary>
/// Story 2-4 Task 3.1 / 3.2 — options-validation tests. Default values satisfy the ordered-threshold
/// invariant (Pulse &lt; StillSyncing &lt; TimeoutAction); each <see cref="RangeAttribute"/> rejects
/// out-of-bound values.
/// </summary>
public sealed class FcShellOptionsValidationTests {
    [Fact]
    public async Task ShellOptions_DefaultHost_UsesGroupedDefaultsAsync()
    {
        HostApplicationBuilder builder = Host.CreateEmptyApplicationBuilder(settings: null);
        _ = builder.Services.AddHexalithFrontComposerQuickstart();
        _ = builder.Services.Configure<FcShellOptions>(builder.Configuration.GetSection("Hexalith:Shell"));
        using IHost host = builder.Build();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await host.StartAsync(cancellationToken).ConfigureAwait(true);

        FcShellOptions options = host.Services.GetRequiredService<IOptionsMonitor<FcShellOptions>>().CurrentValue;

        options.Lifecycle.SyncPulseThresholdMs.ShouldBe(300);
        options.Lifecycle.StillSyncingThresholdMs.ShouldBe(2_000);
        options.Lifecycle.TimeoutActionThresholdMs.ShouldBe(10_000);
        options.Lifecycle.ConfirmedToastDurationMs.ShouldBe(5_000);
        options.Lifecycle.IdempotentInfoToastDurationMs.ShouldBe(5_000);
        options.Form.FullPageFormMaxWidth.ShouldBe("720px");
        options.Form.EmbeddedBreadcrumb.ShouldBeTrue();
        options.Form.LastUsedDisabled.ShouldBeFalse();
        options.Form.FormAbandonmentThresholdSeconds.ShouldBe(30);
        options.Form.CommandTargetResolutionTimeoutMs.ShouldBe(500);
        options.Theming.AccentColor.ShouldBe("#0097A7");
        options.Theming.DefaultCulture.ShouldBe("en");
        options.Theming.SupportedCultures.ShouldBe(["en", "fr"]);
        options.Theming.DefaultDensity.ShouldBeNull();

        options.SyncPulseThresholdMs.ShouldBeLessThan(options.StillSyncingThresholdMs);
        options.StillSyncingThresholdMs.ShouldBeLessThan(options.TimeoutActionThresholdMs);
        options.PendingCommandPollingIntervalMs.ShouldBe(1_000);
        options.MaxPendingCommandPollingDurationMs.ShouldBe(120_000);
        options.MaxPendingCommandPollingPerTick.ShouldBe(25);
        options.MaxPendingCommandEntries.ShouldBe(100);
        options.CommandDispatchRetryAttempts.ShouldBe(1);
        options.CommandDispatchRetryDelayMs.ShouldBe(250);
        options.ProjectionConnectionLogWindowMs.ShouldBe(30_000);
        options.AppTitle.ShouldBeNull();

        ValidateDataAnnotations(options).ShouldBeEmpty();
        new FcShellOptionsThresholdValidator().Validate(null, options).Succeeded.ShouldBeTrue();

        await host.StopAsync(cancellationToken).ConfigureAwait(true);
    }

    [Fact]
    public void FormAbandonment_must_exceed_StillSyncing() {
        // Story 2-5 D6 cross-property invariant #1: abandonment window must not fire before still-syncing visible.
        FcShellOptions options = new() {
            FormAbandonmentThresholdSeconds = 2, // 2000 ms == StillSyncingThresholdMs default
        };

        ValidateOptionsResult result = new FcShellOptionsThresholdValidator().Validate(null, options);

        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain("FormAbandonmentThresholdSeconds", Case.Insensitive);
        result.FailureMessage.ShouldContain("StillSyncingThresholdMs", Case.Insensitive);
    }

    [Fact]
    public async Task RegisteredShellOptionsEnforceCrossPropertyThresholdsAsync() {
        // Story 15.2 review R5-E17: both values sit inside their [Range] bounds, so only the
        // registered FcShellOptionsThresholdValidator can reject the abandonment/still-syncing pair.
        // R6-B8: resolve the ValidateOnStart asynchronous validator rather than the lazy options value.
        ServiceCollection services = [];
        _ = services.AddHexalithFrontComposer();
        _ = services.Configure<FcShellOptions>(options => {
            options.StillSyncingThresholdMs = 6_000;
            options.FormAbandonmentThresholdSeconds = 5;
        });
        using ServiceProvider provider = services.BuildServiceProvider();

        OptionsValidationException exception = await Should.ThrowAsync<OptionsValidationException>(
            () => provider.GetRequiredService<IAsyncStartupValidator>().ValidateAsync(TestContext.Current.CancellationToken)).ConfigureAwait(true);

        exception.Message.ShouldContain("FormAbandonmentThresholdSeconds", Case.Insensitive);
    }

    [Fact]
    public async Task ShellOptions_FlatBindingAndConfigureDelegate_ReloadGroupedValuesAsync()
    {
        HostApplicationBuilder builder = Host.CreateApplicationBuilder();
        _ = builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Hexalith:Shell:SyncPulseThresholdMs"] = "450",
            ["Hexalith:Shell:FullPageFormMaxWidth"] = "40rem",
            ["Hexalith:Shell:AccentColor"] = "#512BD4",
            ["Hexalith:Shell:SupportedCultures:0"] = "de",
        });
        IConfigurationSection section = builder.Configuration.GetSection("Hexalith:Shell");
        _ = builder.Services.AddHexalithFrontComposerQuickstart();
        _ = builder.Services.Configure<FcShellOptions>(section);
        _ = builder.Services.Configure<FcShellOptions>(options =>
        {
            options.ConfirmedToastDurationMs = 7_000;
            options.FormAbandonmentThresholdSeconds = 45;
            options.DefaultCulture = "de";
            options.DefaultDensity = DensityLevel.Compact;
        });

        using IHost host = builder.Build();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await host.StartAsync(cancellationToken).ConfigureAwait(true);

        IOptionsMonitor<FcShellOptions> monitor = host.Services.GetRequiredService<IOptionsMonitor<FcShellOptions>>();
        FcShellOptions initial = monitor.CurrentValue;
        initial.Lifecycle.SyncPulseThresholdMs.ShouldBe(450);
        initial.Lifecycle.ConfirmedToastDurationMs.ShouldBe(7_000);
        initial.Form.FullPageFormMaxWidth.ShouldBe("40rem");
        initial.Form.FormAbandonmentThresholdSeconds.ShouldBe(45);
        initial.Theming.AccentColor.ShouldBe("#512BD4");
        initial.Theming.DefaultCulture.ShouldBe("de");
        initial.Theming.DefaultDensity.ShouldBe(DensityLevel.Compact);
        initial.Theming.SupportedCultures.ShouldContain("de");
        initial.Theming.SupportedCultures.ShouldBeSameAs(initial.SupportedCultures);

        FcShellOptions? changed = null;
        using IDisposable? registration = monitor.OnChange(options => changed = options);
        section[nameof(FcShellOptions.SyncPulseThresholdMs)] = "600";
        section[nameof(FcShellOptions.FullPageFormMaxWidth)] = "48rem";
        section[nameof(FcShellOptions.AccentColor)] = "#005A9E";
        ((IConfigurationRoot)builder.Configuration).Reload();

        FcShellOptions reloaded = monitor.CurrentValue;
        changed.ShouldBeSameAs(reloaded);
        reloaded.Lifecycle.SyncPulseThresholdMs.ShouldBe(600);
        reloaded.Lifecycle.ConfirmedToastDurationMs.ShouldBe(7_000);
        reloaded.Form.FullPageFormMaxWidth.ShouldBe("48rem");
        reloaded.Form.FormAbandonmentThresholdSeconds.ShouldBe(45);
        reloaded.Theming.AccentColor.ShouldBe("#005A9E");
        reloaded.Theming.DefaultCulture.ShouldBe("de");
        initial.Lifecycle.SyncPulseThresholdMs.ShouldBe(450);
        initial.Form.FullPageFormMaxWidth.ShouldBe("40rem");
        initial.Theming.AccentColor.ShouldBe("#512BD4");

        await host.StopAsync(cancellationToken).ConfigureAwait(true);
    }

    [Theory]
    [InlineData("SyncPulseThresholdMs", "49", "SyncPulseThresholdMs must be between 50 and 2000.")]
    [InlineData("FormAbandonmentThresholdSeconds", "5", "FcShellOptions.FormAbandonmentThresholdSeconds (5s = 5000ms) must exceed StillSyncingThresholdMs (6000ms)")]
    public async Task ShellOptions_InvalidFlatConfiguration_ReportsFlatKeysAtStartupAsync(string property, string value, string expectedMessage)
    {
        HostApplicationBuilder builder = Host.CreateApplicationBuilder();
        _ = builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Hexalith:Shell:StillSyncingThresholdMs"] = "6000",
            [$"Hexalith:Shell:{property}"] = value,
        });
        _ = builder.Services.AddHexalithFrontComposerQuickstart();
        _ = builder.Services.Configure<FcShellOptions>(builder.Configuration.GetSection("Hexalith:Shell"));
        using IHost host = builder.Build();

        OptionsValidationException exception = await Should.ThrowAsync<OptionsValidationException>(
            () => host.StartAsync(TestContext.Current.CancellationToken)).ConfigureAwait(true);

        exception.Message.ShouldContain(expectedMessage);
    }

    [Fact]
    public void Idempotent_toast_must_not_exceed_ConfirmedToast() {
        // Story 2-5 D6 cross-property invariant #2: Info dismisses no later than Success.
        FcShellOptions options = new() {
            ConfirmedToastDurationMs = 3_000,
            IdempotentInfoToastDurationMs = 5_000,
        };

        ValidateOptionsResult result = new FcShellOptionsThresholdValidator().Validate(null, options);

        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain("IdempotentInfoToastDurationMs", Case.Insensitive);
        result.FailureMessage.ShouldContain("ConfirmedToastDurationMs", Case.Insensitive);
    }

    [Fact]
    public void SyncPulse_gte_StillSyncing_fails_validation_with_clear_message() {
        FcShellOptions options = new() {
            SyncPulseThresholdMs = 2_000,
            StillSyncingThresholdMs = 2_000,
            TimeoutActionThresholdMs = 10_000,
        };

        ValidateOptionsResult result = new FcShellOptionsThresholdValidator().Validate(null, options);

        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain("SyncPulseThresholdMs", Case.Insensitive);
        result.FailureMessage.ShouldContain("StillSyncingThresholdMs", Case.Insensitive);
    }

    [Fact]
    public void PendingCommandPollingInterval_Zero_IsExplicitDisabledState() {
        FcShellOptions options = new() {
            PendingCommandPollingIntervalMs = 0,
        };

        ValidateDataAnnotations(options).ShouldNotContain(r => r.MemberNames.Contains(nameof(FcShellOptions.PendingCommandPollingIntervalMs)));
        new FcShellOptionsThresholdValidator().Validate(null, options).Succeeded.ShouldBeTrue();
    }

    [Fact]
    public void PendingCommandPollingInterval_MustNotExceedMaxDuration_WhenEnabled() {
        FcShellOptions options = new() {
            PendingCommandPollingIntervalMs = 60_000,
            MaxPendingCommandPollingDurationMs = 30_000,
        };

        ValidateOptionsResult result = new FcShellOptionsThresholdValidator().Validate(null, options);

        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain("PendingCommandPollingIntervalMs", Case.Insensitive);
        result.FailureMessage.ShouldContain("MaxPendingCommandPollingDurationMs", Case.Insensitive);
    }

    [Theory]
    [InlineData(10_000, 10_000)]
    [InlineData(5_000, 4_999)]
    [InlineData(5_000, 5_000)]
    [InlineData(5_000, 9_999)]
    [InlineData(5_000, 10_000)]
    [InlineData(15_000, 10_000)]
    [InlineData(15_000, 10_001)]
    [InlineData(15_000, 15_000)]
    public void PendingCommandPollingDuration_MustExceedDegradedThreshold(int prompt, int deadline) {
        FcShellOptions options = new() {
            TimeoutActionThresholdMs = prompt,
            MaxPendingCommandPollingDurationMs = deadline,
        };

        FcShellOptionsThresholdValidator validator = new();
        ValidateOptionsResult result = validator.Validate(null, options);

        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain("MaxPendingCommandPollingDurationMs", Case.Insensitive);
        result.FailureMessage.Contains($"TimeoutActionThresholdMs ({prompt})", StringComparison.Ordinal)
            .ShouldBe(deadline <= prompt);
        result.FailureMessage.Contains("degraded threshold (10000 ms)", StringComparison.Ordinal)
            .ShouldBe(deadline <= 10_000);

        options.MaxPendingCommandPollingDurationMs = Math.Max(prompt, 10_000) + 1;
        validator.Validate(null, options).Succeeded.ShouldBeTrue();
    }

    [Fact]
    public void CommandDispatchRetryDelay_MustNotExceedPollingDuration() {
        FcShellOptions options = new() {
            CommandDispatchRetryAttempts = 1,
            CommandDispatchRetryDelayMs = 121_000,
            MaxPendingCommandPollingDurationMs = 120_000,
        };

        ValidateOptionsResult result = new FcShellOptionsThresholdValidator().Validate(null, options);

        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain("CommandDispatchRetryDelayMs", Case.Insensitive);
        result.FailureMessage.ShouldContain("MaxPendingCommandPollingDurationMs", Case.Insensitive);
    }

    [Theory]
    [InlineData(nameof(FcShellOptions.SyncPulseThresholdMs), 49)]
    [InlineData(nameof(FcShellOptions.SyncPulseThresholdMs), 2_001)]
    [InlineData(nameof(FcShellOptions.StillSyncingThresholdMs), 499)]
    [InlineData(nameof(FcShellOptions.StillSyncingThresholdMs), 10_001)]
    [InlineData(nameof(FcShellOptions.TimeoutActionThresholdMs), 4_999)]
    [InlineData(nameof(FcShellOptions.TimeoutActionThresholdMs), 60_001)]
    [InlineData(nameof(FcShellOptions.ConfirmedToastDurationMs), 999)]
    [InlineData(nameof(FcShellOptions.ConfirmedToastDurationMs), 30_001)]
    [InlineData(nameof(FcShellOptions.FormAbandonmentThresholdSeconds), 4)]
    [InlineData(nameof(FcShellOptions.FormAbandonmentThresholdSeconds), 601)]
    [InlineData(nameof(FcShellOptions.IdempotentInfoToastDurationMs), 999)]
    [InlineData(nameof(FcShellOptions.IdempotentInfoToastDurationMs), 30_001)]
    [InlineData(nameof(FcShellOptions.PendingCommandPollingIntervalMs), -1)]
    [InlineData(nameof(FcShellOptions.PendingCommandPollingIntervalMs), 300_001)]
    [InlineData(nameof(FcShellOptions.MaxPendingCommandPollingDurationMs), 999)]
    [InlineData(nameof(FcShellOptions.MaxPendingCommandPollingDurationMs), 3_600_001)]
    [InlineData(nameof(FcShellOptions.CommandDispatchRetryAttempts), -1)]
    [InlineData(nameof(FcShellOptions.CommandDispatchRetryAttempts), 4)]
    [InlineData(nameof(FcShellOptions.CommandDispatchRetryDelayMs), 0)]
    [InlineData(nameof(FcShellOptions.CommandDispatchRetryDelayMs), 60_001)]
    [InlineData(nameof(FcShellOptions.CommandTargetResolutionTimeoutMs), 0)]
    [InlineData(nameof(FcShellOptions.CommandTargetResolutionTimeoutMs), 10_001)]
    [InlineData(nameof(FcShellOptions.ProjectionConnectionLogWindowMs), 0)]
    [InlineData(nameof(FcShellOptions.ProjectionConnectionLogWindowMs), -1)]
    [InlineData(nameof(FcShellOptions.ProjectionConnectionLogWindowMs), 3_600_001)]
    public void Range_annotations_enforce_min_max_bounds_on_each_threshold_property(string propertyName, int outOfRangeValue) {
        FcShellOptions options = new();
        typeof(FcShellOptions).GetProperty(propertyName)!.SetValue(options, outOfRangeValue);

        List<ValidationResult> results = ValidateDataAnnotations(options);

        results.ShouldContain(r => r.MemberNames.Contains(propertyName));
    }

    // ---- Story 3-1 Task 10.8 ----

    [Theory]
    [InlineData("#0097A7")]
    [InlineData("#512BD4")]
    [InlineData("#abcdef")]
    [InlineData("#FFFFFF")]
    public void AccentColor_valid_hex_values_pass_annotation(string hex) {
        FcShellOptions options = new() { AccentColor = hex };
        List<ValidationResult> results = ValidateDataAnnotations(options);
        results.ShouldNotContain(r => r.MemberNames.Contains(nameof(FcShellOptions.AccentColor)));
    }

    [Theory]
    [InlineData("teal")]
    [InlineData("rgb(0, 151, 167)")]
    [InlineData("#GGG")]
    [InlineData("#09A7")]
    [InlineData("#0097A7AA")]
    public void AccentColor_invalid_values_fail_annotation(string hex) {
        FcShellOptions options = new() { AccentColor = hex };
        List<ValidationResult> results = ValidateDataAnnotations(options);
        results.ShouldContain(r => r.MemberNames.Contains(nameof(FcShellOptions.AccentColor)));
    }

    [Fact]
    public void AppTitle_TooLong_FailsAnnotation() {
        FcShellOptions options = new() { AppTitle = new string('x', 121) };

        List<ValidationResult> results = ValidateDataAnnotations(options);

        results.ShouldContain(r => r.MemberNames.Contains(nameof(FcShellOptions.AppTitle)));
    }

    [Fact]
    public void AppTitle_Empty_FailsAnnotation() {
        FcShellOptions options = new() { AppTitle = string.Empty };

        List<ValidationResult> results = ValidateDataAnnotations(options);

        results.ShouldContain(r => r.MemberNames.Contains(nameof(FcShellOptions.AppTitle)));
    }

    [Fact]
    public void AppTitle_ConfiguredDisplayName_PassesAnnotation() {
        FcShellOptions options = new() { AppTitle = "Hexalith Tenants" };

        List<ValidationResult> results = ValidateDataAnnotations(options);

        results.ShouldNotContain(r => r.MemberNames.Contains(nameof(FcShellOptions.AppTitle)));
    }

    [Theory]
    [InlineData(49)]
    [InlineData(10_001)]
    public void LocalStorageMaxEntries_out_of_range_fails_annotation(int value) {
        FcShellOptions options = new() { LocalStorageMaxEntries = value };
        List<ValidationResult> results = ValidateDataAnnotations(options);
        results.ShouldContain(r => r.MemberNames.Contains(nameof(FcShellOptions.LocalStorageMaxEntries)));
    }

    [Theory]
    [InlineData("en")]
    [InlineData("fr")]
    [InlineData("en-US")]
    [InlineData("fr-CA")]
    public void DefaultCulture_valid_bcp47_values_pass_annotation(string culture) {
        FcShellOptions options = new() {
            DefaultCulture = culture,
            SupportedCultures = [culture],
        };
        List<ValidationResult> results = ValidateDataAnnotations(options);
        results.ShouldNotContain(r => r.MemberNames.Contains(nameof(FcShellOptions.DefaultCulture)));
    }

    [Theory]
    [InlineData("English")]
    [InlineData("EN")]
    [InlineData("e")]
    [InlineData("en_US")]
    public void DefaultCulture_invalid_values_fail_annotation(string culture) {
        FcShellOptions options = new() { DefaultCulture = culture };
        List<ValidationResult> results = ValidateDataAnnotations(options);
        results.ShouldContain(r => r.MemberNames.Contains(nameof(FcShellOptions.DefaultCulture)));
    }

    [Fact]
    public void SupportedCultures_must_include_DefaultCulture() {
        FcShellOptions options = new() {
            DefaultCulture = "en",
            SupportedCultures = ["fr"],
        };

        ValidateOptionsResult result = new FcShellOptionsThresholdValidator().Validate(null, options);

        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain("SupportedCultures", Case.Insensitive);
        result.FailureMessage.ShouldContain("DefaultCulture", Case.Insensitive);
    }

    [Fact]
    public void SupportedCultures_containing_DefaultCulture_passes_validator() {
        FcShellOptions options = new() {
            DefaultCulture = "en",
            SupportedCultures = ["en", "fr"],
        };

        ValidateOptionsResult result = new FcShellOptionsThresholdValidator().Validate(null, options);

        result.Succeeded.ShouldBeTrue();
    }

    // --- Story 4-4 T7.3 / D10 revised — virtualization cross-property invariant ---

    [Fact]
    public void VirtualizationServerSideThreshold_MustBeStrictlyLessThanMaxUnfilteredItems() {
        FcShellOptions options = new() {
            VirtualizationServerSideThreshold = 10_000,
            MaxUnfilteredItems = 10_000,
        };

        ValidateOptionsResult result = new FcShellOptionsThresholdValidator().Validate(null, options);

        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain("VirtualizationServerSideThreshold", Case.Insensitive);
        result.FailureMessage.ShouldContain("MaxUnfilteredItems", Case.Insensitive);
    }

    [Fact]
    public void VirtualizationServerSideThreshold_AbovCap_FailsValidator() {
        FcShellOptions options = new() {
            VirtualizationServerSideThreshold = 600,
            MaxUnfilteredItems = 500,
        };

        ValidateOptionsResult result = new FcShellOptionsThresholdValidator().Validate(null, options);

        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain("VirtualizationServerSideThreshold", Case.Insensitive);
    }

    [Fact]
    public void VirtualizationDefaults_PassValidator() {
        FcShellOptions options = new();

        new FcShellOptionsThresholdValidator().Validate(null, options).Succeeded.ShouldBeTrue();
    }

    // --- Story 3-3 Task 10.2 (D4 / AC1) ---

    [Theory]
    [InlineData(null)]
    [InlineData(Hexalith.FrontComposer.Contracts.Rendering.DensityLevel.Compact)]
    [InlineData(Hexalith.FrontComposer.Contracts.Rendering.DensityLevel.Comfortable)]
    [InlineData(Hexalith.FrontComposer.Contracts.Rendering.DensityLevel.Roomy)]
    public void DefaultDensity_AcceptsNullOrAnyEnumValue(Hexalith.FrontComposer.Contracts.Rendering.DensityLevel? value) {
        // ATDD RED PHASE — fails at compile until Task 1.1 adds the FcShellOptions.DefaultDensity property.
        FcShellOptions options = new() { DefaultDensity = value };

        List<ValidationResult> results = ValidateDataAnnotations(options);

        results.ShouldNotContain(r => r.MemberNames.Contains(nameof(FcShellOptions.DefaultDensity)));
    }

    private static List<ValidationResult> ValidateDataAnnotations(object instance) {
        ValidationContext ctx = new(instance);
        List<ValidationResult> results = [];
        _ = Validator.TryValidateObject(instance, ctx, results, validateAllProperties: true);
        return results;
    }
}
