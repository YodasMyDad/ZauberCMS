// After a failed save: the focus on the first field with a message (Docs/AdminUI.md "Validation next to the field", Roadmap D232).
// A field is an element with aria-invalid="true" (an input), data-zauber-problem="true" (a control that opens where the
// problem is: a block row's Edit, UI redesign R4.6) or data-zauber-invalid="true" (a property editor's
// group, whose first control takes the focus), searched in page order in the summary's workspace (the content page's
// name is in its header band, outside the form), else its form, else its side panel. A summary's link to a field (R3.8)
// focuses the control its message describes.
const focusable = 'input:not([type="hidden"]):not([disabled]), select:not([disabled]), textarea:not([disabled]), ' +
    'button:not([disabled]), [href], [tabindex]:not([tabindex="-1"]), [contenteditable="true"]';

function isVisible(element) {
    return !!(element.offsetWidth || element.offsetHeight || element.getClientRects().length);
}

function focusTarget(field) {
    if (field.matches(focusable)) {
        return field;
    }

    // A Block List's own error (under-min, bl-29) focuses its Add button instead of "Expand all" (ZA-1369)
    const add = field.querySelector('.block-list-add button:not([disabled])');
    if (add && isVisible(add)) {
        return add;
    }

    return field.querySelector(focusable);
}

// True when a field took the focus
function focusField(summary) {
    const root = summary.closest('.zauber-ws') ?? summary.closest('form') ?? summary.closest('[role="dialog"]') ??
        document.body;
    for (const field of root.querySelectorAll('[aria-invalid="true"], [data-zauber-problem="true"], [data-zauber-invalid="true"]')) {
        if (!isVisible(field)) {
            continue;
        }

        const target = focusTarget(field);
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

// The control the message messageId describes (its aria-describedby names it): the control itself, or a property
// editor's group's first control. True when it took the focus
function focusDescribed(messageId) {
    for (const field of document.querySelectorAll('[aria-describedby]')) {
        if (!field.getAttribute('aria-describedby').split(/\s+/).includes(messageId) || !isVisible(field)) {
            continue;
        }

        const target = focusTarget(field);
        if (target && isVisible(target)) {
            target.focus();
            return true;
        }
    }

    return false;
}

function focusDescribedNow(summary, messageId, triesLeft) {
    if (!summary || !summary.isConnected || focusDescribed(messageId)) {
        return;
    }

    if (triesLeft > 0) {
        // The form may still be showing the part the field is on (a tab)
        setTimeout(() => focusDescribedNow(summary, messageId, triesLeft - 1), 50);
    } else {
        focusNow(summary, 0);
    }
}

// A summary's link was chosen, or a refused save's first problem: the focus on that field once its part is shown
export function focusDescribedField(summary, messageId) {
    requestAnimationFrame(() => requestAnimationFrame(() => focusDescribedNow(summary, messageId, 10)));
}
