// ZauberCMS SEO lists (UI redesign R7.5: the redirects and sitemaps pages). A row's "…" is drawn twice, in the table
// (769px and up) and in the stacked list (768px and below), and the window's width shows one. Once a row is deleted
// the focus, lost with its "…", goes to the first of the given controls that can take it (the next row's "…" in the
// list shown, else the page's Create; guide §9). The new rows may be drawn a little after the call, so it looks again
// for a short while; it moves the focus only while it is lost, and stops as soon as the person presses a key or the
// pointer.
export function keepFocus(ids) {
    const started = performance.now();
    let stopped = false;
    const stop = () => { stopped = true; };
    for (const type of ['pointerdown', 'keydown']) {
        document.addEventListener(type, stop, { capture: true, once: true });
    }

    const lost = () => {
        const active = document.activeElement;
        return !active || active === document.body || active === document.documentElement || !active.isConnected;
    };

    const usable = element => element instanceof HTMLElement && element.isConnected &&
        !element.closest('[inert], [aria-hidden="true"]') && element.getClientRects().length > 0;

    const check = () => {
        if (stopped) {
            return;
        }

        if (lost()) {
            const target = (ids || []).map(id => document.getElementById(id)).find(usable);
            if (target) {
                target.focus();
                return;
            }
        }

        if (performance.now() - started < 1500) {
            setTimeout(check, 50);
        }
    };
    check();
}
