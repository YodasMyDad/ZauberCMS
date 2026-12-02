// The media folder view's choices kept per user in this browser (R6.1, guide §7.8: "remembered per user (local
// storage)"): the view (grid or table) and the order. Local storage can be missing or refuse (a private window, site
// data blocked): then nothing is kept and the defaults show.
export function read(key) {
    try {
        return window.localStorage.getItem(key);
    } catch {
        return null;
    }
}

export function write(key, value) {
    try {
        window.localStorage.setItem(key, value);
    } catch {
        // Not kept: the choice still applies to this page
    }
}

// After "Show more" the focus goes to the first new card or row, so the keyboard carries on where the list grew
export function focusItem(id) {
    const item = document.querySelector('[data-zauber-media-item="' + CSS.escape(id) + '"]');
    if (item) {
        item.focus();
    }
}
