// AdminConfirm (Roadmap R3.9, UI-UX guide §6.6, §9): the focus starts on Cancel and stays in the confirm while it is
// open. A menu the confirm was chosen from gives the focus back to its button as it closes (Radzen's
// restoreContextMenuFocus), after the confirm has taken it; so, as a side panel does (BlazoredModal.razor.js, ZA-740),
// focus that goes to the page while the confirm is open comes back to where it was in the confirm, Cancel at first.
// A dialog, popup or menu opened over the confirm keeps its own focus.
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
    const onFocusIn = e => {
        if (!dialog.isConnected) {
            document.removeEventListener('focusin', onFocusIn, true);
            return;
        }

        const target = e.target;
        if (!(target instanceof Element)) {
            return;
        }

        if (dialog.contains(target)) {
            last = target;
            return;
        }

        if (!wrapper.contains(target) && target.closest('.rz-dialog-wrapper, .rz-popup, .rz-context-menu, .rz-notification')) {
            return;
        }

        (last.isConnected ? last : cancel).focus({ preventScroll: true });
    };

    document.addEventListener('focusin', onFocusIn, true);
    if (document.activeElement !== cancel) {
        cancel.focus({ preventScroll: true });
    }
}
