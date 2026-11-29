// ZauberCMS (ZA-531, Roadmap D420): the Radzen rich text editor's link tool selects the whole link the cursor is in
// before it saves the selection, so the link the panel makes replaces it instead of nesting inside it. The link is
// found as Radzen finds it when it reads the selection's attributes.
export function selectLink(editor) {
    const content = editor && editor.querySelector('.rz-html-editor-content');
    const selection = window.getSelection();
    if (!content || !selection || selection.rangeCount === 0) {
        return;
    }

    let node = selection.focusNode;
    if (node && node.nodeType === Node.TEXT_NODE) {
        node = node.parentElement;
    } else if (node && node.childNodes[selection.focusOffset]) {
        node = node.childNodes[selection.focusOffset];
    }

    const link = node && node.closest ? node.closest('a') : null;
    if (!link || !content.contains(link)) {
        return;
    }

    const range = document.createRange();
    range.selectNode(link);
    selection.removeAllRanges();
    selection.addRange(range);
}
