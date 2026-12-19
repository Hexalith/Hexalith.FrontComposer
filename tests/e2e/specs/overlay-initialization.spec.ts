import { expect, test } from '../fixtures/index.js';
import { CounterPage } from '../page-objects/counter.page.js';

test.describe('Deferred Fluent modal initialization', () => {
  test.beforeEach(async ({ page }) => {
    await page.addInitScript(() => {
      window.localStorage.clear();
      window.sessionStorage.clear();
      const probeWindow = window as Window & { __fcDeferredFrameMs?: number };
      const requestFrame = window.requestAnimationFrame.bind(window);
      // Fluent captures requestAnimationFrame during module load. Delay its initial bindings
      // selectively after hydration to reproduce a busy browser exceeding the 150ms correction.
      window.requestAnimationFrame = callback => requestFrame(timestamp => {
        const delay = probeWindow.__fcDeferredFrameMs ?? 0;
        if (delay > 0) setTimeout(() => callback(timestamp), delay);
        else callback(timestamp);
      });
    });
    const counter = new CounterPage(page);
    await counter.goto();
    await expect(counter.heading).toBeFocused();
  });

  test('dialog title survives its deferred native attribute bindings', async ({ page }) => {
    const initiallyLabeled = await page.evaluate(async () => {
      const modulePath = '/_content/Hexalith.FrontComposer.Shell/js/fc-focus.js';
      const focus = await import(modulePath);
      const probeWindow = window as Window & { __fcDeferredFrameMs?: number };
      probeWindow.__fcDeferredFrameMs = 400;
      const host = document.createElement('fluent-dialog');
      host.setAttribute('type', 'alert');
      host.innerHTML = '<h2 id="fc-deferred-dialog-title">Deferred dialog title</h2>'
        + '<div id="fc-deferred-dialog-description" data-testid="fc-deferred-dialog">Deferred dialog description</div>';
      document.body.append(host);
      const labeled = focus.labelDialog('fc-deferred-dialog', 'fc-deferred-dialog-title', 'fc-deferred-dialog-description');
      await new Promise<void>(resolve => requestAnimationFrame(() => resolve()));
      probeWindow.__fcDeferredFrameMs = 0;
      (host as HTMLElement & { show: () => void }).show();
      return labeled;
    });

    expect(initiallyLabeled).toBe(true);
    const modal = page.getByRole('alertdialog');
    await expect(modal).toBeVisible();
    await expect(modal).toHaveAttribute('aria-labelledby', 'fc-deferred-dialog-title');
    await expect(modal).toHaveAccessibleName('Deferred dialog title');
    await expect(modal).toHaveAccessibleDescription('Deferred dialog description');
  });

  test('palette entry waits for modal opening and retains later keyboard focus', async ({ page }) => {
    await page.evaluate(() => {
      const Dialog = customElements.get('fluent-dialog')!;
      const show = Dialog.prototype.show as (this: HTMLElement) => void;
      const probeWindow = window as Window & { __fcDelayedShowCount?: number };
      probeWindow.__fcDelayedShowCount = 0;
      Dialog.prototype.show = function (this: HTMLElement): void {
        probeWindow.__fcDelayedShowCount = (probeWindow.__fcDelayedShowCount ?? 0) + 1;
        setTimeout(() => show.call(this), 400);
      };
    });

    await page.getByTestId('fc-palette-trigger').click();
    const search = page.getByTestId('fc-palette-search').locator('input');
    await expect(search).toBeFocused();
    await expect.poll(() => page.evaluate(() => (window as Window & { __fcDelayedShowCount?: number }).__fcDelayedShowCount ?? 0)).toBeGreaterThanOrEqual(1);
    await search.pressSequentially('Configure');
    await expect(search).toHaveValue('Configure');

    // Move focus to another control inside the open modal, then fire late palette-entry
    // callbacks (focusElement + toggle) to verify they never steal operator focus back.
    await page.getByTestId('fc-palette-root').evaluate(root => {
      const button = document.createElement('button');
      button.textContent = 'Deferred modal keyboard target';
      button.setAttribute('data-testid', 'fc-deferred-keyboard-target');
      root.append(button);
    });
    await page.keyboard.press('Tab');
    const keyboardTarget = page.getByTestId('fc-deferred-keyboard-target');
    await expect(keyboardTarget).toBeFocused();
    const lateCallbacksRan = await page.evaluate(async () => {
      const modulePath = '/_content/Hexalith.FrontComposer.Shell/js/fc-keyboard.js';
      const keyboard = await import(modulePath);
      const searchHost = document.querySelector<HTMLElement>('[data-testid="fc-palette-search"]');
      const dialogHost = searchHost?.closest('fluent-dialog');
      if (!searchHost || !dialogHost) return false;
      keyboard.focusElement(searchHost);
      dialogHost.dispatchEvent(new CustomEvent('toggle', { detail: { newState: 'open' } }));
      await new Promise<void>(resolve => requestAnimationFrame(() => resolve()));
      return true;
    });
    expect(lateCallbacksRan).toBe(true);
    await expect(keyboardTarget).toBeFocused();

    await page.keyboard.press('Escape');
    await expect(page.getByTestId('fc-palette-root')).toHaveCount(0);
    await expect(page.getByTestId('fc-palette-trigger')).toBeFocused();
  });
});
