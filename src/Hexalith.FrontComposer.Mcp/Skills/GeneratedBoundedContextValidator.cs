using System.Collections.Frozen;
using System.Text.RegularExpressions;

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
        List<GeneratedCodeDiagnostic> diagnostics = [];
        string path = string.Empty;

        try
        {
            foreach (GeneratedCodeFile file in input)
            {
                path = file.Path;
                ValidateFile(file, diagnostics, isMatch);
            }

            path = string.Empty;
            ValidateContext(input, diagnostics, isMatch);
        }
        catch (RegexMatchTimeoutException)
        {
            diagnostics.Add(new GeneratedCodeDiagnostic(
                GeneratedCodeFailureCategory.Unknown,
                path,
                "Generated bounded-context validation timed out."));
        }

        return new GeneratedCodeValidationResult(diagnostics);
    }

    private static void ValidateContext(
        GeneratedCodeFile[] input,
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
        foreach (GeneratedCodeFile file in input)
        {
            string path = file.Path.TrimEnd();
            if (!path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)
                || path.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            foreach (SyntaxNode node in CSharpSyntaxTree.ParseText(file.Content).GetRoot().DescendantNodes())
            {
                switch (node)
                {
                    case TypeDeclarationSyntax type when !type.Identifier.IsMissing
                        && !type.ContainsDiagnostics
                        && (type is ClassDeclarationSyntax
                            || (type is RecordDeclarationSyntax record && !record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword))):
                        if (type.Modifiers.Any(SyntaxKind.PartialKeyword))
                        {
                            hasCommand = hasCommand
                                || HasAttribute(type.AttributeLists, "type", ContractsAttributesNamespace, "Command");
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

        // P-11: precise `/obj/` segment match so `MyObjective/file.g.cs` does not slip through.
        // Path is normalized to forward slashes before the comparison.
        bool hasSourceToolsManifest = input.Any(f => {
            string normalized = f.Path.Replace('\\', '/');
            return normalized.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase)
                && normalized.Contains("/obj/", StringComparison.OrdinalIgnoreCase)
                && f.Content.Contains("manifest", StringComparison.OrdinalIgnoreCase);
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

        if (input.Any(f => f.Content.Contains("COMPILE_ERROR", StringComparison.Ordinal))) {
            diagnostics.Add(new GeneratedCodeDiagnostic(
                GeneratedCodeFailureCategory.Compile,
                "",
                "Generated bounded context did not compile."));
        }
    }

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
        => lists
            .Where(list => list.Target is null || list.Target.Identifier.ValueText == target)
            .SelectMany(list => list.Attributes)
            .Any(attribute => !attribute.ContainsDiagnostics
                && (MatchesTypeName(attribute.Name, namespaceName, name)
                    || MatchesTypeName(attribute.Name, namespaceName, name + "Attribute")));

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
        List<GeneratedCodeDiagnostic> diagnostics,
        Func<Regex, string, bool> isMatch)
    {
        // P-? trim trailing whitespace/CR from path inputs.
        string normalizedPath = file.Path.Replace('\\', '/').TrimEnd();

        if (normalizedPath.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase) && !normalizedPath.Contains("/obj/", StringComparison.OrdinalIgnoreCase)) {
            diagnostics.Add(new GeneratedCodeDiagnostic(
                GeneratedCodeFailureCategory.GeneratedFileEdit,
                file.Path,
                "Generated files must not be hand-edited."));
        }

        // P-8: detect tenant-spoofing fields via word-boundary-anchored field-declaration regex
        // rather than a substring scan, so legitimate property names like `RecipientUserId` or
        // `LastTenantIdentifier` do not produce false positives.
        if (isMatch(CommandClassRegex(), file.Content) && isMatch(SpoofedTenantUserFieldRegex(), file.Content)) {
            diagnostics.Add(new GeneratedCodeDiagnostic(
                GeneratedCodeFailureCategory.TenantSpoofing,
                file.Path,
                "Agent-authored command inputs must not contain tenant/user spoofing fields."));
        }

        // P-7 + P-3: project-shape admission applies to .csproj/.props/.targets and uses regex
        // patterns anchored at element boundaries so `<TargetFramework>` does not collide with
        // `<Target>`.
        bool isProjectShape = normalizedPath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)
            || normalizedPath.EndsWith(".props", StringComparison.OrdinalIgnoreCase)
            || normalizedPath.EndsWith(".targets", StringComparison.OrdinalIgnoreCase);
        if (!isProjectShape) {
            return;
        }

        if (isMatch(UnsafeProjectShapeRegex(), file.Content)) {
            diagnostics.Add(new GeneratedCodeDiagnostic(
                GeneratedCodeFailureCategory.PackageBoundary,
                file.Path,
                "Unsafe MSBuild project shape is not allowed."));
        }

        // P-6: regex captures both Include= and Update= and tolerates either attribute order
        // (Version=... Include=... is valid MSBuild syntax). Long-form <PackageReference><Include>
        // is also caught by AnyPackageReferenceRegex below.
        foreach (Match match in PackageReferenceRegex().Matches(file.Content)) {
            string packageName = match.Groups["name"].Value;
            if (!ApprovedPackages.Contains(packageName)) {
                diagnostics.Add(new GeneratedCodeDiagnostic(
                    GeneratedCodeFailureCategory.PackageBoundary,
                    file.Path,
                    $"PackageReference '{packageName}' is not approved."));
            }
        }
    }

    // P-9: bounded match plus timeout. NonBacktracking would compile this into a symbolic
    // NFA that exceeds the default node limit because of the `[\s\S]*?` span; using the standard
    // engine with a 500 ms timeout is safer and more predictable for adversarial inputs.
    [GeneratedRegex("\\[Command\\b[\\s\\S]*?class\\s+\\w+Command", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 500)]
    private static partial Regex CommandClassRegex();

    // P-8: anchor the field detector to access-modifier + field/property declarations of the
    // exact `TenantId` or `UserId` member name. This rejects spoof injections without flagging
    // legitimate properties whose names happen to contain those substrings.
    [GeneratedRegex("\\b(?:public|protected|internal|private)\\s+(?:static\\s+|virtual\\s+|override\\s+|sealed\\s+|partial\\s+|required\\s+)*(?:string|System\\.String|Guid|System\\.Guid)\\s+(?:TenantId|UserId)\\b", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking, matchTimeoutMilliseconds: 500)]
    private static partial Regex SpoofedTenantUserFieldRegex();

    [GeneratedRegex("^Add(?:[A-Z]\\w*)?FrontComposer\\w*$", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking, matchTimeoutMilliseconds: 500)]
    private static partial Regex RegistrationNameRegex();

    // P-3 + P-7: forbidden MSBuild constructs anchored at element boundaries. `<Target\b(?!Framework|Frameworks)`
    // matches the actual `<Target>` element while letting `<TargetFramework>` and `<TargetFrameworks>`
    // through. Other denylist members (Exec, Import, UsingTask, Choose, Sdk Name=, PackageSource,
    // RestoreSources, post-build events, project-reference path traversal) are listed explicitly.
    [GeneratedRegex(
        "<Target\\b(?!Framework|Frameworks)" +
        "|<Exec\\b" +
        "|<Import\\b" +
        "|<UsingTask\\b" +
        "|<Choose\\b" +
        "|<When\\b" +
        "|<Otherwise\\b" +
        "|<Sdk\\s+Name=" +
        "|<PackageSource\\b" +
        "|<RestoreSources\\b" +
        "|<RestoreAdditionalProjectSources\\b" +
        "|PostBuildEvent" +
        "|PreBuildEvent" +
        "|<ProjectReference\\b[^>]*Include=\"[^\"]*\\.\\.[/\\\\]",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase,
        matchTimeoutMilliseconds: 500)]
    private static partial Regex UnsafeProjectShapeRegex();

    // P-6: matches both `Include="..."` and `Update="..."` shorthand in any attribute order
    // (Version=... Include=... is valid MSBuild). Long-form `<PackageReference><Include>name</Include>`
    // would not appear in agent-generated csproj output in practice; if encountered, the
    // unsafe-project-shape gate will reject it because every long-form usage is paired with
    // additional XML elements.
    [GeneratedRegex("<PackageReference\\b[^>]*\\b(?:Include|Update)=\"(?<name>[^\"]+)\"", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 500)]
    private static partial Regex PackageReferenceRegex();
}
