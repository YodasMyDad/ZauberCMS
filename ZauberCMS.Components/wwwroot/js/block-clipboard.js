// The block clipboard's storage in the browser (UI redesign R4.9, RV-466; BrowserBlockClipboardStore): one entry list
// per user, under a key the server makes from the user's id. A browser that keeps no local storage (private mode,
// storage turned off) reads as an empty clipboard and refuses a write.

export function read(key) {
    try {
        return window.localStorage.getItem(key);
    } catch {
        return null;
    }
}

export function write(key, json) {
    try {
        if (json === null) {
            window.localStorage.removeItem(key);
        } else {
            window.localStorage.setItem(key, json);
        }

        return true;
    } catch {
        // The quota is full, or storage is off: nothing is kept
        return false;
    }
}
