using Hexalith.FrontComposer.Mcp.Skills;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Skills;

/// <summary>Verifies that generated command inputs cannot declare framework-owned identity names.</summary>
public sealed class GeneratedCommandTenantUserTests
{
    /// <summary>Recognizes exact identity names across command declaration and member forms.</summary>
    [Theory]
    [InlineData("[Command] public partial record Submit(TenantKey TenantId);")]
    [InlineData("[type: global::Hexalith.FrontComposer.Contracts.Attributes.CommandAttribute] public partial record class Submit(UserKey? UserId);")]
    [InlineData("[Command] public partial class Submit(TenantKey TenantId) { }")]
    [InlineData("[Command] public partial class Submit { public Guid? UserId { get; init; } }")]
    [InlineData("[Command] public partial class Submit { private TenantKey? ParentId, TenantId; }")]
    [InlineData("[Command] public partial class Submit { UserKey IScope.UserId => default; }")]
    [InlineData("[Command] public partial class Submit { public TenantKey @TenantId { get; init; } }")]
    [InlineData("using SubmitMarker = global::Hexalith.FrontComposer.Contracts.Attributes.CommandAttribute; [SubmitMarker] public partial record Submit(UserKey UserId);")]
    [InlineData("namespace Billing { using SubmitMarkerAttribute = Hexalith.FrontComposer.Contracts.Attributes.CommandAttribute; [SubmitMarker] public partial record Submit(TenantKey TenantId); }")]
    public void RejectsReservedIdentityNames(string source)
    {
        const string path = "Billing/Commands.cs";

        GeneratedCodeValidationResult result = GeneratedBoundedContextValidator.Validate([
            new GeneratedCodeFile(path, source),
        ]);

        result.Diagnostics.Where(diagnostic => diagnostic.Category == GeneratedCodeFailureCategory.TenantSpoofing)
            .ShouldHaveSingleItem().Path.ShouldBe(path);
    }

    /// <summary>Reports a reserved name in the source file that owns the matching partial declaration.</summary>
    [Fact]
    public void RejectsReservedNamesInMatchingPartialDeclarations()
    {
        const string path = "Billing/CommandIdentity.cs";

        GeneratedCodeValidationResult result = GeneratedBoundedContextValidator.Validate([
            new GeneratedCodeFile("Billing/Command.cs", """
                namespace Billing.Orders;
                using SubmitMarker = global::Hexalith.FrontComposer.Contracts.Attributes.CommandAttribute;
                public partial class Commands<T>
                {
                    [SubmitMarker] public partial record Submit<TResult>(string MessageId);
                }
                """),
            new GeneratedCodeFile(path, """
                namespace Billing
                {
                    namespace Orders
                    {
                        public partial class Commands<T>
                        {
                            public partial record Submit<TResult>
                            {
                                public TenantKey TenantId { get; init; }
                                public UserKey UserId { get; init; }
                            }
                        }
                    }
                }
                """),
        ]);

        result.Diagnostics.Where(diagnostic => diagnostic.Category == GeneratedCodeFailureCategory.TenantSpoofing)
            .ShouldHaveSingleItem().Path.ShouldBe(path);
    }

    /// <summary>Ignores comments, locals, unrelated declarations, and similar names.</summary>
    [Fact]
    public void AllowsNonCommandAndNonMemberUsesOfIdentityNames()
    {
        GeneratedCodeValidationResult result = GeneratedBoundedContextValidator.Validate([
            new GeneratedCodeFile("Billing/Commands.cs", """
                namespace Billing.Orders;
                [Command] public partial class SubmitCommand
                {
                    public UserKey RecipientUserId { get; init; }
                    public TenantKey? LastTenantIdentifier { get; init; }
                    private const string Example = "public string UserId";
                    // public string TenantId;
                    private static void Helper() { TenantKey TenantId = default; }
                    private class Preview { public string TenantId { get; init; } }
                }
                public class CommandEnvelope { public string UserId { get; init; } }
                [Other.Command] public partial class OtherCommand { public string UserId { get; init; } }
                """),
        ]);

        result.Diagnostics.ShouldNotContain(diagnostic => diagnostic.Category == GeneratedCodeFailureCategory.TenantSpoofing);
    }

    /// <summary>Does not classify a same-name alias of an unrelated attribute as a command.</summary>
    [Theory]
    [InlineData("Command")]
    [InlineData("CommandAttribute")]
    public void AllowsIdentityNamesWhenTheVisibleAliasIsNotACommand(string aliasName)
    {
        GeneratedCodeValidationResult result = GeneratedBoundedContextValidator.Validate([
            new GeneratedCodeFile("Billing/Commands.cs", $$"""
                namespace Billing
                {
                    using {{aliasName}} = Other.CommandAttribute;
                    [Command] public partial record BillingInput(string UserId);
                }
                namespace Other { public sealed class CommandAttribute : System.Attribute { } }
                """),
        ]);

        result.Diagnostics.ShouldNotContain(diagnostic => diagnostic.Category == GeneratedCodeFailureCategory.TenantSpoofing);
    }

    /// <summary>Keeps same-name partial declarations distinct across namespaces, nesting, and arity.</summary>
    [Fact]
    public void AllowsIdentityNamesOnDifferentPartialTypes()
    {
        GeneratedCodeValidationResult result = GeneratedBoundedContextValidator.Validate([
            new GeneratedCodeFile("Billing/Commands.cs", """
                namespace Billing.Orders;
                public partial class Commands<T>
                {
                    [Command] public partial record Submit<TResult>(string MessageId);
                }
                """),
            new GeneratedCodeFile("Billing/OtherCommands.cs", """
                namespace Billing.Orders
                {
                    public partial class Commands<T>
                    {
                        public partial record Submit { public string UserId { get; init; } }
                    }
                    public partial class Commands
                    {
                        public partial record Submit<TResult> { public string UserId { get; init; } }
                    }
                    public partial record Submit<TResult> { public string UserId { get; init; } }
                }
                namespace Billing.Invoices
                {
                    public partial class Commands<T>
                    {
                        public partial record Submit<TResult> { public string UserId { get; init; } }
                    }
                }
                """),
        ]);

        result.Diagnostics.ShouldNotContain(diagnostic => diagnostic.Category == GeneratedCodeFailureCategory.TenantSpoofing);
    }

    /// <summary>Does not merge matching declaration names owned by different projects or file-local types.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void KeepsPartialCommandOwnershipWithinItsScope(bool fileLocal)
    {
        const string project = "<Project Sdk=\"Microsoft.NET.Sdk\" />";
        const string attributes = "namespace Billing; [Command] ";
        const string source = "namespace Billing; ";
        string modifier = fileLocal ? "file" : "public";
        string otherPath = fileLocal ? "Billing/OtherCommands.cs" : "Billing/Tests/Commands.cs";

        GeneratedCodeValidationResult result = GeneratedBoundedContextValidator.Validate([
            new GeneratedCodeFile("Billing/Billing.csproj", project),
            new GeneratedCodeFile("Billing/Tests/Billing.Tests.csproj", project),
            new GeneratedCodeFile("Billing/Commands.cs", $"{attributes}{modifier} partial class Submit {{ }}"),
            new GeneratedCodeFile(otherPath, $"{source}{modifier} partial class Submit {{ public string UserId {{ get; init; }} }}"),
        ]);

        result.Diagnostics.ShouldNotContain(diagnostic => diagnostic.Category == GeneratedCodeFailureCategory.TenantSpoofing);
    }

    /// <summary>Associates file-local partial declarations when only one part spells the modifier.</summary>
    [Theory]
    [InlineData("file ", "")]
    [InlineData("", "file ")]
    public void RejectsReservedNamesInFileLocalPartialDeclarations(string commandModifier, string memberModifier)
    {
        const string path = "Billing/Commands.cs";

        GeneratedCodeValidationResult result = GeneratedBoundedContextValidator.Validate([
            new GeneratedCodeFile(path, $$"""
                namespace Billing;
                [Command] {{commandModifier}}partial class Submit { }
                {{memberModifier}}partial class Submit { public string UserId { get; init; } }
                """),
        ]);

        result.Diagnostics.Where(diagnostic => diagnostic.Category == GeneratedCodeFailureCategory.TenantSpoofing)
            .ShouldHaveSingleItem().Path.ShouldBe(path);
    }
}
