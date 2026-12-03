// Block previews in the Block List editor (BlockPreview.razor). The preview is static HTML rendered on the server;
// it goes into a shadow root with the editor's stylesheets, so the site's CSS styles the preview and nothing else.
// Blazor only owns the empty host element, never the nodes inside the shadow root.
window.zauberSetBlockPreview = (host, stylesheetPaths, html) => {
    if (!host || typeof host.attachShadow !== 'function') {
        return;
    }

    const hrefs = (Array.isArray(stylesheetPaths) ? stylesheetPaths : [])
        .filter((href) => typeof href === 'string' && href.trim().length > 0);

    let root = host.shadowRoot;
    if (!root) {
        root = host.attachShadow({ mode: 'open' });
    }

    // Keep the <link rel="stylesheet"> elements in sync if the editor's configured stylesheets changed,
    // while leaving unchanged <link> nodes in place so editing a block never re-fetches or flickers CSS.
    const existingLinks = Array.from(root.querySelectorAll('link[rel="stylesheet"]'));
    const sameLinks = existingLinks.length === hrefs.length &&
        existingLinks.every((link, index) => link.getAttribute('href') === hrefs[index]);
    if (!sameLinks) {
        existingLinks.forEach((link) => link.remove());
        const containerRef = root.querySelector('[data-zauber-block-preview]');
        hrefs.forEach((href) => {
            const link = document.createElement('link');
            link.rel = 'stylesheet';
            link.href = href;
            link.addEventListener('error', () => {
                console.error('[Zauber] Failed to load block preview stylesheet:', href);
            });
            root.insertBefore(link, containerRef);
        });
    }

    let container = root.querySelector('[data-zauber-block-preview]');
    if (!container) {
        container = document.createElement('div');
        container.setAttribute('data-zauber-block-preview', '');
        root.appendChild(container);
    }

    container.innerHTML = html;
};
