// ZauberCMS: the preview tab's Exit preview (UI redesign R3.12, mock-up workspace/c17-b). It ends the preview and
// closes the tab, as Umbraco's Exit does (packages/preview/context/preview.context.ts, exitPreview: window.close()).
// The preview keeps nothing on the server to end: each request is checked on its own. A browser closes only a tab a
// script opened (Save and preview opens it by name) or one with nothing to go back to; a tab it keeps open goes to
// the page's editor instead, so the button never does nothing. Loaded by the preview tab (ContentPreviewTab.razor).
document.addEventListener('click', event => {
    const exit = event.target instanceof Element ? event.target.closest('[data-zauber-preview-exit]') : null;
    if (!exit) {
        return;
    }

    window.close();
    // A close the browser allows marks the window closed at once (HTML: "is closing"); a refused one leaves it open
    if (!window.closed) {
        window.location.replace(exit.getAttribute('data-zauber-preview-leave'));
    }
});
