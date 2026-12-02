// ZauberCMS (UI redesign R2.10; UI guide §6.9, §7.1, mock-ups shell/a08-a, a08-g): the account menu's button. Its keys
// are the Actions menu's (Enter, Space and the arrow keys open it, Roadmap D224), admin-accessibility.js's from the
// first render (ZA-747). The menu opens under the header, its end lined up with the button's. Whether it starts with
// the appearance item (768px and below) is the layout's own breakpoint, not read here (ZA-735).

// Where the menu opens. A key's click has no position, and Radzen would open the menu in the window's corner: under
// the header (4px below it, as drawn), at the button's start for now (alignEnd moves it once it is drawn and has its
// width)
export function anchor(button) {
    if (!button || !button.isConnected) {
        return null;
    }

    const rect = button.getBoundingClientRect();
    const header = button.closest('.rz-header');
    const bottom = header ? header.getBoundingClientRect().bottom : rect.bottom;
    const gap = parseFloat(getComputedStyle(document.documentElement).getPropertyValue('--zauber-space-1')) || 4;
    return { x: Math.round(rect.left), y: Math.round(bottom + gap) };
}

// The menu being followed (one at a time: opening it again follows the new one)
let following = null;

// Once Radzen has drawn the menu, its end goes under the button's end, and stays there until it closes. Radzen places
// its popup as it opens, a round trip after this is called, and may place it again later (it measures it again, or a
// slow circuit's round trip comes late): every change to the popup, its size or the window's puts it back (ZA-734: a
// two-second loop left a late move where Radzen put it). A popup closing (Escape, then the menu opened again at once)
// is not the one to move. The menu is found by its class: the account menu's, or another menu's (a row's "…" in the
// content workspace's Info view, R3.10).
export function alignEnd(button, menuSelector = '.zauber-account-menu') {
    following?.stop();
    if (!button || !button.isConnected) {
        return;
    }

    let popup = null;
    let seenOpen = false;
    const isOpen = p => !!p && p.isConnected && p.classList.contains('rz-open') && !p.classList.contains('rz-close')
        && p.style.display !== 'none' && p.offsetWidth > 0;
    const find = () => Array.from(document.querySelectorAll(menuSelector))
        .map(menu => menu.closest('.rz-popup'))
        .find(p => p && !p.classList.contains('rz-close') && p.style.display !== 'none') ?? null;

    const place = () => {
        if (!button.isConnected) {
            stop();
            return;
        }

        const found = popup && popup.isConnected ? popup : find();
        if (found !== popup) {
            popup = found;
            if (popup) {
                resizes.observe(popup);
            }
        }

        if (isOpen(popup)) {
            seenOpen = true;
            const left = `${Math.max(0, Math.round(button.getBoundingClientRect().right - popup.offsetWidth))}px`;
            if (popup.style.left !== left) {
                popup.style.left = left;
            }
        } else if (seenOpen) {
            // Closed: nothing more to follow
            stop();
        }
    };

    const changes = new MutationObserver(place);
    const resizes = new ResizeObserver(place);
    const stop = () => {
        changes.disconnect();
        resizes.disconnect();
        window.removeEventListener('resize', place);
        if (following === handle) {
            following = null;
        }
    };
    const handle = { stop };
    following = handle;

    // The popup is added, shown, moved and closed by its class and style attributes
    changes.observe(document.body, { childList: true, subtree: true, attributes: true, attributeFilter: ['class', 'style'] });
    window.addEventListener('resize', place);
    requestAnimationFrame(place);
}
