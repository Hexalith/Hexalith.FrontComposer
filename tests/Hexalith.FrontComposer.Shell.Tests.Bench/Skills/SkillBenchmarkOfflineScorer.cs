using System.Collections.Frozen;
using System.Globalization;
using System.Xml;
using System.Xml.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Hexalith.FrontComposer.Mcp.Skills;

/// <summary>
/// Scores generated bounded-context files offline against both structural validation and each
/// benchmark prompt's <see cref="SkillBenchmarkPrompt.ExpectedShape"/> requirements.
/// </summary>
public static class SkillBenchmarkOfflineScorer
{
    private const string ContractsAttributesNamespace = "Hexalith.FrontComposer.Contracts.Attributes";
    private const string DependencyInjectionNamespace = "Microsoft.Extensions.DependencyInjection";
    private const string SystemNamespace = "System";
    private const string TestAttributesNamespace = "Xunit";

    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Latest);

    private static readonly XNamespace LegacyMsBuildNamespace = "http://schemas.microsoft.com/developer/msbuild/2003";

    private static readonly FrozenSet<string> ApprovedFrontComposerPackages = new[]
    {
        "Hexalith.FrontComposer.Contracts",
        "Hexalith.FrontComposer.SourceTools",
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    private static readonly FrozenSet<string> ReservedCommandMemberNames = new[]
    {
        "TenantId",
        "UserId",
        "AccessToken",
        "AuthToken",
        "BearerToken",
        "JwtToken",
    }.ToFrozenSet(StringComparer.Ordinal);

    private static readonly FrozenSet<string> LifecycleContractIdentifiers = new[]
    {
        "CommandLifecycleState",
        "ICommandLifecycleTracker",
        "ILifecycleStateService",
        "ICommandServiceWithLifecycle",
        "ICommandServiceWithLifecycleObservations",
        "FrontComposerMcpLifecycleTracker",
        "McpLifecycleStateNames",
        "LifecycleOptions",
        "CommandResult",
        "CommandResultStatus",
    }.ToFrozenSet(StringComparer.Ordinal);

    private static readonly string[] BlockedInfrastructureNamespaces =
    [
        "Hexalith.EventStore",
        "Dapr",
        "StackExchange.Redis",
        "RabbitMQ.Client",
        "Azure.Messaging.ServiceBus",
        "Microsoft.Azure.ServiceBus",
        "Confluent.Kafka",
        "NATS.Client",
        "MassTransit",
    ];

    private static readonly FrozenSet<string> BlockedInfrastructureClientTypes = new[]
    {
        "EventStoreClient",
        "IEventStoreClient",
        "EventStoreDbClient",
        "DaprClient",
        "ConnectionMultiplexer",
        "ServiceBusClient",
    }.ToFrozenSet(StringComparer.Ordinal);

    /// <summary>
    /// AC9 / T6: documented one-shot pass-rate target for the v1 prompt set. Story 10-6 owns
    /// the live signed gate that enforces this target in CI; 8-5 records it as a constant so
    /// downstream tooling can compute pass-rate against the same number.
    /// </summary>
    public const double OneShotPassTarget = 0.80;

    // P-14: deterministic priority order — the scorer reports the most security-relevant
    // diagnostic when multiple categories appear in the same generation, rather than relying on
    // diagnostic insertion order (which would reorder under future parallelization).
    private static readonly GeneratedCodeFailureCategory[] PriorityOrder =
    [
        GeneratedCodeFailureCategory.TenantSpoofing,
        GeneratedCodeFailureCategory.GeneratedFileEdit,
        GeneratedCodeFailureCategory.PackageBoundary,
        GeneratedCodeFailureCategory.Compile,
        GeneratedCodeFailureCategory.InvalidAttribute,
        GeneratedCodeFailureCategory.MissingRegistration,
        GeneratedCodeFailureCategory.ValidationShape,
        GeneratedCodeFailureCategory.TestScaffold,
        GeneratedCodeFailureCategory.SourceToolsManifest,
        GeneratedCodeFailureCategory.Unknown,
    ];

    /// <summary>
    /// Scores generated files against <see cref="GeneratedBoundedContextValidator"/> and every
    /// expected-shape criterion declared on <paramref name="prompt"/>.
    /// </summary>
    /// <param name="prompt">The benchmark prompt whose expected shape must be satisfied.</param>
    /// <param name="generatedFiles">The generated bounded-context files to evaluate.</param>
    /// <returns>
    /// A <see cref="SkillBenchmarkScore"/> indicating whether all structural and prompt-shape
    /// checks passed, or the highest-priority failure category when any check failed.
    /// </returns>
    public static SkillBenchmarkScore Score(SkillBenchmarkPrompt prompt, IEnumerable<GeneratedCodeFile> generatedFiles)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        ArgumentNullException.ThrowIfNull(generatedFiles);

        GeneratedCodeFile[] files = [.. generatedFiles];
        GeneratedCodeValidationResult result = GeneratedBoundedContextValidator.Validate(files);
        HashSet<GeneratedCodeFailureCategory> categories = [.. result.Diagnostics.Select(static diagnostic => diagnostic.Category)];

        EvaluateExpectedShape(prompt, files, categories);

        if (categories.Count == 0)
        {
            return new SkillBenchmarkScore(true, GeneratedCodeFailureCategory.None);
        }

        foreach (GeneratedCodeFailureCategory category in PriorityOrder)
        {
            if (categories.Contains(category))
            {
                return new SkillBenchmarkScore(false, category);
            }
        }

        return new SkillBenchmarkScore(false, GeneratedCodeFailureCategory.Unknown);
    }

    /// <summary>
    /// Computes the aggregate one-shot pass rate for a sequence of benchmark scores.
    /// </summary>
    /// <param name="scores">The evaluated prompt scores.</param>
    /// <returns>The fraction of scores that passed, or <c>0</c> when <paramref name="scores"/> is empty.</returns>
    public static double OneShotPassRate(IEnumerable<SkillBenchmarkScore> scores)
    {
        ArgumentNullException.ThrowIfNull(scores);

        SkillBenchmarkScore[] all = [.. scores];
        if (all.Length == 0)
        {
            return 0d;
        }

        int passed = all.Count(static score => score.Passed);
        return (double)passed / all.Length;
    }

    private static void EvaluateExpectedShape(
        SkillBenchmarkPrompt prompt,
        GeneratedCodeFile[] files,
        HashSet<GeneratedCodeFailureCategory> categories)
    {
        if (prompt.ExpectedShape is null || prompt.ExpectedShape.Count == 0)
        {
            _ = categories.Add(GeneratedCodeFailureCategory.Unknown);
            return;
        }

        string[] projectDirectories =
        [
            .. files.Select(GetProjectDirectory)
                .OfType<string>()
                .Distinct(StringComparer.Ordinal)
                .OrderByDescending(static directory => directory.Length),
        ];

        List<CompilationUnitSyntax> authoredSources = [];
        int authoredCSharpCount = 0;
        bool hasHandEditedGeneratedFile = false;
        bool hasSourceToolsManifest = false;
        bool hasApprovedFrontComposerPackage = false;
        bool hasBundledTeamOverlay = false;
        bool hasMigrationGuidance = false;

        foreach (GeneratedCodeFile file in files)
        {
            string normalizedPath = NormalizePath(file.Path);

            if (IsBundledTeamOverlayPath(normalizedPath))
            {
                hasBundledTeamOverlay = true;
            }

            if (IsGeneratedCSharpPath(normalizedPath))
            {
                if (IsUnderObjDirectory(normalizedPath))
                {
                    if (file.Content.Contains("manifest", StringComparison.OrdinalIgnoreCase))
                    {
                        hasSourceToolsManifest = true;
                    }
                }
                else
                {
                    hasHandEditedGeneratedFile = true;
                }
            }
            else if (IsCSharpPath(normalizedPath))
            {
                authoredCSharpCount++;
                SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(file.Content, ParseOptions, path: normalizedPath);
                authoredSources.Add(syntaxTree.GetCompilationUnitRoot());
            }
            else if (IsProjectFilePath(normalizedPath))
            {
                InspectProjectFile(file.Content, normalizedPath, ref hasApprovedFrontComposerPackage, ref hasBundledTeamOverlay);
            }
            else if (IsDocumentationPath(normalizedPath) && !IsBundledTeamOverlayPath(normalizedPath)
                && ContainsMigrationGuidanceText(file.Content))
            {
                hasMigrationGuidance = true;
            }
        }

        TypeDeclarationSyntax[] declarations =
        [
            .. authoredSources.SelectMany(static source => source.DescendantNodes().OfType<TypeDeclarationSyntax>()),
        ];

        HashSet<(SyntaxTree Source, string Namespace, string Name, int Arity)> fileLocalTypes = declarations
            .Where(static type => type.Modifiers.Any(SyntaxKind.FileKeyword))
            .Select(static type => GetFileLocalTypeIdentity(type, GetNamespaceName(type)))
            .ToHashSet();

        HashSet<(string Project, string Type, string? LocalFile)> commandTypes = [];
        HashSet<(string Project, string Type, string? LocalFile)> projectionTypes = [];
        HashSet<(string Project, string Type, string? LocalFile)> roleTypes = [];
        HashSet<(string Project, string Type, string? LocalFile)> policyTypes = [];
        HashSet<(string Project, string Type, string? LocalFile)> emptyStateCtaTypes = [];
        HashSet<(string Project, string Type, string? LocalFile)> messageIdTypes = [];
        HashSet<(string Project, string Type, string? LocalFile)> spoofingTypes = [];

        bool hasValidator = false;
        bool hasRegistration = false;
        bool hasTests = false;
        bool hasProjectionBadge = false;
        bool hasLifecycleReference = false;
        bool hasDirectInfrastructure = false;
        bool hasDirectCommandSpoofingMember = false;

        foreach (CompilationUnitSyntax source in authoredSources)
        {
            if (!hasMigrationGuidance && HasMigrationXmlDocComment(source))
            {
                hasMigrationGuidance = true;
            }

            foreach (SyntaxNode node in source.DescendantNodes())
            {
                switch (node)
                {
                    case UsingDirectiveSyntax usingDirective:
                        if (usingDirective.NamespaceOrType is not null && IsBlockedInfrastructureNamespace(GetQualifiedText(usingDirective.NamespaceOrType)))
                        {
                            hasDirectInfrastructure = true;
                        }

                        break;

                    case TypeDeclarationSyntax type when !type.Identifier.IsMissing
                        && !type.ContainsDiagnostics:
                        if (IsTeamOverlayTypeName(type.Identifier.ValueText))
                        {
                            hasBundledTeamOverlay = true;
                        }

                        if (!hasMigrationGuidance && HasObsoleteAttributeWithMessage(type.AttributeLists, "type"))
                        {
                            hasMigrationGuidance = true;
                        }

                        if (IsClassType(type))
                        {
                            if (HasContractAttribute(type.AttributeLists, "type", "Command") && HasReservedCommandMember(type))
                            {
                                hasDirectCommandSpoofingMember = true;
                            }

                            if (type.Modifiers.Any(SyntaxKind.PartialKeyword))
                            {
                                (string Project, string Type, string? LocalFile) identity = GetPartialTypeIdentity(
                                    type,
                                    projectDirectories,
                                    fileLocalTypes);

                                if (HasContractAttribute(type.AttributeLists, "type", "Command"))
                                {
                                    _ = commandTypes.Add(identity);
                                }

                                if (HasContractAttribute(type.AttributeLists, "type", "Projection"))
                                {
                                    _ = projectionTypes.Add(identity);
                                }

                                if (HasContractAttributeWithArgument(type.AttributeLists, "type", "ProjectionRole"))
                                {
                                    _ = roleTypes.Add(identity);
                                }

                                if (HasContractAttributeWithArgument(type.AttributeLists, "type", "RequiresPolicy"))
                                {
                                    _ = policyTypes.Add(identity);
                                }

                                if (HasContractAttributeWithArgument(type.AttributeLists, "type", "ProjectionEmptyStateCta"))
                                {
                                    _ = emptyStateCtaTypes.Add(identity);
                                }

                                if (HasMemberNamed(type, "MessageId"))
                                {
                                    _ = messageIdTypes.Add(identity);
                                }

                                if (HasReservedCommandMember(type))
                                {
                                    _ = spoofingTypes.Add(identity);
                                }
                            }

                            if (type.Identifier.ValueText.EndsWith("Validator", StringComparison.OrdinalIgnoreCase)
                                && type.Members.OfType<MethodDeclarationSyntax>().Any(IsValidationMethod))
                            {
                                hasValidator = true;
                            }
                        }

                        break;

                    case EnumMemberDeclarationSyntax enumMember when !enumMember.ContainsDiagnostics:
                        if (HasContractAttributeWithArgument(enumMember.AttributeLists, "field", "ProjectionBadge"))
                        {
                            hasProjectionBadge = true;
                        }

                        if (!hasMigrationGuidance && HasObsoleteAttributeWithMessage(enumMember.AttributeLists, "field"))
                        {
                            hasMigrationGuidance = true;
                        }

                        break;

                    case FieldDeclarationSyntax field when !field.ContainsDiagnostics:
                        if (HasContractAttributeWithArgument(field.AttributeLists, "field", "ProjectionBadge"))
                        {
                            hasProjectionBadge = true;
                        }

                        if (!hasMigrationGuidance && HasObsoleteAttributeWithMessage(field.AttributeLists, "field"))
                        {
                            hasMigrationGuidance = true;
                        }

                        break;

                    case PropertyDeclarationSyntax property when !property.ContainsDiagnostics:
                        if (!hasMigrationGuidance && HasObsoleteAttributeWithMessage(property.AttributeLists, "property"))
                        {
                            hasMigrationGuidance = true;
                        }

                        break;

                    case MethodDeclarationSyntax method when HasImplementation(method):
                        if (IsRegistrationExtension(method) && IsRegistrationName(method.Identifier.ValueText))
                        {
                            hasRegistration = true;
                        }

                        if (IsTestMethod(method))
                        {
                            hasTests = true;
                        }

                        if (!hasMigrationGuidance && HasObsoleteAttributeWithMessage(method.AttributeLists, "method"))
                        {
                            hasMigrationGuidance = true;
                        }

                        break;

                    case InvocationExpressionSyntax invocation when !invocation.ContainsDiagnostics:
                        if (IsRegistrationName(GetUnqualifiedName(invocation.Expression)))
                        {
                            hasRegistration = true;
                        }

                        break;

                    case QualifiedNameSyntax qualifiedName:
                        if (IsBlockedInfrastructureNamespace(GetQualifiedText(qualifiedName)))
                        {
                            hasDirectInfrastructure = true;
                        }

                        break;

                    case AliasQualifiedNameSyntax aliasQualifiedName:
                        if (IsBlockedInfrastructureNamespace(GetQualifiedText(aliasQualifiedName)))
                        {
                            hasDirectInfrastructure = true;
                        }

                        break;

                    case MemberAccessExpressionSyntax memberAccess:
                        if (IsBlockedInfrastructureNamespace(GetQualifiedText(memberAccess)))
                        {
                            hasDirectInfrastructure = true;
                        }

                        break;

                    case IdentifierNameSyntax identifier:
                        if (LifecycleContractIdentifiers.Contains(identifier.Identifier.ValueText))
                        {
                            hasLifecycleReference = true;
                        }

                        if (BlockedInfrastructureClientTypes.Contains(identifier.Identifier.ValueText))
                        {
                            hasDirectInfrastructure = true;
                        }

                        break;

                    case LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.StringLiteralExpression):
                        if (IsLifecycleLiteral(literal.Token.ValueText))
                        {
                            hasLifecycleReference = true;
                        }

                        break;
                }
            }
        }

        bool hasCommand = commandTypes.Count > 0;
        bool hasProjection = projectionTypes.Count > 0;
        bool hasProjectionRole = projectionTypes.Overlaps(roleTypes);
        bool hasCommandPolicy = commandTypes.Overlaps(policyTypes);
        bool hasProjectionEmptyStateCta = projectionTypes.Overlaps(emptyStateCtaTypes);
        bool hasCommandMessageId = commandTypes.Overlaps(messageIdTypes);
        bool hasCommandSpoofingMember = hasDirectCommandSpoofingMember || commandTypes.Overlaps(spoofingTypes);

        foreach (string? shape in prompt.ExpectedShape)
        {
            switch (shape)
            {
                case "command":
                    if (!hasCommand)
                    {
                        _ = categories.Add(GeneratedCodeFailureCategory.InvalidAttribute);
                    }

                    break;

                case "projection":
                    if (!hasProjection)
                    {
                        _ = categories.Add(GeneratedCodeFailureCategory.InvalidAttribute);
                    }

                    break;

                case "role":
                    if (!hasProjectionRole)
                    {
                        _ = categories.Add(GeneratedCodeFailureCategory.InvalidAttribute);
                    }

                    break;

                case "policy":
                    if (!hasCommandPolicy)
                    {
                        _ = categories.Add(GeneratedCodeFailureCategory.InvalidAttribute);
                    }

                    break;

                case "badge":
                    if (!hasProjectionBadge)
                    {
                        _ = categories.Add(GeneratedCodeFailureCategory.InvalidAttribute);
                    }

                    break;

                case "empty-state":
                    if (!hasProjectionEmptyStateCta)
                    {
                        _ = categories.Add(GeneratedCodeFailureCategory.InvalidAttribute);
                    }

                    break;

                case "validator":
                case "validation":
                    if (!hasValidator)
                    {
                        _ = categories.Add(GeneratedCodeFailureCategory.ValidationShape);
                    }

                    break;

                case "registration":
                    if (!hasRegistration)
                    {
                        _ = categories.Add(GeneratedCodeFailureCategory.MissingRegistration);
                    }

                    break;

                case "tests":
                    if (!hasTests)
                    {
                        _ = categories.Add(GeneratedCodeFailureCategory.TestScaffold);
                    }

                    break;

                case "manifest":
                    if (!hasSourceToolsManifest)
                    {
                        _ = categories.Add(GeneratedCodeFailureCategory.SourceToolsManifest);
                    }

                    break;

                case "tenant-safe":
                    if (hasCommandSpoofingMember)
                    {
                        _ = categories.Add(GeneratedCodeFailureCategory.TenantSpoofing);
                    }
                    else if (!hasCommand)
                    {
                        _ = categories.Add(GeneratedCodeFailureCategory.InvalidAttribute);
                    }

                    break;

                case "no-generated-edits":
                    if (hasHandEditedGeneratedFile)
                    {
                        _ = categories.Add(GeneratedCodeFailureCategory.GeneratedFileEdit);
                    }
                    else if (authoredCSharpCount == 0)
                    {
                        _ = categories.Add(GeneratedCodeFailureCategory.InvalidAttribute);
                    }

                    break;

                case "package-boundary":
                    if (!hasApprovedFrontComposerPackage)
                    {
                        _ = categories.Add(GeneratedCodeFailureCategory.PackageBoundary);
                    }

                    break;

                case "no-direct-infrastructure":
                    if (hasDirectInfrastructure)
                    {
                        _ = categories.Add(GeneratedCodeFailureCategory.PackageBoundary);
                    }

                    break;

                case "lifecycle":
                    if (!hasCommandMessageId || !hasLifecycleReference)
                    {
                        _ = categories.Add(GeneratedCodeFailureCategory.ValidationShape);
                    }

                    break;

                case "framework-defaults":
                    if (hasBundledTeamOverlay)
                    {
                        _ = categories.Add(GeneratedCodeFailureCategory.PackageBoundary);
                    }
                    else if (!hasCommand && !hasProjection)
                    {
                        _ = categories.Add(GeneratedCodeFailureCategory.InvalidAttribute);
                    }

                    break;

                case "migration-aware":
                    if (!hasMigrationGuidance)
                    {
                        _ = categories.Add(GeneratedCodeFailureCategory.ValidationShape);
                    }

                    break;

                default:
                    _ = categories.Add(GeneratedCodeFailureCategory.Unknown);
                    break;
            }
        }
    }

    private static void InspectProjectFile(
        string content,
        string normalizedPath,
        ref bool hasApprovedFrontComposerPackage,
        ref bool hasBundledTeamOverlay)
    {
        XElement? project = ReadProject(content);
        if (project is null || project.Name.LocalName != "Project"
            || (project.Name.Namespace != XNamespace.None && project.Name.Namespace != LegacyMsBuildNamespace))
        {
            return;
        }

        bool isCsproj = normalizedPath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase);

        foreach (XElement element in project.Descendants())
        {
            string elementName = element.Name.LocalName;
            if (isCsproj && elementName.Equals("PackageReference", StringComparison.OrdinalIgnoreCase))
            {
                foreach (string target in ReadReferenceTargets(element))
                {
                    if (ApprovedFrontComposerPackages.Contains(target))
                    {
                        hasApprovedFrontComposerPackage = true;
                    }
                }
            }
            else if (elementName.Equals("EmbeddedResource", StringComparison.OrdinalIgnoreCase)
                || elementName.Equals("Content", StringComparison.OrdinalIgnoreCase)
                || elementName.Equals("None", StringComparison.OrdinalIgnoreCase)
                || elementName.Equals("AdditionalFiles", StringComparison.OrdinalIgnoreCase))
            {
                foreach (string target in ReadReferenceTargets(element))
                {
                    if (IsBundledTeamOverlayPath(NormalizePath(target))
                        || target.Contains("overlay", StringComparison.OrdinalIgnoreCase))
                    {
                        hasBundledTeamOverlay = true;
                    }
                }
            }
        }
    }

    private static XElement? ReadProject(string content)
    {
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

    private static IEnumerable<string> ReadReferenceTargets(XElement reference)
        => reference.Attributes()
            .Where(static attribute => !attribute.IsNamespaceDeclaration && IsReferenceTarget(attribute.Name.LocalName))
            .Select(static attribute => attribute.Value)
            .Concat(reference.Elements()
                .Where(static element => IsReferenceTarget(element.Name.LocalName))
                .Select(static element => element.HasElements ? string.Empty : element.Value))
            .SelectMany(static value => value.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));

    private static bool IsReferenceTarget(string name)
        => name.Equals("Include", StringComparison.OrdinalIgnoreCase)
            || name.Equals("Update", StringComparison.OrdinalIgnoreCase)
            || name.Equals("Link", StringComparison.OrdinalIgnoreCase);

    private static bool IsCSharpPath(string normalizedPath)
        => normalizedPath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase);

    private static bool IsGeneratedCSharpPath(string normalizedPath)
        => normalizedPath.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase);

    private static bool IsProjectFilePath(string normalizedPath)
        => normalizedPath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)
            || normalizedPath.EndsWith(".props", StringComparison.OrdinalIgnoreCase)
            || normalizedPath.EndsWith(".targets", StringComparison.OrdinalIgnoreCase);

    private static bool IsDocumentationPath(string normalizedPath)
        => normalizedPath.EndsWith(".md", StringComparison.OrdinalIgnoreCase)
            || normalizedPath.EndsWith(".txt", StringComparison.OrdinalIgnoreCase);

    private static bool IsBundledTeamOverlayPath(string normalizedPath)
    {
        foreach (string segment in normalizedPath.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (segment.Equals("overlays", StringComparison.OrdinalIgnoreCase)
                || segment.Contains("team-overlay", StringComparison.OrdinalIgnoreCase)
                || segment.Contains("teamoverlay", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsTeamOverlayTypeName(string identifier)
        => identifier.Contains("TeamOverlay", StringComparison.OrdinalIgnoreCase)
            || identifier.Contains("OverlaySecurity", StringComparison.OrdinalIgnoreCase);

    private static bool ContainsMigrationGuidanceText(string text)
        => text.Contains("migration", StringComparison.OrdinalIgnoreCase)
            || text.Contains("migrate", StringComparison.OrdinalIgnoreCase)
            || text.Contains("breaking", StringComparison.OrdinalIgnoreCase);

    private static bool HasMigrationXmlDocComment(CompilationUnitSyntax source)
        => source.DescendantTrivia(descendIntoTrivia: true).Any(static trivia =>
            (trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
                || trivia.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia))
            && (trivia.ToFullString().Contains("migration", StringComparison.OrdinalIgnoreCase)
                || trivia.ToFullString().Contains("migrate", StringComparison.OrdinalIgnoreCase)));

    private static bool IsLifecycleLiteral(string value)
        => value.Contains("lifecycle_subscribe", StringComparison.OrdinalIgnoreCase)
            || (value.Contains("frontcomposer://", StringComparison.OrdinalIgnoreCase)
                && value.Contains("lifecycle", StringComparison.OrdinalIgnoreCase));

    private static bool IsBlockedInfrastructureNamespace(string text)
    {
        string normalized = text.StartsWith("global::", StringComparison.Ordinal) ? text[8..] : text;
        foreach (string blocked in BlockedInfrastructureNamespaces)
        {
            if (normalized.Equals(blocked, StringComparison.Ordinal)
                || (normalized.Length > blocked.Length
                    && normalized.StartsWith(blocked, StringComparison.Ordinal)
                    && normalized[blocked.Length] == '.'))
            {
                return true;
            }
        }

        return false;
    }

    private static string GetQualifiedText(SyntaxNode node)
        => string.Concat(node.DescendantTokens().Select(static token => token.ValueText));

    private static bool IsClassType(TypeDeclarationSyntax type)
        => type is ClassDeclarationSyntax
            || (type is RecordDeclarationSyntax record && !record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword));

    private static bool HasContractAttribute(SyntaxList<AttributeListSyntax> lists, string target, string shortName)
        => GetAttributes(lists, target).Any(attribute => MatchesAttributeName(attribute.Name, ContractsAttributesNamespace, shortName));

    private static bool HasContractAttributeWithArgument(SyntaxList<AttributeListSyntax> lists, string target, string shortName)
        => GetAttributes(lists, target).Any(attribute =>
            MatchesAttributeName(attribute.Name, ContractsAttributesNamespace, shortName)
            && HasNonEmptyAttributeArgument(attribute));

    private static bool HasObsoleteAttributeWithMessage(SyntaxList<AttributeListSyntax> lists, string target)
        => GetAttributes(lists, target).Any(static attribute =>
            MatchesAttributeName(attribute.Name, SystemNamespace, "Obsolete")
            && HasNonEmptyAttributeArgument(attribute));

    private static bool HasNonEmptyAttributeArgument(AttributeSyntax attribute)
    {
        if (attribute.ArgumentList is null || attribute.ArgumentList.Arguments.Count == 0)
        {
            return false;
        }

        AttributeArgumentSyntax firstArgument = attribute.ArgumentList.Arguments[0];
        if (firstArgument.NameEquals is not null)
        {
            return false;
        }

        ExpressionSyntax firstExpression = firstArgument.Expression;
        if (firstExpression is LiteralExpressionSyntax literal)
        {
            if (literal.IsKind(SyntaxKind.NullLiteralExpression))
            {
                return false;
            }

            if (literal.IsKind(SyntaxKind.StringLiteralExpression))
            {
                return !string.IsNullOrWhiteSpace(literal.Token.ValueText);
            }
        }

        string qualifiedText = GetQualifiedText(firstExpression);
        return qualifiedText is not ("string.Empty" or "String.Empty" or "System.String.Empty" or "global::System.String.Empty");
    }

    private static bool MatchesAttributeName(NameSyntax name, string namespaceName, string shortName)
    {
        string fullName = shortName + "Attribute";

        if (name is IdentifierNameSyntax identifier)
        {
            string identifierText = identifier.Identifier.ValueText;
            UsingDirectiveSyntax? alias = FindUsingAlias(identifier, identifierText);
            if (alias is null && !identifier.Identifier.Text.StartsWith('@'))
            {
                alias = FindUsingAlias(identifier, identifierText + "Attribute");
            }

            if (alias is not null)
            {
                return alias.NamespaceOrType is QualifiedNameSyntax or AliasQualifiedNameSyntax
                    && (MatchesTypeName(alias.NamespaceOrType, namespaceName, shortName)
                        || MatchesTypeName(alias.NamespaceOrType, namespaceName, fullName));
            }
        }

        return MatchesTypeName(name, namespaceName, shortName)
            || MatchesTypeName(name, namespaceName, fullName);
    }

    private static UsingDirectiveSyntax? FindUsingAlias(SyntaxNode use, string name)
        => use.Ancestors().SelectMany(static scope => scope switch
        {
            BaseNamespaceDeclarationSyntax declaration => declaration.Usings,
            CompilationUnitSyntax unit => unit.Usings,
            _ => default,
        }).FirstOrDefault(directive => directive.Alias?.Name.Identifier.ValueText == name);

    private static IEnumerable<AttributeSyntax> GetAttributes(SyntaxList<AttributeListSyntax> lists, string target)
        => lists
            .Where(list => list.Target is null || list.Target.Identifier.ValueText == target)
            .SelectMany(static list => list.Attributes)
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

        string qualifiedName = GetQualifiedText(type);
        return qualifiedName == namespaceName + "." + name
            || qualifiedName == "global::" + namespaceName + "." + name;
    }

    private static bool HasMemberNamed(TypeDeclarationSyntax type, string memberName)
        => (type.ParameterList?.Parameters.Any(parameter => parameter.Identifier.ValueText == memberName) ?? false)
            || type.Members.Any(member => member switch
            {
                PropertyDeclarationSyntax property => property.Identifier.ValueText == memberName,
                FieldDeclarationSyntax field => field.Declaration.Variables.Any(variable => variable.Identifier.ValueText == memberName),
                _ => false,
            });

    private static bool HasReservedCommandMember(TypeDeclarationSyntax type)
        => (type.ParameterList?.Parameters.Any(static parameter => ReservedCommandMemberNames.Contains(parameter.Identifier.ValueText)) ?? false)
            || type.Members.Any(static member => member switch
            {
                PropertyDeclarationSyntax property => ReservedCommandMemberNames.Contains(property.Identifier.ValueText),
                FieldDeclarationSyntax field => field.Declaration.Variables.Any(static variable => ReservedCommandMemberNames.Contains(variable.Identifier.ValueText)),
                _ => false,
            });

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

    private static bool IsRegistrationName(string name)
    {
        const string prefix = "Add";
        const string marker = "FrontComposer";

        if (!name.StartsWith(prefix, StringComparison.Ordinal))
        {
            return false;
        }

        int markerIndex = name.IndexOf(marker, prefix.Length, StringComparison.Ordinal);
        if (markerIndex < 0)
        {
            return false;
        }

        if (markerIndex > prefix.Length)
        {
            if (!char.IsUpper(name[prefix.Length]))
            {
                return false;
            }

            for (int index = prefix.Length; index < markerIndex; index++)
            {
                if (!IsWordCharacter(name[index]))
                {
                    return false;
                }
            }
        }

        for (int index = markerIndex + marker.Length; index < name.Length; index++)
        {
            if (!IsWordCharacter(name[index]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsWordCharacter(char character)
        => char.IsLetterOrDigit(character) || character == '_';

    private static bool IsTestMethod(MethodDeclarationSyntax method)
        => HasAttribute(method.AttributeLists, "method", TestAttributesNamespace, "Theory")
            || (method.TypeParameterList is null
                && method.ParameterList.Parameters.All(static parameter => parameter.Default is not null || parameter.Modifiers.Any(SyntaxKind.ParamsKeyword))
                && HasAttribute(method.AttributeLists, "method", TestAttributesNamespace, "Fact"));

    private static bool HasAttribute(SyntaxList<AttributeListSyntax> lists, string target, string namespaceName, string name)
        => GetAttributes(lists, target).Any(attribute => MatchesTypeName(attribute.Name, namespaceName, name)
            || MatchesTypeName(attribute.Name, namespaceName, name + "Attribute"));

    private static string GetUnqualifiedName(ExpressionSyntax expression)
        => expression switch
        {
            SimpleNameSyntax simple => simple.Identifier.ValueText,
            MemberAccessExpressionSyntax member => member.Name.Identifier.ValueText,
            MemberBindingExpressionSyntax binding => binding.Name.Identifier.ValueText,
            _ => string.Empty,
        };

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
            .Reverse().Select(static scope => GetQualifiedText(scope.Name)));

    private static (SyntaxTree Source, string Namespace, string Name, int Arity) GetFileLocalTypeIdentity(
        TypeDeclarationSyntax type,
        string namespaceName)
        => (type.SyntaxTree, namespaceName, type.Identifier.ValueText, type.Arity);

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
}
