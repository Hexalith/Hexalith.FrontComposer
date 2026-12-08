using System.Collections.Frozen;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Hexalith.FrontComposer.Mcp.Skills;

public static partial class GeneratedBoundedContextValidator {
    private const string ContractsAttributesNamespace = "Hexalith.FrontComposer.Contracts.Attributes";
    private const string DependencyInjectionNamespace = "Microsoft.Extensions.DependencyInjection";
    private const string TestAttributesNamespace = "Xunit";

    // P-18: comparer is OrdinalIgnoreCase to match NuGet's case-insensitive package identity,
    // and the list now includes the test infrastructure packages that legitimate test scaffolds
    // need.
    private static readonly FrozenSet<string> ApprovedPackages = new[] {
        "Hexalith.FrontComposer.Contracts",
        "Hexalith.FrontComposer.SourceTools",
        "Microsoft.NET.Test.Sdk",
        "xunit.v3",
        "xunit.v3.assert",
        "xunit.runner.visualstudio",
        "coverlet.collector",
        "Shouldly",
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    private static readonly FrozenSet<string> ApprovedProjectSdks = new[]
    {
        "Microsoft.NET.Sdk",
        "Microsoft.NET.Sdk.Razor",
        "Microsoft.NET.Sdk.Web",
    }.ToFrozenSet(StringComparer.Ordinal);

    private static readonly FrozenSet<string> DeniedProjectElements = new[]
    {
        "Target", "Exec", "Import", "ImportGroup", "UsingTask", "Choose", "When", "Otherwise",
        "Sdk", "PackageSource", "RestoreSources", "RestoreAdditionalProjectSources", "RestoreConfigFile",
        "PostBuildEvent", "PreBuildEvent",
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    private static readonly XNamespace LegacyMsBuildNamespace = "http://schemas.microsoft.com/developer/msbuild/2003";

    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Latest);

    /// <summary>Validates generated bounded-context files and reports admission failures.</summary>
    public static GeneratedCodeValidationResult Validate(IEnumerable<GeneratedCodeFile> files)
        => Validate(files, static (pattern, content) => pattern.IsMatch(content));

    /// <summary>Validates files using the specified matcher for regex predicates.</summary>
    internal static GeneratedCodeValidationResult Validate(
        IEnumerable<GeneratedCodeFile> files,
        Func<Regex, string, bool> isMatch)
    {
        ArgumentNullException.ThrowIfNull(files);

        GeneratedCodeFile[] input = [.. files];
        string[] projectDirectories = [.. input.Select(GetProjectDirectory).OfType<string>()
            .Distinct(StringComparer.Ordinal).OrderByDescending(static directory => directory.Length)];
        SyntaxTree?[] syntaxTrees = [.. input.Select(ParseCSharpSource)];
        CompilationUnitSyntax?[] sourceRoots = [.. input.Select((file, index) =>
            syntaxTrees[index] is { } tree && !IsGeneratedCSharpPath(NormalizePath(file.Path))
                ? tree.GetCompilationUnitRoot()
                : null)];
        IEnumerable<CompilationUnitSyntax> authoredSources = sourceRoots.OfType<CompilationUnitSyntax>();
        TypeDeclarationSyntax[] declarations = [.. authoredSources
            .SelectMany(static source => source.DescendantNodes().OfType<TypeDeclarationSyntax>())];
        HashSet<(SyntaxTree Source, string Namespace, string Name, int Arity)> fileLocalTypes = declarations
            .Where(static type => type.Modifiers.Any(SyntaxKind.FileKeyword))
            .Select(type => GetFileLocalTypeIdentity(type, GetNamespaceName(type)))
            .ToHashSet();
        HashSet<(string Project, string Type, string? LocalFile)> partialCommands = declarations
            .Where(static type => IsClassType(type) && type.Modifiers.Any(SyntaxKind.PartialKeyword) && HasCommandAttribute(type))
            .Select(type => GetPartialTypeIdentity(type, projectDirectories, fileLocalTypes))
            .ToHashSet();
        List<GeneratedCodeDiagnostic> diagnostics = [];

        try
        {
            for (int i = 0; i < input.Length; i++)
            {
                ValidateFile(input[i], syntaxTrees[i], sourceRoots[i], projectDirectories, fileLocalTypes, partialCommands, diagnostics);
            }

            ValidateContext(input, authoredSources, diagnostics, isMatch);
        }
        catch (RegexMatchTimeoutException)
        {
            diagnostics.Add(new GeneratedCodeDiagnostic(
                GeneratedCodeFailureCategory.Unknown,
                string.Empty,
                "Generated bounded-context validation timed out."));
        }

        return new GeneratedCodeValidationResult(diagnostics);
    }

    private static void ValidateContext(
        GeneratedCodeFile[] input,
        IEnumerable<CompilationUnitSyntax> authoredSources,
        List<GeneratedCodeDiagnostic> diagnostics,
        Func<Regex, string, bool> isMatch)
    {
        // P-40: accumulate every category instead of short-circuiting on PackageBoundary.
        // A single run that has both a package-boundary issue AND tenant-spoofing should report
        // both so consumers can prioritize and authors can fix in one round-trip.

        bool hasCommand = false;
        bool hasProjection = false;
        bool hasRegistration = false;
        bool hasValidator = false;
        bool hasTests = false;
        foreach (CompilationUnitSyntax source in authoredSources)
        {
            foreach (SyntaxNode node in source.DescendantNodes())
            {
                switch (node)
                {
                    case TypeDeclarationSyntax type when !type.Identifier.IsMissing
                        && !type.ContainsDiagnostics
                        && IsClassType(type):
                        if (type.Modifiers.Any(SyntaxKind.PartialKeyword))
                        {
                            hasCommand = hasCommand || HasCommandAttribute(type);
                            hasProjection = hasProjection
                                || HasAttribute(type.AttributeLists, "type", ContractsAttributesNamespace, "Projection");
                        }

                        hasValidator = hasValidator
                            || (type.Identifier.ValueText.EndsWith("Validator", StringComparison.OrdinalIgnoreCase)
                                && type.Members.OfType<MethodDeclarationSyntax>().Any(IsValidationMethod));
                        break;
                    case MethodDeclarationSyntax method when HasImplementation(method):
                        hasRegistration = hasRegistration
                            || (IsRegistrationExtension(method) && isMatch(RegistrationNameRegex(), method.Identifier.ValueText));
                        hasTests = hasTests || IsTestMethod(method);
                        break;
                    case InvocationExpressionSyntax invocation when !invocation.ContainsDiagnostics:
                        hasRegistration = hasRegistration || isMatch(RegistrationNameRegex(), GetUnqualifiedName(invocation.Expression));
                        break;
                }
            }
        }

        bool hasSourceToolsManifest = input.Any(file =>
        {
            string normalizedPath = NormalizePath(file.Path);
            return IsGeneratedCSharpPath(normalizedPath)
                && IsUnderObjDirectory(normalizedPath)
                && file.Content.Contains("manifest", StringComparison.OrdinalIgnoreCase);
        });

        if (!hasCommand || !hasProjection) {
            diagnostics.Add(new GeneratedCodeDiagnostic(
                GeneratedCodeFailureCategory.InvalidAttribute,
                "",
                "Generated bounded context must include command and projection attributes."));
        }

        if (!hasRegistration) {
            diagnostics.Add(new GeneratedCodeDiagnostic(
                GeneratedCodeFailureCategory.MissingRegistration,
                "",
                "Generated bounded context must include FrontComposer registration."));
        }

        if (!hasValidator) {
            diagnostics.Add(new GeneratedCodeDiagnostic(
                GeneratedCodeFailureCategory.ValidationShape,
                "",
                "Generated bounded context must include validation shape."));
        }

        if (!hasTests) {
            diagnostics.Add(new GeneratedCodeDiagnostic(
                GeneratedCodeFailureCategory.TestScaffold,
                "",
                "Generated bounded context must include tests."));
        }

        if (!hasSourceToolsManifest) {
            diagnostics.Add(new GeneratedCodeDiagnostic(
                GeneratedCodeFailureCategory.SourceToolsManifest,
                "",
                "Generated bounded context must include SourceTools manifest output."));
        }
    }

    private static SyntaxTree? ParseCSharpSource(GeneratedCodeFile file)
    {
        string path = NormalizePath(file.Path);
        return IsCSharpPath(path)
            ? CSharpSyntaxTree.ParseText(file.Content, ParseOptions, path: path)
            : null;
    }

    private static bool IsCSharpPath(string normalizedPath)
        => normalizedPath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase);

    private static bool IsGeneratedCSharpPath(string normalizedPath)
        => normalizedPath.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase);

    private static bool IsClassType(TypeDeclarationSyntax type)
        => type is ClassDeclarationSyntax
            || (type is RecordDeclarationSyntax record && !record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword));

    private static bool HasCommandAttribute(TypeDeclarationSyntax type)
        => GetAttributes(type.AttributeLists, "type").Any(static attribute => IsCommandAttribute(attribute.Name));

    private static bool IsCommandAttribute(NameSyntax name)
    {
        if (name is IdentifierNameSyntax identifier)
        {
            string shortName = identifier.Identifier.ValueText;
            UsingDirectiveSyntax? alias = FindUsingAlias(identifier, shortName);
            if (alias is null && !identifier.Identifier.Text.StartsWith('@'))
            {
                alias = FindUsingAlias(identifier, shortName + "Attribute");
            }

            if (alias is not null)
            {
                return alias.NamespaceOrType is QualifiedNameSyntax target
                    && MatchesTypeName(target, ContractsAttributesNamespace, "CommandAttribute");
            }
        }

        return MatchesTypeName(name, ContractsAttributesNamespace, "Command")
            || MatchesTypeName(name, ContractsAttributesNamespace, "CommandAttribute");
    }

    private static UsingDirectiveSyntax? FindUsingAlias(SyntaxNode use, string name)
        => use.Ancestors().SelectMany(static scope => scope switch
        {
            BaseNamespaceDeclarationSyntax declaration => declaration.Usings,
            CompilationUnitSyntax unit => unit.Usings,
            _ => default,
        }).FirstOrDefault(directive => directive.Alias?.Name.Identifier.ValueText == name);

    private static string? GetProjectDirectory(GeneratedCodeFile file)
    {
        string path = NormalizePath(file.Path);
        return path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) ? path[..(path.LastIndexOf('/') + 1)] : null;
    }

    private static (string Project, string Type, string? LocalFile) GetPartialTypeIdentity(
        TypeDeclarationSyntax type,
        string[] projectDirectories,
        HashSet<(SyntaxTree Source, string Namespace, string Name, int Arity)> fileLocalTypes)
    {
        string namespaceName = GetNamespaceName(type);
        TypeDeclarationSyntax[] types = [.. type.AncestorsAndSelf().OfType<TypeDeclarationSyntax>().Reverse()];
        string typeName = string.Join('+', types.Select(static declaration =>
            string.Create(CultureInfo.InvariantCulture, $"{declaration.Identifier.ValueText}`{declaration.Arity}")));
        string path = type.SyntaxTree.FilePath;
        string project = projectDirectories.FirstOrDefault(directory => path.StartsWith(directory, StringComparison.Ordinal)) ?? string.Empty;
        string? localFile = fileLocalTypes.Contains(GetFileLocalTypeIdentity(types[0], namespaceName)) ? path : null;
        return (project, namespaceName + ":" + typeName, localFile);
    }

    private static string GetNamespaceName(TypeDeclarationSyntax type)
        => string.Join('.', type.Ancestors().OfType<BaseNamespaceDeclarationSyntax>()
            .Reverse().Select(static scope => string.Concat(scope.Name.DescendantTokens().Select(token => token.ValueText))));

    private static (SyntaxTree Source, string Namespace, string Name, int Arity) GetFileLocalTypeIdentity(
        TypeDeclarationSyntax type,
        string namespaceName)
        => (type.SyntaxTree, namespaceName, type.Identifier.ValueText, type.Arity);

    private static bool HasReservedIdentityMember(TypeDeclarationSyntax type)
        => (type.ParameterList?.Parameters.Any(static parameter => IsReservedIdentityName(parameter.Identifier)) ?? false)
            || type.Members.Any(static member => member switch
            {
                PropertyDeclarationSyntax property => IsReservedIdentityName(property.Identifier),
                FieldDeclarationSyntax field => field.Declaration.Variables.Any(static variable => IsReservedIdentityName(variable.Identifier)),
                _ => false,
            });

    private static bool IsReservedIdentityName(SyntaxToken identifier)
        => identifier.ValueText is "TenantId" or "UserId";

    private static bool HasImplementation(MethodDeclarationSyntax method)
        => !method.ContainsDiagnostics && (method.Body is { Statements.Count: > 0 } || method.ExpressionBody is not null);

    private static bool IsValidationMethod(MethodDeclarationSyntax method)
        => method.Identifier.ValueText is "Validate" or "ValidateAsync" or "IsValid" or "IsValidAsync"
            && HasImplementation(method);

    private static bool IsRegistrationExtension(MethodDeclarationSyntax method)
        => method.Modifiers.Any(SyntaxKind.StaticKeyword)
            && method.Parent is ClassDeclarationSyntax type && type.Modifiers.Any(SyntaxKind.StaticKeyword)
            && method.ParameterList.Parameters.FirstOrDefault() is { } first
            && first.Modifiers.Any(SyntaxKind.ThisKeyword)
            && MatchesTypeName(first.Type, DependencyInjectionNamespace, "IServiceCollection")
            && MatchesTypeName(method.ReturnType, DependencyInjectionNamespace, "IServiceCollection");

    private static bool IsTestMethod(MethodDeclarationSyntax method)
        => HasAttribute(method.AttributeLists, "method", TestAttributesNamespace, "Theory")
            || (method.TypeParameterList is null
                && method.ParameterList.Parameters.All(parameter => parameter.Default is not null || parameter.Modifiers.Any(SyntaxKind.ParamsKeyword))
                && HasAttribute(method.AttributeLists, "method", TestAttributesNamespace, "Fact"));

    private static bool HasAttribute(SyntaxList<AttributeListSyntax> lists, string target, string namespaceName, string name)
        => GetAttributes(lists, target).Any(attribute => MatchesTypeName(attribute.Name, namespaceName, name)
            || MatchesTypeName(attribute.Name, namespaceName, name + "Attribute"));

    private static IEnumerable<AttributeSyntax> GetAttributes(SyntaxList<AttributeListSyntax> lists, string target)
        => lists
            .Where(list => list.Target is null || list.Target.Identifier.ValueText == target)
            .SelectMany(list => list.Attributes)
            .Where(static attribute => !attribute.ContainsDiagnostics);

    private static bool MatchesTypeName(TypeSyntax? type, string namespaceName, string name)
    {
        if (type is IdentifierNameSyntax identifier)
        {
            return identifier.Identifier.ValueText == name;
        }

        if (type is not QualifiedNameSyntax and not AliasQualifiedNameSyntax)
        {
            return false;
        }

        string qualifiedName = string.Concat(type.DescendantTokens().Select(token => token.ValueText));
        return qualifiedName == namespaceName + "." + name || qualifiedName == "global::" + namespaceName + "." + name;
    }

    private static string GetUnqualifiedName(ExpressionSyntax expression)
        => expression switch
        {
            SimpleNameSyntax simple => simple.Identifier.ValueText,
            MemberAccessExpressionSyntax member => member.Name.Identifier.ValueText,
            MemberBindingExpressionSyntax binding => binding.Name.Identifier.ValueText,
            _ => string.Empty,
        };

    private static void ValidateFile(
        GeneratedCodeFile file,
        SyntaxTree? syntaxTree,
        CompilationUnitSyntax? source,
        string[] projectDirectories,
        HashSet<(SyntaxTree Source, string Namespace, string Name, int Arity)> fileLocalTypes,
        HashSet<(string Project, string Type, string? LocalFile)> partialCommands,
        List<GeneratedCodeDiagnostic> diagnostics)
    {
        string normalizedPath = NormalizePath(file.Path);

        if (IsGeneratedCSharpPath(normalizedPath) && !IsUnderObjDirectory(normalizedPath))
        {
            diagnostics.Add(new GeneratedCodeDiagnostic(
                GeneratedCodeFailureCategory.GeneratedFileEdit,
                file.Path,
                "Generated files must not be hand-edited."));
        }

        if (syntaxTree is not null)
        {
            ValidateSyntax(file, syntaxTree, diagnostics);
        }

        if (source is not null && source.DescendantNodes().OfType<TypeDeclarationSyntax>().Any(type =>
            IsClassType(type) && HasReservedIdentityMember(type)
            && (HasCommandAttribute(type) || (type.Modifiers.Any(SyntaxKind.PartialKeyword)
                && partialCommands.Contains(GetPartialTypeIdentity(type, projectDirectories, fileLocalTypes))))))
        {
            diagnostics.Add(new GeneratedCodeDiagnostic(
                GeneratedCodeFailureCategory.TenantSpoofing,
                file.Path,
                "Agent-authored command inputs must not contain tenant/user spoofing fields."));
        }

        if (normalizedPath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)
            || normalizedPath.EndsWith(".props", StringComparison.OrdinalIgnoreCase)
            || normalizedPath.EndsWith(".targets", StringComparison.OrdinalIgnoreCase))
        {
            ValidateProjectShape(file, diagnostics);
        }
    }

    private static void ValidateSyntax(
        GeneratedCodeFile file,
        SyntaxTree syntaxTree,
        List<GeneratedCodeDiagnostic> diagnostics)
    {
        Diagnostic? firstError = syntaxTree.GetDiagnostics()
            .FirstOrDefault(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        if (firstError is null)
        {
            return;
        }

        int line = firstError.Location.GetLineSpan().StartLinePosition.Line + 1;
        string message = firstError.GetMessage(CultureInfo.InvariantCulture);
        diagnostics.Add(new GeneratedCodeDiagnostic(
            GeneratedCodeFailureCategory.Compile,
            file.Path,
            string.Create(CultureInfo.InvariantCulture, $"C# syntax error {firstError.Id} (line {line}): {message}")));
    }

    private static string NormalizePath(string path) => path.Replace('\\', '/').TrimEnd();

    private static bool IsUnderObjDirectory(string normalizedPath)
    {
        if (normalizedPath.StartsWith("../", StringComparison.Ordinal))
        {
            return false;
        }

        if (!normalizedPath.Contains("/../", StringComparison.Ordinal))
        {
            return normalizedPath.StartsWith("obj/", StringComparison.OrdinalIgnoreCase)
                || normalizedPath.Contains("/obj/", StringComparison.OrdinalIgnoreCase);
        }

        // A drive or UNC share prefix anchors traversal independently of the host OS.
        int rootDepth = 0;
        if (normalizedPath.Length >= 3 && normalizedPath.StartsWith("//", StringComparison.Ordinal)
            && normalizedPath[2] != '/')
        {
            rootDepth = 2;
        }
        else if (normalizedPath.Length >= 3 && char.IsAsciiLetter(normalizedPath[0])
            && normalizedPath[1] == ':' && normalizedPath[2] == '/')
        {
            rootDepth = 1;
        }

        int depth = 0;
        int objDepth = 0;
        foreach (string segment in normalizedPath.Split('/'))
        {
            if (segment is "" or ".")
            {
                continue;
            }

            if (segment == "..")
            {
                if (depth <= rootDepth)
                {
                    return false;
                }

                if (depth == objDepth)
                {
                    objDepth = 0;
                }

                depth--;
                continue;
            }

            depth++;
            if (objDepth == 0 && segment.Equals("obj", StringComparison.OrdinalIgnoreCase))
            {
                objDepth = depth;
            }
        }

        return objDepth != 0 && depth > objDepth;
    }

    private static void ValidateProjectShape(GeneratedCodeFile file, List<GeneratedCodeDiagnostic> diagnostics)
    {
        XElement? project = ReadProject(file.Content);
        if (project is null || project.Name.LocalName != "Project"
            || (project.Name.Namespace != XNamespace.None && project.Name.Namespace != LegacyMsBuildNamespace))
        {
            AddUnsafeProjectDiagnostic(file, diagnostics);
            return;
        }

        bool unsafeShape = false;
        List<GeneratedCodeDiagnostic> unapprovedPackages = [];
        foreach (XElement element in project.DescendantsAndSelf())
        {
            string elementName = element.Name.LocalName;
            unsafeShape |= element.Name.Namespace != project.Name.Namespace
                || DeniedProjectElements.Contains(elementName)
                || element.Attributes().Any(attribute => IsUnsafeProjectAttribute(element == project, attribute));

            if (elementName.Equals("ProjectReference", StringComparison.OrdinalIgnoreCase))
            {
                unsafeShape |= ReadReferenceTargets(element).Any(target => !IsSafeProjectReference(target));
            }
            else if (elementName.Equals("PackageReference", StringComparison.OrdinalIgnoreCase)
                || elementName.Equals("GlobalPackageReference", StringComparison.OrdinalIgnoreCase)
                || elementName.Equals("PackageDownload", StringComparison.OrdinalIgnoreCase))
            {
                string itemName = elementName.Equals("PackageReference", StringComparison.OrdinalIgnoreCase)
                    ? "PackageReference"
                    : elementName;
                foreach (string packageName in ReadReferenceTargets(element))
                {
                    if (packageName.Length == 0
                        || !packageName.All(character => char.IsAsciiLetterOrDigit(character) || character is '.' or '-' or '_'))
                    {
                        unsafeShape = true;
                    }
                    else if (!ApprovedPackages.Contains(packageName))
                    {
                        unapprovedPackages.Add(new GeneratedCodeDiagnostic(
                            GeneratedCodeFailureCategory.PackageBoundary,
                            file.Path,
                            $"{itemName} '{packageName}' is not approved."));
                    }
                }
            }
        }

        if (unsafeShape)
        {
            AddUnsafeProjectDiagnostic(file, diagnostics);
        }

        diagnostics.AddRange(unapprovedPackages);
    }

    private static XElement? ReadProject(string content)
    {
        // Inspect the supplied document only. Never load its imports, SDKs, or document type.
        using StringReader source = new(content.StartsWith('\uFEFF') ? content[1..] : content);
        using XmlReader reader = XmlReader.Create(source, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
        });

        try
        {
            return XDocument.Load(reader).Root;
        }
        catch (XmlException)
        {
            return null;
        }
    }

    private static bool IsUnsafeProjectAttribute(bool isRoot, XAttribute attribute)
        => !attribute.IsNamespaceDeclaration && (attribute.Name.Namespace != XNamespace.None
            || (attribute.Name.LocalName.Equals("Sdk", StringComparison.OrdinalIgnoreCase)
                && (!isRoot || SplitReferenceTargets(attribute.Value).Any(sdk => !ApprovedProjectSdks.Contains(sdk)))));

    private static IEnumerable<string> ReadReferenceTargets(XElement reference)
        => reference.Attributes()
            .Where(attribute => !attribute.IsNamespaceDeclaration && IsReferenceTarget(attribute.Name.LocalName))
            .Select(attribute => attribute.Value)
            .Concat(reference.Elements()
                .Where(element => IsReferenceTarget(element.Name.LocalName))
                .Select(element => element.HasElements ? string.Empty : element.Value))
            .SelectMany(SplitReferenceTargets);

    private static bool IsReferenceTarget(string name)
        => name.Equals("Include", StringComparison.OrdinalIgnoreCase) || name.Equals("Update", StringComparison.OrdinalIgnoreCase);

    private static string[] SplitReferenceTargets(string value)
        => value.Split(';', StringSplitOptions.TrimEntries);

    private static bool IsSafeProjectReference(string target)
        => target.Length != 0
            && target[0] is not ('/' or '\\')
            && !target.Any(character => character is ':' or '%' or '*' or '?' || char.IsControl(character))
            && !target.Contains("$(", StringComparison.Ordinal)
            && !target.Contains("@(", StringComparison.Ordinal)
            && !target.Split('/', '\\').Any(segment => segment.TrimEnd() == "..");

    private static void AddUnsafeProjectDiagnostic(GeneratedCodeFile file, List<GeneratedCodeDiagnostic> diagnostics)
        => diagnostics.Add(new GeneratedCodeDiagnostic(
            GeneratedCodeFailureCategory.PackageBoundary,
            file.Path,
            "Unsafe MSBuild project shape is not allowed."));

    [GeneratedRegex("^Add(?:[A-Z]\\w*)?FrontComposer\\w*$", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking, matchTimeoutMilliseconds: 500)]
    private static partial Regex RegistrationNameRegex();
}
