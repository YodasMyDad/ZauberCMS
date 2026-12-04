const el = document.body;
const computedBodyStyle = getComputedStyle(el);
const originalProps = { overflow: computedBodyStyle.overflow, paddingRight: computedBodyStyle.paddingRight };
const getScrollBarWidth = () => {
    let el = document.createElement("div");
    el.style.cssText = "overflow:scroll; visibility:hidden; position:absolute;";
    document.body.appendChild(el);
    let width = el.offsetWidth - el.clientWidth;
    el.remove();
    return width;
}
const isScrollbarPresent = () => {
    const beforeScrollbarHidden = document.body.clientWidth;
    const overflowState = document.body?.style.overflow;
    document.body.style.overflow = 'hidden';
    const afterScrollbarHidden = document.body.clientWidth;
    document.body.style.overflow = overflowState;
    return beforeScrollbarHidden !== afterScrollbarHidden;
};

export function setBodyStyle() {
    if (isScrollbarPresent()) {
        el.style.paddingRight = `${getScrollBarWidth()}px`;
    }
    
    el.style.overflow = 'hidden';
}

export function removeBodyStyle() {
    el.style.overflow = originalProps.overflow || 'auto';
    el.style.paddingRight = originalProps.paddingRight;
}

// ZauberCMS (Roadmap D154, ZA-128): keyboard and focus for the panels. When a panel opens, the focus moves to it (a
// dialog named by its title) and Tab stays inside the top panel; Escape closes the top panel as its close button
// does; when it closes, the focus goes back to what opened it (or to the panel below when that is gone).
const openers = new Map();
const panels = new Map();
// The panels .NET has said are opening that are not drawn yet, and what watches the page for them (ZA-740)
const arriving = new Set();
let arrivals = null;
const focusableSelector = 'a[href], area[href], button:not([disabled]), input:not([disabled]):not([type="hidden"]), ' +
    'select:not([disabled]), textarea:not([disabled]), iframe, [contenteditable="true"], [tabindex]:not([tabindex="-1"])';

function allPanels() {
    return Array.from(document.querySelectorAll('[data-zauber-panel]:not([data-zauber-panel-closing])'));
}

function isTopPanel(dialog) {
    const all = allPanels();
    return all.length > 0 && all[all.length - 1] === dialog;
}

function isVisible(element) {
    return element.getClientRects().length > 0 && getComputedStyle(element).visibility !== 'hidden';
}

function focusables(dialog) {
    return Array.from(dialog.querySelectorAll(focusableSelector))
        .filter(element => element.tabIndex >= 0 && !element.closest('[inert], [aria-hidden="true"]') && isVisible(element));
}

// Escape belongs to the control first: an open drop-down, date picker or menu closes (Radzen moves its popups to the
// body, so any open one counts); a code or rich-text editor keeps it (TinyMCE, Monaco, CodeMirror, Radzen's HTML
// editor, ZauberCMS's own rich text, anything editable: ZA-314)
function escapeIsTheControls(target) {
    if (!(target instanceof Element)) {
        return false;
    }

    // A field being typed in keeps Escape too: nothing tells the panel whether it holds unsaved typing, and Escape
    // would drop it without a question (ZA-317). A read-only field cannot be typed in, so Escape still closes a
    // read-only panel (ZA-1509). Tab to a button, or use the close button, to close from an editable field
    if (target.matches('textarea:not([readonly]), select, input:not([readonly]):not([type="checkbox"]):not([type="radio"]):not([type="button"])' +
        ':not([type="submit"]):not([type="reset"]):not([type="range"]):not([type="color"]):not([type="file"])')) {
        return true;
    }

    const opensPopup = target.getAttribute('role') === 'combobox' || target.hasAttribute('aria-haspopup');
    if ((opensPopup && target.getAttribute('aria-expanded') === 'true') ||
        target.closest('.monaco-editor, .tox, .CodeMirror, .rz-html-editor, .zauber-rte, [contenteditable="true"]')) {
        return true;
    }

    // A dialog opened over the panels (a confirm, Close all's question: UI redesign R4.4) has Escape for itself: it
    // answers Cancel or Stay, and the panel under it stays as it is
    if (Array.from(document.querySelectorAll('.rz-dialog-wrapper')).some(isVisible)) {
        return true;
    }

    // A popup Radzen is closing (rz-close, while it fades) is not open any more
    return Array.from(document.querySelectorAll('.rz-popup, .rz-dropdown-panel'))
        .some(popup => !popup.classList.contains('rz-close') && isVisible(popup));
}

function letGo(panel) {
    panel.dialog.removeEventListener('keydown', panel.onKeyDown);
    panel.stopKeepingFocus();
    panel.stopHoldingFocus?.();
}

export function forgetPanels() {
    for (const panel of panels.values()) {
        letGo(panel);
    }

    panels.clear();
    openers.clear();
    arriving.clear();
    stopWatching();
}

// A panel opened from a menu (a tree's context menu, a nav group's "…" menu) belongs to what opened the menu: the
// menu's own item is gone when the panel closes
const menus = '.rz-popup, .rz-context-menu, [role="menu"]';
const outsideMenus = el => el instanceof Element && el !== document.body && el !== document.documentElement &&
    !el.closest(menus) ? el : null;
// This script is loaded as the layout first renders: a focus taken before it came (a row's "…" on a fresh page)
// counts too (ZA-738)
let lastFocusOutsideMenus = outsideMenus(document.activeElement);
document.addEventListener('focusin', e => {
    fellFromMenu = false;
    if (e.target instanceof Element && !e.target.closest(menus)) {
        lastFocusOutsideMenus = e.target;
    }
}, true);

// The menu closed as its item ran, before the panel opened: the focus fell from it to the page (ZA-722). The panel is
// still what opened the menu's
let fellFromMenu = false;
document.addEventListener('focusout', e => {
    fellFromMenu = e.target instanceof Element && !!e.target.closest(menus) && !e.relatedTarget;
}, true);

export function rememberOpener(id) {
    let active = document.activeElement;
    const lost = !active || active === document.body || active === document.documentElement;
    if ((active instanceof Element && active.closest(menus)) || (lost && fellFromMenu)) {
        // The menu's button, still open, when the focus was in the menu before this script came (ZA-738)
        active = lastFocusOutsideMenus ?? document.querySelector('[aria-haspopup="menu"][aria-expanded="true"]');
    }

    openers.set(id, active && active !== document.body ? active : null);
    takeWhenDrawn(id);
}

// The panel's keys and focus work from the moment it is in the page (ZA-740). .NET says a panel is opening
// (rememberOpener) before it draws it, but hands the panel over (panelOpened) only a round trip after it is drawn: an
// Escape in between was lost and the focus stayed on the page. The panel is taken as soon as it is drawn, with what
// it says of itself (data-zauber-panel-escape, data-zauber-panel-trap); an Escape before .NET has handed it over
// closes it once it has.
function dialogOf(id) {
    return document.querySelector(`[data-zauber-panel="${CSS.escape(id)}"]`);
}

function takeWhenDrawn(id) {
    const dialog = dialogOf(id);
    if (dialog) {
        take(id, dialog);
        return;
    }

    arriving.add(id);
    document.documentElement.setAttribute('data-zauber-panel-arriving', '');
    if (!arrivals) {
        arrivals = new MutationObserver(() => {
            for (const waiting of Array.from(arriving)) {
                const drawn = dialogOf(waiting);
                if (drawn) {
                    take(waiting, drawn);
                }
            }
        });
        arrivals.observe(document.body, { childList: true, subtree: true });
    }
}

function stopWatching(id) {
    if (id !== undefined) {
        arriving.delete(id);
    }

    if (arriving.size === 0) {
        document.documentElement.removeAttribute('data-zauber-panel-arriving');
        if (arrivals) {
            arrivals.disconnect();
            arrivals = null;
        }
    }
}

function closeFromEscape(panel) {
    if (panel.instance) {
        panel.instance.invokeMethodAsync('CloseFromEscapeAsync').catch(() => { });
    } else {
        // Not handed over yet: it closes once it is
        panel.closeWhenHandedOver = true;
    }
}

// The panel's content changes under the focus (a chooser answered and replaced by the editor in the same panel, a
// list re-rendered): the element that had it is removed and the focus falls to the page, out of the panel, until
// the next Tab (ZA-360). The focus then goes to the panel itself, which a screen reader names by its title, and the
// panel's content may move it on (the content editor gives it to its name). Only for the top panel, and only when
// the focus was in it: a click elsewhere or another window keeps its own.
function keepFocusIn(dialog) {
    let hadFocus = dialog.contains(document.activeElement);
    const onFocusIn = () => { hadFocus = true; };
    const onFocusOut = e => {
        if (e.relatedTarget instanceof Node && !dialog.contains(e.relatedTarget)) {
            hadFocus = false;
        }
    };
    const observer = new MutationObserver(() => {
        const active = document.activeElement;
        if (hadFocus && (!active || active === document.body) && dialog.isConnected && isTopPanel(dialog)) {
            dialog.focus({ preventScroll: true });
        }
    });

    dialog.addEventListener('focusin', onFocusIn);
    dialog.addEventListener('focusout', onFocusOut);
    observer.observe(dialog, { childList: true, subtree: true });
    return () => {
        observer.disconnect();
        dialog.removeEventListener('focusin', onFocusIn);
        dialog.removeEventListener('focusout', onFocusOut);
    };
}

function take(id, dialog) {
    stopWatching(id);
    const taken = panels.get(id);
    if (taken) {
        return taken;
    }

    const closeOnEscape = dialog.hasAttribute('data-zauber-panel-escape');
    const trapFocus = dialog.hasAttribute('data-zauber-panel-trap');
    const panel = { dialog, trapFocus, instance: null, closeWhenHandedOver: false, stopHoldingFocus: null };
    panel.onKeyDown = e => {
        if (!isTopPanel(dialog)) {
            return;
        }

        if (e.key === 'Escape' && closeOnEscape) {
            if (e.defaultPrevented || escapeIsTheControls(e.target)) {
                return;
            }

            e.preventDefault();
            e.stopPropagation();
            closeFromEscape(panel);
        } else if (e.key === 'Tab' && trapFocus) {
            const items = focusables(dialog);
            if (items.length === 0) {
                e.preventDefault();
                dialog.focus({ preventScroll: true });
                return;
            }

            const first = items[0];
            const last = items[items.length - 1];
            const active = document.activeElement;
            if (e.shiftKey && (active === first || active === dialog || !dialog.contains(active))) {
                e.preventDefault();
                last.focus();
            } else if (!e.shiftKey && (active === last || !dialog.contains(active))) {
                e.preventDefault();
                first.focus();
            }
        }
    };

    dialog.addEventListener('keydown', panel.onKeyDown);
    panel.stopKeepingFocus = keepFocusIn(dialog);
    panels.set(id, panel);
    if (trapFocus) {
        panel.stopHoldingFocus = holdFocusUntilHandedOver(dialog);
        if (isTopPanel(dialog) && !dialog.contains(document.activeElement)) {
            dialog.focus({ preventScroll: true });
        }
    }

    return panel;
}

// The menu the panel was chosen from gives the focus back to its button as it closes (Radzen's
// restoreContextMenuFocus), after the panel has taken it. Until the panel is handed over, focus moved from it to the
// page comes back to it, so Escape and Tab are the panel's from the start (ZA-740)
function holdFocusUntilHandedOver(dialog) {
    const onFocusIn = e => {
        if (dialog.isConnected && isTopPanel(dialog) && e.target instanceof Element &&
            !e.target.closest('[data-zauber-panel], .rz-dialog-wrapper, .rz-popup, .rz-context-menu, .rz-notification')) {
            dialog.focus({ preventScroll: true });
        }
    };
    document.addEventListener('focusin', onFocusIn, true);
    return () => document.removeEventListener('focusin', onFocusIn, true);
}

// The panel has rendered and .NET hands it over, with what closes it (taken already as it was drawn, ZA-740)
export function panelOpened(id, dialog, instance) {
    if (!dialog) {
        return;
    }

    const panel = take(id, dialog);
    if (panel.instance) {
        return;
    }

    panel.instance = instance;
    panel.stopHoldingFocus?.();
    panel.stopHoldingFocus = null;
    if (panel.trapFocus && isTopPanel(dialog) && !dialog.contains(document.activeElement)) {
        dialog.focus({ preventScroll: true });
    }

    if (panel.closeWhenHandedOver) {
        panel.closeWhenHandedOver = false;
        closeFromEscape(panel);
    }
}

export function panelClosed(id) {
    stopWatching(id);
    const panel = panels.get(id);
    if (panel) {
        letGo(panel);
        panels.delete(id);
    }

    const opener = openers.get(id);
    openers.delete(id);
    const active = document.activeElement;
    const focusIsElsewhere = active && active !== document.body && active.isConnected
        && !(panel && panel.dialog.contains(active));
    if (focusIsElsewhere && allPanels().some(p => p.contains(active))) {
        // Already in the panel below (a click there closed this one)
        return;
    }

    // An opener rendered again while the panel was open (a tree rebuilt after a save) is found by its id (ZA-318)
    const target = opener && !opener.isConnected && opener.id ? document.getElementById(opener.id) : opener;
    if (target && target.isConnected && isVisible(target)) {
        target.focus({ preventScroll: true });
        return;
    }

    // An opener there but not shown, a tree row's "…" or "+" once the pointer has left the row (ZA-722): its tree
    // takes the focus, on its own active node (aria-activedescendant), as a keyboard user left it
    const tree = target && target.isConnected ? target.closest('[role="tree"]') : null;
    if (tree && isVisible(tree)) {
        tree.focus({ preventScroll: true });
        return;
    }

    const remaining = allPanels().filter(p => !panel || p !== panel.dialog);
    if (remaining.length > 0) {
        remaining[remaining.length - 1].focus({ preventScroll: true });
    }
}

// Waits for a closing panel's CSS animations to finish, returning immediately under prefers-reduced-motion: reduce
// (0ms) instead of a fixed 400ms delay (ZA-1362).
export function waitForCloseAnimation(id) {
    if (window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
        return Promise.resolve(true);
    }

    const dialog = dialogOf(id);
    const container = dialog?.closest('.bm-container');
    if (!container) {
        return Promise.resolve(true);
    }

    return new Promise(resolve => {
        let done = false;
        const finish = () => {
            if (!done) {
                done = true;
                resolve(true);
            }
        };

        requestAnimationFrame(() => {
            const animations = container.getAnimations
                ? container.getAnimations({ subtree: true }).filter(a => a.playState === 'running')
                : [];
            if (animations.length === 0) {
                finish();
                return;
            }

            const cap = setTimeout(finish, 350);
            Promise.allSettled(animations.map(a => a.finished)).then(() => {
                clearTimeout(cap);
                finish();
            });
        });
    });
}
