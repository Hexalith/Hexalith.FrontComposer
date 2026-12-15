using System.Collections.Immutable;

using Hexalith.FrontComposer.SourceTools.Diagnostics;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Hexalith.FrontComposer.SourceTools.Parsing;
/// <summary>
/// Parses [Projection]-annotated types into DomainModel IR.
/// Pure function: no side effects, no Compilation references in output.
/// </summary>
public static class AttributeParser {
    private const string BoundedContextAttributeName = "Hexalith.FrontComposer.Contracts.Attributes.BoundedContextAttribute";
    private const string ProjectionRoleEnumName = "Hexalith.FrontComposer.Contracts.Attributes.ProjectionRole";
    private const string ProjectionRoleAttributeName = "Hexalith.FrontComposer.Contracts.Attributes.ProjectionRoleAttribute";
    private const string BadgeSlotEnumName = "Hexalith.FrontComposer.Contracts.Attributes.BadgeSlot";
    private const string ProjectionBadgeAttributeName = "Hexalith.FrontComposer.Contracts.Attributes.ProjectionBadgeAttribute";
    private const string ColumnPriorityAttributeName = "Hexalith.FrontComposer.Contracts.Attributes.ColumnPriorityAttribute";
    private const string ProjectionFieldGroupAttributeName = "Hexalith.FrontComposer.Contracts.Attributes.ProjectionFieldGroupAttribute";
    private const string ProjectionEmptyStateCtaAttributeName = "Hexalith.FrontComposer.Contracts.Attributes.ProjectionEmptyStateCtaAttribute";
    private const string RelativeTimeAttributeName = "Hexalith.FrontComposer.Contracts.Attributes.RelativeTimeAttribute";
    private const string CurrencyAttributeName = "Hexalith.FrontComposer.Contracts.Attributes.CurrencyAttribute";
    private const string DescriptionAttributeName = "System.ComponentModel.DescriptionAttribute";
    private const string DisplayAttributeName = "System.ComponentModel.DataAnnotations.DisplayAttribute";
    private const string SuppressMessageAttributeName = "System.Diagnostics.CodeAnalysis.SuppressMessageAttribute";
    private const string UnconditionalSuppressMessageAttributeName =
        "System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessageAttribute";

    /// <summary>
    /// Story 4-5 D9 / D16 — reserved catch-all label for properties with no
    /// <c>[ProjectionFieldGroup]</c> annotation. Adopters who name a group with this label
    /// (case-insensitive) trigger HFC1030 Information at Parse stage.
    /// </summary>
    public const string FieldGroupCatchAllLabel = "Additional details";
    private static readonly EquatableArray<BadgeMappingEntry> EmptyBadgeMappings = new(ImmutableArray<BadgeMappingEntry>.Empty);
    private static readonly EquatableArray<EnumDisplayNameEntry> EmptyEnumDisplayNames = new(ImmutableArray<EnumDisplayNameEntry>.Empty);
    private static readonly EquatableArray<DiagnosticInfo> EmptyDiagnostics = new(ImmutableArray<DiagnosticInfo>.Empty);
    private static readonly ParseResult EmptyParseResult = new(null, EmptyDiagnostics);
    private static readonly SymbolDisplayFormat FullyQualifiedTypeNameFormat = new(
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces);

    /// <summary>
    /// Parses a [Projection]-annotated type into a ParseResult containing IR and diagnostics.
    /// </summary>
    public static ParseResult Parse(GeneratorAttributeSyntaxContext context, CancellationToken ct) {
        if (context.TargetSymbol is not INamedTypeSymbol typeSymbol) {
            return EmptyParseResult;
        }

        return Parse(typeSymbol, context.TargetNode, context.SemanticModel.Compilation, ct);
    }

    /// <summary>
    /// Parses a single projection type into a ParseResult containing IR and diagnostics.
    /// </summary>
    /// <param name="typeSymbol">The projection type to parse.</param>
    /// <param name="targetNode">The syntax node declaring the projection type.</param>
    /// <param name="ct">Cancellation token for generator responsiveness.</param>
    /// <returns>The parsed IR and any collected diagnostics.</returns>
    public static ParseResult Parse(
        INamedTypeSymbol typeSymbol,
        SyntaxNode targetNode,
        Compilation compilation,
        CancellationToken ct) {
        if (typeSymbol is null)
        {
            throw new ArgumentNullException(nameof(typeSymbol));
        }

        if (targetNode is null)
        {
            throw new ArgumentNullException(nameof(targetNode));
        }

        if (compilation is null)
        {
            throw new ArgumentNullException(nameof(compilation));
        }

        if (ct.IsCancellationRequested) {
            return EmptyParseResult;
        }

        List<DiagnosticInfo> diagnostics = [];
        string filePath = GetFilePath(targetNode);
        Microsoft.CodeAnalysis.Text.LinePosition linePos = GetLinePosition(targetNode);

        // Validate type kind
        ValidateTypeKind(typeSymbol, targetNode, diagnostics, filePath, linePos);

        if (ct.IsCancellationRequested) {
            return EmptyParseResult;
        }

        // Extract type info
        string typeName = typeSymbol.Name;
        string ns = typeSymbol.ContainingNamespace?.IsGlobalNamespace == true
            ? string.Empty
            : typeSymbol.ContainingNamespace?.ToDisplayString() ?? string.Empty;
        NestedProjectionIdentity? nestedProjection = null;
        if (typeSymbol.ContainingType is not null)
        {
            for (INamedTypeSymbol? current = typeSymbol; current is not null; current = current.ContainingType)
            {
                if (current.DeclaredAccessibility != Accessibility.Public)
                {
                    diagnostics.Add(new DiagnosticInfo(
                        "HFC1004",
                        string.Format("[Projection] type '{0}' has non-public declaration '{1}'. Make the nested projection and every containing type public to generate its view and state.", typeSymbol.Name, current.Name),
                        "Warning",
                        filePath,
                        linePos.Line,
                        linePos.Character));
                    return new ParseResult(null, new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutableArray()));
                }
            }

            nestedProjection = new NestedProjectionIdentity(typeSymbol, compilation, ns);
        }

        // Parse attributes on the type
        string? boundedContext = ParseBoundedContext(typeSymbol, diagnostics, filePath, linePos, out string? boundedContextDisplayLabel);
        string? projectionRole = ParseProjectionRole(typeSymbol, diagnostics, filePath, linePos, out string? projectionRoleWhenState, out AttributeData? roleAttributeData);
        string? displayName = ParseDisplayAttribute(typeSymbol, out string? displayGroupName);
        string? emptyStateCtaCommandTypeName = ParseProjectionEmptyStateCta(typeSymbol);

        if (ct.IsCancellationRequested) {
            return EmptyParseResult;
        }

        // Parse properties
        ImmutableArray<PropertyModel>.Builder propertiesBuilder = ImmutableArray.CreateBuilder<PropertyModel>();

        IEnumerable<IPropertySymbol> propertySymbols = typeSymbol.GetMembers()
            .OfType<IPropertySymbol>()
            .Where(static propertySymbol =>
                propertySymbol.DeclaredAccessibility == Accessibility.Public
                && !propertySymbol.IsStatic
                && !propertySymbol.IsIndexer);

        // Multiple declarations retain their canonical order across syntax-tree permutations.
        // Within one declaration, use the source positions (including record parameters), not GetMembers order.
        IOrderedEnumerable<IPropertySymbol> orderedProperties = typeSymbol.DeclaringSyntaxReferences.Length > 1
            ? propertySymbols.OrderBy(static propertySymbol => propertySymbol.Name, StringComparer.Ordinal)
            : propertySymbols
                .OrderBy(static propertySymbol => propertySymbol.Locations
                    .FirstOrDefault(static location => location.IsInSource)?.SourceSpan.Start ?? int.MaxValue)
                .ThenBy(static propertySymbol => propertySymbol.Name, StringComparer.Ordinal);

        foreach (IPropertySymbol propertySymbol in orderedProperties)
        {
            if (ct.IsCancellationRequested) {
                return EmptyParseResult;
            }

            PropertyModel property = ParseProperty(propertySymbol, typeSymbol, typeName, diagnostics, (filePath, linePos), compilation);
            propertiesBuilder.Add(property);
        }

        EquatableArray<PropertyModel> parsedProperties = new(propertiesBuilder.ToImmutable());

        // Story 4-4 T6.5 / D15 — HFC1028 per-projection dedupe: fire once per projection that
        // declares ≥ 2 properties with the SAME explicit non-null [ColumnPriority] value.
        EmitColumnPriorityCollisionDiagnostic(typeSymbol, parsedProperties, diagnostics, filePath, linePos);

        // Story 4-5 T6.4 / D9 / D16 — HFC1030 per-projection dedupe: fire once per projection
        // that declares any [ProjectionFieldGroup] whose name case-insensitively matches the
        // reserved catch-all label. Information severity; fail-soft pass-through (the group
        // name is preserved on the IR so emit still renders the colliding accordion).
        EmitFieldGroupCatchAllCollisionDiagnostic(typeSymbol, parsedProperties, diagnostics, filePath, linePos);

        // Story 4-1 T1.4 — validate WhenState CSV against the projection's status-enum type.
        // Emits HFC1022 per unknown member. Unknown members still flow through to the IR
        // (fail-soft; runtime string compare silently never matches).
        ValidateWhenStateAgainstStatusEnum(
            typeSymbol,
            projectionRoleWhenState,
            parsedProperties,
            diagnostics,
            filePath,
            linePos);

        var model = new DomainModel(
            typeName,
            ns,
            boundedContext,
            boundedContextDisplayLabel,
            projectionRole,
            parsedProperties,
            projectionRoleWhenState,
            displayName,
            displayGroupName,
            filePath,
            linePos.Line,
            linePos.Character,
            emptyStateCtaCommandTypeName,
            nestedProjection);

        return new ParseResult(
            model,
            new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutableArray()));
    }

    private static void ValidateTypeKind(
        INamedTypeSymbol typeSymbol,
        SyntaxNode targetNode,
        List<DiagnosticInfo> diagnostics,
        string filePath,
        Microsoft.CodeAnalysis.Text.LinePosition linePos) {
        // Check partial keyword
        bool isPartial = targetNode is TypeDeclarationSyntax tds
            && tds.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword));
        if (!isPartial) {
            diagnostics.Add(new DiagnosticInfo(
                "HFC1003",
                string.Format("[Projection] type '{0}' should be declared as partial for source generator to emit code", typeSymbol.Name),
                "Warning",
                filePath,
                linePos.Line,
                linePos.Character));
        }

        // Check for struct types
        if (typeSymbol.TypeKind == TypeKind.Struct) {
            diagnostics.Add(new DiagnosticInfo(
                "HFC1004",
                string.Format("[Projection] attribute on '{0}' is not supported: structs are not supported. Only non-abstract, non-generic classes and records are supported", typeSymbol.Name),
                "Warning",
                filePath,
                linePos.Line,
                linePos.Character));
        }

        // Check for abstract types
        if (typeSymbol.IsAbstract) {
            diagnostics.Add(new DiagnosticInfo(
                "HFC1004",
                string.Format("[Projection] attribute on '{0}' is not supported: abstract types are not supported. Only non-abstract, non-generic classes and records are supported", typeSymbol.Name),
                "Warning",
                filePath,
                linePos.Line,
                linePos.Character));
        }

        // Check for generic types
        if (typeSymbol.IsGenericType) {
            diagnostics.Add(new DiagnosticInfo(
                "HFC1004",
                string.Format("[Projection] attribute on '{0}' is not supported: generic types are not supported. Only non-abstract, non-generic classes and records are supported", typeSymbol.Name),
                "Warning",
                filePath,
                linePos.Line,
                linePos.Character));
        }

        // Check for nested class in non-partial outer
        if (typeSymbol.ContainingType is INamedTypeSymbol containingType) {
            SyntaxReference? outerRef = containingType.DeclaringSyntaxReferences.FirstOrDefault();
            bool outerIsPartial = outerRef?.GetSyntax() is TypeDeclarationSyntax outerTds
                && outerTds.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword));

            if (!outerIsPartial) {
                diagnostics.Add(new DiagnosticInfo(
                    "HFC1004",
                    string.Format("[Projection] attribute on '{0}' is not supported: nested in non-partial type '{1}'. Only non-abstract, non-generic classes and records are supported", typeSymbol.Name, containingType.Name),
                    "Warning",
                    filePath,
                    linePos.Line,
                    linePos.Character));
            }
        }

    }

    private static string? ParseBoundedContext(
        INamedTypeSymbol typeSymbol,
        List<DiagnosticInfo> diagnostics,
        string filePath,
        Microsoft.CodeAnalysis.Text.LinePosition linePos,
        out string? displayLabel) {
        displayLabel = null;
        foreach (AttributeData attr in typeSymbol.GetAttributes()) {
            if (attr.AttributeClass?.ToDisplayString() == BoundedContextAttributeName) {
                // Extract DisplayLabel from named arguments
                foreach (KeyValuePair<string, TypedConstant> namedArg in attr.NamedArguments) {
                    if (namedArg.Key == "DisplayLabel" && namedArg.Value.Value is string label
                        && !string.IsNullOrWhiteSpace(label)) {
                        displayLabel = label;
                    }
                }

                if (attr.ConstructorArguments.Length > 0) {
                    TypedConstant arg = attr.ConstructorArguments[0];
                    if (arg.Value is string name && !string.IsNullOrWhiteSpace(name)) {
                        return name.Trim();
                    }

                    // BoundedContext name is invalid — clear any captured DisplayLabel
                    displayLabel = null;
                    diagnostics.Add(new DiagnosticInfo(
                        "HFC1005",
                        string.Format("Invalid argument for attribute 'BoundedContext' on type '{0}': name must be a non-empty string", typeSymbol.Name),
                        "Warning",
                        filePath,
                        linePos.Line,
                        linePos.Character));
                }

                return null;
            }
        }

        return null;
    }

    private static string? ParseProjectionRole(
        INamedTypeSymbol typeSymbol,
        List<DiagnosticInfo> diagnostics,
        string filePath,
        Microsoft.CodeAnalysis.Text.LinePosition linePos,
        out string? whenState,
        out AttributeData? roleAttributeData) {
        whenState = null;
        roleAttributeData = null;
        foreach (AttributeData attr in typeSymbol.GetAttributes()) {
            if (attr.AttributeClass?.ToDisplayString() == ProjectionRoleAttributeName) {
                roleAttributeData = attr;

                // Story 4-1 D2 / T1.3 — extract optional WhenState named argument (init-only).
                // Empty/whitespace → treated as absent (D3). Explicit null also treated as absent.
                foreach (KeyValuePair<string, TypedConstant> namedArg in attr.NamedArguments) {
                    if (namedArg.Key == "WhenState") {
                        if (namedArg.Value.Value is string raw && !string.IsNullOrWhiteSpace(raw)) {
                            whenState = raw;
                        }
                    }
                }

                string? parsedRole = null;
                if (attr.ConstructorArguments.Length > 0) {
                    TypedConstant arg = attr.ConstructorArguments[0];
                    if (arg.Value is int enumValue) {
                        if (TryResolveEnumMemberName(attr.AttributeClass!.ContainingAssembly, ProjectionRoleEnumName, enumValue, out string roleName)) {
                            parsedRole = roleName;
                        }
                        else {
                            // Story 4-1 D15 / T1.5 / AC7 — unknown numeric role value: emit HFC1024
                            // (Warning), carry the raw int as the role string so Transform falls
                            // back to Default rendering.
                            diagnostics.Add(new DiagnosticInfo(
                                "HFC1024",
                                string.Format(
                                    "Unknown ProjectionRole value '{0}' on {1} - falling back to Default rendering.",
                                    enumValue,
                                    typeSymbol.Name),
                                "Warning",
                                filePath,
                                linePos.Line,
                                linePos.Character));

                            parsedRole = enumValue.ToString(System.Globalization.CultureInfo.InvariantCulture);
                        }
                    }
                }

                return parsedRole;
            }
        }

        return null;
    }

    /// <summary>
    /// Story 4-1 T1.4 / D3 / AC9 — validates the WhenState CSV against the projection's
    /// status-enum type (first enum property carrying <c>[ProjectionBadge]</c>, else the
    /// first enum-typed property in declaration order). Unknown members emit HFC1022
    /// warnings with a "Valid members:" list capped at the first 10 alphabetically (+
    /// "... and N more") per D17. Unknown members still flow through to the IR.
    /// </summary>
    private static void ValidateWhenStateAgainstStatusEnum(
        INamedTypeSymbol typeSymbol,
        string? whenState,
        EquatableArray<PropertyModel> properties,
        List<DiagnosticInfo> diagnostics,
        string filePath,
        Microsoft.CodeAnalysis.Text.LinePosition linePos) {
        if (string.IsNullOrWhiteSpace(whenState)) {
            return;
        }

        // Find the status-enum property using D10/D11 tiebreaker: prefer enum-typed property
        // whose enum type declares any [ProjectionBadge]-annotated member; else first enum
        // property in declaration order.
        PropertyModel? statusProperty = null;
        foreach (PropertyModel property in properties) {
            if (property.EnumFullyQualifiedName is null) {
                continue;
            }

            if (property.BadgeMappings.Count > 0) {
                statusProperty = property;
                break;
            }

            statusProperty ??= property;
        }

        if (statusProperty is null) {
            return;
        }

        List<string> validMembers = [.. statusProperty.EnumMemberNames];

        if (validMembers.Count == 0) {
            return;
        }

        HashSet<string> validMemberSet = new(validMembers, StringComparer.Ordinal);

        // Split CSV: trim each entry, drop empties; unknown members emit HFC1022 per member.
        string[] tokens = whenState!.Split(',');
        foreach (string raw in tokens) {
            string trimmed = raw.Trim();
            if (trimmed.Length == 0) {
                continue;
            }

            if (validMemberSet.Contains(trimmed)) {
                continue;
            }

            string previewList = FormatValidMemberPreview(validMembers);
            diagnostics.Add(new DiagnosticInfo(
                "HFC1022",
                string.Format(
                    "ProjectionRole.WhenState on {0} references unknown enum member '{1}' - member will be treated as always-no-match at runtime. Valid members: {2}.",
                    typeSymbol.Name,
                    trimmed,
                    previewList),
                "Warning",
                filePath,
                linePos.Line,
                linePos.Character));
        }
    }

    /// <summary>
    /// Returns the first 10 enum member names in alphabetical order, appending "... and N
    /// more" when the enum declares more than 10 members (War Room round 3 / D17 cap).
    /// </summary>
    private static string FormatValidMemberPreview(List<string> members) {
        string[] sorted = [.. members];
        Array.Sort(sorted, StringComparer.Ordinal);
        if (sorted.Length <= 10) {
            return string.Join(", ", sorted);
        }

        int overflow = sorted.Length - 10;
        string head = string.Join(", ", sorted, 0, 10);
        return string.Format("{0}, ... and {1} more", head, overflow);
    }

    /// <summary>
    /// Parses a single property symbol into a <see cref="PropertyModel"/>. Called by
    /// <see cref="CommandParser"/> as well so unsupported-type diagnostics stay consistent.
    /// </summary>
    internal static PropertyModel ParsePropertyForCommand(
        IPropertySymbol propertySymbol,
        INamedTypeSymbol commandType,
        string containingTypeName,
        List<DiagnosticInfo> diagnostics,
        (string FilePath, Microsoft.CodeAnalysis.Text.LinePosition Position) targetAnchor,
        Compilation compilation) => ParseProperty(
            propertySymbol,
            commandType,
            containingTypeName,
            diagnostics,
            targetAnchor,
            compilation,
            isCommandContext: true);

    private static PropertyModel ParseProperty(
        IPropertySymbol propertySymbol,
        INamedTypeSymbol contextType,
        string containingTypeName,
        List<DiagnosticInfo> diagnostics,
        (string FilePath, Microsoft.CodeAnalysis.Text.LinePosition Position) targetAnchor,
        Compilation compilation,
        bool isCommandContext = false) {
        string filePath = targetAnchor.FilePath;
        ITypeSymbol propertyType = propertySymbol.Type;
        bool isNullable = false;
        string fullyQualifiedTypeName;

        if (propertyType is INamedTypeSymbol namedType
            && namedType.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
            && namedType.TypeArguments.Length == 1) {
            isNullable = true;
            propertyType = namedType.TypeArguments[0];
        }

        // Handle reference type nullability via annotation
        if (!isNullable && propertySymbol.NullableAnnotation == NullableAnnotation.Annotated) {
            isNullable = true;
        }

        // Handle nullable context disabled: treat reference types as nullable by default
        if (!isNullable
            && propertySymbol.NullableAnnotation == NullableAnnotation.None
            && propertyType.IsReferenceType) {
            isNullable = true;
        }

        bool isEnumType = propertyType.TypeKind == TypeKind.Enum;
        bool isEnum = IsSupportedEnumType(propertyType);
        string sourceTypeName = SourceTypeNameFormatter.Format(
            propertyType,
            compilation,
            out EquatableArray<string> requiredExternAliases);
        bool supportsStaticAssignment = SupportsStaticAssignment(propertySymbol, propertyType, compilation);

        // Get fully qualified type name for mapping
        if (propertyType is INamedTypeSymbol namedPropertyType && namedPropertyType.IsGenericType) {
            // Build constructed name for display
            fullyQualifiedTypeName = namedPropertyType.OriginalDefinition.ContainingNamespace?.ToDisplayString() + "." + namedPropertyType.OriginalDefinition.Name;
        }
        else {
            fullyQualifiedTypeName = propertyType.ToDisplayString(
                new SymbolDisplayFormat(
                    typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces));
        }

        // Map the type
        string? irType = FieldTypeMapper.MapType(fullyQualifiedTypeName, isEnum);
        bool isUnsupported = irType is null;
        string? enumFqn = isEnum ? fullyQualifiedTypeName : null;
        string? unsupportedFqn = isUnsupported ? fullyQualifiedTypeName : null;

        // HFC1008 (command-only): [Flags] enum properties cannot be expressed by a single-select
        // FluentSelect. Route them through the unsupported path so FcFieldPlaceholder renders.
        // (See code-review 2026-04-15, Decision 3.)
        if (isCommandContext && isEnumType && HasFlagsAttribute(propertyType)) {
            Location flagsLocation = propertySymbol.Locations.FirstOrDefault() ?? Location.None;
            Microsoft.CodeAnalysis.Text.LinePosition flagsLinePos = flagsLocation.GetLineSpan().StartLinePosition;
            string flagsFilePath = flagsLocation.SourceTree?.FilePath ?? filePath;
            diagnostics.Add(new DiagnosticInfo(
                "HFC1008",
                string.Format(
                    "Property '{0}' on command '{1}' is a [Flags] enum, which cannot be expressed by a single-select control. The field will render as FcFieldPlaceholder; provide a custom multi-select renderer via the customization gradient.",
                    propertySymbol.Name,
                    containingTypeName),
                "Warning",
                flagsFilePath,
                flagsLinePos.Line,
                flagsLinePos.Character));
            isUnsupported = true;
            unsupportedFqn = fullyQualifiedTypeName;
            irType = propertyType.ToDisplayString();
            enumFqn = null;
        }

        if (isUnsupported) {
            Location location = propertySymbol.Locations.FirstOrDefault() ?? Location.None;
            Microsoft.CodeAnalysis.Text.LinePosition propLinePos = location.GetLineSpan().StartLinePosition;
            string propFilePath = location.SourceTree?.FilePath ?? filePath;
            string unsupportedType = DescribeUnsupportedType(propertyType, isEnumType);

            string newline = "\n";

            if (!HasSuppressMessage(
                propertySymbol,
                contextType,
                compilation,
                DiagnosticDescriptors.UnsupportedFieldType.Category,
                DiagnosticDescriptors.UnsupportedFieldType.Id)) {
                diagnostics.Add(new DiagnosticInfo(
                    "HFC1002",
                    string.Format(
                        "What: Property '{0}' on type '{1}' is not supported for auto-generation.{3}Expected: One of: string, int, long, decimal, double, float, bool, DateTime, DateTimeOffset, DateOnly, TimeOnly, enum (backed by int), Guid, or nullable/collection variants.{3}Got: {2}{3}Fix: Use a supported type, or provide a custom renderer through the projection slot or command customization path.{3}DocsLink: https://hexalith.github.io/FrontComposer/diagnostics/HFC1002",
                        propertySymbol.Name,
                        containingTypeName,
                        unsupportedType,
                        newline),
                    "Warning",
                    propFilePath,
                    propLinePos.Line,
                    propLinePos.Character));
            }

            irType = propertyType.ToDisplayString();
        }

        string resolvedTypeName = irType ?? propertyType.ToDisplayString();

        // Parse display metadata
        (string? displayName, string? displayDescription) = ParseDisplayAttribute(propertySymbol);
        string? description = ParseDescriptionAttribute(propertySymbol) ?? displayDescription;

        // Parse [ProjectionBadge] and static [Display(Name = ...)] from enum fields (if this property is an enum type)
        EquatableArray<BadgeMappingEntry> badgeMappings = ParseBadgeMappings(propertyType, isEnum, diagnostics, filePath);
        EquatableArray<string> enumMemberNames = GetEnumMemberNames(propertyType, isEnum);
        EquatableArray<EnumDisplayNameEntry> enumDisplayNames = ParseEnumDisplayNames(propertyType, isEnum && !isUnsupported);

        // Story 4-4 T6.1 / D14 — [ColumnPriority(N)] annotation; null when absent.
        int? columnPriority = ParseColumnPriority(propertySymbol);

        // Story 4-5 T6.4 / D9 — [ProjectionFieldGroup("Name")] annotation; null when absent.
        (string? fieldGroup, string? fieldGroupDescription) = ParseProjectionFieldGroup(propertySymbol);

        FieldDisplayFormat displayFormat = ParseDisplayFormat(
            propertySymbol,
            containingTypeName,
            resolvedTypeName,
            propertyType,
            isUnsupported,
            diagnostics,
            targetAnchor,
            out int? relativeTimeWindowDays);
        return new PropertyModel(
            propertySymbol.Name,
            resolvedTypeName,
            isNullable,
            isUnsupported,
            displayName,
            badgeMappings,
            enumFqn,
            unsupportedFqn,
            enumMemberNames,
            columnPriority,
            fieldGroup,
            description,
            displayFormat,
            relativeTimeWindowDays,
            propertySymbol.SetMethod is { DeclaredAccessibility: Accessibility.Public, IsInitOnly: false },
            sourceTypeName,
            requiredExternAliases,
            supportsStaticAssignment,
            fieldGroupDescription,
            enumDisplayNames);
    }

    private static bool SupportsStaticAssignment(
        IPropertySymbol propertySymbol,
        ITypeSymbol propertyType,
        Compilation compilation)
        => !propertyType.IsRefLikeType
            && !ContainsPointerSyntax(propertyType)
            && !ContainsNonSzArray(propertyType)
            && !HasErrorObsoleteAttribute(propertySymbol, compilation)
            && !HasErrorObsoleteAttribute(propertySymbol.SetMethod, compilation)
            && !HasExperimentalAttribute(propertySymbol, compilation)
            && !HasExperimentalAttribute(propertySymbol.SetMethod, compilation)
            && IsSourceNameableIdentifier(propertySymbol.Name)
            && IsSourceNameableForStaticAssignment(propertyType, compilation);

    private static bool ContainsPointerSyntax(ITypeSymbol typeSymbol)
        => typeSymbol switch {
            IPointerTypeSymbol => true,
            IFunctionPointerTypeSymbol => true,
            IArrayTypeSymbol arrayType => ContainsPointerSyntax(arrayType.ElementType),
            _ => false,
        };

    private static bool ContainsNonSzArray(ITypeSymbol typeSymbol)
        => typeSymbol is IArrayTypeSymbol arrayType
            && ((arrayType.Rank == 1 && !arrayType.IsSZArray) || ContainsNonSzArray(arrayType.ElementType));

    private static bool HasErrorObsoleteAttribute(ISymbol? symbol, Compilation compilation) {
        if (symbol is null) {
            return false;
        }

        INamedTypeSymbol? obsoleteAttribute = compilation.GetTypeByMetadataName("System.ObsoleteAttribute");
        if (obsoleteAttribute is null) {
            return false;
        }

        foreach (AttributeData attribute in symbol.GetAttributes()) {
            if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, obsoleteAttribute)
                && attribute.ConstructorArguments.Length > 1
                && attribute.ConstructorArguments[1].Value is true) {
                return true;
            }
        }

        return false;
    }

    private static bool HasExperimentalAttribute(ISymbol? symbol, Compilation compilation) {
        if (symbol is null) {
            return false;
        }

        INamedTypeSymbol? experimentalAttribute = compilation.GetTypeByMetadataName(
            "System.Diagnostics.CodeAnalysis.ExperimentalAttribute");
        return experimentalAttribute is not null
            && symbol.GetAttributes().Any(attribute =>
                SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, experimentalAttribute));
    }

    private static bool IsSourceNameableType(ITypeSymbol typeSymbol)
        => typeSymbol switch {
            IArrayTypeSymbol arrayType => IsSourceNameableType(arrayType.ElementType),
            IPointerTypeSymbol pointerType => IsSourceNameableType(pointerType.PointedAtType),
            IFunctionPointerTypeSymbol functionPointerType =>
                IsSourceNameableType(functionPointerType.Signature.ReturnType)
                && functionPointerType.Signature.Parameters.All(parameter => IsSourceNameableType(parameter.Type)),
            INamedTypeSymbol namedType => IsSourceNameableNamedType(namedType),
            ITypeParameterSymbol typeParameter => IsSourceNameableIdentifier(typeParameter.Name),
            _ => true,
        };

    private static bool IsSourceNameableNamedType(INamedTypeSymbol namedType) {
        if (!IsSourceNameableIdentifier(namedType.Name)
            || (namedType.ContainingType is not null && !IsSourceNameableNamedType(namedType.ContainingType))
            || !IsSourceNameableNamespace(namedType.ContainingNamespace)) {
            return false;
        }

        return namedType.TypeArguments.All(IsSourceNameableType);
    }

    private static bool IsSourceNameableNamespace(INamespaceSymbol? namespaceSymbol) {
        INamespaceSymbol? current = namespaceSymbol;
        while (current is not null && !current.IsGlobalNamespace) {
            if (!IsSourceNameableIdentifier(current.Name)) {
                return false;
            }

            current = current.ContainingNamespace;
        }

        return true;
    }

    private static bool IsSourceNameableIdentifier(string identifier)
        => SyntaxFacts.IsValidIdentifier(identifier)
            || SyntaxFacts.GetKeywordKind(identifier) != SyntaxKind.None
            || SyntaxFacts.GetContextualKeywordKind(identifier) != SyntaxKind.None;

    /// <summary>
    /// Story 6-1 D5/T2 — supported `[RelativeTime]` window range. Compile-time mirror of the
    /// runtime constructor guard on <see cref="Hexalith.FrontComposer.Contracts.Attributes.RelativeTimeAttribute"/>.
    /// </summary>
    private const int RelativeTimeWindowMinDays = 1;
    private const int RelativeTimeWindowMaxDays = 365;
    private const int RelativeTimeWindowDefaultDays = 7;

    private static FieldDisplayFormat ParseDisplayFormat(
        IPropertySymbol propertySymbol,
        string containingTypeName,
        string resolvedTypeName,
        ITypeSymbol propertyType,
        bool isUnsupported,
        List<DiagnosticInfo> diagnostics,
        (string FilePath, Microsoft.CodeAnalysis.Text.LinePosition Position) targetAnchor,
        out int? relativeTimeWindowDays) {
        relativeTimeWindowDays = null;
        int parsedRelativeTimeWindowDays = RelativeTimeWindowDefaultDays;
        bool relativeTimeWindowInvalid = false;
        string? invalidWindowDisplay = null;
        AttributeData? relativeTime = null;
        AttributeData? currency = null;

        foreach (AttributeData attr in propertySymbol.GetAttributes()) {
            string? attributeName = attr.AttributeClass?.ToDisplayString();
            if (attributeName == RelativeTimeAttributeName) {
                relativeTime = attr;
                // Story 6-1 review F1 — source generators read AttributeData without invoking
                // the runtime constructor. Mirror its 1..365 bound here and report HFC1032
                // for non-int or out-of-range window arguments.
                if (attr.ConstructorArguments.Length > 0) {
                    TypedConstant ctorArg = attr.ConstructorArguments[0];
                    if (ctorArg.Value is int days
                        && days >= RelativeTimeWindowMinDays
                        && days <= RelativeTimeWindowMaxDays) {
                        parsedRelativeTimeWindowDays = days;
                    }
                    else {
                        relativeTimeWindowInvalid = true;
                        invalidWindowDisplay = ctorArg.Value is null
                            ? "null"
                            : ctorArg.Value.ToString() ?? ctorArg.Value.GetType().Name;
                    }
                }
            }
            else if (attributeName == CurrencyAttributeName) {
                currency = attr;
            }
        }

        if (relativeTime is null && currency is null) {
            return FieldDisplayFormat.Default;
        }
        bool hasConflict = relativeTime is not null && currency is not null;
        if (hasConflict) {
            EmitLevel1FormatDiagnostic(
                propertySymbol,
                containingTypeName,
                "[RelativeTime] + [Currency]",
                "at most one Level 1 format annotation",
                resolvedTypeName,
                "Remove one annotation so the field has a single format hint.",
                diagnostics,
                targetAnchor);
        }

        bool unsupportedConflictType = hasConflict && isUnsupported;
        if (relativeTime is not null) {
            if (unsupportedConflictType || !IsRelativeTimeCompatible(resolvedTypeName)) {
                EmitLevel1FormatDiagnostic(
                    propertySymbol,
                    containingTypeName,
                    "[RelativeTime]",
                    "DateTime or DateTimeOffset",
                    DescribeUnsupportedType(propertyType, propertyType.TypeKind == TypeKind.Enum),
                    "Apply [RelativeTime] only to DateTime/DateTimeOffset fields or remove the annotation.",
                    diagnostics,
                    targetAnchor);
            }
            // Window validation applies when [RelativeTime] is the only format hint
            // and the property type supports it.
            else if (!hasConflict && relativeTimeWindowInvalid) {
                EmitLevel1FormatDiagnostic(
                    propertySymbol,
                    containingTypeName,
                    "[RelativeTime(N)]",
                    "an int between " + RelativeTimeWindowMinDays + " and " + RelativeTimeWindowMaxDays,
                    invalidWindowDisplay ?? "non-int",
                    "Use [RelativeTime] (default 7) or pass an int between 1 and 365.",
                    diagnostics,
                    targetAnchor);
                return FieldDisplayFormat.Default;
            }
            else if (!hasConflict) {
                relativeTimeWindowDays = parsedRelativeTimeWindowDays;
                return FieldDisplayFormat.RelativeTime;
            }
        }
        if (currency is null || (!unsupportedConflictType && IsCurrencyCompatible(resolvedTypeName))) {
            return currency is not null && !hasConflict ? FieldDisplayFormat.Currency : FieldDisplayFormat.Default;
        }

        EmitLevel1FormatDiagnostic(
            propertySymbol,
            containingTypeName,
            "[Currency]",
            "decimal, double, or float",
            DescribeUnsupportedType(propertyType, propertyType.TypeKind == TypeKind.Enum),
            "Apply [Currency] only to decimal/double/float fields or remove the annotation.",
            diagnostics,
            targetAnchor);
        return FieldDisplayFormat.Default;
    }

    private static bool IsRelativeTimeCompatible(string resolvedTypeName)
        => resolvedTypeName is "DateTime" or "DateTimeOffset";

    private static bool IsCurrencyCompatible(string resolvedTypeName)
        => resolvedTypeName is "Decimal" or "Double" or "Single";

    private static void EmitLevel1FormatDiagnostic(
        IPropertySymbol propertySymbol,
        string containingTypeName,
        string attribute,
        string expected,
        string got,
        string fix,
        List<DiagnosticInfo> diagnostics,
        (string FilePath, Microsoft.CodeAnalysis.Text.LinePosition Position) targetAnchor) {
        Location location = propertySymbol.Locations.FirstOrDefault(static location => location.IsInSource) ?? Location.None;
        string fallbackFilePath = targetAnchor.FilePath;
        string propFilePath = location.SourceTree?.FilePath ?? fallbackFilePath;
        string newline = "\n";
        Microsoft.CodeAnalysis.Text.LinePosition linePos = location.IsInSource ? location.GetLineSpan().StartLinePosition : targetAnchor.Position;
        diagnostics.Add(new DiagnosticInfo(
            "HFC1032",
            string.Format(
                "What: Property '{0}' on type '{1}' uses invalid Level 1 format annotation metadata ({2}).{6}Expected: {3}.{6}Got: {4}.{6}Fix: {5}{6}Fallback: Generated code keeps the column emitted and uses the existing default formatter.{6}DocsLink: https://hexalith.github.io/FrontComposer/diagnostics/HFC1032",
                propertySymbol.Name,
                containingTypeName,
                attribute,
                expected,
                got,
                fix,
                newline),
            "Warning",
            propFilePath,
            linePos.Line,
            linePos.Character));
    }

    /// <summary>
    /// Story 4-5 T6.4 / D9 — reads <c>[ProjectionFieldGroup(string)]</c> and returns the
    /// trimmed group name and optional description, or null values when the attribute is absent. Empty /
    /// whitespace values are filtered to <see langword="null"/> to mirror the runtime guard
    /// on <c>ProjectionFieldGroupAttribute</c>'s constructor (defence-in-depth).
    /// </summary>
    private static (string? GroupName, string? Description) ParseProjectionFieldGroup(IPropertySymbol propertySymbol) {
        foreach (AttributeData attr in propertySymbol.GetAttributes()) {
            if (attr.AttributeClass?.ToDisplayString() == ProjectionFieldGroupAttributeName
                && attr.ConstructorArguments.Length > 0
                && attr.ConstructorArguments[0].Value is string groupName
                && !string.IsNullOrWhiteSpace(groupName)) {
                string? description = attr.NamedArguments
                    .Where(argument => argument.Key == "Description")
                    .Select(argument => argument.Value.Value as string)
                    .FirstOrDefault();
                return (groupName.Trim(), string.IsNullOrWhiteSpace(description) ? null : description!.Trim());
            }
        }

        return (null, null);
    }

    /// <summary>
    /// Story 4-6 T2.2 — reads the projection-level empty-state CTA command type name.
    /// </summary>
    private static string? ParseProjectionEmptyStateCta(INamedTypeSymbol typeSymbol) {
        foreach (AttributeData attr in typeSymbol.GetAttributes()) {
            if (attr.AttributeClass?.ToDisplayString() == ProjectionEmptyStateCtaAttributeName
                && attr.ConstructorArguments.Length > 0
                && attr.ConstructorArguments[0].Value is string commandTypeName
                && !string.IsNullOrWhiteSpace(commandTypeName)) {
                return commandTypeName.Trim();
            }
        }

        return null;
    }

    /// <summary>
    /// Story 4-5 T6.4 / D9 / D16 — fires HFC1030 Information once per projection that declares
    /// any <c>[ProjectionFieldGroup]</c> whose name case-insensitively matches the reserved
    /// catch-all label "Additional details". Per-projection dedupe — multiple colliding
    /// properties produce ONE diagnostic carrying all colliding group names. Fail-soft:
    /// the group name is preserved on the IR so emit still renders the (visually unusual)
    /// double-accordion.
    /// </summary>
    private static void EmitFieldGroupCatchAllCollisionDiagnostic(
        INamedTypeSymbol typeSymbol,
        EquatableArray<PropertyModel> properties,
        List<DiagnosticInfo> diagnostics,
        string filePath,
        Microsoft.CodeAnalysis.Text.LinePosition linePos) {
        SortedSet<string>? colliding = null;
        foreach (PropertyModel property in properties) {
            if (property.FieldGroup is not string group) {
                continue;
            }

            if (!string.Equals(group, FieldGroupCatchAllLabel, StringComparison.OrdinalIgnoreCase)) {
                continue;
            }

            colliding ??= new SortedSet<string>(StringComparer.Ordinal);
            _ = colliding.Add(group);
        }

        if (colliding is null) {
            return;
        }

        string payload = string.Join(", ", colliding);
        diagnostics.Add(new DiagnosticInfo(
            "HFC1030",
            string.Format(
                "ProjectionFieldGroup name '{0}' on {1} collides with the reserved catch-all group label \"{2}\" — rename the group to prevent visual confusion.",
                payload,
                typeSymbol.Name,
                FieldGroupCatchAllLabel),
            "Info",
            filePath,
            linePos.Line,
            linePos.Character));
    }

    /// <summary>
    /// Story 4-4 T6.1 / D14 — reads <c>[ColumnPriority(N)]</c> and returns the priority value,
    /// or <see langword="null"/> when the attribute is absent. Any 32-bit int is accepted;
    /// duplicates across the same projection surface via HFC1028 at
    /// <see cref="EmitColumnPriorityCollisionDiagnostic"/>.
    /// </summary>
    private static int? ParseColumnPriority(IPropertySymbol propertySymbol) {
        foreach (AttributeData attr in propertySymbol.GetAttributes()) {
            if (attr.AttributeClass?.ToDisplayString() == ColumnPriorityAttributeName
                && attr.ConstructorArguments.Length > 0
                && attr.ConstructorArguments[0].Value is int priority) {
                return priority;
            }
        }

        return null;
    }

    /// <summary>
    /// Story 4-4 T6.5 / D15 — fires HFC1028 Information once per projection that has two or more
    /// properties declaring the SAME explicit non-null <c>[ColumnPriority]</c> value. Dedupe is
    /// "per projection type" (not per colliding pair) per D22 / cheat-sheet.
    /// </summary>
    private static void EmitColumnPriorityCollisionDiagnostic(
        INamedTypeSymbol typeSymbol,
        EquatableArray<PropertyModel> properties,
        List<DiagnosticInfo> diagnostics,
        string filePath,
        Microsoft.CodeAnalysis.Text.LinePosition linePos) {
        Dictionary<int, List<string>>? groups = null;
        foreach (PropertyModel property in properties) {
            if (property.ColumnPriority is not int priority) {
                continue;
            }

            groups ??= [];

            if (!groups.TryGetValue(priority, out List<string>? names)) {
                names = [];
                groups[priority] = names;
            }

            names.Add(property.Name);
        }

        if (groups is null) {
            return;
        }

        // Fire once per colliding priority value (per-projection dedupe on the HFC1028 code
        // itself — multiple distinct priorities colliding on the same projection surface as
        // multiple Information diagnostics carrying disjoint payload sets).
        foreach (KeyValuePair<int, List<string>> kvp in groups) {
            if (kvp.Value.Count < 2) {
                continue;
            }

            string[] sorted = [.. kvp.Value];
            Array.Sort(sorted, StringComparer.Ordinal);
            string payloadNames = string.Join(", ", sorted);
            diagnostics.Add(new DiagnosticInfo(
                "HFC1028",
                string.Format(
                    "[ColumnPriority] collision on {0} — properties [{1}] share priority {2}. Deterministic tiebreaker is declaration order.",
                    typeSymbol.Name,
                    payloadNames,
                    kvp.Key),
                "Info",
                filePath,
                linePos.Line,
                linePos.Character));
        }
    }

    private static bool HasFlagsAttribute(ITypeSymbol typeSymbol) {
        foreach (AttributeData attr in typeSymbol.GetAttributes()) {
            if (attr.AttributeClass?.ToDisplayString() == "System.FlagsAttribute") {
                return true;
            }
        }

        return false;
    }

    private static string? ParseDescriptionAttribute(IPropertySymbol propertySymbol) {
        foreach (AttributeData attr in propertySymbol.GetAttributes()) {
            if (attr.AttributeClass?.ToDisplayString() == DescriptionAttributeName
                && attr.ConstructorArguments.Length > 0
                && attr.ConstructorArguments[0].Value is string description) {
                return NormalizeOptionalString(description);
            }
        }

        return null;
    }

    private static (string? DisplayName, string? Description) ParseDisplayAttribute(IPropertySymbol propertySymbol) {
        foreach (AttributeData attr in propertySymbol.GetAttributes()) {
            if (attr.AttributeClass?.ToDisplayString() == DisplayAttributeName) {
                // DisplayAttribute uses named arguments: Name="...", Description="..."
                string? displayName = null;
                string? description = null;
                foreach (KeyValuePair<string, TypedConstant> namedArg in attr.NamedArguments) {
                    if (namedArg.Key == "Name" && namedArg.Value.Value is string name) {
                        displayName = name;
                    }
                    else if (namedArg.Key == "Description" && namedArg.Value.Value is string rawDescription) {
                        description = NormalizeOptionalString(rawDescription);
                    }
                }

                return (displayName, description);
            }
        }

        return (null, null);
    }

    private static string? ParseDisplayAttribute(INamedTypeSymbol typeSymbol, out string? groupName) {
        groupName = null;

        foreach (AttributeData attr in typeSymbol.GetAttributes()) {
            if (attr.AttributeClass?.ToDisplayString() != DisplayAttributeName) {
                continue;
            }

            string? displayName = null;
            foreach (KeyValuePair<string, TypedConstant> namedArg in attr.NamedArguments) {
                if (namedArg.Key == "GroupName"
                    && namedArg.Value.Value is string rawGroupName
                    && !string.IsNullOrWhiteSpace(rawGroupName)) {
                    groupName = rawGroupName.Trim();
                }
                else if (namedArg.Key == "Name"
                    && namedArg.Value.Value is string rawDisplayName
                    && !string.IsNullOrWhiteSpace(rawDisplayName)) {
                    displayName = rawDisplayName.Trim();
                }
            }

            return displayName;
        }

        return null;
    }

    private static string? NormalizeOptionalString(string value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static EquatableArray<BadgeMappingEntry> ParseBadgeMappings(
        ITypeSymbol propertyType,
        bool isEnum,
        List<DiagnosticInfo> diagnostics,
        string filePath) {
        if (!isEnum) {
            return EmptyBadgeMappings;
        }

        if (propertyType is not INamedTypeSymbol enumType) {
            return EmptyBadgeMappings;
        }

        // Story 4-2 D10 / RF5 — [Flags] enums cannot be expressed as a single-value badge (a
        // bitmask may set multiple members simultaneously). Falling back to empty mappings
        // routes the column through the Story 1-5 plain-text path; adopters needing
        // compound rendering take the Epic 6 customization gradient. When the enum was
        // deliberately annotated with [ProjectionBadge] on at least one member we emit
        // HFC1008 so the ignored annotations surface in the Error List rather than being
        // silently dropped (RF5 review finding).
        if (HasFlagsAttribute(propertyType)) {
            EmitFlagsEnumBadgeDiagnosticIfAnnotated(enumType, diagnostics, filePath);
            return EmptyBadgeMappings;
        }

        ImmutableArray<BadgeMappingEntry>.Builder builder = ImmutableArray.CreateBuilder<BadgeMappingEntry>();

        foreach (ISymbol member in enumType.GetMembers()) {
            if (member is IFieldSymbol field && field.HasConstantValue) {
                foreach (AttributeData attr in field.GetAttributes()) {
                    if (attr.AttributeClass?.ToDisplayString() == ProjectionBadgeAttributeName
                        && attr.ConstructorArguments.Length > 0
                        && attr.ConstructorArguments[0].Value is int slotValue) {
                        if (TryResolveEnumMemberName(attr.AttributeClass!.ContainingAssembly, BadgeSlotEnumName, slotValue, out string slotName)) {
                            builder.Add(new BadgeMappingEntry(field.Name, slotName));
                        }
                        else {
                            Location location = field.Locations.FirstOrDefault() ?? Location.None;
                            Microsoft.CodeAnalysis.Text.LinePosition linePos = location.GetLineSpan().StartLinePosition;
                            string fieldFilePath = location.SourceTree?.FilePath ?? filePath;

                            diagnostics.Add(new DiagnosticInfo(
                                "HFC1005",
                                string.Format("Invalid argument for attribute 'ProjectionBadge' on enum member '{0}': slot must be a defined BadgeSlot value", field.Name),
                                "Warning",
                                fieldFilePath,
                                linePos.Line,
                                linePos.Character));
                        }
                    }
                }
            }
        }

        return new EquatableArray<BadgeMappingEntry>(builder.ToImmutable());
    }

    /// <summary>
    /// Story 4-2 RF5 — emits HFC1008 when a <c>[Flags]</c> enum carries at least one
    /// <c>[ProjectionBadge]</c> annotation. The annotation is silently ignored by the badge
    /// emitter (single-value slot cannot render a bitmask), so surfacing the drop as a build
    /// Warning prevents adopters from believing their annotation took effect. Enum members
    /// without <c>[ProjectionBadge]</c> do not trigger the diagnostic — plain Flags enums in
    /// projections remain valid and silent.
    /// </summary>
    private static void EmitFlagsEnumBadgeDiagnosticIfAnnotated(
        INamedTypeSymbol enumType,
        List<DiagnosticInfo> diagnostics,
        string filePath) {
        IFieldSymbol? annotatedMember = null;
        foreach (ISymbol member in enumType.GetMembers()) {
            if (member is not IFieldSymbol field || !field.HasConstantValue) {
                continue;
            }

            foreach (AttributeData attr in field.GetAttributes()) {
                if (attr.AttributeClass?.ToDisplayString() == ProjectionBadgeAttributeName) {
                    annotatedMember = field;
                    break;
                }
            }

            if (annotatedMember is not null) {
                break;
            }
        }

        if (annotatedMember is null) {
            return;
        }

        Location location = annotatedMember.Locations.FirstOrDefault() ?? Location.None;
        Microsoft.CodeAnalysis.Text.LinePosition linePos = location.GetLineSpan().StartLinePosition;
        string memberFilePath = location.SourceTree?.FilePath ?? filePath;

        diagnostics.Add(new DiagnosticInfo(
            "HFC1008",
            string.Format(
                "[Flags] enum '{0}' carries [ProjectionBadge] annotations that are ignored because a bitmask value can set multiple members simultaneously and the 6-slot palette cannot render compound state. Remove the annotations or supply a custom multi-badge renderer via the Epic 6 Slot-level customization gradient.",
                enumType.ToDisplayString()),
            "Warning",
            memberFilePath,
            linePos.Line,
            linePos.Character));
    }

    private static EquatableArray<string> GetEnumMemberNames(ITypeSymbol propertyType, bool isEnum) {
        if (!isEnum || propertyType is not INamedTypeSymbol enumType) {
            return new EquatableArray<string>(ImmutableArray<string>.Empty);
        }

        ImmutableArray<string>.Builder builder = ImmutableArray.CreateBuilder<string>();
        foreach (ISymbol member in enumType.GetMembers()) {
            if (member is IFieldSymbol field && field.HasConstantValue) {
                builder.Add(field.Name);
            }
        }

        return new EquatableArray<string>(builder.ToImmutable());
    }

    private static EquatableArray<EnumDisplayNameEntry> ParseEnumDisplayNames(ITypeSymbol propertyType, bool isEnum) {
        if (!isEnum || propertyType is not INamedTypeSymbol enumType) {
            return EmptyEnumDisplayNames;
        }

        ImmutableArray<EnumDisplayNameEntry>.Builder builder = ImmutableArray.CreateBuilder<EnumDisplayNameEntry>();
        foreach (ISymbol member in enumType.GetMembers()) {
            if (member is not IFieldSymbol field || !field.HasConstantValue) {
                continue;
            }

            foreach (AttributeData attr in field.GetAttributes()) {
                if (attr.AttributeClass?.ToDisplayString() != DisplayAttributeName) {
                    continue;
                }

                string? displayName = null;
                bool hasResourceType = false;
                foreach (KeyValuePair<string, TypedConstant> namedArg in attr.NamedArguments) {
                    if (namedArg.Key == "ResourceType" && !namedArg.Value.IsNull) {
                        hasResourceType = true;
                    }
                    else if (namedArg.Key == "Name"
                        && namedArg.Value.Value is string rawName
                        && !string.IsNullOrWhiteSpace(rawName)) {
                        displayName = rawName.Trim();
                    }
                }

                // Only emit compile-time static [Display(Name = "...")] labels; localized
                // [Display(Name = "...", ResourceType = typeof(...))] entries are resolved at
                // runtime so culture-sensitive lookups stay dynamic.
                if (!hasResourceType && displayName is not null) {
                    builder.Add(new EnumDisplayNameEntry(field.Name, displayName));
                }

                break;
            }
        }

        return builder.Count == 0
            ? EmptyEnumDisplayNames
            : new EquatableArray<EnumDisplayNameEntry>(builder.ToImmutable());
    }

    private static bool IsSupportedEnumType(ITypeSymbol propertyType) => propertyType is INamedTypeSymbol enumType
            && enumType.TypeKind == TypeKind.Enum
            && enumType.EnumUnderlyingType?.SpecialType == SpecialType.System_Int32;

    private static bool HasSuppressMessage(
        IPropertySymbol propertySymbol,
        INamedTypeSymbol? contextType,
        Compilation compilation,
        string expectedCategory,
        string diagnosticId)
    {
        if (HasMatchingSuppressMessage(
            propertySymbol.GetAttributes(),
            propertySymbol,
            contextType,
            expectedCategory,
            diagnosticId,
            allowModuleScope: false,
            moduleSymbol: null,
            assemblySymbol: null))
        {
            return true;
        }

        if (HasTypeLevelSuppressMessage(
            propertySymbol.ContainingType,
            propertySymbol,
            contextType,
            expectedCategory,
            diagnosticId))
        {
            return true;
        }

        if (contextType is not null
            && !SymbolEqualityComparer.Default.Equals(contextType, propertySymbol.ContainingType)
            && HasTypeLevelSuppressMessage(
                contextType,
                propertySymbol,
                contextType,
                expectedCategory,
                diagnosticId))
        {
            return true;
        }

        IModuleSymbol? propertyModule = propertySymbol.ContainingModule;
        IAssemblySymbol? propertyAssembly = propertySymbol.ContainingAssembly;
        if (HasContainerSuppressMessage(
            propertyModule,
            propertyAssembly,
            propertySymbol,
            contextType,
            expectedCategory,
            diagnosticId))
        {
            return true;
        }

        IModuleSymbol sourceModule = compilation.SourceModule;
        IAssemblySymbol compilationAssembly = compilation.Assembly;
        bool checkSourceModule = !SymbolEqualityComparer.Default.Equals(sourceModule, propertyModule);
        bool checkCompilationAssembly = !SymbolEqualityComparer.Default.Equals(compilationAssembly, propertyAssembly);
        if ((checkSourceModule || checkCompilationAssembly)
            && HasContainerSuppressMessage(
                checkSourceModule ? sourceModule : null,
                checkCompilationAssembly ? compilationAssembly : null,
                propertySymbol,
                contextType,
                expectedCategory,
                diagnosticId))
        {
            return true;
        }

        return false;
    }

    private static bool HasTypeLevelSuppressMessage(
        INamedTypeSymbol? startingType,
        IPropertySymbol propertySymbol,
        INamedTypeSymbol? contextType,
        string expectedCategory,
        string diagnosticId)
    {
        for (INamedTypeSymbol? currentType = startingType; currentType is not null; currentType = currentType.ContainingType)
        {
            if (HasMatchingSuppressMessage(
                currentType.GetAttributes(),
                propertySymbol,
                contextType,
                expectedCategory,
                diagnosticId,
                allowModuleScope: false,
                moduleSymbol: null,
                assemblySymbol: null))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasContainerSuppressMessage(
        IModuleSymbol? moduleSymbol,
        IAssemblySymbol? assemblySymbol,
        IPropertySymbol propertySymbol,
        INamedTypeSymbol? contextType,
        string expectedCategory,
        string diagnosticId)
    {
        if (moduleSymbol is not null
            && HasMatchingSuppressMessage(
                moduleSymbol.GetAttributes(),
                propertySymbol,
                contextType,
                expectedCategory,
                diagnosticId,
                allowModuleScope: true,
                moduleSymbol: moduleSymbol,
                assemblySymbol: assemblySymbol))
        {
            return true;
        }

        if (assemblySymbol is not null
            && HasMatchingSuppressMessage(
                assemblySymbol.GetAttributes(),
                propertySymbol,
                contextType,
                expectedCategory,
                diagnosticId,
                allowModuleScope: true,
                moduleSymbol: moduleSymbol,
                assemblySymbol: assemblySymbol))
        {
            return true;
        }

        return false;
    }

    private static bool HasMatchingSuppressMessage(
        ImmutableArray<AttributeData> attributes,
        IPropertySymbol propertySymbol,
        INamedTypeSymbol? contextType,
        string expectedCategory,
        string diagnosticId,
        bool allowModuleScope,
        IModuleSymbol? moduleSymbol,
        IAssemblySymbol? assemblySymbol)
    {
        foreach (AttributeData attribute in attributes)
        {
            if (!TryGetSuppressMessageArguments(
                attribute,
                expectedCategory,
                diagnosticId,
                out string? scope,
                out string? target))
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(scope) && string.IsNullOrWhiteSpace(target))
            {
                return true;
            }

            if (MatchesScopedTarget(
                propertySymbol,
                contextType,
                scope,
                target,
                allowModuleScope,
                moduleSymbol,
                assemblySymbol))
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryGetSuppressMessageArguments(
        AttributeData attribute,
        string expectedCategory,
        string diagnosticId,
        out string? scope,
        out string? target)
    {
        scope = null;
        target = null;

        string? attributeName = attribute.AttributeClass?.ToDisplayString();
        if (attributeName is not (SuppressMessageAttributeName or UnconditionalSuppressMessageAttributeName)
            || attribute.ConstructorArguments.Length < 2
            || attribute.ConstructorArguments[0].Value is not string category
            || attribute.ConstructorArguments[1].Value is not string checkId)
        {
            return false;
        }

        if (!string.Equals(category, expectedCategory, StringComparison.Ordinal))
        {
            return false;
        }

        if (!MatchesSuppressMessageCheckId(checkId, diagnosticId))
        {
            return false;
        }

        bool hasJustification = false;
        foreach (KeyValuePair<string, TypedConstant> namedArgument in attribute.NamedArguments)
        {
            switch (namedArgument.Key)
            {
                case "Justification":
                    hasJustification = namedArgument.Value.Value is string justification
                        && !string.IsNullOrWhiteSpace(justification);
                    break;
                case "Scope":
                    scope = namedArgument.Value.Value as string;
                    break;
                case "Target":
                    target = namedArgument.Value.Value as string;
                    break;
            }
        }

        return hasJustification;
    }

    private static bool MatchesSuppressMessageCheckId(string checkId, string diagnosticId)
    {
        if (string.IsNullOrEmpty(diagnosticId))
        {
            return false;
        }

        string trimmedCheckId = checkId.Trim();
        if (!trimmedCheckId.StartsWith(diagnosticId, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (trimmedCheckId.Length == diagnosticId.Length)
        {
            return true;
        }

        char separator = trimmedCheckId[diagnosticId.Length];
        return separator is ':' or '-' || char.IsWhiteSpace(separator);
    }

    private static bool MatchesScopedTarget(
        IPropertySymbol propertySymbol,
        INamedTypeSymbol? contextType,
        string? scope,
        string? target,
        bool allowModuleScope,
        IModuleSymbol? moduleSymbol,
        IAssemblySymbol? assemblySymbol)
    {
        if (string.IsNullOrWhiteSpace(scope))
        {
            return false;
        }

        string normalizedScope = scope!.Trim();
        if (normalizedScope.Equals("module", StringComparison.OrdinalIgnoreCase))
        {
            if (!allowModuleScope)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(target))
            {
                return true;
            }

            string moduleTarget = target!.Trim();
            return (moduleSymbol is not null && string.Equals(moduleTarget, moduleSymbol.Name, StringComparison.OrdinalIgnoreCase))
                || (assemblySymbol is not null && string.Equals(moduleTarget, assemblySymbol.Name, StringComparison.OrdinalIgnoreCase));
        }

        if (string.IsNullOrWhiteSpace(target))
        {
            return false;
        }

        string normalizedTarget = target!.Trim();
        string targetWithoutTilde = normalizedTarget[0] == '~'
            ? normalizedTarget.Substring(1)
            : normalizedTarget;

        if (normalizedScope.Equals("member", StringComparison.OrdinalIgnoreCase))
        {
            return MatchesMemberTarget(propertySymbol, normalizedTarget, targetWithoutTilde);
        }

        if (normalizedScope.Equals("type", StringComparison.OrdinalIgnoreCase))
        {
            return MatchesTypeChainTarget(propertySymbol.ContainingType, normalizedTarget, targetWithoutTilde)
                || (contextType is not null
                    && !SymbolEqualityComparer.Default.Equals(contextType, propertySymbol.ContainingType)
                    && MatchesTypeChainTarget(contextType, normalizedTarget, targetWithoutTilde));
        }

        if (normalizedScope.Equals("namespace", StringComparison.OrdinalIgnoreCase))
        {
            return MatchesNamespaceTarget(propertySymbol.ContainingNamespace, normalizedTarget, targetWithoutTilde)
                || (contextType is not null
                    && !SymbolEqualityComparer.Default.Equals(contextType.ContainingNamespace, propertySymbol.ContainingNamespace)
                    && MatchesNamespaceTarget(contextType.ContainingNamespace, normalizedTarget, targetWithoutTilde));
        }

        if (normalizedScope.Equals("namespaceanddescendants", StringComparison.OrdinalIgnoreCase))
        {
            return MatchesNamespaceOrAncestorTarget(propertySymbol.ContainingNamespace, normalizedTarget, targetWithoutTilde)
                || (contextType is not null
                    && !SymbolEqualityComparer.Default.Equals(contextType.ContainingNamespace, propertySymbol.ContainingNamespace)
                    && MatchesNamespaceOrAncestorTarget(contextType.ContainingNamespace, normalizedTarget, targetWithoutTilde));
        }

        return false;
    }

    private static bool MatchesMemberTarget(
        IPropertySymbol propertySymbol,
        string normalizedTarget,
        string targetWithoutTilde)
    {
        string? docId = propertySymbol.GetDocumentationCommentId();
        if (!string.IsNullOrEmpty(docId)
            && string.Equals(targetWithoutTilde, docId, StringComparison.Ordinal))
        {
            return true;
        }

        if (propertySymbol.ContainingType is INamedTypeSymbol containingType)
        {
            string qualifiedMemberName =
                containingType.ToDisplayString(FullyQualifiedTypeNameFormat) + "." + propertySymbol.Name;
            if (string.Equals(normalizedTarget, qualifiedMemberName, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool MatchesTypeChainTarget(
        INamedTypeSymbol? startingType,
        string normalizedTarget,
        string targetWithoutTilde)
    {
        for (INamedTypeSymbol? currentType = startingType; currentType is not null; currentType = currentType.ContainingType)
        {
            string? docId = currentType.GetDocumentationCommentId();
            if (!string.IsNullOrEmpty(docId)
                && string.Equals(targetWithoutTilde, docId, StringComparison.Ordinal))
            {
                return true;
            }

            string qualifiedTypeName = currentType.ToDisplayString(FullyQualifiedTypeNameFormat);
            if (string.Equals(normalizedTarget, qualifiedTypeName, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool MatchesNamespaceTarget(
        INamespaceSymbol? namespaceSymbol,
        string normalizedTarget,
        string targetWithoutTilde)
    {
        if (namespaceSymbol is null || namespaceSymbol.IsGlobalNamespace)
        {
            return false;
        }

        string? docId = namespaceSymbol.GetDocumentationCommentId();
        if (!string.IsNullOrEmpty(docId)
            && string.Equals(targetWithoutTilde, docId, StringComparison.Ordinal))
        {
            return true;
        }

        string displayName = namespaceSymbol.ToDisplayString();
        return string.Equals(normalizedTarget, displayName, StringComparison.Ordinal);
    }

    private static bool MatchesNamespaceOrAncestorTarget(
        INamespaceSymbol? namespaceSymbol,
        string normalizedTarget,
        string targetWithoutTilde)
    {
        for (INamespaceSymbol? current = namespaceSymbol;
            current is not null && !current.IsGlobalNamespace;
            current = current.ContainingNamespace)
        {
            if (MatchesNamespaceTarget(current, normalizedTarget, targetWithoutTilde))
            {
                return true;
            }
        }

        return false;
    }

    private static string DescribeUnsupportedType(ITypeSymbol propertyType, bool isEnumType) {
        if (isEnumType
            && propertyType is INamedTypeSymbol enumType
            && enumType.EnumUnderlyingType is ITypeSymbol underlyingType) {
            return string.Format("{0} (enum underlying type {1})", propertyType.ToDisplayString(), underlyingType.ToDisplayString());
        }

        return propertyType.ToDisplayString();
    }

    private static bool TryResolveEnumMemberName(IAssemblySymbol assembly, string metadataName, int value, out string memberName) {
        INamedTypeSymbol? enumType = assembly.GetTypeByMetadataName(metadataName);
        if (enumType is not null) {
            foreach (ISymbol member in enumType.GetMembers()) {
                if (member is IFieldSymbol field
                    && field.HasConstantValue
                    && field.ConstantValue is int fieldValue
                    && fieldValue == value) {
                    memberName = field.Name;
                    return true;
                }
            }
        }

        memberName = string.Empty;
        return false;
    }

    private static string GetFilePath(SyntaxNode node)
        => node.SyntaxTree.FilePath ?? string.Empty;

    private static Microsoft.CodeAnalysis.Text.LinePosition GetLinePosition(SyntaxNode node)
        => node.GetLocation().GetLineSpan().StartLinePosition;

    private static bool IsSourceNameableForStaticAssignment(ITypeSymbol typeSymbol, Compilation compilation)
        => IsSourceNameableType(typeSymbol) && CanReferenceTypeFromRenderer(typeSymbol, compilation);

    private static bool CanReferenceTypeFromRenderer(ITypeSymbol typeSymbol, Compilation compilation)
        => typeSymbol switch {
            IErrorTypeSymbol => false,
            IArrayTypeSymbol arrayType => !ContainsNonSzArray(arrayType)
                && CanReferenceTypeFromRenderer(arrayType.ElementType, compilation),
            INamedTypeSymbol namedType => compilation.IsSymbolAccessibleWithin(namedType, compilation.Assembly)
                && !HasErrorObsoleteAttribute(namedType, compilation)
                && !HasExperimentalAttribute(namedType, compilation)
                && (namedType.ContainingType is null || CanReferenceTypeFromRenderer(namedType.ContainingType, compilation))
                && namedType.TypeArguments.All(argument => CanReferenceTypeFromRenderer(argument, compilation)),
            _ => true,
        };
}
