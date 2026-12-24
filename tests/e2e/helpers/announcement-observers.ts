import { expect, type Locator, type Page } from '@playwright/test';

export const liveRegion = '[aria-live="polite"], [aria-live="assertive"], :is([role="status"], [role="alert"], [role="log"], output):not([aria-live="off"])';

// Mutation records retain node references, not snapshots. Walk each batch backwards,
// undoing later changes in local maps so even overwritten or detached text is visible.
export async function observeAnnouncements(root: Locator, selector = liveRegion) {
  return root.evaluateHandle((surface, { selector, single }) => {
    const revisions: { text: string; at: number; delay: number }[] = [];
    const owners = () => [...(surface.matches(selector) ? [surface] : []), ...surface.querySelectorAll(selector)];
    const initial = single ? owners() : [];
    let owner = initial[0];
    let churn = initial.length > 1 || !!owner && owner.getAttribute('aria-live') !== 'polite';
    let changed: number | undefined;
    const input = () => { changed = performance.now(); };
    surface.addEventListener('input', input, true);

    const collect = (records: MutationRecord[]) => {
      const at = performance.now();
      const values = new Map<Node, string>();
      const children = new Map<Node, Node[]>();
      const parents = new Map<Node, Node | null>();
      const attributes = new Map<Element, Map<string, string | null>>();
      const batch: string[] = [];
      const contents = (node: Node): Node[] => children.get(node) ?? [...node.childNodes];
      const parent = (node: Node) => parents.has(node) ? parents.get(node)! : node.parentNode;
      const attr = (node: Element, name: string) => {
        const saved = attributes.get(node);
        return saved?.has(name) ? saved.get(name) : node.getAttribute(name);
      };
      const muted = (node: Node) => node instanceof Element && attr(node, 'aria-live') === 'off';
      const matches = (node: Node): node is Element => {
        if (!(node instanceof Element)) return false;
        if (single) return node.matches(selector);
        const live = attr(node, 'aria-live');
        return live !== 'off' && (live === 'polite' || live === 'assertive' || node.localName === 'output'
          || ['status', 'alert', 'log'].includes(attr(node, 'role') ?? ''));
      };
      const text = (node: Node): string => node instanceof Text
        ? values.get(node) ?? node.data : muted(node) ? '' : contents(node).map(text).join('');
      // An observed removal can still deliver records from its detached subtree.
      // Resolve the entire historical path before accepting even a matching owner.
      const ancestry = (node: Node) => {
        const path: Node[] = [];
        for (let current: Node | null = node; current; current = parent(current)) path.push(current);
        return path;
      };
      const location = (node: Node) => {
        const path = ancestry(node);
        if (!path.includes(document)) return null;
        let inside: boolean | undefined;
        for (const current of path) {
          if (inside === undefined) {
            if (muted(current)) inside = false;
            else if (matches(current)) inside = true;
          }
          if (current === surface) return { inside };
        }
        return null;
      };
      const visit = (node: Node, added: boolean, covered: boolean) => {
        const live = matches(node);
        if (live && single) {
          if (!added || owner || attr(node, 'aria-live') !== 'polite') churn = true;
          if (added) owner = node;
        }
        // text() omits muted branches. An explicit owner inside such a branch
        // starts its own announcement, even when inserted under an existing owner.
        const inherited = !muted(node) && (covered || live);
        contents(node).slice().reverse().forEach(child => visit(child, added, inherited));
        if (added && live && !covered) batch.push(text(node));
      };

      for (const record of records.reverse()) {
        const { target, oldValue } = record;
        const path = location(target);
        if (record.type === 'attributes' && target instanceof Element) {
          const name = record.attributeName!;
          if (path && single && matches(target) && name === 'aria-live'
            && (oldValue !== 'polite' || attr(target, name) !== 'polite')) churn = true;
          if (!attributes.has(target)) attributes.set(target, new Map());
          attributes.get(target)!.set(name, oldValue);
        } else if (record.type === 'characterData') {
          if (target instanceof Text && path?.inside) batch.push(text(target));
          values.set(target, oldValue ?? '');
        } else {
          const added: Node[] = [...record.addedNodes];
          if (path) {
            added.slice().reverse().forEach(node => visit(node, true, !!path.inside));
            if (path.inside) batch.push(added.map(text).join(''));
            if (single) record.removedNodes.forEach(node => visit(node, false, true));
          }
          // Reattaching the surface or an ancestor inserts its current live text once.
          if (!path && added.length) {
            const ancestors = ancestry(surface);
            if (ancestors.includes(document) && added.some(node => ancestors.includes(node))) {
              churn = true;
              visit(surface, true, false);
            }
          }
          const prior = contents(target).filter(node => !added.includes(node));
          const index = record.nextSibling ? prior.indexOf(record.nextSibling) : prior.length;
          prior.splice(index, 0, ...record.removedNodes);
          children.set(target, prior);
          for (const node of added) parents.set(node, null);
          for (const node of record.removedNodes) parents.set(node, target);
        }
      }
      for (const value of batch.reverse()) {
        if (value.trim()) revisions.push({ text: value.trim(), at, delay: changed === undefined ? -1 : at - changed });
      }
    };
    const observer = new MutationObserver(collect);
    // The surface's own observer cannot see a parent removing it.
    observer.observe(document, { childList: true, subtree: true });
    observer.observe(surface, {
      childList: true, subtree: true, characterDataOldValue: true,
      attributeFilter: ['aria-live', 'role'], attributeOldValue: true,
    });
    return {
      revisions,
      stable: () => !churn && !!owner && owner.isConnected && owners().length === 1 && owner === owners()[0]
        && owner.getAttribute('aria-live') === 'polite',
      stop: () => {
        surface.removeEventListener('input', input, true);
        collect(observer.takeRecords());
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
        (node.getAttribute(attribute) ?? '').split(/\s+/u)
          .map(id => document.getElementById(id)?.textContent?.trim()).filter(Boolean).join(' ');
      summaries.push({
        title: reference('aria-labelledby'),
        description: reference('aria-describedby'),
        errors: Array.from(node.querySelectorAll('li'), item => item.textContent!.trim()),
        live: !!node.closest(selector) || !!node.querySelector(selector),
      });
    }, true);
    return summaries;
  }, liveRegion);
  return () => events.jsonValue();
}

// Log every composed stop, including transient returns before a route heading settles.
export async function observeShellFocus(page: Page) {
  const events = await page.evaluateHandle(() => {
    const history: string[] = [];
    document.addEventListener('focusin', event => {
      const path = event.composedPath().filter((node): node is HTMLElement => node instanceof HTMLElement);
      const target = path[0];
      const id = path.find(node => node.dataset.testid)?.dataset.testid;
      if (target.matches('h1, .fc-skip-link')) history.push(target.textContent!.trim());
      else if (target.matches('fluent-tab, #fc-settings-heading')) history.push(target.id);
      else if (target.matches('.fluent-layout')) history.push('layout');
      else if (target.matches('fluent-menu-button') && !id) history.push(target.textContent!.trim().split(':')[0]);
      else if (path.some(node => node.matches('fluent-accordion-item'))) history.push('accordion');
      else if (!id && path.some(node => node.matches('dialog'))) history.push('dialog');
      else history.push(id ?? target.tagName);
    }, true);
    return history;
  });
  // Reuse one listener across repeated openings in the same document.
  const read = () => events.jsonValue();
  read.reset = () => events.evaluate(history => { history.length = 0; });
  return read;
}
