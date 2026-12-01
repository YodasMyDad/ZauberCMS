// ZauberCMS (UI redesign R2.10; UI guide §6.9, §7.1, mock-ups shell/a08-a, a08-g): the account menu's button. Its keys
// are the Actions menu's (Enter, Space and the arrow keys open it, Roadmap D224). The menu opens under the header,
// its end lined up with the button's, and at 768px and below it starts with the appearance toggle, which the header
// then hides.
export { attach } from '../Shared/EntityActionsMenu.razor.js';

// The header's own breakpoint (guide §4.12): the account menu takes the appearance toggle at 768px and below
const narrow = window.matchMedia('(max-width: 768px)');

// Where the menu opens, and whether the window is narrow. A key's click has no position, and Radzen would open the
// menu in the window's corner: under the header (4px below it, as drawn), at the button's start for now (alignEnd
// moves it once it is drawn and has its width)
export function anchor(button) {
    if (!button || !button.isConnected) {
        return null;
    }

    const rect = button.getBoundingClientRect();
    const header = button.closest('.rz-header');
    const bottom = header ? header.getBoundingClientRect().bottom : rect.bottom;
    const gap = parseFloat(getComputedStyle(document.documentElement).getPropertyValue('--zauber-space-1')) || 4;
    return { x: Math.round(rect.left), y: Math.round(bottom + gap), narrow: narrow.matches };
}

// Once Radzen has drawn the menu (its position is set as it opens, the menu hidden while it is measured), its end goes
// under the button's end. A few frames at most: a menu that is not there by then is left where Radzen put it.
export function alignEnd(button) {
    let frames = 0;
    const step = () => {
        // The popup Radzen positions (it holds the context menu, which holds this menu)
        const menu = document.querySelector('.zauber-account-menu')?.closest('.rz-popup');
        if (!button || !button.isConnected || !menu || menu.style.display === 'none') {
            if (++frames < 20) {
                requestAnimationFrame(step);
            }

            return;
        }

        if (menu.style.visibility === 'hidden' && ++frames < 20) {
            requestAnimationFrame(step);
            return;
        }

        const end = button.getBoundingClientRect().right;
        menu.style.left = `${Math.max(0, Math.round(end - menu.offsetWidth))}px`;
    };

    requestAnimationFrame(step);
}
