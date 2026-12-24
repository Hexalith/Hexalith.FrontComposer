let lastFocusedRoute = null;
let lastFocusedHeading = null;
let routeHeadingObserver = null;
let routeFocusTimer = null;
let pendingRoutePath = null;
let pendingTabFocus = null;
let routeFocusGuardController = null;
const editedOrigins = new WeakMap();
const containedDialogs = new WeakSet();
const dialogReturns = new WeakMap();
let lastEditedRootRef = null;
let pendingAbandonmentStay = null;

export function focusFirstButtonWithin(root, recoveryKey = null) {
    let targetRoot = root;
    if (typeof recoveryKey === 'string' && recoveryKey.length > 0) {
        const prior = focusBeforeReplacement.get(recoveryKey);
        focusBeforeReplacement.delete(recoveryKey);
        const tracker = detailFocusTrackers.get(recoveryKey);
        if (tracker && tracker.identity !== window.location.pathname + window.location.search) {
            cancelReplacementFocus(recoveryKey);
            return false;
        }
        if (!(prior instanceof HTMLElement) || prior.isConnected) return false;
        const active = document.activeElement;
        if (active instanceof HTMLElement && active !== document.body && active.isConnected) return false;
        if (tracker?.root && (!(targetRoot instanceof HTMLElement) || targetRoot.closest('[data-fc-datagrid]') !== tracker.root)) {
            if (!tracker.root.isConnected) return false;
            targetRoot = Array.from(tracker.root.querySelectorAll('[data-testid="fc-expanded-row-hidden-banner"]'))
                .find(candidate => candidate.closest('[data-fc-datagrid]') === tracker.root) ?? null;
        }
    }
    const button = targetRoot instanceof HTMLElement ? targetRoot.querySelector('fluent-button, button') : null;
    if (!(button instanceof HTMLElement) || !button.isConnected) return false;
    button.focus({ preventScroll: true });
    return document.activeElement === button || button.contains(document.activeElement);
}

// The first callback runs before paint. Leave the newly exposed status in the
// accessibility tree for a frame before Blazor sends its first text mutation.
export function waitForPanelPaint() {
    return new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(() => resolve())));
}

export function prepareTabNavigation(route, tabId) {
    pendingTabFocus = { path: normalizePath(new URL(route, document.baseURI).pathname), tabId };
}

function normalizePath(path) {
    return path.replace(/\/+$/, '') || '/';
}

export function labelTabPanels(testId) {
    const roots = Array.from(document.querySelectorAll('[data-testid]'))
        .filter((root) => root.getAttribute('data-testid') === testId);
    for (const root of roots) {
        const panels = Array.from(root.querySelectorAll('[role="tabpanel"]'));
        for (const tab of root.querySelectorAll('fluent-tab[id][aria-controls]')) {
            const panelId = tab.getAttribute('aria-controls');
            const panel = panels.find((candidate) => candidate.id === panelId);
            if (panel && panel.getAttribute('aria-labelledby') !== tab.id) {
                panel.setAttribute('aria-labelledby', tab.id);
            }
        }
    }
}

// Modal containers that already hold the single modal slot. A non-modal popover that merely carries
// role="dialog" (for example the page-toolbar filter or the column prioritizer) is not one of them.
const modalContainerSelector = 'fluent-dialog, dialog, [aria-modal="true"]';

export function captureOverlayOrigin(testId = null, preserveExisting = false, owner = null) {
    if (document.activeElement?.closest(modalContainerSelector)) return false;
    const existingReservation = window.__fcModalReservation;
    if (isLiveModalReservation(existingReservation)) {
        // Every modal entry point shares one explicit reservation. Keep the destructive-command
        // reservation for the whole derived-value refresh instead of inferring ownership from a
        // short-lived focus intent, and refuse shell overlays until the owner releases it.
        return false;
    }
    window.__fcModalReservation = null;
    if (existingReservation) {
        // The keyboard tracker deliberately cannot replace origin state while a reservation exists.
        // Once that reservation expires, its origin and intent are stale too; start this launch from
        // the current trigger/focus instead of preserving the abandoned owner's connected element.
        window.__fcOverlayOrigin = null;
        window.__fcOverlayOpenIntent = null;
    }
    // A fulfilled Stay request belongs to the warning's initial appearance. A later modal launch
    // starts a new focus interaction and must retain its own ordinary invoker return.
    if (pendingAbandonmentStay?.focused) pendingAbandonmentStay = null;
    let preservesTrackedOrigin = false;
    if (preserveExisting) {
        // Shell overlays (palette, settings, shortcuts) keep an origin the keyboard tracker or an
        // earlier trigger already captured, including its `moved` state, exactly as before the
        // destructive-confirmation reservation existed. Tracker intents carry no `createdAt`.
        if (window.__fcOverlayOrigin instanceof HTMLElement
            && window.__fcOverlayOrigin !== document.body
            && window.__fcOverlayOrigin !== document.documentElement
            && window.__fcOverlayOrigin.isConnected
            && window.__fcOverlayOpenIntent) {
            preservesTrackedOrigin = true;
        }
    }
    if (!preservesTrackedOrigin) {
        const candidate = testId
            ? document.querySelector(`[data-testid="${testId}"]`)
            : document.activeElement;
        window.__fcOverlayOrigin = candidate instanceof HTMLElement
            && candidate !== document.body && candidate !== document.documentElement
            && candidate.isConnected && !candidate.disabled
            ? candidate
            : null;
        window.__fcOverlayOpenIntent = { origin: window.__fcOverlayOrigin, moved: false, watchFocus: false };
    }
    window.__fcModalReservation = {
        createdAt: performance.now(),
        durable: !preserveExisting,
        owner: typeof owner === 'string' && owner.length > 0 ? owner : null,
        origin: window.__fcOverlayOrigin,
    };
    return true;
}

// Story 13.3 BH10-01 — releases a durable reservation only for the owner that took it, without moving
// focus. A destructive renderer calls this when its confirmation never opened, including when the
// capture reply was lost, and retries it after a failed release, so an interop failure cannot keep
// shell overlays and destructive commands refused until the page reloads.
export function releaseOverlayReservation(owner) {
    const reservation = window.__fcModalReservation;
    if (!reservation || typeof owner !== 'string' || owner.length === 0 || reservation.owner !== owner) {
        return false;
    }
    window.__fcModalReservation = null;
    window.__fcOverlayOrigin = null;
    window.__fcOverlayOpenIntent = null;
    return true;
}

// Shell launch reservations expire if their overlay never opens. Destructive-command reservations
// are durable because derived-value refresh can legitimately take longer than this recovery window;
// the owning renderer releases them by owner token on every completion and exception path.
const modalReservationRecoveryMs = 5000;

// Recheck the original owner after asynchronous preparation so an abandoned renderer cannot open
// its delayed confirmation over the replacement interaction that recovered the slot.
export function ownsOverlayReservation(owner) {
    const reservation = window.__fcModalReservation;
    return typeof owner === 'string' && owner.length > 0
        && reservation?.owner === owner && isLiveModalReservation(reservation);
}

function isLiveModalReservation(reservation) {
    if (!reservation) return false;
    if (hasOpenModal()) return true;
    if (reservation.durable === true) {
        // A lost release reply must not strand the modal slot after navigation removes its invoker.
        // An open modal still owns the slot, and a connected invoker retains it during long preparation.
        return !(reservation.origin instanceof HTMLElement) || reservation.origin.isConnected;
    }
    return typeof reservation.createdAt === 'number'
        && performance.now() - reservation.createdAt < modalReservationRecoveryMs;
}

function hasOpenModal() {
    if (document.querySelector('dialog[open]')) return true;
    return Array.from(document.querySelectorAll('fluent-dialog')).some((host) => {
        const dialog = host.shadowRoot?.querySelector('dialog');
        return dialog instanceof HTMLDialogElement && dialog.open;
    });
}

// A palette activation can be held by a dirty form while its modal still makes Stay inert. Keep
// this in-flow warning's initial focus request until that modal closes, ahead of its origin return.
export function focusAbandonmentStay(id) {
    const request = { id, focused: false };
    pendingAbandonmentStay = request;
    const complete = () => {
        if (pendingAbandonmentStay !== request || !focusPendingAbandonmentStay()) return;
        if (!request.focused) runAfterDismiss(complete);
    };
    runAfterDismiss(complete);
}

function focusPendingAbandonmentStay() {
    const request = pendingAbandonmentStay;
    if (!request) return false;
    const target = document.getElementById(request.id);
    if (!(target instanceof HTMLElement) || !target.isConnected || target.hasAttribute('disabled')) {
        pendingAbandonmentStay = null;
        return false;
    }
    if (!hasOpenModal() && !request.focused) {
        request.focused = focusTarget(target);
        if (!request.focused) {
            pendingAbandonmentStay = null;
            return false;
        }
    }
    return true;
}

export function captureEditedOrigin(root = null, fieldName = null, sequence = 0) {
    if (!(root instanceof HTMLElement) || !fieldName) return false;
    const previous = editedOrigins.get(root);
    if (previous && sequence < previous.sequence) return false;

    // Bind the origin to the field named by the edit event, never to whatever is focused now:
    // by the time this completes, focus may already sit on a warning action.
    const fieldHost = root.querySelector(`[name="${cssEscape(fieldName)}"]`);
    const declaredEditor = fieldHost instanceof HTMLElement
        ? fieldHost.matches(fieldEditableSelector)
            ? fieldHost
            : fieldHost.querySelector(fieldEditableSelector)
        : null;
    if (!(declaredEditor instanceof HTMLElement)
        || !declaredEditor.isConnected
        || declaredEditor.hasAttribute('disabled')) return false;

    editedOrigins.set(root, { origin: declaredEditor, sequence });
    lastEditedRootRef = typeof WeakRef === 'function' ? new WeakRef(root) : { deref: () => root };
    return true;
}

export function restoreEditedOrigin(root = null) {
    const formRoot = root instanceof HTMLElement ? root : lastEditedRootRef?.deref() ?? null;
    const origin = formRoot ? editedOrigins.get(formRoot)?.origin : null;
    runAfterDismiss(() => {
        // A later navigation can reopen this warning before the deferred focus return runs.
        if (formRoot?.previousElementSibling?.querySelector('[data-testid="fc-form-abandonment-warning"]')) return;
        const connectedRoot = formRoot instanceof HTMLElement && formRoot.isConnected ? formRoot : null;
        const target = origin instanceof HTMLElement && origin.isConnected && !origin.disabled
            ? origin
            : connectedRoot?.querySelector('[data-fc-form-heading="true"]')
                ?? document.querySelector('[data-fc-form-heading="true"]')
                ?? document.querySelector('#fc-main-content h1, main h1');
        focusTarget(target);
    });
}

export function labelDialog(testId, titleId, descriptionId) {
    const content = document.querySelector(`[data-testid="${cssEscape(testId)}"]`);
    const host = content?.closest('fluent-dialog');
    const dialog = host?.shadowRoot?.querySelector('dialog');
    if (!(dialog instanceof HTMLElement)) return false;

    const title = document.getElementById(titleId)?.textContent?.trim();
    const description = document.getElementById(descriptionId)?.textContent?.trim();
    // Fluent binds these native-dialog attributes from its host after initialization. Keep the
    // source attributes populated so a deferred binding cannot erase the accessible identity.
    host.setAttribute('aria-labelledby', titleId);
    if (title) host.setAttribute('aria-label', title);
    const applyAccessibleIdentity = () => {
        if (!dialog.isConnected) return;
        dialog.setAttribute('aria-labelledby', titleId);
        if (title) dialog.setAttribute('aria-label', title);
        if (description) dialog.setAttribute('aria-description', description);
    };
    applyAccessibleIdentity();
    setTimeout(applyAccessibleIdentity, 150);
    return true;
}

const dialogTabbableSelector = [
    'fluent-accordion-item:not([disabled])',
    'fluent-button:not([disabled])',
    'fluent-text-input:not([disabled])',
    'fluent-number-input:not([disabled])',
    'fluent-dropdown:not([disabled])',
    'fluent-combobox:not([disabled])',
    'fluent-switch:not([disabled])',
    'fluent-radio:not([disabled])',
    'button:not([disabled])',
    'a[href]',
    'input:not([disabled])',
    'select:not([disabled])',
    'textarea:not([disabled])',
    '[tabindex]:not([tabindex="-1"]):not([disabled])',
].join(', ');

// A native modal dialog makes the page inert but lets Tab leave the document for browser chrome.
// Wrap Tab and Shift+Tab across the dialog's own actions so keyboard focus stays contained.
export function containDialogFocus(target, retryOnce = true) {
    if (target instanceof HTMLElement && !target.isConnected) return false;
    const content = target instanceof HTMLElement ? target : document.querySelector(`[data-testid="${cssEscape(target)}"]`);
    const testId = content?.dataset.testid;
    const host = content?.isConnected ? content.closest('fluent-dialog') : null;
    if (!(host instanceof HTMLElement) || !host.isConnected) {
        // The dialog host can attach one frame after its first render; retry exactly once.
        if (retryOnce && (typeof target === 'string' || target?.isConnected)) {
            runAfterDismiss(() => containDialogFocus(target, false));
        }
        return false;
    }
    // These shell overlays restore their origin through restoreOverlayOrigin. Fluent also
    // queues a 25ms return through this per-dialog slot; that later return can undo an
    // operator's Tab after our guarded return. Clear only the redundant Fluent slot, leaving
    // native dialog dismissal and other Fluent dialogs' return behavior intact.
    if (testId === 'fc-palette-root' || testId === 'fc-settings-dialog') {
        host.previousActiveElement = null;
        // Blazor can remove the palette content before closing its native dialog.
        if (testId === 'fc-palette-root' && window.__fcModalReservation) {
            window.__fcModalReservation.paletteHost = host;
        }
        // Associate every opening, including reuse of a host whose listener already exists.
        dialogReturns.set(host, { reservation: window.__fcModalReservation, intent: window.__fcOverlayOpenIntent });
        if (!containedDialogs.has(host)) {
            // Fluent's asynchronous opening notification can populate this slot after
            // registration. These two shell dialogs already own their guarded return,
            // so keep only this redundant vendor return disabled for the host lifetime.
            Object.defineProperty(host, 'previousActiveElement', {
                configurable: true,
                get: () => null,
                set: () => {},
            });
            const prepareReturn = () => {
                host.previousActiveElement = null;
                const state = dialogReturns.get(host);
                // Native Escape and Fluent's host notification can both complete the
                // same dismissal. A later close event must not erase an operator's Tab.
                if (!state || state.dismissed) return;
                state.dismissed = true;
                // Native dismissal restores its invoker before our guarded return.
                // A subsequent external key or pointer input re-arms the tracker.
                for (const [current, captured] of [
                    [window.__fcModalReservation, state.reservation],
                    [window.__fcOverlayOpenIntent, state.intent],
                ]) {
                    if (current && current === captured) {
                        current.watchFocus = false;
                        current.moved = false;
                    }
                }
            };
            host.addEventListener('beforetoggle', (event) => {
                if ((event.detail?.newState ?? event.newState) === 'closed') prepareReturn();
            }, true);
            // Escape can close the native shadow dialog directly, without Fluent's
            // host beforetoggle. Clear the same owned slot on that path as well.
            const nativeDialog = host.shadowRoot?.querySelector('dialog');
            nativeDialog?.addEventListener('cancel', prepareReturn, true);
            // Story 13.6 O2 — Fluent closes the native dialog inside its Escape cancel handler.
            // When the native close does not restore the invoker, focus rests on <body> until the
            // guarded return below, and screen readers announce the document start first. Return
            // an Escape dismissal to its captured origin in the same task. Other dismissals keep
            // their existing return paths.
            // The palette handles Escape itself and closes through Blazor, so an Escape keydown
            // inside the host marks the dismissal as well as the native cancel; any other key or
            // pointer input, such as Enter on a result that navigates, clears the mark.
            // Blazor may also remove the host without a toggle; the shared removal observer
            // handles that path in the same task as the removal.
            // The origin is captured with the mark: Blazor disposal can clear the shared slot
            // before it removes the host.
            const escape = { dismissal: false, origin: null };
            escapeReturns.set(host, escape);
            observeEscapeReturnRemovals();
            const mark = (escaped) => {
                escape.dismissal = escaped;
                escape.origin = escaped ? window.__fcOverlayOrigin : null;
            };
            nativeDialog?.addEventListener('cancel', () => mark(true), true);
            host.addEventListener('keydown', (event) => mark(event.key === 'Escape'), true);
            host.addEventListener('pointerdown', () => mark(false), true);
            host.addEventListener('toggle', (event) => {
                if ((event.detail?.newState ?? event.newState) !== 'closed') return;
                const { dismissal, origin } = escape;
                mark(false);
                if (dismissal) returnFromEscapeDismissal(host, origin);
            });
            nativeDialog?.addEventListener('close', () => {
                if (!nativeDialog.open) prepareReturn();
            }, true);
        }
    }
    if (containedDialogs.has(host)) return true;

    host.addEventListener('keydown', (event) => {
        if (event.key !== 'Tab' || event.altKey || event.ctrlKey || event.metaKey) return;
        const tabbables = Array.from(host.querySelectorAll(dialogTabbableSelector))
            .filter((candidate) => candidate instanceof HTMLElement
                && candidate.isConnected
                && (candidate.tabIndex >= 0 || candidate.shadowRoot?.querySelector('input:not([disabled]),button:not([disabled]),[tabindex="0"]'))
                && candidate.getClientRects().length > 0
                && getComputedStyle(candidate).visibility !== 'hidden');
        if (tabbables.length === 0) return;
        const first = tabbables[0];
        const last = tabbables[tabbables.length - 1];
        const active = document.activeElement;
        const inside = active instanceof Node && host.contains(active);
        const ownsActiveControl = candidate => active === candidate || candidate.matches('fluent-dropdown,fluent-combobox') && candidate.contains(active);
        const ownsAnyControl = tabbables.some(ownsActiveControl);
        const atBoundary = !ownsAnyControl || ownsActiveControl(event.shiftKey ? first : last);
        if (!inside || atBoundary) {
            event.preventDefault();
            const target = event.shiftKey ? last : first;
            (target.tabIndex < 0 ? target.shadowRoot?.querySelector('input:not([disabled]),button:not([disabled]),[tabindex="0"]') : target)?.focus();
        }
    }, true);
    containedDialogs.add(host);
    return true;
}

export function focusValidationOutcome(summaryId) {
    runAfterDismiss(() => {
        const summary = document.getElementById(summaryId);
        if (focusTarget(summary)) return;
        // FM-06 — without a rendered summary, the first invalid generated editor takes focus.
        const form = document.querySelector(`[data-fc-validation-summary-id="${cssEscape(summaryId)}"]`);
        const invalid = Array.from(form?.querySelectorAll('[data-fc-validation-field][data-fc-invalid="true"]') ?? [])
            .find((candidate) => candidate instanceof HTMLElement && isRendered(candidate));
        focusTarget(invalid);
    });
}

export function focusValidationTarget(summaryId, targetId) {
    const summary = document.getElementById(summaryId);
    const form = summary?.closest('[data-fc-command-form="true"]')
        ?? document.querySelector(`[data-fc-validation-summary-id="${cssEscape(summaryId)}"]`);
    const orderedTargets = Array.from(form?.querySelectorAll('[data-fc-validation-field]') ?? [])
        .filter((candidate) => candidate instanceof HTMLElement
            && candidate.isConnected
            && !candidate.hasAttribute('disabled'));
    const requested = document.getElementById(targetId);
    if (requested instanceof HTMLElement && orderedTargets.includes(requested) && focusTarget(requested)) {
        return true;
    }

    const linkedTargets = Array.from(summary?.querySelectorAll('[data-fc-validation-target]') ?? []);
    const requestedLinkIndex = linkedTargets.findIndex((candidate) => candidate.getAttribute('data-fc-validation-target') === targetId);
    if (requestedLinkIndex >= 0) {
        for (const link of linkedTargets.slice(requestedLinkIndex + 1)) {
            const nextId = link.getAttribute('data-fc-validation-target');
            if (nextId && focusTarget(document.getElementById(nextId))) return true;
        }
    }

    const firstLinkedTarget = linkedTargets
        .map((link) => document.getElementById(link.getAttribute('data-fc-validation-target') ?? ''))
        .find((candidate) => candidate instanceof HTMLElement && candidate.isConnected && !candidate.hasAttribute('disabled'));
    return focusTarget(firstLinkedTarget
        ?? orderedTargets.find((candidate) => candidate.getAttribute('data-fc-invalid') === 'true'));
}

// Story 13.3 VR-01 / BH3-08 — generated editors are Fluent web components whose focusable control
// lives in an open shadow root, where host aria-invalid / aria-describedby never reach it. The form
// marks each editor host with the non-ARIA data-fc-invalid state; this projection mirrors that state
// onto the focusable control and relates the control to its Fluent description and error message
// through ARIA element reflection, which may reference light-DOM elements from inside a shadow root.
// The Fluent field renders the visible error text once; its element gets the stable
// "{editor id}-error" id for the control's description relationship. Validation summary links
// target the editor id itself, not this error id.
const fieldAccessibilityObservers = new WeakMap();
const explicitDescriptionHostSelector = '[data-fc-validation-field][data-fc-description-proxy]';

const fieldControlSelector = [
    'input:not([type="hidden"])',
    'textarea',
    'select',
    '[role="combobox"]',
    '[role="textbox"]',
    '[role="switch"]',
    '[role="checkbox"]',
    'button',
].join(', ');

export function observeFieldAccessibility(rootId) {
    const root = typeof rootId === 'string' ? document.getElementById(rootId) : rootId;
    if (!(root instanceof HTMLElement)) return false;
    const refreshExisting = fieldAccessibilityObservers.get(root);
    if (refreshExisting) {
        refreshExisting();
        return true;
    }

    let scheduled = false;
    let explicitDescriptions = new Map();
    let descriptionObserver;
    const canRefresh = () => root.isConnected && fieldAccessibilityObservers.get(root) === refresh;
    const schedule = () => {
        if (scheduled || !canRefresh()) return;
        scheduled = true;
        queueMicrotask(() => {
            scheduled = false;
            if (canRefresh()) refresh();
        });
    };
    const observer = new MutationObserver((records) => {
        if (!root.isConnected) {
            observer.disconnect();
            descriptionObserver?.disconnect();
            fieldAccessibilityObservers.delete(root);
            return;
        }
        const fieldChanged = records.some(({ attributeName, target }) =>
            root.contains(target) && (attributeName === null
                || attributeName === 'data-fc-invalid'
                || (attributeName === 'aria-describedby' && target instanceof HTMLElement
                    && target.matches(explicitDescriptionHostSelector))));
        if (fieldChanged || Array.from(explicitDescriptions).some(([id, current]) =>
            document.getElementById(id) !== current)) {
            schedule();
        }
    });
    const refresh = () => {
        const next = new Map(Array.from(root.querySelectorAll(explicitDescriptionHostSelector))
            .flatMap(explicitDescriptionIds)
            .map((id) => [id, document.getElementById(id)]));
        if (next.size !== explicitDescriptions.size
            || Array.from(next).some(([id, target]) => explicitDescriptions.get(id) !== target)) {
            if (Boolean(next.size) !== Boolean(explicitDescriptions.size)) {
                observeDocument(next.size > 0);
            }
            explicitDescriptions = next;
            descriptionObserver?.disconnect();
            // Typed-name guidance can be a sibling of the field root. Watch the current
            // referenced nodes' text and release any nodes no longer referenced.
            if (next.size > 0) {
                descriptionObserver ??= new MutationObserver(schedule);
                for (const description of new Set(next.values())) {
                    if (description instanceof HTMLElement) {
                        descriptionObserver.observe(description, { subtree: true, childList: true, characterData: true });
                    }
                }
            }
        }
        syncFieldAccessibility(root);
    };
    const observeDocument = (watchReferenceIds) => {
        // Route removal can detach the form and all of its ancestors. Detached or newly
        // mounted IDREF targets also need to be detected at the document boundary.
        observer.observe(document, {
            childList: true,
            subtree: true,
            ...(watchReferenceIds ? { attributes: true, attributeFilter: ['id'] } : {}),
        });
    };
    // characterData — an error message whose text changes in place must refresh the aria-description
    // fallback of engines without ARIA element reflection, not keep announcing the previous error.
    observer.observe(root, {
        subtree: true,
        childList: true,
        characterData: true,
        attributes: true,
        attributeFilter: ['data-fc-invalid', 'aria-describedby'],
    });
    observeDocument(false);
    fieldAccessibilityObservers.set(root, refresh);
    refresh();
    // Fluent editors upgrade asynchronously; project again once each editor's shadow control exists.
    const pendingTags = new Set(Array.from(root.querySelectorAll('[data-fc-validation-field]'))
        .filter((host) => host.localName.includes('-') && !host.shadowRoot)
        .map((host) => host.localName));
    for (const tag of pendingTags) {
        customElements.whenDefined(tag).then(() => {
            if (canRefresh()) requestAnimationFrame(schedule);
        });
    }
    return true;
}

function explicitDescriptionIds(host) {
    return (host.getAttribute('aria-describedby') ?? '').split(/\s+/).filter(Boolean);
}

export function syncFieldAccessibility(root) {
    if (!(root instanceof HTMLElement)) return 0;
    let synced = 0;
    for (const host of root.querySelectorAll('[data-fc-validation-field]')) {
        if (!(host instanceof HTMLElement)) continue;
        const control = fieldControl(host);
        const field = host.closest('fluent-field');
        const invalid = host.getAttribute('data-fc-invalid') === 'true';
        const error = invalid && field
            ? Array.from(field.children).find((child) => child.classList.contains('fluent-validation-message'))
            : null;
        if (error instanceof HTMLElement && host.id) {
            error.id = `${host.id}-error`;
        }

        const description = host.id ? document.getElementById(`${host.id}-description`) : null;
        // Explicit caller-owned descriptions (including typed-name warnings) need the
        // same projection across a Fluent editor's shadow boundary as generated fields.
        const hasExplicitDescription = host.hasAttribute('data-fc-description-proxy');
        const explicitDescriptions = hasExplicitDescription
            ? explicitDescriptionIds(host).map((id) => document.getElementById(id))
            : [];
        const describedBy = [...new Set([description, ...explicitDescriptions, error]
            .filter((element) => element instanceof HTMLElement))];
        if (invalid) {
            control.setAttribute('aria-invalid', 'true');
        }
        else {
            control.removeAttribute('aria-invalid');
        }

        if (hasExplicitDescription && control === host) {
            // Until the editor upgrades, the caller's relationship already lives on this
            // element. ARIA element reflection would clear the source aria-describedby.
            synced++;
            continue;
        }

        const text = describedBy.map((element) => element.textContent?.trim()).filter(Boolean).join(' ');
        const controlRoot = control.getRootNode();
        if (hasExplicitDescription && controlRoot instanceof ShadowRoot) {
            // A native input's IDREF resolves within its own shadow root. Keep a text-only
            // description there for callers requiring an explicit native aria-describedby.
            const proxyId = `${host.id}-accessible-description`;
            let proxy = controlRoot.getElementById(proxyId);
            if (text) {
                if (!(proxy instanceof HTMLElement)) {
                    proxy = document.createElement('span');
                    proxy.id = proxyId;
                    proxy.hidden = true;
                    controlRoot.appendChild(proxy);
                }
                if (proxy.textContent !== text) proxy.textContent = text;
                control.setAttribute('aria-describedby', proxyId);
            } else {
                proxy?.remove();
                control.removeAttribute('aria-describedby');
            }
        }
        else if ('ariaDescribedByElements' in control) {
            control.ariaDescribedByElements = describedBy.length > 0 ? describedBy : null;
        }
        else {
            // Engines without ARIA element reflection still get the text relationship.
            if (text) control.setAttribute('aria-description', text);
            else control.removeAttribute('aria-description');
        }

        synced++;
    }

    return synced;
}

function fieldControl(host) {
    // A text-like editor focuses an input inside its shadow root; a dropdown may slot its control into
    // the light DOM; a switch is itself the focusable control.
    const inner = host.shadowRoot?.querySelector(fieldControlSelector)
        ?? host.querySelector(':scope > [slot="control"]');
    return inner instanceof HTMLElement ? inner : host;
}

// Story 13.3 FM-09 / BH3-05 — a blocked attempt keeps focus on the attempted control. When the
// attempt came from inside the owning form (for example Enter in a field), focus already sits on the
// attempted control and stays there; `force` moves focus back after a withdrawn action.
// BH4-02 — a zero-field inline trigger id is shared by every renderer instance of the same command,
// so the focused element carrying that id is the pressed trigger and keeps focus.
export function focusAttemptedControl(controlId, force = false) {
    if (!force && controlId) {
        const active = document.activeElement;
        if (active instanceof HTMLElement && active.isConnected && active.id === controlId) return true;
    }

    const control = controlId ? document.getElementById(controlId) : null;
    if (!(control instanceof HTMLElement) || !control.isConnected) return false;
    if (!force) {
        const active = document.activeElement;
        const form = control.closest('[data-fc-command-form="true"]');
        if (form && active instanceof HTMLElement && active !== document.body && active.isConnected && form.contains(active)) {
            return true;
        }
    }

    return focusTarget(control);
}

export function focusElementById(id) {
    return focusTarget(document.getElementById(id));
}

// Story 13.3 FM-01 / AM-26 — a background authorization refresh may replace a form with its
// denied state. The heading takes focus only when the replaced content held focus: the element
// focused before the replacement render is gone and focus fell back to the document. An initial
// denial, or a refresh while focus sits elsewhere, renders silently and leaves focus alone.
const focusBeforeReplacement = new Map();
const detailFocusTrackers = new Map();
const detailOrClear = '.fc-expand-in-row-detail, [data-testid="fc-expanded-row-hidden-banner-clear"]';

// Capture the detail's focus while it still exists. A deliberate move, route change, or
// released owner cancels recovery; after replacement, the existing helper consumes the capture.
export function trackDetailFocus(key, viewKey) {
    const identity = window.location.pathname + window.location.search;
    const previous = detailFocusTrackers.get(key);
    if (previous?.identity === identity) return;
    if (previous) cancelReplacementFocus(key);
    const controller = new AbortController();
    const tracker = { controller, identity, root: null };
    const track = () => {
        const active = document.activeElement;
        const detail = active?.closest(detailOrClear);
        const root = detail?.closest('[data-fc-datagrid]');
        if (identity === window.location.pathname + window.location.search && root?.getAttribute('data-fc-datagrid') === viewKey) {
            captureFocusBeforeReplacement(key);
            tracker.root = root;
        } else if (active !== document.body || identity !== window.location.pathname + window.location.search) {
            focusBeforeReplacement.delete(key);
            tracker.root = null;
        }
    };
    document.addEventListener('focusin', track, { capture: true, signal: controller.signal });
    const cancel = event => {
        const detail = event.composedPath().find(node => node instanceof HTMLElement && node.matches(detailOrClear));
        if (detail?.closest('[data-fc-datagrid]')?.getAttribute('data-fc-datagrid') === viewKey) track();
        else focusBeforeReplacement.delete(key);
    };
    document.addEventListener('pointerdown', cancel, { capture: true, signal: controller.signal });
    document.addEventListener('keydown', cancel, { capture: true, signal: controller.signal });
    detailFocusTrackers.set(key, tracker);
    // A query navigation invalidates the old capture. Re-registration must not
    // recapture still-focused old-query content before the operator moves again.
    if (!previous) track();
    while (detailFocusTrackers.size > 32) cancelReplacementFocus(detailFocusTrackers.keys().next().value);
}

export function cancelReplacementFocus(key) {
    if (pendingGridRecovery?.key === key) pendingGridRecovery.stop();
    detailFocusTrackers.get(key)?.controller.abort();
    detailFocusTrackers.delete(key);
    focusBeforeReplacement.delete(key);
}

export function captureFocusBeforeReplacement(key) {
    if (!key) return false;
    const active = document.activeElement;
    focusBeforeReplacement.delete(key);
    focusBeforeReplacement.set(key, active instanceof HTMLElement && active !== document.body ? active : null);
    // A refresh that settles allowed never consumes its capture; keep the map bounded.
    while (focusBeforeReplacement.size > 32) {
        focusBeforeReplacement.delete(focusBeforeReplacement.keys().next().value);
    }
    return true;
}

export function focusReplacementHeading(key, headingId) {
    const prior = focusBeforeReplacement.get(key);
    focusBeforeReplacement.delete(key);
    const tracker = detailFocusTrackers.get(key);
    if (tracker && tracker.identity !== window.location.pathname + window.location.search) {
        cancelReplacementFocus(key);
        return false;
    }
    if (!(prior instanceof HTMLElement) || prior.isConnected) return false;
    const active = document.activeElement;
    if (active instanceof HTMLElement && active !== document.body && active.isConnected) return false;
    let heading = document.getElementById(headingId);
    if (tracker?.root && heading?.closest('[data-fc-datagrid]') !== tracker.root) {
        // Co-mounted projections deliberately share one C# speech/focus owner.
        // That owner may render before the instance whose detail lost focus;
        // recover inside the captured physical grid, retaining the single claim.
        if (!tracker.root.isConnected) return false;
        heading = Array.from(tracker.root.querySelectorAll('.fc-expanded-row-hidden-banner-text'))
            .find(candidate => candidate.closest('[data-fc-datagrid]') === tracker.root) ?? null;
    }
    return focusTarget(heading);
}

// A persisted view key can be shared. Capture the actual button and grid before
// dispatch can remove the button. Any subsequent user movement retires the claim.
let pendingGridRecovery = null;

export function captureGridRecovery(key, viewKey, controlId) {
    const control = document.getElementById(controlId);
    const grid = control?.closest('[data-fc-datagrid]');
    if (!key || !control || control !== document.activeElement || grid?.dataset.fcDatagrid !== viewKey) return;
    pendingGridRecovery?.stop();
    const guard = new AbortController();
    const stop = () => {
        guard.abort();
        if (pendingGridRecovery?.guard === guard) pendingGridRecovery = null;
    };
    const recovery = { key, grid, control, identity: location.href, guard, stop, target: null };
    pendingGridRecovery = recovery;
    document.addEventListener('focusin', event => {
        if (event.target !== recovery.target) stop();
    }, { capture: true, signal: guard.signal });
    for (const event of ['keydown', 'pointerdown', 'wheel']) {
        document.addEventListener(event, stop, { capture: true, signal: guard.signal });
    }
}

function tryFocusRestoredGridTarget(recovery, preferExpanded, allowFallback) {
    const { grid } = recovery;
    if (!(grid instanceof HTMLElement) || !grid.isConnected || !isRendered(grid)) return false;
    const trySelector = (selector, makeFocusable = false) => {
        for (const candidate of grid.querySelectorAll(selector)) {
            if (!(candidate instanceof HTMLElement) || !candidate.isConnected || candidate.closest('[data-fc-datagrid]') !== grid
                || candidate.matches('[grid-cell-placeholder="true"]') || !isRendered(candidate)) continue;
            if (makeFocusable && !candidate.hasAttribute('tabindex')) {
                candidate.setAttribute('tabindex', '-1');
            }
            const previous = recovery.target;
            recovery.target = candidate;
            if (focusTarget(candidate)) return true;
            recovery.target = previous;
        }
        return false;
    };
    if (preferExpanded) {
        if (trySelector('.fc-row-expanded .fc-expand-button:not([disabled]), .fc-expand-button[aria-expanded="true"]:not([disabled])')) return true;
        if (trySelector('.fc-row-expanded td[role="gridcell"][tabindex="0"], .fc-row-expanded td[tabindex="0"]')) return true;
        // A detail icon may mount before the row that owns it. Wait for
        // the expanded row before falling back to an action in the panel.
        if (!allowFallback) return false;
        if (trySelector('.fc-expand-in-row-detail fluent-button:not([disabled]), .fc-expand-in-row-detail button:not([disabled]), .fc-expand-in-row-detail a[href], .fc-expand-in-row-detail [tabindex]:not([tabindex="-1"])')) return true;
        if (trySelector('.fc-row-expanded', true)) return true;
        if (trySelector('.fc-expand-in-row-detail', true)) return true;
        return focusTarget(grid);
    }
    if (trySelector('tbody tr.fluent-data-grid-row td[role="gridcell"][tabindex="0"], tbody td[role="gridcell"][tabindex="0"], tbody td[tabindex="0"]')) return true;
    if (trySelector('.fc-expand-button:not([disabled]), tbody fluent-button:not([disabled]), tbody button:not([disabled]), tbody a[href]')) return true;
    if (!allowFallback) return false;
    // Keep ownership of our temporary grid stop while the provider fills its first row.
    recovery.target = grid;
    return focusTarget(grid);
}

function restoreGridFocus(viewKey, recoveryKey, preferExpanded) {
    const recovery = pendingGridRecovery;
    if (!recovery || recovery.key !== recoveryKey || recovery.grid.dataset.fcDatagrid !== viewKey) return false;
    const { grid, control, identity, guard, stop } = recovery;
    // Row measurement can remount the table or restore its old scroll offset.
    // Follow only our own target through that initial layout, until the user moves.
    const reveal = () => {
        const { target } = recovery;
        if (!target || target === grid || document.activeElement !== target || !grid.isConnected) return;
        const row = target.getBoundingClientRect();
        const port = grid.getBoundingClientRect();
        const margin = parseFloat(getComputedStyle(target).scrollMarginBlockStart) || 0;
        if (row.top < port.top + margin) grid.scrollTop += row.top - port.top - margin;
        if (row.top < Math.max(port.top, 0) + margin || row.bottom > Math.min(port.bottom, innerHeight)) {
            target.scrollIntoView({ block: 'center', inline: 'nearest', behavior: 'instant' });
        }
    };
    document.addEventListener('scroll', reveal, { capture: true, signal: guard.signal });
    const attempt = (allowFallback = false) => {
        if (guard.signal.aborted) return false;
        const active = document.activeElement;
        if (!grid.isConnected || identity !== location.href || grid.dataset.fcDatagrid !== viewKey) {
            stop();
            return false;
        }
        if (recovery.target?.isConnected && recovery.target !== grid) return active === recovery.target;
        if (active !== document.body && active !== document.documentElement && active !== control && active !== recovery.target) {
            stop();
            return false;
        }
        if (control.isConnected && !control.hasAttribute('disabled')) return false;
        const focused = tryFocusRestoredGridTarget(recovery, preferExpanded, allowFallback);
        if (focused) reveal();
        return focused;
    };
    const observer = new MutationObserver(() => attempt());
    observer.observe(grid, { childList: true, subtree: true, attributes: true, attributeFilter: ['class', 'aria-expanded', 'disabled', 'tabindex'] });
    // Falling back to the grid and finishing recovery are separate decisions.
    // A server-side row measurement can still replace the focused cell after
    // the fallback delay. User movement always releases the claim immediately.
    const fallbackTimer = setTimeout(() => attempt(true), 500);
    const expiryTimer = setTimeout(stop, 5000);
    guard.signal.addEventListener('abort', () => {
        observer.disconnect();
        clearTimeout(fallbackTimer);
        clearTimeout(expiryTimer);
    }, { once: true });
    return attempt();
}

export function focusRestoredExpandedRow(viewKey, recoveryKey) {
    return restoreGridFocus(viewKey, recoveryKey, true);
}

export function focusGridAfterFilterReset(viewKey, recoveryKey) {
    return restoreGridFocus(viewKey, recoveryKey, false);
}

// Story 13.3 FM-09 / BH3-07 — only a rendered active lifecycle heading counts: a lifecycle inside a
// hidden zero-field form or a closed popover cannot receive focus, so it offers no action.
function activeLifecycleHeading() {
    return Array.from(document.querySelectorAll('[data-fc-active-lifecycle="true"] [data-fc-lifecycle-heading]'))
        .find((heading) => heading instanceof HTMLElement
            && heading.isConnected
            && !heading.hasAttribute('disabled')
            && isRendered(heading)) ?? null;
}

export function focusActiveLifecycle() {
    const heading = activeLifecycleHeading();
    if (!focusTarget(heading)) return false;
    watchLifecycleSettle(heading);
    return true;
}

// Capture the actual nodes while the control owns focus. Scope changes replace the keyed
// projection heading, even when a new render reuses the same id.
export function watchRecoveryFocus(control, shell) {
    if (!(control instanceof HTMLElement) || document.activeElement !== control) return;
    // Only the two timed confirmation bars own a dismiss control that expires at idle.
    const confirmation = control.closest('[data-testid="fc-confirmed"], [data-testid="fc-idempotent"]');
    const wrapper = confirmation
        ? confirmation.closest('[data-lifecycle-state="confirmed"], [data-lifecycle-state="idempotent-confirmed"]')
        : control.matches('[data-testid="fc-refresh-action"]') ? control.closest('[data-fc-active-lifecycle="true"]') : null;
    const headingId = control.dataset.fcRetryHeading;
    const heading = headingId ? document.getElementById(headingId) : null;
    if (!wrapper && (!heading?.matches('h2.fc-projection-recovery') || !shell.contains(heading))) return;

    const stop = () => {
        observer.disconnect();
        if (shell.__fcStopRecoveryFocus === stop) shell.__fcStopRecoveryFocus = null;
        control.removeEventListener('focusout', onBlur);
    };
    const onBlur = (event) => {
        if (event.relatedTarget) stop();
        // Chromium can blur during removal while the control is still connected.
        else queueMicrotask(() => { if (control.isConnected) stop(); });
    };
    const observer = new MutationObserver(() => {
        const owner = wrapper ?? heading;
        if (!owner.isConnected || !shell.contains(owner)) {
            stop();
            return;
        }
        if (control.isConnected) return;
        stop();
        if (document.activeElement !== document.body) return;
        if (wrapper) {
            const state = wrapper.dataset.lifecycleState;
            if (confirmation && (state !== 'idle' || confirmation.isConnected)) return;
            if (state !== 'degraded-exhausted') {
                if (!confirmation && !['confirmed', 'idempotent-confirmed', 'needs-review', 'warning', 'rejected'].includes(state)) return;
                if (state === 'rejected') {
                    // Mapped errors own summary focus. A blocked repeat can put View active
                    // command after submit. Return to that stop so Tab reaches Edit and retry.
                    if (!wrapper.querySelector('[data-testid="fc-rejected"]')) return;
                    if (focusTarget(wrapper.querySelector('form [data-testid="fc-view-active-command"]'))) return;
                }
                if (focusTarget(wrapper.querySelector('form [type="submit"]'))) return;
            }
            if (!focusFirstEditableWithin(wrapper)) {
                const form = wrapper.closest('[data-fc-command-form="true"]') ?? wrapper;
                if (!focusTarget(wrapper.querySelector(':scope > [data-fc-lifecycle-recovery]'))
                    && !focusTarget(form.querySelector('[data-fc-form-heading="true"]'))) {
                    focusTarget(shell.querySelector('#fc-main-content h1, main h1'));
                }
            }
        } else {
            // Keep the programmatic destination out of heading navigation until it takes focus.
            heading.setAttribute('data-fc-revealed', '');
            const hide = () => heading.removeAttribute('data-fc-revealed');
            if (focusTarget(heading)) heading.addEventListener('blur', hide, { once: true });
            else hide();
        }
    });
    control.addEventListener('focusout', onBlur);
    // Observe ancestor removal too, so teardown releases the watcher even without a blur.
    observer.observe(document.documentElement, { childList: true, subtree: true });
    return stop;
}

export function hasActiveLifecycle() {
    return activeLifecycleHeading() !== null;
}

// Story 13.3 BH3-04 — the active lifecycle heading renders only while its command is Submitting,
// Acknowledged, or Syncing. When it unmounts while focused, focus moves to the owning form's first
// editable control, or its submit control when it has none. When neither accepts focus, it moves to
// the owning form heading, or the route h1, so it never falls to the document body.
function watchLifecycleSettle(heading) {
    const wrapper = heading.closest('[data-fc-active-lifecycle]');
    if (!(wrapper instanceof HTMLElement)) return;
    const form = wrapper.closest('[data-fc-command-form="true"]') ?? wrapper;
    let done = false;
    const observer = new MutationObserver(() => {
        if (done || heading.isConnected) return;
        finish();
        const active = document.activeElement;
        if (active instanceof HTMLElement && active !== document.body && active.isConnected) return;
        if (focusFirstEditableWithin(form) || focusFirstEditableWithin(wrapper)) return;
        focusTarget(form.querySelector('[data-fc-form-heading="true"]')
            ?? document.querySelector('[data-fc-form-heading="true"]')
            ?? document.querySelector('#fc-main-content h1, main h1'));
    });
    const onFocusOut = (event) => {
        // The operator moved on while the heading is still mounted: focus is no longer ours to repair.
        if (heading.isConnected && event.relatedTarget instanceof Node) finish();
    };
    const finish = () => {
        done = true;
        observer.disconnect();
        heading.removeEventListener('focusout', onFocusOut);
    };
    heading.addEventListener('focusout', onFocusOut);
    observer.observe(form, { childList: true, subtree: true });
}

function isRendered(element) {
    return element instanceof HTMLElement && element.getClientRects().length > 0;
}

export function focusFirstEditableWithin(element) {
    if (!(element instanceof HTMLElement)) return false;
    // Declared generated editors win over incidental form plumbing (for example the hidden
    // antiforgery input EditForm renders first); only a rendered, focus-accepting control counts.
    const candidates = [
        ...element.querySelectorAll('[data-fc-validation-field]:not([disabled])'),
        ...element.querySelectorAll(editableSelector),
    ];
    return candidates.some((candidate) => candidate instanceof HTMLElement
        && candidate.getClientRects().length > 0
        && focusTarget(candidate));
}

const editableSelector = [
    '[data-fc-validation-field]:not([disabled])',
    'input:not([disabled]):not([type="hidden"])',
    'textarea:not([disabled])',
    'select:not([disabled])',
    'button:not([disabled])',
    'fluent-button:not([disabled])',
    '[contenteditable="true"]',
].join(', ');

const fieldEditableSelector = [
    '[data-fc-validation-field]:not([disabled])',
    'input:not([disabled]):not([type="hidden"])',
    'textarea:not([disabled])',
    'select:not([disabled])',
    '[contenteditable="true"]',
].join(', ');

const escapeReturns = new Map();
let escapeReturnObserver = null;

function observeEscapeReturnRemovals() {
    if (escapeReturnObserver) return;
    escapeReturnObserver = new MutationObserver(() => {
        for (const [host, escape] of escapeReturns) {
            if (host.isConnected) continue;
            escapeReturns.delete(host);
            if (escape.dismissal) {
                escape.dismissal = false;
                returnFromEscapeDismissal(host, escape.origin);
            }
        }
    });
    escapeReturnObserver.observe(document.documentElement, { childList: true, subtree: true });
}

// Only a focus that the Escape dismissal itself lost is replaced; a pending abandonment
// stay keeps the same precedence as restoreOverlayOrigin.
function returnFromEscapeDismissal(host, origin) {
    if (hasOpenModal() || focusPendingAbandonmentStay()) return;
    const active = document.activeElement;
    if (active instanceof Element && !active.matches('body,html') && !host.contains(active)) return;
    if (origin instanceof HTMLElement && origin.isConnected && !origin.closest(modalContainerSelector)) focusTarget(origin);
}

function focusTarget(target) {
    if (!(target instanceof HTMLElement) || !target.isConnected || target.hasAttribute('disabled')) return false;
    if (!target.hasAttribute('tabindex') && /^H[1-6]$/.test(target.tagName)) {
        target.setAttribute('tabindex', '-1');
    }
    target.scrollIntoView({ block: 'nearest' });
    target.focus({ preventScroll: true });
    // A Fluent select (fluent-dropdown) forwards focus to the combobox it slots into its light DOM,
    // so focus that lands inside the target also counts as focusing it.
    const active = document.activeElement;
    return active === target || (active instanceof Node && target.contains(active));
}

function cssEscape(value) {
    return typeof CSS !== 'undefined' && typeof CSS.escape === 'function'
        ? CSS.escape(value)
        : value.replace(/["\\]/g, '\\$&');
}

export function restoreOverlayOrigin(forceRouteHeading = false, owner = null) {
    // An owner-scoped restore never clears a slot that a later launch now holds.
    if (typeof owner === 'string' && owner.length > 0
        && window.__fcModalReservation && window.__fcModalReservation.owner !== owner) {
        return;
    }
    const origin = window.__fcOverlayOrigin;
    // Native dialog dismissal may restore its invoker before Blazor disposal reaches this
    // interop call. Preserve a subsequent operator move already recorded by the shared tracker,
    // as well as moves made while the deferred return below is waiting.
    let userMovedFocus = (window.__fcModalReservation?.moved === true || window.__fcOverlayOpenIntent?.moved === true)
        && document.activeElement instanceof Element
        && !document.activeElement.matches('body,html')
        && document.activeElement !== origin
        && !document.activeElement.closest(modalContainerSelector);
    window.__fcOverlayOrigin = null;
    window.__fcOverlayOpenIntent = null;
    window.__fcModalReservation = null;
    const markUserMove = (event) => {
        // Escape and controls inside the closing modal complete that dismissal;
        // they are not a replacement destination for the return focus.
        if (hasOpenModal() && (event.key === 'Escape'
            || event.target instanceof Element && event.target.closest(modalContainerSelector))) return;
        userMovedFocus = true;
    };
    document.addEventListener('pointerdown', markUserMove, true);
    document.addEventListener('keydown', markUserMove, true);
    let retryTimer = null;
    let dismissedAt = null;
    const headingWaitAfterDismissMs = 5000;
    const stopWatching = () => {
        document.removeEventListener('pointerdown', markUserMove, true);
        document.removeEventListener('keydown', markUserMove, true);
        if (retryTimer !== null) clearTimeout(retryTimer);
    };
    const restoreWhenDismissed = () => {
        retryTimer = null;
        if (userMovedFocus || window.__fcModalReservation || window.__fcOverlayOpenIntent) {
            stopWatching();
            return;
        }
        if (focusPendingAbandonmentStay()) {
            stopWatching();
            return;
        }
        // Disposal can precede the native close by arbitrarily many frames. Keep
        // the return pending without polling on every paint until it can succeed.
        if (hasOpenModal()) {
            dismissedAt = null;
            retryTimer = setTimeout(restoreWhenDismissed, 50);
            return;
        }
        dismissedAt ??= performance.now();
        const heading = document.querySelector('#fc-main-content h1, main h1');
        if (!forceRouteHeading && origin instanceof HTMLElement && origin.isConnected && !origin.disabled
            && focusTarget(origin)) {
            stopWatching();
            return;
        }
        if (heading instanceof HTMLElement && focusTarget(heading)) {
            stopWatching();
            return;
        }
        // A route heading can mount after dismissal, but routes without one must
        // release both input listeners and the timer after a bounded wait.
        if (performance.now() - dismissedAt >= headingWaitAfterDismissMs) {
            stopWatching();
            return;
        }
        retryTimer = setTimeout(restoreWhenDismissed, 50);
    };
    runAfterDismiss(restoreWhenDismissed);
}

export function focusOverlayEntry(id, respectOpeningIntent = false) {
    const intent = respectOpeningIntent ? window.__fcOverlayOpenIntent : null;
    if (respectOpeningIntent) window.__fcOverlayOpenIntent = null;
    if (intent?.moved) return false;
    const target = document.getElementById(id);
    if (!(target instanceof HTMLElement) || !target.isConnected || target.hasAttribute('disabled')) return false;
    const guard = new AbortController();
    const modalHost = target.closest('fluent-dialog');
    const nativeDialog = () => target.closest('dialog') ?? modalHost?.shadowRoot?.querySelector('dialog');
    let inputOrigin = null;
    let moved = false;
    let entered = false;
    let placingFocus = false;
    let retryTimer = null;
    let expiryTimer = null;
    let shadowFrame = null;
    const watchedDialogs = new WeakSet();
    const watchedRoots = new WeakSet();
    const recordInput = () => { inputOrigin = document.activeElement; };
    document.addEventListener('keydown', recordInput, { capture: true, signal: guard.signal });
    document.addEventListener('pointerdown', recordInput, { capture: true, signal: guard.signal });
    document.addEventListener('focusin', (event) => {
        if (placingFocus) return;
        const dialog = nativeDialog();
        // Native showModal autofocus is part of opening, not an operator focus
        // move after plain typing on the still-focused opener.
        if (!entered && dialog instanceof HTMLDialogElement && dialog.open
            && event.composedPath().includes(dialog)) {
            inputOrigin = null;
            return;
        }
        if (inputOrigin && document.activeElement !== inputOrigin) {
            moved = true;
            guard.abort();
        }
    }, { capture: true, signal: guard.signal });
    const focus = () => {
        if (guard.signal.aborted || moved || !target.isConnected || document.getElementById(id) !== target) return false;
        const dialog = nativeDialog();
        if (dialog instanceof HTMLDialogElement && !dialog.open) return false;
        placingFocus = true;
        try { return focusTarget(target); }
        finally { placingFocus = false; }
    };
    const enter = () => {
        if (entered || guard.signal.aborted) return;
        entered = true;
        inputOrigin = null;
        clearTimeout(expiryTimer);
        focus();
        retryTimer = setTimeout(() => {
            focus();
            guard.abort();
        }, 150);
    };
    const observer = new MutationObserver(() => checkReady());
    const checkReady = () => {
        if (guard.signal.aborted) return;
        if (!target.isConnected || document.getElementById(id) !== target) {
            guard.abort();
            return;
        }
        const shadow = modalHost?.shadowRoot;
        if (modalHost && !shadow && shadowFrame === null) {
            // attachShadow itself emits no document mutation. Check only until
            // the root exists; native-open observation then owns readiness.
            shadowFrame = requestAnimationFrame(() => {
                shadowFrame = null;
                checkReady();
            });
        }
        if (shadow && !watchedRoots.has(shadow)) {
            watchedRoots.add(shadow);
            observer.observe(shadow, { childList: true, subtree: true });
        }
        const dialog = nativeDialog();
        if (dialog instanceof HTMLDialogElement) {
            if (!watchedDialogs.has(dialog)) {
                watchedDialogs.add(dialog);
                observer.observe(dialog, { attributes: true, attributeFilter: ['open'] });
                dialog.addEventListener('close', () => guard.abort(), { once: true, signal: guard.signal });
            }
            if (!dialog.open) {
                if (entered) guard.abort();
                return;
            }
        } else if (modalHost) {
            return;
        }
        enter();
    };
    guard.signal.addEventListener('abort', () => {
        observer.disconnect();
        clearTimeout(retryTimer);
        clearTimeout(expiryTimer);
        if (shadowFrame !== null) cancelAnimationFrame(shadowFrame);
    }, { once: true });
    observer.observe(document.body, { childList: true, subtree: true });
    modalHost?.addEventListener('toggle', checkReady, { signal: guard.signal });
    if (modalHost && !modalHost.shadowRoot && !customElements.get(modalHost.localName)) {
        // Definition/upgrade is asynchronous. Release the callback's target
        // reference when the request expires or loses focus ownership.
        const readiness = { check: checkReady };
        customElements.whenDefined(modalHost.localName).then(() => readiness.check?.());
        guard.signal.addEventListener('abort', () => { readiness.check = null; }, { once: true });
    }
    // Readiness is event-driven, not a render-lifecycle await or a longer sleep.
    // A modal that never opens releases its listeners with the existing reservation window.
    expiryTimer = setTimeout(() => guard.abort(), modalReservationRecoveryMs);
    checkReady();
    return document.activeElement === target || target.contains(document.activeElement);
}

export function preserveRouteFocusAfterOverlay(openedRoute) {
    const openedPath = new URL(openedRoute, document.baseURI).pathname;
    const reservation = window.__fcModalReservation;
    const moved = reservation?.moved || window.__fcOverlayOpenIntent?.moved;
    const origin = window.__fcOverlayOrigin;
    window.__fcOverlayOrigin = null;
    window.__fcOverlayOpenIntent = null;
    window.__fcModalReservation = null;
    // The route may have been confirmed while the modal made its heading inert.
    // Recover that one lost focus after dismissal. Once the heading is reached,
    // a later Tab or direct focus on the trigger belongs to the operator.
    const destination = window.location.href;
    if (window.location.pathname === openedPath || moved) return;
    const recover = () => {
        if (window.location.href !== destination || window.__fcModalReservation
            || window.__fcOverlayOpenIntent || hasOpenModal()) return;
        const active = document.activeElement;
        if (active !== document.body && active !== origin && !origin?.contains(active)) return;
        const heading = document.querySelector('#fc-main-content h1, main h1');
        if (heading instanceof HTMLElement && !document.querySelector('[data-fc-route-authorizing="true"]')) {
            if (!heading.hasAttribute('tabindex')) heading.setAttribute('tabindex', '-1');
            heading.focus({ preventScroll: true });
        }
    };
    const host = reservation?.paletteHost
        ?? document.querySelector('[data-testid="fc-palette-root"]')?.closest('fluent-dialog');
    const dialog = host?.shadowRoot?.querySelector('dialog[open]');
    if (!dialog?.isConnected) {
        recover();
        return;
    }

    // Blazor can also dispose before the native close or remove the whole host.
    // Wait only for this dialog, never a later opening.
    const pending = watchRouteDismissal(document);
    const observer = new MutationObserver(() => {
        if (dialog.isConnected && dialog.open && window.location.href === destination) return;
        pending.abort();
        recover();
    });
    observer.observe(dialog, { attributes: true, attributeFilter: ['open'] });
    observer.observe(document.body, { childList: true, subtree: true });
    pending.signal.addEventListener('abort', () => observer.disconnect());
}

function watchRouteDismissal(root) {
    const pending = new AbortController();
    const stop = () => pending.abort();
    const options = { capture: true, signal: pending.signal };
    root.addEventListener('keydown', event => {
        if (event.repeat || ['Shift', 'Control', 'Alt', 'Meta', 'AltGraph'].includes(event.key)) return;
        stop();
    }, options);
    root.addEventListener('pointerdown', stop, options);
    const timeout = setTimeout(stop, modalReservationRecoveryMs);
    pending.signal.addEventListener('abort', () => clearTimeout(timeout));
    return pending;
}

// A native popover/dialog restores its opener synchronously during close.
// Make only that opener unavailable for the close task, even if close throws.
function skipNativeReturn(opener) {
    if (!(opener instanceof HTMLElement) || opener.inert) return;
    opener.inert = true;
    setTimeout(() => { opener.inert = false; }, 0);
}

// Fluent closes the popover on change, before Blazor receives the selection.
// Escape and reselecting the current URL retain the usual focus return.
export function suppressNavigationMenuReturn(event) {
    const item = event.target;
    if (!(item instanceof HTMLElement) || !item.matches('fluent-menu-item[data-href]:not([disabled])')
        || !item.closest('[data-testid="fc-navigation-rail"]')) return;
    const href = item.dataset.href;
    if (!href || !URL.canParse(href, document.baseURI) || new URL(href, document.baseURI).href === location.href) return;
    skipNativeReturn(item.closest('fluent-menu')?.querySelector('fluent-menu-button'));
}

export function suppressDrawerFocusReturn(navigation) {
    const drawer = navigation?.closest('fluent-drawer');
    if (!drawer?.shadowRoot?.querySelector('dialog[open]')) return;
    // HideAsync crosses an interop boundary. Only suppress the actual route
    // close, leaving the toggle available if Escape or another input wins.
    const pending = watchRouteDismissal(drawer);
    drawer.addEventListener('beforetoggle', event => {
        if (event.target !== drawer || event.detail?.newState !== 'closed') return;
        pending.abort();
        drawer.previousActiveElement = null;
        skipNativeReturn(drawer.parentElement?.querySelector('[data-testid="fc-hamburger-toggle"]'));
    }, { capture: true, signal: pending.signal });
}

export function focusRouteHeading(routeKey, routeFocusOwner, preservePaletteFocus = false, ownedActivation = false, canonicalAlias = false) {
    const path = normalizePath(new URL(routeKey, document.baseURI).pathname);
    if (pendingTabFocus && pendingTabFocus.path !== path) {
        pendingTabFocus = null;
    }
    routeFocusGuardController?.abort();
    routeFocusGuardController = new AbortController();
    const focusGuard = routeFocusGuardController;
    routeHeadingObserver?.disconnect();
    clearTimeout(routeFocusTimer);
    pendingRoutePath = routeKey;
    let confirmedHeading = null;
    let confirmedText = null;
    let deniedReported = false;
    let allowRouteFocusRestore = false;
    const stopRouteFocusRestore = () => { allowRouteFocusRestore = false; };
    document.addEventListener('pointerdown', stopRouteFocusRestore, { capture: true, once: true, signal: focusGuard.signal });
    document.addEventListener('keydown', stopRouteFocusRestore, { capture: true, once: true, signal: focusGuard.signal });
    // Restoration only recovers focus dropped by the navigation itself; once the guard window
    // closes, a later deliberate move to the page body must not be pulled back to the heading.
    setTimeout(() => {
        focusGuard.abort();
        allowRouteFocusRestore = false;
    }, 3000);

    const confirm = () => {
        if (pendingRoutePath !== routeKey || normalizePath(window.location.pathname) !== path) {
            return false;
        }
        if (canonicalAlias) {
            // Manifest-declared aliases confirm only their canonical child.
            return false;
        }
        // AuthorizeRouteView can leave the outgoing heading mounted while the
        // destination is pending. A reused routed component, however, keeps
        // the same heading element after its route parameter changes.
        if (document.querySelector('[data-fc-route-authorizing="true"]')) {
            lastFocusedRoute = null;
            return false;
        }
        if (document.querySelector('[data-fc-route-unavailable="true"]')) {
            return true;
        }
        const routeContainers = Array.from(document.querySelectorAll('[data-fc-route-content]'));
        const routeContainer = routeContainers.find((candidate) => candidate.getAttribute('data-fc-route-content') === routeKey);
        if (routeContainers.length && !routeContainer) {
            return false;
        }
        const denied = routeContainer?.querySelector('[data-fc-route-denied="true"]');
        if (denied) {
            const deniedHeading = denied.querySelector('h1');
            if (!(deniedHeading instanceof HTMLElement)) {
                return false;
            }
            if (!ownedActivation && (lastFocusedRoute !== routeKey || lastFocusedHeading !== deniedHeading)) {
                if (!deniedHeading.hasAttribute('tabindex')) {
                    deniedHeading.setAttribute('tabindex', '-1');
                }
                deniedHeading.focus({ preventScroll: true });
                lastFocusedRoute = routeKey;
                lastFocusedHeading = deniedHeading;
            }
            if (!deniedReported) {
                deniedReported = true;
                routeFocusOwner.invokeMethodAsync('ReportRouteHeadingDenied', routeKey).catch(() => {});
            }
            clearTimeout(routeFocusTimer);
            return true;
        }
        const headings = Array.from((routeContainer ?? document).querySelectorAll('#fc-main-content h1, main h1, h1'))
            .filter((candidate) => candidate instanceof HTMLElement && candidate.isConnected);
        if (headings.length !== 1) {
            return false;
        }
        const heading = headings[0];
        const label = heading.textContent?.trim();
        if (!label) {
            return false;
        }
        const active = document.activeElement;
        const tabRoot = Array.from((routeContainer ?? document).querySelectorAll('[data-fc-module-route]'))
            .find((root) => {
                const modulePath = root.getAttribute('data-fc-module-route')?.replace(/\/$/, '');
                return modulePath && (path === modulePath || path.startsWith(`${modulePath}/`));
            });
        const selectedTab = tabRoot?.querySelector('fluent-tab[aria-selected="true"]');
        const tabMatchesRoute = selectedTab instanceof HTMLElement
            && (path.toLowerCase().endsWith(`/${selectedTab.id.toLowerCase()}`)
                || path.toLowerCase() === tabRoot.getAttribute('data-fc-module-route')?.toLowerCase());
        if (tabRoot && !tabMatchesRoute) {
            // Reused workspace headings can render before the incoming tab state.
            // Wait for the selected panel before acknowledging the route.
            return false;
        }
        if (pendingTabFocus?.path === path && selectedTab?.id !== pendingTabFocus.tabId) {
            return false;
        }
        if (confirmedHeading === heading && confirmedText === label) {
            if (allowRouteFocusRestore && (document.activeElement === document.body
                || !(document.activeElement instanceof HTMLElement)
                || !document.activeElement.isConnected)) {
                heading.focus({ preventScroll: true });
            }
            return true;
        }
        let tabRetainsFocus = tabMatchesRoute && active instanceof HTMLElement
            && active.closest('[data-fc-module-tab="true"]') !== null;
        const palette = preservePaletteFocus ? document.querySelector('[data-testid="fc-palette-root"]') : null;
        if (palette instanceof HTMLElement && palette.isConnected) {
            if (!palette.contains(active)) {
                const search = palette.querySelector('[data-testid="fc-palette-search"]');
                if (search instanceof HTMLElement) {
                    search.focus({ preventScroll: true });
                }
            }
            tabRetainsFocus = true;
        }
        if (pendingTabFocus?.path === path && selectedTab instanceof HTMLElement
            && selectedTab.id === pendingTabFocus.tabId) {
            selectedTab.focus({ preventScroll: true });
            tabRetainsFocus = true;
            pendingTabFocus = null;
        }
        // Preserve focus for in-page filters, but honor explicit shell navigation
        // when it clears a query and reuses the same heading.
        const samePageQueryUpdate = !ownedActivation && lastFocusedRoute !== null
            && normalizePath(new URL(lastFocusedRoute, document.baseURI).pathname) === path
            && lastFocusedHeading === heading;
        const replacementOnConfirmedRoute = lastFocusedRoute === routeKey && lastFocusedHeading !== heading;
        const canFocusReplacement = !replacementOnConfirmedRoute || active === document.body
            || !(active instanceof HTMLElement) || !active.isConnected
            || (active === lastFocusedHeading && !lastFocusedHeading?.isConnected);
        if (!tabRetainsFocus && !samePageQueryUpdate && canFocusReplacement
            && (lastFocusedRoute !== routeKey || lastFocusedHeading !== heading)) {
            if (!heading.hasAttribute('tabindex')) {
                heading.setAttribute('tabindex', '-1');
            }
            // Cancel incoming inline-form smooth scrolls before confirming the focused route.
            heading.scrollIntoView({ block: 'start', behavior: 'instant' });
            heading.focus({ preventScroll: true });
            allowRouteFocusRestore = true;
        }
        lastFocusedRoute = routeKey;
        lastFocusedHeading = heading;
        confirmedHeading = heading;
        confirmedText = label;
        clearTimeout(routeFocusTimer);
        routeFocusOwner.invokeMethodAsync('ConfirmRouteHeading', routeKey)
            .catch(() => {});
        return true;
    };

    const alreadyConfirmed = confirm();
    if (document.querySelector('[data-fc-route-unavailable="true"]')) {
        return;
    }
    routeHeadingObserver = new MutationObserver(confirm);
    routeHeadingObserver.observe(document.body, { attributes: true, childList: true, characterData: true, subtree: true });
    if (alreadyConfirmed) {
        return;
    }
    const authorizationDeadline = Date.now() + 30000;
    const expire = () => {
        if (confirm() || pendingRoutePath !== routeKey) {
            return;
        }
        if (document.querySelector('[data-fc-route-authorizing="true"]') && Date.now() < authorizationDeadline) {
            routeFocusTimer = setTimeout(expire, 5000);
            return;
        }
        routeHeadingObserver?.disconnect();
        routeHeadingObserver = null;
        pendingTabFocus = null;
        routeFocusOwner.invokeMethodAsync('ReportRouteHeadingMissing', routeKey)
            .catch(() => {});
    };
    routeFocusTimer = setTimeout(expire, 5000);
}

function runAfterDismiss(callback) {
    // Pass-5 P11 — wrap the callback so a synchronous throw does not escape to window.onerror
    // (which in Blazor Server triggers a circuit disconnect).
    const safe = () => {
        try {
            callback();
        } catch (e) {
            // eslint-disable-next-line no-console
            console.error("[FcFocus]", e);
        }
    };

    if (typeof requestAnimationFrame === "function") {
        requestAnimationFrame(safe);
        return;
    }

    setTimeout(safe, 0);
}

export function focusBodyIfNeeded() {
    runAfterDismiss(() => {
        const active = document.activeElement;
        if (
            !active ||
            active === document.body ||
            !(active instanceof HTMLElement) ||
            !active.isConnected
        ) {
            if (document.body && typeof document.body.focus === "function") {
                // Pass-5 P10 — <body> is not focusable unless it carries a tabindex.
                // Set tabindex="-1" so programmatic .focus() lands on body; no visual change,
                // no tab-order change. Leave the attribute in place — removing it synchronously
                // after focus would immediately blur the element.
                if (!document.body.hasAttribute("tabindex")) {
                    document.body.setAttribute("tabindex", "-1");
                }

                document.body.focus({ preventScroll: true });
            }
        }
    });
}
