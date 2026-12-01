// ZauberCMS admin: a link clicked before the router is ready (ZA-732).
// The admin is not prerendered: its links appear with the circuit's first render, and Blazor's router takes over link
// clicks only from its after-render, one round trip later. A click in between was blazor.web.js's enhanced navigation,
// which the admin refuses (ZA-096), so it became a full page load once its fetch came back: after any navigation the
// router had made in the meantime, sending the user back to the page they had left. A plain browser navigation would
// do the same (the router's history.pushState does not cancel it). So App.razor turns enhanced navigation off in the
// admin (data-enhance-nav="false" on <body>), and such a click is held here and made through the router once it is
// ready (Routes.razor's AdminNavigationReady calls ready() after the router's own after-render); the latest one wins.
// Loaded by App.razor for admin pages.
(() => {
    let ready = false;
    let pending = null;
    let fallback = 0;

    // Blazor's own test of an address it navigates to itself: the document's base address or below
    const isInternal = href => {
        const base = document.baseURI.substring(0, document.baseURI.lastIndexOf('/'));
        const next = href.charAt(base.length);
        return href.startsWith(base) && (next === '' || next === '/' || next === '?' || next === '#');
    };

    const drop = () => {
        pending = null;
        clearTimeout(fallback);
    };

    // On window, in the bubble phase: after Blazor's own handlers (on document), so a link whose @onclick prevents
    // the default, or one the router has taken, is left alone
    window.addEventListener('click', e => {
        if (ready || e.button !== 0 || e.ctrlKey || e.metaKey || e.shiftKey || e.altKey) {
            return;
        }

        const link = e.composedPath().find(n => n instanceof HTMLAnchorElement || n instanceof SVGAElement);
        const target = link?.getAttribute('target');
        if (!link || !link.hasAttribute('href') || link.hasAttribute('download') || (target && target !== '_self')) {
            return;
        }

        const url = new URL(link.getAttribute('href'), document.baseURI);
        // Another site, or a place on this page (the skip link), is the browser's
        if (!isInternal(url.href) || (url.href.includes('#') && url.href.split('#')[0] === location.href.split('#')[0])) {
            return;
        }

        if (e.defaultPrevented) {
            // Taken by the router (ready() follows) or by the link's own @onclick: a click held from before is older
            drop();
            return;
        }

        e.preventDefault();
        drop();
        pending = url.href;
        // A router that never comes (the circuit did not start) leaves the click to the browser after all
        fallback = setTimeout(() => {
            if (!ready && pending) {
                const href = pending;
                pending = null;
                location.assign(href);
            }
        }, 10000);
    });

    window.zauberAdminNavigation = {
        ready() {
            ready = true;
            const href = pending;
            drop();
            if (href) {
                Blazor.navigateTo(href);
            }
        }
    };
})();
