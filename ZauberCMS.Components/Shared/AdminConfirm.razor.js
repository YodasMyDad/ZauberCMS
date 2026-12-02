// AdminConfirm (Roadmap R3.9, UI-UX guide §6.6, §9): the focus starts on Cancel, stays in the confirm while it is open
// and goes back to what opened it when it closes. A menu the confirm was chosen from gives the focus back to its button
// as it closes (Radzen's restoreContextMenuFocus), after the confirm has taken it (ZA-770); so, as a side panel does
// (BlazoredModal.razor.js, ZA-740), focus that goes to the page while the confirm is open comes back to where it was in
// the confirm, Cancel at first, and what the page tried to focus is where it goes back to. A dialog, popup or menu
// opened over the confirm keeps its own focus. Once the confirm is closing (one of its buttons, or Escape, which
// Radzen's script handles) it lets go, so Radzen gives the focus back to what opened the dialog; when that is gone,
// the focus goes to what the page tried to focus.
export function hold(cancel) {
    if (!(cancel instanceof HTMLElement)) {
        return;
    }

    const dialog = cancel.closest('.rz-dialog');
    const wrapper = dialog ? dialog.closest('.rz-dialog-wrapper') : null;
    if (!dialog || !wrapper) {
        return;
    }

    let last = cancel;
    let opener = null;
    let closing = false;
    const isTop = () => {
        const wrappers = document.querySelectorAll('.rz-dialog-wrapper');
        return wrappers[wrappers.length - 1] === wrapper;
    };

    const onFocusIn = e => {
        const target = e.target;
        if (closing || !dialog.isConnected || !(target instanceof Element)) {
            return;
        }

        if (dialog.contains(target)) {
            last = target;
            return;
        }

        if (!wrapper.contains(target) && target.closest('.rz-dialog-wrapper, .rz-popup, .rz-context-menu, .rz-notification')) {
            return;
        }

        opener = opener || target;
        (last.isConnected ? last : cancel).focus({ preventScroll: true });
    };

    // Each way it closes: a click on one of its buttons (Enter and Space click a button too), or Escape
    const onClick = e => {
        // Not the verb of a confirm that stays open to show what it started (R3.13): the dialog stays
        if (e.target instanceof Element && e.target.closest('button:not([data-zauber-confirm-stays])')) {
            closing = true;
        }
    };
    // Not while what a confirm that stays open started runs (R3.13): Escape does nothing then, and the focus stays held
    const onKeyDown = e => {
        if (e.key === 'Escape' && isTop() && !dialog.querySelector('[data-zauber-confirm-stays][aria-busy="true"]')) {
            closing = true;
        }
    };

    const lost = () => {
        const active = document.activeElement;
        return !active || active === document.body || active === document.documentElement || !active.isConnected;
    };

    const observer = new MutationObserver(() => {
        if (dialog.isConnected) {
            return;
        }

        stop();
        if (lost() && opener && opener.isConnected) {
            opener.focus({ preventScroll: true });
        }
    });

    function stop() {
        observer.disconnect();
        document.removeEventListener('focusin', onFocusIn, true);
        document.removeEventListener('keydown', onKeyDown, true);
        dialog.removeEventListener('click', onClick, true);
    }

    document.addEventListener('focusin', onFocusIn, true);
    document.addEventListener('keydown', onKeyDown, true);
    dialog.addEventListener('click', onClick, true);
    observer.observe(document.body, { childList: true, subtree: true });
    // Cancel has had the focus since the confirm was drawn; this script comes a moment later (it loads, then the circuit
    // calls it), and a keyboard user may have moved on in the confirm by then (Tab to the verb): they keep their place,
    // or their Enter would press Cancel (ZA-1258). Focus the page took meanwhile (a menu's late restore, ZA-770) comes back
    const active = document.activeElement;
    if (active instanceof Element && dialog.contains(active)) {
        last = active;
    } else {
        cancel.focus({ preventScroll: true });
    }
}
