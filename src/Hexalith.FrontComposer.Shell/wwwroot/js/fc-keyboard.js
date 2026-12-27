import { containDialogFocus, suppressNavigationMenuReturn, watchRecoveryFocus } from './fc-focus.js';

// Same modal containers as fc-focus.js captureOverlayOrigin. A non-modal popover that merely
// carries role="dialog" does not hold the single modal slot.
const modalContainerSelector = 'fluent-dialog, dialog, [aria-modal="true"]';

// Capture each open before an asynchronous Blazor callback. Only a real focus move
// following later user input suppresses entry focus; typing alone does not.
if (!window.__fcFocusIntentTrackerInstalled) {
    window.__fcFocusIntentTrackerInstalled = true;
    const record = (event) => {
        const intent = window.__fcOverlayOpenIntent;
        if (intent) intent.watchFocus = true;
        const reservation = window.__fcModalReservation;
        if (reservation) reservation.watchFocus = true;
        const trigger = (typeof event.composedPath === 'function' ? event.composedPath() : [event.target])
            .filter((node) => node instanceof Element)
            .map((node) => node.closest('[data-testid="fc-settings-button"], [data-testid="fc-palette-trigger"]'))
            .find((node) => node instanceof HTMLElement);
        const opensTrigger = event.type === 'pointerdown' || event.key === 'Enter' || event.key === ' ';
        if (opensTrigger && trigger instanceof HTMLElement
            && !document.activeElement?.closest(modalContainerSelector)
            && !window.__fcModalReservation) {
            window.__fcOverlayOrigin = trigger;
            window.__fcOverlayOpenIntent = { origin: trigger, moved: false, watchFocus: false };
        }
    };
    document.addEventListener('pointerdown', record, true);
    document.addEventListener('keydown', record, true);
    document.addEventListener('focusin', (event) => {
        // Entry focus consumes its short-lived intent. The modal session must keep tracking
        // operator moves until delayed disposal releases the reservation.
        const reservation = window.__fcModalReservation;
        if (reservation?.watchFocus && event.target !== reservation.origin
            && !event.target?.closest?.(modalContainerSelector)) reservation.moved = true;
        const intent = window.__fcOverlayOpenIntent;
        if (intent?.watchFocus && event.target !== intent.origin
            && !event.target?.closest?.(modalContainerSelector)
            && !event.target?.matches?.('[data-testid="fc-palette-search"], #fc-settings-heading')) {
            intent.moved = true;
        }
    }, true);
}

// Story 13.6 D3/O4 — a shell overlay carries one dialog name. The palette content and the
// navigation hamburger declare it with data-fc-dialog-label. Fluent's dialog and drawer forward
// their host aria-label to the native dialog, so naming the host as soon as either side is
// inserted names the dialog before Fluent opens it.
const dialogLabelSelector = '[data-fc-dialog-label]';
const dialogHostSelector = 'fluent-dialog, fluent-drawer';

function applyDialogLabel(source) {
    const label = source?.getAttribute?.('data-fc-dialog-label');
    if (!label) return;
    // The palette content sits inside its dialog. FluentLayoutHamburger renders its drawer outside
    // its own wrapper, with the id "{hamburger id}-drawer"; the browser regression pins that link.
    const drawer = source.id ? document.getElementById(`${source.id}-drawer`) : null;
    for (const host of [source.closest('fluent-dialog'), ...source.querySelectorAll(dialogHostSelector), drawer?.matches('fluent-drawer') ? drawer : null]) {
        if (!(host instanceof HTMLElement)) continue;
        if (host.getAttribute('aria-label') !== label) host.setAttribute('aria-label', label);
        // A host that was bound before the label arrived keeps its stale template value in
        // engines with native ARIA reflection; align the open shadow dialog with the host.
        const native = host.shadowRoot?.querySelector('dialog');
        if (native && native.getAttribute('aria-label') !== label) native.setAttribute('aria-label', label);
    }
}

function applyDialogLabels() {
    for (const source of document.querySelectorAll(dialogLabelSelector)) applyDialogLabel(source);
}

if (!window.__fcDialogLabelObserverInstalled) {
    window.__fcDialogLabelObserverInstalled = true;
    document.addEventListener('beforetoggle', preparePaletteEntry, true);
    const relevant = `${dialogLabelSelector}, ${dialogHostSelector}`;
    new MutationObserver((records) => {
        const inserted = records.some((record) => Array.from(record.addedNodes).some((node) =>
            node instanceof Element && (node.matches(relevant) || node.querySelector(relevant))));
        if (inserted) applyDialogLabels();
    }).observe(document.documentElement, { childList: true, subtree: true });
    applyDialogLabels();
}

// Fluent emits beforetoggle immediately before showModal(), then focuses the
// autofocus host. Native dialog focus can stop on the frame first, and Blazor's
// interop registration can arrive after both moves. Prepare the real combobox
// now and defer only this dialog's initial focus until the opening call returns.
function preparePaletteEntry(event) {
    const host = event.target;
    if (event.defaultPrevented || (event.detail?.newState ?? event.newState) !== 'open'
        || !host.matches?.('fluent-dialog')) return;
    const palette = host.querySelector('[data-testid="fc-palette-root"]');
    const dialog = host.shadowRoot?.querySelector('dialog');
    if (!palette || !dialog || dialog.open || dialog.inert) return;

    registerPaletteKeyFilter(palette);
    containDialogFocus(palette);
    const state = palette.__fcPaletteAccessibility;
    if (state) {
        state.entered = false;
        state.awaitingEditor = false;
        state.intent = window.__fcOverlayOpenIntent;
        state.reservation = window.__fcModalReservation;
    }
    dialog.inert = true;
    queueMicrotask(() => {
        dialog.inert = false;
        if (!event.defaultPrevented && dialog.open) enterPalette(palette, state, dialog);
    });
}

// Fluent and Blazor can arrive in either order. The first successful entry owns
// focus. Neither a later registration nor a replacement input may undo a Tab.
function enterPalette(palette, state, dialog, syncedInput) {
    if (!state || state.disposed || (state.entered && !state.awaitingEditor) || !palette.isConnected || dialog.inert) return;
    const input = syncedInput ?? state.sync();
    const moved = Boolean(state.intent?.moved || state.reservation?.moved);
    if (!state.awaitingEditor && palette.contains(document.activeElement)) {
        state.entered = true;
        if (state.intent && state.intent === window.__fcOverlayOpenIntent) window.__fcOverlayOpenIntent = null;
        return;
    }
    if (!moved && !input) {
        // <fluent-text-input> has not upgraded its shadow <input> yet. Hold focus on the
        // palette root inside the modal and transfer to the editor once it mounts.
        state.awaitingEditor = true;
        if (!palette.contains(document.activeElement)) {
            palette.tabIndex = -1;
            palette.focus({ preventScroll: true });
        }
        return;
    }
    state.awaitingEditor = false;
    state.entered = true;
    if (state.intent && state.intent === window.__fcOverlayOpenIntent) window.__fcOverlayOpenIntent = null;
    // A result can scroll away as selection changes. When the prior target
    // becomes inert, keep focus on the stable key handler instead of a row.
    if (!moved && input && !input.disabled && (!palette.contains(document.activeElement) || document.activeElement === palette)) {
        input.focus({ preventScroll: true });
    }
    if (!palette.contains(document.activeElement)) {
        palette.tabIndex = -1;
        palette.focus({ preventScroll: true });
    }
}

function isEditableElement(element) {
    if (!element || !(element instanceof HTMLElement)) {
        return false;
    }

    if (element.tagName === "INPUT" || element.tagName === "TEXTAREA") {
        return true;
    }

    if (element.isContentEditable) {
        return true;
    }

    return (
        element.closest(
            '[contenteditable="true"], [contenteditable=""], [role="textbox"]',
        ) !== null
    );
}

// P17 (Pass-6): walk event.composedPath() to detect editable elements inside shadow DOM.
// Shadow DOM retargets event.target to the shadow host, so a third-party web-component editor
// wrapping its <input> in a shadow root would bypass plain isEditableElement(event.target).
// Used by registerShellKeyFilter for the bare-letter chord-prefix guard.
//
// P10 (Pass-1 review): three robustness improvements over P17:
//   (a) Synthetic events with `composedPath() === []` (e.g., manually constructed `KeyboardEvent`s
//       that omit `bubbles: true`) used to short-circuit to `false`; now they fall through to the
//       `event.target` fallback so test harnesses and synthetic-event consumers behave correctly.
//   (b) Closed shadow roots (`attachShadow({ mode: "closed" })`) clip `composedPath()` at the
//       shadow host. The walker fails open by returning `false`, but `event.target` for a shadow-
//       DOM event is the host itself; checking `event.target` (and `closest()` on it) catches the
//       common case where the host is the editable element or has an editable ancestor.
//   (c) Each `composedPath()` node is also probed for `host`/shadow-root subtrees that the walker
//       would otherwise skip — best-effort detection where the browser exposes it.
function isEditableInComposedPath(event) {
    // (a) + (b): always check the immediate target as a baseline so the closed-shadow / synthetic-
    // event paths cannot silently bypass the editable guard.
    if (isEditableElement(event.target)) {
        return true;
    }

    if (typeof event.composedPath !== "function") {
        return false;
    }

    const path = event.composedPath();
    for (const node of path) {
        if (node instanceof HTMLElement && isEditableElement(node)) {
            return true;
        }

        // (c) best-effort probe of any open shadow root the walker exposed via `node.shadowRoot`.
        if (node && node.shadowRoot && node.shadowRoot.activeElement
            && isEditableElement(node.shadowRoot.activeElement)) {
            return true;
        }
    }

    return false;
}

function registerFilter(element, marker, predicate) {
    if (!element || element[marker]) {
        return;
    }

    const handler = (event) => {
        if (predicate(event)) {
            event.preventDefault();
        }
    };

    element.addEventListener("keydown", handler);
    element[marker] = handler;
}

export function focusElement(element) {
    // Mounted skip targets are ready immediately. A delayed retry could steal a
    // later focus move after navigation or resize; only overlay editors need it.
    if (element?.id === 'fc-main-content' || element?.id === 'fc-nav') {
        if (element.isConnected && typeof element.focus === 'function') element.focus();
        return;
    }
    const isPaletteEntry = element?.getAttribute?.('data-testid') === 'fc-palette-search';
    const palette = isPaletteEntry ? element.closest('[data-testid="fc-palette-root"]') : null;
    const modalHost = palette?.closest('fluent-dialog');
    if (modalHost) {
        if (!palette.isConnected) return;
        registerPaletteAccessibility(palette);
        const state = palette.__fcPaletteAccessibility;
        if (!state || state.disposed) return;
        const dialog = modalHost.shadowRoot?.querySelector('dialog');
        if (dialog?.open) {
            enterPalette(palette, state, dialog);
        } else if (!state.toggleFallback) {
            const onToggle = (event) => {
                if ((event.detail?.newState ?? event.newState) !== 'open') return;
                modalHost.removeEventListener('toggle', onToggle);
                if (state.toggleFallback?.handler === onToggle) state.toggleFallback = null;
                if (state.disposed || !palette.isConnected) return;
                const liveDialog = modalHost.shadowRoot?.querySelector('dialog');
                if (liveDialog?.open) enterPalette(palette, state, liveDialog);
            };
            state.toggleFallback = { host: modalHost, handler: onToggle };
            modalHost.addEventListener('toggle', onToggle);
        }
        return;
    }
    const intent = isPaletteEntry ? window.__fcOverlayOpenIntent : null;
    if (isPaletteEntry) window.__fcOverlayOpenIntent = null;
    if (intent?.moved) return;
    const guard = new AbortController();
    let inputOrigin = null;
    let moved = false;
    const recordInput = () => { inputOrigin = document.activeElement; };
    document.addEventListener('keydown', recordInput, { capture: true, signal: guard.signal });
    document.addEventListener('pointerdown', recordInput, { capture: true, signal: guard.signal });
    document.addEventListener('focusin', () => {
        if (inputOrigin && document.activeElement !== inputOrigin) moved = true;
    }, { capture: true, signal: guard.signal });
    const focus = () => {
        if (element?.isConnected && typeof element.focus === "function") element.focus();
    };
    const enter = () => {
        if (!moved) focus();
        setTimeout(() => {
            guard.abort();
            if (!moved) focus();
        }, 150);
    };
    enter();
}

export function focusVisibleElementById(id) {
    if (!id) {
        return false;
    }

    const escaper =
        typeof CSS !== "undefined" && typeof CSS.escape === "function"
            ? CSS.escape
            : (value) => value.replace(/\\/g, "\\\\").replace(/"/g, '\\"');
    const candidates = Array.from(document.querySelectorAll(`#${escaper(id)}`));
    const visible = candidates.filter((element) => {
        if (!(element instanceof HTMLElement) || element.hidden) {
            return false;
        }

        const style = getComputedStyle(element);
        return style.display !== "none"
            && style.visibility !== "hidden"
            && element.getClientRects().length > 0;
    });
    const target = visible.at(-1);
    if (!target || typeof target.focus !== "function") {
        return false;
    }

    target.focus();
    return true;
}

export function isEditableElementActive() {
    return isEditableElement(document.activeElement);
}

export function registerShellKeyFilter(element) {
    if (!element || typeof element.addEventListener !== "function") {
        return;
    }

    // DW-995: an abrupt circuit reconnect can re-register on the same shell root
    // without DisposeAsync / unregisterShellKeyFilter running first. Tear down the
    // prior listeners, observers, pending frame, and closure state before attaching
    // fresh ones so no stale state or duplicate listeners/observers remain.
    if (element.__fcShellKeyFilter) {
        unregisterShellKeyFilter(element);
    }

    // Keep the route heading's announcement, but restore forward access to bypass links
    // on the next Tab. This also supports adopters using Blazor's FocusOnNavigate.
    const isRouteHeading = (target) => target instanceof HTMLElement
        && target.matches('h1[tabindex]')
        && target.closest('#fc-main-content')?.closest('.fc-shell-root') === element
        && !target.closest(modalContainerSelector)
        && !isEditableElement(target);
    let announcedHeading = isRouteHeading(document.activeElement) ? document.activeElement : null;
    let pointerHeading = null;
    let pointerHeadingLocation = null;
    let headingLocation = window.location.href;
    let tabFocusPending = false;
    let pendingInitialFocus = null;
    const recordPointer = (event) => {
        cancelAnimationFrame(element.__fcShellFocusFrame);
        pendingInitialFocus = null;
        stopFocusResizeWatch();
        announcedHeading = null;
        tabFocusPending = false;
        if (event.target instanceof Element && !event.target.closest(modalContainerSelector)) {
            pointerHeading = event.target.closest('h1');
            pointerHeadingLocation = window.location.href;
            headingLocation = window.location.href;
        }
    };
    element.addEventListener('pointerdown', recordPointer, true);
    element.__fcShellSkipPointer = recordPointer;
    element.addEventListener('change', suppressNavigationMenuReturn, true);

    // Native Tab scrolling in WebKit can align the control border with an inner
    // scrollport and clip its outer focus ring. Run after that native scroll so
    // the authored scroll-margin/scroll-padding can protect the complete target.
    // Keep this within the mounted shell and never move focus or follow a stale target.
    // A connection notice can move an already focused action past the footer.
    // Reuse the pre-reflow visibility check without changing route-heading Tab behavior.
    const connectionHostForAction = target => {
        if (!(target instanceof HTMLElement) || !target.matches('button, fluent-button')
            || target.closest(modalContainerSelector)) return null;
        const main = target.closest('#fc-main-content');
        return main?.closest('.fc-shell-root') === element
            ? main.querySelector(':scope > [data-fc-connectivity-binding]') : null;
    };
    let resizeTarget = null;
    let watchedTarget = null;
    let focusIntersecting = true;
    let focusLayout = null;
    let focusObserved = false;
    const rememberFocusLayout = (requireFullyVisible = false) => {
        if (!watchedTarget) { focusLayout = null; return; }
        const owners = [];
        for (let owner = watchedTarget.parentElement; owner; owner = owner.parentElement) {
            const box = owner.getBoundingClientRect();
            const style = getComputedStyle(owner);
            owners.push({
                owner, left: box.left + owner.clientLeft, top: box.top + owner.clientTop,
                right: box.left + owner.clientLeft + owner.clientWidth,
                bottom: box.top + owner.clientTop + owner.clientHeight,
                clipX: style.overflowX !== 'visible', clipY: style.overflowY !== 'visible',
                scrollLeft: owner.scrollLeft, scrollTop: owner.scrollTop,
            });
        }
        const box = watchedTarget.getBoundingClientRect();
        if (requireFullyVisible && (box.left < 0 || box.right > window.innerWidth || box.top < 0 || box.bottom > window.innerHeight
            || owners.some(previous => previous.clipX && (box.left < previous.left || box.right > previous.right)
                || previous.clipY && (box.top < previous.top || box.bottom > previous.bottom)))) return;
        focusLayout = { box, owners, width: window.innerWidth, height: window.innerHeight };
    };
    const focusVisibleBeforeResize = () => {
        if (!focusObserved || !focusLayout) return focusIntersecting;
        let { left, right, top, bottom } = focusLayout.box;
        let scrolled = false;
        // Apply current scroll offsets to the preceding layout, from inner owners out.
        // This sees same-task application scrolling before IO delivery, without using
        // post-reflow target geometry to reject the layout-only reveal it needs.
        for (const previous of focusLayout.owners) {
            const dx = previous.owner.scrollLeft - previous.scrollLeft;
            const dy = previous.owner.scrollTop - previous.scrollTop;
            scrolled ||= dx !== 0 || dy !== 0;
            left -= dx; right -= dx; top -= dy; bottom -= dy;
            if (previous.clipX) { left = Math.max(left, previous.left); right = Math.min(right, previous.right); }
            if (previous.clipY) { top = Math.max(top, previous.top); bottom = Math.min(bottom, previous.bottom); }
        }
        // A zero-threshold IO may not notify when an edge-adjacent target returns.
        // Scroll-derived positive area therefore also re-arms that recovery path.
        return scrolled ? Math.min(right, focusLayout.width) > Math.max(left, 0)
            && Math.min(bottom, focusLayout.height) > Math.max(top, 0) : focusIntersecting;
    };
    // Retain preceding visibility across resize-watch releases, until focus exits.
    const intersectionObserver = new IntersectionObserver((entries) => {
        for (const entry of entries) {
            if (entry.target === watchedTarget) {
                const visibleArea = entry.isIntersecting && entry.intersectionRect.width > 0 && entry.intersectionRect.height > 0;
                const reflow = focusObserved && focusLayout && (window.innerWidth !== focusLayout.width || window.innerHeight !== focusLayout.height
                    || focusLayout.owners.some(previous => previous.owner.clientWidth !== previous.right - previous.left
                        || previous.owner.clientHeight !== previous.bottom - previous.top));
                // IO can run between viewport resizing and the later Fluent layout.
                // Its temporary offscreen result must retain preceding visibility for
                // layout-only recovery, while scroll deltas still veto a scrolled-away target.
                focusIntersecting = visibleArea || !!reflow && focusVisibleBeforeResize();
                focusObserved = true;
                if (!reflow) rememberFocusLayout();
                else if (visibleArea) rememberFocusLayout(true);
            }
        }
    });
    const watchFocusVisibility = (target) => {
        if (target === watchedTarget) return;
        intersectionObserver.disconnect();
        watchedTarget = isRouteHeading(target) || connectionHostForAction(target) ? target : null;
        // Focus can predate filter registration; allow the first resize until observed.
        focusIntersecting = true;
        focusObserved = false;
        focusLayout = null;
        if (watchedTarget) intersectionObserver.observe(watchedTarget);
    };
    const hideFocusedTarget = (event) => {
        if (event.target === watchedTarget) {
            stopFocusResizeWatch();
            watchFocusVisibility(null);
        }
    };
    element.addEventListener('focusout', hideFocusedTarget);
    element.__fcShellFocusVisibilityExit = hideFocusedTarget;
    element.__fcShellStopHeadingVisibilityWatch = () => {
        pendingInitialFocus = null;
        watchFocusVisibility(null);
        intersectionObserver.disconnect();
    };
    const resizeSizes = new Map();
    // Initial focus must reveal even an offscreen target; only queued resize recovery
    // rechecks visibility to yield to a later application or operator scroll.
    const scheduleFocusVisibility = (target, resizeRecovery = false) => {
        // Reflow in the focus frame must not replace its pending initial reveal.
        if (resizeRecovery && pendingInitialFocus === target) return;
        cancelAnimationFrame(element.__fcShellFocusFrame);
        pendingInitialFocus = resizeRecovery ? null : target;
        element.__fcShellFocusFrame = requestAnimationFrame(() => {
            pendingInitialFocus = null;
            if (element.isConnected && target instanceof HTMLElement && target.isConnected
                && (document.activeElement === target || target.matches(':focus-within'))
                && (!resizeRecovery || target !== watchedTarget || focusVisibleBeforeResize())) {
                target.scrollIntoView({ block: 'nearest', inline: 'nearest', behavior: 'instant' });
                // Keep the pre-reflow geometry through transient short scrollports.
                // Refresh once the reveal can expose the whole target again.
                if (target === watchedTarget) rememberFocusLayout(true);
            }
        });
    };
    const resizeObserver = new ResizeObserver((entries) => {
        let changed = false;
        for (const entry of entries) {
            const previous = resizeSizes.get(entry.target);
            const box = entry.target.getBoundingClientRect();
            if (previous && (previous.width !== box.width || previous.height !== box.height)) changed = true;
            resizeSizes.set(entry.target, { width: box.width, height: box.height });
        }
        if (changed && resizeTarget && resizeTarget === watchedTarget) {
            focusIntersecting = focusVisibleBeforeResize();
            if (focusIntersecting) scheduleFocusVisibility(resizeTarget, true);
        }
    });
    const stopFocusResizeWatch = () => {
        resizeTarget = null;
        resizeObserver.disconnect();
        resizeSizes.clear();
    };
    const observeFocusOwner = (owner) => {
        const box = owner.getBoundingClientRect();
        resizeSizes.set(owner, { width: box.width, height: box.height });
        resizeObserver.observe(owner);
    };
    const watchFocusResize = (target) => {
        stopFocusResizeWatch();
        if (!target || target !== watchedTarget) return;
        resizeTarget = target;
        const connectionHost = connectionHostForAction(target);
        if (connectionHost) {
            observeFocusOwner(connectionHost);
            // The delay warning can wrap above Start over without resizing the connection notice.
            if (target.matches('[data-testid="fc-refresh-action"]')) {
                const prompt = target.closest('[data-testid="fc-action-prompt"]');
                if (prompt) observeFocusOwner(prompt);
            }
            return;
        }
        // Zoom can preserve focus while both the viewport and the later Fluent tier
        // layout change. Watch that focused target's owning boxes, without refocusing it.
        for (let owner = target; owner && element.contains(owner); owner = owner.parentElement) {
            observeFocusOwner(owner);
        }
    };
    const showFocusedTarget = (event) => {
        const target = event.target;
        element.__fcStopRecoveryFocus?.();
        element.__fcStopRecoveryFocus = watchRecoveryFocus(target, element);
        const wasPointerHeading = target === pointerHeading && window.location.href === pointerHeadingLocation;
        announcedHeading = !tabFocusPending && !wasPointerHeading && isRouteHeading(target) ? target : null;
        tabFocusPending = false;
        if (isRouteHeading(target)) headingLocation = window.location.href;
        watchFocusVisibility(target);
        watchFocusResize(target);
        scheduleFocusVisibility(target);
    };
    element.addEventListener('focusin', showFocusedTarget);
    element.__fcShellFocusVisibility = showFocusedTarget;
    if (element.contains(document.activeElement)) {
        element.__fcStopRecoveryFocus = watchRecoveryFocus(document.activeElement, element);
    }
    const showResizedFocus = () => {
        const target = document.activeElement;
        watchFocusVisibility(target);
        focusIntersecting = focusVisibleBeforeResize();
        watchFocusResize(target);
        if (resizeTarget && focusIntersecting) scheduleFocusVisibility(target, true);
    };
    window.addEventListener('resize', showResizedFocus);
    watchFocusVisibility(document.activeElement);
    // A reconnected circuit can retain the action without another focusin.
    if (watchedTarget && !isRouteHeading(watchedTarget)) watchFocusResize(watchedTarget);
    const cancelResizedFocus = (event) => {
        if (event.ctrlKey) return;
        cancelAnimationFrame(element.__fcShellFocusFrame);
        pendingInitialFocus = null;
        stopFocusResizeWatch();
    };
    element.addEventListener('wheel', cancelResizedFocus, { passive: true, capture: true });
    element.__fcShellCancelResizedFocus = cancelResizedFocus;
    element.__fcShellFocusResize = showResizedFocus;
    element.__fcShellStopFocusResizeWatch = stopFocusResizeWatch;

    const handler = (event) => {
        const key = (event.key ?? "").toLowerCase();
        const active = document.activeElement;
        const headingBoundaryScroll = event.ctrlKey && !event.metaKey
            && ['home', 'end'].includes(key) && isRouteHeading(active);
        // Only superseding native navigation/scrolling invalidates focus visibility.
        // Neutral, consumed and IME input must retain the pending ring protection.
        if (!event.defaultPrevented && !event.isComposing && event.keyCode !== 229
            && (!event.ctrlKey || headingBoundaryScroll) && !event.metaKey && !event.altKey
            && (['tab', 'pagedown', 'pageup', 'home', 'end', 'arrowup', 'arrowdown', 'arrowleft', 'arrowright'].includes(key)
                || key === ' ' && isRouteHeading(document.activeElement))
            && (key === 'tab' || !isEditableInComposedPath(event))) {
            cancelAnimationFrame(element.__fcShellFocusFrame);
            pendingInitialFocus = null;
            stopFocusResizeWatch();
        }
        const hasModifier =
            event.ctrlKey || event.metaKey || (event.shiftKey && (key.length !== 1 || /\p{L}/u.test(key))) || event.altKey;

        tabFocusPending = key === 'tab';
        // A routed component may reuse its focused heading, so no new focusin fires.
        const heading = announcedHeading
            ?? (window.location.href !== headingLocation && isRouteHeading(active) ? active : null);
        if (key === 'tab' && !hasModifier && !event.defaultPrevented && !event.isComposing
            && active === heading && isRouteHeading(active) && !window.__fcModalReservation) {
            const skip = element.querySelector(':scope > a.fc-skip-link[href]');
            if (skip instanceof HTMLElement && skip.tabIndex >= 0 && !skip.closest('[inert]')) {
                skip.focus();
                if (document.activeElement === skip) {
                    event.preventDefault();
                    return;
                }
            }
        }

        if (key === "/" && (event.isComposing || event.keyCode === 229 || (!hasModifier && isEditableInComposedPath(event)))) {
            event.stopPropagation();
            return;
        }

        // Modifier-bearing framework shortcuts: prevent browser default AND let Blazor route them.
        // Accept Ctrl+K/, on Windows+Linux AND Cmd+K/, on macOS — `meta+k` is registered as a
        // distinct shortcut server-side so Mac Safari/Chrome users aren't sent to the address bar.
        const isPrimaryMod =
            (event.ctrlKey && !event.metaKey) ||
            (event.metaKey && !event.ctrlKey);
        if (
            isPrimaryMod &&
            !event.shiftKey &&
            !event.altKey &&
            (key === "k" || key === ",")
        ) {
            const active = document.activeElement;
            if (!active?.closest(modalContainerSelector) && !window.__fcModalReservation) {
                window.__fcOverlayOrigin = active instanceof HTMLElement && active.isConnected && !active.disabled ? active : null;
                window.__fcOverlayOpenIntent = { origin: active, moved: false, watchFocus: false };
            }
            event.preventDefault();
            return;
        }

        // P25 — Ctrl+Shift+D collides with browser bookmark defaults (Chrome/Edge "Bookmark all
        // tabs", Firefox "Bookmarks sidebar"). Prevent the browser default so the dev-mode overlay
        // toggle reaches the Blazor handler. Mac Cmd+Shift+D maps the same way.
        if (
            isPrimaryMod &&
            event.shiftKey &&
            !event.altKey &&
            key === "d"
        ) {
            event.preventDefault();
            return;
        }

        // Bare-letter keys targeting an editable element must NEVER reach the Blazor global
        // router — stopPropagation avoids the circuit round-trip previously paid by
        // IsEditableElementActiveAsync (DN3). P17 (Pass-6): walk composedPath() so shadow-DOM
        // hosts (third-party web-component editors) don't escape the guard.
        if (
            !hasModifier &&
            key.length === 1 &&
            isEditableInComposedPath(event)
        ) {
            event.stopPropagation();
        }
    };

    element.addEventListener("keydown", handler);
    element.__fcShellKeyFilter = handler;
}

export function registerPaletteKeyFilter(element) {
    if (!element?.isConnected) {
        return;
    }

    registerFilter(element, "__fcPaletteKeyFilter", (event) => {
        const key = event.key ?? "";
        if (key === "Enter" || key === "Escape") {
            return true;
        }

        return (key === "ArrowDown" || key === "ArrowUp")
            && !event.shiftKey && !event.ctrlKey && !event.altKey && !event.metaKey
            && element.querySelector('[data-testid="fc-palette-search"]')
                ?.getAttribute("data-fc-palette-expanded") === "true";
    });
    registerPaletteAccessibility(element);
}

// Scroll only the result pane. scrollIntoView would also move the dialog and its focused search field.
function revealPaletteOption(results, active) {
    if (!active || !results || !results.clientHeight || !results.offsetHeight) return;
    // Fluent scales the dialog during opening. DOMRects include that transform,
    // whereas clientHeight and scrollTop are unscaled layout pixels.
    const pane = results.getBoundingClientRect();
    const scale = pane.height / results.offsetHeight;
    if (!Number.isFinite(scale) || scale <= 0) return;
    const row = active.getBoundingClientRect();
    const style = getComputedStyle(active);
    const hasOutline = style.outlineStyle !== 'none';
    const outlineWidth = hasOutline ? parseFloat(style.outlineWidth) : 0;
    const outlineOffset = hasOutline ? parseFloat(style.outlineOffset) : 0;
    const outset = Math.max(0, (Number.isFinite(outlineWidth) ? outlineWidth : 0)
        + (Number.isFinite(outlineOffset) ? outlineOffset : 0));
    const top = (row.top - pane.top) / scale - results.clientTop - outset;
    const bottom = (row.bottom - pane.top) / scale - results.clientTop + outset;
    if (!Number.isFinite(top) || !Number.isFinite(bottom)) return;
    // Leave room for fractional layout and device-pixel scroll rounding.
    const margin = Math.min(1, Math.max(0, (results.clientHeight - (bottom - top)) / 2));
    if (top < margin) {
        results.scrollTop += Math.floor(top - margin);
    } else if (bottom > results.clientHeight - margin) {
        // When an option plus its outline is taller than the pane, keep its top visible
        // instead of scrolling the top out of view and oscillating on the next observation.
        const maxDown = Math.floor(top - margin);
        if (maxDown > 0) {
            results.scrollTop += Math.min(Math.ceil(bottom - (results.clientHeight - margin)), maxDown);
        }
    }
}

function registerPaletteAccessibility(element) {
    if (!(element instanceof HTMLElement) || !element.isConnected || element.__fcPaletteAccessibility) return;
    const state = {
        disposed: false, frame: 0, shadowRoot: null, awaitingEditor: false, toggleFallback: null,
        intent: window.__fcOverlayOpenIntent, reservation: window.__fcModalReservation,
    };
    state.trackFocus = event => {
        if (!element.isConnected) {
            unregisterPaletteKeyFilter(element);
            return;
        }
        const node = event.composedPath()[0];
        if (state.awaitingEditor && event.target !== element && node !== element) {
            state.awaitingEditor = false;
            state.entered = true;
            if (state.intent && state.intent === window.__fcOverlayOpenIntent) window.__fcOverlayOpenIntent = null;
        }
        state.focusedEditor = node instanceof HTMLInputElement && node.getRootNode() === state.shadowRoot ? node : null;
    };
    state.trackBlur = event => {
        if (!element.isConnected) {
            unregisterPaletteKeyFilter(element);
            return;
        }
        const node = event.composedPath()[0];
        if (node !== state.focusedEditor) return;
        if (event.relatedTarget) {
            state.focusedEditor = null;
        } else {
            const lost = state.focusedEditor;
            queueMicrotask(() => {
                if (!state.disposed && state.focusedEditor === lost && lost.isConnected && state.shadowRoot?.activeElement !== lost) {
                    state.focusedEditor = null;
                }
            });
        }
    };
    document.addEventListener('focusin', state.trackFocus, true);
    document.addEventListener('focusout', state.trackBlur, true);
    const sync = () => {
        if (state.disposed || !element.isConnected) return;
        applyDialogLabel(element);
        const host = element.querySelector('[data-testid="fc-palette-search"]');
        if (!(host instanceof HTMLElement)) return;
        if (host.shadowRoot !== state.shadowRoot) {
            state.shadowObserver?.disconnect();
            state.shadowRoot = host.shadowRoot;
            if (state.shadowRoot) {
                state.shadowObserver = new MutationObserver(sync);
                state.shadowObserver.observe(state.shadowRoot, { childList: true, subtree: true });
            }
        }
        const input = host?.shadowRoot?.querySelector('input');
        if (input instanceof HTMLInputElement && document.activeElement === host && state.shadowRoot?.activeElement === input) {
            state.focusedEditor = input;
        }
        const resultId = host.getAttribute('data-fc-palette-controls');
        const results = resultId ? element.querySelector(`#${CSS.escape(resultId)}`) : null;
        const listbox = results?.querySelector('[role="listbox"]') ?? null;
        const activeId = host.getAttribute('data-fc-palette-active-descendant');
        const active = activeId && listbox ? listbox.querySelector(`#${CSS.escape(activeId)}`) : null;
        // Reobserve replaced nodes, including a new list for the same selected index.
        if (state.results !== results || state.listbox !== listbox || state.active !== active) {
            state.resizeObserver.disconnect();
            state.results = results;
            state.listbox = listbox;
            state.active = active;
            if (active) {
                state.resizeObserver.observe(results);
                state.resizeObserver.observe(listbox);
                state.resizeObserver.observe(active);
            }
        }
        revealPaletteOption(results, active);
        if (!(input instanceof HTMLInputElement)) return;
        const reflected = 'ariaControlsElements' in input && 'ariaActiveDescendantElement' in input;
        const owner = reflected ? input : host;
        const label = host.getAttribute('aria-label') ?? host.getAttribute('placeholder') ?? '';
        for (const [name, value] of [
            ['role', 'combobox'], ['aria-haspopup', 'listbox'], ['aria-autocomplete', 'list'],
            ['aria-expanded', host.getAttribute('data-fc-palette-expanded') ?? 'false'], ['aria-label', label],
        ]) {
            if (owner.getAttribute(name) !== value) owner.setAttribute(name, value);
        }
        if (reflected) {
            // ID strings in the shadow input cannot reference the light-DOM results.
            // Element references preserve those real accessibility relationships.
            const controlled = input.ariaControlsElements ?? [];
            if (controlled.length !== (listbox ? 1 : 0) || (listbox && controlled[0] !== listbox)) {
                input.ariaControlsElements = listbox ? [listbox] : [];
            }
            if (input.ariaActiveDescendantElement !== active) input.ariaActiveDescendantElement = active;
            for (const name of ['role', 'aria-haspopup', 'aria-autocomplete', 'aria-expanded', 'aria-controls', 'aria-activedescendant']) {
                host.removeAttribute(name);
            }
        } else {
            // Retain the existing host semantics on older engines without reflection.
            owner.setAttribute('aria-controls', listbox?.id ?? resultId ?? '');
            if (activeId) owner.setAttribute('aria-activedescendant', activeId);
            else owner.removeAttribute('aria-activedescendant');
        }
        if (state.awaitingEditor) {
            const dialog = element.closest('fluent-dialog')?.shadowRoot?.querySelector('dialog');
            if (dialog?.open && !dialog.inert) {
                enterPalette(element, state, dialog, input);
            }
        }
        // Removing the focused shadow input can leave focus on body without a
        // focusout event. Repair only that loss, after assigning the new ARIA
        // references. An intervening focusin or blur cancels the repair.
        if (state.focusedEditor && !state.focusedEditor.isConnected) {
            state.focusedEditor = null;
            const dialog = element.closest('fluent-dialog')?.shadowRoot?.querySelector('dialog');
            if (document.activeElement === document.body && dialog?.open && !dialog.inert && !input.disabled) {
                input.focus({ preventScroll: true });
            }
        }
        return input;
    };
    state.sync = sync;
    // Early beforetoggle registration may outlive a render disposed before
    // Blazor has imported this module and can unregister the detached root.
    state.removal = new MutationObserver(() => {
        if (!element.isConnected) unregisterPaletteKeyFilter(element);
    });
    state.removal.observe(document.documentElement, { childList: true, subtree: true });
    state.resizeObserver = new ResizeObserver(() => {
        if (!state.disposed && element.isConnected) revealPaletteOption(state.results, state.active);
    });
    state.observer = new MutationObserver(sync);
    state.observer.observe(element, {
        childList: true,
        characterData: true,
        subtree: true,
        attributes: true,
        attributeFilter: ['data-fc-palette-controls', 'data-fc-palette-active-descendant', 'data-fc-palette-expanded', 'aria-label', 'placeholder'],
    });
    element.__fcPaletteAccessibility = state;
    sync();
    customElements.whenDefined('fluent-text-input').then(() => {
        if (!state.disposed) state.frame = requestAnimationFrame(sync);
    });
}

// P9 (2026-04-21 pass-3): teardown companions for the register* pair so hot-reload and
// circuit reconnect paths don't accumulate stale handlers on DOM nodes that get re-attached
// to new Blazor components. Callers invoke these from DisposeAsync via JS interop.
export function unregisterShellKeyFilter(element) {
    if (!element || !element.__fcShellKeyFilter) {
        return;
    }

    element.removeEventListener("keydown", element.__fcShellKeyFilter);
    element.removeEventListener('focusin', element.__fcShellFocusVisibility);
    element.removeEventListener('focusout', element.__fcShellFocusVisibilityExit);
    element.removeEventListener('pointerdown', element.__fcShellSkipPointer, true);
    element.removeEventListener('change', suppressNavigationMenuReturn, true);
    window.removeEventListener('resize', element.__fcShellFocusResize);
    element.removeEventListener('wheel', element.__fcShellCancelResizedFocus, true);
    element.__fcShellCancelResizedFocus = null;
    element.__fcStopRecoveryFocus?.();
    element.__fcStopRecoveryFocus = null;
    element.__fcShellStopFocusResizeWatch?.();
    element.__fcShellStopHeadingVisibilityWatch?.();
    element.__fcShellStopHeadingVisibilityWatch = null;
    element.__fcShellFocusVisibilityExit = null;
    element.__fcShellFocusResize = null;
    element.__fcShellStopFocusResizeWatch = null;
    cancelAnimationFrame(element.__fcShellFocusFrame);
    element.__fcShellFocusFrame = 0;
    element.__fcShellFocusVisibility = null;
    element.__fcShellSkipPointer = null;
    element.__fcShellKeyFilter = null;
}

export function unregisterPaletteKeyFilter(element) {
    const accessibility = element?.__fcPaletteAccessibility;
    if (accessibility) {
        accessibility.disposed = true;
        document.removeEventListener('focusin', accessibility.trackFocus, true);
        document.removeEventListener('focusout', accessibility.trackBlur, true);
        if (accessibility.toggleFallback) {
            accessibility.toggleFallback.host.removeEventListener('toggle', accessibility.toggleFallback.handler);
            accessibility.toggleFallback = null;
        }
        accessibility.removal.disconnect();
        accessibility.observer.disconnect();
        accessibility.resizeObserver.disconnect();
        accessibility.shadowObserver?.disconnect();
        cancelAnimationFrame(accessibility.frame);
        element.__fcPaletteAccessibility = null;
    }
    if (!element || !element.__fcPaletteKeyFilter) {
        return;
    }

    element.removeEventListener("keydown", element.__fcPaletteKeyFilter);
    element.__fcPaletteKeyFilter = null;
}

// Story 4-3 T6.2 / D10 — focus-scope query + focus target used by the `/` shortcut. Returns
// true when:
//   - the active element is inside an editable control → NEVER fire (user is typing and the
//     literal `/` must reach the input unmolested); this also covers typing INTO a column
//     filter cell, which is itself an <input> nested in [data-fc-datagrid].
//   - the active element is body or null (page load, no explicit focus) AND at least one
//     [data-fc-datagrid] container exists on the page → fire (relaxed gate per Review pass 2
//     decision #3b: AC1's "one-keystroke" affordance shouldn't require a prior Tab).
//   - otherwise, scope-gate to focus inside a [data-fc-datagrid] container.
export function isFocusWithinDataGrid() {
    const active = document.activeElement;
    if (isEditableElement(active)) {
        return false;
    }
    if (!active || active === document.body || active === document.documentElement) {
        return document.querySelector("[data-fc-datagrid]") !== null;
    }
    return active.closest("[data-fc-datagrid]") !== null;
}

export function focusFirstColumnFilter(viewKey) {
    if (!viewKey) {
        return false;
    }
    const escaper =
        typeof CSS !== "undefined" && typeof CSS.escape === "function"
            ? CSS.escape
            : (v) => v.replace(/\\/g, "\\\\").replace(/"/g, '\\"');
    const selector =
        '[data-fc-datagrid="' +
        escaper(viewKey) +
        '"] [data-testid="fc-column-filter"] input';
    const input = document.querySelector(selector);
    if (input && typeof input.focus === "function") {
        input.focus();
        return true;
    }
    return false;
}

export function activeDataGridViewKey() {
    const active = document.activeElement;
    if (!active) {
        return null;
    }
    const container = active.closest("[data-fc-datagrid]");
    return container ? container.getAttribute("data-fc-datagrid") : null;
}

export function focusSolePageSearch() {
    if (isEditableElement(document.activeElement)) {
        return false;
    }

    const currentRoute = Array.from(document.querySelectorAll('[data-fc-route-content]'))
        .find((container) => {
            const rendered = new URL(container.getAttribute('data-fc-route-content'), document.baseURI);
            return rendered.pathname === window.location.pathname && rendered.search === window.location.search;
        });
    if (!currentRoute || currentRoute.querySelector('[data-fc-route-authorizing="true"]')) {
        return false;
    }

    const candidates = Array.from(currentRoute.querySelectorAll('#fc-main-content [data-fc-page-search], [data-fc-page-search]'))
        .map((host) => ({ host, input: host.shadowRoot?.querySelector('input') ?? host.querySelector('input') }))
        .filter(({ host, input }) => {
            if (!(input instanceof HTMLInputElement) || input.disabled || input.hidden || host.hasAttribute('disabled')) {
                return false;
            }
            const toolbar = host.closest('[data-fc-page-toolbar]');
            if (!toolbar) {
                return false;
            }
            const style = getComputedStyle(host);
            return style.display !== 'none' && style.visibility !== 'hidden' && host.getClientRects().length > 0;
        });
    if (candidates.length !== 1) {
        return false;
    }

    candidates[0].input.focus({ preventScroll: true });
    candidates[0].host.scrollIntoView({ block: 'nearest' });
    return true;
}
