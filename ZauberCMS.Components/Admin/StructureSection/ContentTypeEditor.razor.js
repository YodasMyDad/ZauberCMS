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
