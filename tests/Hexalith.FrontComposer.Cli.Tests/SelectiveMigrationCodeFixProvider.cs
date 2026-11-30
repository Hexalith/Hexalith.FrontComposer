using System.Collections.Immutable;

using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Hexalith.FrontComposer.Cli.Tests;

/// <summary>Returns a rejected operation for one diagnostic and uses the regular migration fix elsewhere.</summary>
/// <param name="rejectedPosition">The start of the diagnostic whose operation should be rejected.</param>
internal sealed class SelectiveMigrationCodeFixProvider(int rejectedPosition) : CodeFixProvider
{
    private readonly FrontComposerMigrationCodeFixProvider _provider = new();

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds => _provider.FixableDiagnosticIds;

    /// <inheritdoc />
    public override FixAllProvider? GetFixAllProvider() => null;

    /// <inheritdoc />
    public override Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        if (context.Span.Start != rejectedPosition)
        {
            return _provider.RegisterCodeFixesAsync(context);
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                "Return an unchanged solution",
                _ => Task.FromResult(context.Document.Project.Solution),
                equivalenceKey: "UnchangedSolution"),
            context.Diagnostics);
        return Task.CompletedTask;
    }
}
