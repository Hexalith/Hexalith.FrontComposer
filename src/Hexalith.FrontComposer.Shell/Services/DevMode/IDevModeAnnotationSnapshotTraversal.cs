using Hexalith.FrontComposer.Contracts.DevMode;

namespace Hexalith.FrontComposer.Shell.Services.DevMode;

/// <summary>
/// Visits the component tree for a development annotation snapshot.
/// </summary>
public interface IDevModeAnnotationSnapshotTraversal : IDevModeAnnotationSnapshotVisitor
{
    /// <summary>Visits the snapshot in depth-first order, reporting repeated identities and truncation in place.</summary>
    /// <param name="root">The root node at depth zero.</param>
    /// <param name="maxNodeDepth">The requested first depth at which nodes are truncated.</param>
    /// <param name="maxFanOut">The maximum number of children visited per node.</param>
    /// <param name="visitNode">Receives the depth, resolved identity, and customization level of each first visit.</param>
    /// <param name="visitReference">Receives the depth and resolved identity of each repeated reference.</param>
    /// <param name="visitDepthLimit">Receives the depth and effective limit when a node reaches the depth limit.</param>
    /// <param name="visitFanOutLimit">Receives the child depth and configured limit when more children remain.</param>
    /// <remarks>
    /// Implementations must invoke all callbacks synchronously before this method returns.
    /// The default traversal caps depth at the maximum supported by <see cref="FcShellDevModeOptions.MaxNodeDepth"/>.
    /// It compares annotation keys ordinally and uses the source component identity when an annotation key is blank.
    /// </remarks>
    void Visit(
        ComponentTreeNode root,
        int maxNodeDepth,
        int maxFanOut,
        Action<int, string, CustomizationLevel> visitNode,
        Action<int, string> visitReference,
        Action<int, int> visitDepthLimit,
        Action<int, int> visitFanOutLimit);
}
