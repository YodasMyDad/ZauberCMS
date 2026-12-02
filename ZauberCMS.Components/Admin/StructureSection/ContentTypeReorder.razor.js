// Dragging in the content type page's Reorder mode (ZP-140, Roadmap D330), beside each row's Up, Down and sort order,
// which the keyboard uses. SortableJS (App.razor loads it for the admin) moves a row by its handle; the row is put
// back where it was and .NET moves it by the rule both pages share, so what is shown is always that rule's order.
const views = new Map();

export function sync(key, root, component) {
    if (!root || typeof Sortable === 'undefined') {
        return;
    }

    let view = views.get(key);
    if (!view) {
        view = { sortables: new Map(), lastFocus: null };
        root.addEventListener('focusin', event => { view.lastFocus = event.target; });
        // Enter in a sort order box (it sets the number and does not send the page's form) is admin-accessibility.js's,
        // from the first render (ZA-747)
        // A press on something that takes no focus (a drag handle, the page round the view) is not a control used:
        // the focus is not given back to the one used before it
        view.onPointerDown = event => {
            if (!(event.target instanceof Element) ||
                !event.target.closest('button, input, select, textarea, a[href], [tabindex]')) {
                view.lastFocus = null;
            }
        };
        document.addEventListener('pointerdown', view.onPointerDown, true);
        views.set(key, view);
    }

    // A list the page took away (a tab another composition now gives) is let go: SortableJS keeps every list it was
    // given until it is destroyed
    for (const [list, sortable] of view.sortables) {
        if (!list.isConnected) {
            sortable.destroy();
            view.sortables.delete(list);
        }
    }

    root.querySelectorAll('[data-zauber-reorder-list]').forEach(list => {
        if (view.sortables.has(list)) {
            return;
        }

        view.sortables.set(list, Sortable.create(list, {
            animation: window.matchMedia?.('(prefers-reduced-motion: reduce)').matches ? 0 : 150,
            // Each list its own: a property is not dropped among the tabs, nor in another tab
            group: { name: 'zauber-reorder-' + key + '-' + list.dataset.zauberReorderList, pull: false, put: false },
            handle: list.dataset.zauberReorderHandle,
            draggable: '>[data-zauber-reorder-item]',
            forceFallback: true,
            fallbackOnBody: true,
            onUpdate: event => {
                // Back where it was: the page renders the order the move gives
                event.item.remove();
                event.from.insertBefore(event.item, event.from.children[event.oldIndex] ?? null);
                component.invokeMethodAsync('OnDropped', list.dataset.zauberReorderList,
                    event.oldDraggableIndex, event.newDraggableIndex)
                    .catch(error => console.error('Reorder: the move could not be applied', error));
            }
        }));
    });
}

// The browser drops the focus of an element moved in the page (a row put in its new place): the control last used
// in the view gets it back, so Up, Down and a sort order keep it
export function restoreFocus(key) {
    const view = views.get(key);
    const active = document.activeElement;
    if (view && (!active || active === document.body) && view.lastFocus && view.lastFocus.isConnected) {
        // A move that took the row to the end of its list turned that button off (R5.3): the row's other one takes it
        const target = view.lastFocus.disabled
            ? view.lastFocus.closest('.zauber-reorder-row')?.querySelector('button:not([disabled])')
            : view.lastFocus;
        (target ?? view.lastFocus).focus();
    }
}

export function dispose(key) {
    const view = views.get(key);
    if (!view) {
        return;
    }

    view.sortables.forEach(sortable => sortable.destroy());
    document.removeEventListener('pointerdown', view.onPointerDown, true);
    views.delete(key);
}
