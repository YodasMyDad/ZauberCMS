// ZauberCMS (Roadmap D224): where a page's "Actions" menu opens, and the focus after an action. Enter and Space press
// the button; the arrow keys down and up open the menu too, as a menu button's do (WAI-ARIA's menu button pattern),
// which admin-accessibility.js does from the first render (ZA-747: added here, they were lost until this script came).
// Radzen opens the menu where it is told, focuses its first item, and Escape gives the focus back to the button.

// Where the menu opens: below the button, whether it was clicked or pressed with a key (a key's click has no
// position, and Radzen would open the menu in the window's corner)
export function anchor(button) {
    if (!button || !button.isConnected) {
        return null;
    }

    const rect = button.getBoundingClientRect();
    return { x: Math.round(rect.left), y: Math.round(rect.bottom) };
}

// A settings list's row "…" menu (p20-c; ZA-1248): a step (space-1) under the button, its end on the button's end, as
// the mock-ups' row menus open. Given the row's wrapper, the button in it is the anchor (the wrapper's inline box ends
// above the button's). The menu is the action menu's least width (--rz-splitbutton-menu-min-width), which a row
// menu's items fit; Radzen keeps it in the window.
export function anchorEnd(element) {
    const button = element && element.isConnected
        ? (element.matches('button') ? element : element.querySelector('button'))
        : null;
    // None for a button that isn't shown (the table's at 768px and below, the stacked list's above): the caller asks the
    // other one
    if (!button || button.getClientRects().length === 0) {
        return null;
    }

    const rect = button.getBoundingClientRect();
    const root = getComputedStyle(document.documentElement);
    const rem = parseFloat(root.fontSize) || 16;
    const width = (parseFloat(root.getPropertyValue('--rz-splitbutton-menu-min-width')) || 15) * rem;
    const step = parseFloat(root.getPropertyValue('--zauber-space-1')) || 4;
    return { x: Math.round(rect.right - width), y: Math.round(rect.bottom + step) };
}

function lost() {
    const active = document.activeElement;
    return !active || active === document.body;
}

function focusButton(button) {
    const target = button && button.isConnected ? button : document.querySelector('[data-zauber-actions]');
    if (target && lost()) {
        target.focus();
    }
}

// After an action, the focus goes back to the button when it fell to the page, so a keyboard user carries on from
// where they were: a confirm closes after the action has its answer (Radzen's dialog animates out), and an action
// that reloads the part of the page that held the button renders a new one. So the focus is looked at again for a
// moment; once it is anywhere but the page (a panel the action opened, the user's next Tab) it is left alone.
export function focusIfLost(button) {
    for (const delay of [0, 50, 200, 500]) {
        setTimeout(() => focusButton(button), delay);
    }
}
