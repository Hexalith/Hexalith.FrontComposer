export const VISUAL_BASELINE_COPYRIGHT_YEAR = '2026';

const FOUR_DIGIT_YEAR = /^\d{4}$/u;

export function formatFooterCopyright(year) {
  if (typeof year !== 'string' || !FOUR_DIGIT_YEAR.test(year)) {
    throw new Error(`Expected a four-digit ASCII copyright year, got ${JSON.stringify(year)}.`);
  }

  return `Hexalith FrontComposer \u00a9 ${year}`;
}

export function normalizeVisualBaselineFooterCopyright(
  text,
  expectedLiveYear,
  baselineYear = VISUAL_BASELINE_COPYRIGHT_YEAR,
) {
  if (typeof text !== 'string') {
    throw new Error(`Expected footer copyright text string, got ${typeof text}.`);
  }

  const expectedLiveText = formatFooterCopyright(expectedLiveYear);
  const baselineText = formatFooterCopyright(baselineYear);
  const trimmed = text.trim();
  if (trimmed !== expectedLiveText) {
    throw new Error(
      `Expected live shell footer copyright "${expectedLiveText}" before visual baseline capture, got ${JSON.stringify(trimmed)}.`,
    );
  }

  const leadingLength = text.indexOf(trimmed);
  const leading = text.slice(0, leadingLength);
  const trailing = text.slice(leadingLength + trimmed.length);
  return `${leading}${baselineText}${trailing}`;
}
