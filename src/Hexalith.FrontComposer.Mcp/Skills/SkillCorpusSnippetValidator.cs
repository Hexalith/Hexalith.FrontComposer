using System.Globalization;
using System.Reflection;
using System.Text;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Hexalith.FrontComposer.Mcp.Skills;

/// <summary>
/// Checks attributes and explicitly qualified framework types in fenced C# skill snippets
/// against the public types in the supplied assemblies.
/// </summary>
public static class SkillCorpusSnippetValidator {
    public static SkillCorpusValidationResult Validate(
        SkillCorpusSnapshot snapshot,
        IEnumerable<Assembly> publicApiAssemblies) {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(publicApiAssemblies);

        Assembly[] assemblies = [.. publicApiAssemblies];

        HashSet<string> vocabularySimple = new(StringComparer.Ordinal);
        HashSet<string> vocabularyFull = new(StringComparer.Ordinal);
        HashSet<string> frameworkNamespaces = new(StringComparer.Ordinal);
        foreach (Assembly assembly in assemblies) {
            foreach (Type type in assembly.GetExportedTypes()) {
                _ = vocabularySimple.Add(type.Name);
                if (type.Name.EndsWith("Attribute", StringComparison.Ordinal)) {
                    _ = vocabularySimple.Add(type.Name[..^"Attribute".Length]);
                }

                if (!string.IsNullOrEmpty(type.FullName)) {
                    // Roslyn uses a dot for nested types; reflection uses a plus.
                    _ = vocabularyFull.Add(type.FullName.Replace('+', '.'));
                }

                if (type.Namespace is { Length: > 0 } typeNamespace)
                {
                    _ = frameworkNamespaces.Add(typeNamespace);
                }
            }
        }

        // C# language built-ins and common keywords that the parser will hand us as identifiers
        // depending on syntax tree shape. Treat them as already-known.
        foreach (string builtin in BuiltinKnownIdentifiers) {
            _ = vocabularySimple.Add(builtin);
        }

        List<SkillCorpusDiagnostic> diagnostics = [.. snapshot.Diagnostics];
        foreach (SkillCorpusResource resource in snapshot.Resources) {
            ValidateCSharpFences(resource, vocabularySimple, vocabularyFull, frameworkNamespaces, diagnostics);
        }

        return new SkillCorpusValidationResult(diagnostics);
    }

    /// <summary>Identifies a C# fence info string, including compact line-highlight metadata.</summary>
    internal static bool IsCSharpInfo(ReadOnlySpan<char> info)
    {
        int separator = info.IndexOfAny(' ', '\t', '{');
        ReadOnlySpan<char> language = separator < 0 ? info : info[..separator];
        return language.Equals("csharp", StringComparison.OrdinalIgnoreCase)
            || language.Equals("cs", StringComparison.OrdinalIgnoreCase);
    }

    private static void ValidateCSharpFences(
        SkillCorpusResource resource,
        HashSet<string> vocabularySimple,
        HashSet<string> vocabularyFull,
        HashSet<string> frameworkNamespaces,
        List<SkillCorpusDiagnostic> diagnostics)
    {
        MarkdownCodeFence? openFence = null;
        bool isCSharp = false;
        StringBuilder current = new();
        foreach (string line in resource.Markdown.Split('\n'))
        {
            if (openFence is MarkdownCodeFence fence)
            {
                if (fence.IsClosing(line))
                {
                    if (isCSharp)
                    {
                        ValidateSnippet(resource, current.ToString(), vocabularySimple, vocabularyFull, frameworkNamespaces, diagnostics);
                        _ = current.Clear();
                    }

                    openFence = null;
                    isCSharp = false;
                }
                else if (isCSharp)
                {
                    _ = current.AppendLine(line);
                }
            }
            else if (MarkdownCodeFence.TryOpen(line, out MarkdownCodeFence opening, out ReadOnlySpan<char> info))
            {
                openFence = opening;
                isCSharp = IsCSharpInfo(info);
            }
        }

        if (isCSharp)
        {
            diagnostics.Add(new SkillCorpusDiagnostic(
                SkillCorpusDiagnosticCategory.BrokenSnippet,
                resource.SourceDoc,
                "Skill snippet has an unterminated C# fence."));
        }
    }

    private static void ValidateSnippet(
        SkillCorpusResource resource,
        string snippet,
        HashSet<string> vocabularySimple,
        HashSet<string> vocabularyFull,
        HashSet<string> frameworkNamespaces,
        List<SkillCorpusDiagnostic> diagnostics) {
        SyntaxTree tree = CSharpSyntaxTree.ParseText(snippet);
        SyntaxNode root = tree.GetRoot();
        if (root.GetDiagnostics().Any(d => d.Severity == DiagnosticSeverity.Error)) {
            diagnostics.Add(new SkillCorpusDiagnostic(
                SkillCorpusDiagnosticCategory.BrokenSnippet,
                resource.SourceDoc,
                "Skill snippet does not parse as C#."));
            return;
        }

        // Preserve attribute shorthand and the existing simple-name vocabulary.
        foreach (AttributeSyntax attribute in root.DescendantNodes().OfType<AttributeSyntax>()) {
            string name = attribute.Name.ToString();
            if (vocabularyFull.Contains(name)) {
                continue;
            }

            string simple = name.Split('.').Last();
            if (vocabularySimple.Contains(simple)) {
                continue;
            }

            diagnostics.Add(new SkillCorpusDiagnostic(
                SkillCorpusDiagnosticCategory.BrokenSnippet,
                resource.SourceDoc,
                $"Skill snippet references attribute '{name}' that is not in the validated framework assemblies."));
        }

        HashSet<string> declaredTypes = root.DescendantNodes()
            .Where(node => node is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax)
            .Select(GetDeclarationName)
            .ToHashSet(StringComparer.Ordinal);
        HashSet<string> declaredQualifiers = GetDeclaredQualifiers(root, declaredTypes);

        foreach (NameSyntax name in root.DescendantNodes().OfType<NameSyntax>())
        {
            if (name is not (QualifiedNameSyntax or AliasQualifiedNameSyntax)
                || !IsTypeReference(name)
                || GetMetadataName(name, declaredQualifiers) is not string metadataName)
            {
                continue;
            }

            if (vocabularyFull.Contains(metadataName) || declaredTypes.Contains(metadataName)
                || !HasFrameworkQualifier(metadataName, frameworkNamespaces, vocabularyFull, declaredTypes))
            {
                continue;
            }

            // A using alias can target a namespace as well as a type.
            if (name.Parent is UsingDirectiveSyntax { Alias: not null }
                && (frameworkNamespaces.Contains(metadataName)
                    || frameworkNamespaces.Any(value => value.StartsWith(metadataName + ".", StringComparison.Ordinal))))
            {
                continue;
            }

            diagnostics.Add(new SkillCorpusDiagnostic(
                SkillCorpusDiagnosticCategory.BrokenSnippet,
                resource.SourceDoc,
                $"Skill snippet references type '{name}' that is not in the validated framework assemblies."));
        }
    }

    private static bool HasFrameworkQualifier(
        string metadataName,
        HashSet<string> frameworkNamespaces,
        HashSet<string> frameworkTypes,
        HashSet<string> declaredTypes)
    {
        // The final segment of a type-only name is a type. In its qualifiers, only
        // generic syntax or an exact exported type distinguishes a type from a namespace.
        bool nextSegmentIsType = true;
        int separator = metadataName.LastIndexOf('.');
        while (separator >= 0)
        {
            string qualifier = metadataName[..separator];
            if (declaredTypes.Contains(qualifier))
            {
                return false;
            }

            if (frameworkTypes.Contains(qualifier) || (nextSegmentIsType && frameworkNamespaces.Contains(qualifier)))
            {
                return true;
            }

            separator = qualifier.LastIndexOf('.');
            nextSegmentIsType = qualifier.AsSpan(separator + 1).Contains('`');
        }

        return false;
    }

    private static HashSet<string> GetDeclaredQualifiers(SyntaxNode root, HashSet<string> declaredTypes)
    {
        HashSet<string> qualifiers = new(declaredTypes, StringComparer.Ordinal);
        foreach (BaseNamespaceDeclarationSyntax ns in root.DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>())
        {
            string namespaceName = GetDeclarationName(ns);
            // A dotted namespace declaration also declares each of its parent namespaces.
            while (qualifiers.Add(namespaceName))
            {
                int separator = namespaceName.LastIndexOf('.');
                if (separator < 0)
                {
                    break;
                }

                namespaceName = namespaceName[..separator];
            }
        }

        return qualifiers;
    }

    private static string GetDeclarationName(SyntaxNode declaration)
        => string.Join('.', declaration.AncestorsAndSelf().Reverse()
            .Select(node => node is BaseNamespaceDeclarationSyntax ns
                ? string.Join('.', ns.Name.DescendantTokens().Where(token => token.IsKind(SyntaxKind.IdentifierToken))
                    .Select(token => token.ValueText))
                : GetDeclaredTypeSegment(node))
            .Where(segment => segment.Length > 0));

    private static string GetDeclaredTypeSegment(SyntaxNode declaration)
        => declaration switch
        {
            TypeDeclarationSyntax type => GetMetadataSegment(type.Identifier.ValueText, type.Arity),
            EnumDeclarationSyntax type => type.Identifier.ValueText,
            DelegateDeclarationSyntax type => GetMetadataSegment(type.Identifier.ValueText, type.Arity),
            _ => string.Empty,
        };

    private static bool IsTypeReference(NameSyntax name)
        => name.Parent switch
        {
            NameSyntax or AttributeSyntax or BaseNamespaceDeclarationSyntax => false,
            UsingDirectiveSyntax directive => directive.Alias is not null || directive.StaticKeyword.IsKind(SyntaxKind.StaticKeyword),
            _ => SyntaxFacts.IsInTypeOnlyContext(name),
        };

    private static string? GetMetadataName(NameSyntax name, HashSet<string> declaredQualifiers)
        => name switch
        {
            QualifiedNameSyntax qualified => Qualify(GetMetadataName(qualified.Left, declaredQualifiers), qualified.Right),
            AliasQualifiedNameSyntax alias when alias.Alias.Identifier.Text == "global" => GetMetadataSegment(alias.Name),
            AliasQualifiedNameSyntax alias => Qualify(ResolveQualifier(alias.Alias, declaredQualifiers), alias.Name),
            IdentifierNameSyntax identifier => ResolveQualifier(identifier, declaredQualifiers) ?? identifier.Identifier.ValueText,
            SimpleNameSyntax simple => GetMetadataSegment(simple),
            _ => null,
        };

    private static string? Qualify(string? qualifier, SimpleNameSyntax name)
        => qualifier is null ? null : qualifier + "." + GetMetadataSegment(name);

    private static string GetMetadataSegment(SimpleNameSyntax name)
        => GetMetadataSegment(name.Identifier.ValueText, name is GenericNameSyntax generic ? generic.Arity : 0);

    private static string GetMetadataSegment(string name, int arity)
        => arity == 0 ? name : string.Create(CultureInfo.InvariantCulture, $"{name}`{arity}");

    private static string? ResolveQualifier(IdentifierNameSyntax identifier, HashSet<string> declaredQualifiers)
    {
        // A using target can see enclosing aliases but not the aliases in its own scope.
        string name = identifier.Identifier.ValueText;
        bool allowLocalQualifier = identifier.Parent is not AliasQualifiedNameSyntax;
        bool skipUsingScope = false;
        foreach (SyntaxNode scope in identifier.Ancestors())
        {
            SyntaxList<UsingDirectiveSyntax> directives;
            switch (scope)
            {
                case UsingDirectiveSyntax:
                    skipUsingScope = true;
                    continue;
                case CompilationUnitSyntax unit:
                    directives = unit.Usings;
                    break;
                case BaseNamespaceDeclarationSyntax declaration:
                    directives = declaration.Usings;
                    break;
                case TypeDeclarationSyntax:
                    directives = default;
                    break;
                default:
                    continue;
            }

            // An alias-qualified name explicitly requests an alias. Dot qualification can
            // instead bind a nearer declaration, including one in a different namespace block.
            string scopeName = GetDeclarationName(scope);
            string qualifiedName = QualifyDeclaration(scopeName, name);
            if (allowLocalQualifier && declaredQualifiers.Contains(qualifiedName))
            {
                return qualifiedName;
            }

            if (!skipUsingScope)
            {
                foreach (UsingDirectiveSyntax directive in directives)
                {
                    if (directive.Alias?.Name.Identifier.ValueText == name)
                    {
                        return directive.NamespaceOrType is NameSyntax target
                            ? GetMetadataName(target, declaredQualifiers)
                            : null;
                    }
                }
            }

            skipUsingScope = false;
            if (allowLocalQualifier && scope is BaseNamespaceDeclarationSyntax ns)
            {
                // A prefix of a dotted namespace can supply a nearer declaration before
                // lookup reaches using directives in the next outer syntax scope.
                for (NameSyntax namespaceName = ns.Name; namespaceName is QualifiedNameSyntax part; namespaceName = part.Left)
                {
                    scopeName = scopeName[..scopeName.LastIndexOf('.')];
                    qualifiedName = QualifyDeclaration(scopeName, name);
                    if (declaredQualifiers.Contains(qualifiedName))
                    {
                        return qualifiedName;
                    }
                }
            }
        }

        return null;
    }

    private static string QualifyDeclaration(string scopeName, string name)
        => scopeName.Length == 0 ? name : scopeName + "." + name;

    private static readonly string[] BuiltinKnownIdentifiers = [
        "string", "int", "long", "bool", "void", "object", "byte", "char", "double", "float",
        "decimal", "short", "sbyte", "uint", "ulong", "ushort", "var", "dynamic",
        "Task", "ValueTask", "List", "IReadOnlyList", "IEnumerable", "IList", "IDictionary",
        "Dictionary", "HashSet", "Guid", "DateTime", "DateTimeOffset", "TimeSpan",
        "CancellationToken", "JsonElement",
    ];
}
