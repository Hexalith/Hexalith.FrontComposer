using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.Attributes;
using Hexalith.FrontComposer.Contracts.DevMode;
using Hexalith.FrontComposer.Shell.Infrastructure.Telemetry;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hexalith.FrontComposer.Shell.Services.DevMode;

/// <summary>
/// Emits deterministic starter Razor source from dev-mode component-tree metadata.
/// </summary>
public sealed partial class RazorEmitter : IRazorEmitter {
    private readonly FcShellOptions _options;
    private readonly ILogger<RazorEmitter>? _logger;

    /// <summary>Initializes a new instance of the <see cref="RazorEmitter"/> class.</summary>
    public RazorEmitter(IOptions<FcShellOptions>? options = null, ILogger<RazorEmitter>? logger = null) {
        _options = options?.Value ?? new FcShellOptions();
        _logger = logger;
    }

    /// <inheritdoc />
    public string EmitStarterTemplate(ComponentTreeNode node, CustomizationLevel level) {
        ArgumentNullException.ThrowIfNull(node);
        try {
            if (node.CurrentLevel != level) {
                FrontComposerDiagnosticLog.StarterEmissionLevelMismatch(
                    _logger,
                    node.AnnotationKey,
                    node.CurrentLevel,
                    level);
                return Header(node) + $"// Starter template unavailable: requested level does not match node level ({node.CurrentLevel} != {level}).";
            }

            if (node.IsStale) {
                FrontComposerDiagnosticLog.StarterEmissionStaleMetadata(
                    _logger,
                    node.AnnotationKey,
                    node.StaleReasons);
                return Header(node) + "// Starter template unavailable: stale metadata (" + string.Join(", ", node.StaleReasons) + ").";
            }

            if (level < CustomizationLevel.Level2) {
                return Header(node) + "// Starter template unavailable: default and Level 1 annotations do not need Razor starter source.";
            }

            return level switch {
                CustomizationLevel.Level2 => EmitLevel2(node),
                CustomizationLevel.Level3 => EmitLevel3(node),
                CustomizationLevel.Level4 => EmitLevel4(node),
                _ => Header(node) + "// Starter template unavailable: unsupported customization level.",
            };
        }
        catch (Exception ex) {
            FrontComposerDiagnosticLog.StarterEmissionFailed(
                _logger,
                ex,
                node.AnnotationKey,
                level);
            return Header(node) + "// Starter template unavailable: emission failed.";
        }
    }

    private string EmitLevel2(ComponentTreeNode node) {
        string projectionType = TypeName(node.OriginatingProjectionTypeName);
        string componentName = Identifier(ShortTypeName(node.OriginatingProjectionTypeName) + "Template");
        StringBuilder sb = new(Header(node));
        _ = sb.AppendLine("@using Hexalith.FrontComposer.Contracts.Rendering");
        _ = sb.AppendLine();
        _ = sb.AppendLine(CultureInfo.InvariantCulture, $"<div class=\"fc-template-{Identifier(node.AnnotationKey).ToLowerInvariant()}\">");
        _ = sb.AppendLine("    @Context.DefaultBody");
        _ = sb.AppendLine("</div>");
        _ = sb.AppendLine();
        _ = sb.AppendLine("@code {");
        _ = sb.AppendLine(CultureInfo.InvariantCulture, $"    [Microsoft.AspNetCore.Components.Parameter] public ProjectionViewContext<{projectionType}> Context {{ get; set; }} = default!;");
        _ = sb.AppendLine("}");
        AppendTree(sb, node);
        _ = sb.AppendLine();
        _ = sb.AppendLine("/* Registration:");
        _ = sb.AppendLine(CultureInfo.InvariantCulture, $"services.AddProjectionTemplate<{projectionType}, {componentName}>();");
        _ = sb.AppendLine("*/");
        return sb.ToString();
    }

    private string EmitLevel3(ComponentTreeNode node) {
        string projectionType = TypeName(node.OriginatingProjectionTypeName);
        string fieldType = TypeName(node.ContractTypeName);
        string componentName = Identifier(ShortTypeName(node.OriginatingProjectionTypeName) + (node.FieldAccessor ?? "Field") + "Slot");
        StringBuilder sb = new(Header(node));
        _ = sb.AppendLine("@using Hexalith.FrontComposer.Contracts.Rendering");
        _ = sb.AppendLine();
        _ = sb.AppendLine("<span class=\"fc-slot-value\">@Context.Value</span>");
        _ = sb.AppendLine();
        _ = sb.AppendLine("@code {");
        _ = sb.AppendLine(CultureInfo.InvariantCulture, $"    [Microsoft.AspNetCore.Components.Parameter] public FieldSlotContext<{projectionType}, {fieldType}> Context {{ get; set; }} = default!;");
        _ = sb.AppendLine("}");
        AppendTree(sb, node);
        _ = sb.AppendLine();
        _ = sb.AppendLine("/* Registration:");
        _ = sb.AppendLine(CultureInfo.InvariantCulture, $"services.AddSlotOverride<{projectionType}, {fieldType}, {componentName}>(o => o.{Identifier(node.FieldAccessor ?? "Field")}{RegistrationRoleArgument(node.Role, ", ")});");
        _ = sb.AppendLine("*/");
        return sb.ToString();
    }

    private string EmitLevel4(ComponentTreeNode node) {
        string projectionType = TypeName(node.OriginatingProjectionTypeName);
        string componentName = Identifier(ShortTypeName(node.OriginatingProjectionTypeName) + "ViewReplacement");
        StringBuilder sb = new(Header(node));
        _ = sb.AppendLine("@using Hexalith.FrontComposer.Contracts.Rendering");
        _ = sb.AppendLine("@using Hexalith.FrontComposer.Shell.Components.Lifecycle");
        _ = sb.AppendLine();
        _ = sb.AppendLine("<section aria-label=\"@Context.EntityPluralLabel\">");
        _ = sb.AppendLine("    <FcLifecycleWrapper State=\"@Context.LifecycleState\">");
        _ = sb.AppendLine("        @Context.DefaultBody");
        _ = sb.AppendLine("    </FcLifecycleWrapper>");
        _ = sb.AppendLine("</section>");
        _ = sb.AppendLine();
        _ = sb.AppendLine("@code {");
        _ = sb.AppendLine(CultureInfo.InvariantCulture, $"    [Microsoft.AspNetCore.Components.Parameter] public ProjectionViewContext<{projectionType}> Context {{ get; set; }} = default!;");
        _ = sb.AppendLine("}");
        AppendTree(sb, node);
        _ = sb.AppendLine();
        _ = sb.AppendLine("/* Registration:");
        _ = sb.AppendLine(CultureInfo.InvariantCulture, $"services.AddViewOverride<{projectionType}, {componentName}>({RegistrationRoleArgument(node.Role, string.Empty)});");
        _ = sb.AppendLine("*/");
        return sb.ToString();
    }

    private static string Header(ComponentTreeNode node)
        => $"// Generated for FrontComposer contract v{ComponentTreeContractVersion.Current}; rebuild required when contract version changes (HFC1049).{Environment.NewLine}"
            + $"// Projection: {Comment(node.OriginatingProjectionTypeName)}{Environment.NewLine}"
            + $"// Convention: {Comment(node.Convention.Name)}{Environment.NewLine}"
            + $"// DescriptorHash: {Comment(node.DescriptorHash)}{Environment.NewLine}"
            + $"// SourceComponentIdentity: {Comment(node.SourceComponentIdentity)}{Environment.NewLine}";

    private void AppendTree(StringBuilder sb, ComponentTreeNode node) {
        _ = sb.AppendLine();
        _ = sb.AppendLine("@* Component tree snapshot:");
        AppendNode(sb, node, depth: 0, visited: new HashSet<string>(StringComparer.Ordinal));
        _ = sb.AppendLine("*@");
    }

    private void AppendNode(StringBuilder sb, ComponentTreeNode node, int depth, HashSet<string> visited) {
        if (depth >= _options.DevMode.MaxNodeDepth) {
            _ = sb.AppendLine(CultureInfo.InvariantCulture, $"{Indent(depth)}- Component tree truncated at MaxNodeDepth={_options.DevMode.MaxNodeDepth}");
            return;
        }

        string annotationKey = string.IsNullOrWhiteSpace(node.AnnotationKey)
            ? node.SourceComponentIdentity
            : node.AnnotationKey;
        if (!visited.Add(annotationKey)) {
            _ = sb.AppendLine(CultureInfo.InvariantCulture, $"{Indent(depth)}- Component tree reference already emitted: {Comment(annotationKey)}");
            return;
        }

        _ = sb.AppendLine(CultureInfo.InvariantCulture, $"{Indent(depth)}- {Comment(annotationKey)} ({node.CurrentLevel})");
        int count = 0;
        if (node.Children.IsDefaultOrEmpty) {
            return;
        }

        foreach (ComponentTreeNode child in node.Children) {
            if (count >= _options.DevMode.MaxFanOut) {
                _ = sb.AppendLine(CultureInfo.InvariantCulture, $"{Indent(depth + 1)}- Component tree fan-out truncated after {_options.DevMode.MaxFanOut} children");
                return;
            }

            AppendNode(sb, child, depth + 1, visited);
            count++;
        }
    }

    private static string RegistrationRoleArgument(ProjectionRole? role, string prefix)
        => role is ProjectionRole scopedRole && Enum.IsDefined(scopedRole)
            ? prefix + "role: Hexalith.FrontComposer.Contracts.Attributes.ProjectionRole." + scopedRole
            : string.Empty;

    private static string Indent(int depth) => new(' ', Math.Max(0, depth) * 2);

    private static string TypeName(string value)
        => string.IsNullOrWhiteSpace(value) ? "object" : SanitizedTypeNameRegex().Replace(value, string.Empty);

    private static string ShortTypeName(string value) {
        if (TryGetClrGenericStarterName(value, out string genericName)) {
            return genericName;
        }

        string sanitized = TypeName(value);
        int index = sanitized.LastIndexOf('.');
        return index >= 0 ? sanitized[(index + 1)..] : sanitized;
    }

    private static bool TryGetClrGenericStarterName(string value, out string genericName) {
        genericName = string.Empty;
        int tickIndex = value.IndexOf('`', StringComparison.Ordinal);
        if (tickIndex < 0 || tickIndex + 1 >= value.Length || !char.IsDigit(value[tickIndex + 1])) {
            return false;
        }

        int arityEnd = tickIndex + 1;
        while (arityEnd < value.Length && char.IsDigit(value[arityEnd])) {
            arityEnd++;
        }

        string baseName = SimpleTypeName(value[..tickIndex]);
        string arity = value[(tickIndex + 1)..arityEnd];
        string[] arguments = [.. ClrGenericArgumentRegex()
            .Matches(value[arityEnd..])
            .Select(static m => SimpleTypeName(m.Groups[1].Value))
            .Where(static s => !string.IsNullOrWhiteSpace(s))];

        genericName = arguments.Length == 0
            ? $"{baseName}_Arity{arity}"
            : $"{baseName}_Arity{arity}_{string.Join("_", arguments)}";
        return true;
    }

    private static string SimpleTypeName(string value) {
        string sanitized = TypeName(value);
        int index = sanitized.LastIndexOf('.');
        return Identifier(index >= 0 ? sanitized[(index + 1)..] : sanitized);
    }

    private static string Identifier(string value) {
        if (string.IsNullOrWhiteSpace(value)) {
            return "GeneratedStarter";
        }

        StringBuilder sb = new(value.Length);
        foreach (char ch in value) {
            if (ch is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or (>= '0' and <= '9') or '_') {
                _ = sb.Append(ch);
            }
        }

        if (sb.Length == 0 || char.IsDigit(sb[0])) {
            _ = sb.Insert(0, "Generated");
        }

        return sb.ToString();
    }

    private static string Comment(string value)
        => (value ?? string.Empty)
            .Replace("*/", "* /", StringComparison.Ordinal)
            .Replace("*@", "* @", StringComparison.Ordinal)
            .Replace("\r", " ", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal);

    [GeneratedRegex(@"[^A-Za-z0-9_.,<> \[\]]")]
    private static partial Regex SanitizedTypeNameRegex();

    [GeneratedRegex(@"\[\[?([A-Za-z_][A-Za-z0-9_.]*)")]
    private static partial Regex ClrGenericArgumentRegex();
}
