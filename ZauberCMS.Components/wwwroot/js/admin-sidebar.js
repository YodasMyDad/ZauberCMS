// ZauberCMS admin: the navigation sidebar's frame (SectionLayout.razor; UI-UX guide §6.9, §9, R2.3).
// - Its width: the draggable divider between the navigation and the page (owner request 2026-11-27), 240 to 480px
//   (296 by default, the theme's --rz-sidebar-width). The width is Radzen's --rz-sidebar-width, set on <html> so it
//   applies before the admin first paints, kept per browser in localStorage. Drag the divider, or focus it and use the
//   arrow keys (Shift for bigger steps), Home (narrowest) and End (widest); double-click it or press Enter to go back
//   to the theme's width.
// - The rail: Ctrl+[ (anywhere), or dragging the divider to the window's edge, collapses the navigation to a 48px rail
//   whose one button, Show navigation, opens it again (as Ctrl+[ does). data-zauber-sidebar="rail" on <html>, drawn by
//   zauber-components.css at 769px and wider, also kept per browser. At 768px and below the navigation is a drawer
//   instead, and Ctrl+[ opens and closes it (its menu button in the header).
// Loaded in <head> by App.razor for admin pages; it listens on the document, so the sidebar can be re-rendered freely.
(() => {
    const widthKey = 'zauber.admin.sidebarWidth';
    const railKey = 'zauber.admin.sidebarRail';
    const widthProperty = '--rz-sidebar-width';
    const minWidth = 240;
    const maxWidth = 480;
    const maxShareOfWindow = 0.6;
    const step = 16;
    const bigStep = 64;
    // Let go of the divider this close to the window's edge (half the narrowest width) and the navigation collapses
    const collapseBelow = minWidth / 2;
    const narrow = window.matchMedia('(max-width: 768px)');
    const root = document.documentElement;
    const focusable = 'a[href], button:not([disabled]), input:not([disabled]), select:not([disabled]), ' +
        'textarea:not([disabled]), [tabindex]:not([tabindex="-1"])';

    const widest = () => Math.max(minWidth, Math.min(maxWidth, Math.round(window.innerWidth * maxShareOfWindow)));
    const clamp = width => Math.min(widest(), Math.max(minWidth, Math.round(width)));

    const read = key => {
        try {
            return localStorage.getItem(key);
        } catch {
            return null; // storage blocked: the theme's width, the navigation open
        }
    };

    const write = (key, value) => {
        try {
            if (value == null) {
                localStorage.removeItem(key);
            } else {
                localStorage.setItem(key, value);
            }
        } catch {
            // storage blocked: the choice lasts until the page is left
        }
    };

    const readSaved = () => {
        const value = parseInt(read(widthKey) ?? '', 10);
        return Number.isFinite(value) ? value : null;
    };

    const apply = width => {
        if (width == null) {
            root.style.removeProperty(widthProperty);
        } else {
            root.style.setProperty(widthProperty, `${clamp(width)}px`);
        }
    };

    const sidebarOf = element => element.closest('.rz-sidebar');

    // The width the sidebar is set to (Radzen animates towards it, so measuring the sidebar can lag behind)
    const widthOf = handle => {
        const value = parseFloat(getComputedStyle(handle).getPropertyValue(widthProperty));
        return Number.isFinite(value) ? value : (sidebarOf(handle)?.getBoundingClientRect().width ?? null);
    };

    // The separator's value for assistive technology
    const describe = handle => {
        const width = widthOf(handle);
        handle.setAttribute('aria-valuemin', String(minWidth));
        handle.setAttribute('aria-valuemax', String(widest()));
        if (width != null) {
            handle.setAttribute('aria-valuenow', String(Math.round(width)));
        }
    };

    const setWidth = (handle, width) => {
        const clamped = width == null ? null : clamp(width);
        write(widthKey, clamped == null ? null : String(clamped));
        apply(clamped);
        describe(handle);
    };

    // ---- The rail ----
    const isRail = () => root.getAttribute('data-zauber-sidebar') === 'rail';
    const applyRail = rail => rail ? root.setAttribute('data-zauber-sidebar', 'rail') : root.removeAttribute('data-zauber-sidebar');

    // The page's navigation, when it has one (a page outside a section has none at this width)
    const navigation = () => {
        const sidebar = document.querySelector('.rz-sidebar.zauber-sidebar');
        return sidebar && sidebar.getClientRects().length > 0 ? sidebar : null;
    };

    const shown = element => element.getClientRects().length > 0 && !element.closest('.zauber-sidebar-rail, [inert]');

    // Collapse or open. The focus never stays on what the change hides: collapsing from inside the navigation puts it
    // on Show navigation; opening from the rail puts it on the navigation's first control.
    const setRail = rail => {
        const sidebar = navigation();
        const hadFocus = !!sidebar && sidebar.contains(document.activeElement);
        applyRail(rail);
        write(railKey, rail ? '1' : null);
        if (!sidebar || !hadFocus) {
            return;
        }

        const target = rail
            ? sidebar.querySelector('.zauber-sidebar-rail button')
            : [...sidebar.querySelectorAll(focusable)].find(shown);
        target?.focus();
    };

    // The drawer has just opened (SectionLayout's menu button, R2.4): the focus goes to the current section's tile, or
    // else to the drawer's first control
    window.zauberAdminSidebar = {
        focusDrawer() {
            const drawer = document.getElementById('zauber-drawer');
            const target = drawer?.querySelector('.zauber-drawer-sections a[aria-current="page"]') ??
                [...(drawer?.querySelectorAll(focusable) ?? [])].find(shown);
            target?.focus();
        }
    };

    // Before the admin renders: the saved width and rail show at once
    apply(readSaved());
    applyRail(read(railKey) === '1');

    // A smaller window can make the saved width too wide; it is kept and applied again when there is room
    window.addEventListener('resize', () => {
        const saved = readSaved();
        if (saved != null) {
            apply(saved);
        }
    });

    const menuButton = () => document.querySelector('.rz-header .zauber-menu-btn');

    // A side panel, a dialog or a popup is over the page (ZA-718): Ctrl+[ would open the drawer under it (or collapse
    // the navigation behind it) and move the focus out of it
    const somethingIsOver = () =>
        !!document.querySelector('[aria-modal="true"]:not(dialog:not([open])), dialog[open], .rz-dialog-wrapper') ||
        [...document.querySelectorAll('.rz-popup')].some(popup => popup.getClientRects().length > 0 &&
            getComputedStyle(popup).visibility !== 'hidden') ||
        !!document.activeElement?.closest('[role="dialog"]');

    // Ctrl+[ anywhere (guide §9). On the window, after the document's listeners (Blazor's among them): a control that
    // uses the keys itself (a code editor's outdent, a component's @onkeydown:preventDefault) has them first, and a
    // key it has handled is left to it. Ctrl+Alt is AltGr on many keyboards, which types "[": never taken. Not while a
    // side panel, a dialog or a menu is open (somethingIsOver, ZA-718).
    // Escape closes the open drawer (guide §9), from inside it or on its menu button; a popup's own Escape (a menu
    // opened from a tree row is rendered outside the drawer) comes first.
    window.addEventListener('keydown', event => {
        if (event.defaultPrevented) {
            return;
        }

        if (event.key === 'Escape' && narrow.matches) {
            const drawer = document.querySelector('#zauber-drawer.zauber-drawer-open');
            const menu = menuButton();
            const active = document.activeElement;
            if (drawer && menu && (drawer.contains(active) || menu.contains(active))) {
                event.preventDefault();
                menu.click();
            }

            return;
        }

        if (!event.ctrlKey || event.altKey || event.metaKey || event.shiftKey ||
            (event.code !== 'BracketLeft' && event.key !== '[') || somethingIsOver()) {
            return;
        }

        if (narrow.matches) {
            // The drawer: its menu button opens and closes it (SectionLayout), the focus as the button leaves it
            const menu = menuButton();
            if (menu) {
                event.preventDefault();
                menu.click();
            }

            return;
        }

        if (navigation()) {
            event.preventDefault();
            setRail(!isRail());
        }
    });

    // The rail's Show navigation; the drawer's scrim (behind it, over the page), which closes the drawer as its menu
    // button does, the focus going back to the button
    document.addEventListener('click', event => {
        if (!(event.target instanceof Element)) {
            return;
        }

        if (event.target.closest('.zauber-sidebar-rail [data-zauber-sidebar-open]')) {
            setRail(false);
        } else if (event.target.closest('.zauber-scrim')) {
            menuButton()?.click();
        }
    });

    // ---- The divider ----
    const handleFrom = target => target instanceof Element ? target.closest('.zauber-sidebar-resizer') : null;

    let drag = null;

    document.addEventListener('pointerdown', event => {
        const handle = handleFrom(event.target);
        const sidebar = handle && sidebarOf(handle);
        if (!sidebar || event.button !== 0) {
            return;
        }

        event.preventDefault();
        drag = { handle, sidebar, pointerId: event.pointerId, left: sidebar.getBoundingClientRect().left, width: null, collapse: false };
        handle.setPointerCapture(event.pointerId);
        handle.classList.add('is-dragging');
        // Radzen animates the width; while dragging it follows the pointer instead
        sidebar.style.transition = 'none';
        document.body.style.userSelect = 'none';
        document.body.style.cursor = 'col-resize';
    });

    document.addEventListener('pointermove', event => {
        if (!drag || event.pointerId !== drag.pointerId) {
            return;
        }

        if ((event.buttons & 1) === 0) {
            // The button was released where no pointerup reached us (capture lost): the drag is over
            endDrag();
            return;
        }

        const wanted = event.clientX - drag.left;
        drag.width = clamp(wanted);
        // Past the narrowest width, towards the edge: letting go there collapses the navigation, which it shows
        drag.collapse = wanted < collapseBelow;
        drag.sidebar.classList.toggle('is-collapsing', drag.collapse);
        root.style.setProperty(widthProperty, `${drag.width}px`);
        describe(drag.handle);
    });

    const endDrag = () => {
        if (!drag) {
            return;
        }

        const { handle, sidebar, width, collapse } = drag;
        drag = null;
        handle.classList.remove('is-dragging');
        sidebar.classList.remove('is-collapsing');
        sidebar.style.transition = '';
        document.body.style.userSelect = '';
        document.body.style.cursor = '';
        if (collapse) {
            // The width it had before the drag comes back when it is opened again
            apply(readSaved());
            describe(handle);
            setRail(true);
        } else if (width != null) {
            write(widthKey, String(width));
        }
    };

    const endDragOf = event => {
        if (drag && event.pointerId === drag.pointerId) {
            endDrag();
        }
    };

    document.addEventListener('pointerup', endDragOf);
    document.addEventListener('pointercancel', endDragOf);
    // The divider was re-rendered or removed mid-drag
    document.addEventListener('lostpointercapture', endDragOf, true);

    document.addEventListener('dblclick', event => {
        const handle = handleFrom(event.target);
        if (handle) {
            setWidth(handle, null);
        }
    });

    document.addEventListener('keydown', event => {
        const handle = handleFrom(event.target);
        if (!handle) {
            return;
        }

        const width = widthOf(handle) ?? minWidth;
        const amount = event.shiftKey ? bigStep : step;
        switch (event.key) {
            case 'ArrowLeft':
                setWidth(handle, width - amount);
                break;
            case 'ArrowRight':
                setWidth(handle, width + amount);
                break;
            case 'Home':
                setWidth(handle, minWidth);
                break;
            case 'End':
                setWidth(handle, widest());
                break;
            case 'Enter':
                setWidth(handle, null);
                break;
            default:
                return;
        }

        event.preventDefault();
    });

    document.addEventListener('focusin', event => {
        const handle = handleFrom(event.target);
        if (handle) {
            describe(handle);
        }
    });

    // A divider the admin has just rendered gets its value at once, not only when it is focused: a focusable
    // separator must always say its value (WCAG 4.1.2, Roadmap D150). One cheap query per batch of changes.
    const describeNew = () => document.querySelectorAll('.zauber-sidebar-resizer:not([aria-valuenow])').forEach(describe);
    new MutationObserver(describeNew).observe(root, { childList: true, subtree: true });
    describeNew();
})();
