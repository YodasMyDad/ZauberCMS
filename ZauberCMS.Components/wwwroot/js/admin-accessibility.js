// ZauberCMS admin (ZA-318, Docs/AdminUI.md "Accessibility"): what Radzen and Blazor leave to the page for keyboard and
// screen-reader users. Loaded at the end of <body> by App.razor for admin pages; it works on the whole document, so
// the components can be rendered again freely.
(() => {
    const focusableSelector = 'a[href], button:not([disabled]), input:not([disabled]):not([type="hidden"]), ' +
        'select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])';

    const usable = element => element instanceof HTMLElement && element.isConnected && !element.matches(':disabled') &&
        !element.closest('[inert], [aria-hidden="true"]') && element.getClientRects().length > 0;

    // On the page itself, or on an element that is gone
    const focusIsLost = () => {
        const active = document.activeElement;
        return !active || active === document.body || active === document.documentElement || !active.isConnected;
    };

    // 1. Removing an item from a list (a picker's "Remove …", a value, a tag, a content type's property). The control
    //    that removes it carries data-zauber-remove="kind", its list data-zauber-list (none: the page) and the list's
    //    add control data-zauber-list-add="kind". remember() is called while the control still has the focus (before
    //    a confirm), restore() once the item is rendered away: when the focus went with the item it goes to the next
    //    item's same control, else the previous one's, else the add control, else what follows the list. Blazor keeps
    //    a list's elements by position when it has no @key, so removing a row that is not the last keeps the focus
    //    where it is (on the same control, which now names the next item) and nothing is moved.
    const listOf = element => element.closest('[data-zauber-list]');
    let pending = null;

    function nextFocusableAfter(element) {
        return Array.from(document.querySelectorAll(focusableSelector)).find(candidate =>
            !element.contains(candidate) && candidate.tabIndex >= 0 && usable(candidate) &&
            (element.compareDocumentPosition(candidate) & Node.DOCUMENT_POSITION_FOLLOWING)) ?? null;
    }

    function remember() {
        pending = null;
        const active = document.activeElement;
        const control = active instanceof Element ? active.closest('[data-zauber-remove]') : null;
        if (!control) {
            return;
        }

        const kind = control.getAttribute('data-zauber-remove');
        const list = listOf(control);
        const siblings = Array.from((list ?? document).querySelectorAll('[data-zauber-remove]')).filter(element =>
            element.getAttribute('data-zauber-remove') === kind && listOf(element) === list &&
            (element === control || usable(element)));
        const index = siblings.indexOf(control);
        const isAdd = element => element.getAttribute('data-zauber-list-add') === kind;
        const add = (list && Array.from(list.querySelectorAll('[data-zauber-list-add]')).find(isAdd)) ||
            Array.from(((list && list.parentElement) || document).querySelectorAll('[data-zauber-list-add]')).find(isAdd) ||
            null;
        pending = {
            control,
            next: siblings[index + 1] ?? null,
            previous: index > 0 ? siblings[index - 1] : null,
            add,
            after: list ? nextFocusableAfter(list) : null
        };
    }

    // A control rendered again meanwhile (its row re-created) is found by its id, when it has one
    const current = element => !element || element.isConnected ? element : (element.id ? document.getElementById(element.id) : null);

    // A Radzen confirm (a tag's "Remove …?") keeps the focus on its button until the dialog is taken away, after
    // the call that removed the item: look again for a short while, and stop once the focus is somewhere that stays
    const inClosingLayer = () => {
        const active = document.activeElement;
        return active instanceof Element && active.closest('.rz-dialog-wrapper, .rz-dialog, .rz-popup') !== null;
    };

    function restore() {
        const remembered = pending;
        pending = null;
        if (!remembered) {
            return;
        }

        const started = performance.now();
        const check = () => {
            if (focusIsLost()) {
                // The control itself when the item stayed (the confirm said no), else its neighbours
                const target = [remembered.control, remembered.next, remembered.previous, remembered.add, remembered.after]
                    .map(current).find(usable);
                if (target) {
                    target.focus();
                }

                return;
            }

            if (inClosingLayer() && performance.now() - started < 2000) {
                setTimeout(check, 50);
            }
        };
        check();
    }

    window.zauberRemovalFocus = { remember, restore };

    // 2. A Radzen list box with select-all (Multiple, AllowSelectAll is on by default) puts its SelectAllText only on a
    //    hidden input; the check box the keyboard reaches (role="checkbox") has no name (axe: aria-toggle-field-name).
    //    It is given that text: a list box with select-all sets SelectAllText="@L["shared_selectAll"]".
    const selectAllSelector = '.rz-listbox-header .rz-chkbox[role="checkbox"]';

    function nameSelectAllBoxes() {
        for (const box of document.querySelectorAll(selectAllSelector)) {
            const input = box.querySelector('input[aria-label]');
            const name = input ? input.getAttribute('aria-label') : null;
            if (name && box.getAttribute('aria-label') !== name) {
                box.setAttribute('aria-label', name);
            }
        }
    }

    let scheduled = false;
    const schedule = () => {
        if (scheduled) {
            return;
        }

        scheduled = true;
        requestAnimationFrame(() => {
            scheduled = false;
            nameSelectAllBoxes();
        });
    };

    new MutationObserver(schedule).observe(document.body ?? document.documentElement, { childList: true, subtree: true });
    schedule();
})();
