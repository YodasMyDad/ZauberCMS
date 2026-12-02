// The list's own element, not its id: two pickers of one kind render one id, and every one of them was attached to the
// first list (ZA-485). The caller destroys what it gets back when it leaves the page: SortableJS keeps every list it
// was given until then (ZA-486)
export function init(element, group, pull, put, sort, handle, filter, component, forceFallback, ignoreDomChanges) {
    var sortable = new Sortable(element, {
        animation: window.matchMedia?.('(prefers-reduced-motion: reduce)').matches ? 0 : 200,
        group: {
            name: group,
            pull: pull || true,
            put: put
        },
        filter: filter || undefined,
        sort: sort,
        forceFallback: forceFallback,
        handle: handle || undefined,
        onUpdate: (event) => {
            // Revert the DOM to match the .NET state
            if(!ignoreDomChanges){
                event.item.remove();
                event.to.insertBefore(event.item, event.to.childNodes[event.oldIndex]);    
            }
            
            // Notify .NET to update its model and re-render
            component.invokeMethodAsync('OnUpdateJS', event.oldDraggableIndex, event.newDraggableIndex)
                .catch(error => console.error('SortableList: the move could not be applied', error));
        }
    });

    return { destroy: () => sortable.destroy() };
}
