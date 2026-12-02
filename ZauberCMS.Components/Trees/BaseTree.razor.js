// ZauberCMS: a tree's script (BaseTree). The Menu key and Shift+F10 (Roadmap D155), and the mark on the row button
// pressed last, are admin-accessibility.js's, which is in the page from the first render (ZA-747).
const listeners = new WeakMap();

// Radzen's tree wraps an open node's children in <div class="rz-expander" role="presentation" aria-hidden="false">.
// A global ARIA attribute on a presentational element makes the browser keep it, so the tree has a child that is
// neither a group nor a tree item (axe: aria-required-children, ZA-311). aria-hidden="false" is the attribute's
// default and says nothing, so it is taken off; "true" (a closed node's children) stays. Radzen 13.4 renders the same.
const defaultAriaHidden = '.rz-expander[role="presentation"][aria-hidden="false"]';

function dropDefaultAriaHidden(element) {
    if (!(element instanceof Element)) {
        return;
    }

    if (element.matches(defaultAriaHidden)) {
        element.removeAttribute('aria-hidden');
    }

    element.querySelectorAll(defaultAriaHidden).forEach(expander => expander.removeAttribute('aria-hidden'));
}

// A picker's place that can't be chosen (ContentTree.Selectable, R3.16): its template marks the node's name with
// data-zauber-tree-off, and the row (Radzen's tree item) is aria-disabled, so a screen reader says it is unavailable.
// Radzen has no disabled tree item, and a template can't reach its row. The row holds its own label only: its children
// are in the expander beside it.
const offMark = '[data-zauber-tree-off]';
const row = '.rz-treenode-content';

function syncOffRow(element) {
    if (!(element instanceof Element) || !element.matches(row)) {
        return;
    }

    if (element.querySelector(offMark)) {
        element.setAttribute('aria-disabled', 'true');
    } else {
        element.removeAttribute('aria-disabled');
    }
}

function syncOff(element) {
    if (!(element instanceof Element)) {
        return;
    }

    syncOffRow(element.closest(row));
    element.querySelectorAll(row).forEach(syncOffRow);
}

function watchExpanders(host) {
    dropDefaultAriaHidden(host);
    syncOff(host);
    const observer = new MutationObserver(records => {
        // Only a picker's tree has greyed nodes: the others (the sidebar's) skip the work
        const picks = !!host.querySelector(offMark + ', ' + row + '[aria-disabled]');
        const seen = new Set();
        const sync = element => {
            if (picks && element instanceof Element && !seen.has(element)) {
                seen.add(element);
                syncOff(element);
            }
        };
        for (const record of records) {
            if (record.type === 'attributes') {
                if (record.attributeName === 'aria-hidden') {
                    dropDefaultAriaHidden(record.target);
                } else {
                    sync(record.target);
                }
            } else {
                record.addedNodes.forEach(dropDefaultAriaHidden);
                // A node drawn again: its mark may have come or gone with its content
                sync(record.target);
                record.addedNodes.forEach(sync);
            }
        }
    });
    observer.observe(host, {
        subtree: true, childList: true, attributes: true, attributeFilter: ['aria-hidden', 'data-zauber-tree-off']
    });
    return observer;
}

// ZA-318: the focus goes back to the tree when it was lost (it is on the page itself, or on an element that is gone):
// after a context-menu action, whose menu item and any confirm opened from it are gone, and after the tree was
// rebuilt (BaseTree gives it a new RadzenTree), when the focus was last in it. It never moves from anywhere else, so
// a side panel the action opened keeps it (D154).
let lastFocusedHost = null;
document.addEventListener('focusin', e => {
    // A side panel holding the focus itself while its content changes (ZA-360) is not a move away from its tree
    if (e.target instanceof Element && e.target.matches('[data-zauber-panel]')) {
        return;
    }

    lastFocusedHost = e.target instanceof Element ? e.target.closest('.zauber-tree') : null;
}, true);

function focusIsLost() {
    const active = document.activeElement;
    return !active || active === document.body || active === document.documentElement || !active.isConnected;
}

export function focusTreeIfLost(host, onlyIfItHadTheFocus) {
    if (!host) {
        return;
    }

    // Radzen's confirm closes after the action has gone on (its YES button keeps the focus until the dialog is taken
    // away), and the render that removes the menu or the old tree comes after the call: look again for a short while,
    // and stop as soon as the focus is somewhere that is not going away (ZA-318)
    const started = performance.now();
    const check = () => {
        if (!host.isConnected || (onlyIfItHadTheFocus && lastFocusedHost !== host)) {
            return;
        }

        // A tree in a side panel (a picker) that had the focus and was rebuilt: the panel holds it meanwhile (ZA-360)
        const heldByItsPanel = onlyIfItHadTheFocus && document.activeElement === host.closest('[data-zauber-panel]');
        if (focusIsLost() || heldByItsPanel) {
            const tree = host.querySelector('[role="tree"]');
            if (tree) {
                tree.focus({ preventScroll: true });
            }

            return;
        }

        const active = document.activeElement;
        const inClosingLayer = active instanceof Element &&
            active.closest('.rz-dialog-wrapper, .rz-dialog, .rz-context-menu, .rz-popup') !== null;
        if (inClosingLayer && performance.now() - started < 2000) {
            setTimeout(check, 50);
        }
    };
    setTimeout(check, 0);
}

// ZA-417: the tree scrolls to the node of the page shown, as far as needed, once it is drawn. The levels above it load
// one after another as Radzen opens them, so it looks again for a while; a newer request for the same tree wins. The
// node is found by its item's id, which the content, media and standard templates put on it (data-zauber-tree-item).
const scrolls = new WeakMap();

function nodeOf(host, id) {
    const marker = host.querySelector(`[data-zauber-tree-item="${CSS.escape(id)}"]`);
    return marker && (marker.closest('[role="treeitem"]') || marker);
}

export function scrollToItem(host, id) {
    if (!host || !id) {
        return;
    }

    const request = {};
    scrolls.set(host, request);
    const started = performance.now();
    const look = () => {
        if (scrolls.get(host) !== request || !host.isConnected) {
            return;
        }

        const node = nodeOf(host, id);
        if (node) {
            scrolls.delete(host);
            node.scrollIntoView({ block: 'nearest', inline: 'nearest' });
            return;
        }

        if (performance.now() - started < 5000) {
            setTimeout(look, 50);
        }
    };
    look();
}

// ZA-417: a tree drawn again after a "Show previous" page keeps the node that was first shown where it was on the
// screen, as the page above it grows; the new tree's script places it once that node is drawn again.
const places = new WeakMap();

function scrollerOf(element) {
    for (let e = element.parentElement; e; e = e.parentElement) {
        const overflow = getComputedStyle(e).overflowY;
        if ((overflow === 'auto' || overflow === 'scroll') && e.scrollHeight > e.clientHeight) {
            return e;
        }
    }

    return document.scrollingElement;
}

function topOf(scroller) {
    return scroller === document.scrollingElement ? 0 : scroller.getBoundingClientRect().top;
}

export function rememberPlace(host, id) {
    const node = host && id ? nodeOf(host, id) : null;
    if (!node) {
        places.delete(host);
        return;
    }

    const scroller = scrollerOf(node);
    places.set(host, { id, scroller, offset: node.getBoundingClientRect().top - topOf(scroller) });
}

export function restorePlace(host) {
    const place = host ? places.get(host) : null;
    places.delete(host);
    if (!place) {
        return;
    }

    const started = performance.now();
    let found = 0;
    const look = () => {
        if (!host.isConnected || !place.scroller.isConnected) {
            return;
        }

        const node = nodeOf(host, place.id);
        if (node) {
            place.scroller.scrollTop += node.getBoundingClientRect().top - topOf(place.scroller) - place.offset;
            found = found || performance.now();
        }

        // The levels above it may still be opening: it is kept in place for a moment
        const now = performance.now();
        if (found ? now - found < 600 : now - started < 3000) {
            setTimeout(look, 50);
        }
    };
    look();
}

// R2.6: a node's "…" or "+" opens its menu below the button, as the mock-ups draw it. The press reaches the server
// after the browser has handled it: the button pressed last in the tree is marked (admin-accessibility.js, ZA-747)
// and its corner read from there.
export function lastActionAnchor(host) {
    const button = host ? host.querySelector('[data-zauber-node-action][data-zauber-pressed]') : null;
    if (!button || !button.isConnected) {
        return null;
    }

    const rect = button.getBoundingClientRect();
    return { x: Math.round(rect.left), y: Math.round(rect.bottom) };
}

// Radzen's expanders, as the tree draws them (above)
export function attach(host) {
    if (!host || listeners.has(host)) {
        return;
    }

    listeners.set(host, { observer: watchExpanders(host) });
}

export function detach(host) {
    const registered = host && listeners.get(host);
    if (registered) {
        registered.observer.disconnect();
        listeners.delete(host);
    }
}
