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

export function attach(host) {
    if (!host || listeners.has(host)) {
        return;
    }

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
    listeners.set(host, { keydown, contextmenu, observer: watchExpanders(host) });
}

export function detach(host) {
    const registered = host && listeners.get(host);
    if (registered) {
        host.removeEventListener('keydown', registered.keydown);
        host.removeEventListener('contextmenu', registered.contextmenu);
        registered.observer.disconnect();
        listeners.delete(host);
    }
}
