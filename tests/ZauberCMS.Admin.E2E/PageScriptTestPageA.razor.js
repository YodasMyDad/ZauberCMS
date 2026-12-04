// Exercises a DOM-mutating widget + interval timer across Blazor enhanced navigation via <PageScript>.
const activeWidgets = new Map();

function pushEvent(name) {
    window.__psEvents = window.__psEvents || [];
    window.__psEvents.push(name);
}

function teardownWidget(el, state) {
    window.clearInterval(state.timer);
    if (el.isConnected) {
        el.classList.remove('ps-widget-ready');
    }
    activeWidgets.delete(el);
}

function initWidgets() {
    for (const [el, state] of activeWidgets) {
        if (!el.isConnected) {
            teardownWidget(el, state);
        }
    }

    document.querySelectorAll('[data-ps-widget]').forEach((el) => {
        if (activeWidgets.has(el)) {
            return;
        }

        const track = document.createElement('div');
        track.className = 'ps-track';
        while (el.firstChild) {
            track.appendChild(el.firstChild);
        }
        el.appendChild(track);
        el.classList.add('ps-widget-ready');

        const state = {
            ticks: 0,
            timer: window.setInterval(() => {
                state.ticks++;
                el.dataset.ticks = String(state.ticks);
                window.__psWidgetTicks = (window.__psWidgetTicks || 0) + 1;
            }, 40)
        };
        activeWidgets.set(el, state);
    });
}

export function onLoad() {
    pushEvent('a:load');
}

export function onUpdate() {
    pushEvent('a:update');
    initWidgets();
}

export function onDispose() {
    pushEvent('a:dispose');
    for (const [el, state] of activeWidgets) {
        teardownWidget(el, state);
    }
}
