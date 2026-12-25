import { expect, test } from '@playwright/test';
import { liveRegion, observeAnnouncements, observeLiveWrites, observeStatus, observeSummaryFocus } from '../helpers/announcement-observers.js';
import { observeCommandFocus } from '../helpers/command-focus.js';

test('prompt removal distinguishes the fourth reverse Tab landing from its completion', async ({ page }) => {
  await page.setContent('<main><input name="Note"><input><input><button type="submit">Submit</button></main>');
  const root = page.locator('main');
  const log = await observeCommandFocus(root);
  await root.evaluate(node => node.insertAdjacentHTML('beforeend', '<button data-testid="fc-refresh-action">Start over</button>'));
  await page.getByTestId('fc-refresh-action').focus();
  for (let i = 0; i < 3; i++) await page.keyboard.press('Shift+Tab');
  await page.keyboard.down('Shift');
  await page.keyboard.down('Tab');
  const note = page.locator('[name="Note"]');
  await expect(note).toBeFocused();
  await page.getByTestId('fc-refresh-action').evaluate(node => node.remove());
  await page.keyboard.up('Tab');
  await page.keyboard.up('Shift');
  expect(await note.evaluate((node, atRemoval) => node === atRemoval.active, log)).toBe(true);
  expect(await log.evaluate(sample => sample.completed)).toEqual(Array(3).fill('Shift+Tab'));
  expect(await log.evaluate(sample => sample.events.map(e => e.event).filter(e => e !== 'frame').slice(-3))).toEqual([
    'removed', 'keyup Shift+Tab', 'keyup Shift',
  ]);
});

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

test('inserted alerts below a muted branch speak independently of the outer owner', async ({ page }) => {
  await page.setContent('<main></main>');
  const surface = page.locator('main');
  const messages = await observeLiveWrites(surface);
  await surface.evaluate(root => {
    root.innerHTML = '<div role="status">Outer<span aria-live="off">Muted<b role="alert">Nested alert</b></span></div>';
    root.firstElementChild!.insertAdjacentHTML('beforeend', '<span aria-live="off">Silent<b role="alert">Another</b></span>');
    root.replaceChildren();
  });
  expect(await messages()).toEqual(['Outer', 'Nested alert', 'Another']);
});

test('the owner count includes empty implicit live regions and excludes muted ones', async ({ page }) => {
  await page.setContent(owner + '<div role="status"></div><div role="log"></div><output></output>'
    + '<output aria-live="off"></output><div role="alert" aria-live="off"></div>');
  await expect(page.locator(liveRegion)).toHaveCount(4);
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

const statusSelector = '[data-testid="fc-surface-status"]';

test('a late owner cannot mute and restore itself in the insertion batch', async ({ page }) => {
  await page.setContent('<main></main>');
  const surface = page.locator('main');
  const log = await observeAnnouncements(surface, statusSelector);
  await surface.evaluate((root, html) => {
    root.innerHTML = html;
    const node = root.firstElementChild!;
    node.setAttribute('aria-live', 'off');
    node.textContent = 'silent';
    node.setAttribute('aria-live', 'polite');
    node.textContent = 'spoken';
  }, owner);
  expect(await log.evaluate(log => log.stable())).toBe(false);
  expect(await log.evaluate(log => log.revisions.map(r => r.text))).toEqual(['spoken']);
});

for (const [kind, html] of [['existing', owner + owner], ['nested', owner.replace('</div>', owner + '</div>')]]) {
  test(`rejects ${kind} duplicate owners even if removed before sampling`, async ({ page }) => {
    await page.setContent(html);
    const log = await observeAnnouncements(page.locator('body'), statusSelector);
    await page.locator(statusSelector).last().evaluate(node => node.remove());
    expect(await log.evaluate(log => log.stable())).toBe(false);
  });
}

test('a newly inserted nested owner invalidates the single owner', async ({ page }) => {
  await page.setContent(owner);
  const log = await observeAnnouncements(page.locator('body'), statusSelector);
  await page.locator(statusSelector).evaluate((node, html) => { node.innerHTML = html; }, owner);
  expect(await log.evaluate(log => log.stable())).toBe(false);
});

test('each write uses the role and live boundary at mutation time', async ({ page }) => {
  await page.setContent('<main></main>');
  const surface = page.locator('main');
  const messages = await observeLiveWrites(surface);
  await surface.evaluate(root => {
    root.innerHTML = '<div role="log">first</div>';
    const node = root.firstElementChild!;
    node.removeAttribute('role');
    node.textContent = 'quiet';
    node.setAttribute('aria-live', 'assertive');
    node.innerHTML = 'second<span aria-live="off">ignored</span>';
    node.querySelector('span')!.firstChild!.nodeValue = 'also ignored';
    node.setAttribute('aria-live', 'off');
    node.textContent = 'still quiet';
    node.removeAttribute('aria-live');
    node.setAttribute('role', 'alert');
    node.textContent = 'last';
  });
  expect(await messages()).toEqual(['first', 'second', 'last']);
});

test('edits in a detached owner count only on reattachment', async ({ page }) => {
  await page.setContent(owner);
  const messages = await observeLiveWrites(page.locator('body'));
  await page.locator(statusSelector).evaluate(node => {
    node.textContent = 'before';
    node.remove();
    node.firstChild!.nodeValue = 'detached';
    node.textContent = 'reattached';
    document.body.append(node);
    node.textContent = 'after';
  });
  expect(await messages()).toEqual(['before', 'reattached', 'after']);
});

for (const removed of ['main', 'section']) {
  test(`moving the entire ${removed} interrupts the owner and excludes detached edits`, async ({ page }) => {
    await page.setContent(`<main><section>${owner}</section></main>`);
    const surface = page.locator('section');
    const log = await observeAnnouncements(surface, statusSelector);
    const messages = await observeLiveWrites(surface);
    await page.locator(removed).evaluate(root => {
      const parent = root.parentNode!;
      const status = root.querySelector('[role="status"]')!;
      status.textContent = 'before';
      root.remove();
      status.textContent = 'detached';
      status.textContent = 'reattached';
      parent.appendChild(root);
      status.textContent = 'after';
    });
    expect(await messages()).toEqual(['before', 'reattached', 'after']);
    expect(await log.evaluate(log => log.stable())).toBe(false);
  });
}

test('the surface itself can own live text and stop flushes pending records once', async ({ page }) => {
  await page.setContent(owner);
  const log = await observeAnnouncements(page.locator(statusSelector), statusSelector);
  expect(await log.evaluate(log => log.stable())).toBe(true);
  await log.evaluate(log => {
    const node = document.body.firstElementChild!;
    node.textContent = 'final';
    log.stop();
    log.stop();
    node.textContent = 'ignored';
  });
  expect(await log.evaluate(log => log.revisions.map(r => r.text))).toEqual(['final']);
});

test('an announcement without input never satisfies a debounce interval', async ({ page }) => {
  await page.setContent(owner);
  const log = await observeAnnouncements(page.locator('body'), statusSelector);
  await page.waitForFunction(() => performance.now() >= 250);
  await page.locator(statusSelector).evaluate(node => { node.textContent = 'unprompted'; });
  expect(await log.evaluate(log => log.revisions[0].delay)).toBeLessThan(0);
});

test('waitFromMessage uses the observed write time and rejects absent messages', async ({ page }) => {
  await page.setContent(owner);
  const { status, waitFromMessage } = await observeStatus(page.locator('body'));
  await expect(waitFromMessage('missing', 0)).rejects.toThrow('Missing announcement: missing');
  const start = await status.evaluate(node => {
    const time = performance.now();
    node.textContent = 'ready';
    return time;
  });
  await waitFromMessage('ready', 100);
  expect(await page.evaluate(() => performance.now()) - start).toBeGreaterThanOrEqual(99);
});

test('summary focus snapshots ordered ID references and linked and unlinked errors', async ({ page }) => {
  await page.setContent('<div id="a">First</div><div id="b">Second</div>'
    + '<section tabindex="-1" data-testid="fc-validation-summary" aria-labelledby="b  a" aria-describedby="a missing b">'
    + '<ul><li><a data-fc-validation-target="field">Amount</a></li><li>Invalid combination</li></ul></section>');
  const summaries = await observeSummaryFocus(page);
  await page.getByTestId('fc-validation-summary').evaluate(node => {
    (node as HTMLElement).focus();
    node.replaceChildren();
  });
  expect(await summaries()).toEqual([{ title: 'Second First', description: 'First Second',
    errors: ['Amount', 'Invalid combination'], live: false }]);
});
