import type { Locator, Page } from '@playwright/test';

import { expect, test } from '../fixtures/index.js';
import { useCounterHost } from '../helpers/counter-host.js';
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

const specimen = '/__frontcomposer/specimens/type?generatedGrid=true&accessibilityScenarios=true&density=compact';

// The generated views invoke observeRowMetrics from OnAfterRenderAsync.
// Count completed interop calls per live grid, independent of the controls' callback.
async function observeGridRenders(page: Page) {
  await page.route('**/fc-datagrid.js', async route => {
    const response = await route.fetch();
    const source = await response.text();
    await route.fulfill({ response, body: source.replace('export function observeRowMetrics(', 'function measureRows(') + `
      export function observeRowMetrics(viewKey, instanceId, ...args) {
        measureRows(viewKey, instanceId, ...args);
        const grid = findContainer(viewKey, instanceId);
        if (grid) grid.dataset.testRenders = String(Number(grid.dataset.testRenders || 0) + 1);
      }` });
  });
  const grids = ['fc-badge-grid', 'fc-generated-counter-grid'].map(id =>
    page.getByTestId(id).locator('[data-fc-datagrid]'));
  return async (count: number) => {
    const before = await Promise.all(grids.map(grid => grid.getAttribute('data-test-renders')));
    await page.getByTestId('fc-ae-render').press('Enter');
    await expect(page.getByTestId('fc-ae-scenarios')).toHaveAttribute('data-renders', String(count));
    for (const [i, grid] of grids.entries()) {
      expect(Number(before[i])).toBeGreaterThan(0);
      await expect.poll(async () => Number(await grid.getAttribute('data-test-renders'))).toBeGreaterThan(Number(before[i]));
    }
  };
}

test('AM-08 and AM-09 publish once across held, capped and repeated renders', async ({ page }) => {
  const render = await observeGridRenders(page);
  await page.goto(specimen);
  await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
  const grid = page.getByTestId('fc-generated-counter-grid');
  const controls = page.getByTestId('fc-ae-scenarios');
  const writes = await observeLiveWrites(page.locator('body'));
  await controls.getByTestId('fc-ae-page-start').press('Enter');
  await expect(grid.getByTestId('fc-slow-query-notice')).toBeVisible();
  await controls.getByTestId('fc-ae-page-cap').press('Enter');
  await expect(grid.getByTestId('fc-max-items-cap-notice')).toBeVisible();
  await render(1);
  await page.waitForTimeout(500);
  expect(await writes()).toEqual(['This is taking longer than expected.',
    'Showing the first 10000 items. Refine filters to narrow the result.']);
});

const restored = 'Connection restored. Data refreshed.';

async function pollInterval(controls: Locator) {
  return controls.evaluate((node: HTMLElement) => {
    const first = Number(node.dataset.firstPollMs);
    const second = Number(node.dataset.secondPollMs);
    if (!(first >= 0 && second > first)) throw new Error(`Invalid fallback order ${first} → ${second}`);
    return second - first;
  });
}

// The controls and grid can render in either order. Match each poll to the
// freshness actually rendered for page zero, even when the worker misses a tick.
async function observePollReads(controls: Locator, grid: Locator) {
  const reads = await controls.evaluateHandle((node, surface) => {
    const rendered: number[] = [];
    const observer = new MutationObserver(() => {
      const count = Number(node.getAttribute('data-polls'));
      const read = Number(node.getAttribute('data-read-sequence'));
      const marker = surface.querySelector('[data-fc-browser-stale]')?.getAttribute('data-fc-cached-result');
      if (count === rendered.length + 1 && read === Number(marker?.match(/\|0:(\d+)/u)?.[1])) {
        rendered.push(read);
        if (count === 2) observer.disconnect();
      }
    });
    observer.observe(node, { attributes: true, attributeFilter: ['data-polls', 'data-read-sequence'] });
    observer.observe(surface, { subtree: true, childList: true, attributes: true, attributeFilter: ['data-fc-cached-result'] });
    return rendered;
  }, await grid.elementHandle());
  return async (before: number) => {
    await expect.poll(() => reads.jsonValue()).toHaveLength(2);
    const [first, second] = await reads.jsonValue();
    expect(first).toBeGreaterThan(before);
    expect(second).toBeGreaterThan(first);
  };
}

// Observe the first frame with the restored copy and the mutation that removes it.
// The Playwright worker can resume after either event without changing the measurement.
async function observeRecovery(page: Page) {
  const events = await page.evaluateHandle(copy => {
    const timing = { painted: -1, removed: -1 };
    const host = document.querySelector('[data-fc-connectivity-binding]')!;
    const visible = () => {
      const node = host.querySelector<HTMLElement>('[data-testid="fc-projection-connection-status"]');
      return node?.textContent?.trim() === copy && node.getClientRects().length > 0
        && getComputedStyle(node).visibility === 'visible';
    };
    const observer = new MutationObserver(() => {
      if (timing.painted < 0 && visible()) {
        requestAnimationFrame(() => {
          if (timing.painted < 0 && visible()) timing.painted = performance.now();
        });
      } else if (timing.painted >= 0 && !visible()) {
        timing.removed = performance.now();
        observer.disconnect();
      }
    });
    observer.observe(host, { subtree: true, childList: true, characterData: true, attributes: true });
    return timing;
  }, restored);
  return async () => {
    await page.waitForFunction(timing => timing.removed >= 0, events, { timeout: 3_800 });
    await expect(page.getByTestId('fc-projection-connection-status')).toBeHidden();
    const { painted, removed } = await events.jsonValue();
    if (!(painted >= 0 && removed > painted)) throw new Error(`Invalid recovery order ${painted} → ${removed}`);
    return removed - painted;
  };
}

const onTimePoll = (ms: number) => ms >= 14_999 && ms <= 20_000; // 1 ms timestamp resolution
const onTimeRecovery = (ms: number) => ms >= 2_650 && ms <= 4_150;

test.describe('short fallback and notice negative controls', () => {
  const host = useCounterHost({
    Hexalith__FrontComposer__Specimens__Polling: 'true',
    Hexalith__Shell__ProjectionFallbackPollingIntervalSeconds: '1',
    Hexalith__Shell__ProjectionReconnectedNoticeDurationMs: '1000',
  });

  test('the default timing checks reject a real early tick and early expiry', async ({ page }) => {
    await page.goto(host() + specimen);
    await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
    const controls = page.getByTestId('fc-ae-scenarios');
    await controls.getByTestId('fc-ae-rows-two').press('Enter');
    await expect(page.getByRole('gridcell', { name: 'FC-AE-1', exact: true })).toBeVisible();
    await controls.getByTestId('fc-ae-connection-disconnected').press('Enter');
    await expect(controls).toHaveAttribute('data-second-poll-ms', /^\d+$/u);
    const interval = await pollInterval(controls);
    expect(interval).toBeLessThan(14_999);
    expect(onTimePoll(interval)).toBe(false);
    const duration = await observeRecovery(page);
    await controls.getByTestId('fc-ae-connection-connected').press('Enter');
    const shown = await duration();
    expect(shown).toBeLessThan(2_650);
    expect(onTimeRecovery(shown)).toBe(false);
  });
});

for (const disabled of [true, false]) {
  test.describe(`projection fallback ${disabled ? 'disabled' : 'default'}`, () => {
    const host = useCounterHost({
      Hexalith__FrontComposer__Specimens__Polling: 'true',
      Hexalith__Shell__ProjectionReconnectedNoticeDurationMs: '3000',
      ...(disabled ? { Hexalith__Shell__ProjectionFallbackPollingIntervalSeconds: '0' } : {}),
    });
    test('AM-04 publishes once in each cached grid per connection epoch', async ({ page }) => {
      const render = await observeGridRenders(page);
      await page.goto(host() + specimen);
      await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
      const grids = [page.getByTestId('fc-badge-grid'), page.getByTestId('fc-generated-counter-grid')];
      const controls = page.getByTestId('fc-ae-scenarios');
      await expect(controls).toHaveAttribute('data-reconnect-ms', '3000');
      const notice = page.getByTestId('fc-projection-connection-status');
      await controls.getByTestId('fc-ae-rows-two').press('Enter');
      await expect(grids[1].getByRole('gridcell', { name: 'FC-AE-1', exact: true })).toBeVisible();
      const observations = await Promise.all(grids.map(observeStatus));
      const writes = await observeLiveWrites(page.locator('body'));
      const stale = 'Data may be out of date.';
      const lost = 'Connection lost. Reconnecting.';
      const terminal = disabled ? 'Live updates are unavailable.' : 'Live updates are unavailable. Checking for updates.';
      const expected: string[] = [];
      let transitions = 0;
      const transition = async (state: string) => {
        await controls.getByTestId(`fc-ae-connection-${state}`).press('Enter');
        await expect(controls).toHaveAttribute('data-transitions', String(++transitions));
        await page.waitForTimeout(350);
      };
      for (let epoch = 1; epoch <= (disabled ? 2 : 1); epoch++) {
        // The completion task may resolve before the grid paints the new page.
        // Require the rendered freshness marker to advance, including on an unchanged poll.
        const pageMarker = grids[1].locator('[data-fc-browser-stale]');
        const read = async () => Number((await pageMarker.getAttribute('data-fc-cached-result'))?.match(/\|0:(\d+)/u)?.[1] ?? 0);
        const before = await read();
        const checkPollReads = disabled ? undefined : await observePollReads(controls, grids[1]);
        if (disabled) {
          await transition('reconnecting');
          expected.push(lost, stale, stale);
          expect((await writes()).sort()).toEqual([...expected].sort());
          await transition('reconnecting');
          expect((await writes()).sort()).toEqual([...expected].sort());
        }
        await transition('disconnected');
        if (!disabled) expected.push(stale, stale);
        expected.push(terminal);
        await expect(controls).toHaveAttribute('data-epoch', String(epoch));
        await expect(notice).toBeVisible();
        for (const grid of grids) await expect(grid.getByTestId('fc-projection-stale-notice')).toBeVisible();
        expect((await writes()).sort()).toEqual([...expected].sort());
        if (checkPollReads) {
          await expect(controls).toHaveAttribute('data-polls', '2', { timeout: 20_000 });
          const interval = await pollInterval(controls);
          expect(onTimePoll(interval), `Fallback reads were ${interval} ms apart`).toBe(true);
          await checkPollReads(before);
        } else {
          await controls.getByTestId('fc-ae-refresh').press('Enter');
          await expect(controls).toHaveAttribute('data-refreshes', String(epoch));
        }
        await expect.poll(read).toBeGreaterThan(before);
        await transition('disconnected');
        await controls.getByTestId('fc-ae-rows-repeat').press('Enter');
        await expect(controls).toHaveAttribute('data-result-repeats', String(epoch));
        await page.waitForTimeout(500);
        expect((await writes()).sort()).toEqual([...expected].sort());
        await render(epoch);
        await page.waitForTimeout(500);
        await expect(controls).toHaveAttribute('data-polls', disabled ? '0' : '2');
        expect((await writes()).sort()).toEqual([...expected].sort());
        const duration = await observeRecovery(page);
        await transition('connected');
        for (const grid of grids) await expect(grid.getByTestId('fc-projection-stale-notice')).toBeHidden();
        const shown = await duration();
        expect(onTimeRecovery(shown), `Recovery painted for ${shown} ms`).toBe(true);
        await page.waitForTimeout(350);
        for (const observation of observations) expect(await observation.messages()).toEqual(Array(epoch).fill(stale));
        expected.push(restored);
        expect((await writes()).sort()).toEqual([...expected].sort());
      }
    });
  });
}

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
