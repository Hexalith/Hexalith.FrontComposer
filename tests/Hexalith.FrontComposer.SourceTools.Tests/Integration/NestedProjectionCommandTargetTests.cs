using System.Reflection;
using System.Runtime.Loader;

using Hexalith.FrontComposer.Shell.State.PendingCommands;
using Hexalith.FrontComposer.SourceTools.Tests.Parsing.TestFixtures;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

using Shouldly;

namespace Hexalith.FrontComposer.SourceTools.Tests.Integration;

/// <summary>Exercises the shared identity of generated nested grids and command targets.</summary>
public class NestedProjectionCommandTargetTests
{
    [Theory]
    [Trait("Category", "MutationErrorRegression")]
    [InlineData(true, "SameAsSource", "Update", true, true)]
    [InlineData(false, "Provider", "Create", false, true)]
    [InlineData(true, "SameAsSource", "Update", true, false)]
    public void NestedCommandTargetOnlyAcceptsTheGeneratedGridIdentity(
        bool ownContext,
        string resolutionMode,
        string changeKind,
        bool fixedViewKey,
        bool canonical)
    {
        const string projectionTypeName = "TestDomain.event+Inner+Items";
        const string sourceProjectionType = "global::TestDomain.@event.Inner.Items";
        string viewKey = (ownContext ? "Sales:Inventory" : "TestDomain") + ":" + projectionTypeName;
        string declaredKey = canonical ? viewKey : "Sales:Inventory:TestDomain.@event.Inner.Items";
        string viewKeyArgument = fixedViewKey ? $", ViewKey = \"{declaredKey}\"" : string.Empty;
        string source = $$"""
            using Hexalith.FrontComposer.Contracts.Attributes;
            namespace TestDomain;

            [BoundedContext("OuterContext")]
            public partial class @event
            {
                public partial class Inner
                {
                    {{(ownContext ? "[BoundedContext(\" Sales:Inventory \")]" : string.Empty)}}
                    [Projection]
                    public partial class Items
                    {
                        public string Id { get; set; } = string.Empty;
                    }
                }
            }

            [Command]
            [CommandTarget(typeof(@event.Inner.Items), CommandTargetResolutionMode.{{resolutionMode}}, CommandTargetChangeKind.{{changeKind}}{{viewKeyArgument}})]
            public sealed class ChangeItem
            {
                public string MessageId { get; set; } = string.Empty;
            }
            """;

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new FrontComposerGenerator())
            .RunGeneratorsAndUpdateCompilation(
                CompilationHelper.CreateCompilation(source), out Compilation output, out var diagnostics, cancellationToken);

        var generated = driver.GetRunResult().Results.Single().GeneratedSources;
        string grid = generated.Single(result => result.HintName.StartsWith("--nested-projection-", StringComparison.Ordinal)
            && result.HintName.EndsWith(".g.razor.cs", StringComparison.Ordinal)).SourceText.ToString();
        string form = generated.Single(result => result.HintName == "TestDomain.ChangeItem.CommandForm.g.razor.cs").SourceText.ToString();
        grid.ShouldContain($"private const string _viewKey = \"{viewKey}\";");
        grid.ShouldContain(sourceProjectionType);

        if (canonical)
        {
            diagnostics.ShouldNotContain(diagnostic => diagnostic.Id == "HFC1005");
            form.ShouldContain($"string.Equals(viewKey, \"{viewKey}\", StringComparison.Ordinal)");
            form.ShouldContain($"typeof({sourceProjectionType}).FullName");
            form.ShouldContain("new global::Hexalith.FrontComposer.Shell.State.PendingCommands.CommandTargetSnapshot(");
        }
        else
        {
            diagnostics.ShouldContain(diagnostic => diagnostic.Id == "HFC1005");
            form.ShouldNotContain("ResolveCommandTargetCoreAsync(");
        }

        using MemoryStream stream = new();
        var emitted = output.Emit(stream, cancellationToken: cancellationToken);
        emitted.Success.ShouldBeTrue(string.Join(Environment.NewLine, emitted.Diagnostics));
        stream.Position = 0;
        var loadContext = new AssemblyLoadContext("nested-target-grid", isCollectible: true);
        loadContext.Resolving += static (_, name) => AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(candidate => AssemblyName.ReferenceMatchesDefinition(candidate.GetName(), name));
        try
        {
            Assembly assembly = loadContext.LoadFromStream(stream);
            Type projectionType = assembly.GetType(projectionTypeName, throwOnError: true).ShouldNotBeNull();
            object row = Activator.CreateInstance(projectionType).ShouldNotBeNull();
            projectionType.GetProperty("Id").ShouldNotBeNull().SetValue(row, "row-1");
            MethodInfo rowSnapshot = assembly.GetTypes()
                .Select(type => type.GetMethod("PendingCommandRowIdentityFor", BindingFlags.NonPublic | BindingFlags.Static))
                .OfType<MethodInfo>().Single();
            var identity = rowSnapshot.Invoke(null, [row]).ShouldBeOfType<PendingCommandRowIdentity>();
            identity.ProjectionTypeName.ShouldBe(projectionType.FullName);
            identity.LaneKey.ShouldBe(viewKey);
            identity.EntityKey.ShouldBe("row-1");
        }
        finally
        {
            loadContext.Unload();
        }
    }
}
