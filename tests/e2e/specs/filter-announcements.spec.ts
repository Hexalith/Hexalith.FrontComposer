import { expect, test } from '../fixtures/index.js';
import { expectFocusVisible } from '../helpers/responsive-accessibility.js';
import { liveRegion, observeLiveWrites, observeStatus } from '../helpers/announcement-observers.js';

const scenarioPath = '/__frontcomposer/specimens/type?generatedGrid=true&accessibilityScenarios=true&density=compact';

for (const viewport of [
  { name: '100%', width: 1280, height: 900 },
  { name: '400%', width: 320, height: 225 },
]) {
  test.describe(`Story 17.28: AM-27 and AM-22 filter announcements (${viewport.name})`, () => {
    for (const capped of [true, false]) {
      const scenario = capped ? 'capped' : 'without prior unfiltered total';
      test(`specimen ${scenario} -> no-match filter holds >= 3s with single polite AM-27, keyboard reset and reapply`, async ({ page }) => {
        await page.setViewportSize({ width: viewport.width, height: viewport.height });
        await page.goto(scenarioPath);
        await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();

        const grid = page.getByTestId('fc-generated-counter-grid');
        const gridHost = grid.locator('[data-fc-datagrid]');
        await expect(gridHost).toBeVisible();
        const { status, messages, waitFromMessage } = await observeStatus(grid);
        const liveWrites = await observeLiveWrites(grid);
        const slow = 'This is taking longer than expected.';
        const cap = 'Showing the first 10000 items. Refine filters to narrow the result.';
        const am27 = 'No counters match these filters.';
        const history = capped ? [slow, cap] : [];
        const expectHistory = async () => {
          expect(await messages()).toEqual(history);
          expect(await liveWrites()).toEqual(history);
          await expect(grid.locator(liveRegion)).toHaveCount(1);
        };

        if (capped) {
          await page.getByTestId('fc-ae-page-start').click();
          await expect(status).toHaveText(slow, { timeout: 6_000 });
          await page.getByTestId('fc-ae-page-cap').click();
          await expect(status).toHaveText(cap);
        }

        const emptyState = grid.getByTestId('fc-filter-empty-state');
        const settled = async () => Number(await gridHost.getAttribute('data-fc-filter-settled') ?? '0');
        const apply = async (copy: string) => {
          const prior = await settled();
          await page.getByTestId('fc-ae-filter-empty').press('Enter');
          await expect.poll(settled).toBeGreaterThan(prior);
          await expect(status).toHaveText(am27);
          await expect(emptyState).toBeVisible();
          await expect(emptyState).toHaveAttribute('role', 'group');
          await expect(emptyState.locator('p')).toHaveText(copy);
          history.push(am27);
        };

        // Neither the 10,000 display limit nor an unknown total is an exact count.
        await apply(am27);
        await waitFromMessage(am27, 3_100);
        await expectHistory();

        const beforeReset = await settled();
        const reset = emptyState.getByTestId('fc-filter-reset');
        for (let i = 0; i < 20 && !await reset.evaluate(node => node === document.activeElement); i++) {
          await page.keyboard.press('Tab');
        }
        await expect(reset).toBeFocused();
        await page.keyboard.press('Enter');
        await expect.poll(settled).toBeGreaterThan(beforeReset);
        await expect(emptyState).toHaveCount(0);
        const row = grid.getByRole('gridcell', { name: 'FC-AE-PAGE', exact: true });
        await expect(row).toBeVisible();
        await expect(row).toBeFocused();
        await expect(grid.getByTestId('fc-projection-failure')).toHaveCount(0);
        if (capped) {
          await expect(status).toHaveText(cap);
          history.push(cap);
        }
        await expectHistory();

        // Only a fresh uncapped read established an exact unfiltered total.
        await apply(capped ? am27 : 'No counters match the current filters. Reset filters to see all 1 counters.');
        await expectHistory();
      });
    }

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

for (const action of ['Reset', 'Delayed Reset', 'Clear']) {
  const clear = action === 'Clear';
  const delayed = action === 'Delayed Reset';
  for (const move of [false, true]) {
    test(`${action} recovery ${move ? 'preserves a later focus' : 'stays in the initiating same-key grid'}`, async ({ page }) => {
      await page.goto('/counter');
      await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
      const start = Date.now();
      await page.clock.install({ time: start });
      await page.clock.pauseAt(start + 1_000);
      await page.evaluate(async ({ clear, move, delayed }) => {
        const path: string = '/_content/Hexalith.FrontComposer.Shell/js/fc-focus.js';
        const focus = await import(path);
        for (const id of ['A', 'B']) {
          const grid = document.createElement('div');
          grid.dataset.fcDatagrid = 'shared';
          grid.id = 'grid-' + id;
          grid.tabIndex = 0;
          grid.innerHTML = `<div data-testid="fc-expanded-row-hidden-banner"><button id="action-${id}" data-testid="${clear ? 'fc-expanded-row-hidden-banner-clear' : 'fc-filter-reset'}">Action</button></div>
            <table><tbody><tr class="fc-row-expanded"><td id="row-${id}" role="gridcell" tabindex="0">Row ${id}</td></tr></tbody></table>`;
          if (delayed && id === 'B') grid.querySelector('tbody')!.replaceChildren();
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
          const row = document.getElementById('row-B');
          if (row) row.replaceWith(row.cloneNode(true));
        });
      }, { clear, move, delayed });
      await page.keyboard.press('Enter');
      if (delayed) {
        await page.clock.runFor(750);
        await expect(page.locator(move ? '#action-A' : '#grid-B')).toBeFocused();
        await page.locator('#grid-B tbody').evaluate(body => {
          body.innerHTML = '<tr><td id="row-B" role="gridcell" tabindex="0">Row B</td></tr>';
        });
      }
      const expected = page.locator(move ? '#action-A' : '#row-B');
      await expect(expected).toBeFocused();
      // A server-side row measurement can remount the table after the fallback focus delay.
      await page.clock.runFor(750);
      await page.locator('#row-B').evaluate(row => row.replaceWith(row.cloneNode(true)));
      await expect(expected).toBeFocused();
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
