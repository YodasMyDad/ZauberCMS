// The Block List's keyboard grab mode (UI redesign R4.15; guide §8, §9): while a block is lifted (its handle pressed,
// aria-pressed="true"), the keys that move, drop and put it back are the list's. Blazor handles them; this keeps their
// browser defaults away: the arrows don't scroll the page, Space and Enter don't press the handle again, and Escape
// doesn't close the side panel the list is in (the panel leaves an Escape a control has taken: e.defaultPrevented).
// Tab is left alone: the focus moves on and the block stays where it was moved to.

const keys = new Set(['ArrowUp', 'ArrowDown', ' ', 'Enter', 'Escape']);

export function init(root) {
    if (!root || root.zauberGrabKeys) {
        return;
    }

    const onKeyDown = e => {
        const handle = e.target instanceof Element ? e.target.closest('.block-list-item-handle') : null;
        // Only this list's own handles: a list in a block's panel has its own
        if (!handle || handle.closest('.block-list-editor') !== root) {
            return;
        }

        if (handle.getAttribute('aria-pressed') === 'true' && keys.has(e.key)) {
            e.preventDefault();
        }
    };

    root.addEventListener('keydown', onKeyDown);
    root.zauberGrabKeys = onKeyDown;
}

export function dispose(root) {
    if (root?.zauberGrabKeys) {
        root.removeEventListener('keydown', root.zauberGrabKeys);
        delete root.zauberGrabKeys;
    }
}
