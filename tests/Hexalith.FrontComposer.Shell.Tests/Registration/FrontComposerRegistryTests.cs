using System.Reflection;
using System.Runtime.Loader;

using Counter.Domain;

using Hexalith.FrontComposer.Contracts.Attributes;
using Hexalith.FrontComposer.Contracts.Registration;
using Hexalith.FrontComposer.Shell.Extensions;
using Hexalith.FrontComposer.Shell.Registration;
using Hexalith.FrontComposer.Shell.Services.Authorization;
using Hexalith.FrontComposer.Shell.Tests.Infrastructure.Telemetry;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Registration;

public class FrontComposerRegistryTests {
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t")]
    public void RegistryExtensionsRejectBlankNamesWithoutCallingOptionalCapabilities(string? commandTypeName) {
        IFrontComposerRegistry registry = NSubstitute.Substitute.For<IFrontComposerRegistry>();
        IFrontComposerRegistry withCapabilities = NSubstitute.Substitute.For<
            IFrontComposerRegistry, IFrontComposerFullPageRouteRegistry, IFrontComposerCommandWriteAccessRegistry>();

        foreach (IFrontComposerRegistry candidate in new[] { registry, withCapabilities }) {
            candidate.HasFullPageRoute(commandTypeName).ShouldBeFalse();
            candidate.IsCommandWritable(commandTypeName).ShouldBeFalse();
        }

        NSubstitute.SubstituteExtensions.ReceivedCalls(withCapabilities).ShouldBeEmpty();
    }


    [Fact]
    public void HostsCanUseNamesWhichBelongToOtherDomainHosts()
    {
        FrontComposerRegistry registry = new([], [], NullLogger<FrontComposerRegistry>.Instance);
        registry.RegisterDomain(new DomainManifest("Admin", "Admin", [], []));
        registry.RegisterDomain(new DomainManifest("Me", "Me", [], []));
        registry.GetManifests().Count.ShouldBe(2);
    }

    [Fact]
    public void UnsafeOrphanNavigationContextFailsAtRegistration()
    {
        FrontComposerRegistry registry = new([], [], NullLogger<FrontComposerRegistry>.Instance);
        Should.Throw<InvalidOperationException>(() => registry.AddNavEntry(new FrontComposerNavEntry("Tenant Admin", "Tenants", "/admin")))
            .Message.ShouldContain("HFC1601");
    }

    [Fact]
    public void AddHexalithDomain_CounterAssembly_UsesGeneratedBoundedContextFallback() {
        ServiceCollection services = new();
        _ = services.AddHexalithFrontComposer();
        _ = services.AddHexalithDomain<CounterDomain>();

        using ServiceProvider sp = services.BuildServiceProvider();
        IFrontComposerRegistry registry = sp.GetRequiredService<IFrontComposerRegistry>();

        IReadOnlyList<DomainManifest> manifests = registry.GetManifests();
        manifests.Single(m => m.BoundedContext == "Counter")
            .Projections.ShouldContain(typeof(CounterProjection).FullName!);
        manifests.Single(m => m.BoundedContext == "Default")
            .Commands.ShouldContain(typeof(IncrementCommand).FullName!);
    }

    [Fact]
    public void AddHexalithDomainKeepsReflectionOnlyCommandOffFullPageRoutes()
    {
        const string fixture = """
            using Hexalith.FrontComposer.Contracts.Attributes;

            namespace ReflectionOnly;

            [Command]
            [BoundedContext("ReflectionOnly")]
            public sealed class ReflectionOnlyCommand
            {
            }
            """;

        // Compile directly so the fixture contains no SourceTools-generated registration.
        CSharpCompilation compilation = CSharpCompilation.Create(
            "ReflectionOnlyDomain",
            [CSharpSyntaxTree.ParseText(fixture, cancellationToken: TestContext.Current.CancellationToken)],
            [
                MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                MetadataReference.CreateFromFile(Assembly.Load("System.Runtime").Location),
                MetadataReference.CreateFromFile(typeof(CommandAttribute).Assembly.Location),
            ],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using MemoryStream image = new();
        EmitResult emitted = compilation.Emit(image, cancellationToken: TestContext.Current.CancellationToken);
        emitted.Success.ShouldBeTrue(string.Join(Environment.NewLine, emitted.Diagnostics));
        image.Position = 0;

        AssemblyLoadContext context = new("ReflectionOnlyDomain", isCollectible: true);
        try
        {
            const string commandTypeName = "ReflectionOnly.ReflectionOnlyCommand";
            Type command = context.LoadFromStream(image).GetType(commandTypeName, throwOnError: true)!;
            ServiceCollection services = new();
            _ = services.AddHexalithFrontComposer();
            MethodInfo registerDomain = typeof(ServiceCollectionExtensions)
                .GetMethod(nameof(ServiceCollectionExtensions.AddHexalithDomain))!;
            _ = registerDomain.MakeGenericMethod(command).Invoke(null, [services]);

            using ServiceProvider provider = services.BuildServiceProvider();
            IFrontComposerRegistry registry = provider.GetRequiredService<IFrontComposerRegistry>();
            DomainManifest manifest = registry.GetManifests().ShouldHaveSingleItem();
            manifest.BoundedContext.ShouldBe("ReflectionOnly");
            manifest.Commands.ShouldBe([commandTypeName]);
            manifest.FullPageCommands.ShouldNotBeNull();
            manifest.FullPageCommands.ShouldBeEmpty();
            registry.HasFullPageRoute(commandTypeName).ShouldBeFalse();
        }
        finally
        {
            context.Unload();
        }
    }

    [Fact]
    public void NavEntries_AreReturnedSortedByOrderThenTitleOrdinal() {
        ServiceCollection services = new();
        _ = services.AddHexalithFrontComposer();
        using ServiceProvider sp = services.BuildServiceProvider();
        IFrontComposerRegistry registry = sp.GetRequiredService<IFrontComposerRegistry>();

        registry.AddNavEntry(new FrontComposerNavEntry("tenants", "Zebra", "/z", Order: 2));
        registry.AddNavEntry(new FrontComposerNavEntry("tenants", "Apple", "/a", Order: 2));
        registry.AddNavEntry(new FrontComposerNavEntry("tenants", "Middle", "/m", Order: 1));

        registry.GetNavEntries().Select(static e => e.Title).ShouldBe(["Middle", "Apple", "Zebra"]);
    }

    [Fact]
    public void GetNavEntries_OnRegistryWithoutEntries_ReturnsEmpty() {
        ServiceCollection services = new();
        _ = services.AddHexalithFrontComposer();
        using ServiceProvider sp = services.BuildServiceProvider();
        IFrontComposerRegistry registry = sp.GetRequiredService<IFrontComposerRegistry>();

        registry.GetNavEntries().ShouldBeEmpty();
    }

    [Fact]
    public void AddHexalithDomain_PartialRegistration_LogsWarning() {
        ServiceCollection services = new();
        CollectingLoggerProvider loggerProvider = new();
        _ = services.AddLogging(builder => builder.AddProvider(loggerProvider));
        _ = services.AddHexalithFrontComposer();
        _ = services.AddHexalithDomain<LoggingDomain>();

        using ServiceProvider sp = services.BuildServiceProvider();
        _ = sp.GetRequiredService<IFrontComposerRegistry>();

        EventId warning = loggerProvider.EventIds.ShouldHaveSingleItem();
        warning.Id.ShouldBe(5819);
        warning.Name.ShouldBe("RegistryRegistrationSkipped");
        loggerProvider.Messages.ShouldContain(message => message.Contains("RegistrationTypeDigest=sha256:", StringComparison.Ordinal));
        loggerProvider.Messages.ShouldAllBe(message => !message.Contains("PartialLoggingRegistration", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Counter", "First label", "First label", false)]
    [InlineData("First label", "Counter", "First label", false)]
    [InlineData("First label", " ", "First label", false)]
    [InlineData("First label", "First label", "First label", false)]
    [InlineData("First label", "Second label", "First label", true)]
    [InlineData("Second label", "First label", "Second label", true)]
    public void MergeReportsOnlyConflictingExplicitDisplayLabels(
        string firstLabel, string secondLabel, string expectedLabel, bool expectedWarning) {
        const string context = "Counter";
        CapturingLogger<FrontComposerRegistry> logger = new();
        FrontComposerRegistry registry = new([], [], logger);
        registry.RegisterDomain(new DomainManifest(firstLabel, context, ["Sample.FirstProjection"], []));
        registry.RegisterDomain(new DomainManifest(secondLabel, context, ["Sample.SecondProjection"], []));

        DomainManifest manifest = registry.GetManifests().ShouldHaveSingleItem();
        manifest.Name.ShouldBe(expectedLabel);
        manifest.Projections.ShouldBe(["Sample.FirstProjection", "Sample.SecondProjection"]);

        if (expectedWarning) {
            CapturedLogEntry warning = logger.Entries.ShouldHaveSingleItem();
            warning.Level.ShouldBe(LogLevel.Warning);
            warning.EventId.Name.ShouldBe("RegistryDisplayLabelConflict");
            warning.State["BoundedContextDigest"].ShouldBeOfType<string>().ShouldStartWith("sha256:");
            warning.Message.ShouldNotContain(firstLabel);
            warning.Message.ShouldNotContain(secondLabel);
        }
        else {
            logger.Entries.ShouldBeEmpty();
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ExplicitLabelEqualToContextParticipatesInConflictDetection(bool contextLabelFirst) {
        CapturingLogger<FrontComposerRegistry> logger = new();
        FrontComposerRegistry registry = new([], [], logger);
        DomainManifest contextLabel = new("Counter", "Counter", ["Sample.FirstProjection"], []) { HasExplicitDisplayLabel = true };
        DomainManifest differentLabel = new("Counter management", "Counter", ["Sample.SecondProjection"], []);
        DomainManifest first = contextLabelFirst ? contextLabel : differentLabel;
        DomainManifest second = contextLabelFirst ? differentLabel : contextLabel;

        // Begin with a fallback to exercise propagation when an explicit label is selected.
        registry.RegisterDomain(new DomainManifest("Counter", "Counter", [], []));
        registry.RegisterDomain(first);
        registry.RegisterDomain(second);

        registry.GetManifests().ShouldHaveSingleItem().Name.ShouldBe(first.Name);
        CapturedLogEntry warning = logger.Entries.ShouldHaveSingleItem();
        warning.EventId.Name.ShouldBe("RegistryDisplayLabelConflict");
        warning.State["CurrentLabelDigest"].ShouldBeOfType<string>().ShouldStartWith("sha256:");
        warning.State["IncomingLabelDigest"].ShouldNotBe(warning.State["CurrentLabelDigest"]);
    }

    [Fact]
    public void AddHexalithFrontComposer_RegistersRegistry() {
        ServiceCollection services = new();
        _ = services.AddHexalithFrontComposer();
        using ServiceProvider sp = services.BuildServiceProvider();

        IFrontComposerRegistry registry = sp.GetRequiredService<IFrontComposerRegistry>();
        _ = registry.ShouldNotBeNull();
    }

    [Fact]
    public void AddHexalithFrontComposer_DoesNotForceLocalization_AdopterOwnsIt() {
        // Since 2026-04-15 Shell no longer FrameworkReferences Microsoft.AspNetCore.App
        // and no longer calls AddLocalization inside AddHexalithFrontComposer. The adopter is
        // expected to call services.AddLocalization() themselves when they need IStringLocalizer.
        ServiceCollection services = new();
        _ = services.AddHexalithFrontComposer();
        _ = services.AddLocalization();
        using ServiceProvider sp = services.BuildServiceProvider();

        IStringLocalizer<FrontComposerRegistryTests> localizer = sp.GetRequiredService<IStringLocalizer<FrontComposerRegistryTests>>();
        _ = localizer.ShouldNotBeNull();
    }

    [Fact]
    public void AddHexalithFrontComposer_WithFluxorOptions_BackwardCompatible() {
        // Parameterless call (backward compatible)
        ServiceCollection services1 = new();
        _ = services1.AddHexalithFrontComposer();
        using ServiceProvider sp1 = services1.BuildServiceProvider();
        _ = sp1.GetRequiredService<IFrontComposerRegistry>().ShouldNotBeNull();

        // Call with fluxor options
        ServiceCollection services2 = new();
        bool optionsInvoked = false;
        _ = services2.AddHexalithFrontComposer(o => optionsInvoked = true);
        using ServiceProvider sp2 = services2.BuildServiceProvider();
        _ = sp2.GetRequiredService<IFrontComposerRegistry>().ShouldNotBeNull();
        optionsInvoked.ShouldBeTrue();
    }

    [Fact]
    public void Registry_RegisterDomain_ManifestRetrievable() {
        ServiceCollection services = new();
        _ = services.AddHexalithFrontComposer();
        using ServiceProvider sp = services.BuildServiceProvider();

        IFrontComposerRegistry registry = sp.GetRequiredService<IFrontComposerRegistry>();
        DomainManifest manifest = new("Counter", "Counter", ["Counter.Domain.CounterProjection"], []);
        registry.RegisterDomain(manifest);

        IReadOnlyList<DomainManifest> manifests = registry.GetManifests();
        manifests.Count.ShouldBe(1);
        manifests[0].BoundedContext.ShouldBe("Counter");
        manifests[0].Projections.ShouldContain("Counter.Domain.CounterProjection");
    }

    [Fact]
    public void GetManifests_ReturnsSnapshot_NotLiveBackingList() {
        FrontComposerRegistry registry = new([], [], NullLogger<FrontComposerRegistry>.Instance);
        registry.RegisterDomain(new DomainManifest("Counter", "Counter", ["Counter.Projection"], ["Counter.CommandA"]));

        IReadOnlyList<DomainManifest> snapshot = registry.GetManifests();
        registry.RegisterDomain(new DomainManifest("Counter", "Counter", ["Counter.OtherProjection"], ["Counter.CommandB"]));

        snapshot[0].Commands.ShouldBe(["Counter.CommandA"]);
        registry.GetManifests()[0].Commands.ShouldContain("Counter.CommandB");
    }

    [Fact]
    public void RegisterDomain_MergeWithNullIncomingCollections_DoesNotThrow() {
        // H-F3 — the merge branch (second registration of a bounded context) must tolerate null
        // incoming Projections / Commands the same way Clone and ValidateManifests do; the previous
        // code threw ArgumentNullException from Concat under the registry lock at host startup.
        FrontComposerRegistry registry = new([], [], NullLogger<FrontComposerRegistry>.Instance);
        registry.RegisterDomain(new DomainManifest("Counter", "Counter", ["Counter.Projection"], ["Counter.CommandA"]));

        Should.NotThrow(() => registry.RegisterDomain(new DomainManifest("Counter", "Counter", null!, null!)));

        DomainManifest merged = registry.GetManifests().Single(m => m.BoundedContext == "Counter");
        merged.Projections.ShouldBe(["Counter.Projection"]);
        merged.Commands.ShouldBe(["Counter.CommandA"]);
    }

    [Fact]
    public void Registry_ReadsUseSnapshotsDuringConcurrentRegistration() {
        FrontComposerRegistry registry = new([], [], NullLogger<FrontComposerRegistry>.Instance);

        Parallel.For(0, 200, i => {
            registry.RegisterDomain(new DomainManifest(
                "Counter",
                "Counter",
                [$"Counter.Projection{i}"],
                [$"Counter.Command{i}"]));
            _ = registry.GetManifests();
            _ = registry.GetNavEntries();
            _ = registry.HasFullPageRoute($"Counter.Command{i}");
        });

        registry.GetManifests()[0].Commands.Count.ShouldBe(200);
    }

    [Fact]
    public void HasFullPageRoute_GeneratedMembership_DistinguishesCommandDensity() {
        FrontComposerRegistry registry = new([], [], NullLogger<FrontComposerRegistry>.Instance);
        registry.RegisterDomain(new DomainManifest(
            "Counter",
            "Counter",
            [],
            ["Counter.IncrementCommand", "Counter.ConfigureCounterCommand"]) {
            FullPageCommands = ["Counter.ConfigureCounterCommand"],
        });

        registry.HasFullPageRoute("Counter.IncrementCommand").ShouldBeFalse();
        registry.HasFullPageRoute("Counter.ConfigureCounterCommand").ShouldBeTrue();
        registry.HasFullPageRoute("Counter.UnknownCommand").ShouldBeFalse();
    }

    [Fact]
    public void HasFullPageRoute_LegacyManifest_AssumesRegisteredCommandIsReachable() {
        FrontComposerRegistry registry = new([], [], NullLogger<FrontComposerRegistry>.Instance);
        registry.RegisterDomain(new DomainManifest("Counter", "Counter", [], ["Counter.LegacyCommand"]));

        registry.HasFullPageRoute("Counter.LegacyCommand").ShouldBeTrue();
        registry.GetManifests().Single().FullPageCommands.ShouldBeNull();
    }

    [Fact]
    public void RegisterDomain_MergeLegacyAndGeneratedMetadata_PreservesPerCommandReachability() {
        FrontComposerRegistry registry = new([], [], NullLogger<FrontComposerRegistry>.Instance);
        registry.RegisterDomain(new DomainManifest("Counter", "Counter", [], ["Counter.LegacyCommand"]));
        registry.RegisterDomain(new DomainManifest(
            "Counter",
            "Counter",
            [],
            ["Counter.InlineCommand", "Counter.FullPageCommand"]) {
            FullPageCommands = ["Counter.FullPageCommand"],
        });

        DomainManifest merged = registry.GetManifests().Single();
        merged.FullPageCommands.ShouldBe(["Counter.LegacyCommand", "Counter.FullPageCommand"]);
        registry.HasFullPageRoute("Counter.LegacyCommand").ShouldBeTrue();
        registry.HasFullPageRoute("Counter.InlineCommand").ShouldBeFalse();
        registry.HasFullPageRoute("Counter.FullPageCommand").ShouldBeTrue();
    }

    [Fact]
    public void RegisterDomain_ClonesKnownEmptyMembership() {
        List<string> fullPageCommands = [];
        FrontComposerRegistry registry = new([], [], NullLogger<FrontComposerRegistry>.Instance);
        registry.RegisterDomain(new DomainManifest(
            "Counter",
            "Counter",
            [],
            ["Counter.InlineCommand"]) {
            FullPageCommands = fullPageCommands,
        });

        fullPageCommands.Add("Counter.InlineCommand");

        DomainManifest snapshot = registry.GetManifests().Single();
        snapshot.FullPageCommands.ShouldNotBeNull();
        snapshot.FullPageCommands.ShouldBeEmpty();
        registry.HasFullPageRoute("Counter.InlineCommand").ShouldBeFalse();
    }

    [Fact]
    public void RegisterDomain_ExplicitMetadataOverridesLegacyAssumptionInEitherOrder() {
        DomainManifest legacy = new("Counter", "Counter", [], ["Counter.InlineCommand"]);
        DomainManifest generated = new("Counter", "Counter", [], ["Counter.InlineCommand"]) {
            FullPageCommands = [],
        };

        FrontComposerRegistry legacyFirst = new([], [], NullLogger<FrontComposerRegistry>.Instance);
        legacyFirst.RegisterDomain(legacy);
        legacyFirst.RegisterDomain(generated);

        FrontComposerRegistry generatedFirst = new([], [], NullLogger<FrontComposerRegistry>.Instance);
        generatedFirst.RegisterDomain(generated);
        generatedFirst.RegisterDomain(legacy);

        legacyFirst.HasFullPageRoute("Counter.InlineCommand").ShouldBeFalse();
        generatedFirst.HasFullPageRoute("Counter.InlineCommand").ShouldBeFalse();
    }

    [Fact]
    public async Task InvalidStartupMembershipFailsHostStartWithoutBreakingRegistryResolution()
    {
        HostApplicationBuilder builder = Host.CreateApplicationBuilder();
        _ = builder.Services.AddHexalithFrontComposer();
        _ = builder.Services.AddHexalithFrontComposer();
        _ = builder.Services.AddSingleton(new DomainRegistrationAction(registry =>
        {
            registry.RegisterDomain(new DomainManifest("Counter", "Counter", [], ["Counter.KnownCommand"]));
            registry.RegisterDomain(new DomainManifest("Counter", "Counter", [], [])
            {
                FullPageCommands = ["Counter.UnknownCommand"],
            });
        }));

        using IHost host = builder.Build();
        IFrontComposerRegistry registry = host.Services.GetRequiredService<IFrontComposerRegistry>();
        registry.GetManifests().ShouldHaveSingleItem().Commands.ShouldBe(["Counter.KnownCommand"]);
        registry.HasFullPageRoute("Counter.UnknownCommand").ShouldBeFalse();
        host.Services.GetServices<IHostedService>()
            .OfType<FrontComposerAuthorizationPolicyCatalogValidator>()
            .ShouldHaveSingleItem();

        InvalidOperationException exception = await Should.ThrowAsync<InvalidOperationException>(() =>
            host.StartAsync(TestContext.Current.CancellationToken));

        exception.Message.ShouldContain("HFC1601");
        exception.Message.ShouldContain("Counter.UnknownCommand");
    }

    [Fact]
    public async Task InvalidStartupNavigationIsExcludedAndReportedWhenHostStarts()
    {
        HostApplicationBuilder builder = Host.CreateApplicationBuilder();
        _ = builder.Services.AddHexalithFrontComposer();
        _ = builder.Services.AddSingleton(new DomainRegistrationAction(registry =>
            registry.AddNavEntry(new FrontComposerNavEntry("Tenant Admin", "Tenants", "/admin"))));

        using IHost host = builder.Build();
        IFrontComposerRegistry registry = host.Services.GetRequiredService<IFrontComposerRegistry>();
        registry.GetNavEntries().ShouldBeEmpty();

        InvalidOperationException exception = await Should.ThrowAsync<InvalidOperationException>(() =>
            host.StartAsync(TestContext.Current.CancellationToken));

        exception.Message.ShouldContain("HFC1601");
        exception.Message.ShouldContain("route-safe bounded context");
    }

    [Fact]
    public async Task StartupRejectsDuplicateCommandOwnershipWithEveryContext() {
        string command = typeof(IncrementCommand).FullName!;
        HostApplicationBuilder builder = Host.CreateApplicationBuilder();
        _ = builder.Services.AddHexalithFrontComposer();
        foreach (string context in new[] { "Zebra", "Middle", "Alpha" }) {
            _ = builder.Services.AddSingleton(new DomainRegistrationAction(registry =>
                registry.RegisterDomain(new DomainManifest(context, context, [], [command]))));
        }

        using IHost host = builder.Build();
        IFrontComposerRegistry registry = host.Services.GetRequiredService<IFrontComposerRegistry>();
        registry.GetManifests().Count.ShouldBe(3);
        Should.Throw<InvalidOperationException>(() => registry.HasFullPageRoute(command))
            .Message.ShouldContain("HFC1601");
        IFrontComposerCommandPolicyRegistry policyRegistry = registry.ShouldBeAssignableTo<IFrontComposerCommandPolicyRegistry>();
        Should.Throw<InvalidOperationException>(() => policyRegistry.TryGetCommandPolicy(command, out _, out _))
            .Message.ShouldContain("HFC1601");

        InvalidOperationException exception = await Should.ThrowAsync<InvalidOperationException>(() =>
            host.StartAsync(TestContext.Current.CancellationToken));

        exception.Message.ShouldContain("HFC1601");
        exception.Message.ShouldContain($"{command} [Alpha, Middle, Zebra]");
    }

    [Fact]
    public async Task StartupRejectsDuplicateCommandOwnershipFromCustomRegistry() {
        string command = typeof(IncrementCommand).FullName!;
        HostApplicationBuilder builder = Host.CreateApplicationBuilder();
        IFrontComposerRegistry registry = Substitute.For<IFrontComposerRegistry>();
        registry.GetManifests().Returns([
            new DomainManifest("Beta", "Beta", [], [command]),
            new DomainManifest("Alpha", "Alpha", [], [command]),
        ]);
        _ = builder.Services.AddHexalithFrontComposer();
        _ = builder.Services.AddSingleton(registry);

        using IHost host = builder.Build();

        InvalidOperationException exception = await Should.ThrowAsync<InvalidOperationException>(() =>
            host.StartAsync(TestContext.Current.CancellationToken));

        exception.Message.ShouldContain("HFC1601");
        exception.Message.ShouldContain($"{command} [Alpha, Beta]");
    }

    [Fact]
    public void LateCrossContextRegistrationIsRejectedWithoutPublishingIt() {
        string command = typeof(IncrementCommand).FullName!;
        FrontComposerRegistry registry = new([], [], NullLogger<FrontComposerRegistry>.Instance);
        registry.RegisterDomain(new DomainManifest("Alpha", "Alpha", [], [command]) {
            FullPageCommands = [],
        });
        registry.RegisterDomain(new DomainManifest("Beta", "Beta", [], []));

        InvalidOperationException exception = Should.Throw<InvalidOperationException>(() =>
            registry.RegisterDomain(new DomainManifest("Beta", "Beta", [], [command])));

        exception.Message.ShouldContain("HFC1601");
        exception.Message.ShouldContain($"{command} [Alpha, Beta]");
        registry.GetManifests().Single(manifest => manifest.BoundedContext == "Beta").Commands.ShouldBeEmpty();
        registry.HasFullPageRoute(command).ShouldBeFalse();
    }

    [Fact]
    public void RegisterDomain_LateInvalidFullPageMembership_ThrowsHfc1601() {
        FrontComposerRegistry registry = new([], [], NullLogger<FrontComposerRegistry>.Instance);
        DomainManifest invalid = new("Counter", "Counter", [], ["Counter.KnownCommand"]) {
            FullPageCommands = ["Counter.UnknownCommand"],
        };

        InvalidOperationException exception = Should.Throw<InvalidOperationException>(() => registry.RegisterDomain(invalid));

        exception.Message.ShouldContain("HFC1601");
        registry.GetManifests().ShouldBeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("home")]
    [InlineData("ADMIN")]
    [InlineData("me")]
    [InlineData("commands")]
    [InlineData("no-party-binding")]
    [InlineData("global-administrators")]
    [InlineData("sales reports")]
    [InlineData("sales/reports")]
    [InlineData("sales%2Freports")]
    [InlineData(".hidden")]
    public void RegisterDomain_RejectsMissingOrHostOwnedModuleAlias(string boundedContext) {
        Hexalith.FrontComposer.Shell.Options.FrontComposerRouteOptions routes = new();
        routes.ReservedSegments.UnionWith(["admin", "me", "no-party-binding", "global-administrators"]);
        FrontComposerRegistry registry = new([], [], NullLogger<FrontComposerRegistry>.Instance,
            Microsoft.Extensions.Options.Options.Create(routes));

        InvalidOperationException exception = Should.Throw<InvalidOperationException>(() =>
            registry.RegisterDomain(new DomainManifest("Invalid", boundedContext, [], [])));

        exception.Message.ShouldContain("HFC1601");
        registry.GetManifests().ShouldBeEmpty();
    }

    [Fact]
    public void RegisterDomain_RejectsCaseCollidingModuleAliases() {
        FrontComposerRegistry registry = new([], [], NullLogger<FrontComposerRegistry>.Instance);
        registry.RegisterDomain(new DomainManifest("Sales", "Sales", [], []));

        InvalidOperationException exception = Should.Throw<InvalidOperationException>(() =>
            registry.RegisterDomain(new DomainManifest("Sales", "sales", [], [])));

        exception.Message.ShouldContain("HFC1601");
        registry.GetManifests().Count.ShouldBe(1);
    }

    [Theory]
    [InlineData("/sales", "/admin/users")]
    [InlineData("/sales", "/sales/a/b")]
    [InlineData("/sales", "/sales/")]
    [InlineData("/orders", "/sales/summary")]
    public void RegisterDomain_RejectsCanonicalAliasesOutsideTheirModule(string source, string target) {
        FrontComposerRegistry registry = new([], [], NullLogger<FrontComposerRegistry>.Instance);

        InvalidOperationException exception = Should.Throw<InvalidOperationException>(() =>
            registry.RegisterDomain(new DomainManifest("Sales", "sales", [], []) {
                CanonicalRouteAliases = new Dictionary<string, string> { [source] = target },
            }));

        exception.Message.ShouldContain("HFC1601");
        registry.GetManifests().ShouldBeEmpty();
    }

    [Fact]
    public void RegisterDomain_AcceptsRootAndQueryAliasesAndKeepsBothWhenRegistrationsMerge() {
        FrontComposerRegistry registry = new([], [], NullLogger<FrontComposerRegistry>.Instance);
        registry.RegisterDomain(new DomainManifest("Sales", "sales", [], []) {
            CanonicalRouteAliases = new Dictionary<string, string> { ["/"] = "/sales/summary" },
        });
        registry.RegisterDomain(new DomainManifest("Sales", "sales", [], []) {
            CanonicalRouteAliases = new Dictionary<string, string> { ["/sales?tab=history"] = "/sales/history" },
        });

        IReadOnlyDictionary<string, string> aliases = registry.GetManifests().ShouldHaveSingleItem().CanonicalRouteAliases;
        aliases.Count.ShouldBe(2);
        aliases["/"].ShouldBe("/sales/summary");
        aliases["/SALES?tab=history"].ShouldBe("/sales/history");
    }

    private sealed class CollectingLoggerProvider : ILoggerProvider {
        private readonly List<string> _messages = [];
        private readonly List<EventId> _eventIds = [];

        public IReadOnlyList<string> Messages => _messages;
        public IReadOnlyList<EventId> EventIds => _eventIds;

        public ILogger CreateLogger(string categoryName) => new CollectingLogger(_messages, _eventIds);

        public void Dispose() {
        }

        private sealed class CollectingLogger(List<string> messages, List<EventId> eventIds) : ILogger {

            public IDisposable BeginScope<TState>(TState state)
                where TState : notnull
                => NullScope.Instance;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter) {
                eventIds.Add(eventId);
                messages.Add(formatter(state, exception));
            }
        }

        private sealed class NullScope : IDisposable {
            public static readonly NullScope Instance = new();

            public void Dispose() {
            }
        }
    }
}
