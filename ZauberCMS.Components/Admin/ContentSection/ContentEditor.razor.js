// ZauberCMS (Roadmap R3.6; UI-UX guide §6.8, §9): the keys of the page footer's ▾ menu by Save and publish, a menu
// button (WAI-ARIA APG's menu button pattern). Alt+Down on Save and publish or on the ▾, and Down or Up on the ▾, open
// it with its first or last item focused (the editor draws it); in the menu Down and Up move round it, Home and End go
// to its ends, Escape closes it and gives the focus back to the ▾, Tab closes it and moves on; a press outside it
// closes it. Enter and Space run an item, which is a button. The menu opens upward from the footer by its CSS
// (zauber-publish-menu: Umbraco's workspace action menu, placement top-end; RV-162).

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

function close(state) {
    stopWatching(state);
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
                close(state);
                break;
            case 'Tab':
                close(state);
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
        state.dotNet.invokeMethodAsync('OpenPublishMenu', false).catch(() => { });
    } else if (e.key === 'ArrowUp' && onToggle && !e.altKey) {
        e.preventDefault();
        state.dotNet.invokeMethodAsync('OpenPublishMenu', true).catch(() => { });
    } else if (e.key === 'Escape' && menuOf(group)) {
        e.preventDefault();
        close(state);
    }
}

// The footer's group (Save and publish, the ▾ and its menu): its keys, once per element
export function init(group, dotNet) {
    if (!group) {
        return;
    }

    const known = groups.get(group);
    if (known) {
        known.dotNet = dotNet;
        return;
    }

    const state = { dotNet, outside: null };
    groups.set(group, state);
    group.addEventListener('keydown', e => onKey(group, state, e));
}

// The menu is open: the focus on its first (or last) item, and a press outside it closes it
export function focusMenu(group, last) {
    const state = groups.get(group);
    const items = group ? itemsOf(group) : [];
    if (!state || items.length === 0) {
        return;
    }

    (last ? items[items.length - 1] : items[0]).focus();
    if (!state.outside) {
        state.outside = e => {
            if (!menuOf(group) || !group.isConnected) {
                stopWatching(state);
            } else if (!group.contains(e.target)) {
                close(state);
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
