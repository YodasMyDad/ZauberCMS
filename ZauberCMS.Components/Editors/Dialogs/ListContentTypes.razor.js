// The block catalogue's keys (UI redesign R4.3; mock-up blocklist/bl-02's "↑ ↓ ← → move, Enter adds"): the cards are a
// grid laid out by the panel's width, so the arrows move by where the cards are drawn. Left and Right go to the card
// before or after in reading order; Up and Down to the card above or below, the nearest to the one left; Up from the
// first row (and Left from the first card) go back to the search box; Down from the search box goes to the first card;
// Home and End to the first and last card. Enter or Space on a card is its click (a button), which chooses it. Escape
// stays the panel's (it closes it).
const handlers = new WeakMap();

function cards(root) {
    return Array.from(root.querySelectorAll('[data-zauber-catalogue-card]'))
        .filter(card => card.getClientRects().length > 0);
}

function centre(rect) {
    return rect.left + rect.width / 2;
}

// The card in the next row down (step 1) or up (step -1) whose middle is nearest the current card's
function inRow(all, current, step) {
    const from = current.getBoundingClientRect();
    const rows = all
        .map(card => ({ card, rect: card.getBoundingClientRect() }))
        .filter(({ rect }) => step > 0 ? rect.top > from.top + 1 : rect.top < from.top - 1);
    if (rows.length === 0) {
        return null;
    }

    const rowTop = step > 0
        ? Math.min(...rows.map(({ rect }) => rect.top))
        : Math.max(...rows.map(({ rect }) => rect.top));
    const row = rows.filter(({ rect }) => Math.abs(rect.top - rowTop) < 1);
    row.sort((a, b) => Math.abs(centre(a.rect) - centre(from)) - Math.abs(centre(b.rect) - centre(from)));
    return row[0].card;
}

function onKeyDown(root, e) {
    if (e.altKey || e.ctrlKey || e.metaKey) {
        return;
    }

    const target = e.target;
    const search = root.querySelector('[data-zauber-catalogue-search]');
    const all = cards(root);
    if (target === search) {
        if (e.key === 'ArrowDown' && all.length > 0) {
            e.preventDefault();
            all[0].focus();
        }

        return;
    }

    if (!(target instanceof Element) || !target.hasAttribute('data-zauber-catalogue-card')) {
        return;
    }

    const at = all.indexOf(target);
    let next = null;
    switch (e.key) {
        case 'ArrowRight':
            next = all[at + 1] ?? null;
            break;
        case 'ArrowLeft':
            next = at > 0 ? all[at - 1] : search;
            break;
        case 'ArrowDown':
            next = inRow(all, target, 1);
            break;
        case 'ArrowUp':
            next = inRow(all, target, -1) ?? search;
            break;
        case 'Home':
            next = all[0] ?? null;
            break;
        case 'End':
            next = all[all.length - 1] ?? null;
            break;
        default:
            return;
    }

    // The arrows never scroll the panel, also where there is no card to go to
    e.preventDefault();
    next?.focus();
}

export function init(root) {
    if (!(root instanceof HTMLElement) || handlers.has(root)) {
        return;
    }

    const handler = e => onKeyDown(root, e);
    handlers.set(root, handler);
    root.addEventListener('keydown', handler);
}

export function dispose(root) {
    const handler = root instanceof HTMLElement ? handlers.get(root) : null;
    if (handler) {
        root.removeEventListener('keydown', handler);
        handlers.delete(root);
    }
}
