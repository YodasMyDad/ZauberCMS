// ZauberCMS (Roadmap R3.6; UI-UX guide §6.8, §9): the keys of the page footer's ▾ menu by Save and publish, a menu
// button (WAI-ARIA APG's menu button pattern). Alt+Down on Save and publish or on the ▾, and Down or Up on the ▾, open
// it with its first or last item focused (the editor draws it); in the menu Down and Up move round it, Home and End go
// to its ends, Escape closes it and gives the focus back to the ▾, Tab closes it and moves on; a press outside it
// closes it. Enter and Space run an item, which is a button. The menu opens upward from the footer by its CSS
// (zauber-publish-menu: Umbraco's workspace action menu, placement top-end; RV-162).

import { keepFocus } from '../../Shared/AdminFooterActions.razor.js';

const groups = new WeakMap();

function menuOf(group) {
    return group.querySelector('[role="menu"]');
}

function itemsOf(group) {
    const menu = menuOf(group);
    return menu ? [...menu.querySelectorAll('[role="menuitem"]')] : [];
}

function toggleOf(group) {
    return group.querySelector('.zauber-publish-toggle');
}

function stopWatching(state) {
    if (state.outside) {
        document.removeEventListener('pointerdown', state.outside, true);
        state.outside = null;
    }
}

function close(group, state) {
    stopWatching(state);
    state.closedMenu = menuOf(group);
    state.dotNet.invokeMethodAsync('ClosePublishMenu').catch(() => { });
}

function onKey(group, state, e) {
    if (e.target.closest('[role="menu"]')) {
        const items = itemsOf(group);
        const at = items.indexOf(document.activeElement);
        switch (e.key) {
            case 'ArrowDown':
                e.preventDefault();
                items[(at + 1) % items.length]?.focus();
                break;
            case 'ArrowUp':
                e.preventDefault();
                items[(at - 1 + items.length) % items.length]?.focus();
                break;
            case 'Home':
                e.preventDefault();
                items[0]?.focus();
                break;
            case 'End':
                e.preventDefault();
                items[items.length - 1]?.focus();
                break;
            case 'Escape':
                e.preventDefault();
                e.stopPropagation();
                toggleOf(group)?.focus();
                close(group, state);
                break;
            case 'Tab':
                close(group, state);
                break;
        }

        return;
    }

    const onToggle = e.target.closest('.zauber-publish-toggle');
    const onMain = e.target.closest('.zauber-publish-main');
    if (!toggleOf(group) || (!onToggle && !onMain)) {
        return;
    }

    if (e.key === 'ArrowDown' && (e.altKey || onToggle)) {
        e.preventDefault();
        state.closedMenu = null;
        state.dotNet.invokeMethodAsync('OpenPublishMenu', false).catch(() => { });
    } else if (e.key === 'ArrowUp' && onToggle && !e.altKey) {
        e.preventDefault();
        state.closedMenu = null;
        state.dotNet.invokeMethodAsync('OpenPublishMenu', true).catch(() => { });
    } else if (e.key === 'Escape' && menuOf(group)) {
        e.preventDefault();
        e.stopPropagation();
        close(group, state);
    }
}

// The footer's group (Save and publish, the ▾ and its menu): its keys, once per element
export function init(group, dotNet) {
    listenForPreview();
    if (!group) {
        return;
    }

    const known = groups.get(group);
    if (known) {
        known.dotNet = dotNet;
        return;
    }

    const state = { dotNet, outside: null, closedMenu: null };
    groups.set(group, state);
    group.addEventListener('keydown', e => onKey(group, state, e));
}

// The menu is open: the focus on its first (or last) item, and a press outside it closes it
export function focusMenu(group, last) {
    const state = groups.get(group);
    const menu = group ? menuOf(group) : null;
    const items = menu ? [...menu.querySelectorAll('[role="menuitem"]')] : [];
    if (!state || !menu || menu === state.closedMenu || items.length === 0) {
        return;
    }

    state.closedMenu = null;
    (last ? items[items.length - 1] : items[0]).focus();
    if (!state.outside) {
        state.outside = e => {
            if (!menuOf(group) || !group.isConnected) {
                stopWatching(state);
            } else if (!group.contains(e.target)) {
                close(group, state);
            }
        };
        document.addEventListener('pointerdown', state.outside, true);
    }
}

// An item ran: the menu is closed, and the focus goes back to the ▾ (to Save and publish when the ▾ is gone)
export function focusToggle(group) {
    if (!group) {
        return;
    }

    const state = groups.get(group);
    if (state) {
        stopWatching(state);
    }

    (toggleOf(group) ?? group.querySelector('.zauber-publish-main'))?.focus();
}

// ---- Save and preview (Roadmap R3.12, RV-30, RV-156; UI-UX guide §7.3, §9; mock-ups workspace/c17-a, c17-e) ----
// The click opens the page's preview tab by its name (data-zauber-preview, "zauberpreview-{id}") at once, while the
// browser still counts it as the user's, so a popup blocker allows it; the editor saves, then points the tab at the
// preview (showPreview), or closes the empty tab it opened when the save is refused or fails (cancelPreview). A tab
// already showing the preview is kept. Ctrl Shift P (⌘ Shift P) presses the button, as Ctrl S presses Save, never
// under a side panel or a dialog (Firefox keeps the keys for a private window, so the button is the main route), and
// keeps the focus of the field it was pressed in as Ctrl S does (keepFocus, ZA-821, ZA-968). Its
// tooltip shows while the pointer is on it or on the tooltip, or the button has the keyboard's focus; Escape hides it.

let preview = null;
let previewListening = false;

function isTextField(element) {
    return element instanceof HTMLTextAreaElement ||
        (element instanceof HTMLInputElement && !['checkbox', 'radio', 'button', 'submit', 'reset', 'range', 'color',
            'file', 'hidden', 'image'].includes(element.type));
}

function previewButtonOf(target) {
    return target instanceof Element ? target.closest('[data-zauber-preview]') : null;
}

function isBusyOrDisabled(button) {
    return button.disabled || button.getAttribute('aria-disabled') === 'true';
}

function onPreviewClick(e) {
    const button = previewButtonOf(e.target);
    if (!button || isBusyOrDisabled(button)) {
        return;
    }

    const name = button.getAttribute('data-zauber-preview');
    let win = null;
    try {
        win = window.open('', name);
    } catch {
        win = null;
    }

    preview = { name, win };
    hideTip(button);
}

function onPreviewKey(e) {
    if (e.key === 'Escape') {
        document.querySelectorAll('.zauber-preview-tip.is-open').forEach(tip => tip.classList.remove('is-open'));
        return;
    }

    if (!(e.ctrlKey || e.metaKey) || !e.shiftKey || e.altKey || e.isComposing || typeof e.key !== 'string' ||
        e.key.toLowerCase() !== 'p') {
        return;
    }

    const button = [...document.querySelectorAll('.zauber-ws [data-zauber-preview]')].reverse().find(b => b.isConnected);
    if (!button) {
        return;
    }

    e.preventDefault();
    if (e.repeat || document.querySelector('[data-zauber-panel], .rz-dialog-wrapper') || isBusyOrDisabled(button)) {
        return;
    }

    // What is typed in the field that has the focus is sent first, as leaving it would; the save draws the fields
    // again, and the focus goes to the field in its place
    const active = document.activeElement;
    if (isTextField(active)) {
        active.dispatchEvent(new Event('change', { bubbles: true }));
        keepFocus(button.closest('.zauber-ws'), active);
    }

    button.click();
}

function tipOf(button) {
    const id = button.getAttribute('aria-describedby');
    return id ? document.getElementById(id) : null;
}

function showTip(button) {
    tipOf(button)?.classList.add('is-open');
}

function hideTip(button) {
    tipOf(button)?.classList.remove('is-open');
}

// The button and its tooltip are one place for the pointer (the tooltip can be hovered, WCAG 1.4.13)
function onPointer(e, over) {
    const action = e.target instanceof Element ? e.target.closest('.zauber-preview-action') : null;
    const button = action?.querySelector('[data-zauber-preview]');
    if (!button || (e.relatedTarget instanceof Node && action.contains(e.relatedTarget))) {
        return;
    }

    if (over) {
        showTip(button);
    } else {
        hideTip(button);
    }
}

function onFocus(e, focused) {
    const button = previewButtonOf(e.target);
    if (!button) {
        return;
    }

    if (focused && button.matches(':focus-visible')) {
        showTip(button);
    } else if (!focused) {
        hideTip(button);
    }
}

function listenForPreview() {
    if (previewListening) {
        return;
    }

    previewListening = true;
    document.addEventListener('click', onPreviewClick, true);
    document.addEventListener('keydown', onPreviewKey);
    document.addEventListener('pointerover', e => onPointer(e, true));
    document.addEventListener('pointerout', e => onPointer(e, false));
    document.addEventListener('focusin', e => onFocus(e, true));
    document.addEventListener('focusout', e => onFocus(e, false));
}

// The save worked: the tab the click opened shows the preview (another one by that name if the first was blocked)
export function showPreview(name, url) {
    const win = preview && preview.name === name ? preview.win : null;
    preview = null;
    if (win && !win.closed) {
        try {
            win.location.href = url;
            return;
        } catch {
            // Not ours to point any more: open it by its name below
        }
    }

    window.open(url, name);
}

// The save was refused or failed: the empty tab the click opened goes (a tab already showing the preview stays)
export function cancelPreview(name) {
    const win = preview && preview.name === name ? preview.win : null;
    preview = null;
    if (!win || win.closed) {
        return;
    }

    try {
        if (win.location.href === 'about:blank') {
            win.close();
        }
    } catch {
        // Another site's page: not ours to close
    }
}

// ---- A block panel's field (UI redesign R4.3, R4.14; blocklist/bl-13, bl-29) ----

const fieldControls = 'input:not([type="hidden"]):not([disabled]), select:not([disabled]), textarea:not([disabled]), ' +
    '[contenteditable="true"], button:not([disabled]), [href], [tabindex]:not([tabindex="-1"])';

function shown(element) {
    return element.getClientRects().length > 0 && getComputedStyle(element).visibility !== 'hidden';
}

// The focus on a property's first control, in the tab shown: the property marked data-zauber-property, or the shown
// tab's first property when none is given. A Block List's own field is its Add button (a count error, bl-29). Tried
// for a while: an editor may still be drawing its control (a rich text editor), and the tab may be just switched to
export function focusField(cards, propertyId, triesLeft = 20) {
    if (!(cards instanceof Element) || !cards.isConnected) {
        return;
    }

    const property = propertyId
        ? Array.from(cards.querySelectorAll(`[data-zauber-property="${CSS.escape(propertyId)}"]`)).find(shown)
        : Array.from(cards.querySelectorAll('[data-zauber-property]')).find(shown);
    const target = property && shown(property)
        ? property.querySelector('.block-list-add button:not([disabled])') ??
          Array.from(property.querySelectorAll(fieldControls)).find(shown)
        : null;
    if (target) {
        target.focus();
        return;
    }

    if (triesLeft > 0) {
        setTimeout(() => focusField(cards, propertyId, triesLeft - 1), 50);
    }
}

// Traps Tab / Shift+Tab inside the "Close all block panels?" dialog and returns focus to the top panel's close button
// when closed via Stay or Escape (ZA-1367).
export function trapCloseAllDialog(stay) {
    if (!(stay instanceof HTMLElement)) {
        return;
    }

    const dialog = stay.closest('.rz-dialog');
    const wrapper = dialog ? dialog.closest('.rz-dialog-wrapper') : null;
    if (!dialog || !wrapper) {
        return;
    }

    const isTop = () => {
        const wrappers = document.querySelectorAll('.rz-dialog-wrapper');
        return wrappers[wrappers.length - 1] === wrapper;
    };

    const focusables = () => Array.from(dialog.querySelectorAll(fieldControls)).filter(shown);

    const onKeyDown = e => {
        if (!dialog.isConnected || !isTop() || e.key !== 'Tab') {
            return;
        }

        const items = focusables();
        if (items.length === 0) {
            e.preventDefault();
            return;
        }

        const first = items[0];
        const last = items[items.length - 1];
        const active = document.activeElement;
        if (e.shiftKey && (active === first || !dialog.contains(active))) {
            e.preventDefault();
            e.stopPropagation();
            last.focus();
        } else if (!e.shiftKey && (active === last || !dialog.contains(active))) {
            e.preventDefault();
            e.stopPropagation();
            first.focus();
        }
    };

    const observer = new MutationObserver(() => {
        if (dialog.isConnected) {
            return;
        }

        observer.disconnect();
        document.removeEventListener('keydown', onKeyDown, true);

        const active = document.activeElement;
        if (!active || active === document.body || active === document.documentElement || !active.isConnected) {
            const panels = document.querySelectorAll('[data-zauber-panel]:not([data-zauber-panel-closing])');
            const topClose = panels.length > 0 ? panels[panels.length - 1].querySelector('.bm-close') : null;
            if (topClose && shown(topClose)) {
                topClose.focus({ preventScroll: true });
            }
        }
    });

    document.addEventListener('keydown', onKeyDown, true);
    observer.observe(document.body, { childList: true, subtree: true });
}
