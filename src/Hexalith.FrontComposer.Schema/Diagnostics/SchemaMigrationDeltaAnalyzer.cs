using System.Globalization;

using Hexalith.FrontComposer.Contracts.Schema;

namespace Hexalith.FrontComposer.Schema.Diagnostics;

/// <summary>
/// Compares schema snapshots and reports compatibility with bounded diagnostic details.
/// </summary>
public static class SchemaMigrationDeltaAnalyzer {
    // SchemaMigrationDeltaTruncationTests covers the default count and how findings and markers share it.
    private const int _maxDeltaCount = 25;

    private const int _maxMemberLabelsPerChange = 4;
    private const int _maxMemberLabelLength = 64;

    // Limit the allocation-free stable sort to tiny lists; preserve cached keys and
    // partial sorting for larger inputs.
    private const int _maxInPlaceSortCount = 4;

    // Keep the historical cutoff for complete paths and for sort keys.
    private const int _maxPathLength = 256;
    private const int _maxDisplayPathLength = 257;
    private const string _pathTruncationMarker = "...";
    private static readonly int _maxDisplayPathPrefixLength = _maxDisplayPathLength - _pathTruncationMarker.Length;

    private const string _schemaMigrationDocsBaseUrl = "https://docs.hexalith.dev/frontcomposer/schema-migration";

    private static readonly string[] _boundsKeyPrefixes = ["bounds."];

    /// <summary>
    /// Exact metadata-key allowlist. Keys whose CHANGE has a specific compatibility meaning
    /// (renderer capability, bounds, skill-corpus resource) are mapped to their dedicated delta
    /// kinds; every other change emits a generic <see cref="SchemaDeltaKind.MetadataChanged"/>
    /// delta so changes are never silently dropped (P-6, P-7).
    /// </summary>
    private static readonly HashSet<string> _rendererCapabilityKeys = new(StringComparer.Ordinal) {
        "capability",
        "outputContentType",
    };

    private static readonly HashSet<string> _skillCorpusKeys = new(StringComparer.Ordinal) {
        "publicApiReferences",
        "samplePaths",
        "resourceCount",
    };

    /// <summary>
    /// Algorithm identifiers the analyzer accepts. Mirrors the negotiator's supported set; the
    /// SourceTools build-time canonicalizer also flows through here when comparing baselines
    /// captured at build time. Per D23.
    /// </summary>
    private static readonly HashSet<string> _supportedAlgorithms = new(StringComparer.Ordinal) {
        SchemaFingerprintAlgorithm.Sha256CanonicalJsonV1,
        SchemaFingerprintAlgorithm.Sha256SourceToolsBlobV1,
    };

    static SchemaMigrationDeltaAnalyzer()
    {
        ValidateMetadataClassificationSets(
            _rendererCapabilityKeys,
            _boundsKeyPrefixes,
            _skillCorpusKeys);
    }

    /// <summary>
    /// Gets the metadata key prefixes classified as bounds changes.
    /// </summary>
    internal static IReadOnlyList<string> BoundsKeyPrefixes => _boundsKeyPrefixes;

    /// <summary>
    /// Gets the exact metadata keys classified as renderer capability changes.
    /// </summary>
    internal static IReadOnlyCollection<string> RendererCapabilityKeys => _rendererCapabilityKeys;

    /// <summary>
    /// Gets the exact metadata keys classified as skill-corpus resource changes.
    /// </summary>
    internal static IReadOnlyCollection<string> SkillCorpusKeys => _skillCorpusKeys;

    /// <summary>
    /// Validates that the metadata-key classification sets are well-formed and pairwise disjoint
    /// so first-match-wins lookup in <see cref="AddMetadataDelta"/> cannot silently mask a category.
    /// </summary>
    /// <param name="rendererCapabilityKeys">Exact metadata keys classified as renderer capability changes.</param>
    /// <param name="boundsKeyPrefixes">Metadata key prefixes classified as bounds changes.</param>
    /// <param name="skillCorpusKeys">Exact metadata keys classified as skill-corpus resource changes.</param>
    /// <exception cref="ArgumentNullException">Any collection argument is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">
    /// Any key or prefix is null, empty, or whitespace, or any two classification sets overlap.
    /// </exception>
    internal static void ValidateMetadataClassificationSets(
        IEnumerable<string> rendererCapabilityKeys,
        IEnumerable<string> boundsKeyPrefixes,
        IEnumerable<string> skillCorpusKeys)
    {
#if NET10_0_OR_GREATER
        ArgumentNullException.ThrowIfNull(rendererCapabilityKeys);
        ArgumentNullException.ThrowIfNull(boundsKeyPrefixes);
        ArgumentNullException.ThrowIfNull(skillCorpusKeys);
#else
        if (rendererCapabilityKeys is null)
        {
            throw new ArgumentNullException(nameof(rendererCapabilityKeys));
        }

        if (boundsKeyPrefixes is null)
        {
            throw new ArgumentNullException(nameof(boundsKeyPrefixes));
        }

        if (skillCorpusKeys is null)
        {
            throw new ArgumentNullException(nameof(skillCorpusKeys));
        }
#endif

        HashSet<string> rendererSet = new(StringComparer.Ordinal);
        foreach (string key in rendererCapabilityKeys)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new InvalidOperationException(
                    "Renderer capability metadata key must not be null, empty, or whitespace.");
            }

            _ = rendererSet.Add(key);
        }

        List<string> boundsPrefixes = [];
        foreach (string prefix in boundsKeyPrefixes)
        {
            if (string.IsNullOrWhiteSpace(prefix))
            {
                throw new InvalidOperationException(
                    "Bounds metadata key prefix must not be null, empty, or whitespace.");
            }

            boundsPrefixes.Add(prefix);
        }

        HashSet<string> skillSet = new(StringComparer.Ordinal);
        foreach (string key in skillCorpusKeys)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new InvalidOperationException(
                    "Skill corpus metadata key must not be null, empty, or whitespace.");
            }

            if (rendererSet.Contains(key))
            {
                throw new InvalidOperationException(
                    $"Metadata key '{key}' cannot belong to both renderer capability keys and skill corpus keys.");
            }

            _ = skillSet.Add(key);
        }

        foreach (string key in rendererSet)
        {
            foreach (string prefix in boundsPrefixes)
            {
                if (key.StartsWith(prefix, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        $"Renderer capability metadata key '{key}' overlaps bounds key prefix '{prefix}'.");
                }
            }
        }

        foreach (string key in skillSet)
        {
            foreach (string prefix in boundsPrefixes)
            {
                if (key.StartsWith(prefix, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        $"Skill corpus metadata key '{key}' overlaps bounds key prefix '{prefix}'.");
                }
            }
        }
    }

    /// <summary>
    /// Compares two schema snapshots and returns a bounded set of findings.
    /// </summary>
    /// <param name="baseline">The baseline schema snapshot.</param>
    /// <param name="current">The current schema snapshot.</param>
    /// <param name="maxDeltaCount">The positive limit on returned findings and markers, which defaults to 25.</param>
    /// <returns>
    /// The compatibility decision computed from all findings and the deltas retained within the limit.
    /// On overflow, the result retains a concrete finding and sets <see cref="SchemaMigrationDeltaResult.IsTruncated"/>.
    /// </returns>
    /// <remarks>
    /// Paths of up to 256 UTF-16 code units are displayed in full. A shortened path ends in three
    /// ASCII periods and occupies at most 257 UTF-16 code units, including the marker. The prefix
    /// is shortened further when the cut would split an escape, separate a base character from its
    /// combining marks, or leave an unpaired surrogate at its end. Enum and validation findings name changed
    /// schema labels in one-based <c>added</c>, <c>removed</c>, or <c>changed</c> parameters in ordinal
    /// order, up to four labels per change kind. Blank or overlong labels, control and formatting
    /// characters, line separators, invalid UTF-16, and labels without a visible base character
    /// are not copied into diagnostic parameters.
    /// A label is overlong if it exceeds 64 UTF-16 code units. An
    /// <c>addedOmitted</c>, <c>removedOmitted</c>, or <c>changedOmitted</c> parameter counts labels
    /// withheld by those limits. Validation constraint values are never included.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxDeltaCount"/> is zero or negative.</exception>
    public static SchemaMigrationDeltaResult Compare(
        SchemaBaselineSnapshot baseline,
        SchemaBaselineSnapshot current,
        int maxDeltaCount = _maxDeltaCount) {
#if NET10_0_OR_GREATER
        ArgumentNullException.ThrowIfNull(baseline);
        ArgumentNullException.ThrowIfNull(current);
#else
        if (baseline is null) {
            throw new ArgumentNullException(nameof(baseline));
        }

        if (current is null) {
            throw new ArgumentNullException(nameof(current));
        }
#endif

        // P-12: caller-supplied 0 or negative maxDeltaCount would suppress every delta
        // (including Breaking ones), so reject the misuse rather than silently truncating.
        if (maxDeltaCount <= 0) {
            throw new ArgumentOutOfRangeException(nameof(maxDeltaCount), maxDeltaCount, "maxDeltaCount must be positive.");
        }

        string baselineAlgorithm = NormalizeAlgorithm(baseline.Provenance.FingerprintAlgorithm);
        string currentAlgorithm = NormalizeAlgorithm(current.Provenance.FingerprintAlgorithm);
        if (!_supportedAlgorithms.Contains(baselineAlgorithm)
            || !_supportedAlgorithms.Contains(currentAlgorithm)) {
            return Result(SchemaCompatibilityDecision.UnsupportedAlgorithm, [
                Delta(SchemaDeltaKind.CanonicalizerUnsupported, SchemaCompatibilityDecision.UnsupportedAlgorithm, "$.fingerprintAlgorithm", "schema.delta.unsupported-algorithm"),
            ], false);
        }

        // P-27: distinct CanonicalizerUnsupported kind so consumers branching on delta kind get
        // actionable canonicalizer-version remediation instead of "your input was truncated".
        if (!string.Equals(baseline.Provenance.CanonicalizerVersion, current.Provenance.CanonicalizerVersion, StringComparison.Ordinal)
            || !string.Equals(baseline.Provenance.TestVectorId, current.Provenance.TestVectorId, StringComparison.Ordinal)) {
            return Result(SchemaCompatibilityDecision.Unknown, [
                Delta(SchemaDeltaKind.CanonicalizerUnsupported, SchemaCompatibilityDecision.Unknown, "$.canonicalizer", "schema.delta.unsupported-canonicalizer"),
            ], false);
        }

        if (string.Equals(baseline.Fingerprint.Value, current.Fingerprint.Value, StringComparison.Ordinal)) {
            return Result(SchemaCompatibilityDecision.Exact, [], false);
        }

        List<SchemaDelta> deltas = [];
        System.Runtime.CompilerServices.ConditionalWeakTable<SchemaDelta, SchemaDeltaPath>? literalPaths = null;
        if (!string.Equals(baseline.Document.ProtocolIdentifier, current.Document.ProtocolIdentifier, StringComparison.Ordinal)) {
            deltas.Add(Delta(SchemaDeltaKind.ProtocolIdentifierChanged, SchemaCompatibilityDecision.Breaking, "$.ProtocolIdentifier", "schema.delta.protocol-id-changed"));
        }

        var oldFields = baseline.Document.Fields.ToDictionary(f => f.Name, StringComparer.Ordinal);
        var newFields = current.Document.Fields.ToDictionary(f => f.Name, StringComparer.Ordinal);

        foreach (string name in oldFields.Keys) {
            if (!newFields.ContainsKey(name)) {
                deltas.Add(MemberDelta(SchemaDeltaKind.RemovedField, SchemaCompatibilityDecision.Breaking, "$.Fields", name, "schema.delta.field-removed", ref literalPaths));
            }
        }

        foreach (string name in newFields.Keys.OrderBy(k => k, StringComparer.Ordinal)) {
            if (!oldFields.TryGetValue(name, out SchemaFieldContract? oldField)) {
                SchemaCompatibilityDecision decision = newFields[name].IsRequired
                    ? SchemaCompatibilityDecision.Breaking
                    : SchemaCompatibilityDecision.AdditiveCompatible;
                deltas.Add(MemberDelta(
                    newFields[name].IsRequired ? SchemaDeltaKind.AddedRequiredField : SchemaDeltaKind.AddedOptionalField,
                    decision,
                    "$.Fields",
                    name,
                    newFields[name].IsRequired ? "schema.delta.required-field-added" : "schema.delta.optional-field-added",
                    ref literalPaths));
                continue;
            }

            SchemaFieldContract newField = newFields[name];
            if (!string.Equals(oldField.JsonType, newField.JsonType, StringComparison.Ordinal)
                || !string.Equals(oldField.TypeName, newField.TypeName, StringComparison.Ordinal)) {
                deltas.Add(MemberDelta(SchemaDeltaKind.TypeChanged, SchemaCompatibilityDecision.Breaking, "$.Fields", name, "schema.delta.type-changed", ref literalPaths, ".Type"));
            }

            SchemaDeltaParameters? enumChanges = DescribeMemberChanges(oldField.EnumValues, newField.EnumValues, static value => value);
            if (enumChanges is not null) {
                deltas.Add(MemberDelta(SchemaDeltaKind.EnumChanged, SchemaCompatibilityDecision.CompatibleWarning, "$.Fields", name, "schema.delta.enum-changed", ref literalPaths, ".EnumValues", enumChanges));
            }

            SchemaDeltaParameters? constraintChanges = DescribeMemberChanges(oldField.ValidationConstraints, newField.ValidationConstraints, static pair => pair.Key);
            if (constraintChanges is not null) {
                deltas.Add(MemberDelta(SchemaDeltaKind.ValidationConstraintChanged, SchemaCompatibilityDecision.CompatibleWarning, "$.Fields", name, "schema.delta.validation-changed", ref literalPaths, ".ValidationConstraints", constraintChanges));
            }
        }

        foreach (KeyValuePair<string, string> oldMeta in baseline.Document.Metadata.OrderBy(p => p.Key, StringComparer.Ordinal)) {
            if (!current.Document.Metadata.TryGetValue(oldMeta.Key, out string? newValue)
                || !string.Equals(oldMeta.Value, newValue, StringComparison.Ordinal)) {
                AddMetadataDelta(oldMeta.Key, deltas, ref literalPaths);
            }
        }

        foreach (KeyValuePair<string, string> newMeta in current.Document.Metadata.OrderBy(p => p.Key, StringComparer.Ordinal)) {
            if (!baseline.Document.Metadata.ContainsKey(newMeta.Key)) {
                AddMetadataDelta(newMeta.Key, deltas, ref literalPaths);
            }
        }

        // P-10: compute aggregate decision from the FULL pre-truncation set so a Breaking delta
        //       past index N is not silently downgraded to CompatibleWarning.
        // P-11 and P-43 require the output budget to cover concrete findings and markers alike.
        // P-44 (8-6a Group B): when fingerprints differ but the delta list is empty (the
        //   canonicalizer-bug case — same canonicalizer version, same algorithm, structurally
        //   identical documents, divergent hashes), classify as Unknown rather than Exact so the
        //   negotiator fails closed instead of granting AllowsSideEffects.
        SchemaCompatibilityDecision aggregate = ComputeAggregate(deltas);

        // P-18: breaking changes without a declared migration guide require a marker.
        // Count it in the budget, but leave it out of the partial sort rather than
        // allocating a filtered copy of all concrete findings.
        bool needsGuideMarker = aggregate == SchemaCompatibilityDecision.Breaking && !baseline.Provenance.RequiresMigrationGuide;
        bool truncated = deltas.Count > maxDeltaCount || (needsGuideMarker && deltas.Count == maxDeltaCount);

        if (truncated) {
            // Reserve at least one slot for a concrete finding. The result's IsTruncated
            // flag carries the overflow signal when the explicit marker does not fit.
            // Prefer the migration-guide marker when there is room for only one marker.
            bool keepGuideMarker = needsGuideMarker && maxDeltaCount > 1;
            int slotsAfterGuide = maxDeltaCount - (keepGuideMarker ? 1 : 0);
            bool keepTruncationMarker = slotsAfterGuide > 1;
            int concreteFindingLimit = slotsAfterGuide - (keepTruncationMarker ? 1 : 0);

            List<SchemaDelta> selected = new(maxDeltaCount);
            selected.AddRange(OrderForOutput(deltas).Take(concreteFindingLimit));
            if (keepGuideMarker)
            {
                selected.Add(MigrationGuideMarker());
            }

            if (keepTruncationMarker)
            {
                selected.Add(Delta(
                    SchemaDeltaKind.Truncated,
                    aggregate,
                    "$.Deltas",
                    "schema.delta.truncated"));
            }

            deltas = selected;
        }
        else {
            if (needsGuideMarker)
            {
                deltas.Add(MigrationGuideMarker());
            }

            if (deltas.Count <= _maxInPlaceSortCount)
            {
                SortSmallForOutput(deltas);
            }
            else
            {
                deltas = OrderForOutput(deltas).ToList();
            }
        }

        // Format the selected findings after sorting and capping on the historical keys.
        for (int i = 0; i < deltas.Count; i++)
        {
            SchemaDelta delta = deltas[i];
            if (literalPaths is not null && literalPaths.TryGetValue(delta, out SchemaDeltaPath? literalPath) && literalPath is not null)
            {
                string path = literalPath.BuildQuotedPrefix(_maxPathLength, _maxDisplayPathPrefixLength, out var lastEscape);
                deltas[i] = delta with { Path = TruncatePath(path, _maxDisplayPathPrefixLength, lastEscape) };
            }
            else if (delta.Path.Length > _maxDisplayPathLength)
            {
                // The sort key still contains enough of the original path to find the safe display cutoff.
                deltas[i] = delta with { Path = TruncatePath(delta.Path, _maxDisplayPathPrefixLength) };
            }
        }

        return Result(aggregate, deltas, truncated, needsGuideMarker);
    }

    private static SchemaDelta MemberDelta(
        SchemaDeltaKind kind,
        SchemaCompatibilityDecision decision,
        string prefix,
        string name,
        string messageKey,
        ref System.Runtime.CompilerServices.ConditionalWeakTable<SchemaDelta, SchemaDeltaPath>? literalPaths,
        string suffix = "",
        IReadOnlyDictionary<string, string>? parameters = null)
    {
        SchemaDelta delta = new(kind, decision, TruncatePath(string.Concat(prefix, ".", name, suffix), _maxPathLength), messageKey, parameters);
        if (SchemaDeltaPath.RequiresQuoting(name))
        {
            (literalPaths ??= new()).Add(delta, new SchemaDeltaPath(prefix, name, suffix));
        }

        return delta;
    }

    private static SchemaDelta MigrationGuideMarker()
        => Delta(
            SchemaDeltaKind.MissingMigrationGuide,
            SchemaCompatibilityDecision.Breaking,
            "$.Provenance.RequiresMigrationGuide",
            "schema.delta.missing-migration-guide");

    private static IOrderedEnumerable<SchemaDelta> OrderForOutput(List<SchemaDelta> deltas)
        => deltas.OrderBy(static delta => DecisionRank(delta.Decision))
            .ThenBy(static delta => delta.Path, StringComparer.Ordinal);

    private static void SortSmallForOutput(List<SchemaDelta> deltas)
    {
        for (int i = 1; i < deltas.Count; i++)
        {
            SchemaDelta delta = deltas[i];
            int rank = DecisionRank(delta.Decision);
            int j = i;
            while (j > 0)
            {
                SchemaDelta previous = deltas[j - 1];
                int previousRank = DecisionRank(previous.Decision);
                // Keep encounter order for equal keys, including distinct findings
                // whose paths become equal after the diagnostic length bound.
                if (previousRank < rank
                    || (previousRank == rank && StringComparer.Ordinal.Compare(previous.Path, delta.Path) <= 0))
                {
                    break;
                }

                deltas[j--] = previous;
            }

            if (j != i)
            {
                deltas[j] = delta;
            }
        }
    }

    private static void AddMetadataDelta(
        string key,
        List<SchemaDelta> deltas,
        ref System.Runtime.CompilerServices.ConditionalWeakTable<SchemaDelta, SchemaDeltaPath>? literalPaths) {
        if (_rendererCapabilityKeys.Contains(key)) {
            deltas.Add(MemberDelta(SchemaDeltaKind.RendererCapabilityChanged, SchemaCompatibilityDecision.Breaking, "$.Metadata", key, "schema.delta.renderer-contract-changed", ref literalPaths));
            return;
        }

        foreach (string prefix in _boundsKeyPrefixes) {
            if (key.StartsWith(prefix, StringComparison.Ordinal)) {
                deltas.Add(MemberDelta(SchemaDeltaKind.BoundsChanged, SchemaCompatibilityDecision.CompatibleWarning, "$.Metadata", key, "schema.delta.bounds-changed", ref literalPaths));
                return;
            }
        }

        if (_skillCorpusKeys.Contains(key)) {
            deltas.Add(MemberDelta(SchemaDeltaKind.SkillCorpusResourceChanged, SchemaCompatibilityDecision.CompatibleWarning, "$.Metadata", key, "schema.delta.skill-corpus-changed", ref literalPaths));
            return;
        }

        // P-6: catch-all so authorization-policy / description / title / etc. changes are
        // surfaced rather than silently dropped. CompatibleWarning by default; if the key
        // semantically demands Breaking, map it explicitly above.
        deltas.Add(MemberDelta(SchemaDeltaKind.MetadataChanged, SchemaCompatibilityDecision.CompatibleWarning, "$.Metadata", key, "schema.delta.metadata-changed", ref literalPaths));
    }

    private static SchemaCompatibilityDecision ComputeAggregate(List<SchemaDelta> deltas)
    {
        if (deltas.Count == 0)
        {
            return SchemaCompatibilityDecision.Unknown;
        }

        SchemaCompatibilityDecision aggregate = SchemaCompatibilityDecision.AdditiveCompatible;
        foreach (SchemaDelta delta in deltas)
        {
            if (delta.Decision == SchemaCompatibilityDecision.Breaking)
            {
                return SchemaCompatibilityDecision.Breaking;
            }

            if (delta.Decision != SchemaCompatibilityDecision.AdditiveCompatible)
            {
                aggregate = SchemaCompatibilityDecision.CompatibleWarning;
            }
        }

        return aggregate;
    }

    private static int DecisionRank(SchemaCompatibilityDecision decision)
        => decision switch {
            SchemaCompatibilityDecision.Breaking => 0,
            SchemaCompatibilityDecision.UnsupportedAlgorithm => 1,
            SchemaCompatibilityDecision.Unknown => 2,
            SchemaCompatibilityDecision.CompatibleWarning => 3,
            SchemaCompatibilityDecision.AdditiveCompatible => 4,
            SchemaCompatibilityDecision.Exact => 5,
            _ => 6,
        };

    /// <summary>
    /// P-9: bound the structural path length so a hostile or extremely deep field name cannot
    /// balloon downstream telemetry/log payloads. Truncation is deterministic and marked.
    /// </summary>
    private static SchemaDelta Delta(SchemaDeltaKind kind, SchemaCompatibilityDecision decision, string path, string messageKey)
        => new(kind, decision, TruncatePath(path, _maxPathLength), messageKey);

    // Compare sorted sequences rather than sets: repeated enum members still count as changes.
    // Constraint values participate in equality but only their keys reach the diagnostic.
    private static SchemaDeltaParameters? DescribeMemberChanges<T>(
        IEnumerable<T>? before,
        IEnumerable<T>? after,
        Func<T, string> getLabel)
    {
        using IEnumerator<T> oldMembers = (before ?? []).OrderBy(getLabel, StringComparer.Ordinal).GetEnumerator();
        using IEnumerator<T> newMembers = (after ?? []).OrderBy(getLabel, StringComparer.Ordinal).GetEnumerator();
        bool hasOld = oldMembers.MoveNext();
        bool hasNew = newMembers.MoveNext();
        Dictionary<string, string>? parameters = null;
        int added = 0, addedOmitted = 0, removed = 0, removedOmitted = 0, changed = 0, changedOmitted = 0;

        while (hasOld || hasNew)
        {
            int order = !hasOld ? 1 : !hasNew ? -1 : string.CompareOrdinal(getLabel(oldMembers.Current), getLabel(newMembers.Current));
            if (order < 0)
            {
                Record("removed", getLabel(oldMembers.Current), ref removed, ref removedOmitted);
                hasOld = oldMembers.MoveNext();
            }
            else if (order > 0)
            {
                Record("added", getLabel(newMembers.Current), ref added, ref addedOmitted);
                hasNew = newMembers.MoveNext();
            }
            else
            {
                if (!EqualityComparer<T>.Default.Equals(oldMembers.Current, newMembers.Current))
                {
                    Record("changed", getLabel(newMembers.Current), ref changed, ref changedOmitted);
                }

                hasOld = oldMembers.MoveNext();
                hasNew = newMembers.MoveNext();
            }
        }

        if (parameters is null)
        {
            return null;
        }

        if (addedOmitted > 0)
        {
            parameters.Add("addedOmitted", addedOmitted.ToString(CultureInfo.InvariantCulture));
        }

        if (removedOmitted > 0)
        {
            parameters.Add("removedOmitted", removedOmitted.ToString(CultureInfo.InvariantCulture));
        }

        if (changedOmitted > 0)
        {
            parameters.Add("changedOmitted", changedOmitted.ToString(CultureInfo.InvariantCulture));
        }

        return new(parameters);

        void Record(string action, string? label, ref int count, ref int omitted)
        {
            parameters ??= new(StringComparer.Ordinal);
            if (count < _maxMemberLabelsPerChange && IsDiagnosticLabel(label))
            {
                parameters.Add(action + (++count).ToString(CultureInfo.InvariantCulture), label!);
            }
            else
            {
                omitted++;
            }
        }
    }

    private static bool IsDiagnosticLabel(string? label)
    {
        if (string.IsNullOrWhiteSpace(label) || label!.Length > _maxMemberLabelLength)
        {
            return false;
        }

        bool hasVisibleBase = false;
        for (int index = 0; index < label.Length; index++)
        {
            UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(label, index);
            if (category is UnicodeCategory.Control or UnicodeCategory.Format
                or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator
                or UnicodeCategory.Surrogate)
            {
                return false;
            }

            // Marks and spaces may participate in a label but cannot form a visible base by
            // themselves. The Hangul filler letters are also default-ignorable.
            hasVisibleBase |= category is not (UnicodeCategory.NonSpacingMark
                or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark
                or UnicodeCategory.SpaceSeparator or UnicodeCategory.OtherNotAssigned
                or UnicodeCategory.PrivateUse)
                && label[index] is not ('\u115f' or '\u1160' or '\u3164' or '\uffa0');
            if (char.IsSurrogatePair(label, index))
            {
                index++;
            }
        }

        return hasVisibleBase;
    }

    private static SchemaMigrationDeltaResult Result(
        SchemaCompatibilityDecision decision,
        IReadOnlyList<SchemaDelta> deltas,
        bool truncated,
        bool missingMigrationGuide = false)
    {
        (string diagnosticId, string docsLink) = ResolveOutcomeDiagnostic(decision, missingMigrationGuide);
        return new(
            decision,
            deltas,
            truncated,
            diagnosticId,
            docsLink);
    }

    private static (string DiagnosticId, string DocsLink) ResolveOutcomeDiagnostic(
        SchemaCompatibilityDecision decision,
        bool missingMigrationGuide)
        => (decision, missingMigrationGuide) switch
        {
            (SchemaCompatibilityDecision.Exact, _) =>
                ("HFC-SCHEMA-EXACT", _schemaMigrationDocsBaseUrl + "#exact"),
            (SchemaCompatibilityDecision.AdditiveCompatible, _) =>
                ("HFC-SCHEMA-COMPATIBLE-ADDITIVE", _schemaMigrationDocsBaseUrl + "#additive-compatible"),
            (SchemaCompatibilityDecision.CompatibleWarning, _) =>
                ("HFC-SCHEMA-COMPATIBLE-WARNING", _schemaMigrationDocsBaseUrl + "#compatible-warning"),
            (SchemaCompatibilityDecision.Breaking, true) =>
                ("HFC-SCHEMA-MISSING-MIGRATION-GUIDE", _schemaMigrationDocsBaseUrl + "#missing-migration-guide"),
            (SchemaCompatibilityDecision.Breaking, false) =>
                ("HFC-SCHEMA-BREAKING", _schemaMigrationDocsBaseUrl + "#breaking"),
            (SchemaCompatibilityDecision.UnsupportedAlgorithm, _) =>
                ("HFC-SCHEMA-UNSUPPORTED-ALGORITHM", _schemaMigrationDocsBaseUrl + "#unsupported-algorithm"),
            (SchemaCompatibilityDecision.Unknown, _) =>
                ("HFC-SCHEMA-UNKNOWN", _schemaMigrationDocsBaseUrl + "#unknown"),
            _ => ("HFC-SCHEMA-UNKNOWN", _schemaMigrationDocsBaseUrl + "#unknown"),
        };

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0057:Use range operator", Justification = "Not supported in this context")]
    private static string TruncatePath(string path, int prefixLength, (int Start, int End) lastEscape = default) {
        if (path.Length <= _maxPathLength) {
            return path;
        }

        int cut = prefixLength;
        if (char.IsSurrogatePair(path, cut - 1))
        {
            // Inspect the entire scalar if the nominal cut splits a surrogate pair.
            cut--;
        }

        // If a combining mark is next, remove its base and any marks already retained.
        // Ordinary ASCII boundaries need no category lookup or backward scan.
        if (path[cut] > '\u007F' && IsCombiningMark(path, cut))
        {
            do
            {
                cut--;
                if (cut > 0 && char.IsSurrogatePair(path, cut - 1))
                {
                    cut--;
                }
            }
            while (cut > 0 && IsCombiningMark(path, cut));
        }

        // A combining mark can move the cut back into the preceding escape.
        if (lastEscape.Start < cut && cut < lastEscape.End)
        {
            cut = lastEscape.Start;
        }

        // P-45 (8-6a Group B): UTF-16 Substring at code-unit MaxPathLength can split a surrogate
        // pair and leave an unpaired high surrogate at the truncation boundary. Downstream JSON
        // and structured-log encoders would then emit U+FFFD or non-deterministic escape
        // sequences. Drop any unpaired surrogate at the end of the retained prefix.
        while (cut > 0 && (char.IsHighSurrogate(path[cut - 1])
            || (char.IsLowSurrogate(path[cut - 1]) && (cut < 2 || !char.IsHighSurrogate(path[cut - 2]))))) {
            cut--;
        }

        // The span-based concat produces the identical string; only the intermediate Substring
        // allocation is removed. netstandard2.0 has no ReadOnlySpan<char> string.Concat overload.
#if NET10_0_OR_GREATER
        return string.Concat(path.AsSpan(0, cut), _pathTruncationMarker);
#else
        return path.Substring(0, cut) + _pathTruncationMarker;
#endif
    }

    private static string NormalizeAlgorithm(string? algorithm)
        => algorithm is null ? string.Empty : algorithm.Trim();

    private static bool IsCombiningMark(string path, int scalarStart)
        => CharUnicodeInfo.GetUnicodeCategory(path, scalarStart) is UnicodeCategory.NonSpacingMark
            or UnicodeCategory.SpacingCombiningMark
            or UnicodeCategory.EnclosingMark;
}
