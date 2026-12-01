// ZauberCMS (Roadmap D155): the Menu key or Shift+F10 opens the focused tree node's context menu, as a right-click
// does. Radzen keeps the focus on the tree and points aria-activedescendant at the focused node; the node's own
// contextmenu handler (Radzen's ItemContextMenu, which opens ZauberCMS's menus) is reached by giving it the event.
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

function watchExpanders(host) {
    dropDefaultAriaHidden(host);
    const observer = new MutationObserver(records => {
        for (const record of records) {
            if (record.type === 'attributes') {
                dropDefaultAriaHidden(record.target);
            } else {
                record.addedNodes.forEach(dropDefaultAriaHidden);
            }
        }
    });
    observer.observe(host, { subtree: true, childList: true, attributes: true, attributeFilter: ['aria-hidden'] });
    return observer;
}

function openForFocusedNode(tree) {
    const id = tree.getAttribute('aria-activedescendant');
    const node = (id && document.getElementById(id)) || tree.querySelector('.rz-treenode-content.rz-state-focused');
    if (!node || !tree.contains(node)) {
        return false;
    }

    const rect = node.getBoundingClientRect();
    node.dispatchEvent(new MouseEvent('contextmenu', {
        bubbles: true,
        cancelable: true,
        view: window,
        clientX: Math.round(rect.left + Math.min(24, rect.width / 2)),
        clientY: Math.round(rect.bottom)
    }));
    return true;
}

function isTree(element) {
    return element instanceof Element && element.getAttribute('role') === 'tree';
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
// after the browser has handled it, so the button pressed last is kept here and its corner read from there.
const pressed = new WeakMap();

export function lastActionAnchor(host) {
    const button = host ? pressed.get(host) : null;
    if (!button || !button.isConnected) {
        return null;
    }

    const rect = button.getBoundingClientRect();
    return { x: Math.round(rect.left), y: Math.round(rect.bottom) };
}

export function attach(host) {
    if (!host || listeners.has(host)) {
        return;
    }

    const press = e => {
        const button = e.target instanceof Element ? e.target.closest('[data-zauber-node-action]') : null;
        if (button && host.contains(button)) {
            pressed.set(host, button);
        }
    };

    let openedByKeyAt = 0;
    const keydown = e => {
        if (e.key === 'ContextMenu' || (e.key === 'F10' && e.shiftKey)) {
            if (isTree(e.target) && host.contains(e.target) && openForFocusedNode(e.target)) {
                e.preventDefault();
                openedByKeyAt = performance.now();
            }
        }
    };
    // The browser's own event for those keys arrives on the tree itself, the focused element, not on a node:
    // open the node's menu once, and never the browser's. A right-click on the tree's empty space is the mouse's
    // (button 2): it is left alone
    const contextmenu = e => {
        if (e.button !== 2 && isTree(e.target) && host.contains(e.target)) {
            e.preventDefault();
            if (performance.now() - openedByKeyAt > 1000) {
                openForFocusedNode(e.target);
            }
        }
    };

    host.addEventListener('keydown', keydown);
    host.addEventListener('contextmenu', contextmenu);
    host.addEventListener('click', press, true);
    listeners.set(host, { keydown, contextmenu, press, observer: watchExpanders(host) });
}

export function detach(host) {
    const registered = host && listeners.get(host);
    if (registered) {
        host.removeEventListener('keydown', registered.keydown);
        host.removeEventListener('contextmenu', registered.contextmenu);
        host.removeEventListener('click', registered.press, true);
        registered.observer.disconnect();
        listeners.delete(host);
    }
}
