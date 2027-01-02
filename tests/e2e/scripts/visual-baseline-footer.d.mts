/** Pinned calendar year rendered in committed visual baseline snapshots. */
export const VISUAL_BASELINE_COPYRIGHT_YEAR: string;

/** Formats the shell's default copyright text for an exact 4-digit ASCII year. */
export function formatFooterCopyright(year: string): string;

/**
 * Verifies that the rendered footer displays the expected live copyright year,
 * then returns the text normalized to the pinned baseline year while preserving
 * surrounding whitespace.
 */
export function normalizeVisualBaselineFooterCopyright(
  text: string,
  expectedLiveYear: string,
  baselineYear?: string,
): string;
