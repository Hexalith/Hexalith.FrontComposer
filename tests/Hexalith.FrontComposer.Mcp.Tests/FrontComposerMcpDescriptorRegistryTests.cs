using System.Security.Claims;

using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Mcp.Extensions;
using Hexalith.FrontComposer.Mcp.Invocation;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests;

/// <summary>
/// Verifies registration-time normalized command-name collision detection in
/// <see cref="FrontComposerMcpDescriptorRegistry"/>.
/// </summary>
public sealed class FrontComposerMcpDescriptorRegistryTests
{
    /// <summary>
    /// Rejects distinct command protocol names across manifests that collapse to the same
    /// non-empty normalized matching key.
    /// </summary>
    /// <param name="firstProtocolName">First command protocol name.</param>
    /// <param name="secondProtocolName">Second command protocol name colliding after normalization.</param>
    [Theory]
    [InlineData("billing_create_invoice", "billing.create-invoice")]
    [InlineData("Billing.PayInvoice", "Billing.Pay_Invoice")]
    [InlineData("billing.create_invoice", "billing.createinvoice")]
    [InlineData("billing.create", " billing.create ")]
    [InlineData("billing.create", "\uFF42illing.create")]
    public void ConstructorRejectsNormalizedCommandNameCollisionsAcrossManifests(
        string firstProtocolName,
        string secondProtocolName)
    {
        ServiceCollection services = new();
        _ = services.AddSingleton<IFrontComposerMcpTenantToolGate, AllowAllMcpTenantToolGate>();
        _ = services.AddSingleton<IFrontComposerMcpResourceVisibilityGate, AllowAllResourceVisibilityGate>();
        _ = services.AddFrontComposerMcp(options =>
        {
            options.Manifests.Add(CreateManifest(CreateCommand(firstProtocolName)));
            options.Manifests.Add(CreateManifest(CreateCommand(secondProtocolName)));
        });

        using ServiceProvider provider = services.BuildServiceProvider();
        FrontComposerMcpException ex = Should.Throw<FrontComposerMcpException>(() =>
            provider.GetRequiredService<FrontComposerMcpDescriptorRegistry>());

        ex.Category.ShouldBe(FrontComposerMcpFailureCategory.DuplicateDescriptor);
        ex.Message.ShouldNotContain(firstProtocolName);
        ex.Message.ShouldNotContain(secondProtocolName);
    }

    /// <summary>
    /// Rejects distinct command protocol names within a single manifest when they collapse to
    /// the same non-empty normalized matching key.
    /// </summary>
    [Fact]
    public void ConstructorRejectsNormalizedCommandNameCollisionWithinSingleManifest()
    {
        FrontComposerMcpOptions options = new();
        options.Manifests.Add(CreateManifest(
            CreateCommand("billing_create_invoice"),
            CreateCommand("billing.create-invoice")));

        FrontComposerMcpException ex = Should.Throw<FrontComposerMcpException>(() =>
            new FrontComposerMcpDescriptorRegistry(Options.Create(options)));

        ex.Category.ShouldBe(FrontComposerMcpFailureCategory.DuplicateDescriptor);
    }

    /// <summary>
    /// Rejects normalized command-name collisions even when descriptors belong to different
    /// bounded contexts or authorization policies so visibility gates cannot mask manifest collisions.
    /// </summary>
    [Fact]
    public void ConstructorRejectsNormalizedCommandNameCollisionAcrossPoliciesAndBoundedContexts()
    {
        FrontComposerMcpOptions options = new();
        options.Manifests.Add(CreateManifest(
            CreateCommand("billing_create_invoice", boundedContext: "Billing", authorizationPolicyName: null),
            CreateCommand("billing.create-invoice", boundedContext: "Sales", authorizationPolicyName: "RestrictedPolicy")));

        FrontComposerMcpException ex = Should.Throw<FrontComposerMcpException>(() =>
            new FrontComposerMcpDescriptorRegistry(Options.Create(options)));

        ex.Category.ShouldBe(FrontComposerMcpFailureCategory.DuplicateDescriptor);
    }

    /// <summary>
    /// Rejects normalized command-name collisions during endpoint mapping startup.
    /// </summary>
    [Fact]
    public void MapFrontComposerMcpRejectsNormalizedCommandNameCollisionAtStartup()
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Environment.EnvironmentName = "Development";
        _ = builder.Services.AddSingleton<IFrontComposerMcpTenantToolGate, AllowAllMcpTenantToolGate>();
        _ = builder.Services.AddSingleton<IFrontComposerMcpResourceVisibilityGate, AllowAllResourceVisibilityGate>();
        _ = builder.Services.AddAuthentication(FrontComposerMcpAuthenticationDefaults.ApiKeyScheme)
            .AddFrontComposerMcpApiKey();
        _ = builder.Services.AddAuthorization();
        _ = builder.Services.AddFrontComposerMcp(options =>
        {
            options.Manifests.Add(CreateManifest(CreateCommand("billing_create_invoice")));
            options.Manifests.Add(CreateManifest(CreateCommand("billing.create-invoice")));
        });

        using WebApplication app = builder.Build();
        FrontComposerMcpException ex = Should.Throw<FrontComposerMcpException>(() => app.MapFrontComposerMcp());

        ex.Category.ShouldBe(FrontComposerMcpFailureCategory.DuplicateDescriptor);
    }

    /// <summary>
    /// Allows descriptors whose protocol names normalize to empty/unsupported forms without
    /// treating them as normalized-name collisions while keeping them excluded from the visible catalog.
    /// </summary>
    /// <returns>A task representing the asynchronous test execution.</returns>
    [Fact]
    public async Task ConstructorAllowsUnsupportedAndEmptyNormalizedNamesWithoutFalseCollision()
    {
        McpCommandDescriptor valid = CreateCommand("Billing.PayInvoice");
        McpCommandDescriptor controlVariant = CreateCommand("Billing.PayInvoice\u0001");
        McpCommandDescriptor secondControl = CreateCommand("Billing.Void\u0001");
        McpCommandDescriptor punctuationOnlyFirst = CreateCommand("---");
        McpCommandDescriptor punctuationOnlySecond = CreateCommand("___");

        ServiceCollection services = new();
        _ = services.Configure<FrontComposerMcpOptions>(options =>
            options.Manifests.Add(CreateManifest(
                valid,
                controlVariant,
                secondControl,
                punctuationOnlyFirst,
                punctuationOnlySecond)));
        _ = services.AddSingleton<FrontComposerMcpDescriptorRegistry>();
        _ = services.AddSingleton<FrontComposerMcpToolAdmissionService>();
        _ = services.AddSingleton<IFrontComposerMcpTenantToolGate, AllowAllMcpTenantToolGate>();
        _ = services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        IFrontComposerMcpAgentContextAccessor accessor = Substitute.For<IFrontComposerMcpAgentContextAccessor>();
        _ = accessor.GetContext().Returns(new FrontComposerMcpAgentContext(
            "tenant-a",
            "agent-a",
            new ClaimsPrincipal(new ClaimsIdentity("test"))));
        _ = services.AddScoped(_ => accessor);

        await using ServiceProvider provider = services.BuildServiceProvider();
        FrontComposerMcpDescriptorRegistry registry = provider.GetRequiredService<FrontComposerMcpDescriptorRegistry>();

        registry.GetNormalizedName(valid).ShouldBe("billingpayinvoice");
        registry.GetNormalizedName(controlVariant).ShouldBeEmpty();
        registry.GetNormalizedName(secondControl).ShouldBeEmpty();
        registry.GetNormalizedName(punctuationOnlyFirst).ShouldBeEmpty();
        registry.GetNormalizedName(punctuationOnlySecond).ShouldBeEmpty();

        FrontComposerMcpToolAdmissionService admission = provider.GetRequiredService<FrontComposerMcpToolAdmissionService>();
        McpVisibleToolCatalog catalog = await admission.BuildVisibleCatalogAsync(TestContext.Current.CancellationToken);

        catalog.Tools.Select(t => t.Name).ShouldBe(["Billing.PayInvoice"]);
    }

    /// <summary>
    /// Registers distinct non-colliding normalized command names and returns the unique
    /// matching suggestion when a separator-variant name is requested.
    /// </summary>
    /// <returns>A task representing the asynchronous test execution.</returns>
    [Fact]
    public async Task DistinctNormalizedCommandNamesRegisterAndProduceDeterministicSuggestion()
    {
        ServiceCollection services = new();
        _ = services.Configure<FrontComposerMcpOptions>(options =>
            options.Manifests.Add(CreateManifest(
                CreateCommand("billing_create_invoice"),
                CreateCommand("billing_cancel_invoice"))));
        _ = services.AddSingleton<FrontComposerMcpDescriptorRegistry>();
        _ = services.AddSingleton<FrontComposerMcpToolAdmissionService>();
        _ = services.AddSingleton<IFrontComposerMcpTenantToolGate, AllowAllMcpTenantToolGate>();
        _ = services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        IFrontComposerMcpAgentContextAccessor accessor = Substitute.For<IFrontComposerMcpAgentContextAccessor>();
        _ = accessor.GetContext().Returns(new FrontComposerMcpAgentContext(
            "tenant-a",
            "agent-a",
            new ClaimsPrincipal(new ClaimsIdentity("test"))));
        _ = services.AddScoped(_ => accessor);

        await using ServiceProvider provider = services.BuildServiceProvider();
        FrontComposerMcpToolAdmissionService admission = provider.GetRequiredService<FrontComposerMcpToolAdmissionService>();

        McpToolResolutionResult resolution = await admission.ResolveAsync(
            "billing.create-invoice",
            TestContext.Current.CancellationToken);

        resolution.Accepted.ShouldBeFalse();
        resolution.Category.ShouldBe(FrontComposerMcpFailureCategory.UnknownTool);
        _ = resolution.Suggestion.ShouldNotBeNull();
        resolution.Suggestion!.Name.ShouldBe("billing_create_invoice");
        resolution.Suggestion.Score.ShouldBe(100);
    }

    private static McpManifest CreateManifest(params McpCommandDescriptor[] commands)
        => new("frontcomposer.mcp.v1", commands, []);

    private static McpCommandDescriptor CreateCommand(
        string protocolName,
        string boundedContext = "Billing",
        string? authorizationPolicyName = null)
        => new(
            protocolName,
            typeof(object).FullName!,
            boundedContext,
            "Sample command",
            "Executes a sample command.",
            authorizationPolicyName,
            [],
            []);
}
