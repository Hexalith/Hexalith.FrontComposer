using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Hexalith.FrontComposer.SourceTools.Drift;

/// <summary>
/// Incremental pipeline input representing a candidate drift baseline file.
/// Stores <see cref="SourceText"/> directly so Roslyn cache-equality checks compare
/// content without eagerly materializing a managed <see cref="string"/> on every keystroke.
/// </summary>
internal sealed class DriftBaselineInput : IEquatable<DriftBaselineInput>
{
    private static readonly SourceText EmptySourceText = SourceText.From(string.Empty);

    private readonly SourceText _sourceText;
    private int _hashCode;

    /// <summary>
    /// Initializes a new instance of the <see cref="DriftBaselineInput"/> class from raw text.
    /// </summary>
    /// <param name="path">The file path of the baseline.</param>
    /// <param name="text">The baseline content.</param>
    internal DriftBaselineInput(string path, string text)
        : this(path, string.IsNullOrEmpty(text) ? EmptySourceText : SourceText.From(text))
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DriftBaselineInput"/> class from a <see cref="SourceText"/>.
    /// </summary>
    /// <param name="path">The file path of the baseline.</param>
    /// <param name="sourceText">The baseline <see cref="SourceText"/>, or <c>null</c> when unavailable.</param>
    internal DriftBaselineInput(string path, SourceText? sourceText)
    {
        Path = path ?? string.Empty;
        _sourceText = sourceText ?? EmptySourceText;
    }

    /// <summary>
    /// Gets the file path of the candidate baseline.
    /// </summary>
    internal string Path { get; }

    /// <summary>
    /// Gets the underlying <see cref="SourceText"/> of the candidate baseline.
    /// </summary>
    internal SourceText SourceText => _sourceText;

    /// <summary>
    /// Gets the materialized text of the candidate baseline.
    /// Read only when parsing on a cache miss so incremental cache hits avoid allocating a managed string.
    /// </summary>
    internal string Text => _sourceText.ToString();

    /// <summary>
    /// Determines whether the specified additional-file path matches the drift baseline naming contract.
    /// </summary>
    /// <param name="path">The file path to inspect.</param>
    /// <returns><c>true</c> if the path is a drift baseline candidate; otherwise, <c>false</c>.</returns>
    internal static bool IsCandidate(string path)
    {
        // Story 9-1 P5 (T5): enforce the documented baseline naming contract. Previously every
        // *.json AdditionalText was treated as a candidate baseline, so an unrelated config file
        // would produce HFC1060/HFC1064 errors. Accepted prefixes mirror the schemaVersion
        // family ("frontcomposer.generated-ui-baseline*") and the historic short form
        // ("frontcomposer.drift-baseline*").
        string fileName = System.IO.Path.GetFileName(path);
        if (string.IsNullOrEmpty(fileName))
        {
            return false;
        }

        if (!fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return fileName.StartsWith("frontcomposer.drift-baseline", StringComparison.OrdinalIgnoreCase)
            || fileName.StartsWith("frontcomposer.generated-ui-baseline", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Creates a <see cref="DriftBaselineInput"/> from a Roslyn <see cref="AdditionalText"/> without
    /// eagerly materializing its text as a <see cref="string"/>.
    /// </summary>
    /// <param name="text">The additional text file.</param>
    /// <param name="cancellationToken">Cancellation token forwarded to <see cref="AdditionalText.GetText"/>.</param>
    /// <returns>A new <see cref="DriftBaselineInput"/> instance.</returns>
    internal static DriftBaselineInput FromAdditionalText(AdditionalText text, CancellationToken cancellationToken)
        => new(text.Path, text.GetText(cancellationToken));

    /// <inheritdoc />
    public bool Equals(DriftBaselineInput? other)
    {
        if (ReferenceEquals(this, other))
        {
            return true;
        }

        if (other is null)
        {
            return false;
        }

        if (!string.Equals(Path, other.Path, StringComparison.Ordinal))
        {
            return false;
        }

        if (ReferenceEquals(_sourceText, other._sourceText))
        {
            return true;
        }

        if (_sourceText.Length != other._sourceText.Length)
        {
            return false;
        }

        return _sourceText.ContentEquals(other._sourceText);
    }

    /// <inheritdoc />
    public override bool Equals(object? obj) => Equals(obj as DriftBaselineInput);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        int cached = _hashCode;
        if (cached != 0)
        {
            return cached;
        }

        int computed = ComputeHashCode(Path, _sourceText);
        if (computed == 0)
        {
            computed = 1;
        }

        _hashCode = computed;
        return computed;
    }

    private static int ComputeHashCode(string path, SourceText sourceText)
    {
        ImmutableArray<byte> contentHash = sourceText.GetContentHash();
        unchecked
        {
            int hash = (StringComparer.Ordinal.GetHashCode(path) * 397) ^ sourceText.Length;
            for (int i = 0; i < contentHash.Length; i++)
            {
                hash = (hash * 31) ^ contentHash[i];
            }

            return hash;
        }
    }
}
