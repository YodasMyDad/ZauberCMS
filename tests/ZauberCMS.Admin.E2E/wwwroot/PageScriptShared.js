// Shared layout-style PageScript loaded via @Assets[...] (no leading "./") using document-level event delegation.
let controller = null;

function pushEvent(name) {
    window.__psEvents = window.__psEvents || [];
    window.__psEvents.push(name);
}

export function onLoad() {
    pushEvent('shared:load');
    controller?.abort();
    controller = new AbortController();

    document.addEventListener('click', (e) => {
        const toggle = e.target?.closest?.('#ps-nav-toggle');
        if (!toggle) {
            return;
        }

        const expanded = toggle.getAttribute('aria-expanded') === 'true';
        toggle.setAttribute('aria-expanded', expanded ? 'false' : 'true');
    }, { signal: controller.signal });
}

export function onUpdate() {
    pushEvent('shared:update');
    const toggle = document.getElementById('ps-nav-toggle');
    if (toggle) {
        toggle.setAttribute('aria-expanded', 'false');
    }
}

export function onDispose() {
    pushEvent('shared:dispose');
    controller?.abort();
    controller = null;
}
