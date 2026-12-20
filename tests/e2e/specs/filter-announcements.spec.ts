import { expect, test } from '../fixtures/index.js';
import { liveRegion, observeLiveWrites, observeStatus } from '../helpers/announcement-observers.js';

const scenarioPath = '/__frontcomposer/specimens/type?generatedGrid=true&accessibilityScenarios=true&density=compact';

for (const viewport of [
  { name: '100%', width: 1280, height: 900 },
  { name: '400%', width: 320, height: 225 },
]) {
  test.describe(`Story 17.28: AM-27 and AM-22 filter announcements (${viewport.name})`, () => {
    test(`specimen capped -> no-match filter holds >= 3s with single polite AM-27, keyboard reset and reapply`, async ({ page }) => {
      test.setTimeout(60_000);
      await page.setViewportSize({ width: viewport.width, height: viewport.height });
      await page.goto(scenarioPath);
      await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();

      const grid = page.getByTestId('fc-generated-counter-grid');
      const gridHost = grid.locator('[data-fc-datagrid]');
      await expect(gridHost).toBeVisible();

      const { status, messages, waitFromMessage } = await observeStatus(grid);
      const liveWrites = await observeLiveWrites(grid);

      // Start held page -> AM-08 slow query -> complete capped -> AM-09 cap.
      await page.getByTestId('fc-ae-page-start').click();
      await expect(status).toHaveText('This is taking longer than expected.', { timeout: 6_000 });
      await page.getByTestId('fc-ae-page-cap').click();
      await expect(status).toHaveText('Showing the first 10000 items. Refine filters to narrow the result.');

      const settledBefore = Number(await gridHost.getAttribute('data-fc-filter-settled') ?? '0');

      // Apply no-match filter -> AM-27 once through persistent single polite status owner.
      await page.getByTestId('fc-ae-filter-empty').click();
      await expect.poll(async () => Number(await gridHost.getAttribute('data-fc-filter-settled') ?? '0'))
        .toBeGreaterThan(settledBefore);

      const am27 = 'No counters match these filters.';
      await expect(status).toHaveText(am27);
      const emptyState = grid.getByTestId('fc-filter-empty-state');
      await expect(emptyState).toBeVisible();
      await expect(emptyState).toHaveAttribute('role', 'group');
      await expect(emptyState).toContainText('10000');
      await expect(emptyState).not.toContainText('all 0');
      await expect(grid.locator(liveRegion)).toHaveCount(1);

      // Hold >= 3 s from AM-27 write before reset and prove zero competing reset/count live writes.
      await waitFromMessage(am27, 3_100);
      expect((await messages()).filter(text => text === am27)).toEqual([am27]);
      expect((await liveWrites()).filter(text => /all 0|Reset filters/i.test(text))).toEqual([]);

      // Keyboard reset restores rows and logical focus (never drops to body/h1).
      const resetButton = emptyState.getByTestId('fc-filter-reset');
      await resetButton.focus();
      await expect(resetButton).toBeFocused();
      await page.keyboard.press('Enter');
      await expect(emptyState).toHaveCount(0);
      await expect(grid.locator('tbody tr.fluent-data-grid-row').first()).toBeVisible();
      await expect.poll(() => page.evaluate(() => {
        const active = document.activeElement;
        return Boolean(active && active.tagName !== 'BODY' && active.closest('[data-testid="fc-generated-counter-grid"]'));
      })).toBe(true);

      // Reapplying no-match filter announces AM-27 once more.
      const settledAfterReset = Number(await gridHost.getAttribute('data-fc-filter-settled') ?? '0');
      await page.getByTestId('fc-ae-filter-empty').click();
      await expect.poll(async () => Number(await gridHost.getAttribute('data-fc-filter-settled') ?? '0'))
        .toBeGreaterThan(settledAfterReset);
      await expect(status).toHaveText(am27);
      expect((await messages()).filter(text => text === am27)).toEqual([am27, am27]);
    });

    test(`specimen no-match filter without prior unfiltered total omits unsupported zero-count claim`, async ({ page }) => {
      await page.setViewportSize({ width: viewport.width, height: viewport.height });
      await page.goto(scenarioPath);
      await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();

      const grid = page.getByTestId('fc-generated-counter-grid');
      const { status, messages } = await observeStatus(grid);

      await page.getByTestId('fc-ae-filter-empty').click();
      const am27 = 'No counters match these filters.';
      await expect(status).toHaveText(am27);
      const emptyState = grid.getByTestId('fc-filter-empty-state');
      await expect(emptyState).toBeVisible();
      await expect(emptyState).toHaveAttribute('role', 'group');
      await expect(emptyState).toContainText(am27);
      await expect(emptyState).not.toContainText('all 0');
      await expect(grid.locator(liveRegion)).toHaveCount(1);
      expect((await messages()).filter(text => text === am27)).toEqual([am27]);
    });

    test(`Option A AM-22 announces politely on first and subsequent hides, preserves filter focus, and restores focus after Clear filter`, async ({ page }) => {
      await page.setViewportSize({ width: viewport.width, height: viewport.height });
      await page.goto(scenarioPath);
      await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();

      const grid = page.getByTestId('fc-badge-grid');
      const gridHost = grid.locator('[data-fc-datagrid]');
      await expect(gridHost).toBeVisible();
      const { status, messages } = await observeStatus(grid);

      // Expand FC-1000 (Neutral).
      await grid.getByRole('gridcell', { name: 'FC-1000', exact: true }).click();
      await expect(grid.locator('.fc-expand-in-row-detail')).toContainText('FC-1000');

      // Filter by Success while focus is on the Success chip -> polite AM-22 once, focus stays on chip, Clear filter has no aria-describedby.
      const successChip = grid.locator('[data-fc-status-chip="Success"]');
      await successChip.focus();
      await page.keyboard.press('Enter');

      const am22 = 'The expanded row is hidden by the current filters.';
      await expect(status).toHaveText(am22);
      const clearFilter = grid.getByTestId('fc-expanded-row-hidden-banner-clear');
      await expect(clearFilter).toBeVisible();
      await expect(clearFilter).not.toHaveAttribute('aria-describedby');
      await expect(successChip).toBeFocused();
      expect((await messages()).filter(text => text === am22)).toEqual([am22]);

      // Distinct still-hidden filter result (toggle Warning chip) -> polite AM-22 announces again.
      const warningChip = grid.locator('[data-fc-status-chip="Warning"]');
      await warningChip.focus();
      await page.keyboard.press('Enter');
      await expect.poll(async () => (await messages()).filter(text => text === am22).length).toBe(2);
      await expect(warningChip).toBeFocused();

      // Clear filter via Enter -> restores FC-1000 row & detail, returns focus to restored expanded row/grid control, next Tab stays in logical grid order.
      await clearFilter.focus();
      await expect(clearFilter).toBeFocused();
      await page.keyboard.press('Enter');
      await expect(clearFilter).toHaveCount(0);
      await expect(grid.locator('.fc-expand-in-row-detail')).toContainText('FC-1000');

      await expect.poll(async () => page.evaluate(() => {
        const active = document.activeElement;
        return Boolean(active && active !== document.body && active.closest('[data-testid="fc-badge-grid"]'));
      })).toBe(true);

      await page.keyboard.press('Tab');
      const nextTabTarget = await page.evaluate(() => ({
        tag: document.activeElement?.tagName ?? 'BODY',
        text: document.activeElement?.textContent?.trim() ?? '',
        testId: document.activeElement?.getAttribute('data-testid') ?? '',
      }));
      expect(nextTabTarget.text).not.toContain('Skip to content');
      expect(nextTabTarget.tag).not.toBe('BODY');

      // Re-hide after clear/restore -> polite AM-22 announces once more.
      await successChip.click();
      await expect.poll(async () => (await messages()).filter(text => text === am22).length).toBe(3);
    });

    test(`Option A AM-22 moves focus to Clear filter when filtering removes the focused detail region`, async ({ page }) => {
      await page.setViewportSize({ width: viewport.width, height: viewport.height });
      await page.goto(scenarioPath);
      await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();

      const grid = page.getByTestId('fc-badge-grid');
      const { status, messages } = await observeStatus(grid);

      await grid.getByRole('gridcell', { name: 'FC-1000', exact: true }).click();
      const detail = grid.locator('.fc-expand-in-row-detail');
      await expect(detail).toContainText('FC-1000');

      // Place focus inside the expanded detail region, then dispatch the filter change without moving focus first.
      await detail.evaluate(node => {
        const target = node.querySelector<HTMLElement>('a, button, fluent-button, [tabindex]') ?? node as HTMLElement;
        if (!target.hasAttribute('tabindex')) target.setAttribute('tabindex', '-1');
        target.focus();
      });
      await expect.poll(() => page.evaluate(() => Boolean(document.activeElement?.closest('.fc-expand-in-row-detail')))).toBe(true);

      await grid.locator('[data-fc-status-chip="Success"]').dispatchEvent('click');

      const am22 = 'The expanded row is hidden by the current filters.';
      await expect(status).toHaveText(am22);
      const clearFilter = grid.getByTestId('fc-expanded-row-hidden-banner-clear');
      await expect(clearFilter).toBeFocused();
      expect((await messages()).filter(text => text === am22)).toEqual([am22]);
    });
  });
}
