using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Mcp.Skills;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Skills;

public sealed class SkillCorpusSnippetTypeReferenceTests
{
    private const string SourcePath = "docs/skills/frontcomposer/snippet-type-test.md";

    [Theory]
    [InlineData("class Example { Hexalith.FrontComposer.Contracts.Communication.RemovedType Value; }", "RemovedType")]
    [InlineData("class Example : global::Hexalith.FrontComposer.Contracts.Communication.RemovedType { }", "RemovedType")]
    [InlineData("class Example { object Value => new Hexalith.FrontComposer.Contracts.Communication.RemovedType(); }", "RemovedType")]
    [InlineData("class Example { object Value => typeof(Hexalith.FrontComposer.Contracts.Communication.RemovedType); }", "RemovedType")]
    [InlineData("class Example { Hexalith.FrontComposer.Contracts.Communication.QueryResult<int, string> Value; }", "QueryResult<int, string>")]
    [InlineData("class Example { List<Hexalith.FrontComposer.Contracts.Communication.RemovedType> Value; }", "RemovedType")]
    [InlineData("using static Hexalith.FrontComposer.Contracts.Communication.RemovedType;", "RemovedType")]
    [InlineData("using Result = global::Hexalith.FrontComposer.Contracts.Communication.RemovedType; class Example { Result Value; }", "RemovedType")]
    [InlineData("using Fc = Hexalith.FrontComposer.Contracts.Communication; class Example { Fc.RemovedType Value; }", "Fc.RemovedType")]
    [InlineData("using Fc = Hexalith.FrontComposer.Contracts.Communication; class Example { Fc::RemovedType Value; }", "Fc::RemovedType")]
    [InlineData("namespace Sample { using Fc = Hexalith.FrontComposer.Contracts.Communication; class Example { Fc::RemovedType Value; } }", "Fc::RemovedType")]
    [InlineData("using Hexalith = External; using Result = Hexalith.FrontComposer.Contracts.Communication.RemovedType;", "RemovedType")]
    [InlineData("using Fc = Hexalith.FrontComposer.Contracts; namespace Sample { using Cases = Fc.Communication; class Example { Cases.RemovedType Value; } }", "Cases.RemovedType")]
    [InlineData("class Example { Hexalith.FrontComposer.Contracts.Communication.QueryResult<int, string>.Nested Value; }", "QueryResult<int, string>")]
    [InlineData("class Example { Hexalith.FrontComposer.Contracts.Communication.RemovedType<int>.Middle.Nested Value; }", "RemovedType<int>")]
    public void ReportsMissingExplicitFrameworkTypes(string snippet, string missingName)
    {
        SkillCorpusDiagnostic diagnostic = ValidateSnippet(snippet).Diagnostics.ShouldHaveSingleItem();

        diagnostic.Category.ShouldBe(SkillCorpusDiagnosticCategory.BrokenSnippet);
        diagnostic.Source.ShouldBe(SourcePath);
        diagnostic.Message.ShouldContain(missingName);
    }

    [Theory]
    [InlineData("class Example { global::Hexalith.FrontComposer.Contracts.@Communication.QueryResult<Local>? Value; }")]
    [InlineData("using Fc = Hexalith.FrontComposer.Contracts; class Example { Fc.Communication.QueryResult<Local> Value; }")]
    [InlineData("using Fc = global::Hexalith.FrontComposer.Contracts.Communication; class Example { Fc::QueryResult<Local> Value; }")]
    [InlineData("using Result = Hexalith.FrontComposer.Contracts.Communication.QueryResult<Local>; class Example { Result Value; }")]
    [InlineData("class Example { object Value => typeof(Hexalith.FrontComposer.Contracts.Communication.QueryResult<>); }")]
    [InlineData("namespace Demo { class Local { } } class Example { Demo.Local Local; External.Unknown External; }")]
    [InlineData("class Example { object Value => Hexalith.FrontComposer.Contracts.Communication.PossibleMember; }")]
    [InlineData("using Fc = Hexalith.FrontComposer.Contracts.Communication; namespace Sample { using Fc = External.Example; class Example { Fc.Local Value; } }")]
    [InlineData("namespace First { using Fc = Hexalith.FrontComposer.Contracts.Communication; } namespace Second { using Fc = External.Example; class Example { Fc.Local Value; } }")]
    [InlineData("class Example { Hexalith.FrontComposer.Contracts.ExtensionExample.ExternalType Value; }")]
    [InlineData("namespace Hexalith.FrontComposer.Contracts.Communication; public class Local { } class Example { global::Hexalith.FrontComposer.Contracts.Communication.Local Value; }")]
    [InlineData("namespace Hexalith.FrontComposer.Contracts.Communication { public class Local<T> { public class Nested { } } } class Example { Hexalith.FrontComposer.Contracts.Communication.Local<int>.Nested Value; }")]
    [InlineData("namespace Hexalith.FrontComposer.Contracts.Communication { public delegate void Local<T>(T value); } class Example { Hexalith.FrontComposer.Contracts.Communication.Local<int> Value; }")]
    [InlineData("using Fc = Hexalith.FrontComposer.Contracts.Communication; namespace Sample { namespace Fc { class Local { } } class Example { Fc.Local Value; } }")]
    [InlineData("using Fc = Hexalith.FrontComposer.Contracts.Communication; namespace Sample { class Example { class Fc { public class Local { } } Fc.Local Value; } }")]
    [InlineData("using Fc = Hexalith.FrontComposer.Contracts.Communication; namespace Sample.Fc { class Local { } } namespace Sample { class Example { Fc.Local Value; } }")]
    [InlineData("using Fc = Hexalith.FrontComposer.Contracts.Communication; namespace Sample.Fc { class Local { } } namespace Sample.Inner { class Example { Fc.Local Value; } }")]
    public void KeepsValidFrameworkAndIllustrativeReferences(string snippet)
        => ValidateSnippet(snippet).Diagnostics.ShouldBeEmpty();

    [Theory]
    [InlineData("global::System.Environment.SpecialFolder", true)]
    [InlineData("global::System.Environment.RemovedNestedType", false)]
    public void ChecksNestedPublicTypes(string name, bool isKnown)
    {
        SkillCorpusValidationResult result = SkillCorpusSnippetValidator.Validate(
            SnapshotFor("class Example { " + name + " Value; }"),
            [typeof(Environment).Assembly]);

        result.IsValid.ShouldBe(isKnown);
        if (!isKnown)
        {
            result.Diagnostics.ShouldHaveSingleItem().Message.ShouldContain(name);
        }
    }

    [Theory]
    [InlineData("```csharp\nclass Partial { }")]
    [InlineData("   ```CS\r\nclass Partial { }\r\n")]
    [InlineData("```csharp")]
    [InlineData("```csharp{1}\nclass Partial { }")]
    [InlineData("```csharp\nclass Complete { }\n```\n\n```cs\nclass Partial { }")]
    [InlineData("```csharp\nclass Partial { }\n```xml")]
    [InlineData("````csharp\nclass Partial { }\n```")]
    [InlineData("~~~csharp\nclass Partial { }\n```")]
    public void ReportsUnterminatedCSharpFences(string markdown)
    {
        SkillCorpusValidationResult result = ValidateMarkdown(markdown);

        result.IsValid.ShouldBeFalse();
        SkillCorpusDiagnostic diagnostic = result.Diagnostics.ShouldHaveSingleItem();
        diagnostic.Category.ShouldBe(SkillCorpusDiagnosticCategory.BrokenSnippet);
        diagnostic.Source.ShouldBe(SourcePath);
        diagnostic.Message.ShouldContain("unterminated");
    }

    [Theory]
    [InlineData("```text\nThis remains outside C# validation.")]
    [InlineData("```css\n@media (color) { }\n```")]
    [InlineData("````markdown\n```csharp\n[Nonexistent]\nclass Illustrative { }\n```\n````")]
    [InlineData("~~~markdown\n```csharp\n[Nonexistent]\nclass Illustrative { }\n```\n~~~")]
    public void IgnoresFencesForOtherLanguages(string markdown)
        => ValidateMarkdown(markdown).Diagnostics.ShouldBeEmpty();

    [Theory]
    [InlineData("```` csharp sample\nclass Example { }\n`````  ")]
    [InlineData("~~~CS\r\nclass Example { }\r\n~~~\t")]
    public void ValidatesCompleteCSharpFences(string markdown)
        => ValidateMarkdown(markdown).Diagnostics.ShouldBeEmpty();

    [Theory]
    [InlineData("~~~csharp\n[Nonexistent]\nclass Illustrative { }\n~~~")]
    [InlineData("```csharp{1}\n[Nonexistent]\nclass Illustrative { }\n```")]
    [InlineData("```CS{1,3-4}\n[Nonexistent]\nclass Illustrative { }\n```")]
    [InlineData("- Example\n\n    ```csharp\n    [Nonexistent]\n    class Illustrative { }\n    ```")]
    public void ChecksCSharpWithSupportedFenceInfoAndIndentation(string markdown)
    {
        SkillCorpusDiagnostic diagnostic = ValidateMarkdown(markdown).Diagnostics.ShouldHaveSingleItem();

        diagnostic.Category.ShouldBe(SkillCorpusDiagnosticCategory.BrokenSnippet);
        diagnostic.Message.ShouldContain("Nonexistent");
    }

    [Fact]
    public void EmbeddedFrameworkCorpusPassesSnippetValidation()
    {
        SkillCorpusSnapshot snapshot = SkillCorpusLoader.LoadEmbedded();
        snapshot.Resources.ShouldNotBeEmpty();
        snapshot.Resources.ShouldContain(resource => resource.Markdown.Contains("```csharp", StringComparison.Ordinal));

        SkillCorpusSnippetValidator.Validate(
            snapshot,
            [typeof(QueryResult<>).Assembly, typeof(SkillCorpusLoader).Assembly])
            .Diagnostics.ShouldBeEmpty();
    }

    private static SkillCorpusValidationResult ValidateSnippet(string snippet)
        => SkillCorpusSnippetValidator.Validate(SnapshotFor(snippet), [typeof(QueryResult<>).Assembly]);

    private static SkillCorpusValidationResult ValidateMarkdown(string markdown)
        => SkillCorpusSnippetValidator.Validate(SnapshotForMarkdown(markdown), [typeof(QueryResult<>).Assembly]);

    private static SkillCorpusSnapshot SnapshotFor(string snippet)
        => SnapshotForMarkdown($"""
            ```csharp
            {snippet}
            ```
            """);

    private static SkillCorpusSnapshot SnapshotForMarkdown(string markdown)
        => new(
            [new SkillCorpusResource(
                "snippet-type-test", "Snippet type test", "1.0.0", "agent", true, true,
                "frontcomposer://skills/snippet-type-test", 1, SourcePath, true, true,
                null, markdown, [], [])],
            []);
}
