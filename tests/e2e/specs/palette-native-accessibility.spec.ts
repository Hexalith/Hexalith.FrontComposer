import type { Locator } from '@playwright/test';
import { expect, test } from '../fixtures/index.js';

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

// Story 13.6 D3 - the palette exposes one named dialog. Fluent's native dialog step focuses its own
// entry point while opening; the search input must take focus in that same frame, so no rendered
// frame (and no assistive-technology notification) leaves focus resting on the dialog.
test('palette opens one named dialog and focuses its combobox in the opening frame', async ({ page }) => {
  await page.addInitScript(() => {
    const state = { frame: 0, recording: false, events: [] as { frame: number; target: string }[] };
    (window as typeof window & { __paletteEntry: typeof state }).__paletteEntry = state;
    const tick = () => { state.frame++; requestAnimationFrame(tick); };
    requestAnimationFrame(tick);
    document.addEventListener('focusin', event => {
      if (!state.recording) return;
      const deep = event.composedPath()[0];
      state.events.push({ frame: state.frame, target: deep instanceof Element ? deep.tagName : String(deep) });
    }, true);
  });
  await page.goto('/counter');
  await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
  const trigger = page.getByTestId('fc-palette-trigger');
  await trigger.focus();
  await page.evaluate(() => { (window as typeof window & { __paletteEntry: { recording: boolean } }).__paletteEntry.recording = true; });
  await page.keyboard.press('Enter');
  const palette = page.getByTestId('fc-palette-root');
  const input = palette.getByTestId('fc-palette-search').locator('input');
  await expect(input).toBeFocused();
  await page.waitForTimeout(300);

  await expect(page.getByRole('alertdialog', { name: 'Command palette', exact: true })).toHaveCount(1);
  await expect(page.getByRole('dialog')).toHaveCount(0);
  await expect(palette.locator('[role="dialog"], [role="alertdialog"]')).toHaveCount(0);
  const events = await page.evaluate(() => (window as typeof window & { __paletteEntry: { events: { frame: number; target: string }[] } }).__paletteEntry.events);
  const entry = events.findIndex(event => event.target === 'INPUT');
  expect(entry, 'the search input receives focus').toBeGreaterThanOrEqual(0);
  expect(events.slice(entry + 1), 'focus stays on the search input after entry').toEqual([]);
  expect(events.slice(0, entry).filter(event => event.frame !== events[entry].frame), 'no frame rests focus before the search input').toEqual([]);
  await expect(input).toHaveAttribute('role', 'combobox');

  await input.press('Escape');
  await expect(palette).toHaveCount(0);
  await expect(trigger).toBeFocused();
});

test('palette keeps the active option and hint in view during keyboard search and reflow', async ({ page }) => {
  const constrained = { width: 320, height: 225 };
  const spacious = { width: 640, height: 480 };
  const projection = 'CounterProjection';
  const command = 'ConfigureCounterCommand';
  const hint = 'Search projections, commands, recent… (type ? for shortcuts)';
  const trigger = page.getByTestId('fc-palette-trigger');
  const palette = page.getByTestId('fc-palette-root');
  const input = palette.getByTestId('fc-palette-search').locator('input');
  const press = (key: string) => page.keyboard.press(key);

  async function openPalette() {
    for (let i = 0; i < 30 && !await trigger.evaluate(node => node.matches(':focus-within')); i++) {
      await press('Tab');
    }
    await expectVisibleFocus(trigger);
    await press('Enter');
    await expectVisibleFocus(input);
    await expect(input).toHaveAccessibleName(hint);
    await page.keyboard.type('counter');
    await expect(input).toHaveValue('counter');
  }

  // Read the painted geometry without focusing, scrolling or using locator actions to help the app.
  async function expectVisibleFocus(target: Locator, label?: string) {
    await expect(target).toBeFocused();
    await expect.poll(() => target.evaluate((focused, { label, hint }) => {
      const root = document.querySelector('[data-testid="fc-palette-root"]');
      const results = root?.querySelector('[data-testid="fc-palette-results"]');
      const failures: string[] = [];
      const parent = (node: Element): Element | null => node.assignedSlot ?? node.parentElement
        ?? (node.getRootNode() instanceof ShadowRoot ? (node.getRootNode() as ShadowRoot).host : null);

      function checkBounds(name: string, container: Element | null, box: DOMRect, outset = 0) {
        let left = 0, top = 0, right = innerWidth, bottom = innerHeight;
        for (let ancestor = container; ancestor; ancestor = parent(ancestor)) {
          const css = getComputedStyle(ancestor);
          const rect = ancestor.getBoundingClientRect();
          if (ancestor === results || css.overflowX !== 'visible') {
            left = Math.max(left, rect.left + ancestor.clientLeft);
            right = Math.min(right, rect.left + ancestor.clientLeft + ancestor.clientWidth);
          }
          if (ancestor === results || css.overflowY !== 'visible') {
            top = Math.max(top, rect.top + ancestor.clientTop);
            bottom = Math.min(bottom, rect.top + ancestor.clientTop + ancestor.clientHeight);
          }
          if (ancestor.matches(':modal')) break;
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
        if (!node.checkVisibility({ checkOpacity: true, checkVisibilityCSS: true })) failures.push('hidden focus target');
        if (node.matches('fluent-button') && !extent) failures.push('missing trigger focus ring');
        checkBounds(node.tagName, parent(node), node.getBoundingClientRect(), extent);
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
        checkBounds('option', parent(option), option.getBoundingClientRect(), Math.max(0, stroke + parseFloat(css.outlineOffset)));
      }
      for (const node of [help, text]) {
        if (!node || !node.checkVisibility({ checkOpacity: true, checkVisibilityCSS: true })) {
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
    }, { label, hint })).toEqual([]);
  }

  const expectSelection = (label: string) => expectVisibleFocus(input, label);

  await page.setViewportSize(constrained);
  await page.goto('/counter');
  await page.locator('.fc-shell-root[data-fc-interactive="true"]').waitFor();
  await openPalette();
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
  await page.setViewportSize(constrained);
  await expectSelection(command);
  await page.setViewportSize(spacious);
  await press('ArrowUp');
  await expectSelection(projection);
  await page.setViewportSize(constrained);
  await press('ArrowDown');
  await expectSelection(command);
  await press('Enter');
  await expect(page).toHaveURL(/\/commands\/Counter\/ConfigureCounterCommand$/);
  await expectVisibleFocus(page.getByRole('heading', { level: 1, name: 'Configure Counter', exact: true }));

  await openPalette();
  await expectSelection(projection);
  await press('Escape');
  await expect(palette).toHaveCount(0);
  await expectVisibleFocus(trigger);
});
