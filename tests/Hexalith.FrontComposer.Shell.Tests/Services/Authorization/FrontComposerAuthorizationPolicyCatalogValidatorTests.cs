using Hexalith.FrontComposer.Contracts.Registration;
using Hexalith.FrontComposer.Shell.Extensions;
using Hexalith.FrontComposer.Shell.Infrastructure.Tenancy;
using Hexalith.FrontComposer.Shell.Options;
using Hexalith.FrontComposer.Shell.Registration;
using Hexalith.FrontComposer.Shell.Services.Authorization;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Services.Authorization;

public sealed class FrontComposerAuthorizationPolicyCatalogValidatorTests {
    /// <summary>A late change cannot disable strict validation.</summary>
    /// <param name="clearCatalog">Whether to clear the list instead of turning off strict validation.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StartAsync_StrictCatalogMutatedAfterResolution_RejectsMissingPolicy(bool clearCatalog)
    {
        ServiceCollection services = [];
        services.AddHexalithFrontComposer();
        services.PostConfigure<FrontComposerAuthorizationOptions>(options =>
        {
            options.StrictPolicyCatalogValidation = true;
            options.KnownPolicies.Add(" orderapprover ");
        });
        await using ServiceProvider provider = services.BuildServiceProvider();
        FrontComposerAuthorizationOptions value = provider.GetRequiredService<IOptions<FrontComposerAuthorizationOptions>>().Value;
        if (clearCatalog)
        {
            value.KnownPolicies.Clear();
        }
        else
        {
            value.StrictPolicyCatalogValidation = false;
        }

        InvalidOperationException error = await Should.ThrowAsync<InvalidOperationException>(
            () => Create(value).StartAsync(TestContext.Current.CancellationToken));
        error.Message.ShouldContain("OrderApprover");
    }

    /// <summary>The startup snapshot includes post-configuration and normalized entries.</summary>
    [Fact]
    public async Task StartAsync_PostConfiguredCatalogReplaced_UsesOriginalPolicies()
    {
        ServiceCollection services = [];
        services.AddHexalithFrontComposer();
        services.Configure<FrontComposerAuthorizationOptions>(options => options.StrictPolicyCatalogValidation = true);
        services.PostConfigure<FrontComposerAuthorizationOptions>(options => options.KnownPolicies.Add(" OrderApprover "));
        await using ServiceProvider provider = services.BuildServiceProvider();
        FrontComposerAuthorizationOptions value = provider.GetRequiredService<IOptions<FrontComposerAuthorizationOptions>>().Value;
        value.KnownPolicies = ["OtherPolicy"];
        TestLogger<FrontComposerAuthorizationPolicyCatalogValidator> logger = new();

        await Create(value, logger).StartAsync(TestContext.Current.CancellationToken);

        logger.Messages.ShouldBeEmpty();
    }

    /// <summary>A directly supplied catalog is captured at validator construction.</summary>
    [Fact]
    public async Task StartAsync_DirectOptionsMutatedAfterConstruction_UsesOriginalCatalog()
    {
        FrontComposerAuthorizationOptions options = new()
        {
            KnownPolicies = ["OtherPolicy"],
            StrictPolicyCatalogValidation = true,
        };
        FrontComposerAuthorizationPolicyCatalogValidator validator = Create(options);
        options.KnownPolicies.Clear();
        options.StrictPolicyCatalogValidation = false;

        InvalidOperationException error = await Should.ThrowAsync<InvalidOperationException>(
            () => validator.StartAsync(TestContext.Current.CancellationToken));
        error.Message.ShouldContain("OrderApprover");
    }

    [Fact]
    public async Task StartAsync_NoCatalog_DoesNotFail() {
        FrontComposerAuthorizationPolicyCatalogValidator sut = Create(new FrontComposerAuthorizationOptions());

        await sut.StartAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task StartAsync_EmptyCatalogWithProtectedCommands_WarnsWithoutCommandMetadata() {
        TestLogger<FrontComposerAuthorizationPolicyCatalogValidator> logger = new();
        FrontComposerAuthorizationPolicyCatalogValidator sut = Create(new FrontComposerAuthorizationOptions(), logger);

        await sut.StartAsync(TestContext.Current.CancellationToken);

        (LogLevel _, EventId eventId, IReadOnlyDictionary<string, object?> state, string warning) = logger.Messages.Single(m => m.Level == LogLevel.Warning);
        eventId.Id.ShouldBe(5682);
        state["DeclaredPolicyCount"].ShouldBe(1);
        warning.ShouldContain("catalog is empty");
        warning.ShouldNotContain("Orders.ApproveOrderCommand");
        warning.ShouldNotContain("tenant-a");
        warning.ShouldNotContain("user-a");
        warning.ShouldNotContain("server-token");
    }

    [Fact]
    public async Task StartAsync_NonStrictMissingPolicy_WarnsWithCountOnly() {
        TestLogger<FrontComposerAuthorizationPolicyCatalogValidator> logger = new();
        FrontComposerAuthorizationOptions options = new();
        options.KnownPolicies.Add("OtherPolicy");
        FrontComposerAuthorizationPolicyCatalogValidator sut = Create(options, logger);

        await sut.StartAsync(TestContext.Current.CancellationToken);

        (LogLevel _, EventId eventId, IReadOnlyDictionary<string, object?> state, string warning) = logger.Messages.Single(m => m.Level == LogLevel.Warning);
        eventId.Id.ShouldBe(5683);
        state["MissingPolicyCount"].ShouldBe(1);
        warning.ShouldNotContain("OrderApprover");
        warning.ShouldNotContain("Orders.ApproveOrderCommand");
        warning.ShouldNotContain("tenant-a");
        warning.ShouldNotContain("user-a");
        warning.ShouldNotContain("server-token");
    }

    [Fact]
    public async Task StartAsync_StrictCatalogMissingPolicy_FailsClosedWithSanitizedPolicyNamesOnly() {
        // Pass 3 DN-7-3-3-4 — the strict-mode exception payload includes the missing policy NAMES only.
        // Command FQNs are deliberately omitted so that orchestration logs cannot leak command identifiers
        // for adopters whose policy names happen to be PII-free but whose command FQNs encode customer data.
        FrontComposerAuthorizationOptions options = new() { StrictPolicyCatalogValidation = true };
        options.KnownPolicies.Add("OtherPolicy");
        FrontComposerAuthorizationPolicyCatalogValidator sut = Create(options);

        InvalidOperationException ex = await Should.ThrowAsync<InvalidOperationException>(
            () => sut.StartAsync(TestContext.Current.CancellationToken));

        ex.Message.ShouldContain("OrderApprover");
        ex.Message.ShouldNotContain("Orders.ApproveOrderCommand");
        ex.Message.ShouldNotContain("tenant-a");
        ex.Message.ShouldNotContain("user-a");
    }

    [Fact]
    public async Task StartAsync_CatalogContainsPolicy_DoesNotFail() {
        FrontComposerAuthorizationOptions options = new();
        options.KnownPolicies.Add("OrderApprover");
        FrontComposerAuthorizationPolicyCatalogValidator sut = Create(options);

        await sut.StartAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task StartAsync_NullKnownPolicies_TreatedAsEmpty_DoesNotNullReference() {
        // Pass 3 (E3) — `"KnownPolicies": null` in appsettings binds the property to null. Validator
        // must coalesce to an empty enumerable rather than NRE during host startup.
        FrontComposerAuthorizationOptions options = new() { KnownPolicies = null! };
        FrontComposerAuthorizationPolicyCatalogValidator sut = Create(options);

        await sut.StartAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task StartAsync_StrictCatalogWithNullKnownPolicies_DoesNotThrow() {
        // Pass 3 (E3) follow-up — even with strict mode on, a null KnownPolicies binding is treated
        // identically to an empty list (no catalog configured). The Information/Warning path runs.
        FrontComposerAuthorizationOptions options = new() {
            KnownPolicies = null!,
            StrictPolicyCatalogValidation = true,
        };
        FrontComposerAuthorizationPolicyCatalogValidator sut = Create(options);

        await sut.StartAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Strict late rejection preserves the live registry across both adds and merges.</summary>
    /// <param name="merge">Whether the rejected registration targets an existing bounded context.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RegisterDomain_MissingPolicyAfterStrictHostStartup_PreservesRegistry(bool merge)
    {
        const string existingCommand = "Orders.ApproveCommand";
        const string lateCommand = "Late.PublishCommand";
        HostApplicationBuilder builder = Host.CreateApplicationBuilder();
        builder.Services.AddHexalithFrontComposer();
        builder.Services.PostConfigure<FrontComposerAuthorizationOptions>(options =>
        {
            options.StrictPolicyCatalogValidation = true;
            options.KnownPolicies.Add(" OrderApprover ");
        });
        builder.Services.AddSingleton(new DomainRegistrationAction(registry => registry.RegisterDomain(
            new DomainManifest("Orders", "Orders", ["Orders.CurrentProjection"], [existingCommand],
                new Dictionary<string, string>(StringComparer.Ordinal) { [existingCommand] = "OrderApprover" }))));

        using IHost host = builder.Build();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await host.StartAsync(cancellationToken);
        IFrontComposerRegistry registry = host.Services.GetRequiredService<IFrontComposerRegistry>();
        IFrontComposerCommandPolicyRegistry policyRegistry = registry.ShouldBeAssignableTo<IFrontComposerCommandPolicyRegistry>();

        FrontComposerAuthorizationOptions options = host.Services.GetRequiredService<IOptions<FrontComposerAuthorizationOptions>>().Value;
        options.KnownPolicies.Add("orderapprover");
        options.StrictPolicyCatalogValidation = false;
        string context = merge ? "Orders" : "Late";
        string[] commands = merge ? [existingCommand, lateCommand] : [lateCommand];
        Dictionary<string, string> latePolicies = new(StringComparer.Ordinal) { [lateCommand] = " orderapprover " };
        if (merge)
        {
            latePolicies[existingCommand] = "orderapprover";
        }

        InvalidOperationException error = Should.Throw<InvalidOperationException>(() => registry.RegisterDomain(
            new DomainManifest(context, context, ["Late.HiddenProjection"], commands, latePolicies)));

        error.Message.ShouldEndWith("generated command policies: orderapprover");
        error.Message.ShouldNotContain(lateCommand);
        DomainManifest published = registry.GetManifests().ShouldHaveSingleItem();
        published.BoundedContext.ShouldBe("Orders");
        published.Commands.ShouldBe([existingCommand]);
        published.Projections.ShouldBe(["Orders.CurrentProjection"]);
        published.CommandPolicies.ShouldHaveSingleItem().Value.ShouldBe("OrderApprover");
        policyRegistry.TryGetCommandPolicy(existingCommand, out string policy, out string? owningContext).ShouldBeTrue();
        policy.ShouldBe("OrderApprover");
        owningContext.ShouldBe("Orders");
        policyRegistry.TryGetCommandPolicy(lateCommand, out _, out _).ShouldBeFalse();
        registry.HasFullPageRoute(lateCommand).ShouldBeFalse();

        await host.StopAsync(cancellationToken);
    }

    /// <summary>A built-in registry retains the catalog from its first successful validator start.</summary>
    [Fact]
    public async Task StartAsync_SecondValidatorWithDifferentCatalog_UsesFirstSuccessfulCatalog()
    {
        const string command = "Orders.ApproveCommand";
        HostApplicationBuilder builder = Host.CreateApplicationBuilder();
        builder.Services.AddHexalithFrontComposer();
        builder.Services.Configure<FrontComposerAuthorizationOptions>(options =>
        {
            options.StrictPolicyCatalogValidation = true;
            options.KnownPolicies.Add("OrderApprover");
        });
        builder.Services.AddSingleton(new DomainRegistrationAction(registry => registry.RegisterDomain(
            new DomainManifest("Orders", "Orders", [], [command],
                new Dictionary<string, string>(StringComparer.Ordinal) { [command] = "OrderApprover" }))));

        using IHost host = builder.Build();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        IFrontComposerRegistry registry = host.Services.GetRequiredService<IFrontComposerRegistry>();
        TestLogger<FrontComposerAuthorizationPolicyCatalogValidator> logger = new();
        FrontComposerAuthorizationPolicyCatalogValidator otherValidator = new(registry,
            Microsoft.Extensions.Options.Options.Create(new FrontComposerAuthorizationOptions
            {
                StrictPolicyCatalogValidation = true,
                KnownPolicies = ["OtherPolicy"],
            }),
            logger);

        await Should.ThrowAsync<InvalidOperationException>(() => otherValidator.StartAsync(cancellationToken));
        await host.StartAsync(cancellationToken);
        await otherValidator.StartAsync(cancellationToken);
        logger.Messages.ShouldBeEmpty();

        const string lateCommand = "Inventory.UpdateCommand";
        InvalidOperationException error = Should.Throw<InvalidOperationException>(() => registry.RegisterDomain(
            new DomainManifest("Inventory", "Inventory", [], [lateCommand],
                new Dictionary<string, string>(StringComparer.Ordinal) { [lateCommand] = "OtherPolicy" })));
        error.Message.ShouldEndWith("generated command policies: OtherPolicy");
        registry.GetManifests().ShouldHaveSingleItem().Commands.ShouldBe([command]);

        await host.StopAsync(cancellationToken);
    }

    /// <summary>Allowed registrations publish complete manifests through both adds and merges.</summary>
    [Fact]
    public async Task RegisterDomain_AllowedPoliciesAfterStrictHostStartup_PublishesAddAndMerge()
    {
        const string firstCommand = "Orders.ApproveCommand";
        const string secondCommand = "Orders.RetryCommand";
        HostApplicationBuilder builder = Host.CreateApplicationBuilder();
        builder.Services.AddHexalithFrontComposer();
        builder.Services.PostConfigure<FrontComposerAuthorizationOptions>(options =>
        {
            options.StrictPolicyCatalogValidation = true;
            options.KnownPolicies.Add(" OrderApprover ");
        });
        TestLogger<FrontComposerAuthorizationPolicyCatalogValidator> logger = new();
        builder.Services.AddSingleton<ILogger<FrontComposerAuthorizationPolicyCatalogValidator>>(logger);
        using IHost host = builder.Build();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await host.StartAsync(cancellationToken);
        IFrontComposerRegistry registry = host.Services.GetRequiredService<IFrontComposerRegistry>();

        registry.RegisterDomain(new DomainManifest("Order management", "Orders", ["Orders.FirstProjection"], [firstCommand],
            new Dictionary<string, string>(StringComparer.Ordinal) { [firstCommand] = "OrderApprover" }));
        registry.GetManifests().ShouldHaveSingleItem().Commands.ShouldBe([firstCommand]);
        registry.RegisterDomain(new DomainManifest("Orders", "Orders", ["Orders.SecondProjection"], [secondCommand],
            new Dictionary<string, string>(StringComparer.Ordinal) { [secondCommand] = " OrderApprover " }));

        DomainManifest published = registry.GetManifests().ShouldHaveSingleItem();
        published.Name.ShouldBe("Order management");
        published.Commands.ShouldBe([firstCommand, secondCommand]);
        published.Projections.ShouldBe(["Orders.FirstProjection", "Orders.SecondProjection"]);
        published.CommandPolicies.Count.ShouldBe(2);
        published.CommandPolicies[secondCommand].ShouldBe("OrderApprover");
        registry.HasFullPageRoute(secondCommand).ShouldBeTrue();
        logger.Messages.ShouldBeEmpty();

        await host.StopAsync(cancellationToken);
    }

    /// <summary>Advisory catalog events publish the manifest and report a distinct count.</summary>
    /// <param name="emptyCatalog">Whether to use an empty catalog in strict mode.</param>
    /// <param name="expectedEventId">The code of the corresponding catalog warning.</param>
    /// <param name="countKey">The warning field that carries the distinct policy count.</param>
    [Theory]
    [InlineData(true, 5682, "DeclaredPolicyCount")]
    [InlineData(false, 5683, "MissingPolicyCount")]
    public async Task RegisterDomain_AdvisoryCatalogAfterHostStartup_PublishesAndWarnsWithCountOnly(
        bool emptyCatalog, int expectedEventId, string countKey)
    {
        const string command = "tenant-a.user-a.ProtectedCommand";
        const string policy = "server-token-policy";
        HostApplicationBuilder builder = Host.CreateApplicationBuilder();
        builder.Services.AddHexalithFrontComposer();
        builder.Services.Configure<FrontComposerAuthorizationOptions>(options =>
        {
            options.StrictPolicyCatalogValidation = emptyCatalog;
            if (!emptyCatalog)
            {
                options.KnownPolicies.Add("OtherPolicy");
            }
        });
        TestLogger<FrontComposerAuthorizationPolicyCatalogValidator> logger = new();
        builder.Services.AddSingleton<ILogger<FrontComposerAuthorizationPolicyCatalogValidator>>(logger);
        using IHost host = builder.Build();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await host.StartAsync(cancellationToken);
        IFrontComposerRegistry registry = host.Services.GetRequiredService<IFrontComposerRegistry>();
        logger.Messages.ShouldBeEmpty();

        registry.RegisterDomain(new DomainManifest("Orders", "Orders", [], [command, "Orders.SecondCommand"],
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [command] = policy,
                ["Orders.SecondCommand"] = $" {policy} ",
            }));

        registry.GetManifests().ShouldHaveSingleItem().CommandPolicies[command].ShouldBe(policy);
        var (level, eventId, state, message) = logger.Messages.ShouldHaveSingleItem();
        level.ShouldBe(LogLevel.Warning);
        eventId.Id.ShouldBe(expectedEventId);
        state[countKey].ShouldBe(1);
        state.Keys.ShouldBe([countKey, "{OriginalFormat}"], ignoreOrder: true);
        message.ShouldNotContain("tenant-a");
        message.ShouldNotContain("user-a");
        message.ShouldNotContain("server-token");

        await host.StopAsync(cancellationToken);
    }

    /// <summary>After publication, a failed logger cannot interrupt the remaining diagnostics or the caller.</summary>
    [Fact]
    public async Task RegisterDomain_MergeDiagnosticLoggersThrow_PublishesAndAttemptsRemainingDiagnostics()
    {
        const string command = "Orders.ApproveCommand";
        HostApplicationBuilder builder = Host.CreateApplicationBuilder();
        builder.Services.AddHexalithFrontComposer();
        builder.Services.Configure<FrontComposerAuthorizationOptions>(options => options.KnownPolicies.Add("OrderApprover"));
        TestLogger<FrontComposerRegistry> registryLogger = new() { ThrowOnEvent = "RegistryDisplayLabelConflict" };
        TestLogger<FrontComposerAuthorizationPolicyCatalogValidator> catalogLogger = new() { ThrowOnEvent = "AuthorizationPolicyCatalogMissing" };
        builder.Services.AddSingleton<ILogger<FrontComposerRegistry>>(registryLogger);
        builder.Services.AddSingleton<ILogger<FrontComposerAuthorizationPolicyCatalogValidator>>(catalogLogger);
        builder.Services.AddSingleton(new DomainRegistrationAction(registry => registry.RegisterDomain(
            new DomainManifest("Order management", "Orders", [], [command],
                new Dictionary<string, string>(StringComparer.Ordinal) { [command] = "OrderApprover" }))));

        using IHost host = builder.Build();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await host.StartAsync(cancellationToken);
        IFrontComposerRegistry registry = host.Services.GetRequiredService<IFrontComposerRegistry>();

        registry.RegisterDomain(new DomainManifest("Order approvals", "Orders", ["Orders.LateProjection"], [command],
            new Dictionary<string, string>(StringComparer.Ordinal) { [command] = "LateApprover" }));

        DomainManifest published = registry.GetManifests().ShouldHaveSingleItem();
        published.Projections.ShouldBe(["Orders.LateProjection"]);
        published.CommandPolicies[command].ShouldBe("LateApprover");
        registryLogger.Messages.Select(message => message.EventId.Name)
            .ShouldBe(["RegistryDisplayLabelConflict", "RegistryPolicyOverwritten"]);
        catalogLogger.Messages.ShouldHaveSingleItem().State["MissingPolicyCount"].ShouldBe(1);

        await host.StopAsync(cancellationToken);
    }

    /// <summary>Hosted startup aggregates and sorts distinct missing policies across manifests.</summary>
    [Fact]
    public async Task StartAsync_BuiltInRegistryReportsMissingPolicies_AggregatesDistinctNames()
    {
        HostApplicationBuilder builder = Host.CreateApplicationBuilder();
        builder.Services.AddHexalithFrontComposer();
        builder.Services.Configure<FrontComposerAuthorizationOptions>(options =>
        {
            options.StrictPolicyCatalogValidation = true;
            options.KnownPolicies.Add("KnownPolicy");
        });
        foreach (var (context, command, policy) in new[]
        {
            ("Orders", "Orders.FirstCommand", "OtherPolicy"),
            ("Orders", "Orders.SecondCommand", " AbsentPolicy "),
            ("Inventory", "Inventory.FirstCommand", "AbsentPolicy"),
        })
        {
            builder.Services.AddSingleton(new DomainRegistrationAction(registry => registry.RegisterDomain(
                new DomainManifest(context, context, [], [command],
                    new Dictionary<string, string>(StringComparer.Ordinal) { [command] = policy }))));
        }

        using IHost host = builder.Build();
        InvalidOperationException error = await Should.ThrowAsync<InvalidOperationException>(
            () => host.StartAsync(TestContext.Current.CancellationToken));

        error.Message.ShouldEndWith("generated command policies: AbsentPolicy, OtherPolicy");
    }

    [Fact]
    public void CommandAuthorizationRequest_ToString_RedactsCommandPayload() {
        var request = new CommandAuthorizationRequest(
            typeof(SensitiveCommand),
            "OrderApprover",
            new SensitiveCommand { Secret = "payload-secret-server-token" },
            "Orders",
            "Approve order",
            CommandAuthorizationSurface.GeneratedForm);

        string text = request.ToString();

        text.ShouldContain("Command = <redacted>");
        text.ShouldNotContain("payload-secret-server-token");
    }

    [Fact]
    public void CommandAuthorizationResource_ToString_RedactsTenantContext() {
        var resource = new CommandAuthorizationResource(
            typeof(SensitiveCommand),
            "OrderApprover",
            "Orders",
            "Approve order",
            CommandAuthorizationSurface.DirectDispatch,
            new TenantContextSnapshot("tenant-secret-claim", "user-secret-claim", true, "corr-tenant"));

        string text = resource.ToString();

        text.ShouldContain("TenantContext = <redacted>");
        text.ShouldNotContain("tenant-secret-claim");
        text.ShouldNotContain("user-secret-claim");
    }

    private static FrontComposerAuthorizationPolicyCatalogValidator Create(
        FrontComposerAuthorizationOptions options,
        ILogger<FrontComposerAuthorizationPolicyCatalogValidator>? logger = null) {
        IFrontComposerRegistry registry = Substitute.For<IFrontComposerRegistry>();
        registry.GetManifests().Returns([
            new DomainManifest(
                "Orders",
                "Orders",
                Projections: [],
                Commands: ["Orders.ApproveOrderCommand"],
                CommandPolicies: new Dictionary<string, string>(StringComparer.Ordinal) {
                    ["Orders.ApproveOrderCommand"] = "OrderApprover",
                }),
        ]);

        return new FrontComposerAuthorizationPolicyCatalogValidator(
            registry,
            Microsoft.Extensions.Options.Options.Create(options),
            logger ?? new TestLogger<FrontComposerAuthorizationPolicyCatalogValidator>());
    }

    private sealed class SensitiveCommand {
        public string Secret { get; set; } = string.Empty;
    }

    private sealed class TestLogger<T> : ILogger<T>
    {
        public List<(LogLevel Level, EventId EventId, IReadOnlyDictionary<string, object?> State, string Message)> Messages { get; } = [];

        /// <summary>Gets the event that the logger records before throwing.</summary>
        public string? ThrowOnEvent { get; init; }

        IDisposable? ILogger.BeginScope<TState>(TState state) => NullScope.Instance;

        bool ILogger.IsEnabled(LogLevel logLevel) => true;

        void ILogger.Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            IReadOnlyDictionary<string, object?> structuredState = state is IEnumerable<KeyValuePair<string, object?>> values
                ? values.ToDictionary(static value => value.Key, static value => value.Value, StringComparer.Ordinal)
                : new Dictionary<string, object?>(StringComparer.Ordinal);
            Messages.Add((logLevel, eventId, structuredState, formatter(state, exception)));
            if (ThrowOnEvent is not null && string.Equals(eventId.Name, ThrowOnEvent, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("The test logger failed.");
            }
        }

        private sealed class NullScope : IDisposable {
            public static readonly NullScope Instance = new();

            public void Dispose() {
            }
        }
    }
}
