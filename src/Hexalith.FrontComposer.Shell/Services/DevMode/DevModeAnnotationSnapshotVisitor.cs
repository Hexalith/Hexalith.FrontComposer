using Hexalith.FrontComposer.Contracts.DevMode;

namespace Hexalith.FrontComposer.Shell.Services.DevMode;

/// <summary>
/// Walks an annotation snapshot within the configured depth and fan-out limits.
/// </summary>
public sealed class DevModeAnnotationSnapshotVisitor : IDevModeAnnotationSnapshotTraversal
{
    /// <summary>Gets the stateless traversal used when a visitor has not been supplied.</summary>
    internal static DevModeAnnotationSnapshotVisitor Default { get; } = new();

    /// <inheritdoc />
    public void Visit(
        ComponentTreeNode root,
        int maxNodeDepth,
        int maxFanOut,
        Action<int, string, CustomizationLevel> visitNode,
        Action<int, string> visitReference,
        Action<int, int> visitDepthLimit,
        Action<int, int> visitFanOutLimit)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(visitNode);
        ArgumentNullException.ThrowIfNull(visitReference);
        ArgumentNullException.ThrowIfNull(visitDepthLimit);
        ArgumentNullException.ThrowIfNull(visitFanOutLimit);

        int effectiveMaxNodeDepth = Math.Min(maxNodeDepth, FcShellDevModeOptions.MaximumNodeDepth);
        HashSet<string> visited = new(StringComparer.Ordinal);
        VisitNode(root, depth: 0);

        void VisitNode(ComponentTreeNode node, int depth)
        {
            if (depth >= effectiveMaxNodeDepth)
            {
                visitDepthLimit(depth, effectiveMaxNodeDepth);
                return;
            }

            string annotationKey = string.IsNullOrWhiteSpace(node.AnnotationKey)
                ? node.SourceComponentIdentity
                : node.AnnotationKey;
            if (!visited.Add(annotationKey))
            {
                visitReference(depth, annotationKey);
                return;
            }

            visitNode(depth, annotationKey, node.CurrentLevel);
            if (node.Children.IsDefaultOrEmpty)
            {
                return;
            }

            int count = 0;
            foreach (ComponentTreeNode child in node.Children)
            {
                if (count >= maxFanOut)
                {
                    visitFanOutLimit(depth + 1, maxFanOut);
                    return;
                }

                VisitNode(child, depth + 1);
                count++;
            }
        }
    }
}
