
using Hexalith.FrontComposer.SourceTools.Parsing;

namespace Hexalith.FrontComposer.SourceTools.Transforms;
/// <summary>
/// Transforms a DomainModel IR into a RegistrationModel for domain registration generation.
/// </summary>
public static class RegistrationModelTransform {
    /// <summary>
    /// Transforms a parsed domain model into a registration output model.
    /// </summary>
    /// <param name="model">The domain model IR from the Parse stage.</param>
    /// <returns>A RegistrationModel ready for the Emit stage.</returns>
    public static RegistrationModel Transform(DomainModel model) {
        if (model is null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        // BoundedContext from attribute, or fallback to namespace last segment
        string boundedContext = model.BoundedContext
            ?? GetNamespaceLastSegment(model.Namespace);

        return new RegistrationModel(
            boundedContext,
            model.TypeName,
            model.Namespace,
            model.BoundedContextDisplayLabel,
            isCommand: false,
            authorizationPolicyName: null,
            hasFullPageRoute: false,
            nestedProjection: model.NestedProjection);
    }

    /// <summary>
    /// Transforms a parsed command model into a registration output model.
    /// </summary>
    public static RegistrationModel TransformCommand(CommandModel model) {
        if (model is null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        string boundedContext = string.IsNullOrEmpty(model.BoundedContext)
            ? "Default"
            : model.BoundedContext!;

        return new RegistrationModel(
            boundedContext,
            model.TypeName,
            model.Namespace,
            model.BoundedContextDisplayLabel,
            isCommand: true,
            authorizationPolicyName: model.AuthorizationPolicyName,
            hasFullPageRoute: model.Density == CommandDensity.FullPage);
    }

    private static string GetNamespaceLastSegment(string @namespace) {
        if (string.IsNullOrEmpty(@namespace)) {
            return "Global";
        }

        int lastDot = @namespace.LastIndexOf('.');
        return lastDot >= 0 ? @namespace.Substring(lastDot + 1) : @namespace;
    }
}
