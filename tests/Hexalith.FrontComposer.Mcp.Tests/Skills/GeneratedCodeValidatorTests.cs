using System.Text.RegularExpressions;

using Hexalith.FrontComposer.Mcp.Skills;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Skills;

public sealed class GeneratedCodeValidatorTests {
    [Fact]
    public void Validator_AcceptsGoodGeneratedBoundedContextShape() {
        GeneratedCodeValidationResult result = GeneratedBoundedContextValidator.Validate(CreateValidContext());

        result.IsValid.ShouldBeTrue();
        result.Diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public void ValidatorAcceptsQualifiedAttributesAndGenericRegistrationInvocation()
    {
        GeneratedCodeFile[] input = CreateValidContext();
        input[1] = new("Billing/Commands.cs", """
            [type: global::Hexalith.FrontComposer.Contracts.Attributes.CommandAttribute]
            public partial record class CreateInvoiceCommand(string MessageId);
            """);
        input[2] = new("Billing/Projections.cs", """
            [global::Hexalith.FrontComposer.Contracts.Attributes.Projection]
            public partial record InvoiceProjection(string InvoiceNumber);
            """);
        input[3] = new("Billing/Program.cs", "builder.Services.AddBillingFrontComposer<InvoiceProjection>();");
        input[4] = new("Billing/Rules.cs", """
            public sealed class CreateInvoiceCommandValidator
            {
                public bool IsValid(CreateInvoiceCommand command) => command.MessageId.Length > 0;
            }
            """);
        input[5] = new("Billing.Tests/Scenarios.cs", """
            public sealed class CreateInvoiceScenarios
            {
                [method: global::Xunit.TheoryAttribute]
                [global::Xunit.InlineData("id")]
                public void AcceptsValidMessageId(string id) => global::Xunit.Assert.NotEmpty(id);
            }
            """);

        GeneratedCodeValidationResult result = GeneratedBoundedContextValidator.Validate(input);

        result.Diagnostics.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(1, "// [Command] class CreateInvoiceCommand {}", GeneratedCodeFailureCategory.InvalidAttribute)]
    [InlineData(1, "[Command] class {}", GeneratedCodeFailureCategory.InvalidAttribute)]
    [InlineData(1, "[assembly: Command] public class CreateInvoiceCommand {}", GeneratedCodeFailureCategory.InvalidAttribute)]
    [InlineData(1, "[Command] public class CreateInvoiceCommand {}", GeneratedCodeFailureCategory.InvalidAttribute)]
    [InlineData(1, "[Command] public partial class CreateInvoiceCommand { int i = ; }", GeneratedCodeFailureCategory.InvalidAttribute)]
    [InlineData(1, "[Command] public partial record struct CreateInvoiceCommand(string MessageId);", GeneratedCodeFailureCategory.InvalidAttribute)]
    [InlineData(2, "class Sample { const string Source = \"[Projection] class InvoiceProjection {}\"; }", GeneratedCodeFailureCategory.InvalidAttribute)]
    [InlineData(2, "[Other.Projection] public partial class InvoiceProjection {}", GeneratedCodeFailureCategory.InvalidAttribute)]
    [InlineData(3, "// services.AddBillingFrontComposer();", GeneratedCodeFailureCategory.MissingRegistration)]
    [InlineData(3, "const string Source = \"services.AddBillingFrontComposer();\";", GeneratedCodeFailureCategory.MissingRegistration)]
    [InlineData(3, "static class R { public static int AddBillingFrontComposer() => 42; }", GeneratedCodeFailureCategory.MissingRegistration)]
    [InlineData(3, "static class R { public static IServiceCollection AddBillingFrontComposer(this IServiceCollection services) {} }", GeneratedCodeFailureCategory.MissingRegistration)]
    [InlineData(4, "", GeneratedCodeFailureCategory.ValidationShape)]
    [InlineData(4, "class CreateInvoiceCommandValidator { /* Validation goes here. */ }", GeneratedCodeFailureCategory.ValidationShape)]
    [InlineData(4, "class CreateInvoiceCommandValidator { public CreateInvoiceCommandValidator() {} }", GeneratedCodeFailureCategory.ValidationShape)]
    [InlineData(5, "// [Fact] public void AcceptsValidCommand() {}", GeneratedCodeFailureCategory.TestScaffold)]
    [InlineData(5, "class Tests { [Fact] public void BrokenTest() { int i = ; } }", GeneratedCodeFailureCategory.TestScaffold)]
    [InlineData(5, "class Tests { [return: Fact] public bool LooksLikeATest() => true; }", GeneratedCodeFailureCategory.TestScaffold)]
    [InlineData(5, "class Tests { [Fact] public void NeedsArgument(string id) => Xunit.Assert.NotEmpty(id); }", GeneratedCodeFailureCategory.TestScaffold)]
    [InlineData(5, "class Tests { [Other.Theory] public void WrongTheory(string id) => Xunit.Assert.NotEmpty(id); }", GeneratedCodeFailureCategory.TestScaffold)]
    public void ValidatorRejectsMarkersWithoutRequiredSourceStructure(
        int fileIndex,
        string source,
        GeneratedCodeFailureCategory category)
    {
        GeneratedCodeFile[] input = CreateValidContext();
        input[fileIndex] = input[fileIndex] with { Content = source };

        GeneratedCodeValidationResult result = GeneratedBoundedContextValidator.Validate(input);

        result.IsValid.ShouldBeFalse();
        result.Diagnostics.ShouldHaveSingleItem().Category.ShouldBe(category);
    }

    [Fact]
    public void Validator_AcceptsTargetFrameworkElementInCsproj() {
        // P-3: <TargetFramework> must NOT collide with the <Target> denylist — every real
        // SDK-style csproj declares a TargetFramework, and the prior substring match rejected
        // them all.
        GeneratedCodeValidationResult result = GeneratedBoundedContextValidator.Validate([
            new GeneratedCodeFile("Billing/Billing.csproj", """
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFramework>net10.0</TargetFramework>
                    <TargetFrameworks>net10.0;net9.0</TargetFrameworks>
                  </PropertyGroup>
                  <ItemGroup>
                    <PackageReference Include="Hexalith.FrontComposer.Contracts" Version="1.0.0" />
                  </ItemGroup>
                </Project>
                """),
        ]);

        result.Diagnostics.ShouldNotContain(d => d.Category == GeneratedCodeFailureCategory.PackageBoundary);
    }

    [Theory]
    [InlineData("<Target Name=\"Bad\"><Exec Command=\"curl https://example.test\" /></Target>", GeneratedCodeFailureCategory.PackageBoundary)]
    [InlineData("<PackageReference Include=\"Newtonsoft.Json\" Version=\"13.0.3\" />", GeneratedCodeFailureCategory.PackageBoundary)]
    [InlineData("<PackageReference Version=\"13.0.3\" Include=\"Newtonsoft.Json\" />", GeneratedCodeFailureCategory.PackageBoundary)]
    [InlineData("<PackageReference Update=\"Newtonsoft.Json\" Version=\"13.0.0\" />", GeneratedCodeFailureCategory.PackageBoundary)]
    [InlineData("<Import Project=\"..\\build\\local.targets\" />", GeneratedCodeFailureCategory.PackageBoundary)]
    [InlineData("<UsingTask AssemblyFile=\"evil.dll\" TaskName=\"Evil\" />", GeneratedCodeFailureCategory.PackageBoundary)]
    [InlineData("<Choose><When Condition=\"true\"><PropertyGroup /></When></Choose>", GeneratedCodeFailureCategory.PackageBoundary)]
    [InlineData("<Sdk Name=\"Evil.Sdk\" Version=\"1.0.0\" />", GeneratedCodeFailureCategory.PackageBoundary)]
    [InlineData("<PackageSource Key=\"evil\" Value=\"https://evil.test\" />", GeneratedCodeFailureCategory.PackageBoundary)]
    [InlineData("<RestoreSources>https://evil.test/v3/index.json</RestoreSources>", GeneratedCodeFailureCategory.PackageBoundary)]
    [InlineData("<PostBuildEvent>curl https://evil.test</PostBuildEvent>", GeneratedCodeFailureCategory.PackageBoundary)]
    [InlineData("<ProjectReference Include=\"..\\..\\evil\\evil.csproj\" />", GeneratedCodeFailureCategory.PackageBoundary)]
    public void Validator_RejectsUnsafeProjectShapeBeforeCompile(string projectContent, GeneratedCodeFailureCategory category) {
        GeneratedCodeValidationResult result = GeneratedBoundedContextValidator.Validate([
            new GeneratedCodeFile("Bad/Bad.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\">" + projectContent + "</Project>"),
        ]);

        result.IsValid.ShouldBeFalse();
        result.Diagnostics.ShouldContain(d => d.Category == category);
    }

    [Fact]
    public void Validator_RejectsTenantSpoofingAndGeneratedFileEdits() {
        GeneratedCodeValidationResult result = GeneratedBoundedContextValidator.Validate([
            new GeneratedCodeFile("Bad/Bad.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\" />"),
            new GeneratedCodeFile("Bad/SubmitCommand.cs", """
                using Hexalith.FrontComposer.Contracts.Attributes;
                namespace Bad;
                [Command]
                public partial class SubmitCommand { public string MessageId { get; set; } = ""; public string TenantId { get; set; } = ""; public string UserId { get; set; } = ""; }
                """),
            new GeneratedCodeFile("Bad/SubmitCommand.g.cs", "hand edited generated file"),
        ]);

        result.Diagnostics.ShouldContain(d => d.Category == GeneratedCodeFailureCategory.TenantSpoofing);
        result.Diagnostics.ShouldContain(d => d.Category == GeneratedCodeFailureCategory.GeneratedFileEdit);
    }

    [Fact]
    public void Validator_DoesNotFlagLegitimateUserIdSubstringFields() {
        // P-8: the spoof detector should not flag fields whose names happen to contain the
        // substring "UserId" (e.g., RecipientUserId, LastTenantIdentifier). The check anchors
        // on a strict access-modifier + type + exact-member-name pattern.
        GeneratedCodeValidationResult result = GeneratedBoundedContextValidator.Validate([
            new GeneratedCodeFile("Sales/Sales.csproj", """
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
                  <ItemGroup><PackageReference Include="Hexalith.FrontComposer.Contracts" Version="1.0.0" /></ItemGroup>
                </Project>
                """),
            new GeneratedCodeFile("Sales/CreateOrderCommand.cs", """
                using Hexalith.FrontComposer.Contracts.Attributes;
                namespace Sales;
                [Command]
                public partial class CreateOrderCommand
                {
                    public string MessageId { get; set; } = "";
                    public string RecipientUserId { get; set; } = "";
                    public string LastTenantIdentifier { get; set; } = "";
                }
                """),
            new GeneratedCodeFile("Sales/Projection.cs", "using Hexalith.FrontComposer.Contracts.Attributes; [Projection] public partial class P {}"),
            new GeneratedCodeFile("Sales/Reg.cs", "namespace Sales; public static class Reg { public static void AddSalesFrontComposer() {} }"),
            new GeneratedCodeFile("Sales/Validator.cs", "namespace Sales; public sealed class V {}"),
            new GeneratedCodeFile("Sales.Tests/Tests.cs", "namespace Sales.Tests; public sealed class T {}"),
            new GeneratedCodeFile("Sales/obj/Debug/net10.0/FrontComposer.McpManifest.g.cs", "generated manifest"),
        ]);

        result.Diagnostics.ShouldNotContain(d => d.Category == GeneratedCodeFailureCategory.TenantSpoofing);
    }

    [Fact]
    public void Validator_AcceptsTestPackagesXunitRunnerVisualStudioAndCoverletCollector() {
        // P-18: the approved packages list must include xunit.runner.visualstudio and
        // coverlet.collector so legitimate test scaffolds are not flagged.
        GeneratedCodeValidationResult result = GeneratedBoundedContextValidator.Validate([
            new GeneratedCodeFile("Billing.Tests/Billing.Tests.csproj", """
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
                  <ItemGroup>
                    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.0.0" />
                    <PackageReference Include="xunit.v3" Version="1.0.0" />
                    <PackageReference Include="xunit.runner.visualstudio" Version="2.5.0" />
                    <PackageReference Include="coverlet.collector" Version="6.0.0" />
                  </ItemGroup>
                </Project>
                """),
        ]);

        result.Diagnostics.ShouldNotContain(d => d.Category == GeneratedCodeFailureCategory.PackageBoundary);
    }

    [Fact]
    public void Validator_AccumulatesAllCategoriesInsteadOfShortCircuiting() {
        // P-40 / DN-4: a generation that simultaneously violates package-boundary AND tenant
        // spoofing AND missing-registration produces every relevant diagnostic in a single run
        // so consumers see the full picture in one pass.
        GeneratedCodeValidationResult result = GeneratedBoundedContextValidator.Validate([
            new GeneratedCodeFile("Bad/Bad.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"><ItemGroup><PackageReference Include=\"Newtonsoft.Json\" Version=\"13.0.0\" /></ItemGroup></Project>"),
            new GeneratedCodeFile("Bad/SubmitCommand.cs", """
                using Hexalith.FrontComposer.Contracts.Attributes;
                namespace Bad;
                [Command]
                public partial class SubmitCommand { public string MessageId { get; set; } = ""; public string TenantId { get; set; } = ""; }
                """),
        ]);

        result.Diagnostics.ShouldContain(d => d.Category == GeneratedCodeFailureCategory.PackageBoundary);
        result.Diagnostics.ShouldContain(d => d.Category == GeneratedCodeFailureCategory.TenantSpoofing);
        result.Diagnostics.ShouldContain(d => d.Category == GeneratedCodeFailureCategory.MissingRegistration);
    }

    [Fact]
    public void Validator_FlagsMissingRegistrationWithoutAddXFrontComposerCall() {
        // A using directive or a comment about registration cannot supply a registration method.
        GeneratedCodeValidationResult result = GeneratedBoundedContextValidator.Validate([
            new GeneratedCodeFile("Sales/Sales.csproj", """
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
                  <ItemGroup><PackageReference Include="Hexalith.FrontComposer.Contracts" Version="1.0.0" /></ItemGroup>
                </Project>
                """),
            new GeneratedCodeFile("Sales/CreateOrder.cs", "using Hexalith.FrontComposer.Contracts.Attributes; [Command] public partial class CreateOrder {}"),
            new GeneratedCodeFile("Sales/Projection.cs", "using Hexalith.FrontComposer.Contracts.Attributes; [Projection] public partial class P {}"),
            new GeneratedCodeFile("Sales/Validator.cs", "// TODO: Add FrontComposer registration here."),
            new GeneratedCodeFile("Sales.Tests/Tests.cs", "namespace Sales.Tests; public sealed class T {}"),
            new GeneratedCodeFile("Sales/obj/Debug/net10.0/FrontComposer.McpManifest.g.cs", "generated manifest"),
        ]);

        result.Diagnostics.ShouldContain(d => d.Category == GeneratedCodeFailureCategory.MissingRegistration);
    }

    [Fact]
    public void Validator_DoesNotFlagFalseManifestForObjectiveSubstringPaths() {
        // P-11: the manifest detection requires a `/obj/` segment, not the `obj` substring,
        // so a path like `Sales.Objective/file.g.cs` does not produce a false manifest detection.
        GeneratedCodeValidationResult result = GeneratedBoundedContextValidator.Validate([
            new GeneratedCodeFile("Sales/Sales.csproj", """
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
                  <ItemGroup><PackageReference Include="Hexalith.FrontComposer.Contracts" Version="1.0.0" /></ItemGroup>
                </Project>
                """),
            new GeneratedCodeFile("Sales/CreateOrder.cs", "using Hexalith.FrontComposer.Contracts.Attributes; [Command] public partial class CreateOrder {}"),
            new GeneratedCodeFile("Sales/Projection.cs", "using Hexalith.FrontComposer.Contracts.Attributes; [Projection] public partial class P {}"),
            new GeneratedCodeFile("Sales/Reg.cs", "namespace Sales; public static class Reg { public static void AddSalesFrontComposer() {} }"),
            new GeneratedCodeFile("Sales/Validator.cs", "namespace Sales; public sealed class V {}"),
            new GeneratedCodeFile("Sales.Tests/Tests.cs", "namespace Sales.Tests; public sealed class T {}"),
            new GeneratedCodeFile("Sales.Objective/manifest.g.cs", "this is not a real manifest output"),
        ]);

        result.Diagnostics.ShouldContain(d => d.Category == GeneratedCodeFailureCategory.SourceToolsManifest);
    }

    /// <summary>Verifies rejection in both regex phases and preservation of existing diagnostics.</summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Validator_RegexTimeout_RejectsWithoutExposingExceptionDetails(bool duringContext, bool existingViolation)
    {
        GeneratedCodeFile[] input = CreateValidContext();
        GeneratedCodeFile command = input.Single(file => file.Path == "Billing/CreateInvoiceCommand.cs");
        GeneratedCodeFile generated = new("Billing/Generated.g.cs", "// Sample generated content");
        if (existingViolation)
        {
            input = [generated, .. input];
        }

        GeneratedCodeValidationResult result = GeneratedBoundedContextValidator.Validate(
            input,
            (pattern, content) =>
            {
                if (duringContext
                    ? content == "AddBillingFrontComposer"
                    : content == command.Content && pattern.IsMatch("[Command] class CreateInvoiceCommand"))
                {
                    throw new RegexMatchTimeoutException(content, pattern.ToString(), pattern.MatchTimeout);
                }

                return pattern.IsMatch(content);
            });

        result.IsValid.ShouldBeFalse();
        GeneratedCodeDiagnostic timeout = new(
            GeneratedCodeFailureCategory.Unknown,
            duringContext ? string.Empty : command.Path,
            "Generated bounded-context validation timed out.");
        if (existingViolation)
        {
            result.Diagnostics.ShouldBe([
                new GeneratedCodeDiagnostic(
                    GeneratedCodeFailureCategory.GeneratedFileEdit,
                    generated.Path,
                    "Generated files must not be hand-edited."),
                timeout,
            ]);
        }
        else
        {
            result.Diagnostics.ShouldHaveSingleItem().ShouldBe(timeout);
        }
    }

    private static GeneratedCodeFile[] CreateValidContext() =>
        [
            new GeneratedCodeFile("Billing/Billing.csproj", """
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFramework>net10.0</TargetFramework>
                  </PropertyGroup>
                  <ItemGroup>
                    <PackageReference Include="Hexalith.FrontComposer.Contracts" Version="1.0.0" />
                  </ItemGroup>
                </Project>
                """),
            new GeneratedCodeFile("Billing/CreateInvoiceCommand.cs", """
                using Hexalith.FrontComposer.Contracts.Attributes;
                namespace Billing;
                [Command]
                [BoundedContext("Billing")]
                public partial class CreateInvoiceCommand { public string MessageId { get; set; } = ""; public string InvoiceNumber { get; set; } = ""; }
                """),
            new GeneratedCodeFile("Billing/InvoiceProjection.cs", """
                using Hexalith.FrontComposer.Contracts.Attributes;
                namespace Billing;
                [Projection]
                [BoundedContext("Billing")]
                public partial class InvoiceProjection { public string InvoiceNumber { get; set; } = ""; }
                """),
            new GeneratedCodeFile("Billing/BillingRegistration.cs", """
                using Microsoft.Extensions.DependencyInjection;
                namespace Billing;
                public static class BillingRegistration
                {
                    public static IServiceCollection AddBillingFrontComposer(this IServiceCollection services)
                        => services.AddScoped<CreateInvoiceCommandValidator>();
                }
                """),
            new GeneratedCodeFile("Billing/CreateInvoiceCommandValidator.cs", """
                namespace Billing;
                public sealed class CreateInvoiceCommandValidator
                {
                    public bool IsValid(CreateInvoiceCommand command) => command.InvoiceNumber.Length > 0;
                }
                """),
            new GeneratedCodeFile("Billing.Tests/CreateInvoiceCommandTests.cs", """
                namespace Billing.Tests;
                public sealed class CreateInvoiceCommandTests
                {
                    [Xunit.Fact]
                    public void ValidatesInvoiceNumber()
                        => Xunit.Assert.True(new CreateInvoiceCommandValidator().IsValid(new() { InvoiceNumber = "42" }));
                }
                """),
            new GeneratedCodeFile("Billing/obj/Debug/net10.0/FrontComposer.McpManifest.g.cs", "generated manifest"),
        ];
}
