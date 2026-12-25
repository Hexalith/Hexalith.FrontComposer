import type { Locator } from '@playwright/test';

// Arm before Enter. Keep the actual nodes for identity checks and a serializable
// timeline for diagnostics, even if a Playwright assertion outlives the prompt.
export async function observeCommandFocus(wrapper: Locator) {
  return wrapper.evaluateHandle(root => {
    const events: { at: number; event: string; active: string; state: string | null; top?: number; bottom?: number }[] = [];
    const submit = root.querySelector('[type="submit"]');
    const note = root.querySelector('[name="Note"]');
    const record = (event: string) => {
      const node = document.activeElement;
      const active = node === submit ? 'submit' : node === note ? 'Note'
        : node?.getAttribute('data-testid') ?? node?.getAttribute('name')
          ?? node?.getAttribute('aria-label') ?? node?.tagName ?? 'none';
      const box = event === 'frame' || event === 'removed' ? node?.getBoundingClientRect() : undefined;
      events.push({ at: performance.now(), event, active, state: root.getAttribute('data-lifecycle-state'),
        top: box?.top, bottom: box?.bottom });
    };
    const tabs: string[] = [];
    let lastStop: Element | null = null;
    const key = (event: KeyboardEvent) => {
      const name = (event.shiftKey && event.key === 'Tab' ? 'Shift+' : '') + event.key;
      record(event.type + ' ' + name);
      if (event.type === 'keyup' && event.key === 'Tab') {
        tabs.push(name);
        lastStop = document.activeElement;
      }
    };
    const focus = () => {
      record('focus');
      const target = document.activeElement;
      requestAnimationFrame(() => {
        if (target === document.activeElement) record('frame');
      });
    };
    document.addEventListener('keydown', key, true);
    document.addEventListener('keyup', key, true);
    document.addEventListener('focusin', focus, true);

    const sample = {
      events, inserted: false, removed: false, stop: null as Element | null,
      active: null as Element | null, completed: [] as string[],
    };
    let prompt: Element | null = null;
    let message = '';
    const observer = new MutationObserver(() => {
      const text = root.querySelector('[data-testid="fc-surface-status"]')?.textContent?.trim() ?? '';
      if (message !== text) {
        message = text;
        record('status ' + message);
      }
      if (!prompt) {
        prompt = root.querySelector('[data-testid="fc-refresh-action"]');
        if (prompt) {
          sample.inserted = true;
          record('insert');
        }
      } else if (!prompt.isConnected && !sample.removed) {
        sample.removed = true;
        sample.completed = [...tabs];
        sample.stop = lastStop;
        // The Shell recovery observer runs in this same mutation checkpoint.
        queueMicrotask(() => {
          sample.active = document.activeElement;
          record('removed');
        });
      }
    });
    observer.observe(root, { subtree: true, childList: true, characterData: true });
    return sample;
  });
}
