import type { Page } from '@playwright/test';
import {
  formatFooterCopyright,
  normalizeVisualBaselineFooterCopyright,
} from '../scripts/visual-baseline-footer.mjs';

/**
 * Verifies the live shell footer renders the current server-host calendar year, then pins
 * only that 4-digit year to the committed visual baseline year (`2026`) before screenshot
 * comparison so visual baselines remain deterministic across calendar years without masking
 * footer chrome, contrast, or layout.
 */
export async function pinFooterCopyrightYearForVisualBaseline(
  page: Page,
  expectedLiveYear: string = String(new Date().getFullYear()),
): Promise<void> {
  const expectedLiveText = formatFooterCopyright(expectedLiveYear);

  const footer = page.locator('.fc-shell-root [area="footer"], .fc-shell-root footer').first();
  await footer.waitFor({ state: 'visible' });

  const targetHandle = await footer.evaluateHandle((footerRoot, expected) => {
    const walker = document.createTreeWalker(footerRoot, NodeFilter.SHOW_TEXT);
    const matchingNodes: Text[] = [];
    let current = walker.nextNode();
    while (current !== null) {
      if (current instanceof Text && current.nodeValue?.trim() === expected) {
        matchingNodes.push(current);
      }

      current = walker.nextNode();
    }

    if (matchingNodes.length !== 1) {
      throw new Error(
        `Expected exactly 1 footer copyright text node matching "${expected}" before visual capture, found ${matchingNodes.length} (footer text: ${JSON.stringify(footerRoot.textContent?.trim() ?? '')}).`,
      );
    }

    return matchingNodes[0];
  }, expectedLiveText);

  try {
    const raw = await targetHandle.evaluate((node) => node.nodeValue ?? '');
    const normalized = normalizeVisualBaselineFooterCopyright(raw, expectedLiveYear);
    if (normalized !== raw) {
      await targetHandle.evaluate((node, nextValue) => {
        node.nodeValue = nextValue;
      }, normalized);
    }
  } finally {
    await targetHandle.dispose();
  }
}
