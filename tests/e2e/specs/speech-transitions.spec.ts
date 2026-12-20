import type { Page } from '@playwright/test';

import { expect, test } from '../fixtures/index.js';
import { fieldEditorByLabel, fillFieldByLabel } from '../helpers/fluent-fields.js';
import { observeLiveWrites, observeShellFocus, observeStatus, observeSummaryFocus } from '../helpers/announcement-observers.js';

async function openCounter(page: Page, width: number) {
  await page.setViewportSize({ width, height: width === 320 ? 225 : 900 });
  await page.goto('/counter');
  await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
  return page.locator('.fc-command-form[aria-label="Create Counter command form"]');
}

for (const width of [1280, 900, 320]) {
  test(`AM-18 focuses the complete non-live summary once per attempt at ${width}px`, async ({ page }) => {
    const form = await openCounter(page, width);
    const submit = form.getByRole('button', { name: 'Create Counter', exact: true });
    const key = fieldEditorByLabel(form, 'Counter key');
    const summary = form.getByTestId('fc-validation-summary');
    const { messages } = await observeStatus(form);
    const writes = await observeLiveWrites(form);
    const summaries = await observeSummaryFocus(page);
    const complete = {
      title: 'Validation failed',
      description: 'Correct the errors before submitting. One error.',
      errors: ['The Counter key field is required.'],
      live: false,
    };

    for (let attempt = 1; attempt <= 2; attempt++) {
      await submit.press('Enter');
      await expect(summary).toBeFocused();
      await expect(summary).toHaveAccessibleName(complete.title);
      await expect(summary).toHaveAccessibleDescription(complete.description);
      expect(await summaries()).toEqual(Array(attempt).fill(complete));
      await page.keyboard.press('Tab');
      await expect(summary.getByRole('link')).toBeFocused();
      await page.keyboard.press('Enter');
      await expect(key).toBeFocused();
      await expect(key).toHaveAttribute('aria-invalid', 'true');
      await page.keyboard.press('Tab');
      await expect(fieldEditorByLabel(form, 'Initial Value')).toBeFocused();
      await page.waitForTimeout(3100);
      expect(await writes()).toEqual([]);
      expect(await summaries()).toEqual(Array(attempt).fill(complete));
      expect(await messages()).toEqual([]);
    }
  });
}

for (const width of [900, 320]) {
  test(`Escape returns once to each invoker at ${width}px`, async ({ page }) => {
    await openCounter(page, width);
    const drawer = page.getByRole('dialog', { name: 'Primary navigation', exact: true });
    for (const [trigger, destination] of [
      [page.getByTestId('fc-hamburger-toggle').getByRole('button'), drawer],
      [page.getByTestId('fc-settings-button'), page.locator('#fc-settings-heading')],
      [page.getByTestId('fc-palette-trigger'), page.getByTestId('fc-palette-search').locator('input')],
    ]) {
      await trigger.press('Enter');
      if (destination === drawer) {
        await expect(drawer).toBeVisible();
        await expect.poll(() => page.evaluate(() => !!document.activeElement?.closest('fluent-drawer'))).toBe(true);
      } else await expect(destination).toBeFocused();
      const returns = await trigger.evaluateHandle(invoker => {
        const events: string[] = [];
        const record = (event: FocusEvent) => {
          const path = event.composedPath();
          events.push(path.includes(invoker) ? 'invoker' : (path[0] as Element).tagName);
        };
        document.addEventListener('focusin', record, true);
        return { events, stop: () => document.removeEventListener('focusin', record, true) };
      });
      await page.keyboard.press('Escape');
      await expect(destination).toBeHidden();
      await expect(trigger).toBeFocused();
      await page.keyboard.press('Escape');
      await page.waitForTimeout(300);
      await expect(trigger).toBeFocused();
      expect(await returns.evaluate(log => { log.stop(); return log.events; })).toEqual(['invoker']);
    }
  });
}

for (const width of [1280, 320]) {
  test(`SS-31 retains Projection focus and AM-21 alone publishes on reveal at ${width}px`, async ({ page }) => {
    const form = await openCounter(page, width);
    const overview = page.getByRole('tab', { name: 'Overview', exact: true });
    const projection = page.getByRole('tab', { name: 'Projection', exact: true });
    const surface = page.getByTestId('fc-counter-projection');
    const copy = 'Updated row: OI16.';
    await fillFieldByLabel(form, 'Counter key', 'OI16');
    await fillFieldByLabel(form, 'Initial Value', '41');
    await form.getByRole('button', { name: 'Create Counter', exact: true }).press('Enter');
    await expect(form.getByTestId('fc-surface-status')).toHaveText('Command confirmed.', { timeout: 20_000 });
    await expect(surface.getByTestId('fc-new-item-indicator')).toHaveText(copy);
    await expect(surface).toBeHidden();
    await overview.focus();
    const live = await observeLiveWrites(page.locator('body'));
    const log = await page.evaluateHandle(() => {
      const focus: string[] = [];
      const selected: string[] = [];
      const deselected: string[] = [];
      document.addEventListener('focusin', event => {
        const node = event.composedPath()[0] as Element;
        focus.push(node.id || node.tagName);
      }, true);
      new MutationObserver(records => {
        for (const [index, record] of records.entries()) {
          const tab = record.target as Element;
          if (!tab.matches('fluent-tab')) continue;
          // The next write's old value preserves even a transient same-batch selection.
          const next = records.slice(index + 1).find(change => change.target === tab);
          const value = next ? next.oldValue : tab.getAttribute('aria-selected');
          if (record.oldValue !== 'true' && value === 'true') selected.push(tab.id);
          if (record.oldValue === 'true' && value !== 'true') deselected.push(tab.id);
        }
      }).observe(document.body, { attributeFilter: ['aria-selected'], attributeOldValue: true, subtree: true });
      return { focus, selected, deselected };
    });

    await page.keyboard.press('ArrowRight');
    await expect(surface.getByTestId('fc-surface-status')).toHaveText(copy);
    // Keep observing through the 250 ms coalescing interval.
    await page.waitForTimeout(350);
    await expect(page.getByRole('tab', { selected: true })).toHaveCount(1);
    await expect(projection).toBeFocused();
    await expect(projection).toHaveAttribute('aria-selected', 'true');
    await expect(page.getByRole('tabpanel', { name: 'Projection', exact: true })).toBeVisible();
    await expect(page.getByTestId('fc-module-tab-fallback')).toBeEmpty();
    const id = await projection.getAttribute('id');
    expect(await log.jsonValue()).toEqual({ focus: [id], selected: [id], deselected: [await overview.getAttribute('id')] });
    expect(await live()).toEqual([copy]);
  });
}

test('AM-04 publishes once in each cached grid per connection epoch', async ({ page }) => {
  await page.goto('/__frontcomposer/specimens/type?generatedGrid=true&accessibilityScenarios=true&density=compact');
  await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
  const grids = [page.getByTestId('fc-badge-grid'), page.getByTestId('fc-generated-counter-grid')];
  // Seed the last result so Repeat result dispatches a real completed query.
  await page.getByTestId('fc-ae-rows-two').press('Enter');
  await expect(grids[1].getByRole('gridcell', { name: 'FC-AE-1', exact: true })).toBeVisible();
  const observations = await Promise.all(grids.map(observeStatus));
  const stale = 'Data may be out of date.';
  for (let epoch = 1; epoch <= 2; epoch++) {
    for (const state of ['reconnecting', 'reconnecting', 'disconnected']) {
      await page.getByTestId(`fc-ae-connection-${state}`).press('Enter');
      for (const grid of grids) await expect(grid.getByTestId('fc-projection-stale-notice')).toBeVisible();
      for (const observation of observations) await expect(observation.status).toHaveText(stale);
    }
    await page.getByTestId('fc-ae-rows-repeat').press('Enter');
    // Leave the 250 ms coalescing window open for any duplicate on the repeated render.
    await page.waitForTimeout(350);
    await page.getByTestId('fc-ae-connection-connected').press('Enter');
    for (const grid of grids) await expect(grid.getByTestId('fc-projection-stale-notice')).toBeHidden();
    for (const observation of observations) {
      expect((await observation.messages()).filter(message => message === stale)).toEqual(Array(epoch).fill(stale));
    }
  }
});

for (const width of [1280, 900, 320]) {
  test(`Settings heading, density and return stay silent at ${width}px`, async ({ page }) => {
    await openCounter(page, width);
    const trigger = page.getByTestId('fc-settings-button');
    const heading = page.locator('#fc-settings-heading');
    const density = page.getByRole('button', { name: 'Display density', exact: true });
    await trigger.focus();
    const live = await observeLiveWrites(page.locator('body'));
    const focus = await observeShellFocus(page);
    for (let open = 0; open < (width === 320 ? 9 : 2); open++) {
      await focus.reset();
      await page.keyboard.press('Enter');
      await expect(heading).toBeFocused();
      await expect(heading.getByRole('heading', { name: 'Settings', level: 2 })).toHaveCount(1);
      await page.keyboard.press('Tab');
      await expect(density).toBeFocused();
      await page.keyboard.press('Escape');
      await expect(trigger).toBeFocused();
      await page.keyboard.press('Escape');
      await page.waitForTimeout(300);
      expect(await focus()).toEqual(['dialog', 'fc-settings-heading', 'accordion', 'fc-settings-button']);
      expect(await live()).toEqual([]);
    }
    await page.keyboard.press('Tab');
    await expect(width === 1280 ? page.getByTestId('fc-nav-context-Counter')
      : page.getByRole('tab', { name: 'Overview' })).toBeFocused();
  });
}
