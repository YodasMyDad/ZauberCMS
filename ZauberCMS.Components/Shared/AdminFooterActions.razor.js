// ZauberCMS (Roadmap R3.7; UI-UX guide §7.3, §9): Ctrl S (⌘ S on a Mac) presses the Save of the page's workspace
// footer (AdminFooterActions), as Umbraco's workspaces do. A page's footer with a Save registers itself; its Save is the
// button marked data-zauber-save. Only the page's footer: while a side panel or a dialog is open over the page, that is
// what is in use, and Ctrl S does nothing there (RV-163). A text field typed in and not left yet sends its value first,
// as leaving it would, so the Save saves what is on screen, and keeps the focus after the save (guide §9): an editor
// that draws its fields again once saved (the content workspace's, ZA-821) gives it to the field in the same place.
// A key held down saves once. The browser's own "Save page" never opens in a workspace, except from a field in a frame
// of its own (a TinyMCE box), whose keys the page does not get.

const footers = [];
let listening = false;

function isSaveKey(e) {
    return (e.ctrlKey || e.metaKey) && !e.altKey && !e.shiftKey && !e.isComposing &&
        typeof e.key === 'string' && e.key.toLowerCase() === 's';
}

// A box typed in, whose value is sent when it is left (a checkbox's or a list's is sent at once)
function isTextField(element) {
    return element instanceof HTMLTextAreaElement ||
        (element instanceof HTMLInputElement && !['checkbox', 'radio', 'button', 'submit', 'reset', 'range', 'color',
            'file', 'hidden', 'image'].includes(element.type));
}

function overlayOpen() {
    return document.querySelector('[data-zauber-panel], .rz-dialog-wrapper') !== null;
}

function onKeyDown(e) {
    if (!isSaveKey(e)) {
        return;
    }

    // The newest footer still on the page: a workspace has one
    const footer = [...footers].reverse().find(f => f.isConnected);
    if (!footer) {
        return;
    }

    e.preventDefault();
    // Held down, the key repeats: one save per press
    if (e.repeat || overlayOpen()) {
        return;
    }

    const save = footer.querySelector('[data-zauber-save]');
    if (!save || save.disabled) {
        return;
    }

    const active = document.activeElement;
    if (isTextField(active)) {
        active.dispatchEvent(new Event('change', { bubbles: true }));
        keepFocus(footer.parentElement, active);
    }

    save.click();
}

const fieldSelector = 'input:not([type="hidden"]), textarea';

// The field that had the focus is drawn again by the save's reload: the focus goes to the field in its place, unless
// the page has put it somewhere already (a refused save focuses the first field in error). Watched for 10 s at most.
// The content workspace's Ctrl Shift P (Save and preview) uses it too (ContentEditor.razor.js, ZA-968)
export function keepFocus(scope, field) {
    if (!scope || !scope.contains(field)) {
        return;
    }

    const at = [...scope.querySelectorAll(fieldSelector)].indexOf(field);
    if (at < 0) {
        return;
    }

    const watch = new MutationObserver(() => {
        if (field.isConnected) {
            return;
        }

        watch.disconnect();
        const now = document.activeElement;
        if (!now || now === document.body) {
            scope.querySelectorAll(fieldSelector)[at]?.focus();
        }
    });
    watch.observe(scope, { childList: true, subtree: true });
    setTimeout(() => watch.disconnect(), 10000);
}

export function register(footer) {
    if (!footer) {
        return;
    }

    if (!footers.includes(footer)) {
        footers.push(footer);
    }

    if (!listening) {
        document.addEventListener('keydown', onKeyDown);
        listening = true;
    }
}

export function unregister(footer) {
    const at = footers.indexOf(footer);
    if (at >= 0) {
        footers.splice(at, 1);
    }
}
