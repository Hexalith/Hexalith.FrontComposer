import { expect, test } from '../fixtures/index.js';
import { expectFocusVisible } from '../helpers/responsive-accessibility.js';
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
      // The loader reports 10,001 rows. The display cap is not the unfiltered total.
      await expect(emptyState.locator('p')).toHaveText(am27);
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
      await expect(grid.getByRole('gridcell', { name: 'FC-AE-PAGE', exact: true })).toBeVisible();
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
      for (let i = 0; i < 20 && !await clearFilter.evaluate(node => node === document.activeElement); i++) {
        await page.keyboard.press('Tab');
      }
      await expect(clearFilter).toBeFocused();
      await page.keyboard.press('Enter');
      await expect(clearFilter).toHaveCount(0);
      await expect(grid.locator('.fc-expand-in-row-detail')).toContainText('FC-1000');

      const restored = viewport.width === 320
        ? grid.getByRole('gridcell', { name: 'FC-1000', exact: true })
        : grid.locator('.fc-expand-button[aria-label="Collapse details for FC-1000"]');
      await expect(restored).toBeFocused();
      await expect(restored).toBeInViewport({ ratio: 0.99 });
      await expect.poll(() => restored.evaluate(node => node.matches(':focus-visible'))).toBe(true);
      await page.keyboard.press('Tab');
      await expect(grid.getByRole('gridcell', {
        name: viewport.width === 320 ? 'Neutral projection' : 'FC-1001', exact: true,
      })).toBeFocused();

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

for (const clear of [false, true]) {
  for (const move of [false, true]) {
    test(`${clear ? 'Clear' : 'Reset'} recovery ${move ? 'preserves a later focus' : 'stays in the initiating same-key grid'}`, async ({ page }) => {
      await page.goto('/counter');
      await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
      await page.evaluate(async ({ clear, move }) => {
        const path: string = '/_content/Hexalith.FrontComposer.Shell/js/fc-focus.js';
        const focus = await import(path);
        for (const id of ['A', 'B']) {
          const grid = document.createElement('div');
          grid.dataset.fcDatagrid = 'shared';
          grid.innerHTML = `<div data-testid="fc-expanded-row-hidden-banner"><button id="action-${id}" data-testid="${clear ? 'fc-expanded-row-hidden-banner-clear' : 'fc-filter-reset'}">Action</button></div>
            <table><tbody><tr class="fc-row-expanded"><td id="row-${id}" role="gridcell" tabindex="0">Row ${id}</td></tr></tbody></table>`;
          document.body.append(grid);
        }
        const initiator = document.getElementById('action-B')!;
        initiator.focus();
        initiator.addEventListener('click', () => {
          focus.captureGridRecovery('recovery', 'shared', initiator.id);
          initiator.remove();
          if (move) document.getElementById('action-A')!.focus();
          if (clear) focus.focusRestoredExpandedRow('shared', 'recovery');
          else focus.focusGridAfterFilterReset('shared', 'recovery');
          // The row-height measurement can replace the whole virtualized table.
          const row = document.getElementById('row-B')!;
          row.replaceWith(row.cloneNode(true));
        });
      }, { clear, move });
      await page.keyboard.press('Enter');
      await expect(page.locator(move ? '#action-A' : '#row-B')).toBeFocused();
    });
  }
}

test('Clear after deletion focuses the missing-row explanation and Tab reaches the next control', async ({ page }) => {
  await page.goto('/counter');
  await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
  await page.evaluate(async () => {
    const path: string = '/_content/Hexalith.FrontComposer.Shell/js/fc-focus.js';
    const focus = await import(path);
    const grid = document.createElement('div');
    grid.dataset.fcDatagrid = 'deleted';
    grid.style.cssText = 'position:fixed;inset:120px 24px auto;z-index:2000;padding:16px;background:var(--colorNeutralBackground1)';
    grid.innerHTML = `<div class="fc-expanded-row-hidden-banner" role="group" aria-live="off" data-testid="fc-expanded-row-hidden-banner">
      <span id="missing" class="fc-expanded-row-hidden-banner-text" tabindex="-1">Hidden</span>
      <fluent-button id="clear" data-testid="fc-expanded-row-hidden-banner-clear">Clear filter</fluent-button>
    </div><fluent-button id="next">Next row</fluent-button>`;
    document.body.append(grid);
    focus.trackDetailFocus('missing-owner', 'deleted');
    const clear = document.getElementById('clear')!;
    clear.addEventListener('click', () => {
      clear.remove();
      document.getElementById('missing')!.textContent = 'The expanded item is not in the current results.';
      focus.focusReplacementHeading('missing-owner', 'missing');
    });
    clear.focus();
  });
  await page.keyboard.press('Enter');
  await expectFocusVisible(page.locator('#missing'));
  await page.keyboard.press('Tab');
  await expect(page.locator('#next')).toBeFocused();
});
