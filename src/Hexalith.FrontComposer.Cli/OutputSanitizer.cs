using System.Globalization;
using System.Text;

namespace Hexalith.FrontComposer.Cli;

public static class OutputSanitizer {
    /// <summary>Escapes multiline output and bounds the result, including any truncation marker.</summary>
    /// <param name="value">The original multiline text.</param>
    /// <param name="maxLength">The maximum number of UTF-16 code units to return.</param>
    /// <returns>A bounded preview of the original text.</returns>
    public static string SanitizeMultiLine(string? value, int maxLength = 8_000) {
        if (string.IsNullOrEmpty(value) || maxLength <= 0) {
            return string.Empty;
        }

        StringBuilder builder = new(Math.Min(value.Length, maxLength));
        int inputLength = 0;
        while (inputLength < value.Length) {
            char character = value[inputLength];
            int inputWidth = char.IsSurrogatePair(value, inputLength) ? 2 : 1;
            int outputWidth = MultiLineWidth(character) + inputWidth - 1;
            if (outputWidth > maxLength - builder.Length) {
                break;
            }

            if (outputWidth == 6) {
                _ = builder.Append("\\u").Append(((int)character).ToString("X4", CultureInfo.InvariantCulture));
            }
            else {
                _ = builder.Append(value, inputLength, inputWidth);
            }

            inputLength += inputWidth;
        }

        if (inputLength < value.Length) {
            AppendTruncationMarker(builder, value, inputLength, maxLength);
        }

        return builder.ToString();
    }

    private static void AppendTruncationMarker(StringBuilder builder, string value, int inputLength, int maxLength) {
        int outputLength = builder.Length;
        while (true) {
            string marker = FormattableString.Invariant($" [truncated:{value.Length - inputLength}]");
            if (marker.Length > maxLength) {
                return;
            }

            if (marker.Length <= maxLength - outputLength) {
                builder.Length = outputLength;
                _ = builder.Append(marker);
                return;
            }

            // Shorten the preview on the same token boundaries used when escaping.
            outputLength -= MultiLineWidth(value[--inputLength]);
            if (inputLength > 0 && char.IsSurrogatePair(value, inputLength - 1)) {
                inputLength--;
                outputLength--;
            }
        }
    }

    private static int MultiLineWidth(char character)
        => character is '\r' or '\n' or '\t' ? 1 : character is < ' ' or '\u007f' ? 6 : 1;

    /// <summary>Escapes single-line output and limits the preview before any truncation marker.</summary>
    /// <param name="value">The original text.</param>
    /// <param name="maxLength">The maximum number of UTF-16 code units before the marker.</param>
    /// <returns>A single-line preview of the original text.</returns>
    public static string Sanitize(string? value, int maxLength = 240)
        => Sanitize(value, maxLength, diffHeader: false);

    /// <summary>Escapes a file label before the complete diff preview is bounded.</summary>
    /// <param name="value">The project-relative path to display.</param>
    /// <returns>A label with backslashes, controls, and line separators escaped.</returns>
    internal static string SanitizeDiffHeader(string value)
        => Sanitize(value, int.MaxValue, diffHeader: true);

    private static string Sanitize(string? value, int maxLength, bool diffHeader) {
        if (string.IsNullOrEmpty(value)) {
            return string.Empty;
        }

        StringBuilder builder = new(Math.Min(value.Length, maxLength) + 32);
        int emittedChars = 0;
        int processedInputChars = 0;
        foreach (char ch in value) {
            string replacement = ch switch {
                '\r' => "\\r",
                '\n' => "\\n",
                '\t' => "\\t",
                '\\' when diffHeader => "\\\\",
                _ when ch is < ' ' or '\u007f' || (diffHeader && IsDiffHeaderControl(ch))
                    => "\\u" + ((int)ch).ToString("X4", CultureInfo.InvariantCulture),
                _ => ch.ToString(),
            };

            if (emittedChars + replacement.Length > maxLength) {
                break;
            }

            _ = builder.Append(replacement);
            emittedChars += replacement.Length;
            processedInputChars++;
        }

        if (processedInputChars < value.Length) {
            _ = builder.Append(" [truncated:");
            _ = builder.Append((value.Length - processedInputChars).ToString(System.Globalization.CultureInfo.InvariantCulture));
            _ = builder.Append(']');
        }

        return builder.ToString();
    }

    // Unicode line separators and Bidi_Control marks, embeddings, overrides, and isolates.
    private static bool IsDiffHeaderControl(char character)
        => char.IsControl(character)
            || character is '\u2028' or '\u2029' or '\u061C' or '\u200E' or '\u200F'
                or >= '\u202A' and <= '\u202E' or >= '\u2066' and <= '\u2069';
}
