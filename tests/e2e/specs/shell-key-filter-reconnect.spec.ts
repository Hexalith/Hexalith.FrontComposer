import { resolve } from 'node:path';
import type { Page } from '@playwright/test';

import { expect, test } from '../fixtures/index.js';

const FIXTURE_ORIGIN = 'http://fc-keyboard.local';
const FIXTURE_HTML = `<!doctype html>
<html lang="en">
<head><meta charset="utf-8"><title>Shell key filter reconnect fixture</title></head>
<body>
  <div class="fc-shell-root" id="shell-root">
    <a class="fc-skip-link" href="#fc-main-content">Skip to content</a>
    <button id="neutral-btn" type="button">Neutral</button>
    <main id="fc-main-content" tabindex="-1">
      <h1 id="route-heading" tabindex="-1">Counter</h1>
      <input id="editable-input" type="text" />
    </main>
  </div>
</body>
</html>`;

async function mountKeyboardFixture(page: Page): Promise<void> {
  await page.route(`${FIXTURE_ORIGIN}/**`, async (route) => {
    const url = new URL(route.request().url());
    if (url.pathname === '/fc-keyboard.js' || url.pathname === '/fc-focus.js') {
      await route.fulfill({
        status: 200,
        contentType: 'application/javascript; charset=utf-8',
        path: resolve(import.meta.dirname, `../../../src/Hexalith.FrontComposer.Shell/wwwroot/js${url.pathname}`),
      });
      return;
    }

    await route.fulfill({
      status: 200,
      contentType: 'text/html; charset=utf-8',
      body: FIXTURE_HTML,
    });
  });

  await page.goto(`${FIXTURE_ORIGIN}/`);
}

test.describe('DW-995: registerShellKeyFilter teardown and reset on reconnect', () => {
  test('re-registering over an already-marked shell root detaches prior listeners, observers, and pending frames with zero leaks', async ({ page }) => {
    await mountKeyboardFixture(page);

    const result = await page.evaluate(async () => {
      type ListenerKey = { type: string; listener: EventListenerOrEventListenerObject; capture: boolean };
      const normalizeCapture = (options?: boolean | EventListenerOptions): boolean =>
        typeof options === 'boolean' ? options : Boolean(options?.capture);

      const root = document.getElementById('shell-root') as HTMLElement & Record<string, unknown>;
      const heading = document.getElementById('route-heading') as HTMLElement;

      const rootActive: ListenerKey[] = [];
      const windowActive: ListenerKey[] = [];
      const rootListeners = () => rootActive.map(({ type, capture }) => capture ? `${type} (capture)` : type).sort();

      const track = (
        target: EventTarget,
        bucket: ListenerKey[],
      ): (() => void) => {
        const origAdd = target.addEventListener.bind(target);
        const origRemove = target.removeEventListener.bind(target);
        target.addEventListener = ((
          type: string,
          listener: EventListenerOrEventListenerObject | null,
          options?: boolean | AddEventListenerOptions,
        ) => {
          if (listener) {
            const capture = normalizeCapture(options);
            const exists = bucket.some((entry) => entry.type === type && entry.listener === listener && entry.capture === capture);
            if (!exists) bucket.push({ type, listener, capture });
          }
          origAdd(type, listener, options);
        }) as typeof target.addEventListener;
        target.removeEventListener = ((
          type: string,
          listener: EventListenerOrEventListenerObject | null,
          options?: boolean | EventListenerOptions,
        ) => {
          if (listener) {
            const capture = normalizeCapture(options);
            const index = bucket.findIndex((entry) => entry.type === type && entry.listener === listener && entry.capture === capture);
            if (index >= 0) bucket.splice(index, 1);
          }
          origRemove(type, listener, options);
        }) as typeof target.removeEventListener;
        return () => {
          target.addEventListener = origAdd;
          target.removeEventListener = origRemove;
        };
      };

      const intersectionRecords: Array<{ observed: number; disconnected: number }> = [];
      const resizeRecords: Array<{ observed: number; disconnected: number }> = [];
      const observerState = new WeakMap<object, { observed: number; disconnected: number }>();
      const OriginalIO = window.IntersectionObserver;
      const OriginalRO = window.ResizeObserver;

      class TrackedIntersectionObserver extends OriginalIO {
        constructor(callback: IntersectionObserverCallback, options?: IntersectionObserverInit) {
          super(callback, options);
          const record = { observed: 0, disconnected: 0 };
          observerState.set(this, record);
          intersectionRecords.push(record);
        }
        override observe(target: Element): void {
          observerState.get(this)!.observed++;
          super.observe(target);
        }
        override disconnect(): void {
          observerState.get(this)!.disconnected++;
          super.disconnect();
        }
      }

      class TrackedResizeObserver extends OriginalRO {
        constructor(callback: ResizeObserverCallback) {
          super(callback);
          const record = { observed: 0, disconnected: 0 };
          observerState.set(this, record);
          resizeRecords.push(record);
        }
        override observe(target: Element, options?: ResizeObserverOptions): void {
          observerState.get(this)!.observed++;
          super.observe(target, options);
        }
        override disconnect(): void {
          observerState.get(this)!.disconnected++;
          super.disconnect();
        }
      }

      const originalRaf = window.requestAnimationFrame.bind(window);
      const originalCaf = window.cancelAnimationFrame.bind(window);
      let nextFrameId = 1000;
      const pendingFrames = new Map<number, FrameRequestCallback>();
      const cancelledFrames: number[] = [];

      const restoreRoot = track(root, rootActive);
      const restoreWindow = track(window, windowActive);
      window.IntersectionObserver = TrackedIntersectionObserver as unknown as typeof IntersectionObserver;
      window.ResizeObserver = TrackedResizeObserver as unknown as typeof ResizeObserver;
      window.requestAnimationFrame = (callback: FrameRequestCallback): number => {
        const id = ++nextFrameId;
        pendingFrames.set(id, callback);
        return id;
      };
      window.cancelAnimationFrame = (id: number): void => {
        if (pendingFrames.delete(id)) {
          cancelledFrames.push(id);
        }
      };

      try {
        const moduleUrl = '/fc-keyboard.js';
        const keyboard = await import(moduleUrl);

        // Initial registration with focused heading, triggering IO, RO, and a pending rAF.
        heading.focus();
        keyboard.registerShellKeyFilter(root);
        heading.dispatchEvent(new FocusEvent('focusin', { bubbles: true }));

        const firstKeyHandler = root.__fcShellKeyFilter;
        const firstFocusHandler = root.__fcShellFocusVisibility;
        const firstPendingFrame = root.__fcShellFocusFrame as number;
        const afterFirstRootListeners = rootListeners();
        const afterFirstWindowCount = windowActive.length;

        // Re-register directly (abrupt circuit reconnect without prior unregister).
        keyboard.registerShellKeyFilter(root);
        const secondKeyHandler = root.__fcShellKeyFilter;
        const secondFocusHandler = root.__fcShellFocusVisibility;
        const firstKeyHandlerDetached = !rootActive.some((entry) => entry.listener === firstKeyHandler);
        const secondKeyHandlerAttached = rootActive.some((entry) => entry.listener === secondKeyHandler);
        const firstFrameCancelledOnReconnect = cancelledFrames.includes(firstPendingFrame);
        const afterSecondRootListeners = rootListeners();
        const afterSecondWindowCount = windowActive.length;
        const firstIoDisconnectedAfterSecond = intersectionRecords[0]?.disconnected ?? 0;
        const firstRoDisconnectedAfterSecond = resizeRecords[0]?.disconnected ?? 0;

        // Third consecutive registration with no focused heading verifies idle observer teardown and zero accumulation.
        heading.blur();
        keyboard.registerShellKeyFilter(root);
        const thirdKeyHandler = root.__fcShellKeyFilter;
        const afterThirdRootListeners = rootListeners();
        const afterThirdWindowCount = windowActive.length;
        const secondIoDisconnectedAfterThird = intersectionRecords[1]?.disconnected ?? 0;
        const secondRoDisconnectedAfterThird = resizeRecords[1]?.disconnected ?? 0;

        // Single unregister removes all active listeners, observers, and markers.
        keyboard.unregisterShellKeyFilter(root);
        const afterUnregisterRootCount = rootActive.length;
        const afterUnregisterWindowCount = windowActive.length;
        const thirdIoDisconnectedAfterUnregister = intersectionRecords[2]?.disconnected ?? 0;
        const thirdRoDisconnectedAfterUnregister = resizeRecords[2]?.disconnected ?? 0;
        const markersCleared = [
          '__fcShellKeyFilter',
          '__fcShellFocusVisibility',
          '__fcShellFocusVisibilityExit',
          '__fcShellSkipPointer',
          '__fcShellFocusResize',
          '__fcShellCancelResizedFocus',
          '__fcShellStopFocusResizeWatch',
          '__fcStopRecoveryFocus',
          '__fcShellStopHeadingVisibilityWatch',
        ].every((key) => root[key] === null) && root.__fcShellFocusFrame === 0;

        return {
          afterFirstRootListeners,
          afterFirstWindowCount,
          afterSecondRootListeners,
          afterSecondWindowCount,
          afterThirdRootListeners,
          afterThirdWindowCount,
          afterUnregisterRootCount,
          afterUnregisterWindowCount,
          handlersReplacedOnSecond: firstKeyHandler !== secondKeyHandler && firstFocusHandler !== secondFocusHandler,
          firstKeyHandlerDetached,
          secondKeyHandlerAttached,
          handlersReplacedOnThird: secondKeyHandler !== thirdKeyHandler,
          firstFrameCancelledOnReconnect,
          observerCounts: {
            ioCreated: intersectionRecords.length,
            roCreated: resizeRecords.length,
            firstIoObserved: intersectionRecords[0]?.observed ?? 0,
            firstRoObserved: resizeRecords[0]?.observed ?? 0,
            firstIoDisconnectedAfterSecond,
            firstRoDisconnectedAfterSecond,
            secondIoDisconnectedAfterThird,
            secondRoDisconnectedAfterThird,
            thirdIoDisconnectedAfterUnregister,
            thirdRoDisconnectedAfterUnregister,
          },
          markersCleared,
        };
      } finally {
        restoreRoot();
        restoreWindow();
        window.IntersectionObserver = OriginalIO;
        window.ResizeObserver = OriginalRO;
        window.requestAnimationFrame = originalRaf;
        window.cancelAnimationFrame = originalCaf;
      }
    });

    const expectedRootListeners = [
      'change (capture)', 'focusin', 'focusout', 'keydown', 'pointerdown (capture)', 'wheel (capture)',
    ];
    expect(result.afterFirstRootListeners).toEqual(expectedRootListeners);
    expect(result.afterFirstWindowCount).toBe(1);
    expect(result.afterSecondRootListeners).toEqual(expectedRootListeners);
    expect(result.afterSecondWindowCount).toBe(1);
    expect(result.afterThirdRootListeners).toEqual(expectedRootListeners);
    expect(result.afterThirdWindowCount).toBe(1);
    expect(result.afterUnregisterRootCount).toBe(0);
    expect(result.afterUnregisterWindowCount).toBe(0);
    expect(result.handlersReplacedOnSecond).toBe(true);
    expect(result.firstKeyHandlerDetached).toBe(true);
    expect(result.secondKeyHandlerAttached).toBe(true);
    expect(result.handlersReplacedOnThird).toBe(true);
    expect(result.firstFrameCancelledOnReconnect).toBe(true);
    expect(result.observerCounts.ioCreated).toBe(3);
    expect(result.observerCounts.roCreated).toBe(3);
    expect(result.observerCounts.firstIoObserved).toBeGreaterThan(0);
    expect(result.observerCounts.firstRoObserved).toBeGreaterThan(0);
    expect(result.observerCounts.firstIoDisconnectedAfterSecond).toBeGreaterThan(0);
    expect(result.observerCounts.firstRoDisconnectedAfterSecond).toBeGreaterThan(0);
    expect(result.observerCounts.secondIoDisconnectedAfterThird).toBeGreaterThan(0);
    expect(result.observerCounts.secondRoDisconnectedAfterThird).toBeGreaterThan(0);
    expect(result.observerCounts.thirdIoDisconnectedAfterUnregister).toBeGreaterThan(0);
    expect(result.observerCounts.thirdRoDisconnectedAfterUnregister).toBeGreaterThan(0);
    expect(result.markersCleared).toBe(true);
  });

  for (const recovery of ['missing', 'nested', 'hidden', 'unfocusable']) {
    test(`Start over removal falls back to a heading when the outcome is ${recovery}`, async ({ page }) => {
      await mountKeyboardFixture(page);
      await page.evaluate(async () => {
        const moduleUrl = '/fc-keyboard.js';
        const keyboard = await import(moduleUrl);
        const shell = document.getElementById('shell-root')!;
        shell.querySelector('main')!.insertAdjacentHTML('beforeend',
          '<section data-fc-command-form="true"><h2 data-fc-form-heading="true">Other form</h2></section>'
          + '<section data-fc-command-form="true"><h2 id="current-heading" data-fc-form-heading="true">Form</h2>'
          + '<div data-fc-active-lifecycle="true"><button data-testid="fc-refresh-action">Start over</button></div></section>');
        keyboard.registerShellKeyFilter(shell);
      });
      const action = page.getByTestId('fc-refresh-action');
      await action.focus();
      await action.evaluate((button, recovery) => {
        const wrapper = button.parentElement!;
        wrapper.dataset.lifecycleState = 'degraded-exhausted';
        const heading = wrapper.previousElementSibling!;
        if (recovery === 'hidden') heading.setAttribute('hidden', '');
        if (recovery === 'missing') heading.remove();
        const outcome = '<div data-fc-lifecycle-recovery tabindex="-1">Outcome</div>';
        wrapper.innerHTML = recovery === 'missing' ? '' : recovery === 'nested' ? '<section>' + outcome + '</section>'
          : recovery === 'hidden' ? outcome.replace('<div', '<div hidden') : outcome.replace('tabindex="-1"', '');
      }, recovery);
      await expect(page.locator(recovery === 'missing' || recovery === 'hidden' ? '#route-heading' : '#current-heading')).toBeFocused();
    });
  }

  test('reconnect recovers a focused Start over locally and unregister cancels the next transfer', async ({ page }) => {
    await mountKeyboardFixture(page);
    const wrapper = page.locator('#standalone');
    await page.evaluate(async () => {
      const moduleUrl = '/fc-keyboard.js';
      const keyboard = await import(moduleUrl);
      const shell = document.getElementById('shell-root')!;
      shell.insertAdjacentHTML('beforeend', '<div id="standalone" data-fc-active-lifecycle="true">'
        + '<button data-testid="fc-refresh-action">Start over</button></div>');
      keyboard.registerShellKeyFilter(shell);
    });
    const startOver = wrapper.getByRole('button');
    await startOver.focus();
    await wrapper.evaluate(async node => {
      const moduleUrl = '/fc-keyboard.js';
      const keyboard = await import(moduleUrl);
      keyboard.registerShellKeyFilter(node.closest('.fc-shell-root'));
      node.setAttribute('data-fc-active-lifecycle', 'false');
      node.setAttribute('data-lifecycle-state', 'degraded-exhausted');
      node.innerHTML = '<div role="status" aria-live="polite"></div>'
        + '<div data-fc-lifecycle-recovery role="group" aria-label="Standalone command status" tabindex="-1">'
        + '<div aria-live="off">Confirmation was not received.</div></div>';
    });
    await expect(page.getByRole('group', { name: 'Standalone command status' })).toBeFocused();
    await wrapper.evaluate(node => {
      node.setAttribute('data-fc-active-lifecycle', 'true');
      node.setAttribute('data-lifecycle-state', 'degraded');
      node.innerHTML = '<button data-testid="fc-refresh-action">Start over</button>';
    });
    await startOver.focus();
    const armed = await wrapper.evaluate(async node => {
      const moduleUrl = '/fc-keyboard.js';
      const keyboard = await import(moduleUrl);
      const shell = node.closest('.fc-shell-root') as HTMLElement & { __fcStopRecoveryFocus?: () => void };
      const watching = typeof shell.__fcStopRecoveryFocus === 'function';
      keyboard.unregisterShellKeyFilter(shell);
      node.setAttribute('data-lifecycle-state', 'degraded-exhausted');
      node.innerHTML = '<div data-fc-lifecycle-recovery role="group" aria-label="Standalone command status" tabindex="-1"></div>';
      return watching;
    });
    expect(armed).toBe(true);
    await expect(wrapper.locator('[data-fc-lifecycle-recovery]')).not.toBeFocused();
    await expect(wrapper).not.toBeFocused();
    await expect(page.locator('#route-heading')).not.toBeFocused();
  });

  test('Retry keeps the original projection owner through reconnect, retained failure and scope replacement', async ({ page }) => {
    await mountKeyboardFixture(page);
    await page.addStyleTag({ path: resolve(import.meta.dirname, '../../../src/Hexalith.FrontComposer.Shell/wwwroot/css/fc-projection.css') });
    await page.evaluate(async () => {
      const moduleUrl = '/fc-keyboard.js';
      const keyboard = await import(moduleUrl);
      const shell = document.getElementById('shell-root')!;
      for (const id of ['other', 'current']) {
        shell.insertAdjacentHTML('beforeend', `<h2 class="fc-projection-recovery" id="${id}" tabindex="-1">Counters</h2>
          <button data-fc-retry-heading="${id}">Retry</button>`);
      }
      keyboard.registerShellKeyFilter(shell);
    });
    const headings = page.getByRole('heading', { name: 'Counters', exact: true });
    const retry = page.locator('[data-fc-retry-heading="current"]');
    await expect(headings).toHaveCount(0);
    await retry.press('Enter');
    await expect(retry).toBeFocused();
    await retry.evaluate(async node => {
      const moduleUrl = '/fc-keyboard.js';
      const keyboard = await import(moduleUrl);
      keyboard.registerShellKeyFilter(node.closest('.fc-shell-root'));
      node.remove();
    });
    await expect(headings).toHaveCount(1);
    await expect(page.locator('#current')).toBeFocused();
    await page.locator('#neutral-btn').focus();
    await expect(headings).toHaveCount(0);

    // Replacing a keyed heading invalidates the captured owner even if the id is reused.
    await page.locator('#current').evaluate(node => {
      node.insertAdjacentHTML('afterend', '<button data-fc-retry-heading="current">Retry</button>');
    });
    await retry.focus();
    await retry.evaluate(node => {
      const old = document.getElementById('current')!;
      old.replaceWith(old.cloneNode(true));
      node.remove();
    });
    await expect(headings).toHaveCount(0);
    await expect(page.locator('#current')).not.toBeFocused();
    await expect(page.locator('#other')).not.toBeFocused();
  });

  test('re-registering resets stale pointer and pending-Tab closure state and preserves shortcut filtering', async ({ page }) => {
    await mountKeyboardFixture(page);

    const outcome = await page.evaluate(async () => {
      const moduleUrl = '/fc-keyboard.js';
      const keyboard = await import(moduleUrl);
      const root = document.getElementById('shell-root') as HTMLElement;
      const heading = document.getElementById('route-heading') as HTMLElement;
      const skipLink = root.querySelector(':scope > a.fc-skip-link[href]') as HTMLElement;
      const neutralBtn = document.getElementById('neutral-btn') as HTMLElement;
      const input = document.getElementById('editable-input') as HTMLInputElement;

      // Scenario A: pre-reconnect pointerdown on the heading clears announcedHeading and records pointerHeading.
      heading.focus();
      keyboard.registerShellKeyFilter(root);
      heading.dispatchEvent(new Event('pointerdown', { bubbles: true }));
      heading.focus();

      // Reconnect re-registers without prior unregister; announcedHeading must be freshly re-initialized.
      keyboard.registerShellKeyFilter(root);
      const tabAfterPointerReconnect = new KeyboardEvent('keydown', { key: 'Tab', bubbles: true, cancelable: true });
      heading.dispatchEvent(tabAfterPointerReconnect);
      const focusedSkipAfterPointerReconnect = document.activeElement === skipLink && tabAfterPointerReconnect.defaultPrevented;

      // Scenario B: pre-reconnect Tab leaves tabFocusPending = true without a matching focusin.
      neutralBtn.focus();
      neutralBtn.dispatchEvent(new KeyboardEvent('keydown', { key: 'Tab', bubbles: true, cancelable: true }));

      // Reconnect re-registers without prior unregister; tabFocusPending must be reset to false so route heading focusin announces.
      keyboard.registerShellKeyFilter(root);
      heading.focus();
      const tabAfterPendingTabReconnect = new KeyboardEvent('keydown', { key: 'Tab', bubbles: true, cancelable: true });
      heading.dispatchEvent(tabAfterPendingTabReconnect);
      const focusedSkipAfterPendingTabReconnect = document.activeElement === skipLink && tabAfterPendingTabReconnect.defaultPrevented;

      // Shortcut filter remains active and single-attached after reconnect:
      // Ctrl+K prevents default; bare letter in editable input stops propagation.
      neutralBtn.focus();
      const ctrlK = new KeyboardEvent('keydown', { key: 'k', ctrlKey: true, bubbles: true, cancelable: true });
      neutralBtn.dispatchEvent(ctrlK);

      let documentSawBareLetter = false;
      const spy = () => { documentSawBareLetter = true; };
      document.addEventListener('keydown', spy);
      input.focus();
      input.dispatchEvent(new KeyboardEvent('keydown', { key: 'g', bubbles: true, cancelable: true }));
      document.removeEventListener('keydown', spy);

      // Guard and idempotent teardown checks.
      keyboard.registerShellKeyFilter(null);
      keyboard.registerShellKeyFilter(undefined);
      keyboard.registerShellKeyFilter({});
      keyboard.unregisterShellKeyFilter(null);
      keyboard.unregisterShellKeyFilter(undefined);
      keyboard.unregisterShellKeyFilter(root);
      keyboard.unregisterShellKeyFilter(root);

      return {
        focusedSkipAfterPointerReconnect,
        focusedSkipAfterPendingTabReconnect,
        ctrlKPrevented: ctrlK.defaultPrevented,
        bareLetterStopped: !documentSawBareLetter,
      };
    });

    expect(outcome).toEqual({
      focusedSkipAfterPointerReconnect: true,
      focusedSkipAfterPendingTabReconnect: true,
      ctrlKPrevented: true,
      bareLetterStopped: true,
    });
  });
});
