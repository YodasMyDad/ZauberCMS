// The media picker's focus (ZA-1262, guide §9): opening a folder (its card or a place in the path) and the last "Show
// more" take away the control that was pressed, so the focus goes to the first of the selectors that finds something
// still in the page: the folder's first card, the first card Show more added, else the place shown in the path.
export function focusFirst(selectors) {
    for (const selector of selectors) {
        const element = document.querySelector(selector);
        if (element instanceof HTMLElement && element.isConnected) {
            element.focus();
            return true;
        }
    }

    return false;
}
