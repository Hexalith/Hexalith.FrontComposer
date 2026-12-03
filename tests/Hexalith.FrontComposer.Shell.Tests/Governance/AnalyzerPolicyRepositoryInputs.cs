using System.Xml.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Hexalith.FrontComposer.Shell.Tests.Governance;

/// <summary>Reuses working-tree inputs within one analyzer-governance fact.</summary>
internal sealed class AnalyzerPolicyRepositoryInputs
{
    private readonly string _root;
    private readonly Dictionary<string, string> _texts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SyntaxNode> _sourceRoots = new(StringComparer.Ordinal);
    private readonly Dictionary<string, XDocument> _xmlDocuments = new(StringComparer.Ordinal);

    /// <summary>Captures the present root-owned tracked files once for this fact.</summary>
    public AnalyzerPolicyRepositoryInputs(string root, CancellationToken cancellationToken)
    {
        _root = root;
        TrackedPaths = AnalyzerIdentifierInventory.TrackedFiles(root, cancellationToken);
        TrackedFiles = new HashSet<string>(TrackedPaths, StringComparer.Ordinal);
    }

    /// <summary>Gets the snapshot of present root-owned files in Git index order.</summary>
    public IReadOnlyList<string> TrackedPaths { get; }

    /// <summary>Gets the same tracked paths for ordinal membership checks.</summary>
    public IReadOnlySet<string> TrackedFiles { get; }

    /// <summary>Checks whether a repository-relative file exists without requiring it to be tracked.</summary>
    public bool Exists(string path) => File.Exists(Path.Combine(_root, path));

    /// <summary>Reads the working-tree text of a repository-relative path once.</summary>
    public string ReadText(string path)
    {
        if (!_texts.TryGetValue(path, out string? text))
        {
            text = File.ReadAllText(Path.Combine(_root, path));
            _texts.Add(path, text);
        }

        return text;
    }

    /// <summary>Parses and retains the C# syntax root for a targeted check that can revisit the path.</summary>
    public SyntaxNode ReadSourceRoot(string path)
    {
        if (!_sourceRoots.TryGetValue(path, out SyntaxNode? sourceRoot))
        {
            sourceRoot = ParseSourceRoot(path);
            _sourceRoots.Add(path, sourceRoot);
        }

        return sourceRoot;
    }

    /// <summary>Reuses a targeted C# syntax root or parses a transient root for the census.</summary>
    public SyntaxNode ReadSourceRootForScan(string path)
        => _sourceRoots.TryGetValue(path, out SyntaxNode? sourceRoot) ? sourceRoot : ParseSourceRoot(path);

    /// <summary>Parses and returns the XML document for a repository-relative path.</summary>
    public XDocument ReadXml(string path)
    {
        if (!_xmlDocuments.TryGetValue(path, out XDocument? document))
        {
            document = XDocument.Load(Path.Combine(_root, path));
            _xmlDocuments.Add(path, document);
        }

        return document;
    }

    private SyntaxNode ParseSourceRoot(string path) => CSharpSyntaxTree.ParseText(ReadText(path)).GetRoot();
}
