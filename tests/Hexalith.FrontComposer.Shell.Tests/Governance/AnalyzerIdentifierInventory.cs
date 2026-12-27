using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Hexalith.FrontComposer.Shell.Tests.Governance;

/// <summary>Measures the two approved CA1707 declaration inventories for governance and local resealing.</summary>
internal sealed class AnalyzerIdentifierInventory
{
    private const int GitTimeoutMilliseconds = 60_000;
    private const string ContractsPath = "src/Hexalith.FrontComposer.Contracts/Diagnostics/FcDiagnosticIds.cs";

    private AnalyzerIdentifierInventory(List<string> declarations)
    {
        declarations.Sort(StringComparer.Ordinal);
        Declarations = [.. declarations];
        string material = string.Join('\n', Declarations);
        Hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(material))).ToLowerInvariant();
    }

    /// <summary>Gets the sorted, repo-relative declaration identities used to compute the seal.</summary>
    public IReadOnlyList<string> Declarations { get; }

    /// <summary>Gets the count of in-scope declarations.</summary>
    public int Count => Declarations.Count;

    /// <summary>Gets the lowercase SHA-256 hash of the newline-separated declaration identities.</summary>
    public string Hash { get; }

    /// <summary>Gets the declaration count and hash.</summary>
    /// <param name="count">The declaration count.</param>
    /// <param name="hash">The inventory hash.</param>
    public void Deconstruct(out int count, out string hash)
    {
        count = Count;
        hash = Hash;
    }

    /// <summary>Measures the tracked test and Contracts identifier inventories in a checkout.</summary>
    /// <param name="root">The repository root.</param>
    /// <param name="requireCompleteCheckout">Whether to reject incomplete or unresolved tracked sources.</param>
    /// <param name="cancellationToken">The cancellation token for reading Git's output.</param>
    /// <returns>The test and Contracts inventories.</returns>
    public static (AnalyzerIdentifierInventory Tests, AnalyzerIdentifierInventory Contracts) ReadTrackedScopes(
        string root,
        bool requireCompleteCheckout = false,
        CancellationToken cancellationToken = default)
    {
        string[] paths = requireCompleteCheckout
            ? ReadIndexPaths(root, includeStages: true, cancellationToken)
            : TrackedFiles(root, cancellationToken);
        string[] testFiles = [.. paths.Where(IsTestPath).Order(StringComparer.Ordinal)];
        if (requireCompleteCheckout)
        {
            if (testFiles.Length == 0 || !paths.Contains(ContractsPath, StringComparer.Ordinal))
            {
                throw new InvalidOperationException("Run from a FrontComposer checkout with both approved source scopes tracked.");
            }

            foreach (string path in testFiles.Append(ContractsPath))
            {
                if (!File.Exists(Path.Combine(root, path)))
                {
                    throw new InvalidOperationException($"Tracked CA1707 source is missing from the checkout: {path}");
                }
            }
        }

        return (FromPaths(root, testFiles), FromPaths(root, [ContractsPath]));
    }

    private static bool IsTestPath(string path)
        => path.StartsWith("tests/", StringComparison.Ordinal) && path.EndsWith(".cs", StringComparison.Ordinal);

    private static AnalyzerIdentifierInventory FromPaths(string root, IEnumerable<string> relativePaths)
        => FromSources(relativePaths.Select(relativePath =>
            (Normalize(relativePath), File.ReadAllText(Path.Combine(root, relativePath)))));

    /// <summary>Collects the CA1707-relevant public and protected declarations in the supplied sources.</summary>
    /// <param name="sources">The relative source paths and project source text.</param>
    /// <returns>The sorted inventory and its seal.</returns>
    public static AnalyzerIdentifierInventory FromSources(
        IEnumerable<(string RelativePath, string Source)> sources)
    {
        SyntaxTree[] trees = sources
            .Select(static source => CSharpSyntaxTree.ParseText(source.Source, path: Normalize(source.RelativePath)))
            .ToArray();
        CSharpCompilation compilation = CSharpCompilation.Create("AnalyzerPolicyIdentifierInventory", trees);
        List<string> inventory = [];
        foreach (SyntaxTree tree in trees)
        {
            SemanticModel semanticModel = compilation.GetSemanticModel(tree);
            foreach (SyntaxNode node in tree.GetRoot().DescendantNodesAndSelf().Where(IsDeclarationSyntax))
            {
                if (node is BaseNamespaceDeclarationSyntax namespaceDeclaration)
                {
                    foreach (IdentifierNameSyntax segment in namespaceDeclaration.Name
                        .DescendantNodesAndSelf()
                        .OfType<IdentifierNameSyntax>()
                        .Where(static name => name.Identifier.ValueText.Contains('_', StringComparison.Ordinal)))
                    {
                        inventory.Add(
                            $"{Normalize(tree.FilePath)}|{SymbolKind.Namespace}|{segment.Identifier.ValueText}");
                    }

                    continue;
                }

                ISymbol? symbol = semanticModel.GetDeclaredSymbol(node);
                if (symbol is null
                    || !symbol.Name.Contains('_', StringComparison.Ordinal)
                    || !IsCa1707PublicDeclaration(symbol))
                {
                    continue;
                }

                inventory.Add($"{Normalize(tree.FilePath)}|{symbol.Kind}|{symbol.Name}");
            }
        }

        return new AnalyzerIdentifierInventory(inventory);
    }

    private static bool IsDeclarationSyntax(SyntaxNode node)
        => node is BaseNamespaceDeclarationSyntax
            or BaseTypeDeclarationSyntax
            or DelegateDeclarationSyntax
            or MethodDeclarationSyntax
            or PropertyDeclarationSyntax
            or EventDeclarationSyntax
            or VariableDeclaratorSyntax
            or ParameterSyntax
            or TypeParameterSyntax
            or EnumMemberDeclarationSyntax;

    private static bool IsCa1707PublicDeclaration(ISymbol symbol)
    {
        if (symbol.Kind is SymbolKind.Parameter or SymbolKind.TypeParameter)
        {
            return symbol.ContainingSymbol is not null && IsCa1707PublicDeclaration(symbol.ContainingSymbol);
        }

        if (symbol.Kind is not (
            SymbolKind.NamedType
            or SymbolKind.Method
            or SymbolKind.Property
            or SymbolKind.Event
            or SymbolKind.Field))
        {
            return false;
        }

        if (symbol.DeclaredAccessibility is not (
            Accessibility.Public
            or Accessibility.Protected
            or Accessibility.ProtectedOrInternal))
        {
            return false;
        }

        return symbol.ContainingType is null || IsCa1707PublicDeclaration(symbol.ContainingType);
    }

    /// <summary>Lists present root-owned files tracked by the repository's index.</summary>
    /// <param name="root">The repository root.</param>
    /// <param name="cancellationToken">The cancellation token for reading Git's output.</param>
    /// <returns>Repository-relative paths with normalized separators.</returns>
    public static string[] TrackedFiles(string root, CancellationToken cancellationToken = default)
        => [.. ReadIndexPaths(root, includeStages: false, cancellationToken)
            .Where(path => File.Exists(Path.Combine(root, path)))
            .Where(static path => !path.StartsWith("references/", StringComparison.Ordinal))];

    private static string[] ReadIndexPaths(string root, bool includeStages, CancellationToken cancellationToken)
    {
        using Process process = new()
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "git",
                WorkingDirectory = root,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            },
        };
        // Tracked files only. `--others` would make an untracked scratch .cs file under tests/
        // indistinguishable from genuine sealed-inventory drift.
        process.StartInfo.ArgumentList.Add("ls-files");
        process.StartInfo.ArgumentList.Add("-z");
        process.StartInfo.ArgumentList.Add("--cached");
        if (includeStages)
        {
            process.StartInfo.ArgumentList.Add("--stage");
        }

        if (!process.Start())
        {
            throw new InvalidOperationException("Failed to start git ls-files.");
        }

        // Drain both pipes concurrently and bound the wait: sequential ReadToEnd calls with both
        // streams redirected deadlock if git fills the stderr buffer.
        Task<string> standardOutput = process.StandardOutput.ReadToEndAsync(cancellationToken);
        Task<string> standardError = process.StandardError.ReadToEndAsync(cancellationToken);
        if (!process.WaitForExit(GitTimeoutMilliseconds))
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch (InvalidOperationException)
            {
                // The process exited between the timeout and the kill; nothing to terminate.
            }

            throw new InvalidOperationException(
                $"git ls-files did not complete within {GitTimeoutMilliseconds} ms.");
        }

        // The int overload can return before the redirected streams are flushed; bound the flush wait
        // so a detached descendant retaining a pipe cannot hang indefinitely.
        if (!Task.WhenAll(standardOutput, standardError).Wait(5_000, cancellationToken))
        {
            throw new InvalidOperationException("git ls-files redirected output did not close within 5000 ms after process exit.");
        }

        string output = standardOutput.GetAwaiter().GetResult();
        string error = standardError.GetAwaiter().GetResult();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"git ls-files exited {process.ExitCode}: {error}");
        }

        return [.. output.Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Select(entry => includeStages ? ReadMergedPath(entry) : Normalize(entry))];
    }

    private static string ReadMergedPath(string indexEntry)
    {
        int separator = indexEntry.IndexOf('\t', StringComparison.Ordinal);
        if (separator < 2)
        {
            throw new InvalidOperationException("git ls-files --stage returned a malformed index entry.");
        }

        string path = Normalize(indexEntry[(separator + 1)..]);
        if ((IsTestPath(path) || string.Equals(path, ContractsPath, StringComparison.Ordinal))
            && !indexEntry.AsSpan(0, separator).EndsWith(" 0", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Tracked CA1707 source is unmerged in the Git index: {path}");
        }

        return path;
    }

    private static string Normalize(string path)
        => path.Replace('\\', '/');
}
