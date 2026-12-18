import { expect, test } from '@playwright/test';
import { observeAnnouncements, observeLiveWrites, observeStatus } from '../helpers/announcement-observers.js';

const owner = '<div role="status" aria-live="polite" data-testid="fc-surface-status"></div>';

test('live writes retain transient values, replacements and nested insertions in mutation order', async ({ page }) => {
  await page.setContent('<main></main>');
  const surface = page.locator('main');
  const messages = await observeLiveWrites(surface);
  await surface.evaluate((root, html) => {
    root.innerHTML = html.replace('</div>', '<span>first</span></div>');
    root.innerHTML = html.replace('</div>', '<span>second</span></div>');
    const text = root.querySelector('span')!.firstChild as Text;
    text.data = 'third';
    text.data = 'third';
    text.data = '';
    root.innerHTML = html;
    const revision = document.createElement('span');
    root.firstChild!.appendChild(revision);
    revision.append('nested');
    revision.textContent = 'nested';
  }, owner);
  expect(await messages()).toEqual(['first', 'second', 'third', 'third', 'nested', 'nested']);
});

test('a populated section reports live siblings in document order', async ({ page }) => {
  await page.setContent('<main></main>');
  const surface = page.locator('main');
  const messages = await observeLiveWrites(surface);
  await surface.evaluate(root => {
    root.innerHTML = '<section><div role="status">A</div><div role="alert">B</div></section>';
  });
  expect(await messages()).toEqual(['A', 'B']);
});

test('the palette observer catches replacement after initial insertion', async ({ page }) => {
  await page.setContent('<main></main>');
  const surface = page.locator('main');
  const writes = await observeAnnouncements(surface, '[data-testid="fc-palette-live"]');
  await surface.evaluate(root => {
    root.innerHTML = '<div aria-live="polite" data-testid="fc-palette-live">first</div>';
  });
  expect(await writes.evaluate(log => log.stable())).toBe(true);
  await surface.evaluate(root => {
    root.innerHTML = '<div aria-live="polite" data-testid="fc-palette-live">replacement</div>';
  });
  expect(await writes.evaluate(log => log.stable())).toBe(false);
  expect(await writes.evaluate(log => log.revisions.map(revision => revision.text))).toEqual(['first', 'replacement']);
});

test('status records each edit, including identical writes, and ignores unchanged renders', async ({ page }) => {
  await page.setContent(owner);
  const { status, messages } = await observeStatus(page.locator('body'));
  await status.evaluate(node => {
    node.innerHTML = '<span data-message-revision="1">first</span>';
    const text = node.firstChild!.firstChild as Text;
    text.data = 'second';
    text.data = 'second';
    text.data = '';
    node.innerHTML = '<span data-message-revision="2">again</span>';
    node.innerHTML = '<span data-message-revision="3">again</span>';
  });
  const expected = ['first', 'second', 'second', 'again', 'again'];
  expect(await messages()).toEqual(expected);
  await status.evaluate(node => node.classList.add('rendered'));
  expect(await messages()).toEqual(expected);
});

for (const change of ['detach', 'duplicate', 'mute']) {
  test(`status detects transient owner changes (${change})`, async ({ page }) => {
    await page.setContent(owner);
    const { status, messages } = await observeStatus(page.locator('body'));
    await status.evaluate((node, change) => {
      if (change === 'detach') {
        node.remove();
        document.body.append(node);
      } else if (change === 'duplicate') {
        const duplicate = node.cloneNode(true) as Element;
        node.after(duplicate);
        duplicate.remove();
      } else {
        node.setAttribute('aria-live', 'off');
        node.setAttribute('aria-live', 'polite');
      }
    }, change);
    await expect(messages()).rejects.toThrow();
  });
}
