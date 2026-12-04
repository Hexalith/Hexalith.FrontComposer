using System.Reflection;

using Hexalith.FrontComposer.Contracts.Schema;
using Hexalith.FrontComposer.Mcp.Extensions;
using Hexalith.FrontComposer.Mcp.Schema;

using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Schema;

/// <summary>
/// AC4 / T1 — trusted baseline resolver. Memory rule "optional security parameters are an
/// anti-pattern" + AC4 require the resolver to consume only typed package-owned identifiers
/// (<see cref="SchemaBaselineProvenance"/> P-17 safe-identifier validated). Client-supplied paths,
/// path-traversal segments, absolute paths, and untrusted generated output must be rejected
/// before any comparison.
/// </summary>
public sealed class SchemaBaselineResolverTests {
    [Fact]
    public void Resolver_TypeExists_AndHasExpectedShape() {
        Type? resolver = TryFindResolverType();
        _ = resolver.ShouldNotBeNull(
            "AC4 / T1 require an ISchemaBaselineProvider (or extension of ISkillCorpusBaselineProvider). "
            + "Implement T1 before unskipping.");

        // Method shape: TryResolve(SchemaContractFamily, string packageOwner, string fixtureId, out SchemaBaselineSnapshot? snapshot)
        MethodInfo? tryResolve = resolver!.GetMethod("TryResolve", BindingFlags.Public | BindingFlags.Instance);
        _ = tryResolve.ShouldNotBeNull();
        ParameterInfo[] parameters = tryResolve!.GetParameters();
        parameters.Length.ShouldBe(4);
        parameters[0].ParameterType.ShouldBe(typeof(SchemaContractFamily));
        parameters[1].ParameterType.ShouldBe(typeof(string));
        parameters[2].ParameterType.ShouldBe(typeof(string));
        parameters[3].IsOut.ShouldBeTrue();
    }

    [Fact]
    public void AddFrontComposerMcp_RegistersBaselineProviderAsScoped() {
        // CK4-P3: the prior `Resolver_TypeExists_AndIsRegisteredAsScopedDi` test name promised
        // scoped-DI verification but the body inspected only type existence. Per AC4 / T1 the
        // baseline provider must be registered as scoped so per-request `RequestServices` scoping
        // works (see SchemaNegotiationRuntimeGate `LogAndReturn` chunk-2 patch). This test now
        // pins the lifetime so a regression to singleton fails loudly.
        ServiceCollection services = [];
        // AddFrontComposerMcp probes the service collection for tenant/visibility gates and fails
        // closed if absent. Register the AllowAll variants up front so the probe succeeds.
        _ = services.AddSingleton<IFrontComposerMcpTenantToolGate, AllowAllMcpTenantToolGate>();
        _ = services.AddSingleton<IFrontComposerMcpResourceVisibilityGate, AllowAllResourceVisibilityGate>();

        // Provide a minimal manifest so the descriptor registry can be activated by the probe inside
        // AddFrontComposerMcp.
        _ = services.AddFrontComposerMcp(options => options.Manifests.Add(new Hexalith.FrontComposer.Contracts.Mcp.McpManifest(
            "frontcomposer.mcp.v1",
            [],
            [])));

        ServiceDescriptor? descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(ISchemaBaselineProvider));
        _ = descriptor.ShouldNotBeNull(
            "AC4 / T1: AddFrontComposerMcp must register an ISchemaBaselineProvider.");
        descriptor!.Lifetime.ShouldBe(
            ServiceLifetime.Scoped,
            "AC4: ISchemaBaselineProvider must be scoped so per-request RequestServices flows enrichers / tenant context.");
    }

    [Fact]
    public void Resolver_RejectsClientSuppliedFilesystemHints() {
        // AC4: a caller-supplied package owner that looks like a filesystem path must not resolve
        // to anything. SchemaBaselineProvenance P-17 already rejects "../" via SafeIdentifier; the
        // resolver must surface that as a TryResolve=false (no exception escapes to the agent).
        var resolver = ResolverInvoker.CreateOrSkip();

        resolver.TryResolve(SchemaContractFamily.ProjectionResource, "../etc/passwd", "baseline-known-v1")
            .Resolved.ShouldBeFalse("AC4 forbids path-traversal segments in package owner.");
        resolver.TryResolve(SchemaContractFamily.ProjectionResource, "Hexalith.FrontComposer", "../baseline")
            .Resolved.ShouldBeFalse("AC4 forbids path-traversal segments in fixture id.");
        resolver.TryResolve(SchemaContractFamily.ProjectionResource, "Hexalith.FrontComposer", "/abs/path/v1")
            .Resolved.ShouldBeFalse("AC4 forbids absolute paths in fixture id.");
    }

    [Fact]
    public void Resolver_RejectsCallerSuppliedAbsolutePathsForPackageOwner() {
        var resolver = ResolverInvoker.CreateOrSkip();

        resolver.TryResolve(SchemaContractFamily.ProjectionResource, "C:/Users/agent/inj.json", "baseline-known-v1")
            .Resolved.ShouldBeFalse();
        resolver.TryResolve(SchemaContractFamily.ProjectionResource, @"\\unc\share\inj", "baseline-known-v1")
            .Resolved.ShouldBeFalse();
    }

    [Theory]
    [InlineData(128, true)]
    [InlineData(129, false)]
    public void BaselineIdentifierAcceptsUpTo128Characters(int length, bool expected) {
        InMemorySchemaBaselineProvider.IsSafeIdentifier(new string('a', length)).ShouldBe(expected);
    }

    [Theory]
    [InlineData("x")]
    [InlineData("9")]
    [InlineData("Hexalith.FrontComposer")]
    [InlineData("baseline-known-v1")]
    [InlineData("Package.Owner_v2-9")]
    public void BaselineIdentifierAcceptsAlphanumericsAndSingleInteriorSeparators(string identifier)
    {
        InMemorySchemaBaselineProvider.IsSafeIdentifier(identifier).ShouldBeTrue();
    }

    [Theory]
    [InlineData("a.")]
    [InlineData("a_")]
    [InlineData("a-")]
    [InlineData("a..b")]
    [InlineData("a_-b")]
    [InlineData("a-.-.-.-...x")]
    [InlineData("a\0b")]
    [InlineData("a\u00A0b")]
    [InlineData("a\u200Bb")]
    [InlineData(@"safe\..\baseline")]
    public void MalformedIdentifierFailsValidationAndReturnsNoSnapshot(string identifier)
    {
        InMemorySchemaBaselineProvider.IsSafeIdentifier(identifier).ShouldBeFalse();

        // The empty store can only establish that neither argument position yields a snapshot.
        var resolver = new InMemorySchemaBaselineProvider();
        resolver.TryResolve(SchemaContractFamily.ProjectionResource, identifier, "baseline-known-v1", out var snapshot).ShouldBeFalse();
        snapshot.ShouldBeNull();
        resolver.TryResolve(SchemaContractFamily.ProjectionResource, "Hexalith.FrontComposer", identifier, out snapshot).ShouldBeFalse();
        snapshot.ShouldBeNull();
    }

    [Fact]
    public void PublicProvenanceStillAcceptsTrailingSeparatorsThatLocalLookupRejects()
    {
        const string PackageOwner = "Hexalith.FrontComposer.";
        const string FixtureId = "baseline-known-v1_";
        var provenance = new SchemaBaselineProvenance(
            SchemaContractFamily.ProjectionResource,
            "frontcomposer.projection-resource.v1",
            SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1,
            PackageOwner,
            FixtureId,
            requiresMigrationGuide: false);

        provenance.PackageOwner.ShouldBe(PackageOwner);
        provenance.FixtureId.ShouldBe(FixtureId);
        InMemorySchemaBaselineProvider.IsSafeIdentifier(provenance.PackageOwner).ShouldBeFalse();
        InMemorySchemaBaselineProvider.IsSafeIdentifier(provenance.FixtureId).ShouldBeFalse();
    }

    [Fact]
    public void Resolver_RejectsExternalPackageOwners() {
        // AC4: only package-owned identifiers are accepted. A different package owner must not
        // resolve, even if the safe-identifier pattern accepts the string.
        var resolver = ResolverInvoker.CreateOrSkip();

        resolver.TryResolve(SchemaContractFamily.ProjectionResource, "Contoso.NotShipped", "baseline-known-v1")
            .Resolved.ShouldBeFalse("Resolver must whitelist package owners shipped with HFC, not honor any safe-identifier string.");
    }

    [Fact]
    public void Resolver_WithoutHostRegistration_ReportsBaselineUnavailable() {
        var resolver = ResolverInvoker.CreateOrSkip();
        ResolverInvoker.Outcome outcome = resolver.TryResolve(
            SchemaContractFamily.ProjectionResource,
            "Hexalith.FrontComposer",
            "baseline-known-v1");

        outcome.Resolved.ShouldBeFalse("The default provider has no shipped baseline snapshots.");
        outcome.Snapshot.ShouldBeNull();
    }

    [Fact]
    public void Resolver_RejectsNullOrWhitespaceArguments() {
        var resolver = ResolverInvoker.CreateOrSkip();

        resolver.TryResolve(SchemaContractFamily.ProjectionResource, "", "baseline-known-v1")
            .Resolved.ShouldBeFalse();
        resolver.TryResolve(SchemaContractFamily.ProjectionResource, "Hexalith.FrontComposer", "")
            .Resolved.ShouldBeFalse();
        resolver.TryResolve(SchemaContractFamily.ProjectionResource, "   ", "baseline-known-v1")
            .Resolved.ShouldBeFalse();
    }

    private static Type? TryFindResolverType() => typeof(ISchemaBaselineProvider);

    private sealed class ResolverInvoker {
        private readonly object _instance;
        private readonly MethodInfo _tryResolve;

        private ResolverInvoker(object instance, MethodInfo tryResolve) {
            _instance = instance;
            _tryResolve = tryResolve;
        }

        public static ResolverInvoker CreateOrSkip() {
            Type? resolver = TryFindResolverType() ?? throw new InvalidOperationException(
                    "AC4 / T1 require ISchemaBaselineProvider; implement T1 before unskipping.");
            object instance;
            if (resolver.IsInterface) {
                instance = new InMemorySchemaBaselineProvider();
            }
            else {
                instance = Activator.CreateInstance(resolver)!;
            }

            MethodInfo? tryResolve = resolver.GetMethod("TryResolve", BindingFlags.Public | BindingFlags.Instance);
            _ = tryResolve.ShouldNotBeNull();
            return new ResolverInvoker(instance, tryResolve!);
        }

        public Outcome TryResolve(SchemaContractFamily family, string packageOwner, string fixtureId) {
            object?[] args = [family, packageOwner, fixtureId, null];
            bool ok = (bool)_tryResolve.Invoke(_instance, args)!;
            return new Outcome(ok, args[3] as SchemaBaselineSnapshot);
        }

        public sealed record Outcome(bool Resolved, SchemaBaselineSnapshot? Snapshot);
    }
}
