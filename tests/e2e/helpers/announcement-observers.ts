import { expect, type Locator, type Page } from '@playwright/test';

const liveRegion = '[aria-live="polite"], [aria-live="assertive"], :is([role="status"], [role="alert"], [role="log"], output):not([aria-live="off"])';

// Mutation records retain node references, not snapshots. Walk each batch backwards,
// undoing later changes in local maps so even overwritten or detached text is visible.
export async function observeAnnouncements(root: Locator, selector = liveRegion) {
  return root.evaluateHandle((surface, { selector, single }) => {
    const revisions: { text: string; at: number; delay: number }[] = [];
    let owner = single ? surface.querySelector(selector) : null;
    let changed = 0;
    let churn = false;
    const input = () => { changed = performance.now(); };
    surface.addEventListener('input', input, true);

    const observer = new MutationObserver(records => {
      const at = performance.now();
      const values = new Map<Node, string>();
      const children = new Map<Node, Node[]>();
      const parents = new Map<Node, Node>();
      const batch: string[] = [];
      const contents = (node: Node): Node[] => children.get(node) ?? [...node.childNodes];
      const text = (node: Node): string => node instanceof Text
        ? values.get(node) ?? node.data : contents(node).map(text).join('');
      const inserted = (node: Node) => {
        if (node instanceof Element && node.matches(selector)) {
          if (single) {
            if (owner || node.getAttribute('aria-live') !== 'polite') churn = true;
            owner = node;
          }
          batch.push(text(node));
        } else {
          // Visit siblings in reverse too, since the batch is reversed once at delivery.
          contents(node).slice().reverse().forEach(inserted);
        }
      };
      const inside = (node: Node) => {
        for (let current: Node | null = node; current; current = parents.get(current) ?? current.parentNode) {
          if (current instanceof Element && current.matches(selector)) return true;
          if (current === surface) break;
        }
        return false;
      };

      for (const record of records.reverse()) {
        const { target, oldValue } = record;
        if (record.type === 'attributes') {
          if (single && target === owner && oldValue !== 'polite') churn = true;
        } else if (record.type === 'characterData') {
          if (target instanceof Text && inside(target)) batch.push(text(target));
          values.set(target, oldValue ?? '');
        } else {
          const added: Node[] = [...record.addedNodes];
          if (inside(target)) batch.push(added.map(text).join(''));
          else added.reverse().forEach(inserted);

          const prior = contents(target).filter(node => !added.includes(node));
          const index = record.nextSibling ? prior.indexOf(record.nextSibling) : prior.length;
          prior.splice(index, 0, ...record.removedNodes);
          children.set(target, prior);
          for (const removed of record.removedNodes) {
            if (owner && removed.contains(owner)) churn = true;
            parents.set(removed, target);
          }
        }
      }
      for (const value of batch.reverse()) {
        if (value.trim()) revisions.push({ text: value.trim(), at, delay: at - changed });
      }
    });
    observer.observe(surface, {
      childList: true, subtree: true, characterDataOldValue: true,
      attributeFilter: ['aria-live'], attributeOldValue: true,
    });
    return {
      revisions,
      stable: () => !churn && !!owner && owner.isConnected && owner === surface.querySelector(selector)
        && owner.getAttribute('aria-live') === 'polite',
      stop: () => {
        surface.removeEventListener('input', input, true);
        observer.disconnect();
      },
    };
  }, { selector, single: selector !== liveRegion });
}

export async function observeStatus(surface: Locator) {
  const status = surface.getByTestId('fc-surface-status');
  await expect(status).toHaveCount(1);
  await expect(status).toHaveAttribute('aria-live', 'polite');
  const observation = await observeAnnouncements(surface, '[data-testid="fc-surface-status"]');
  const messages = async () => {
    await expect(status).toHaveCount(1);
    expect(await observation.evaluate(log => log.stable()), 'persistent polite owner').toBe(true);
    return observation.evaluate(log => log.revisions.map(revision => revision.text));
  };
  const waitFromMessage = (text: string, delay: number) => observation.evaluate(async (log, args) => {
    const start = log.revisions.find(revision => revision.text === args.text);
    if (!start) throw new Error(`Missing announcement: ${args.text}`);
    await new Promise(resolve => setTimeout(resolve, Math.max(0, start.at + args.delay - performance.now())));
  }, { text, delay });
  return { status, messages, waitFromMessage };
}

export async function observeLiveWrites(root: Locator) {
  const events = await observeAnnouncements(root);
  return () => events.evaluate(log => log.revisions.map(revision => revision.text));
}

// Snapshot the real focus event before a later render can complete or replace the summary.
export async function observeSummaryFocus(page: Page) {
  const events = await page.evaluateHandle(selector => {
    const summaries: { title: string; description: string; errors: string[]; live: boolean }[] = [];
    document.addEventListener('focusin', event => {
      const node = event.composedPath()[0];
      if (!(node instanceof Element) || !node.matches('[data-testid="fc-validation-summary"]')) return;
      const reference = (attribute: string) =>
        document.getElementById(node.getAttribute(attribute) ?? '')?.textContent?.trim() ?? '';
      summaries.push({
        title: reference('aria-labelledby'),
        description: reference('aria-describedby'),
        errors: Array.from(node.querySelectorAll('[data-fc-validation-target]'), link => link.textContent!.trim()),
        live: !!node.closest(selector) || !!node.querySelector(selector),
      });
    }, true);
    return summaries;
  }, liveRegion);
  return () => events.jsonValue();
}
