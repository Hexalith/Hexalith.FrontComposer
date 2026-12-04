import { readFile } from 'node:fs/promises';

import { expect, test } from '@playwright/test';
import type { Page } from '@playwright/test';

async function mountFieldFixture(page: Page) {
  const source = await readFile(new URL('../../../src/Hexalith.FrontComposer.Shell/wwwroot/js/fc-focus.js', import.meta.url), 'utf8');
  await page.setContent(`
    <div id="field-root">
      <fluent-text-input id="editor" data-fc-validation-field data-fc-description-proxy
                         aria-describedby="reason"></fluent-text-input>
    </div>
    <p id="reason">Initial reason</p>
    <p id="help">Existing guidance</p>`);
  return source;
}

async function observeNativeInput(page: Page, upgradeImmediately = true) {
  const source = await mountFieldFixture(page);
  const installed = await page.evaluate(async ({ script, upgrade }) => {
    if (upgrade) {
      document.getElementById('editor')!.attachShadow({ mode: 'open' }).innerHTML = '<input aria-label="Confirmation name">';
    }
    const focus = await import('data:text/javascript;charset=utf-8,' + encodeURIComponent(script));
    return focus.observeFieldAccessibility('field-root');
  }, { script: source, upgrade: upgradeImmediately });
  expect(installed).toBe(true);
  return page.getByRole('textbox', { name: 'Confirmation name' });
}

test('native description follows updated references and their external text', async ({ page }) => {
  const input = await observeNativeInput(page);
  await expect(input).toHaveAttribute('aria-describedby', 'editor-accessible-description');
  await expect(input).toHaveAccessibleDescription('Initial reason');

  await page.locator('#reason').evaluate(reason => { reason.firstChild!.nodeValue = 'Updated reason'; });
  await expect(input).toHaveAccessibleDescription('Updated reason');

  await page.locator('#editor').evaluate(editor => editor.setAttribute('aria-describedby', 'help reason help'));
  await expect(input).toHaveAccessibleDescription('Existing guidance Updated reason');

  await page.locator('#help').evaluate(help => { help.firstChild!.nodeValue = 'Updated guidance'; });
  await expect(input).toHaveAccessibleDescription('Updated guidance Updated reason');

  await page.locator('#editor').evaluate(editor => editor.removeAttribute('aria-describedby'));
  await expect(input).not.toHaveAttribute('aria-describedby');
  await expect(page.locator('#editor-accessible-description')).toHaveCount(0);
});

test('native description follows late, replaced, and renamed external targets', async ({ page }) => {
  const input = await observeNativeInput(page);
  await page.locator('#editor').evaluate(editor => editor.setAttribute('aria-describedby', 'reason late'));
  await expect(input).toHaveAccessibleDescription('Initial reason');

  await page.evaluate(() => {
    const branch = document.createElement('section');
    branch.innerHTML = '<p id="late">Late guidance</p>';
    document.body.append(branch);
  });
  await expect(input).toHaveAccessibleDescription('Initial reason Late guidance');

  await page.locator('#reason').evaluate(reason => {
    const replacement = document.createElement('p');
    replacement.id = reason.id;
    replacement.textContent = 'Replacement reason';
    reason.replaceWith(replacement);
  });
  await expect(input).toHaveAccessibleDescription('Replacement reason Late guidance');

  await page.locator('#reason').evaluate(reason => { reason.firstChild!.nodeValue = 'Edited replacement'; });
  await expect(input).toHaveAccessibleDescription('Edited replacement Late guidance');

  await page.locator('#late').evaluate(late => { late.id = 'not-referenced'; });
  await expect(input).toHaveAccessibleDescription('Edited replacement');

  await page.locator('#reason').evaluate(reason => reason.remove());
  await expect(input).not.toHaveAttribute('aria-describedby');

  await page.locator('#not-referenced').evaluate(late => { late.id = 'late'; });
  await expect(input).toHaveAccessibleDescription('Late guidance');
});

test('explicit description references survive a delayed editor upgrade', async ({ page }) => {
  const input = await observeNativeInput(page, false);
  const editor = page.locator('#editor');
  await expect(editor).toHaveAttribute('aria-describedby', 'reason');
  await editor.evaluate(host => host.setAttribute('aria-describedby', 'help'));

  await page.evaluate(() => {
    customElements.define('fluent-text-input', class extends HTMLElement {
      constructor() {
        super();
        this.attachShadow({ mode: 'open' }).innerHTML = '<input aria-label="Confirmation name">';
      }
    });
  });

  await expect(input).toHaveAccessibleDescription('Existing guidance');
  await expect(editor).toHaveAttribute('aria-describedby', 'help');
});

test('a detached field observer cannot resubscribe after the same field root returns', async ({ page }) => {
  const source = await mountFieldFixture(page);
  const outcome = await page.evaluate(async script => {
    const focus = await import('data:text/javascript;charset=utf-8,' + encodeURIComponent(script));
    const root = document.getElementById('field-root')!;
    const original = document.getElementById('reason')!;
    const replacement = document.createElement('p');
    replacement.id = original.id;
    replacement.textContent = 'Current guidance';

    const frames: FrameRequestCallback[] = [];
    const nativeFrame = window.requestAnimationFrame;
    const NativeObserver = window.MutationObserver;
    let originalDisconnections = 0;
    let replacementSubscriptions = 0;
    window.requestAnimationFrame = callback => frames.push(callback);
    window.MutationObserver = class extends NativeObserver {
      private readonly targets = new Set<Node>();

      override observe(target: Node, options?: MutationObserverInit): void {
        this.targets.add(target);
        if (target === replacement) replacementSubscriptions += 1;
        super.observe(target, options);
      }

      override disconnect(): void {
        if (this.targets.has(original)) originalDisconnections += 1;
        this.targets.clear();
        super.disconnect();
      }
    };

    try {
      const installed = focus.observeFieldAccessibility(root);
      customElements.define('fluent-text-input', class extends HTMLElement {
        constructor() {
          super();
          this.attachShadow({ mode: 'open' }).innerHTML = '<input aria-label="Confirmation name">';
        }
      });
      await Promise.resolve();
      const delayedFrames = frames.splice(0);

      root.remove();
      await Promise.resolve();
      original.replaceWith(replacement);
      document.body.append(root);
      const reinstalled = focus.observeFieldAccessibility(root);
      for (const frame of delayedFrames) frame(performance.now());
      await Promise.resolve();

      return {
        installed,
        reinstalled,
        delayedFrames: delayedFrames.length,
        originalDisconnections,
        replacementSubscriptions,
      };
    } finally {
      window.requestAnimationFrame = nativeFrame;
      window.MutationObserver = NativeObserver;
    }
  }, source);

  expect(outcome).toEqual({
    installed: true,
    reinstalled: true,
    delayedFrames: 1,
    originalDisconnections: 1,
    replacementSubscriptions: 1,
  });
  await expect(page.getByRole('textbox', { name: 'Confirmation name' })).toHaveAccessibleDescription('Current guidance');
});
