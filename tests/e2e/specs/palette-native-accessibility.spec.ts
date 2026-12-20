import type { Locator } from '@playwright/test';
import { expect, test } from '../fixtures/index.js';
import { fieldEditorByLabel } from '../helpers/fluent-fields.js';
import { applyTextSpacing, removeTextSpacing, settlePaint } from '../helpers/responsive-accessibility.js';
import { observeAnnouncements, observeLiveWrites, observeShellFocus } from '../helpers/announcement-observers.js';

test('palette keeps native combobox relationships across selection, empty results and reopening', async ({ page }) => {
  await page.goto('/counter');
  await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
  const trigger = page.getByTestId('fc-palette-trigger');
  await trigger.click();

  const palette = page.getByTestId('fc-palette-root');
  const input = palette.getByTestId('fc-palette-search').locator('input');
  await expect(input).toHaveAttribute('role', 'combobox');
  await expect(input).toHaveAccessibleName(/Search projections/);
  await expect(palette.getByRole('combobox')).toHaveCount(1);
  await expect(input).toBeFocused();

  const relationships = () => input.evaluate(control => {
    const native = control as HTMLInputElement;
    const listbox = document.querySelector('[data-testid="fc-palette-root"] [role="listbox"]');
    const selected = listbox?.querySelector('[role="option"][aria-selected="true"]') ?? null;
    return {
      controlsActualListbox: native.ariaControlsElements?.length === 1 && native.ariaControlsElements[0] === listbox,
      ownsSelectedOption: native.ariaActiveDescendantElement === selected && selected !== null,
      selected: selected?.textContent?.trim(),
    };
  });

  await input.fill('counter');
  await expect(palette.getByRole('option')).toHaveText(['CounterProjection', 'ConfigureCounterCommand']);
  await expect(input).toHaveAttribute('aria-expanded', 'true');
  await expect(input).toHaveAttribute('aria-autocomplete', 'list');
  await expect(input).toHaveAttribute('aria-haspopup', 'listbox');
  await expect.poll(relationships).toEqual({ controlsActualListbox: true, ownsSelectedOption: true, selected: 'CounterProjection' });
  const selection = () => input.evaluate(control => {
    const native = control as HTMLInputElement;
    return [native.selectionStart, native.selectionEnd];
  });
  await input.evaluate(control => (control as HTMLInputElement).setSelectionRange(2, 2));
  await input.press('Shift+ArrowDown');
  await expect.poll(selection).toEqual([2, 'counter'.length]);
  await expect.poll(relationships).toEqual({ controlsActualListbox: true, ownsSelectedOption: true, selected: 'CounterProjection' });

  await input.press('ArrowDown');
  await expect.poll(relationships).toEqual({ controlsActualListbox: true, ownsSelectedOption: true, selected: 'ConfigureCounterCommand' });
  await expect(input).toBeFocused();
  await input.press('ArrowUp');
  await expect.poll(relationships).toEqual({ controlsActualListbox: true, ownsSelectedOption: true, selected: 'CounterProjection' });

  await input.fill('configure');
  await expect(palette.getByRole('option')).toHaveText(['ConfigureCounterCommand']);
  await expect.poll(relationships).toEqual({ controlsActualListbox: true, ownsSelectedOption: true, selected: 'ConfigureCounterCommand' });

  const emptyQuery = 'no-match-native-palette-136-'.repeat(10);
  await input.fill(emptyQuery);
  await expect(palette.getByRole('option')).toHaveCount(0);
  await expect.poll(() => input.evaluate(control => {
    const native = control as HTMLInputElement;
    return { active: native.ariaActiveDescendantElement, controlledCount: native.ariaControlsElements?.length ?? 0, expanded: native.getAttribute('aria-expanded') };
  })).toEqual({ active: null, controlledCount: 0, expanded: 'false' });
  await input.press('ArrowUp');
  await expect.poll(selection).toEqual([0, 0]);
  await input.press('ArrowDown');
  await expect.poll(selection).toEqual([emptyQuery.length, emptyQuery.length]);

  await input.press('Escape');
  await expect(palette).toHaveCount(0);
  await expect(trigger).toBeFocused();
  await trigger.click();
  await input.fill('counter');
  await expect.poll(relationships).toEqual({ controlsActualListbox: true, ownsSelectedOption: true, selected: 'CounterProjection' });
  await expect(input).toHaveAttribute('aria-expanded', 'true');
  await expect(palette.getByRole('combobox')).toHaveCount(1);
  await expect(input).toBeFocused();
});

test('palette synchronizes delayed and replaced shadow inputs and stops on unregister', async ({ page }) => {
  await page.goto('/counter');
  await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
  const result = await page.evaluate(async () => {
    const modulePath = '/_content/Hexalith.FrontComposer.Shell/js/fc-keyboard.js';
    const keyboard = await import(/* @vite-ignore */ modulePath);
    const root = document.createElement('div');
    const host = document.createElement('div');
    host.dataset.testid = 'fc-palette-search';
    host.dataset.fcPaletteControls = 'delayed-palette-results';
    host.dataset.fcPaletteExpanded = 'true';
    host.dataset.fcPaletteActiveDescendant = 'delayed-option';
    host.setAttribute('aria-label', 'Delayed search');
    const shadow = host.attachShadow({ mode: 'open' });
    root.append(host);
    const results = document.createElement('div');
    results.id = 'delayed-palette-results';
    results.style.cssText = 'height: 80px; overflow-y: auto';
    const listbox = document.createElement('ul');
    listbox.setAttribute('role', 'listbox');
    listbox.style.cssText = 'margin: 0; padding: 48px 0 0';
    const option = document.createElement('li');
    option.id = 'delayed-option';
    option.style.height = '24px';
    option.setAttribute('role', 'option');
    listbox.append(option);
    results.append(listbox);
    root.append(results);
    document.body.append(root);
    const frames = async () => {
      await new Promise<void>(resolve => requestAnimationFrame(() => requestAnimationFrame(() => resolve())));
    };
    try {
      keyboard.registerPaletteKeyFilter(root);
      keyboard.unregisterPaletteKeyFilter(root);
      const stopped = document.createElement('input');
      shadow.append(stopped);
      await frames();
      const stoppedBeforeInitialization = stopped.getAttribute('role') === null;
      stopped.remove();

      keyboard.registerPaletteKeyFilter(root);
      await frames();
      const delayed = document.createElement('input');
      shadow.append(delayed);
      await frames();
      const delayedSynchronized = delayed.getAttribute('role') === 'combobox'
        && delayed.ariaControlsElements?.[0] === listbox
        && delayed.ariaActiveDescendantElement === option;
      delayed.remove();
      const replacement = document.createElement('input');
      shadow.append(replacement);
      await frames();
      const replacementSynchronized = replacement.getAttribute('role') === 'combobox'
        && replacement.ariaActiveDescendantElement === option;
      // Shrinking the pane alone should reveal the active option until unregister.
      results.style.height = '40px';
      await frames();
      const revealed = option.getBoundingClientRect().bottom <= results.getBoundingClientRect().bottom;
      keyboard.unregisterPaletteKeyFilter(root);
      results.style.height = '28px';
      await frames();
      const stoppedResizing = option.getBoundingClientRect().bottom > results.getBoundingClientRect().bottom;
      replacement.remove();
      const afterDispose = document.createElement('input');
      shadow.append(afterDispose);
      host.dataset.fcPaletteExpanded = 'false';
      await frames();
      return { stoppedBeforeInitialization, delayedSynchronized, replacementSynchronized, revealed, stoppedResizing, stoppedAfterDisposal: afterDispose.getAttribute('role') === null };
    } finally {
      keyboard.unregisterPaletteKeyFilter(root);
      root.remove();
    }
  });
  expect(result).toEqual({ stoppedBeforeInitialization: true, delayedSynchronized: true, replacementSynchronized: true, revealed: true, stoppedResizing: true, stoppedAfterDisposal: true });
});

test('palette retains host compatibility semantics when native reflection is unavailable', async ({ page }) => {
  await page.goto('/counter');
  await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
  await page.evaluate(() => {
    for (const prototype of [Element.prototype, HTMLElement.prototype, HTMLInputElement.prototype]) {
      for (const name of ['ariaControlsElements', 'ariaActiveDescendantElement']) {
        if (Object.getOwnPropertyDescriptor(prototype, name)?.configurable) Reflect.deleteProperty(prototype, name);
      }
    }
  });
  await page.getByTestId('fc-palette-trigger').click();
  const host = page.getByTestId('fc-palette-search');
  const input = host.locator('input');
  expect(await input.evaluate(control => 'ariaControlsElements' in control || 'ariaActiveDescendantElement' in control)).toBe(false);
  await input.fill('counter');
  await expect(host).toHaveAttribute('role', 'combobox');
  await expect(host).toHaveAttribute('aria-controls', 'fc-palette-results-listbox');
  await expect(host).toHaveAttribute('aria-activedescendant', 'fc-palette-result-0');
  await input.press('ArrowDown');
  await expect(host).toHaveAttribute('aria-activedescendant', 'fc-palette-result-1');
  await expect(input).toBeFocused();
  await input.fill('no-match-fallback-136');
  await expect(host).not.toHaveAttribute('aria-activedescendant');
  await expect(host).toHaveAttribute('aria-expanded', 'false');
});

for (const intentSource of ['reservation', 'pre-reservation'] as const) {
  for (const registration of ['before', 'after'] as const) {
    test(`delayed palette opening respects Tab with ${intentSource} intent and interop ${registration} showModal`, async ({ page }) => {
      await page.goto('/counter');
      await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
      const handle = await page.evaluateHandle(async ({ registration, intentSource }) => {
        const path = '/_content/Hexalith.FrontComposer.Shell/js/';
        const keyboard = await import(path + 'fc-keyboard.js');
        const focus = await import(path + 'fc-focus.js');
        const w = window as Window & { __fcOverlayOpenIntent?: unknown; __fcModalReservation?: unknown; __fcOverlayOrigin?: unknown };
        const origin = document.createElement('button');
        origin.dataset.testid = 'fc-palette-trigger';
        const next = document.createElement('button');
        next.id = 'post-tab-outside';
        document.body.append(origin, next);
        origin.focus();
        w.__fcModalReservation = null;
        w.__fcOverlayOpenIntent = null;
        if (intentSource === 'reservation') {
          focus.captureOverlayOrigin(null, true);
        } else {
          // Capture only the pre-reservation keyboard intent (no __fcModalReservation yet).
          origin.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, composed: true }));
        }
        const host = document.createElement('fluent-dialog');
        host.innerHTML = '<div id="palette" class="fc-palette-root" data-testid="fc-palette-root" data-fc-dialog-label="Command palette">'
          + '<div data-testid="fc-palette-search" autofocus aria-label="Search" data-fc-palette-controls="choices" '
          + 'data-fc-palette-expanded="true" data-fc-palette-active-descendant="choice"></div>'
          + '<div id="choices"><ul role="listbox"><li id="choice" role="option" aria-selected="true" tabindex="-1">Choice</li>'
          + '<li id="second" role="option" tabindex="-1">Second</li></ul></div>'
          + '<button id="inside">Another target</button></div>';
        document.body.append(host);
        const root = host.firstElementChild as HTMLElement;
        const search = root.firstElementChild as HTMLElement;
        search.attachShadow({ mode: 'open' }).append(document.createElement('input'));
        const dialog = host.shadowRoot!.querySelector('dialog')!;
        root.addEventListener('keydown', event => {
          if ((event as KeyboardEvent).key !== 'ArrowDown') return;
          root.querySelector('#choice')!.removeAttribute('aria-selected');
          root.querySelector('#second')!.setAttribute('aria-selected', 'true');
          search.setAttribute('data-fc-palette-active-descendant', 'second');
        });
        const register = () => {
          keyboard.registerPaletteKeyFilter(root);
          keyboard.focusElement(search);
        };
        if (registration === 'before') register();
        const entries: string[] = [];
        const focusGuard = new AbortController();
        const recordFocus = (e: FocusEvent) => {
          const node = e.composedPath()[0] as HTMLElement;
          entries.push(node.id || node.tagName);
        };
        return {
          hasPreReservationOnly: () => Boolean(w.__fcOverlayOpenIntent) && !w.__fcModalReservation,
          moved: () => document.activeElement === next,
          show: async () => {
            document.addEventListener('focusin', recordFocus, { capture: true, signal: focusGuard.signal });
            host.dispatchEvent(new CustomEvent('beforetoggle', { detail: { newState: 'open' } }));
            dialog.showModal();
            await Promise.resolve();
            if (registration === 'after') register();
            host.dispatchEvent(new CustomEvent('toggle', { detail: { newState: 'open' } }));
            return { entries, contained: root.contains(document.activeElement) };
          },
          entries,
          cleanup: () => {
            focusGuard.abort();
            dialog.close();
            host.remove();
            origin.remove();
            next.remove();
            w.__fcModalReservation = null;
            w.__fcOverlayOpenIntent = null;
          },
        };
      }, { registration, intentSource });
      try {
        if (intentSource === 'pre-reservation') {
          expect(await handle.evaluate(h => h.hasPreReservationOnly())).toBe(true);
        }
        await page.keyboard.press('Tab');
        expect(await handle.evaluate(h => h.moved())).toBe(true);
        expect(await handle.evaluate(h => h.show())).toEqual({ entries: ['palette'], contained: true });
        await page.keyboard.press('ArrowDown');
        await expect(page.locator('#second')).toHaveAttribute('aria-selected', 'true');
        await expect(page.locator('#palette')).toBeFocused();
        await page.keyboard.press('Tab');
        await expect(page.locator('#inside')).toBeFocused();
        await settlePaint(page);
        expect(await handle.evaluate(h => h.entries)).toEqual(['palette', 'inside']);
      } finally {
        await handle.evaluate(h => h.cleanup());
      }
    });
  }
}

test('palette entry handles deferred editor upgrade, toggle fallback, reopen, blur, tall rows and detached roots', async ({ page }) => {
  await page.goto('/counter');
  await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
  const result = await page.evaluate(async () => {
    const modulePath = '/_content/Hexalith.FrontComposer.Shell/js/fc-keyboard.js';
    const keyboard = await import(/* @vite-ignore */ modulePath);
    const frames = () => new Promise<void>(resolve => requestAnimationFrame(() => requestAnimationFrame(() => resolve())));

    // 1. Detached element does not leak global listeners or attach accessibility state.
    const detachedRoot = document.createElement('div');
    keyboard.registerPaletteKeyFilter(detachedRoot);
    const detachedSkipped = !(detachedRoot as unknown as { __fcPaletteAccessibility?: unknown }).__fcPaletteAccessibility;

    // 2. Deferred shadow <input> upgrade transfers focus from .fc-palette-root once <input> mounts,
    //    and reopening a connected dialog resets state.entered.
    const host = document.createElement('fluent-dialog');
    host.innerHTML = '<div data-testid="fc-palette-root" data-fc-dialog-label="Command palette">'
      + '<div data-testid="fc-palette-search" autofocus aria-label="Search" data-fc-palette-controls="tall-results" '
      + 'data-fc-palette-expanded="true" data-fc-palette-active-descendant="tall-option"></div>'
      + '<div id="tall-results" style="height: 40px; overflow-y: auto; position: relative">'
      + '<ul role="listbox" style="margin: 0; padding: 12px 0 0"><li id="tall-option" role="option" aria-selected="true" '
      + 'style="height: 70px; outline-style: none; outline-width: 8px; outline-offset: 4px">Tall</li></ul></div></div>';
    document.body.append(host);
    const root = host.firstElementChild as HTMLElement;
    const search = root.firstElementChild as HTMLElement;
    const shadow = search.attachShadow({ mode: 'open' });
    const dialog = host.shadowRoot!.querySelector('dialog')!;
    const results = root.querySelector<HTMLElement>('#tall-results')!;
    const tallOption = root.querySelector<HTMLElement>('#tall-option')!;
    try {
      // Open BEFORE shadow <input> exists.
      host.dispatchEvent(new CustomEvent('beforetoggle', { detail: { newState: 'open' } }));
      dialog.showModal();
      await Promise.resolve();
      const heldOnRoot = document.activeElement === root;

      // Mount the delayed shadow <input>; focus should transfer with combobox ARIA.
      const upgraded = document.createElement('input');
      shadow.append(upgraded);
      await frames();
      const upgradedFocused = shadow.activeElement === upgraded && upgraded.getAttribute('role') === 'combobox';

      // Tall option keeps top visible without oscillating across frames (and outline-style: none gives 0 outset).
      const scrollAfterFirst = results.scrollTop;
      const topAfterFirst = tallOption.getBoundingClientRect().top - results.getBoundingClientRect().top;
      await frames();
      const scrollAfterSecond = results.scrollTop;
      const tallStable = topAfterFirst >= -0.5 && scrollAfterFirst === scrollAfterSecond;

      // Blurring <input> to document.body without focusin clears focusedEditor so later replacement does NOT steal focus.
      upgraded.blur();
      await Promise.resolve();
      const afterBlurReplacement = document.createElement('input');
      shadow.replaceChildren(afterBlurReplacement);
      await frames();
      const blurRespected = shadow.activeElement !== afterBlurReplacement;

      // Reopening the same connected dialog resets state.entered and focuses the editor again.
      dialog.close();
      await Promise.resolve();
      host.dispatchEvent(new CustomEvent('beforetoggle', { detail: { newState: 'open' } }));
      dialog.showModal();
      await Promise.resolve();
      const reopenFocused = shadow.activeElement === afterBlurReplacement;

      dialog.close();
      keyboard.unregisterPaletteKeyFilter(root);

      // 3. focusElement fallback via toggle when beforetoggle preceded mount and accessibility was absent.
      const fallbackHost = document.createElement('fluent-dialog');
      fallbackHost.innerHTML = '<div data-testid="fc-palette-root" data-fc-dialog-label="Command palette">'
        + '<div data-testid="fc-palette-search" aria-label="Search" data-fc-palette-controls="fb-results" '
        + 'data-fc-palette-expanded="false"></div><div id="fb-results"></div></div>';
      document.body.append(fallbackHost);
      const fbRoot = fallbackHost.firstElementChild as HTMLElement;
      const fbSearch = fbRoot.firstElementChild as HTMLElement;
      const fbShadow = fbSearch.attachShadow({ mode: 'open' });
      const fbInput = document.createElement('input');
      fbShadow.append(fbInput);
      const fbDialog = fallbackHost.shadowRoot!.querySelector('dialog')!;
      try {
        keyboard.focusElement(fbSearch);
        fbDialog.showModal();
        fallbackHost.dispatchEvent(new CustomEvent('toggle', { detail: { newState: 'open' } }));
        await Promise.resolve();
        const toggleFallbackFocused = fbShadow.activeElement === fbInput;

        // 4. Pre-focused shadow <input> at registration time still gets replacement repair.
        keyboard.unregisterPaletteKeyFilter(fbRoot);
        fbInput.focus();
        keyboard.registerPaletteKeyFilter(fbRoot);
        const preFocusedReplacement = document.createElement('input');
        fbShadow.replaceChildren(preFocusedReplacement);
        await frames();
        const preFocusedRepaired = fbShadow.activeElement === preFocusedReplacement;

        fbDialog.close();
        keyboard.unregisterPaletteKeyFilter(fbRoot);
        return { detachedSkipped, heldOnRoot, upgradedFocused, tallStable, blurRespected, reopenFocused, toggleFallbackFocused, preFocusedRepaired };
      } finally {
        fbDialog.close();
        keyboard.unregisterPaletteKeyFilter(fbRoot);
        fallbackHost.remove();
      }
    } finally {
      dialog.close();
      keyboard.unregisterPaletteKeyFilter(root);
      host.remove();
    }
  });
  expect(result).toEqual({
    detachedSkipped: true,
    heldOnRoot: true,
    upgradedFocused: true,
    tallStable: true,
    blurRespected: true,
    reopenFocused: true,
    toggleFallbackFocused: true,
    preFocusedRepaired: true,
  });

  // Verify the real Blazor-scoped .fc-palette-root[tabindex="-1"]:focus fallback focus ring.
  await page.evaluate(() => {
    const Dialog = customElements.get('fluent-dialog')!;
    const show = Dialog.prototype.show as (this: HTMLElement) => void;
    Dialog.prototype.show = function (this: HTMLElement): void {
      setTimeout(() => show.call(this), 250);
    };
  });
  const trigger = page.getByTestId('fc-palette-trigger');
  await trigger.focus();
  await page.keyboard.press('Enter');
  await page.keyboard.press('Tab');
  const root = page.getByTestId('fc-palette-root');
  await expect(root).toBeFocused();
  const fallbackRing = await root.evaluate(node => {
    const css = getComputedStyle(node);
    return {
      tabIndex: node.getAttribute('tabindex'),
      outlineStyle: css.outlineStyle,
      outlineWidth: parseFloat(css.outlineWidth),
    };
  });
  expect(fallbackRing.tabIndex).toBe('-1');
  expect(fallbackRing.outlineStyle).not.toBe('none');
  expect(fallbackRing.outlineWidth).toBeGreaterThanOrEqual(2);
  await page.keyboard.press('Escape');
  await expect(root).toHaveCount(0);
});

test('a replaced editor is synchronized before first focus and early removal cleans up', async ({ page }) => {
  await page.goto('/counter');
  await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
  const result = await page.evaluate(async () => {
    const trigger = document.querySelector<HTMLElement>('[data-testid=fc-palette-trigger]')!;
    const host = document.createElement('fluent-dialog');
    host.innerHTML = '<div data-testid="fc-palette-root" data-fc-dialog-label="Command palette">'
      + '<div data-testid="fc-palette-search" autofocus aria-label="Search" data-fc-palette-controls="choices" '
      + 'data-fc-palette-expanded="true" data-fc-palette-active-descendant="choice"></div>'
      + '<div id="choices"><ul role="listbox"><li id="choice" role="option" aria-selected="true" tabindex="-1">Choice</li></ul></div></div>';
    document.body.append(host);
    const root = host.firstElementChild!;
    const shadow = root.firstElementChild!.attachShadow({ mode: 'open' });
    const dialog = host.shadowRoot!.querySelector('dialog')!;
    const toggle = () => host.dispatchEvent(new CustomEvent('beforetoggle', { detail: { newState: 'open' } }));
    shadow.append(document.createElement('input'));
    trigger.focus();
    toggle();
    await Promise.resolve();
    const cancelled = !dialog.inert && trigger.matches(':focus-within');
    toggle();
    dialog.showModal();
    let replacement = document.createElement('input');
    const entries: boolean[] = [];
    host.addEventListener('focusin', e => entries.push(e.composedPath()[0] === replacement
      && replacement.getAttribute('aria-label') === 'Search' && replacement.role === 'combobox'
      && replacement.ariaControlsElements?.[0] === root.querySelector('[role=listbox]')
      && replacement.ariaActiveDescendantElement === root.querySelector('#choice')));
    shadow.replaceChildren(replacement);
    await Promise.resolve();
    replacement = document.createElement('input');
    shadow.replaceChildren(replacement);
    await Promise.resolve();
    const restored = shadow.activeElement === replacement;
    toggle();
    const duplicate = dialog.inert;
    const other = document.createElement('button');
    root.append(other);
    shadow.replaceChildren(document.createElement('input'));
    other.focus();
    await Promise.resolve();
    const respected = document.activeElement === other;
    dialog.close();
    host.remove();
    await Promise.resolve();
    const detached = document.createElement('input');
    shadow.replaceChildren(detached);
    return { cancelled, entries, restored, respected, duplicate, cleaned: detached.dispatchEvent(new KeyboardEvent('keydown', {
      key: 'Escape', bubbles: true, composed: true, cancelable: true,
    })) };
  });
  expect(result).toEqual({ cancelled: true, entries: [true, true, false], restored: true, respected: true, duplicate: false, cleaned: true });
});

test('Escape at first search focus closes the palette and returns once', async ({ page }) => {
  await page.goto('/counter');
  await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
  const trigger = page.getByTestId('fc-palette-trigger');
  await trigger.focus();
  const writes = await observeAnnouncements(page.locator('body'));
  const log = await page.evaluateHandle(() => {
    const events = { prevented: null as boolean | null, returns: 0 };
    document.addEventListener('focusin', event => {
      const node = event.composedPath()[0];
      if (event.target instanceof Element && event.target.matches('[data-testid="fc-palette-trigger"]')) events.returns++;
      if (events.prevented !== null || !(node instanceof HTMLInputElement)
        || !(event.target instanceof Element && event.target.matches('[data-testid="fc-palette-search"]'))) return;
      events.prevented = false;
      // Dispatch synchronously, before a Blazor round trip can install the guards.
      events.prevented = !node.dispatchEvent(new KeyboardEvent('keydown', {
        key: 'Escape', code: 'Escape', bubbles: true, composed: true, cancelable: true,
      }));
    }, true);
    return events;
  });
  await page.keyboard.press('Enter');
  await expect.poll(() => log.jsonValue()).toEqual({ prevented: true, returns: 1 });
  await expect(page.getByTestId('fc-palette-root')).toHaveCount(0);
  await expect(trigger).toBeFocused();
  await page.keyboard.press('Escape');
  await page.keyboard.press('Tab');
  await settlePaint(page);
  await expect(trigger).not.toBeFocused();
  expect((await log.jsonValue()).returns).toBe(1);
  const messages = await writes.evaluate(observer => {
    observer.stop();
    return observer.revisions.map(revision => revision.text);
  });
  expect(messages).toEqual([]);
});

// Observe actual composed focus, including the semantics exposed at entry. A later
// render can make the final tree correct while changing the focused control's role.
for (const viewport of [{ width: 1280, height: 900 }, { width: 900, height: 900 }, { width: 320, height: 225 }]) {
  test(`palette enters a named combobox once per open and coalesces AM-28 at ${viewport.width}px`, async ({ page }) => {
    await page.setViewportSize(viewport);
    await page.goto('/counter');
    await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
    const trigger = page.getByTestId('fc-palette-trigger');
    const palette = page.getByTestId('fc-palette-root');
    const input = palette.getByTestId('fc-palette-search').locator('input');
    const live = palette.getByTestId('fc-palette-live');
    const label = 'Search projections, commands, recent… (type ? for shortcuts)';
    await trigger.focus();

    const bodyWrites = await observeLiveWrites(page.locator('body'));
    for (let open = 0; open < 2; open++) {
      const writes = await observeAnnouncements(page.locator('body'), '[data-testid="fc-palette-live"]');
      const observation = await page.evaluateHandle(() => {
        const entries: {
          tag: string; role: string | null; label: string | null; expanded: string | null;
          controls: boolean; selected: string[]; active: boolean;
        }[] = [];
        const controller = new AbortController();
        const options = { capture: true, signal: controller.signal };
        document.addEventListener('focusin', event => {
          const node = event.composedPath()[0] as Element;
          const list = document.querySelector('[data-testid="fc-palette-root"] [role="listbox"]');
          const selected = Array.from(list?.querySelectorAll('[role="option"][aria-selected="true"]') ?? []);
          entries.push({
            tag: node.tagName, role: node.getAttribute('role'), label: node.getAttribute('aria-label'),
            expanded: node.getAttribute('aria-expanded'),
            controls: node.ariaControlsElements?.length === 1 && node.ariaControlsElements[0] === list,
            selected: selected.map(option => option.id),
            active: selected.length === 1 && node.ariaActiveDescendantElement === selected[0],
          });
        }, options);
        return () => {
          controller.abort();
          return entries;
        };
      });
      await page.keyboard.press('Enter');
      await expect(input).toBeFocused();
      await expect(page.getByRole('alertdialog', { name: 'Command palette', exact: true })).toHaveCount(1);
      await expect(page.getByRole('dialog')).toHaveCount(0);
      await expect(palette.locator('[role="dialog"], [role="alertdialog"]')).toHaveCount(0);
      await expect(input).toHaveAccessibleName(label);
      await expect(palette.locator('[role="status"], [aria-live]')).toHaveCount(1);
      await expect(live).toHaveAttribute('aria-live', 'polite');
      await expect(live).toHaveAttribute('aria-atomic', 'true');
      await expect(live).toBeEmpty();
      await expect(palette.getByRole('option', { selected: true })).toHaveCount(1);

      await page.keyboard.type('counter');
      const list = palette.getByRole('listbox', { name: 'Search results' });
      await expect(list.getByRole('group', { name: 'Projections' })).toHaveCount(1);
      await expect(list.getByRole('group', { name: 'Commands' })).toHaveCount(1);
      const selected = list.getByRole('option', { selected: true });
      await expect(selected).toHaveText('CounterProjection');
      await page.keyboard.press('ArrowDown');
      await expect(selected).toHaveText('ConfigureCounterCommand');
      await page.keyboard.press('ArrowUp');
      await expect(selected).toHaveText('CounterProjection');
      // The marker is present only for the accepted Ready render. A local value change
      // is earlier than the search debounce and does not establish a silence window.
      const completion = () => palette.getAttribute('data-fc-search-completed')
        .then(value => (value === null ? null : Number(value)));
      await expect.poll(completion).not.toBeNull();
      const initial = (await completion())!;
      await page.keyboard.press('ControlOrMeta+a');
      await page.keyboard.type('zzx');
      await expect.poll(completion).toBeGreaterThan(initial);
      await expect(list).toHaveCount(0);
      await expect(live).toHaveText('No commands or pages match.');
      const previous = (await completion())!;
      await page.keyboard.type(' ');
      await expect(input).toHaveValue('zzx ');
      await expect.poll(completion).toBeGreaterThan(previous);
      // Observe one full publication window starting at the equivalent Ready render.
      const settled = await page.evaluate(() => performance.now());
      await page.waitForFunction(at => performance.now() - at >= 250, settled);
      // Supersede zzz during search debounce. The following positive completion
      // must be observed even if Fluent batches the two edits together, and stay silent for 250 ms while open.
      const equivalent = (await completion())!;
      await page.keyboard.press('ControlOrMeta+a');
      await page.keyboard.insertText('zzz');
      await page.keyboard.press('ControlOrMeta+a');
      await page.keyboard.insertText('counter');
      await expect(input).toHaveValue('counter');
      await expect.poll(completion).toBeGreaterThan(equivalent);
      await expect(selected).toHaveText('CounterProjection');
      const supersededAt = await page.evaluate(() => performance.now());
      await page.waitForFunction(at => performance.now() - at >= 250, supersededAt);
      await expect(live).toBeEmpty();
      // Returning to populated results resets the prior zero-result latch so a subsequent zzx announces again.
      const populated = (await completion())!;
      await page.keyboard.press('ControlOrMeta+a');
      await page.keyboard.type('zzx');
      await expect.poll(completion).toBeGreaterThan(populated);
      await expect(list).toHaveCount(0);
      await expect(live).toHaveText('No commands or pages match.');
      expect(await writes.evaluate(log => log.stable())).toBe(true);
      const entries = await observation.evaluate(finish => finish());
      await expect(input).toBeFocused();
      expect(entries).toEqual([{
        tag: 'INPUT', role: 'combobox', label, expanded: 'true', controls: true,
        selected: [expect.stringMatching(/^fc-palette-result-\d+$/u)], active: true,
      }]);

      await page.keyboard.press('Escape');
      await expect(palette).toHaveCount(0);
      await expect(trigger).toBeFocused();
      const messages = await writes.evaluate(log => {
        log.stop();
        return log.revisions;
      });
      expect(messages.map(message => message.text)).toEqual([
        'No commands or pages match.',
        'No commands or pages match.',
      ]);
      expect(await bodyWrites()).toEqual(Array(2 * (open + 1)).fill('No commands or pages match.'));
      expect(messages[0].delay).toBeGreaterThanOrEqual(250);
      expect(messages[1].delay).toBeGreaterThanOrEqual(250);
    }
  });
}

for (const viewport of [{ width: 1280, height: 900 }, { width: 900, height: 900 }, { width: 320, height: 225 }]) {
test(`palette keeps the active option and hint in view during keyboard search and reflow at ${viewport.width}px`, async ({ page }) => {
  const constrained = { width: 320, height: 225 };
  const spacious = { width: 640, height: 480 };
  const projection = 'CounterProjection';
  const command = 'ConfigureCounterCommand';
  const hint = 'Search projections, commands, recent… (type ? for shortcuts)';
  const trigger = page.getByTestId('fc-palette-trigger');
  const palette = page.getByTestId('fc-palette-root');
  const input = palette.getByTestId('fc-palette-search').locator('input');
  const press = (key: string) => page.keyboard.press(key);

  await page.setViewportSize(viewport);
  await page.goto('/counter');
  await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();

  // The same read-only probe runs synchronously on entry, at first paint and after reflow.
  const geometry = await page.evaluateHandle(hint => (focused: Element, label?: string, opening = false) => {
    const root = document.querySelector('[data-testid="fc-palette-root"]');
    const results = root?.querySelector('[data-testid="fc-palette-results"]');
    // Fluent starts its dialog transition at opacity zero. Still check all geometry on that frame.
    const dialog = root?.closest('fluent-dialog')?.shadowRoot?.querySelector('dialog');
    const visibility = { checkOpacity: !opening || !dialog || getComputedStyle(dialog).opacity !== '0', checkVisibilityCSS: true };
    const failures: string[] = [];
    const parent = (node: Element): Element | null => node.assignedSlot ?? node.parentElement
      ?? (node.getRootNode() instanceof ShadowRoot ? (node.getRootNode() as ShadowRoot).host : null);

    const scale = (node: Element) => node instanceof HTMLElement && node.offsetHeight
      ? node.getBoundingClientRect().height / node.offsetHeight : 1;
    const sticky = [...root?.closest('fluent-dialog-body')?.shadowRoot?.querySelectorAll('*') ?? []]
      .filter(node => getComputedStyle(node).position === 'sticky');
    function checkBounds(name: string, container: Element | null, box: DOMRect, outset = 0) {
      let left = 0, top = 0, right = innerWidth, bottom = innerHeight;
      for (let ancestor = container; ancestor; ancestor = parent(ancestor)) {
        const css = getComputedStyle(ancestor);
        const rect = ancestor.getBoundingClientRect();
        const x = ancestor instanceof HTMLElement && ancestor.offsetWidth ? rect.width / ancestor.offsetWidth : 1;
        const y = scale(ancestor);
        if (ancestor === results || css.overflowX !== 'visible') {
          left = Math.max(left, rect.left + ancestor.clientLeft * x);
          right = Math.min(right, rect.left + (ancestor.clientLeft + ancestor.clientWidth) * x);
        }
        if (ancestor === results || css.overflowY !== 'visible') {
          top = Math.max(top, rect.top + ancestor.clientTop * y);
          bottom = Math.min(bottom, rect.top + (ancestor.clientTop + ancestor.clientHeight) * y);
        }
        if (results && ancestor !== results && (ancestor.scrollTop || ancestor.scrollLeft)) {
          failures.push('unexpected scroll outside results: ' + ancestor.tagName);
        }
        if (ancestor.matches(':modal')) break;
      }
      for (const header of sticky) {
        const bounds = header.getBoundingClientRect();
        if (bounds.width && bounds.height && bounds.right > box.left - outset && bounds.left < box.right + outset
          && bounds.top < box.bottom + outset && bounds.bottom > box.top - outset) failures.push('sticky overlap: ' + name);
      }
      if (!box.width || !box.height || box.left - outset < left - .5 || box.right + outset > right + .5
        || box.top - outset < top - .5 || box.bottom + outset > bottom + .5) {
        failures.push(`${name} [${box.left},${box.top},${box.right},${box.bottom}] outside [${left},${top},${right},${bottom}]`);
      }
    }

    // Fluent buttons paint a sharp shadow alongside the outline. The route h1 has no ring.
    function checkFocus(node: Element) {
      const css = getComputedStyle(node);
      const outline = css.outlineStyle === 'none' || css.outlineColor === 'rgba(0, 0, 0, 0)'
        ? 0 : parseFloat(css.outlineWidth) + parseFloat(css.outlineOffset);
      const spreads = Array.from(css.boxShadow.matchAll(/0px 0px 0px ([\d.]+)px/gu), match => parseFloat(match[1]));
      const extent = Math.max(0, outline, ...spreads);
      if (!node.checkVisibility(visibility)) failures.push('hidden focus target');
      if (node.matches('fluent-button') && !extent) failures.push('missing trigger focus ring');
      checkBounds(node.tagName, parent(node), node.getBoundingClientRect(), extent * scale(node));
    }

    if (!focused.matches(':focus')) failures.push('lost keyboard focus');
    checkFocus(focused);
    if (focused instanceof HTMLInputElement) {
      // The text field paints its focus underline inside its shadow wrapper.
      const wrapper = focused.closest('.root')!;
      const underline = getComputedStyle(wrapper, '::after');
      if (!parseFloat(underline.borderBottomWidth) || underline.content === 'none') failures.push('missing search underline');
      checkFocus(wrapper);
      checkFocus((focused.getRootNode() as ShadowRoot).host);
    }
    if (!label) return failures;

    const selected = results!.querySelectorAll('[role="option"][aria-selected="true"]');
    const option = selected[0];
    const text = option?.querySelector('.fc-palette-option-label');
    const help = root!.querySelector('.fc-palette-hint');
    if (selected.length !== 1 || focused.ariaActiveDescendantElement !== option) failures.push('wrong active descendant');
    if (text?.textContent?.trim() !== label) failures.push('expected ' + label);
    if (option) {
      const css = getComputedStyle(option);
      const stroke = parseFloat(css.outlineWidth);
      if (!stroke || css.outlineStyle === 'none') failures.push('missing selection outline');
      checkBounds('option', parent(option), option.getBoundingClientRect(), Math.max(0, stroke + parseFloat(css.outlineOffset)) * scale(option));
    }
    for (const node of [help, text]) {
      if (!node || !node.checkVisibility(visibility)) {
        failures.push('missing hint or option label');
        continue;
      }
      const range = document.createRange();
      range.selectNodeContents(node);
      checkBounds(node.textContent!, node, range.getBoundingClientRect());
    }
    if (help?.textContent?.trim() !== hint) failures.push('incomplete search hint');
    if (document.documentElement.scrollWidth > innerWidth) failures.push('horizontal page overflow');
    return failures;
  }, hint);
  async function expectVisibleFocus(target: Locator, label?: string) {
    await expect(target).toBeFocused();
    await expect.poll(() => target.evaluate((node, { check, label }) => check(node, label),
      { check: geometry, label })).toEqual([]);
  }

  async function openPalette(key = 'Enter') {
    if (key === 'Enter') await expectVisibleFocus(trigger);
    const first = await geometry.evaluateHandle(check => {
      const samples: string[][] = [];
      const entry = (event: FocusEvent) => {
        if (!(event.target instanceof Element && event.target.matches('[data-testid=fc-palette-search]'))) return;
        document.removeEventListener('focusin', entry, true);
        const editor = event.composedPath()[0] as HTMLInputElement;
        const sample = () => { samples.push(check(editor, 'Keyboard Shortcuts', true)); };
        sample();
        requestAnimationFrame(sample);
      };
      document.addEventListener('focusin', entry, true);
      return samples;
    });
    await press(key);
    await expect(input).toBeFocused();
    await expect(input).toHaveAccessibleName(hint);
    await settlePaint(page);
    expect(await first.jsonValue(), 'first focus and first paint').toEqual([[], []]);
    await expectSelection('Keyboard Shortcuts');
    await settlePaint(page);
    await expectSelection('Keyboard Shortcuts');
  }

  const expectSelection = (label: string) => expectVisibleFocus(input, label);

  for (let i = 0; i < 30 && !await trigger.evaluate(node => node.matches(':focus-within')); i++) await press('Tab');
  await openPalette();
  await press('Escape');
  await expect(palette).toHaveCount(0);
  await openPalette();
  await page.setViewportSize(constrained);
  await expectSelection('Keyboard Shortcuts');
  await applyTextSpacing(page);
  await settlePaint(page);
  await expectSelection('Keyboard Shortcuts');
  await page.emulateMedia({ forcedColors: 'active' });
  await settlePaint(page);
  await expectSelection('Keyboard Shortcuts');
  await removeTextSpacing(page);
  await page.emulateMedia({ forcedColors: 'none' });
  await page.setViewportSize(viewport);
  await page.keyboard.type('counter');
  await expect(input).toHaveValue('counter');
  const options = palette.getByRole('option');
  await expect(options).toHaveText([projection, command]);
  await expectSelection(projection);
  await press('ArrowDown');
  await expectSelection(command);
  await press('ArrowUp');
  await expectSelection(projection);
  await press('ArrowDown');
  await expectSelection(command);

  await press('ControlOrMeta+a');
  await page.keyboard.type('configure');
  await expect(input).toHaveValue('configure');
  await expect(options).toHaveText([command]);
  await expectSelection(command);
  await press('ControlOrMeta+a');
  await page.keyboard.type('counter');
  await expect(input).toHaveValue('counter');
  await expect(options).toHaveText([projection, command]);
  await expectSelection(projection);

  await page.setViewportSize(spacious);
  await press('ArrowDown');
  await expectSelection(command);
  // Verify the @media (min-height: 480px) sticky-header clearance and filtered reflow
  // under both text spacing and forced colors across spacious and constrained viewports.
  await applyTextSpacing(page);
  await settlePaint(page);
  await expectSelection(command);
  await page.emulateMedia({ forcedColors: 'active' });
  await settlePaint(page);
  await expectSelection(command);
  await page.setViewportSize(constrained);
  await settlePaint(page);
  await expectSelection(command);
  await page.setViewportSize(spacious);
  await press('ArrowUp');
  await settlePaint(page);
  await expectSelection(projection);
  await removeTextSpacing(page);
  await page.emulateMedia({ forcedColors: 'none' });
  await page.setViewportSize(constrained);
  await press('ArrowDown');
  await expectSelection(command);
  await press('Enter');
  await expect(page).toHaveURL(/\/commands\/Counter\/ConfigureCounterCommand$/);
  await expectVisibleFocus(page.getByRole('heading', { level: 1, name: 'Configure Counter', exact: true }));

  await press('Tab');
  await expect(page.getByRole('link', { name: 'Skip to content', exact: true })).toBeFocused();
  // Let the router announce the destination again without scripted focus.
  await page.goBack();
  await expect(page.getByRole('heading', { level: 1, name: 'Counter', exact: true })).toBeFocused();
  await page.goForward();
  await expect(page.getByRole('heading', { level: 1, name: 'Configure Counter', exact: true })).toBeFocused();
  await page.setViewportSize(viewport);
  await openPalette('Control+k');
  await press('Escape');
  await expect(palette).toHaveCount(0);
  await expectVisibleFocus(page.getByRole('heading', { level: 1, name: 'Configure Counter', exact: true }));
  await press('Tab');
  await expect(page.getByRole('link', { name: 'Skip to content', exact: true })).toBeFocused();
});
}

for (const width of [1280, 320]) {
  for (const method of ['Tab', 'direct', 'shortcut']) {
    test(`Configure Counter permits immediate ${method} reopen at ${width}px`, async ({ page }) => {
      await page.setViewportSize({ width, height: width === 320 ? 225 : 900 });
      await page.goto('/counter');
      await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
      const trigger = page.getByTestId('fc-palette-trigger');
      const input = page.getByTestId('fc-palette-search').locator('input');
      const heading = page.getByRole('heading', { level: 1, name: 'Configure Counter' });
      const selected = page.getByRole('option', { selected: true });
      const press = (key: string) => page.keyboard.press(key);
      await trigger.press('Enter');
      await expect(input).toBeFocused();
      await page.keyboard.type('counter');
      await expect(selected).toHaveText('CounterProjection');
      await press('ArrowDown');
      await expect(selected).toHaveText('ConfigureCounterCommand');
      const focus = await observeShellFocus(page);
      const live = await observeLiveWrites(page.locator('body'));
      await press('Enter');
      await expect(heading).toBeFocused();
      const expected = ['Configure Counter'];
      if (method === 'Tab') {
        await press('Tab');
        expected.push('Skip to content');
        if (width === 1280) {
          await press('Tab');
          expected.push('Skip to navigation');
        }
        await press('Tab');
        if (await page.locator('.fluent-layout:focus').count()) {
          expected.push('layout');
          await press('Tab');
        }
        expected.push('fc-hamburger-toggle');
        await press('Tab');
        await expect(page.getByRole('button', { name: /Change theme/ })).toBeFocused();
        expected.push('Change theme');
        await press('Tab');
        expected.push('fc-palette-trigger');
        expect(await focus()).toEqual(expected);
        await press('Tab');
        await expect(page.getByTestId('fc-settings-button')).toBeFocused();
        await press('Shift+Tab');
        expected.push('fc-settings-button', 'fc-palette-trigger');
      } else if (method === 'direct') {
        await trigger.focus();
        expected.push('fc-palette-trigger');
      }
      expect(await focus()).toEqual(expected);
      if (method !== 'shortcut') await expect(trigger).toBeFocused();
      await press(method === 'shortcut' ? 'Control+k' : 'Enter');
      await expect(input).toBeFocused();
      await expect(input).toHaveAccessibleName('Search projections, commands, recent… (type ? for shortcuts)');
      await press('Escape');
      await expect(method === 'shortcut' ? heading : trigger).toBeFocused();
      await press('Escape');
      await page.waitForTimeout(300);
      expected.push('fc-palette-search', method === 'shortcut' ? 'Configure Counter' : 'fc-palette-trigger');
      expect(await focus()).toEqual(expected);
      await press('Tab');
      if (method === 'shortcut') {
        await expect(page.getByRole('link', { name: 'Skip to content' })).toBeFocused();
      } else {
        const settings = page.getByTestId('fc-settings-button');
        await expect(settings).toBeFocused();
        if (method === 'Tab') {
          await press('Enter');
          await expect(page.locator('#fc-settings-heading')).toBeFocused();
          await press('Tab');
          await expect(page.getByRole('button', { name: 'Display density', exact: true })).toBeFocused();
          await press('Escape');
          await expect(settings).toBeFocused();
          expected.push('fc-settings-button', 'dialog', 'fc-settings-heading', 'accordion', 'fc-settings-button');
          expect(await focus()).toEqual(expected);
        }
        if (width === 1280) {
          for (const id of ['fc-nav-context-Counter', 'fc-nav-flyout-trigger-Counter', 'fc-nav-context-Default',
            'fc-nav-context-Specimens', 'fc-nav-flyout-trigger-Specimens']) {
            await press('Tab');
            await expect(page.getByTestId(id)).toBeFocused();
          }
        }
        await press('Tab');
        await expect(page.getByRole('navigation', { name: 'breadcrumb' }).getByRole('link', { name: 'Counter' })).toBeFocused();
        await press('Tab');
        await expect(fieldEditorByLabel(page.locator('.fc-command-form'), 'Name')).toBeFocused();
      }
      expect(await live()).toEqual([]);
    });
  }
}

for (const scenario of ['native close', 'content removed', 'host removed', 'Tab', 'superseded URL', 'late disposal']) {
  test(`delayed palette disposal respects ${scenario}`, async ({ page }) => {
    await page.goto('/counter');
    await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
    const heading = page.getByRole('main').getByRole('heading', { level: 1 });
    await expect(heading).toBeFocused();
    const trigger = page.getByTestId('fc-palette-trigger');
    await trigger.press('Enter');
    await expect(page.getByTestId('fc-palette-search').locator('input')).toBeFocused();
    const focus = await observeShellFocus(page);
    // Control the order of native close, DOM removal and the disposal interop.
    const transition = await page.evaluateHandle(async () => {
      const modulePath = '/_content/Hexalith.FrontComposer.Shell/js/fc-focus.js';
      const module = await import(modulePath);
      const root = document.querySelector('[data-testid="fc-palette-root"]')!;
      const host = root.closest('fluent-dialog')!;
      const dialog = host.shadowRoot!.querySelector('dialog')!;
      return { root, host, dialog, dispose: () => module.preserveRouteFocusAfterOverlay('/previous-route') };
    });
    if (scenario === 'late disposal') {
      await transition.evaluate(({ dialog }) => dialog.close());
      await expect(trigger).toBeFocused();
      await page.keyboard.press('Tab');
      await expect(page.getByTestId('fc-settings-button')).toBeFocused();
      await page.keyboard.press('Shift+Tab');
      await expect(trigger).toBeFocused();
      await transition.evaluate(({ dispose }) => dispose());
    } else {
      if (scenario === 'content removed') await transition.evaluate(({ root }) => root.remove());
      await transition.evaluate(({ dispose }) => dispose());
      if (scenario === 'Tab') await page.keyboard.press('Tab');
      if (scenario === 'superseded URL') await page.evaluate(() => history.pushState({}, '', '/counter/overview'));
      if (scenario === 'host removed') await transition.evaluate(({ host }) => host.remove());
      else await transition.evaluate(({ dialog }) => dialog.close());
    }
    const recover = ['native close', 'content removed', 'host removed'].includes(scenario);
    await expect(recover ? heading : trigger).toBeFocused();
    await page.keyboard.press('Tab');
    const next = recover ? page.getByRole('link', { name: 'Skip to content' }) : page.getByTestId('fc-settings-button');
    await expect(next).toBeFocused();
    await trigger.focus();
    await page.waitForTimeout(300);
    await expect(trigger).toBeFocused();
    expect((await focus()).filter(stop => stop === 'Counter')).toHaveLength(recover ? 1 : 0);
  });
}
