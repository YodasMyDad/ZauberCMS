// After a failed save: the focus on the first field with a message (Docs/AdminUI.md "Validation next to the field", Roadmap D232).
// A field is an element with aria-invalid="true" (an input) or data-zauber-invalid="true" (a property editor's
// group, whose first control takes the focus), searched in page order in the summary's form, else its side panel.
const focusable = 'input:not([type="hidden"]):not([disabled]), select:not([disabled]), textarea:not([disabled]), ' +
    'button:not([disabled]), [href], [tabindex]:not([tabindex="-1"]), [contenteditable="true"]';

function isVisible(element) {
    return !!(element.offsetWidth || element.offsetHeight || element.getClientRects().length);
}

// True when a field took the focus
function focusField(summary) {
    const root = summary.closest('form') ?? summary.closest('[role="dialog"]') ?? document.body;
    for (const field of root.querySelectorAll('[aria-invalid="true"], [data-zauber-invalid="true"]')) {
        if (!isVisible(field)) {
            continue;
        }

        const target = field.matches(focusable) ? field : field.querySelector(focusable);
        if (target && isVisible(target)) {
            target.focus();
            return true;
        }
    }

    return false;
}

function focusNow(summary, triesLeft) {
    if (!summary || !summary.isConnected) {
        return;
    }

    if (focusField(summary)) {
        return;
    }

    if (triesLeft > 0) {
        // The page may still be drawing the inputs' marks (it can wait for its own work after a refused save)
        setTimeout(() => focusNow(summary, triesLeft - 1), 50);
        return;
    }

    if (summary.textContent.trim().length > 0) {
        summary.focus();
    }
}

export function focusFirstError(summary) {
    // Two frames: the page's own render (the inputs' aria-invalid, the tab with the first error chosen) can arrive
    // just after the summary's
    requestAnimationFrame(() => requestAnimationFrame(() => focusNow(summary, 10)));
}
