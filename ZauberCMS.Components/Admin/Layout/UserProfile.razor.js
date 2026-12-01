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

// Once Radzen has drawn the menu, its end goes under the button's end. Radzen positions its popup as it opens (a round
// trip after this is called, and again if it measures it again), so for a moment the open popup's place is set each
// frame: two seconds, then it is left where it is. A popup closing (Escape, then the menu opened again at once) is not
// the one to move.
export function alignEnd(button) {
    const until = performance.now() + 2000;
    const step = () => {
        const popup = Array.from(document.querySelectorAll('.zauber-account-menu'))
            .map(menu => menu.closest('.rz-popup'))
            .find(p => p && p.classList.contains('rz-open') && !p.classList.contains('rz-close')
                && p.style.display !== 'none' && p.offsetWidth > 0);
        if (button && button.isConnected && popup) {
            const left = `${Math.max(0, Math.round(button.getBoundingClientRect().right - popup.offsetWidth))}px`;
            if (popup.style.left !== left) {
                popup.style.left = left;
            }
        }

        if (performance.now() < until) {
            requestAnimationFrame(step);
        }
    };

    requestAnimationFrame(step);
}
