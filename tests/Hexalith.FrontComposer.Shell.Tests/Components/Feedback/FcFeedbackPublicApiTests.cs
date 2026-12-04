using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;

using Hexalith.FrontComposer.Contracts.Downloads;
using Hexalith.FrontComposer.Contracts.Freshness;
using Hexalith.FrontComposer.Shell.Components.Feedback;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Components.Feedback;

public sealed class FcFeedbackPublicApiTests
{
    private const BindingFlags DeclaredPublic = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
    private static readonly string[] _shellPrefixes =
    [
        "Hexalith.FrontComposer.Shell.Components.Feedback.",
        "Hexalith.FrontComposer.Shell.Services.Feedback.",
        "Hexalith.FrontComposer.Shell.Services.Downloads.",
        "Hexalith.FrontComposer.Shell.Extensions.FrontComposerFeedbackServiceExtensions",
        "Hexalith.FrontComposer.Shell.Components.Forms.FcDestructiveConfirmationDialog",
    ];

    [Fact]
    public void FeedbackAndDialogApiMatchTheIntentionalAdditiveManifest()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Hexalith.FrontComposer.slnx")))
        {
            directory = directory.Parent;
        }
        directory.ShouldNotBeNull();
        string manifest = Path.Combine(directory.FullName, "src/Hexalith.FrontComposer.Shell/PublicAPI.Feedback.Shipped.txt");

        EnumeratePublicApi(typeof(FcLiveRegion).Assembly)
            .Where(line => _shellPrefixes.Any(prefix => line.StartsWith(prefix, StringComparison.Ordinal)))
            .Order(StringComparer.Ordinal).ToArray()
            .ShouldBe(File.ReadAllLines(manifest).Where(line => !string.IsNullOrWhiteSpace(line)).Order(StringComparer.Ordinal).ToArray());
    }

    /// <summary>Locks the metadata seen by source callers separately from the packaged CLR manifest.</summary>
    /// <returns>A task that verifies the source-metadata snapshot.</returns>
    [Fact]
    public Task FeedbackAndDownloadSourceMetadataMatchesContractAsync()
    {
        IEnumerable<Type> shell = typeof(FcLiveRegion).Assembly.GetExportedTypes()
            .Where(type => _shellPrefixes.Any(prefix => FormatTypeName(type).StartsWith(prefix, StringComparison.Ordinal)));
        IEnumerable<Type> contracts = typeof(IFcBrowserDownloadService).Assembly.GetExportedTypes()
            .Where(type => type.Namespace == typeof(IFcBrowserDownloadService).Namespace
                || type.Namespace == typeof(FcOptimisticReconcileRequest).Namespace);

        var nullability = new NullabilityInfoContext();
        IEnumerable<string> lines = shell.Concat(contracts)
            .OrderBy(FormatTypeName, StringComparer.Ordinal)
            .SelectMany(type => SourceContractLines(type, nullability));

        return Verify(string.Join('\n', lines));
    }

    /// <summary>Checks distinctions the current API does not expose on every member.</summary>
    [Fact]
    public void MetadataFormatterDistinguishesAccessorsAndFlowAttributes()
    {
        Type fixture = typeof(FcFeedbackPublicApiMetadataFixture);
        string[] lines = SourceContractLines(fixture, new NullabilityInfoContext()).ToArray();

        lines.ShouldContain("    System.String GetOnly { get; -; }");
        lines.ShouldContain("    System.String PrivateSetter { get; Private set; }");
        lines.ShouldContain("    required System.String InitOnly { get; init; }");
        lines.ShouldContain("    System.String WriteOnly { -; set; }");
        lines.ShouldContain("    System.String InternalGetter { Assembly get; set; }");
        lines.ShouldContain("    [SetsRequiredMembers] .ctor()");
        lines.ShouldContain("    System.Boolean HasValue([NotNullWhen(true)] System.String? value)");
        lines.ShouldContain("    [return: NotNullIfNotNull(\"value\")] System.String? Echo(System.String? value)");
        lines.ShouldContain($"    System.String? op_Implicit({fixture.FullName}? fixture)");
    }

    private static IEnumerable<string> SourceContractLines(Type type, NullabilityInfoContext nullability)
    {
        yield return FormatTypeName(type);
        var members = new List<string>();
        foreach (ConstructorInfo constructor in type.GetConstructors(DeclaredPublic))
        {
            string setsRequired = constructor.IsDefined(typeof(SetsRequiredMembersAttribute), inherit: false) ? "[SetsRequiredMembers] " : string.Empty;
            members.Add($"{setsRequired}.ctor({SourceParameters(constructor.GetParameters(), nullability)})");
        }

        foreach (PropertyInfo property in type.GetProperties(DeclaredPublic))
        {
            NullabilityInfo info = nullability.Create(property);
            string valueType = SourceType(info, write: property.GetMethod is null);
            string writeType = SourceType(info, write: true);
            string annotation = property.GetMethod is not null && property.SetMethod is not null && valueType != writeType
                ? $" [write: {writeType}]"
                : string.Empty;
            string required = property.IsDefined(typeof(RequiredMemberAttribute), inherit: false) ? "required " : string.Empty;
            ParameterInfo[] indices = property.GetIndexParameters();
            string index = indices.Length == 0 ? string.Empty : $"[{SourceParameters(indices, nullability)}]";
            bool init = property.SetMethod?.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit)) == true;
            members.Add($"{FlowAttributes(property.CustomAttributes)}{required}{valueType} {property.Name}{index} {{ {Accessor(property.GetMethod, "get")}; {Accessor(property.SetMethod, init ? "init" : "set")}; }}{annotation}");
        }

        foreach (MethodInfo method in type.GetMethods(DeclaredPublic)
            .Where(method => (!method.IsSpecialName || method.Name.StartsWith("op_", StringComparison.Ordinal))
                && !method.Name.StartsWith('<')))
        {
            string generics = method.IsGenericMethodDefinition ? $"<{string.Join(",", method.GetGenericArguments().Select(type => type.Name))}>" : string.Empty;
            string flow = FlowAttributes(method.CustomAttributes) + FlowAttributes(method.ReturnParameter.CustomAttributes, "return: ");
            members.Add($"{flow}{SourceType(nullability.Create(method.ReturnParameter))} {method.Name}{generics}({SourceParameters(method.GetParameters(), nullability)})");
        }

        foreach (FieldInfo field in type.GetFields(DeclaredPublic).Where(field => !field.IsSpecialName))
        {
            string value = field.IsLiteral ? $" = {Constant(field.GetRawConstantValue(), field.FieldType)}" : string.Empty;
            members.Add($"{FlowAttributes(field.CustomAttributes)}{SourceType(nullability.Create(field))} {field.Name}{value}");
        }

        foreach (string member in members.Order(StringComparer.Ordinal))
        {
            yield return $"    {member}";
        }
    }

    private static string Accessor(MethodInfo? accessor, string kind)
    {
        if (accessor is null)
        {
            return "-";
        }

        string visibility = accessor.IsPublic ? string.Empty : $"{accessor.Attributes & MethodAttributes.MemberAccessMask} ";
        string flow = FlowAttributes(accessor.CustomAttributes) + FlowAttributes(accessor.ReturnParameter.CustomAttributes, "return: ");
        if (kind != "get")
        {
            flow += FlowAttributes(accessor.GetParameters()[^1].CustomAttributes, "value: ");
        }

        return $"{flow}{visibility}{kind}";
    }

    private static string FlowAttributes(IEnumerable<CustomAttributeData> attributes, string target = "")
        => string.Concat(attributes
            .Where(attribute => attribute.AttributeType.Namespace == typeof(NotNullAttribute).Namespace
                && attribute.AttributeType.Name is
                    nameof(AllowNullAttribute) or nameof(DisallowNullAttribute) or nameof(MaybeNullAttribute)
                    or nameof(MaybeNullWhenAttribute) or nameof(NotNullAttribute) or nameof(NotNullWhenAttribute)
                    or nameof(NotNullIfNotNullAttribute) or nameof(MemberNotNullAttribute) or nameof(MemberNotNullWhenAttribute)
                    or nameof(DoesNotReturnAttribute) or nameof(DoesNotReturnIfAttribute))
            .Select(attribute =>
            {
                string name = attribute.AttributeType.Name[..^"Attribute".Length];
                string values = attribute.ConstructorArguments.Count == 0 ? string.Empty
                    : $"({string.Join(", ", attribute.ConstructorArguments.Select(AttributeArgument))})";
                return $"[{target}{name}{values}] ";
            })
            .Order(StringComparer.Ordinal));

    private static string AttributeArgument(CustomAttributeTypedArgument argument)
        => argument.Value is IReadOnlyCollection<CustomAttributeTypedArgument> elements
            ? $"[{string.Join(", ", elements.Select(AttributeArgument))}]"
            : Constant(argument.Value, argument.ArgumentType);

    private static string SourceParameters(IEnumerable<ParameterInfo> parameters, NullabilityInfoContext nullability)
        => string.Join(", ", parameters.Select(parameter =>
        {
            NullabilityInfo info = nullability.Create(parameter);
            string mode = parameter.ParameterType.IsByRef ? parameter.IsOut ? "out " : parameter.IsIn ? "in " : "ref "
                : parameter.IsDefined(typeof(ParamArrayAttribute), inherit: false) ? "params " : string.Empty;
            string parameterType = SourceType(info, write: !parameter.IsOut);
            string readType = SourceType(info);
            string annotation = !parameter.IsOut && readType != parameterType ? $" [read: {readType}]" : string.Empty;
            string defaultValue = parameter.HasDefaultValue ? $" = {Constant(parameter.DefaultValue, parameter.ParameterType)}" : string.Empty;
            string optional = parameter.IsOptional ? "optional " : string.Empty;
            return $"{FlowAttributes(parameter.CustomAttributes)}{optional}{mode}{parameterType} {parameter.Name}{defaultValue}{annotation}";
        }));

    private static string SourceType(NullabilityInfo info, bool write = false)
    {
        Type type = info.Type.IsByRef ? info.Type.GetElementType()! : info.Type;
        Type? nullableValueType = Nullable.GetUnderlyingType(type);
        type = nullableValueType ?? type;
        string shape;
        if (type.IsArray && info.ElementType is { } element)
        {
            shape = $"{SourceType(element, write)}[{new string(',', type.GetArrayRank() - 1)}]";
        }
        else if (type.IsGenericType)
        {
            string name = type.GetGenericTypeDefinition().FullName ?? type.Name;
            int arity = name.IndexOf('`', StringComparison.Ordinal);
            shape = $"{name[..arity]}<{string.Join(",", info.GenericTypeArguments.Select(argument => SourceType(argument, write)))}>";
        }
        else
        {
            shape = FormatTypeName(type);
        }

        if (type.IsValueType)
        {
            return nullableValueType is null ? shape : shape + "?";
        }

        return (write ? info.WriteState : info.ReadState) switch
        {
            NullabilityState.Nullable => shape + "?",
            NullabilityState.Unknown => shape + "~",
            _ => shape,
        };
    }

    private static string Constant(object? value, Type type)
        => value switch
        {
            null when type.IsValueType && Nullable.GetUnderlyingType(type) is null => $"default({FormatTypeName(type)})",
            null => "null",
            bool boolean => boolean ? "true" : "false",
            string text => JsonSerializer.Serialize(text),
            char character => JsonSerializer.Serialize(character.ToString()),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => throw new InvalidOperationException($"Unexpected default value metadata on {FormatTypeName(type)}."),
        };

    private static IEnumerable<string> EnumeratePublicApi(Assembly assembly) {
        foreach (Type type in assembly.GetExportedTypes().OrderBy(FormatTypeName, StringComparer.Ordinal)) {
            string typeName = FormatTypeName(type);
            yield return typeName;
            foreach (ConstructorInfo constructor in type.GetConstructors(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)) {
                yield return $"{typeName}.#ctor({FormatParameters(constructor)})";
            }

            foreach (PropertyInfo property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)) {
                yield return $"{typeName}.{property.Name}:{FormatTypeName(property.PropertyType)}:{(property.GetMethod is null ? "-" : "get")}/{(property.SetMethod is null ? "-" : "set")}";
            }

            foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)) {
                yield return $"{typeName}.{field.Name}:{FormatTypeName(field.FieldType)}";
            }

            foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Where(method => !method.IsSpecialName)) {
                string genericArgs = method.IsGenericMethodDefinition ? $"<{string.Join(",", method.GetGenericArguments().Select(argument => argument.Name))}>" : string.Empty;
                yield return $"{typeName}.{method.Name}{genericArgs}({FormatParameters(method)}):{FormatTypeName(method.ReturnType)}";
            }
        }
    }

    private static string FormatParameters(MethodBase method) => string.Join(",", method.GetParameters().Select(parameter => FormatTypeName(parameter.ParameterType)));

    private static string FormatTypeName(Type type) {
        if (type.IsGenericParameter) {
            return type.Name;
        }

        if (type.IsArray) {
            return FormatTypeName(type.GetElementType()!) + "[]";
        }

        if (type.IsByRef) {
            return FormatTypeName(type.GetElementType()!);
        }

        if (type == typeof(void)) {
            return "void";
        }

        if (!type.IsGenericType) {
            return type.FullName!;
        }

        string name = type.FullName ?? type.Name;
        int tick = name.IndexOf('`', StringComparison.Ordinal);
        string genericName = tick < 0 ? name : name[..tick];
        return $"{genericName}<{string.Join(",", type.GetGenericArguments().Select(FormatTypeName))}>";
    }

}
