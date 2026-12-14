using System.Collections;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Resources;
using System.Text;
using System.Text.RegularExpressions;

using Hexalith.FrontComposer.Contracts.Mcp;

using Microsoft.Extensions.Logging;

namespace Hexalith.FrontComposer.Mcp.Rendering;

/// <summary>Renders bounded Markdown for MCP projection resources.</summary>
/// <remarks>
/// Callers must keep the source list stable from the row-count read through the synchronous
/// copy of the needed row references. Later edits to the list, including edits from row getters,
/// do not change the rows selected for formatting. The row objects themselves are not cloned.
/// <para>
/// Bearer redaction treats the word after a bearer prefix as a possible credential.
/// For example, prose such as "Bearer authentication required" loses the word "authentication".
/// </para>
/// </remarks>
public static class McpMarkdownProjectionRenderer {
    public static McpProjectionRenderResult Render(
        McpProjectionRenderRequest request,
        FrontComposerMcpOptions options,
        CancellationToken cancellationToken = default)
        => RenderCore(request, options, null, cancellationToken);

    /// <summary>Renders the same document with optional host diagnostics.</summary>
    internal static McpProjectionRenderResult RenderCore(
        McpProjectionRenderRequest request,
        FrontComposerMcpOptions options,
        ILogger? logger,
        CancellationToken cancellationToken) {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(options);

        try {
            cancellationToken.ThrowIfCancellationRequested();

            McpResourceDescriptor descriptor = request.Descriptor;
            McpProjectionRenderStrategy role = descriptor.RenderStrategy;
            string roleText = role.ToString();
            McpParameterDescriptor[] fields = descriptor.Fields
                .Take(Math.Max(1, options.MaxFieldsPerResource))
                .ToArray();
            bool fieldsTruncated = descriptor.Fields.Count > fields.Length;

            // Dashboard and unknown strategies must not silently fall through to a Default
            // table render — per the canonical contract they return the sanitized
            // unsupported-render category. DetailRecord falls back to a table only because
            // its descriptor exposes tabular fields safely.
            RenderedMarkdown rendered = role switch
            {
                McpProjectionRenderStrategy.Default or McpProjectionRenderStrategy.ActionQueue or McpProjectionRenderStrategy.DetailRecord
                    => RenderTableDocument(descriptor, fields, request.Items, request.TotalCount, roleText, request.IsTruncated || fieldsTruncated, request.SafeCommandSuggestions, request.SafeCommandSuggestionPairs, options, cancellationToken),
                McpProjectionRenderStrategy.StatusOverview
                    => RenderStatusOverviewDocument(descriptor, logger, request.Items, request.TotalCount, request.IsTruncated || fieldsTruncated, request.SafeCommandSuggestions, request.SafeCommandSuggestionPairs, options, cancellationToken),
                McpProjectionRenderStrategy.Timeline
                    => RenderTimelineDocument(descriptor, fields, request.Items, request.TotalCount, request.IsTruncated || fieldsTruncated, request.SafeCommandSuggestions, request.SafeCommandSuggestionPairs, options, cancellationToken),
                _ => throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.UnsupportedRender),
            };
            var document = new McpMarkdownProjectionDocument(
                descriptor.Name,
                roleText,
                descriptor.BoundedContext,
                request.RowCountCategory,
                rendered.IsTruncated,
                request.RequestId,
                request.CorrelationId,
                rendered.Text);
            return McpProjectionRenderResult.Success(document);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
            return McpProjectionRenderResult.Failure(FrontComposerMcpFailureCategory.Canceled);
        }
        catch (FrontComposerMcpException ex) {
            return McpProjectionRenderResult.Failure(ex.Category);
        }
        catch {
            return McpProjectionRenderResult.Failure(FrontComposerMcpFailureCategory.DownstreamFailed);
        }
    }

    private static RenderedMarkdown RenderTableDocument(
        McpResourceDescriptor descriptor,
        McpParameterDescriptor[] fields,
        IReadOnlyList<object> items,
        long totalCount,
        string role,
        bool requestIsTruncated,
        IReadOnlyList<string>? suggestions,
        IReadOnlyList<McpCommandSuggestion>? suggestionPairs,
        FrontComposerMcpOptions options,
        CancellationToken cancellationToken)
    {
        var sb = new StringBuilder(capacity: Math.Min(4096, Math.Max(256, options.MaxProjectionMarkdownCharacters)));
        // P-17: redact title — descriptor titles flow into agent-visible Markdown and may carry
        // operator-supplied text that has not been scrubbed elsewhere.
        _ = sb.Append("## ").AppendLine(EscapeMarkdownText(RedactSensitiveText(descriptor.Title)));
        _ = sb.AppendLine();

        int itemCount = items.Count;
        if (itemCount == 0)
        {
            AppendEmptyState(sb, descriptor, suggestions, suggestionPairs, options);
            AppendTruncationMarkerIfNeeded(sb, options, requestIsTruncated);
            return BoundDocument(sb, options, markerAlreadyEmitted: requestIsTruncated);
        }

        _ = sb.Append("- Total: ").AppendLine(totalCount.ToString(CultureInfo.InvariantCulture));
        _ = sb.Append("- Role: ").AppendLine(EscapeMarkdownText(role));
        _ = sb.AppendLine();

        if (fields.Length == 0) {
            AppendTruncationMarkerIfNeeded(sb, options, requestIsTruncated);
            return BoundDocument(sb, options, markerAlreadyEmitted: requestIsTruncated);
        }

        _ = sb.Append("| ").Append(string.Join(" | ", fields.Select(f => EscapeMarkdownText(f.Title)))).AppendLine(" |");
        _ = sb.Append("| ").Append(string.Join(" | ", fields.Select(_ => "---"))).AppendLine(" |");

        int maxRows = Math.Max(1, options.MaxRowsPerResource);
        ReadOnlyCollection<object> snapshot = CaptureRows(items, Math.Min(itemCount, maxRows), cancellationToken);
        foreach (object item in snapshot) {
            cancellationToken.ThrowIfCancellationRequested();
            _ = sb.Append("| ");
            _ = sb.Append(string.Join(" | ", fields.Select(f => FormatCell(ReadPropertyValue(item, f.Name), f, options))));
            _ = sb.AppendLine(" |");
        }

        bool isTruncated = requestIsTruncated || itemCount > snapshot.Count;
        if (isTruncated) {
            _ = sb.AppendLine();
            _ = sb.AppendLine(EscapeMarkdownText(options.ProjectionTruncationMarker));
        }

        return BoundDocument(sb, options, markerAlreadyEmitted: isTruncated);
    }

    private static RenderedMarkdown RenderStatusOverviewDocument(
        McpResourceDescriptor descriptor,
        ILogger? logger,
        IReadOnlyList<object> items,
        long totalCount,
        bool requestIsTruncated,
        IReadOnlyList<string>? suggestions,
        IReadOnlyList<McpCommandSuggestion>? suggestionPairs,
        FrontComposerMcpOptions options,
        CancellationToken cancellationToken)
    {
        var sb = new StringBuilder(capacity: 1024);
        _ = sb.Append("## ").AppendLine(EscapeMarkdownText(RedactSensitiveText(descriptor.Title)));
        _ = sb.AppendLine();
        _ = sb.Append("- Total: ").AppendLine(totalCount.ToString(CultureInfo.InvariantCulture));

        int itemCount = items.Count;
        if (itemCount == 0)
        {
            AppendEmptyState(sb, descriptor, suggestions, suggestionPairs, options);
            AppendTruncationMarkerIfNeeded(sb, options, requestIsTruncated);
            return BoundDocument(sb, options, markerAlreadyEmitted: requestIsTruncated);
        }

        // Search across all non-unsupported fields, not just the column-truncated subset, so a
        // status field at index >= MaxFieldsPerResource still drives the grouping.
        // R2-P11 / CD-Strategy-Filter: StatusOverview and Timeline filter unsupported fields out
        // of the field selection used to drive grouping/timestamp/title. Tables intentionally
        // surface unsupported columns as `(unsupported)` placeholders (CD-DN-1) so agents see
        // every input field; Status/Timeline pick fields by *purpose* (badge slot, datetime,
        // remaining-title), and an unsupported field cannot serve any of those purposes by
        // definition. The divergence is deliberate, not a silent drop.
        IReadOnlyList<McpParameterDescriptor> renderableFields = descriptor.Fields
            .Where(f => !f.IsUnsupported)
            .ToArray();
        McpParameterDescriptor? statusField = renderableFields.FirstOrDefault(f => f.BadgeMappings is { Count: > 0 })
            ?? renderableFields.FirstOrDefault(f => string.Equals(f.TypeName, "Enum", StringComparison.Ordinal));
        if (statusField is null) {
            FrontComposerMcpLog.StatusGroupingSkipped(logger);
            AppendTruncationMarkerIfNeeded(sb, options, requestIsTruncated);
            return BoundDocument(sb, options, markerAlreadyEmitted: requestIsTruncated);
        }

        // Aggregate by slot first, with a stable label per slot derived from the first member
        // observed. Two enum members mapped to the same slot collapse into a single group.
        ReadOnlyCollection<object> snapshot = CaptureRows(items, itemCount, cancellationToken);
        Dictionary<string, StatusGroup> groups = new(StringComparer.Ordinal);
        foreach (object item in snapshot) {
            cancellationToken.ThrowIfCancellationRequested();
            object? raw = ReadPropertyValue(item, statusField.Name);
            if (raw is null) {
                continue;
            }

            string member = raw is Enum e ? e.ToString() : raw.ToString() ?? string.Empty;
            string slot = ResolveStatusOverviewSlot(raw, member, statusField);
            string key = slot + "" + member;
            if (!groups.TryGetValue(key, out StatusGroup? group)) {
                string label = raw is Enum enumValue
                    ? ResolveEnumValueLabel(enumValue, member, statusField)
                    : TryGetConfiguredDisplayName(statusField, member, out string? configured)
                        ? configured
                        : Humanize(member);
                group = new StatusGroup(slot, RedactSensitiveText(label));
                groups.Add(key, group);
            }

            group.Count++;
        }

        // Severity order: Total has already been rendered. Then Danger, Warning, Success,
        // Info, Accent, Neutral, then unknown labels sorted ordinally by sanitized label.
        StatusGroup[] ordered = [.. groups.Values
            .OrderBy(g => SlotSeverityIndex(g.Slot))
            .ThenBy(g => g.Slot, StringComparer.Ordinal)
            .ThenBy(g => g.Label, StringComparer.Ordinal)];

        int cap = Math.Max(1, options.MaxProjectionStatusGroups);
        foreach (StatusGroup group in ordered.Take(cap)) {
            _ = sb.Append("- ")
                .Append(EscapeMarkdownText(group.Slot))
                .Append(": ")
                .Append(group.Count.ToString(CultureInfo.InvariantCulture))
                .Append(' ')
                .AppendLine(EscapeMarkdownText(group.Label));
        }

        bool isTruncated = requestIsTruncated || ordered.Length > cap;
        if (isTruncated) {
            _ = sb.AppendLine(EscapeMarkdownText(options.ProjectionTruncationMarker));
        }

        return BoundDocument(sb, options, markerAlreadyEmitted: isTruncated);
    }

    private static int SlotSeverityIndex(string slot)
        => slot switch {
            "Danger" => 0,
            "Warning" => 1,
            "Success" => 2,
            "Info" => 3,
            "Accent" => 4,
            "Neutral" => 5,
            _ => 6,
        };

    private static RenderedMarkdown RenderTimelineDocument(
        McpResourceDescriptor descriptor,
        IReadOnlyList<McpParameterDescriptor> fields,
        IReadOnlyList<object> items,
        long totalCount,
        bool requestIsTruncated,
        IReadOnlyList<string>? suggestions,
        IReadOnlyList<McpCommandSuggestion>? suggestionPairs,
        FrontComposerMcpOptions options,
        CancellationToken cancellationToken)
    {
        var sb = new StringBuilder(capacity: 2048);
        // R2-P1: Timeline title flows the same operator-supplied descriptor text as Table /
        // StatusOverview; redact before escaping so secrets pasted into Title cannot leak via
        // the timeline strategy.
        _ = sb.Append("## ").AppendLine(EscapeMarkdownText(RedactSensitiveText(descriptor.Title)));
        _ = sb.AppendLine();

        int itemCount = items.Count;
        if (itemCount == 0)
        {
            AppendEmptyState(sb, descriptor, suggestions, suggestionPairs, options);
            AppendTruncationMarkerIfNeeded(sb, options, requestIsTruncated);
            return BoundDocument(sb, options, markerAlreadyEmitted: requestIsTruncated);
        }

        // Search across all non-unsupported fields so a timestamp/status at index >=
        // MaxFieldsPerResource still drives timeline rendering.
        IReadOnlyList<McpParameterDescriptor> renderableFields = descriptor.Fields
            .Where(f => !f.IsUnsupported)
            .ToArray();
        McpParameterDescriptor? timestampField = renderableFields.FirstOrDefault(IsDateTimeField);
        McpParameterDescriptor? statusField = renderableFields.FirstOrDefault(f => f.BadgeMappings is { Count: > 0 })
            ?? renderableFields.FirstOrDefault(f => string.Equals(f.TypeName, "Enum", StringComparison.Ordinal));
        McpParameterDescriptor? titleField = renderableFields.FirstOrDefault(f => f != timestampField && f != statusField);
        int maxEntries = Math.Max(1, Math.Min(options.MaxRowsPerResource, options.MaxProjectionTimelineEntries));

        ReadOnlyCollection<object> snapshot = CaptureRows(items, itemCount, cancellationToken);
        TimelineEntry[] entries = [.. snapshot.Select((item, index) => new TimelineEntry(
                item,
                index,
                timestampField is null ? null : ReadDateTimeOffset(ReadPropertyValue(item, timestampField.Name)),
                ReadStableItemKey(item)))
            .OrderBy(e => e.Timestamp is null ? 1 : 0)
            .ThenByDescending(e => e.Timestamp)
            .ThenBy(e => e.ItemKey, StringComparer.Ordinal)
            .ThenBy(e => e.Ordinal)
            .Take(maxEntries)];

        foreach (TimelineEntry entry in entries) {
            cancellationToken.ThrowIfCancellationRequested();
            // DN-1: timeline timestamp uses ISO 8601 round-trip ('o') matching the cell format;
            // do not change agent-visible grammar without a binding decision.
            string timestamp = entry.Timestamp?.ToString("o", CultureInfo.InvariantCulture)
                ?? "No timestamp";
            string status = statusField is null ? string.Empty : FormatCell(ReadPropertyValue(entry.Item, statusField.Name), statusField, options);
            string title = titleField is null ? string.Empty : FormatCell(ReadPropertyValue(entry.Item, titleField.Name), titleField, options);

            _ = sb.Append("- ").Append(EscapeMarkdownText(timestamp)).Append(" - ");
            if (!string.IsNullOrWhiteSpace(status)) {
                _ = sb.Append(status).Append(". ");
            }

            _ = sb.AppendLine(title);
        }

        bool isTruncated = requestIsTruncated || itemCount > entries.Length;
        if (isTruncated) {
            _ = sb.AppendLine();
            _ = sb.AppendLine(EscapeMarkdownText(options.ProjectionTruncationMarker));
        }

        return BoundDocument(sb, options, markerAlreadyEmitted: isTruncated);
    }

    private static void AppendTruncationMarkerIfNeeded(StringBuilder sb, FrontComposerMcpOptions options, bool isTruncated) {
        if (!isTruncated) {
            return;
        }

        _ = sb.AppendLine();
        _ = sb.AppendLine(EscapeMarkdownText(options.ProjectionTruncationMarker));
    }

    private static object? ReadPropertyValue(object item, string name) {
        PropertyInfo? property = item.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public);
        return property?.GetValue(item);
    }

    private static void AppendEmptyState(
        StringBuilder sb,
        McpResourceDescriptor descriptor,
        IReadOnlyList<string>? suggestions,
        IReadOnlyList<McpCommandSuggestion>? suggestionPairs,
        FrontComposerMcpOptions options)
    {
        // Both labels follow the heading's sanitization path. A title used as a
        // fallback keeps its original casing so it can contain acronyms and proper names.
        string plural = string.IsNullOrWhiteSpace(descriptor.EntityPluralLabel)
            ? RedactSensitiveText(descriptor.Title)
            : RedactSensitiveText(descriptor.EntityPluralLabel).ToLowerInvariant();
        _ = sb.Append("No ").Append(EscapeMarkdownText(plural)).AppendLine(" found.");

        int max = Math.Max(0, options.MaxProjectionSuggestions);
        if (max == 0)
        {
            return;
        }

        // Drop link-shaped suggestions before emit per the Inert Untrusted Text Contract:
        // "Empty-state suggestions use visible descriptor labels only, max 5, no links".
        if (suggestionPairs is { Count: > 0 })
        {
            AppendStructuredSuggestions(sb, suggestionPairs, max);
            return;
        }

        IReadOnlyList<string> safeSuggestions = suggestions ?? [];
        if (safeSuggestions.Count == 0)
        {
            return;
        }

        int emitted = 0;
        foreach (string suggestion in safeSuggestions)
        {
            if (emitted >= max)
            {
                break;
            }

            if (LooksLikeLinkOrCommand(suggestion))
            {
                continue;
            }

            if (emitted == 0)
            {
                _ = sb.AppendLine();
            }

            _ = sb.Append("- ").AppendLine(EscapeMarkdownText(RedactSensitiveText(suggestion)));
            emitted++;
        }
    }

    private static void AppendStructuredSuggestions(
        StringBuilder sb,
        IReadOnlyList<McpCommandSuggestion> suggestionPairs,
        int max)
    {
        int emitted = 0;
        foreach (McpCommandSuggestion suggestion in suggestionPairs)
        {
            if (emitted >= max)
            {
                break;
            }

            if (suggestion is null)
            {
                continue;
            }

            string protocolName = suggestion.ProtocolName?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(protocolName) || LooksLikeLinkOrCommand(protocolName))
            {
                continue;
            }

            string title = suggestion.Title?.Trim() ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(title) && LooksLikeLinkOrCommand(title))
            {
                continue;
            }

            string redactedProtocolName = RedactSensitiveText(protocolName);
            string formattedProtocolName = IsSafeProtocolIdentifier(redactedProtocolName)
                ? redactedProtocolName
                : EscapeMarkdownText(redactedProtocolName);
            if (string.IsNullOrWhiteSpace(formattedProtocolName))
            {
                continue;
            }

            if (emitted == 0)
            {
                _ = sb.AppendLine();
            }

            if (string.IsNullOrWhiteSpace(title) || string.Equals(title, protocolName, StringComparison.Ordinal))
            {
                _ = sb.Append("- ").AppendLine(formattedProtocolName);
                emitted++;
                continue;
            }

            string safeTitle = EscapeMarkdownText(RedactSensitiveText(title));
            if (string.IsNullOrWhiteSpace(safeTitle))
            {
                _ = sb.Append("- ").AppendLine(formattedProtocolName);
            }
            else
            {
                _ = sb.Append("- ").Append(safeTitle).Append(" (").Append(formattedProtocolName).AppendLine(")");
            }

            emitted++;
        }
    }

    private static bool IsSafeProtocolIdentifier(string value)
    {
        if (string.IsNullOrEmpty(value)
            || !IsAsciiLetterOrDigit(value[0])
            || !IsAsciiLetterOrDigit(value[^1]))
        {
            return false;
        }

        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            if (IsAsciiLetterOrDigit(c) || c is '.' or '-')
            {
                continue;
            }

            if (c == '_')
            {
                // Keep intraword underscores unescaped so snake_case protocol identifiers remain
                // verbatim-invocable, while escaping boundary/punctuation-adjacent underscores that
                // CommonMark/GFM could parse as emphasis delimiters.
                bool leftValid = i > 0 && (IsAsciiLetterOrDigit(value[i - 1]) || value[i - 1] == '_');
                bool rightValid = i + 1 < value.Length && (IsAsciiLetterOrDigit(value[i + 1]) || value[i + 1] == '_');
                if (leftValid && rightValid)
                {
                    continue;
                }
            }

            return false;
        }

        return true;
    }

    private static bool IsAsciiLetterOrDigit(char c)
        => c is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or (>= '0' and <= '9');

    private static bool LooksLikeLinkOrCommand(string value) {
        if (string.IsNullOrWhiteSpace(value)) {
            return true;
        }

        // Reject Markdown link/image/reference syntax, autolinks, schemes, and slash-style
        // command payloads (anywhere in the suggestion text). Visible descriptor labels
        // never contain these constructs.
        ReadOnlySpan<char> trimmed = value.AsSpan().Trim();
        if (trimmed.IndexOfAny(LinkOrCommandChars) >= 0) {
            return true;
        }

        if (trimmed.IndexOf("://", StringComparison.Ordinal) >= 0) {
            return true;
        }

        for (int i = 0; i < trimmed.Length; i++) {
            if (trimmed[i] != '/') {
                continue;
            }

            // Bidi controls do not interrupt the start-of-label or whitespace boundary.
            int previous = i - 1;
            while (previous >= 0 && McpUnicodeSafety.IsBidirectionalControl(trimmed[previous])) {
                previous--;
            }

            if (previous < 0
                || (IsSuggestionWhitespace(trimmed[previous]) && i + 1 < trimmed.Length && !char.IsWhiteSpace(trimmed[i + 1]))) {
                return true;
            }
        }

        return false;
    }

    private static bool IsSuggestionWhitespace(char character)
        => char.IsWhiteSpace(character) || char.IsControl(character) || character == '\uFEFF';

    private static bool IsDateTimeField(McpParameterDescriptor field)
        => field.TypeName is "DateTime" or "DateTimeOffset" or "DateOnly";

    private static DateTimeOffset? ReadDateTimeOffset(object? value) {
        // Wrap conversions: new DateTimeOffset(DateTime.MinValue) throws on positive-offset
        // hosts; we degrade per-row to "No timestamp" rather than failing the whole render.
        // P-16: DateTimeKind.Unspecified is not silently treated as UTC (which would shift
        // local-time-stored values backwards by the host offset). We degrade the row to
        // "No timestamp" so timeline ordering is not poisoned by an arbitrary kind assumption.
        try {
            return value switch {
                null => null,
                DateTimeOffset dto => dto,
                DateTime { Kind: DateTimeKind.Unspecified } => null,
                DateTime dt => new DateTimeOffset(dt.ToUniversalTime(), TimeSpan.Zero),
                DateOnly d => new DateTimeOffset(d.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)),
                _ => null,
            };
        }
        catch (ArgumentOutOfRangeException) {
            return null;
        }
    }

    private static string FormatCell(object? value, McpParameterDescriptor field, FrontComposerMcpOptions options) {
        if (field.IsUnsupported) {
            return UnsupportedPlaceholder;
        }

        if (value is null) {
            return "-";
        }

        // DN-1: Story 8-4 happy-path Markdown grammar — bool true/false, ISO 8601 dates with
        // round-trip 'o' format, no empty-string substitution. Story 8-5 corpus depends on this
        // baseline; do not change agent-visible grammar without a P0 security justification and
        // a binding decision.
        string text = value switch {
            DateTime dt => dt.ToString("o", CultureInfo.InvariantCulture),
            DateTimeOffset dto => dto.ToString("o", CultureInfo.InvariantCulture),
            DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            TimeOnly t => t.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
            bool b => b ? "true" : "false",
            Enum e => FormatEnum(e, field),
            string s => s,
            IEnumerable enumerable and not string => FormatEnumerable(enumerable),
            IFormattable formattable => FormatFormattable(formattable, field),
            _ => value.ToString() ?? string.Empty,
        };

        return EscapeMarkdownText(TrimCell(RedactSensitiveText(text), Math.Max(4, options.MaxProjectionCellCharacters)));
    }

    private static string FormatFormattable(IFormattable value, McpParameterDescriptor field) {
        string? format = string.Equals(field.DisplayFormat, "Currency", StringComparison.Ordinal)
            ? "C"
            : null;
        return value.ToString(format, CultureInfo.InvariantCulture) ?? string.Empty;
    }

    // R2-P8: precompiled non-backtracking regexes for redaction. NonBacktracking guarantees
    // linear-time matching against adversary-supplied descriptor titles, suggestions, and cell
    // content; the previous instance-per-call Regex.Replace had no MatchTimeout and used the
    // default backtracking engine, which is theoretically wedge-able with crafted dotted input.
    private static readonly Regex SecretAssignmentRegex = new(
        @"\b(api[_-]?key|client[_-]?secret|authorization|password|pwd|secret|token|connection[_-]?string)\s*[:=]\s*\S+",
        RegexOptions.IgnoreCase | RegexOptions.NonBacktracking | RegexOptions.CultureInvariant);
    // P-15: anchor on `\s` (not eaten by the token char class) so "Bearer auth. Then..." does
    // not consume the trailing period or following identifiers; previous regex included `.`
    // in the token class and over-redacted dotted prose.
    private static readonly Regex BearerTokenRegex = new(
        @"\bbearer\s+[A-Za-z0-9_\-]+(?:\.[A-Za-z0-9_\-]+)*",
        RegexOptions.IgnoreCase | RegexOptions.NonBacktracking | RegexOptions.CultureInvariant);
    private static readonly Regex JwtFragmentRegex = new(
        @"\beyJ[A-Za-z0-9_\-]+\.[A-Za-z0-9_\-]+(?:\.[A-Za-z0-9_\-]+)?",
        RegexOptions.NonBacktracking | RegexOptions.CultureInvariant);

    private static string RedactSensitiveText(string text) {
        if (string.IsNullOrEmpty(text)) {
            return string.Empty;
        }

        string redacted = SecretAssignmentRegex.Replace(text, "$1=[redacted]");
        redacted = BearerTokenRegex.Replace(redacted, "Bearer [redacted]");
        redacted = JwtFragmentRegex.Replace(redacted, "[redacted]");
        return redacted;
    }

    private static bool IsFlagsEnum(Enum value)
        => value.GetType().IsDefined(typeof(FlagsAttribute), inherit: false);

    private static bool TryResolveBadgeSlot(
        McpParameterDescriptor field,
        string memberName,
        [NotNullWhen(true)] out string? slot)
    {
        if (field.BadgeMappings is not null
            && field.BadgeMappings.TryGetValue(memberName, out string? mapped)
            && IsSemanticBadgeSlot(mapped))
        {
            slot = mapped;
            return true;
        }

        slot = null;
        return false;
    }

    private static string ResolveStatusOverviewSlot(object raw, string member, McpParameterDescriptor statusField)
    {
        if (TryResolveBadgeSlot(statusField, member, out string? exactSlot))
        {
            return exactSlot;
        }

        // For [Flags] enums with multiple active flags, resolve the highest-severity semantic badge
        // slot across the individual flags so each item contributes exactly once to group counts
        // (preserving count consistency with Total) while never demoting a high-severity flag to Neutral.
        if (raw is Enum enumValue && IsFlagsEnum(enumValue) && member.Contains(',', StringComparison.Ordinal))
        {
            string[] flags = member.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            string? highestSeveritySlot = null;
            int bestSeverity = int.MaxValue;
            foreach (string flag in flags)
            {
                if (TryResolveBadgeSlot(statusField, flag, out string? flagSlot))
                {
                    int severity = SlotSeverityIndex(flagSlot);
                    if (severity < bestSeverity)
                    {
                        bestSeverity = severity;
                        highestSeveritySlot = flagSlot;
                    }
                }
            }

            if (highestSeveritySlot is not null)
            {
                return highestSeveritySlot;
            }
        }

        return "Neutral";
    }

    private static readonly ConcurrentDictionary<Type, IReadOnlyDictionary<string, DisplayAttribute>> EnumDisplayAttributesCache = new();

    private static IReadOnlyDictionary<string, DisplayAttribute> GetEnumDisplayAttributes(Type enumType)
        => EnumDisplayAttributesCache.GetOrAdd(enumType, static type =>
        {
            FieldInfo[] fields = type.GetFields(BindingFlags.Public | BindingFlags.Static);
            Dictionary<string, DisplayAttribute>? map = null;
            foreach (FieldInfo fieldInfo in fields)
            {
                DisplayAttribute? attribute = fieldInfo.GetCustomAttribute<DisplayAttribute>(inherit: false);
                if (attribute is not null)
                {
                    map ??= new Dictionary<string, DisplayAttribute>(StringComparer.Ordinal);
                    _ = map.TryAdd(fieldInfo.Name, attribute);
                }
            }

            return map is null
                ? ReadOnlyDictionary<string, DisplayAttribute>.Empty
                : map;
        });

    private static bool TryGetConfiguredDisplayName(
        McpParameterDescriptor field,
        string memberName,
        [NotNullWhen(true)] out string? displayName)
    {
        if (field.EnumDisplayNames is not null
            && field.EnumDisplayNames.TryGetValue(memberName, out string? candidate)
            && !string.IsNullOrWhiteSpace(candidate))
        {
            displayName = candidate.Trim();
            return true;
        }

        displayName = null;
        return false;
    }

    private static bool TryResolveRuntimeDisplayName(
        Type enumType,
        string memberName,
        [NotNullWhen(true)] out string? displayName)
    {
        IReadOnlyDictionary<string, DisplayAttribute> attributes = GetEnumDisplayAttributes(enumType);
        if (attributes.TryGetValue(memberName, out DisplayAttribute? attribute))
        {
            string? resolved;
            try
            {
                resolved = attribute.GetName();
            }
            catch (TargetInvocationException tie) when (tie.InnerException is OperationCanceledException)
            {
                throw tie.InnerException;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (ex is InvalidOperationException
                or MissingManifestResourceException
                or TargetInvocationException
                or TypeLoadException
                or NotSupportedException)
            {
                resolved = null;
            }

            if (!string.IsNullOrWhiteSpace(resolved))
            {
                displayName = resolved.Trim();
                return true;
            }
        }

        displayName = null;
        return false;
    }

    private static string ResolveEnumMemberLabel(Type enumType, string memberName, McpParameterDescriptor field)
    {
        if (TryGetConfiguredDisplayName(field, memberName, out string? configured))
        {
            return configured;
        }

        if (TryResolveRuntimeDisplayName(enumType, memberName, out string? runtimeDisplayName))
        {
            return runtimeDisplayName;
        }

        return Humanize(memberName);
    }

    private static string ResolveEnumValueLabel(Enum value, string memberText, McpParameterDescriptor field)
    {
        if (TryGetConfiguredDisplayName(field, memberText, out string? configured))
        {
            return configured;
        }

        Type enumType = value.GetType();
        if (IsFlagsEnum(value) && memberText.Contains(',', StringComparison.Ordinal))
        {
            string[] members = memberText.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            return string.Join(", ", members.Select(member => ResolveEnumMemberLabel(enumType, member, field)));
        }

        return ResolveEnumMemberLabel(enumType, memberText, field);
    }

    private static string FormatEnumMember(Type enumType, string memberName, McpParameterDescriptor field)
    {
        string label = ResolveEnumMemberLabel(enumType, memberName, field);
        return TryResolveBadgeSlot(field, memberName, out string? slot)
            ? slot + ": " + label
            : label;
    }

    private static string FormatEnum(Enum value, McpParameterDescriptor field)
    {
        string name = value.ToString();
        if (TryResolveBadgeSlot(field, name, out string? exactSlot))
        {
            return exactSlot + ": " + ResolveEnumValueLabel(value, name, field);
        }

        if (IsFlagsEnum(value) && name.Contains(',', StringComparison.Ordinal))
        {
            Type enumType = value.GetType();
            string[] members = name.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            return string.Join(", ", members.Select(member => FormatEnumMember(enumType, member, field)));
        }

        return ResolveEnumMemberLabel(value.GetType(), name, field);
    }

    private static string FormatEnumerable(IEnumerable enumerable) {
        // Per the canonical formatting matrix, arrays/objects render as the unsupported
        // placeholder unless SourceTools provides a scalar safe value. We do not serialize
        // raw collection content into Markdown cells.
        _ = enumerable;
        return UnsupportedPlaceholder;
    }

    private const string UnsupportedPlaceholder = "(unsupported)";

    // P-27: only block characters that survive escaping as link/code constructs after
    // EscapeMarkdownText neutralizes `[`, `]`, `!`, `<`, `>`, and `\` (leaving standalone
    // `(` and `)` unescaped because they cannot form Markdown links or images without
    // unescaped brackets). Backticks remain in the shape filter because consecutive
    // backticks form code fences even with per-char escape. The caller still drops `://`
    // URLs and slash-style commands explicitly below.
    private static readonly System.Buffers.SearchValues<char> LinkOrCommandChars =
        System.Buffers.SearchValues.Create("`");

    private static string Humanize(string value) {
        if (string.IsNullOrWhiteSpace(value)) {
            return value;
        }

        var sb = new StringBuilder(value.Length + 8);
        bool prevIsLetterOrDigit = false;
        int uppercaseRunLength = 0;
        int i = 0;
        while (i < value.Length) {
            int codePoint;
            int width;
            if (char.IsHighSurrogate(value[i]) && i + 1 < value.Length && char.IsLowSurrogate(value[i + 1])) {
                codePoint = char.ConvertToUtf32(value[i], value[i + 1]);
                width = 2;
            }
            else {
                codePoint = value[i];
                width = 1;
            }

            // P-7: Rune.TryCreate so an unpaired surrogate or invalid code point degrades to
            // non-letter rather than throwing ArgumentOutOfRangeException out of the renderer
            // and collapsing the whole document to DownstreamFailed.
            bool isValidRune = Rune.TryCreate(codePoint, out Rune rune);

            bool isUpper = isValidRune && Rune.IsUpper(rune);
            int nextIndex = i + width;
            // Keep uppercase runs intact. Split before the final capital when it starts
            // a word after at least two capitals (IDFraud), while retaining plurals (OrderIDs).
            bool startsWordAfterAcronym = isUpper && uppercaseRunLength >= 2 && nextIndex < value.Length
                && Rune.TryGetRuneAt(value, nextIndex, out Rune nextRune)
                && Rune.IsLower(nextRune)
                && !IsAcronymPluralSuffix(value, nextIndex);
            if (isUpper && prevIsLetterOrDigit && (uppercaseRunLength == 0 || startsWordAfterAcronym)) {
                _ = sb.Append(' ');
            }

            _ = sb.Append(value, i, width);
            prevIsLetterOrDigit = isValidRune && Rune.IsLetterOrDigit(rune);
            uppercaseRunLength = isUpper ? (startsWordAfterAcronym ? 1 : uppercaseRunLength + 1) : 0;
            i = nextIndex;
        }

        return sb.ToString();
    }

    private static bool IsAcronymPluralSuffix(string value, int index)
        => value[index] == 's'
            && (index + 1 == value.Length
                || !Rune.TryGetRuneAt(value, index + 1, out Rune afterSuffix)
                || !Rune.IsLower(afterSuffix));

    private static bool IsSemanticBadgeSlot(string value)
        => value is "Neutral" or "Info" or "Success" or "Warning" or "Danger" or "Accent";

    private sealed class StatusGroup(string slot, string label) {
        public string Slot { get; } = slot;

        public string Label { get; } = label;

        public int Count { get; set; }
    }

    private sealed record TimelineEntry(object Item, int Ordinal, DateTimeOffset? Timestamp, string ItemKey);

    private static readonly string[] StableKeyPropertyNames = ["Id", "Key", "Name"];

    private static string ReadStableItemKey(object item) {
        Type type = item.GetType();
        foreach (string property in StableKeyPropertyNames) {
            // P-6: ORM proxies and lazy properties can throw from a getter; treat any throw as
            // "no stable key" rather than collapsing the whole timeline render to DownstreamFailed.
            // R2-P7: do NOT swallow OperationCanceledException — it must propagate to the outer
            // cancellation handler so a cancelled render returns Canceled instead of silently
            // continuing to the next property and then mis-classifying as DownstreamFailed.
            object? value;
            try {
                value = type.GetProperty(property, BindingFlags.Instance | BindingFlags.Public)?.GetValue(item);
            }
            catch (TargetInvocationException tie) when (tie.InnerException is OperationCanceledException) {
                throw tie.InnerException;
            }
            catch (TargetInvocationException) {
                continue;
            }
            catch (OperationCanceledException) {
                throw;
            }
            catch (Exception) {
                continue;
            }

            if (value is null) {
                continue;
            }

            string? text = value.ToString();
            if (!string.IsNullOrWhiteSpace(text)) {
                return text;
            }
        }

        return string.Empty;
    }

    private static ReadOnlyCollection<object> CaptureRows(
        IReadOnlyList<object> source,
        int count,
        CancellationToken cancellationToken) {
        // Snapshot membership and order before invoking any adopter-owned row getters.
        // Row objects remain the adopter's objects. A failed copy stays inside Render's safe failure boundary.
        object[] snapshot = new object[count];
        for (int i = 0; i < snapshot.Length; i++) {
            cancellationToken.ThrowIfCancellationRequested();
            snapshot[i] = source[i];
        }

        return Array.AsReadOnly(snapshot);
    }

    private static string TrimCell(string text, int maxLength) {
        if (text.Length <= maxLength) {
            return text;
        }

        // Cut on a Rune boundary so a non-BMP code point (astral-plane emoji, surrogate pair)
        // is never split, which would otherwise produce invalid UTF-16 / malformed UTF-8.
        int budget = Math.Max(0, maxLength - 3);
        if (budget == 0) {
            return "...";
        }

        if (budget < text.Length
            && char.IsHighSurrogate(text[budget - 1])
            && char.IsLowSurrogate(text[budget])) {
            budget--;
        }

        return text[..budget] + "...";
    }

    private static RenderedMarkdown BoundDocument(StringBuilder sb, FrontComposerMcpOptions options, bool markerAlreadyEmitted) {
        int max = Math.Max(1, options.MaxProjectionMarkdownCharacters);
        if (sb.Length <= max) {
            return new RenderedMarkdown(sb.ToString(), markerAlreadyEmitted);
        }

        string marker = EscapeMarkdownText(options.ProjectionTruncationMarker);
        int newlineLength = Environment.NewLine.Length;
        int budget = max - marker.Length - newlineLength;
        if (budget <= 0) {
            // Marker alone would exceed the bound; surface this as a sanitized failure rather than
            // returning a string longer than the configured cap.
            throw new FrontComposerMcpException(FrontComposerMcpFailureCategory.ResponseTooLarge);
        }

        // Cut on the last newline within the budget to keep table rows intact. Any
        // marker previously appended to the overflowing document lies beyond this cut.
        string buffered = sb.ToString();
        int cut = buffered.LastIndexOf('\n', budget - 1);
        if (cut >= 0) {
            return new RenderedMarkdown(buffered[..(cut + 1)] + marker + Environment.NewLine, true);
        }

        // Keep the long-heading fallback on a rune boundary and budget a separator
        // before the complete marker. Add the final newline only when it fits.
        int prefixLength = budget;
        char previous = buffered[prefixLength - 1];
        char next = buffered[prefixLength];
        if ((char.IsHighSurrogate(previous) && char.IsLowSurrogate(next)) || (previous == '\r' && next == '\n')) {
            prefixLength--;
        }

        string separator = prefixLength == 0 ? string.Empty : Environment.NewLine;
        string result = buffered[..prefixLength] + separator + marker;
        if (max - result.Length >= newlineLength) {
            result += Environment.NewLine;
        }

        return new RenderedMarkdown(result, true);
    }

    internal static string EscapeMarkdownText(string value) {
        if (string.IsNullOrEmpty(value)) {
            return string.Empty;
        }

        var sb = new StringBuilder(value.Length);
        foreach (char c in value) {
            switch (c) {
                case '\\':
                    _ = sb.Append("\\\\");
                    break;
                case '|':
                    _ = sb.Append("\\|");
                    break;
                case '`':
                    _ = sb.Append("\\`");
                    break;
                case '*':
                    _ = sb.Append("\\*");
                    break;
                case '_':
                    _ = sb.Append("\\_");
                    break;
                case '[':
                    _ = sb.Append("\\[");
                    break;
                case ']':
                    _ = sb.Append("\\]");
                    break;
                case '<':
                    _ = sb.Append("\\<");
                    break;
                case '>':
                    _ = sb.Append("\\>");
                    break;
                case '#':
                    _ = sb.Append("\\#");
                    break;
                case '!':
                    _ = sb.Append("\\!");
                    break;
                case '\r':
                case '\n':
                case '\t':
                    _ = sb.Append(' ');
                    break;
                default:
                    if (char.IsControl(c) || c == '\uFEFF') {
                        _ = sb.Append(' ');
                    }
                    else {
                        _ = sb.Append(c);
                    }

                    break;
            }
        }

        // The per-character escape above already neutralizes GFM task-list markers (`[` → `\[`,
        // `]` → `\]`), Markdown links/images, autolinks, fenced code, and HTML. Parentheses
        // `(` and `)` are intentionally left unescaped: in CommonMark/GFM they cannot form inline
        // links or images without unescaped brackets, and avoiding unconditional escaping removes
        // noisy `\(` / `\)` sequences from ordinary prose such as `(USD)` or `(unsupported)`.
        return sb.ToString();
    }

    private sealed record RenderedMarkdown(string Text, bool IsTruncated);
}
