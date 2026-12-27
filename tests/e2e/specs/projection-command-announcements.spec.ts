import type { Locator } from '@playwright/test';

import { expect, test } from '../fixtures/index.js';
import { liveRegion, observeLiveWrites, observeStatus } from '../helpers/announcement-observers.js';
import { useCounterHost } from '../helpers/counter-host.js';
import { observeCommandFocus } from '../helpers/command-focus.js';
import { captureKeyboardFocus, expectFocusVisible, expectKeyboardFocus, expectKeyboardPalette, expectSurfaceContrast, pressWithoutHorizontalScroll } from '../helpers/responsive-accessibility.js';
import { expectFieldValue, fieldByLabel, fillFieldByLabel } from '../helpers/fluent-fields.js';

test.describe('Story 13.4: projection and command announcements', () => {
  test('server revision adopts text already rendered by Blazor without duplicate mutation', async ({ page }) => {
    await page.goto('/counter');
    await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
    await page.evaluate(async () => {
      const modulePath: string = '/_content/Hexalith.FrontComposer.Shell/js/fc-connectivity.js';
      const connectivity = await import(modulePath);
      const host = document.createElement('div');
      host.id = 'story13-server-revision';
      host.setAttribute('data-fc-connectivity-binding', 'server-revision');
      host.innerHTML = '<div role="status" data-fc-status-revision="1" data-fc-status-message="Loading.">'
        + '<span data-fc-browser-status>Loading.</span></div>';
      document.querySelector('.fc-shell-root')!.append(host);
      host.dataset.mutations = '0';
      new MutationObserver(() => {
        host.dataset.mutations = String(Number(host.dataset.mutations) + 1);
      }).observe(host.querySelector('[data-fc-browser-status]')!, { childList: true, subtree: true, characterData: true });
      connectivity.watchConnectivity({ invokeMethodAsync: () => Promise.resolve() }, host, 'You are offline.');
      const status = host.querySelector('[data-fc-status-revision]')!;
      const text = host.querySelector('[data-fc-browser-status]')!;
      text.textContent = 'Loaded.';
      status.setAttribute('data-fc-status-message', 'Loaded.');
      status.setAttribute('data-fc-status-revision', '2');
    });
    const host = page.locator('#story13-server-revision');
    await expect(host.locator('[data-fc-browser-status]')).toHaveText('Loaded.');
    await expect(host).toHaveAttribute('data-mutations', '1');
    await page.evaluate(async () => {
      const host = document.querySelector<HTMLElement>('#story13-server-revision')!;
      const modulePath: string = '/_content/Hexalith.FrontComposer.Shell/js/fc-connectivity.js';
      const connectivity = await import(modulePath);
      connectivity.unwatchConnectivityBinding(host, 'server-revision');
      host.remove();
    });
  });

  test('initial offline watcher preserves identical status and later episode speaks', async ({ page }) => {
    await page.goto('/counter');
    await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
    await page.evaluate(async () => {
      const modulePath: string = '/_content/Hexalith.FrontComposer.Shell/js/fc-connectivity.js';
      await import(modulePath);
    });
    const offlineCopy = 'You are offline. Data cannot be refreshed.';
    try {
      await page.context().setOffline(true);
      await page.evaluate(async (copy) => {
        const host = document.createElement('div');
        host.id = 'story13-initial-offline';
        host.setAttribute('data-fc-connectivity-binding', 'initial-offline');
        host.innerHTML = '<div data-fc-browser-offline></div><div role="status" data-fc-status-revision="1" '
          + `data-fc-status-message="${copy}"><span data-fc-browser-status>${copy}</span></div>`;
        document.querySelector('.fc-shell-root')!.append(host);
        const target = host.querySelector('[data-fc-browser-status]')!;
        host.dataset.mutations = '0';
        new MutationObserver(() => { host.dataset.mutations = String(Number(host.dataset.mutations) + 1); })
          .observe(target, { childList: true, subtree: true, characterData: true });
        const modulePath: string = '/_content/Hexalith.FrontComposer.Shell/js/fc-connectivity.js';
        const connectivity = await import(modulePath);
        connectivity.watchConnectivity({ invokeMethodAsync: () => Promise.resolve() }, host, copy);
      }, offlineCopy);
      await expect(page.locator('#story13-initial-offline [data-fc-browser-status]')).toHaveText(offlineCopy);
      await expect(page.locator('#story13-initial-offline')).toHaveAttribute('data-mutations', '0');
      await page.locator('#story13-initial-offline [data-fc-status-revision]').evaluate((status) => {
        status.setAttribute('data-fc-status-message', 'Checking for updates.');
        status.setAttribute('data-fc-status-revision', '2');
      });
      await expect(page.locator('#story13-initial-offline [data-fc-browser-status]')).toHaveText(offlineCopy);
      await expect(page.locator('#story13-initial-offline')).toHaveAttribute('data-mutations', '0');
      await page.context().setOffline(false);
      await page.context().setOffline(true);
      await expect.poll(async () => Number(await page.locator('#story13-initial-offline').getAttribute('data-mutations')))
        .toBeGreaterThan(0);
      await expect(page.locator('#story13-initial-offline [data-fc-browser-status]')).toHaveText(offlineCopy);
    } finally {
      await page.context().setOffline(false);
      await page.evaluate(async () => {
        const host = document.querySelector<HTMLElement>('#story13-initial-offline');
        if (!host) return;
        const modulePath: string = '/_content/Hexalith.FrontComposer.Shell/js/fc-connectivity.js';
        const connectivity = await import(modulePath);
        connectivity.unwatchConnectivityBinding(host, 'initial-offline');
        host.remove();
      });
    }
  });

  test('browser status restores unchanged server fallback after offline and online', async ({ page }) => {
    await page.goto('/counter');
    await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
    await page.evaluate(async () => {
      const modulePath: string = '/_content/Hexalith.FrontComposer.Shell/js/fc-connectivity.js';
      const connectivity = await import(modulePath);
      const host = document.createElement('div');
      host.id = 'story13-connectivity-replay';
      host.setAttribute('data-fc-connectivity-binding', 'replay');
      host.innerHTML = '<div data-fc-server-connectivity><span data-testid="fc-projection-connection-status"></span></div>'
        + '<div data-fc-browser-offline hidden><span data-testid="fc-browser-offline-status">You are offline. Data cannot be refreshed.</span></div>'
        + '<div role="status" data-fc-status-revision="7" data-fc-status-fallback="true" '
        + 'data-fc-status-message="Live updates are unavailable. Checking for updates.">'
        + '<span data-fc-browser-status>Live updates are unavailable. Checking for updates.</span></div>'
        + '<p data-fc-browser-stale data-fc-stale-key="projection:replay" data-fc-cached-result="read-1" hidden>Cached data</p>';
      document.querySelector('.fc-shell-root')!.append(host);
      host.dataset.initialMutations = '0';
      const observer = new MutationObserver(() => {
        host.dataset.initialMutations = String(Number(host.dataset.initialMutations) + 1);
      });
      observer.observe(host.querySelector('[data-fc-browser-status]')!, { childList: true, subtree: true, characterData: true });
      host.dataset.callbackCount = '0';
      const reference = { invokeMethodAsync: () => {
        host.dataset.callbackCount = String(Number(host.dataset.callbackCount) + 1);
        return Promise.resolve();
      } };
      const firstId = connectivity.watchConnectivity(reference, host, 'You are offline. Data cannot be refreshed.');
      const retryId = connectivity.watchConnectivity(reference, host, 'You are offline. Data cannot be refreshed.');
      host.dataset.watchId = String(firstId);
      host.dataset.retryId = String(retryId);
    });
    const status = page.locator('#story13-connectivity-replay [role="status"]');
    await expect(status).toHaveText('Live updates are unavailable. Checking for updates.');
    await expect(page.locator('#story13-connectivity-replay')).toHaveAttribute('data-initial-mutations', '0');
    await expect(page.locator('#story13-connectivity-replay')).toHaveAttribute('data-retry-id', await page.locator('#story13-connectivity-replay').getAttribute('data-watch-id') ?? '');
    try {
      await page.context().setOffline(true);
      await expect(status).toHaveText('You are offline. Data cannot be refreshed.');
      await expect(page.locator('#story13-connectivity-replay')).toHaveAttribute('data-callback-count', '1');
      await expect(page.locator('#story13-connectivity-replay [data-fc-browser-stale]')).toBeVisible();
      await status.locator('[data-fc-browser-status]').evaluate((span) => {
        span.textContent = 'Live updates are unavailable. Checking for updates.';
      });
      await expect(status).toHaveText('You are offline. Data cannot be refreshed.');
      await page.context().setOffline(false);
      await expect(status).toHaveText('Live updates are unavailable. Checking for updates.');
      const stale = page.locator('#story13-connectivity-replay [data-fc-browser-stale]');
      await expect(stale).toBeVisible();
      await stale.evaluate((label) => {
        const replacement = label.cloneNode(true) as HTMLElement;
        replacement.hidden = true;
        label.replaceWith(replacement);
      });
      await expect(stale).toBeVisible();
      await stale.evaluate((label) => label.setAttribute('data-fc-cached-result', 'read-2'));
      await expect(stale).toBeHidden();
      await status.evaluate((node) => {
        node.setAttribute('data-fc-status-message', 'Data refreshed.');
        node.setAttribute('data-fc-status-revision', '8');
        node.setAttribute('data-fc-status-fallback', 'false');
      });
      await expect(status).toHaveText('Data refreshed.');
      await page.context().setOffline(true);
      await expect(status).toHaveText('You are offline. Data cannot be refreshed.');
      await page.context().setOffline(false);
      await expect(status).toBeEmpty();

      // The native browser can mask a terminal server update before its offline callback reaches Blazor.
      await page.context().setOffline(true);
      await expect(status).toHaveText('You are offline. Data cannot be refreshed.');
      const terminalCopy = 'Live updates are unavailable.';
      const host = page.locator('#story13-connectivity-replay');
      const terminalBanner = host.locator('[data-fc-server-connectivity]');
      await status.evaluate((node, copy) => {
        const host = node.parentElement!;
        host.setAttribute('data-fc-terminal-epoch', '1');
        host.setAttribute('data-fc-terminal-message', copy);
        host.querySelector('[data-fc-server-connectivity] span')!.textContent = copy;
        node.setAttribute('data-fc-status-message', copy);
        node.setAttribute('data-fc-status-revision', '9');
      }, terminalCopy);
      await expect(terminalBanner).toBeHidden();
      await expect(host.getByTestId('fc-projection-connection-status')).toBeVisible();
      await expect(status).toHaveText('You are offline. Data cannot be refreshed.');
      await page.context().setOffline(false);
      await expect(host.getByTestId('fc-projection-connection-status')).toHaveText(terminalCopy);
      await expect(terminalBanner).toBeVisible();
      await expect(status).toHaveText(terminalCopy);

      const fallbackCopy = 'Live updates are unavailable. Checking for updates.';
      await status.evaluate((node, copy) => {
        const host = node.parentElement!;
        host.removeAttribute('data-fc-terminal-epoch');
        host.querySelector('[data-fc-server-connectivity] span')!.textContent = copy;
        node.setAttribute('data-fc-status-fallback', 'true');
        node.setAttribute('data-fc-status-message', copy);
        node.setAttribute('data-fc-status-revision', '10');
      }, fallbackCopy);
      await expect(status).toHaveText(fallbackCopy);
      await status.evaluate((node, copy) => {
        const host = node.parentElement!;
        // The restored marker and canceled fallback revision arrive in the same render.
        host.setAttribute('data-fc-terminal-epoch', '1');
        host.querySelector('[data-fc-server-connectivity] span')!.textContent = copy;
        node.setAttribute('data-fc-status-fallback', 'false');
        node.setAttribute('data-fc-status-message', '');
        node.setAttribute('data-fc-status-revision', '11');
      }, terminalCopy);
      await expect(terminalBanner).toHaveText(terminalCopy);
      await expect(status).toBeEmpty();

      await page.context().setOffline(true);
      await expect(status).toHaveText('You are offline. Data cannot be refreshed.');
      await page.context().setOffline(false);
      await expect(status).toBeEmpty();
      await status.evaluate(node => node.parentElement!.setAttribute('data-fc-terminal-epoch', '2'));
      await expect(status).toHaveText(terminalCopy);
    } finally {
      await page.context().setOffline(false);
      await page.evaluate(async () => {
        const host = document.querySelector<HTMLElement>('#story13-connectivity-replay');
        if (!host) return;
        const modulePath: string = '/_content/Hexalith.FrontComposer.Shell/js/fc-connectivity.js';
        const connectivity = await import(modulePath);
        connectivity.unwatchConnectivityBinding(host, 'replay');
        host.remove();
      });
    }
  });

  test('browser stale label waits for the cached page read, including an unchanged read', async ({ page }) => {
    await page.goto('/counter');
    await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
    await page.evaluate(async () => {
      const modulePath: string = '/_content/Hexalith.FrontComposer.Shell/js/fc-connectivity.js';
      const connectivity = await import(modulePath);
      const host = document.createElement('div');
      host.id = 'story13-page-freshness';
      host.setAttribute('data-fc-connectivity-binding', 'page-freshness');
      host.innerHTML = '<div role="status"><span data-fc-browser-status></span></div>'
        + '<p data-fc-browser-stale data-fc-stale-key="projection:page" '
        + 'data-fc-cached-result="pages:0|0:1|500:1" hidden>Cached rows may be old.</p>';
      document.querySelector('.fc-shell-root')!.append(host);
      connectivity.watchConnectivity({ invokeMethodAsync: () => Promise.resolve() }, host, 'You are offline.');
    });
    const stale = page.locator('#story13-page-freshness [data-fc-browser-stale]');
    try {
      await page.context().setOffline(true);
      await expect(stale).toBeVisible();
      await page.context().setOffline(false);
      await expect(stale).toBeVisible();
      await stale.evaluate(label => label.setAttribute('data-fc-cached-result', 'pages:0|0:1|500:2'));
      await expect(stale).toBeVisible();
      await stale.evaluate(label => label.setAttribute('data-fc-cached-result', 'pages:500|0:1|500:2'));
      await expect(stale).toBeHidden();
      await stale.evaluate(label => label.setAttribute('data-fc-cached-result', 'pages:0|0:1|500:2'));
      await expect(stale).toBeVisible();
      await stale.evaluate(label => label.setAttribute('data-fc-cached-result', 'pages:0|0:2|500:2'));
      await expect(stale).toBeHidden();
      await page.context().setOffline(true);
      await expect(stale).toBeVisible();
      await page.context().setOffline(false);
      await stale.evaluate(label => label.setAttribute('data-fc-cached-result', 'pages:500|0:2|500:2'));
      await expect(stale).toBeVisible();
      await stale.evaluate(label => label.setAttribute('data-fc-cached-result', 'pages:500|0:3|500:2'));
      await expect(stale).toBeVisible();
      await stale.evaluate(label => label.setAttribute('data-fc-cached-result', 'pages:500|0:3|500:3'));
      await expect(stale).toBeHidden();
      await stale.evaluate(label => label.setAttribute('data-fc-cached-result', 'pages:0|0:3'));
      await page.context().setOffline(true);
      await expect(stale).toBeVisible();
      await page.context().setOffline(false);
      await expect(stale).toBeVisible();
      await stale.evaluate(label => label.setAttribute('data-fc-cached-result', 'pages:0|0:3|500:1'));
      await expect(stale).toBeVisible();
      await stale.evaluate(label => label.setAttribute('data-fc-cached-result', 'pages:500|0:3|500:1'));
      await expect(stale).toBeHidden();
    } finally {
      await page.context().setOffline(false);
      await page.evaluate(async () => {
        const host = document.querySelector<HTMLElement>('#story13-page-freshness');
        if (!host) return;
        const modulePath: string = '/_content/Hexalith.FrontComposer.Shell/js/fc-connectivity.js';
        const connectivity = await import(modulePath);
        connectivity.unwatchConnectivityBinding(host, 'page-freshness');
        host.remove();
      });
    }
  });

  test('browser stale notice rebinds when only its surface key changes', async ({ page }) => {
    await page.goto('/counter');
    await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
    await page.evaluate(async () => {
      const modulePath: string = '/_content/Hexalith.FrontComposer.Shell/js/fc-connectivity.js';
      const connectivity = await import(modulePath);
      const host = document.createElement('div');
      host.id = 'story13-surface-rebind';
      host.setAttribute('data-fc-connectivity-binding', 'surface-rebind');
      host.innerHTML = '<div role="status"><span data-fc-browser-status></span></div>'
        + '<p data-fc-browser-stale data-fc-stale-key="projection:old" data-fc-stale-scope="1" '
        + 'data-fc-cached-result="pages:0|0:1|500:1" hidden>Cached rows may be old.</p>';
      document.querySelector('.fc-shell-root')!.append(host);
      connectivity.watchConnectivity({ invokeMethodAsync: () => Promise.resolve() }, host, 'You are offline.');
    });
    const stale = page.locator('#story13-surface-rebind [data-fc-browser-stale]');
    try {
      await page.context().setOffline(true);
      await expect(stale).toBeVisible();
      await page.context().setOffline(false);
      await expect(stale).toBeVisible();
      await stale.evaluate(label => label.setAttribute('data-fc-stale-key', 'projection:new'));
      await expect(stale).toBeHidden();

      await page.context().setOffline(true);
      await expect(stale).toBeVisible();
      await page.context().setOffline(false);
      await stale.evaluate(label => label.setAttribute('data-fc-cached-result', 'pages:0|0:1|500:2'));
      await expect(stale).toBeVisible();
      await stale.evaluate(label => label.setAttribute('data-fc-cached-result', 'pages:0|0:2|500:2'));
      await expect(stale).toBeHidden();
      await stale.evaluate(label => label.setAttribute('data-fc-stale-key', 'projection:old'));
      await expect(stale).toBeHidden();
    } finally {
      await page.context().setOffline(false);
      await page.evaluate(async () => {
        const host = document.querySelector<HTMLElement>('#story13-surface-rebind');
        if (!host) return;
        const modulePath: string = '/_content/Hexalith.FrontComposer.Shell/js/fc-connectivity.js';
        const connectivity = await import(modulePath);
        connectivity.unwatchConnectivityBinding(host, 'surface-rebind');
        host.remove();
      });
    }
  });

  test('co-mounted cached pages keep separate browser freshness baselines', async ({ page }) => {
    await page.goto('/counter');
    await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
    await page.evaluate(async () => {
      const modulePath: string = '/_content/Hexalith.FrontComposer.Shell/js/fc-connectivity.js';
      const connectivity = await import(modulePath);
      const host = document.createElement('div');
      host.id = 'story13-two-cached-pages';
      host.setAttribute('data-fc-connectivity-binding', 'two-pages');
      host.innerHTML = '<div role="status"><span data-fc-browser-status></span></div>'
        + '<p data-fc-browser-stale data-fc-stale-owner="copy-a" data-fc-stale-key="projection:shared" data-fc-stale-scope="1" data-fc-cached-result="pages:0|0:1|500:1" hidden>A</p>'
        + '<p data-fc-browser-stale data-fc-stale-owner="copy-b" data-fc-stale-key="projection:shared" data-fc-stale-scope="1" data-fc-cached-result="pages:500|0:1|500:1" hidden>B</p>';
      document.querySelector('.fc-shell-root')!.append(host);
      connectivity.watchConnectivity({ invokeMethodAsync: () => Promise.resolve() }, host, 'You are offline.');
    });
    const a = page.locator('#story13-two-cached-pages [data-fc-stale-owner="copy-a"]');
    const b = page.locator('#story13-two-cached-pages [data-fc-stale-owner="copy-b"]');
    try {
      await page.context().setOffline(true);
      await expect(a).toBeVisible();
      await expect(b).toBeVisible();
      await page.context().setOffline(false);
      await a.evaluate(label => label.setAttribute('data-fc-cached-result', 'pages:0|0:2|500:1'));
      await expect(a).toBeHidden();
      await expect(b).toBeVisible();
      await b.evaluate(label => {
        const replacement = label.cloneNode(true) as HTMLElement;
        label.replaceWith(replacement);
      });
      await expect(b).toBeVisible();
      await b.evaluate(label => label.setAttribute('data-fc-cached-result', 'pages:500|0:3|500:1'));
      await expect(b).toBeVisible();
      await b.evaluate(label => label.setAttribute('data-fc-cached-result', 'pages:500|0:3|500:2'));
      await expect(b).toBeHidden();
      await page.context().setOffline(true);
      await expect(a).toBeVisible();
      await expect(b).toBeVisible();
      await page.context().setOffline(false);
      await a.evaluate(label => label.setAttribute('data-fc-stale-key', 'projection:rebound'));
      await expect(a).toBeHidden();
      await expect(b).toBeVisible();
      await b.evaluate(label => label.setAttribute('data-fc-stale-scope', '2'));
      await expect(b).toBeHidden();
    } finally {
      await page.context().setOffline(false);
      await page.evaluate(async () => {
        const host = document.querySelector<HTMLElement>('#story13-two-cached-pages');
        if (!host) return;
        const modulePath: string = '/_content/Hexalith.FrontComposer.Shell/js/fc-connectivity.js';
        const connectivity = await import(modulePath);
        connectivity.unwatchConnectivityBinding(host, 'two-pages');
        host.remove();
      });
    }
  });

  test('old scroll cleanup leaves the replacement view generation active', async ({ page }) => {
    await page.goto('/counter');
    const result = await page.evaluate(async () => {
      const modulePath: string = '/_content/Hexalith.FrontComposer.Shell/js/fc-datagrid.js';
      const grid = await import(modulePath);
      const calls: number[] = [];
      const first = { invokeMethodAsync: (_: string, _key: string, top: number) => {
        calls.push(top);
        return Promise.resolve();
      } };
      const replacement = { invokeMethodAsync: (_: string, _key: string, top: number) => {
        calls.push(top);
        return Promise.resolve();
      } };
      grid.captureScrollThrottled('story13-remount', 1, first, 1);
      grid.captureScrollThrottled('story13-remount', 2, replacement, 2);
      grid.captureScrollThrottled('story13-remount', 3, replacement, 2);
      grid.disposeViewKey('story13-remount', 1);
      await new Promise(resolve => setTimeout(resolve, 75));
      grid.disposeViewKey('story13-remount', 2);
      return calls;
    });
    expect(result).toContain(3);
  });

  test('co-mounted same-key grids capture restore and dispose their own DOM instances', async ({ page }) => {
    await page.goto('/counter');
    const start = Date.now();
    await page.clock.install({ time: start });
    await page.clock.pauseAt(start + 1_000);
    const probe = await page.evaluateHandle(async () => {
      const modulePath: string = '/_content/Hexalith.FrontComposer.Shell/js/fc-datagrid.js';
      const grid = await import(modulePath);
      const viewKey = 'story13-co-mounted';
      const calls: Record<string, number[]> = { first: [], second: [], replacement: [] };
      const makeGrid = (instance: string) => {
        const container = document.createElement('div');
        container.setAttribute('data-fc-datagrid', viewKey);
        container.setAttribute('data-fc-datagrid-instance', instance);
        container.innerHTML = '<div class="fluent-data-grid-scroll-container" style="height:10px;overflow:auto">'
          + '<div style="height:1000px"></div></div>';
        document.body.append(container);
        return container.querySelector<HTMLElement>('.fluent-data-grid-scroll-container')!;
      };
      const first = makeGrid('first');
      const second = makeGrid('second');
      const reference = (name: string) => ({ invokeMethodAsync: (_: string, _key: string, top: number) => {
        calls[name].push(top);
        return Promise.resolve();
      } });
      const capture = (name: string, node: HTMLElement, top: number, generation = 1) => {
        node.scrollTop = top;
        grid.captureScrollThrottled(viewKey, 0, reference(name), generation, name);
      };
      capture('first', first, 11);
      capture('second', second, 21);
      capture('first', first, 12);
      capture('second', second, 22);
      return {
        calls,
        disposeFirst: () => grid.disposeViewKey(viewKey, 1, 'first'),
        replace: () => {
          grid.scrollToOffset(viewKey, 57, 'second');
          const replacement = makeGrid('replacement');
          capture('replacement', replacement, 31, 2);
          grid.disposeViewKey(viewKey, 1, 'first');
          capture('replacement', replacement, 32, 2);
          return { first: first.scrollTop, second: second.scrollTop };
        },
        cleanup: () => {
          grid.disposeViewKey(viewKey, 1, 'first');
          grid.disposeViewKey(viewKey, 1, 'second');
          grid.disposeViewKey(viewKey, 2, 'replacement');
          document.querySelectorAll(`[data-fc-datagrid="${viewKey}"]`).forEach(node => node.remove());
        },
      };
    });
    const calls = () => probe.evaluate(p => p.calls);
    try {
      await page.clock.runFor(32);
      expect(await calls()).toEqual({ first: [11], second: [21], replacement: [] });
      await probe.evaluate(p => p.disposeFirst());
      await page.clock.runFor(1);
      expect(await calls()).toEqual({ first: [11], second: [21, 22], replacement: [] });
      expect(await probe.evaluate(p => p.replace())).toEqual({ first: 12, second: 57 });
      await page.clock.runFor(32);
      expect((await calls()).replacement).toEqual([31]);
      await page.clock.runFor(1);
      expect(await calls()).toEqual({ first: [11], second: [21, 22], replacement: [31, 32] });
    } finally {
      await probe.evaluate(p => p.cleanup());
    }
  });

  test('rendered second grid forwards its instance through the generated scroll handler', async ({ page, tenant }) => {
    expect(tenant.tenantId).toBeTruthy();
    await page.goto('/counter/counter-projection?story13CoMounted=true');
    await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
    const grids = page.locator('[data-fc-datagrid="Counter:Counter.Domain.CounterProjection"]');
    await expect(grids).toHaveCount(2);
    const ids = await grids.evaluateAll(nodes => nodes.map(node => node.getAttribute('data-fc-datagrid-instance')));
    expect(ids[0]).toBeTruthy();
    expect(ids[1]).toBeTruthy();
    expect(ids[0]).not.toBe(ids[1]);

    await grids.evaluateAll(nodes => {
      const scrollers = nodes.map(node => {
        const scroller = (node.querySelector('.fluent-data-grid-scroll-container') || node) as HTMLElement;
        scroller.style.height = '24px';
        scroller.style.overflowY = 'auto';
        const spacer = document.createElement('div');
        spacer.style.height = '1000px';
        scroller.append(spacer);
        return scroller;
      });
      scrollers[0].scrollTop = 11;
      scrollers[1].scrollTop = 123;
      scrollers[1].dispatchEvent(new Event('scroll', { bubbles: true }));
    });

    const probe = page.getByTestId('fc-story-13-scroll-probe');
    await expect.poll(async () => {
      await probe.click();
      return Number(await probe.getAttribute('data-fc-scroll-top'));
    }).toBe(123);
  });

  test('browser stale ownership resets on scope change and clears only after the new scope target read', async ({ page }) => {
    await page.goto('/counter');
    await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
    await page.evaluate(async () => {
      const modulePath: string = '/_content/Hexalith.FrontComposer.Shell/js/fc-connectivity.js';
      const connectivity = await import(modulePath);
      const host = document.createElement('div');
      host.id = 'story13-scope-freshness';
      host.setAttribute('data-fc-connectivity-binding', 'scope-freshness');
      host.innerHTML = '<div role="status"><span data-fc-browser-status></span></div>'
        + '<p data-fc-browser-stale data-fc-stale-key="projection:scope" data-fc-stale-scope="1" '
        + 'data-fc-cached-result="pages:0|0:1" hidden>Cached rows may be old.</p>';
      document.querySelector('.fc-shell-root')!.append(host);
      connectivity.watchConnectivity({ invokeMethodAsync: () => Promise.resolve() }, host, 'You are offline.');
    });
    const stale = page.locator('#story13-scope-freshness [data-fc-browser-stale]');
    try {
      await page.context().setOffline(true);
      await expect(stale).toBeVisible();
      await page.context().setOffline(false);
      await expect(stale).toBeVisible();
      await stale.evaluate(label => label.setAttribute('data-fc-stale-scope', '2'));
      await expect(stale).toBeHidden();
      await page.context().setOffline(true);
      await expect(stale).toBeVisible();
      await page.context().setOffline(false);
      await stale.evaluate(label => label.setAttribute('data-fc-cached-result', 'pages:0|0:1|500:2'));
      await expect(stale).toBeVisible();
      await stale.evaluate(label => label.setAttribute('data-fc-cached-result', 'pages:0|0:2|500:2'));
      await expect(stale).toBeHidden();
    } finally {
      await page.context().setOffline(false);
      await page.evaluate(async () => {
        const host = document.querySelector<HTMLElement>('#story13-scope-freshness');
        if (!host) return;
        const modulePath: string = '/_content/Hexalith.FrontComposer.Shell/js/fc-connectivity.js';
        const connectivity = await import(modulePath);
        connectivity.unwatchConnectivityBinding(host, 'scope-freshness');
        host.remove();
      });
    }
  });

  test('browser offline preserves cached rows and speaks through one connection status without the circuit', async ({ page, tenant, browserName }) => {
    expect(tenant.tenantId).toBeTruthy();
    await page.goto('/counter/counter-projection?story13ReadProof=true');
    await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
    const connection = page.locator('[data-fc-connectivity-binding]');
    await expect(connection).toHaveAttribute('data-fc-connectivity-ready', 'true');
    const rows = page.locator('.fc-projection-grid').getByRole('row');
    await expect(rows.first()).toBeVisible();
    const retainedRows = await rows.count();

    const status = page.getByTestId('fc-projection-connection-status');
    const writes = await observeLiveWrites(connection);
    const allWrites = await observeLiveWrites(page.locator('body'));
    const offline = 'You are offline. Data cannot be refreshed.';
    const stale = 'Data may be out of date.';
    try {
      await page.context().setOffline(true);
      await expect.poll(() => page.evaluate(() => navigator.onLine)).toBe(false);
      await expect(status).toBeVisible();
      await expect(status).toContainText('You are offline');
      await expect(connection.getByTestId('fc-surface-status')).toHaveCount(1);
      await expect(connection.getByTestId('fc-surface-status')).toHaveText('You are offline. Data cannot be refreshed.');
      await expect(page.getByTestId('fc-surface-status').filter({ hasText: 'You are offline' })).toHaveCount(1);
      await expect(page.getByTestId('fc-projection-stale-notice')).toBeVisible();
      await expect(rows).toHaveCount(retainedRows);
      await expect(connection.locator('[role="alert"], [aria-live="assertive"]')).toHaveCount(0);
      // Chromium pauses circuit delivery while offline. The other engines reach
      // the server-side stale state before the online transition as well.
      const serverOffline = browserName !== 'chromium';
      await expect(page.locator('[data-fc-browser-stale]')).toHaveAttribute('data-fc-server-stale', String(serverOffline));
      const offlineWrites = serverOffline ? [offline, stale] : [offline];
      await expect.poll(allWrites).toEqual(offlineWrites);

      await page.context().setOffline(false);
      await expect.poll(() => page.evaluate(() => navigator.onLine)).toBe(true);
      await expect(connection.getByTestId('fc-surface-status')).not.toContainText('You are offline');
      // This cached client-lane specimen has no new read: online alone cannot erase its age warning.
      const staleNotice = page.getByTestId('fc-projection-stale-notice');
      await expect(staleNotice).toBeVisible();
      await expect(rows).toHaveCount(retainedRows);
      await expect.poll(allWrites).toEqual([...offlineWrites, stale]);

      const cachedResult = await staleNotice.getAttribute('data-fc-cached-result');
      const retainedLabel = await page.locator('[data-fc-browser-stale]').elementHandle();
      expect(retainedLabel).not.toBeNull();
      const refresh = page.getByTestId('fc-story-13-read-proof');
      await refresh.click();
      await expect(refresh).toHaveAttribute('data-fc-read-attempts', '1');
      await expect(refresh).toHaveAttribute('data-fc-read-count', '1');
      await expect(refresh).toHaveAttribute('data-fc-read-row-id', 'counter-main');
      await expect.poll(() => retainedLabel!.evaluate((label) => label.isConnected)).toBe(true);
      await expect.poll(() => page.locator('[data-fc-browser-stale]').getAttribute('data-fc-cached-result'))
        .not.toBe(cachedResult);
      const refreshedResult = await page.locator('[data-fc-browser-stale]').getAttribute('data-fc-cached-result');
      const pageKey = cachedResult?.match(/^pages:(\d+)\|/)?.[1];
      expect(pageKey).toBeTruthy();
      const pageVersion = (value: string | null) => Number(value?.match(new RegExp(`(?:^|\\|)${pageKey}:(\\d+)`))?.[1] ?? 0);
      expect(pageVersion(refreshedResult)).toBeGreaterThan(pageVersion(cachedResult));
      await expect(page.getByTestId('fc-projection-stale-notice')).toHaveCount(0);
      await page.waitForTimeout(500);
      expect(await writes()).toEqual([offline]);
      expect(await allWrites()).toEqual([...offlineWrites, stale]);
    } finally {
      await page.context().setOffline(false);
    }
  });

  test('a command keeps one polite status and closes with canonical confirmation', async ({ page, lifecycle, tenant }) => {
    expect(tenant.tenantId).toBeTruthy();
    await page.goto('/counter');
    await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();

    const form = page.locator('.fc-command-form[aria-label="Batch Increment command form"]');
    const wrapper = lifecycle.locator('batch-increment');
    const status = wrapper.getByTestId('fc-surface-status');
    await expect(status).toHaveCount(1);
    await expect(form.locator('[role="status"][aria-live="polite"]')).toHaveCount(1);
    await expect(status).toHaveAttribute('aria-live', 'polite');
    await expect(status).toHaveAttribute('aria-atomic', 'true');

    await fillFieldByLabel(form, 'Amount', '2');
    await fillFieldByLabel(form, 'Note', 'QA story 13.4 status');
    await form.getByRole('button', { name: 'Batch Increment' }).click();

    const terminal = await lifecycle.waitForTerminal('batch-increment');
    expect(terminal).toBe('confirmed');
    await expect(status).toHaveText('Command confirmed.');
    await expect(wrapper.locator('[role="alert"], [aria-live="assertive"]')).toHaveCount(0);
    await expect(status).toHaveCount(1);
  });

  test('a hidden expanded row announces politely without stealing external trigger focus', async ({ page }) => {
    await page.goto('/__frontcomposer/specimens/type?announcementFocus=true');
    await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();

    const fixture = page.getByTestId('fc-announcement-focus-fixture');
    const hideTrigger = fixture.getByTestId('fc-focus-hide-detail');
    const status = fixture.getByTestId('fc-surface-status');
    await hideTrigger.click();
    const clearFilter = fixture.getByTestId('fc-expanded-row-hidden-banner-clear');
    await expect(clearFilter).toBeVisible();
    await expect(hideTrigger).toBeFocused();
    await expect(clearFilter).not.toHaveAttribute('aria-describedby', /.+/);
    await expect(status).toHaveText('The expanded row is hidden by the current filters.');
    const initialRevision = await status.locator('[data-message-revision]').getAttribute('data-message-revision');
    expect(initialRevision).toBeTruthy();

    const laterResult = fixture.getByTestId('fc-focus-repeat-result');
    await laterResult.click();
    await expect(laterResult).toBeFocused();
    await expect(clearFilter).toBeVisible();
    await expect(status.locator('[data-message-revision]')).not.toHaveAttribute('data-message-revision', initialRevision!);
  });

  test('continuously hidden pending result speaks once per distinct settled result without refocusing', async ({ page }) => {
    await page.goto('/__frontcomposer/specimens/type?announcementFocus=true');
    await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
    const fixture = page.getByTestId('fc-announcement-focus-fixture');
    const hideTrigger = fixture.getByTestId('fc-focus-hide-detail');
    const clearFilter = fixture.getByTestId('fc-expanded-row-hidden-banner-clear');
    const status = fixture.getByTestId('fc-surface-status');
    await hideTrigger.click();
    await expect(clearFilter).toBeVisible();
    await expect(hideTrigger).toBeFocused();
    await expect(status).toHaveText('The expanded row is hidden by the current filters.');
    const firstRevision = await status.locator('[data-message-revision]').getAttribute('data-message-revision');
    expect(firstRevision).toBeTruthy();

    await fixture.getByTestId('fc-focus-pending-result').click();
    await expect(clearFilter).toBeVisible();
    const settle = fixture.getByTestId('fc-focus-settle-result');
    await settle.click();
    await expect(settle).toBeFocused();
    await expect(status).toHaveText('The expanded row is hidden by the current filters.');
    await expect(status.locator('[data-message-revision]')).not.toHaveAttribute('data-message-revision', firstRevision!);
    const revision = await status.locator('[data-message-revision]').getAttribute('data-message-revision');
    await settle.click();
    await expect(status.locator('[data-message-revision]')).toHaveAttribute('data-message-revision', revision!);
    await expect(settle).toBeFocused();

    await fixture.getByTestId('fc-focus-show-detail').click();
    await hideTrigger.click();
    await expect(clearFilter).toBeVisible();
    await expect(hideTrigger).toBeFocused();
    await expect(status.locator('[data-message-revision]')).not.toHaveAttribute('data-message-revision', revision!);
  });

  test('a blocked scope focuses its replacement heading', async ({ page }) => {
    await page.goto('/__frontcomposer/specimens/type?announcementFocus=true');
    await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();

    const fixture = page.getByTestId('fc-announcement-focus-fixture');
    await fixture.getByTestId('fc-focus-block-scope').click();
    const heading = fixture.getByTestId('fc-scope-blocked').getByRole('heading', { level: 1 });
    await expect(heading).toBeFocused();
  });
});

// Keep each profile and viewport together so six isolated browser contexts share one host.
function useDeadlineHost(interval: number, budget: number, terminal?: string, holdRejection = false) {
  return useCounterHost({
    Hexalith__FrontComposer__Specimens__BatchTerminal: terminal ?? '',
    Hexalith__Shell__TimeoutActionThresholdMs: terminal ? '5000' : '10000',
    // Only the manually held stub needs the normal product deadline. The
    // separate deadline cases keep the accelerated 17-second expiry.
    ...(holdRejection ? {} : { Hexalith__Shell__MaxPendingCommandPollingDurationMs: '17000' }),
    Hexalith__Shell__PendingCommandPollingIntervalMs: String(interval),
    Hexalith__Shell__MaxPendingCommandPollingPerTick: String(budget),
    // Leave headroom inside the 250 ms coalescing window for each transition.
    Hexalith__FrontComposer__StubCommandService__AcknowledgeDelayMs: '25',
    Hexalith__FrontComposer__StubCommandService__SyncingDelayMs: '25',
    Hexalith__FrontComposer__StubCommandService__ConfirmDelayMs: terminal ? '8000' : '20500',
  });
}

// Sample in the removal turn after all observers run, before another frame or Blazor round trip.
async function focusAtRemoval(control: Locator) {
  return control.evaluateHandle(node => {
    const sample = { active: null as Element | null };
    const observer = new MutationObserver(() => {
      if (node.isConnected) return;
      observer.disconnect();
      queueMicrotask(() => { sample.active = document.activeElement; });
    });
    observer.observe(document.body, { childList: true, subtree: true });
    return sample;
  });
}

for (const viewport of [{ width: 1280, height: 900 }, { width: 320, height: 225 }]) {
  const { width, height } = viewport;
  for (const [interval, budget] of [[1000, 25], [0, 25], [1000, 0]]) {
    test.describe(`polling ${interval}/${budget} at ${width}x${height}`, () => {
      const deadlineHost = useDeadlineHost(interval, budget);
      if (width === 320 && interval === 1000 && budget === 25) {
        for (const forcedColors of ['none', 'active'] as const) {
          test(`standalone deadline keeps the entire outcome ring visible, forced colors ${forcedColors}`, async ({ page }, info) => {
            await page.setViewportSize(viewport);
            await page.emulateMedia({ forcedColors });
            await page.goto(`${deadlineHost()}/__frontcomposer/specimens/type?generatedGrid=true&accessibilityScenarios=true`);
            await expectKeyboardPalette(page, forcedColors, info);
            await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
            await page.getByTestId('fc-ae-lifecycle-syncing').click();
            const wrapper = page.getByTestId('fc-lifecycle-ae-state');
            const action = wrapper.getByTestId('fc-refresh-action');
            await action.waitFor({ timeout: 18_000 });
            await action.focus();
            await expect(action).toBeFocused();
            const recovery = wrapper.locator(':scope > [data-fc-lifecycle-recovery]');
            await expect(recovery).toBeFocused({ timeout: 16_000 });
            await expect(recovery).toHaveAccessibleName('Accessibility specimen command status');
            await expect(recovery).toHaveCSS('outline-style', 'solid');
            await expect(recovery).toHaveCSS('outline-width', '2px');
            await expectFocusVisible(recovery);
          });
        }
      }
      for (const forcedColors of ['none', 'active'] as const) for (const path of ['Start over', 'surviving submit', 'late move']) {
        test(`deadline recovery at ${width}x${height} with ${path}, forced colors ${forcedColors}`, async ({ page, lifecycle }, info) => {
          await page.setViewportSize(viewport);
          await page.emulateMedia({ forcedColors });
          await page.goto(`${deadlineHost()}/counter`);
          await expectKeyboardPalette(page, forcedColors, info);
          await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
          const form = page.locator('.fc-command-form[aria-label="Batch Increment command form"]');
          const wrapper = lifecycle.locator('batch-increment');
          const liveWrites = await observeLiveWrites(form);
          const checkWrapper = async () => {
            expect(await wrapper.evaluate(node => ['role', 'aria-label', 'tabindex', 'aria-live']
              .filter(attribute => node.hasAttribute(attribute)))).toEqual([]);
            await expect(form.locator(liveRegion)).toHaveCount(1);
          };
          await checkWrapper();
          const { status, messages, waitFromMessage } = await observeStatus(wrapper);
          const syncing = 'Command accepted. Updating the view.';
          const degraded = 'Confirmation is taking longer than expected. Review status or continue working.';
          const exhausted = 'Confirmation was not received. Review status later or continue working.';
          await fillFieldByLabel(form, 'Amount', '2');
          await fillFieldByLabel(form, 'Note', 'OI16');
          const submit = form.getByRole('button', { name: 'Batch Increment', exact: true });
          await submit.press('Enter');
          await expect(status).toHaveText(syncing);
          await expect(status).toHaveText(degraded, { timeout: 16_000 });
          await expect(submit).toBeFocused();
          const startOver = wrapper.getByTestId('fc-refresh-action');
          await expect(startOver).toHaveText('Start over');
          const sample = await focusAtRemoval(startOver);
          if (path === 'surviving submit') {
            await expectFocusVisible(submit);
          } else {
            await expectKeyboardFocus(startOver, 'Tab');
            if (path === 'late move') {
              // Move back near the end of the seven-second action window.
              await waitFromMessage(degraded, 5000);
              await pressWithoutHorizontalScroll(submit, 'Shift+Tab');
              await expectFocusVisible(submit);
            }
          }
          await expect(status).toHaveText(exhausted, { timeout: 16_000 });
          await checkWrapper();
          await expect(startOver).toHaveCount(0);
          const destination = path === 'Start over' ? fieldByLabel(form, 'Amount') : submit;
          expect(await destination.evaluate((node, atRemoval) => node === atRemoval.active, sample)).toBe(true);
          await expectFocusVisible(destination);
          await expectFieldValue(form, 'Amount', '2');
          await expectFieldValue(form, 'Note', 'OI16');
          const next = path === 'Start over' ? fieldByLabel(form, 'Note') : page.locator('fluent-accordion-item.inline-section');
          if (path === 'Start over') {
            await expect(form.getByRole('textbox', { name: 'Amount, Required', exact: true })).toBeFocused();
            await pressWithoutHorizontalScroll(form.getByRole('textbox', { name: 'Note, Required', exact: true }), 'Tab');
          } else {
            await pressWithoutHorizontalScroll(page.getByRole('button', { name: 'Inline + popover (1 field)', exact: true }), 'Tab');
          }
          await expectFocusVisible(next);
          // AM-12 follows submission, so this covers the delayed confirmation and at least 24 seconds from submit.
          await waitFromMessage(syncing, 24_000);
          await expectFocusVisible(next);
          await expect(wrapper).toHaveAttribute('data-lifecycle-state', 'degraded-exhausted');
          await expect(status).toHaveText(exhausted);
          await checkWrapper();
          expect(await messages()).toEqual([syncing, degraded, exhausted]);
          expect(await liveWrites()).toEqual([syncing, degraded, exhausted]);
        });
      }
    });
  }

  for (const move of [false, true]) {
    test(`projection recovery at ${width}x${height} ${move ? 'preserves a late move' : 'keeps focus'} and announces once`, async ({ page }) => {
      await page.setViewportSize(viewport);
      await page.goto('/__frontcomposer/specimens/type?accessibilityScenarios=true&generatedGrid=true&columnPrioritizer=true');
      await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
      const grid = page.getByTestId('fc-generated-counter-grid');
      const controls = page.getByTestId('fc-ae-scenarios');
      const writes = await observeLiveWrites(page.locator('body'));
      // Exercise the query failure with no cached rows or independent stale-data warning.
      await controls.getByTestId('fc-ae-rows-empty').click();
      await expect(grid.getByTestId('fc-surface-status')).toHaveText('No counters available.');
      const { status, messages } = await observeStatus(grid);
      await controls.getByTestId('fc-ae-rows-error').click();
      const failed = 'Data could not be loaded.';
      await expect(status).toHaveText(failed);
      const repeat = controls.getByTestId('fc-ae-rows-repeat');
      await controls.getByTestId('fc-ae-scope-user').focus();
      await page.keyboard.press('Tab');
      await expect(repeat).toBeFocused();
      await page.keyboard.press('Tab');
      const retry = grid.getByTestId('fc-projection-failure').locator('fluent-button').filter({ hasText: 'Retry' });
      await expect(retry).toBeFocused();
      const sample = await focusAtRemoval(retry);
      await expect(controls).toHaveAttribute('data-operator-requests', '0');
      const columns = grid.getByTestId('fc-column-prioritizer-gear');
      // Buffer outgoing messages until Tab has moved focus. Tab must move focus while Retry still exists.
      const release = move && await page.evaluateHandle(() => {
        const send = WebSocket.prototype.send;
        const queued: (() => void)[] = [];
        WebSocket.prototype.send = function (data) { queued.push(() => send.call(this, data)); };
        return () => {
          WebSocket.prototype.send = send;
          for (const deliver of queued) deliver();
          return queued.length;
        };
      });
      await page.keyboard.press('Enter');
      if (release) {
        await page.keyboard.press('Tab');
        await expect(columns).toBeFocused();
        await expect(retry).toBeVisible();
        expect(await release.evaluate(resume => resume())).toBeGreaterThan(0);
      }
      await expect(grid.getByTestId('fc-projection-failure')).toHaveCount(0);
      const destination = move ? columns : grid.getByRole('heading', { name: 'counters', exact: true });
      expect(await destination.evaluate((node, atRemoval) => node === atRemoval.active, sample)).toBe(true);
      if (move) await expect(columns).toBeFocused();
      else await expectFocusVisible(destination);
      const loading = 'Loading counters.';
      await expect(status).toHaveText(loading);
      await expect(grid.locator('[aria-busy="true"]').first()).toBeVisible();
      await expect(destination).toBeFocused();
      await repeat.dispatchEvent('click');
      await expect(controls).toHaveAttribute('data-pending-repeats', '1');
      expect(await destination.evaluate((node, atRemoval) => node === atRemoval.active, sample)).toBe(true);
      if (!move) {
        await expectFocusVisible(destination);
        await page.keyboard.press('Tab');
      }
      await expect(columns).toBeFocused();
      await repeat.dispatchEvent('click');
      await expect(controls).toHaveAttribute('data-pending-repeats', '2');
      // Wait beyond the announcement coalescing window to catch idle replay.
      await page.waitForTimeout(500);
      await expect(columns).toBeFocused();
      await expect(controls).toHaveAttribute('data-operator-requests', '1');
      await expect(status).toHaveText(loading);
      expect(await messages()).toEqual([failed, loading]);
      await page.keyboard.press('Tab');
      const onward = page.getByTestId('fc-command-input');
      await expect(onward).toBeFocused();
      await controls.getByTestId('fc-ae-finish-request').dispatchEvent('click');
      await expect(grid.getByRole('gridcell', { name: 'FC-AE-2', exact: true })).toBeVisible();
      await expect(status).toHaveText('counters loaded.');
      await repeat.dispatchEvent('click');
      await expect(controls).toHaveAttribute('data-result-repeats', '1');
      await controls.getByTestId('fc-ae-rows-two').dispatchEvent('click');
      await expect(controls).toHaveAttribute('data-background-reads', '3');
      await page.waitForTimeout(500);
      await expect(controls).toHaveAttribute('data-operator-requests', '1');
      await expect(onward).toBeFocused();
      expect(await messages()).toEqual([failed, loading, 'counters loaded.']);
      expect(await writes()).toEqual(['No counters available.', failed, loading, 'counters loaded.']);
    });
  }
}

const syncing = 'Command accepted. Updating the view.';
const confirmed = 'Command confirmed.';
const terminals = [
  ['Confirmed', 'confirmed', confirmed],
  ['Rejected', 'rejected', 'Command rejected. Review the message and try again.'],
  ['IdempotentConfirmed', 'idempotent-confirmed', confirmed],
  ['NeedsReview', 'needs-review', 'Command needs review before its result can be confirmed.'],
  ['Warning', 'warning', 'Command completed with a warning. Review the details.'],
] as const;

test('fixed terminal mounts replace the owner separately from persistent idempotent submissions', async ({ page }) => {
  await page.goto('/__frontcomposer/specimens/type?generatedGrid=true&accessibilityScenarios=true');
  await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
  const controls = page.getByTestId('fc-ae-scenarios');
  const fixed = controls.getByTestId('fc-lifecycle-ae-state').getByTestId('fc-surface-status');
  const mounts = await observeLiveWrites(controls);
  const expected: string[] = [];
  for (const [name, , message] of terminals) {
    const prior = await fixed.elementHandle();
    await controls.getByTestId('fc-ae-lifecycle-' + name.toLowerCase()).press('Enter');
    await expect(fixed).toHaveText(message);
    expect(await prior.evaluate(node => node.isConnected)).toBe(false);
    expected.push(message);
    expect(await mounts()).toEqual(expected);
  }

  const persistent = controls.getByTestId('fc-lifecycle-ae-submitted');
  const owner = await observeStatus(persistent);
  const writes = await observeLiveWrites(persistent);
  const submissions: string[] = [];
  for (const [button, message] of [['override', 'Already applied.'], ['blank', confirmed], ['override', 'Already applied.']]) {
    await controls.getByTestId('fc-ae-' + button).press('Enter');
    await expect(owner.status).toHaveText(syncing);
    await expect(owner.status).toHaveText(message);
    await expect(persistent).toHaveAttribute('data-lifecycle-state', 'idempotent-confirmed');
    submissions.push(syncing, message);
    expect(await owner.messages()).toEqual(submissions);
    expect(await writes()).toEqual(submissions);
  }
});

// Progress can outlast the 250 ms coalescing window. Only these ordered
// prefixes are eligible, and syncing and the terminal must both occur once.
function expectCommandHistory(history: string[], ...afterSync: string[]) {
  const submitting = 'Submitting command.';
  const acknowledged = 'Command accepted. Waiting for confirmation.';
  expect([[], [submitting], [acknowledged], [submitting, acknowledged]]
    .map(prefix => [...prefix, syncing, ...afterSync])).toContainEqual(history);
}

for (const [name, state] of terminals) {
  if (state !== 'confirmed' && state !== 'idempotent-confirmed') continue;
  for (const viewport of [{ width: 1280, height: 900 }, { width: 320, height: 225 }]) {
    test.describe(`confirmation expiry ${name} at ${viewport.width}`, () => {
      // Confirm before Start over appears. The confirmation's own five-second timer is unchanged.
      const host = useCounterHost({
        Hexalith__FrontComposer__Specimens__BatchTerminal: name,
        Hexalith__FrontComposer__StubCommandService__AcknowledgeDelayMs: '25',
        Hexalith__FrontComposer__StubCommandService__SyncingDelayMs: '25',
        Hexalith__FrontComposer__StubCommandService__ConfirmDelayMs: '1000',
      });
      for (const forcedColors of ['none', 'active'] as const) {
        for (const path of ['focused Hide', 'untouched submit', 'move away']) {
          test(`${path}, forced colors ${forcedColors}`, async ({ page, lifecycle }, info) => {
            await page.setViewportSize(viewport);
            await page.emulateMedia({ forcedColors });
            await page.goto(host() + '/counter');
            await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
            await expectKeyboardPalette(page, forcedColors, info);
            const form = page.locator('.fc-command-form[aria-label="Batch Increment command form"]');
            const wrapper = lifecycle.locator('batch-increment');
            const owner = await observeStatus(wrapper);
            const writes = await observeLiveWrites(form);
            await fillFieldByLabel(form, 'Amount', '2');
            await fillFieldByLabel(form, 'Note', 'OI16');
            const submit = form.getByRole('button', { name: 'Batch Increment', exact: true });
            await submit.press('Enter');
            await expect(wrapper).toHaveAttribute('data-lifecycle-state', state);
            await expect(submit).toBeFocused();
            // Earlier progress can outlast the 250 ms coalescing window on a busy host.
            // Compare the entire history through expiry, including any eligible early writes.
            await expect(owner.status).toHaveText(confirmed);
            const history = await owner.messages();
            expectCommandHistory(history, confirmed);
            const hide = wrapper.getByRole('button', { name: 'Hide this message', exact: true });
            const sample = await focusAtRemoval(hide);
            if (path !== 'untouched submit') {
              await page.keyboard.press('Tab');
              await expectFocusVisible(hide);
            }
            const away = path === 'move away';
            const destination = away ? fieldByLabel(form, 'Note') : submit;
            if (away) {
              // Move past submit and the date controls to distinguish preservation from recovery.
              for (let i = 0; i < 4; i++) await page.keyboard.press('Shift+Tab');
              await expectFocusVisible(destination);
            }
            await expect(wrapper).toHaveAttribute('data-lifecycle-state', 'idle');
            await expect(hide).toHaveCount(0);
            expect(await destination.evaluate((node, atRemoval) => node === atRemoval.active, sample)).toBe(true);
            await expectFocusVisible(destination);
            await expectFieldValue(form, 'Amount', '2');
            await expectFieldValue(form, 'Note', 'OI16');
            await page.keyboard.press('Tab');
            await expectFocusVisible(away ? form.locator('fluent-text-input[name="EffectiveDate"]')
              : page.locator('fluent-accordion-item.inline-section'));
            expect(await owner.messages()).toEqual(history);
            expect(await writes()).toEqual(history);
          });
        }
      }
    });
  }
}

for (const [name, state, message] of terminals) for (const blocked of state === 'rejected' ? [false, true] : [false]) {
  test.describe(`in-flight ${name}`, () => {
    const host = useDeadlineHost(1000, 25, name, blocked);
    for (const forcedColors of ['none', 'active'] as const) {
      const paths = blocked
        ? ['blocked same form', 'blocked lower edge', 'blocked move away']
        : ['Start over', 'surviving submit', 'late move', 'late field'];
      for (const path of paths) {
        test(`${path}, forced colors ${forcedColors}`, async ({ page, lifecycle }, info) => {
          await page.setViewportSize({ width: 320, height: 225 });
          await page.emulateMedia({ forcedColors });
          await page.goto(host() + (blocked ? '/counter?holdRejection=true' : '/counter'));
          await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
          await expectKeyboardPalette(page, forcedColors, info);
          const form = page.locator('.fc-command-form[aria-label="Batch Increment command form"]');
          const wrapper = lifecycle.locator('batch-increment');
          const submit = form.getByRole('button', { name: 'Batch Increment', exact: true });
          const start = wrapper.getByTestId('fc-refresh-action');
          const owner = await observeStatus(wrapper);
          const writes = await observeLiveWrites(form);
          await fillFieldByLabel(form, 'Amount', '2');
          await fillFieldByLabel(form, 'Note', 'OI16');
          const sample = await observeCommandFocus(wrapper);
          const captures: Awaited<ReturnType<typeof captureKeyboardFocus>>[] = [];
          const expected: string[] = [];
          let terminalPaint: object | undefined;
          let ownerHistory: string[] | undefined;
          let formHistory: string[] | undefined;
          const unavailable: string[] = [];
          try {
            await submit.press('Enter');
            await expect(owner.status).toHaveText(syncing);
            const view = form.getByTestId('fc-view-active-command');
            if (blocked) {
              const busy = 'This command did not run. Another command is already in progress.';
              await page.keyboard.press('Enter');
              await expect(owner.status).toHaveText(busy);
              await expect(view).toHaveText('View active command');
              expected.push(busy);
            }
            await page.waitForFunction(log => log.inserted, sample, { timeout: 10_000 });
            await Promise.all([expect(start).toHaveText('Start over'), expect(submit).toBeFocused()]);
            if (blocked) await expectKeyboardFocus(view, 'Tab');
            if (path !== 'surviving submit') captures.push(await captureKeyboardFocus(start, 'Tab'));
            const movedAway = path === 'blocked move away';
            if (blocked) {
              if (path === 'blocked lower edge' || movedAway) {
                // Recreate the lower-edge Tab alignment independently of the browser's
                // native scroll position. One extra 16px line can clip just the ring.
                const gap = await start.evaluate((node, ringBottom) => {
                  const port = node.closest('.fluent-layout')!;
                  const edge = port.getBoundingClientRect().top + port.clientTop + port.clientHeight;
                  port.scrollTop += Math.round(ringBottom + 14 - edge);
                  return edge - node.getBoundingClientRect().bottom - 2;
                }, captures[0].ring.bottom);
                expect(Math.abs(gap - 14)).toBeLessThanOrEqual(0.5);
                await expectFocusVisible(start);
                if (movedAway) captures.push(await captureKeyboardFocus(view, 'Shift+Tab'));
                await expect(wrapper).toHaveAttribute('data-lifecycle-state', 'syncing');
              }
              // Keep the rejection queued through AM-17 regardless of how long
              // the two keyboard focus checks take. Verify focus again at release.
              const release = page.getByTestId('fc-release-rejection');
              await expect(release).toBeAttached();
              const degraded = 'Confirmation is taking longer than expected. Review status or continue working.';
              await expect(owner.status).toHaveText(degraded);
              expected.push(degraded);
              const held = await owner.messages();
              expectCommandHistory(held, ...expected);
              expect(await writes()).toEqual(held);
              await expectFocusVisible(movedAway ? view : start);
              await release.dispatchEvent('click');
              await expect(release).toHaveCount(0);
            }
            const lateField = path === 'late field';
            const note = fieldByLabel(form, 'Note');
            if (path === 'late move' || lateField) {
              await owner.waitFromMessage(syncing, lateField ? 6000 : 6500);
              if (lateField) {
                // Move past submit, the date picker and date editor to a target distinct from recovery.
                // Hold Shift across four real Tab presses. The observer still requires
                // all four Tab releases on the live page before prompt removal.
                await page.keyboard.down('Shift');
                try {
                  for (let i = 0; i < 4; i++) await page.keyboard.press('Tab');
                } finally {
                  await page.keyboard.up('Shift');
                }
                await expectFocusVisible(note);
              } else {
                captures.push(await captureKeyboardFocus(submit, 'Shift+Tab'));
              }
            }
            await expect(owner.status).toHaveText(message);
            await expect(wrapper).toHaveAttribute('data-lifecycle-state', state);
            await expect(start).toHaveCount(0);
            const destination = lateField ? note : blocked ? view : submit;
            const removal = await destination.evaluate((node, log) => ({
              focused: node === log.active, finalTabHere: node === log.stop, keys: log.completed,
            }), sample);
            const reversed = lateField ? 4 : path === 'late move' || movedAway ? 1 : 0;
            const forward = blocked ? 2 : path === 'surviving submit' ? 0 : 1;
            expect(removal.keys, 'Tab releases before Start over removal')
              .toEqual([...Array(forward).fill('Tab'), ...Array(reversed).fill('Shift+Tab')]);
            if (reversed) expect(removal.finalTabHere, 'late Tab reached the intended control').toBe(true);
            expect(removal.focused, 'active control in the removal turn').toBe(true);
            await expectFocusVisible(destination);
            // Sample the recovered or preserved indicator without another key.
            const at = await page.evaluate(() => performance.now());
            const contrast = await expectSurfaceContrast(destination, 'focus');
            terminalPaint = { at, contrast };
            await expect(destination).toBeFocused();
            // Tab while the confirmation's own five-second Hide control still exists.
            await page.keyboard.press('Tab');
            if (lateField) {
              await expectFocusVisible(form.locator('fluent-text-input[name="EffectiveDate"]'));
            } else if (state === 'rejected') {
              await expectFocusVisible(wrapper.getByTestId('fc-rejection-edit-retry'));
              if (blocked) {
                await expectKeyboardFocus(view, 'Shift+Tab');
                await page.keyboard.press('Enter');
                await expect(view).toHaveCount(0);
                await expectFocusVisible(submit);
              }
            } else if (state === 'confirmed' || state === 'idempotent-confirmed') {
              await expect(wrapper.getByRole('button', { name: 'Hide this message', exact: true })).toBeFocused();
            } else {
              await expect(page.getByRole('button', { name: 'Inline + popover (1 field)', exact: true })).toBeFocused();
            }
            await expectFieldValue(form, 'Amount', '2');
            await expectFieldValue(form, 'Note', 'OI16');
            await page.waitForTimeout(3100);
          } finally {
            // Keep each observation even if a different check failed. A previous
            // assertion still takes precedence over any missing diagnostics.
            const missing = (error: unknown) => { unavailable.push(String(error)); return undefined; };
            const events = await sample.evaluate(log => log.events).catch(missing);
            ownerHistory = await owner.messages().catch(missing);
            formHistory = await writes().catch(missing);
            const paint = await Promise.all(captures.map(async capture => ({
              at: capture.at, ring: capture.ring, minimum: await capture.checkContrast().catch(missing) ?? null,
            })));
            await info.attach('command-focus', {
              contentType: 'application/json',
              body: JSON.stringify({ events, paint, terminalPaint: terminalPaint ?? null, ownerHistory, formHistory, unavailable }),
            });
          }
          expect(unavailable, 'complete command focus and paint evidence').toEqual([]);
          expectCommandHistory(ownerHistory!, ...expected, message);
          expect(formHistory).toEqual(ownerHistory);
        });
      }
    }
  });
}
