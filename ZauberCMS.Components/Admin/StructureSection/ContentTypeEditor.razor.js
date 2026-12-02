// The content type workspace (ContentTypeEditor.razor). Unlocking the alias puts the focus in its box with the text
// selected, so typing replaces it (R5.1, RV-38; Umbraco's input-with-alias focuses its input on unlock)
export function focusAndSelect(element) {
    if (!element || typeof element.focus !== 'function') {
        return;
    }

    element.focus();
    if (typeof element.select === 'function') {
        element.select();
    }
}

// A composition's "Used by N content types" in the header shows the Settings view's list and puts the focus on its
// heading, as a link to it would (R5.12, mock-up types/t08-a): the heading takes the focus without being a Tab stop
export function focusHeading(id) {
    const heading = document.getElementById(id);
    if (!heading) {
        return;
    }

    if (!heading.hasAttribute('tabindex')) {
        heading.setAttribute('tabindex', '-1');
    }

    heading.focus();
    heading.scrollIntoView({ block: 'nearest' });
}

// The element with that id takes the focus, when it is on the page: after a tab is deleted, the tab now shown or Add tab
// (ZA-1292), as after a delete the focus goes to the next item (guide §9)
export function focusById(id) {
    const element = document.getElementById(id);
    if (element && typeof element.focus === 'function') {
        element.focus();
    }
}
