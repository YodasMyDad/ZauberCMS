// ZauberCMS (ZA-317): the browser's own question before a reload, a closed tab or an address outside the admin,
// while a guarded editor has changes (the guard sends them here) or its focused text field has been typed in. A
// text field sends its value when it is left (its change event), so typing in a field that still has the focus is a
// change the editor does not know of: the guard asks here before it lets a navigation or a panel's close go on.
const typedIn = new WeakSet();
const markers = new Map();
// "Discard changes" was answered for a navigation: a full page load that follows straight away is not asked again
let discardedAt = -Infinity;

function isTextField(element) {
    return element instanceof HTMLTextAreaElement ||
        (element instanceof HTMLInputElement && !['checkbox', 'radio', 'button', 'submit', 'reset', 'range', 'color',
            'file', 'hidden', 'image', 'search'].includes(element.type)) ||
        (element instanceof HTMLElement && element.isContentEditable);
}

document.addEventListener('input', e => {
    if (isTextField(e.target)) {
        typedIn.add(e.target);
    }
}, true);

// Left or sent: the server has the value now (change fires before the focus leaves)
document.addEventListener('change', e => typedIn.delete(e.target), true);
document.addEventListener('focusout', e => typedIn.delete(e.target), true);

// A change in a guarded region that did not render the editor (a child component editing its own part) would leave
// the browser's question out of date: the guard is asked again once the change has reached the server (the event's
// own message goes first, so it is sent on the next turn)
function recheckAfter(e) {
    for (const [marker, state] of markers) {
        const region = marker.isConnected ? marker.parentElement : null;
        if (!state.dotNet || state.pending || !region || !(e.target instanceof Node) || !region.contains(e.target)) {
            continue;
        }

        state.pending = true;
        setTimeout(() => {
            state.pending = false;
            if (!state.dotNet) {
                return;
            }

            state.dotNet.invokeMethodAsync('RecheckChanges')
                .then(changes => { state.changes = !!changes; })
                .catch(() => { });
        }, 0);
    }
}

// A key that toggles a control (Space, Enter) raises its click; typing is caught by input and sent by change
for (const type of ['change', 'click']) {
    document.addEventListener(type, recheckAfter, true);
}

function pendingIn(marker) {
    const region = marker && marker.isConnected ? marker.parentElement : null;
    const active = document.activeElement;
    return !!region && !!active && typedIn.has(active) && region.contains(active);
}

window.addEventListener('beforeunload', e => {
    if (performance.now() - discardedAt < 3000) {
        return;
    }

    for (const [marker, state] of markers) {
        if (state.changes || pendingIn(marker)) {
            e.preventDefault();
            e.returnValue = '';
            return;
        }
    }
});

export function register(marker, dotNet) {
    if (marker && !markers.has(marker)) {
        markers.set(marker, { changes: false, dotNet: dotNet || null, pending: false });
    }
}

export function setChanges(marker, changes) {
    const state = markers.get(marker);
    if (state) {
        state.changes = !!changes;
    }
}

export function discarded() {
    discardedAt = performance.now();
}

export function unregister(marker) {
    const state = markers.get(marker);
    if (state) {
        state.dotNet = null;
    }

    markers.delete(marker);
}

export function hasPendingTyping(marker) {
    return pendingIn(marker);
}
