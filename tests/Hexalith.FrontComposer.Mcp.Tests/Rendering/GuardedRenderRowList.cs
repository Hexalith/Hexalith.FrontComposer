using System.Collections;

namespace Hexalith.FrontComposer.Mcp.Tests.Rendering;

/// <summary>A caller list that fails if the renderer accesses rows outside an allowed prefix.</summary>
/// <param name="source">The mutable rows exposed to the renderer.</param>
/// <param name="readableCount">The number of entries the fixture permits the renderer to read.</param>
internal sealed class GuardedRenderRowList(IReadOnlyList<object> source, int readableCount) : IReadOnlyList<object> {
    /// <inheritdoc />
    public int Count => source.Count;

    /// <inheritdoc />
    public object this[int index] => index < readableCount
        ? source[index]
        : throw new InvalidOperationException("Caller-private row data is not readable at this index.");

    /// <inheritdoc />
    public IEnumerator<object> GetEnumerator() {
        for (int index = 0; index < Count; index++) {
            yield return this[index];
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
