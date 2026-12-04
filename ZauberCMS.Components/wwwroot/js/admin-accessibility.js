// ZauberCMS admin (ZA-318, Docs/AdminUI.md "Accessibility"): what Radzen and Blazor leave to the page for keyboard and
// screen-reader users. Loaded at the end of <body> by App.razor for admin pages; it works on the whole document, so
// the components can be rendered again freely.
(() => {
    const focusableSelector = 'a[href], button:not([disabled]), input:not([disabled]):not([type="hidden"]), ' +
        'select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])';

    const usable = element => element instanceof HTMLElement && element.isConnected && !element.matches(':disabled') &&
        !element.closest('[inert], [aria-hidden="true"]') && element.getClientRects().length > 0;

    // On the page itself, or on an element that is gone
    const focusIsLost = () => {
        const active = document.activeElement;
        return !active || active === document.body || active === document.documentElement || !active.isConnected;
    };

    // 1. Removing an item from a list (a picker's "Remove …", a value, a tag, a content type's property). The control
    //    that removes it carries data-zauber-remove="kind", its list data-zauber-list (none: the page) and the list's
    //    add control data-zauber-list-add="kind". remember() is called while the control still has the focus (before
    //    a confirm), restore() once the item is rendered away: when the focus went with the item it goes to the next
    //    item's same control, else the previous one's, else the add control, else what follows the list. Blazor keeps
    //    a list's elements by position when it has no @key, so removing a row that is not the last keeps the focus
    //    where it is (on the same control, which now names the next item) and nothing is moved.
    const listOf = element => element.closest('[data-zauber-list]');
    let pending = null;

    // The loops below look again for a short while; a newer one, or the person pressing a key or the pointer, ends
    // the older one, so the focus is never put back after the person has moved on
    let watch = 0;
    const ownWatch = () => ++watch;
    for (const type of ['pointerdown', 'keydown']) {
        document.addEventListener(type, () => { watch++; }, true);
    }

    function nextFocusableAfter(element) {
        return Array.from(document.querySelectorAll(focusableSelector)).find(candidate =>
            !element.contains(candidate) && candidate.tabIndex >= 0 && usable(candidate) &&
            (element.compareDocumentPosition(candidate) & Node.DOCUMENT_POSITION_FOLLOWING)) ?? null;
    }

    function remember() {
        pending = null;
        const active = document.activeElement;
        const control = active instanceof Element ? active.closest('[data-zauber-remove]') : null;
        if (!control) {
            return;
        }

        const kind = control.getAttribute('data-zauber-remove');
        const list = listOf(control);
        const siblings = Array.from((list ?? document).querySelectorAll('[data-zauber-remove]')).filter(element =>
            element.getAttribute('data-zauber-remove') === kind && listOf(element) === list &&
            (element === control || usable(element)));
        const index = siblings.indexOf(control);
        const isAdd = element => element.getAttribute('data-zauber-list-add') === kind;
        const add = (list && Array.from(list.querySelectorAll('[data-zauber-list-add]')).find(isAdd)) ||
            Array.from(((list && list.parentElement) || document).querySelectorAll('[data-zauber-list-add]')).find(isAdd) ||
            null;
        pending = {
            control,
            // The side panel it is in: when the control is rendered away the panel holds the focus itself (ZA-360),
            // which is still lost for this
            panel: control.closest('[data-zauber-panel]'),
            next: siblings[index + 1] ?? null,
            previous: index > 0 ? siblings[index - 1] : null,
            add,
            after: list ? nextFocusableAfter(list) : null
        };
    }

    // A control rendered again meanwhile (its row re-created) is found by its id, when it has one
    const current = element => !element || element.isConnected ? element : (element.id ? document.getElementById(element.id) : null);

    // A Radzen confirm (a tag's "Remove …?") keeps the focus on its button until the dialog is taken away, after
    // the call that removed the item: look again for a short while, and stop once the focus is somewhere that stays
    const inClosingLayer = () => {
        const active = document.activeElement;
        return active instanceof Element && active.closest('.rz-dialog-wrapper, .rz-dialog, .rz-popup') !== null;
    };

    function restore() {
        const remembered = pending;
        pending = null;
        if (!remembered) {
            return;
        }

        const started = performance.now();
        const mine = ownWatch();
        const check = () => {
            if (mine !== watch) {
                return;
            }

            if (focusIsLost() || (remembered.panel && document.activeElement === remembered.panel)) {
                // The control itself when the item stayed (the confirm said no), else its neighbours
                const target = [remembered.control, remembered.next, remembered.previous, remembered.add, remembered.after]
                    .map(current).find(usable);
                if (target) {
                    target.focus();
                    // A grid may draw its rows once more as its data comes back (Radzen's LoadData): the control,
                    // found again by its id, keeps the focus (D432)
                    if (target.id) {
                        keep(target.id);
                    }
                }

                return;
            }

            // Still on the control: its item may be rendered away a little later (a grid that draws its rows once its
            // data is back, D432), so look again for a short while
            const onControl = remembered.control.isConnected && remembered.control.contains(document.activeElement);
            if ((inClosingLayer() || onControl) && performance.now() - started < 2000) {
                setTimeout(check, 50);
            }
        };
        check();
    }

    // A control whose row is drawn again after what it opened has closed (a list reloaded when its side panel closes,
    // GridRowName, Roadmap D432) takes the focus back, found by its id, when the focus was lost with its old element.
    // The new rows may be drawn a little after the call: look again for a short while. The focus is only moved when
    // it was lost, never taken from where the person has put it.
    function keep(id) {
        const started = performance.now();
        const mine = ownWatch();
        const check = () => {
            if (mine !== watch) {
                return;
            }

            if (focusIsLost()) {
                const target = id ? document.getElementById(id) : null;
                if (usable(target)) {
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

    window.zauberRemovalFocus = { remember, restore, keep };

    // 2. A Radzen list box with select-all (Multiple, AllowSelectAll is on by default) puts its SelectAllText only on a
    //    hidden input; the check box the keyboard reaches (role="checkbox") has no name (axe: aria-toggle-field-name).
    //    It is given that text: a list box with select-all sets SelectAllText="@L["shared_selectAll"]".
    const selectAllSelector = '.rz-listbox-header .rz-chkbox[role="checkbox"]';

    function nameSelectAllBoxes() {
        for (const box of document.querySelectorAll(selectAllSelector)) {
            const input = box.querySelector('input[aria-label]');
            const name = input ? input.getAttribute('aria-label') : null;
            if (name && box.getAttribute('aria-label') !== name) {
                box.setAttribute('aria-label', name);
            }
        }
    }

    // 3. Radzen's HTML editor puts a colour tool's title (Text colour, Background colour) on a wrapper round its colour
    //    picker; the picker itself (role="button") has no name (axe: aria-command-name; ZA-350, Roadmap D282). It is
    //    given the title, which Radzen's own text (and a site's radzen_ translation) sets.
    const editorColourSelector = '.rz-html-editor-toolbar [title] > .rz-colorpicker[role="button"]';

    function nameEditorColourPickers() {
        for (const picker of document.querySelectorAll(editorColourSelector)) {
            const name = picker.parentElement.getAttribute('title');
            if (name && picker.getAttribute('aria-label') !== name) {
                picker.setAttribute('aria-label', name);
            }
        }
    }

    // 4. Radzen's HTML editor toolbar gives every tool tabindex="-1", so the keyboard never reached it (ZA-438,
    //    Roadmap D287). It is made a toolbar as WAI-ARIA's pattern has it: one tool is in the Tab order (the first
    //    usable one, then the one last used), and the arrow keys, Home and End move between the tools. A tool's own
    //    popup (a colour picker's, a drop-down's list) keeps its keys.
    const toolbarSelector = '.rz-html-editor-toolbar';
    const toolSelector = 'button, .rz-colorpicker[role="button"]';
    const popupSelector = '.rz-popup, .rz-dropdown-panel, .rz-colorpicker-popup, [role="dialog"], [role="listbox"]';

    function toolsOf(toolbar) {
        return Array.from(toolbar.querySelectorAll(toolSelector)).filter(tool =>
            !tool.closest(popupSelector) && !tool.matches(':disabled') &&
            tool.getAttribute('aria-disabled') !== 'true' && tool.getClientRects().length > 0);
    }

    function makeToolbars() {
        for (const toolbar of document.querySelectorAll(toolbarSelector)) {
            if (toolbar.getAttribute('role') !== 'toolbar') {
                toolbar.setAttribute('role', 'toolbar');
                const name = toolbar.closest('.rz-html-editor')?.getAttribute('aria-label');
                if (name) {
                    toolbar.setAttribute('aria-label', name);
                }
            }

            // One tool in the Tab order: the one there already while it is usable, else the first usable one
            const tools = toolsOf(toolbar);
            if (tools.length === 0) {
                continue;
            }

            const current = tools.find(tool => tool.getAttribute('tabindex') === '0') ?? tools[0];
            for (const tool of toolbar.querySelectorAll(toolSelector)) {
                const tabIndex = tool === current ? '0' : '-1';
                if (!tool.closest(popupSelector) && tool.getAttribute('tabindex') !== tabIndex) {
                    tool.setAttribute('tabindex', tabIndex);
                }
            }
        }
    }

    document.addEventListener('focusin', e => {
        const tool = e.target instanceof Element ? e.target.closest(toolSelector) : null;
        const toolbar = tool && !tool.closest(popupSelector) ? tool.closest(toolbarSelector) : null;
        if (!toolbar) {
            return;
        }

        for (const other of toolbar.querySelectorAll(toolSelector)) {
            if (!other.closest(popupSelector)) {
                other.setAttribute('tabindex', other === tool ? '0' : '-1');
            }
        }
    });

    document.addEventListener('keydown', e => {
        if (!['ArrowRight', 'ArrowLeft', 'Home', 'End'].includes(e.key) || e.altKey || e.ctrlKey || e.metaKey) {
            return;
        }

        const tool = e.target instanceof Element ? e.target.closest(toolSelector) : null;
        const toolbar = tool && !tool.closest(popupSelector) ? tool.closest(toolbarSelector) : null;
        if (!toolbar) {
            return;
        }

        const tools = toolsOf(toolbar);
        const index = tools.indexOf(tool);
        const next = e.key === 'Home' ? 0
            : e.key === 'End' ? tools.length - 1
            : (index + (e.key === 'ArrowRight' ? 1 : -1) + tools.length) % tools.length;
        if (tools[next]) {
            e.preventDefault();
            tools[next].focus();
        }
    });

    // 5. Enter in a Radzen list box's filter box filters; it does not send the form round it (a side panel is a form
    //    whose Enter saves, Roadmap D443, and an editor page's EditForm saves the whole type). The browser's implicit
    //    submission is the key's default action: Radzen's own handling of the key is left as it is. The same for a
    //    list editor's new value (data-zauber-enter-adds, ListEditor and DictionaryEditor): Enter adds it, as
    //    Umbraco's multiple text string does, and does not save the page.
    document.addEventListener('keydown', e => {
        if (e.key === 'Enter' && e.target instanceof HTMLInputElement && e.target.form &&
            e.target.closest('.rz-listbox, [data-zauber-enter-adds]')) {
            e.preventDefault();
        }
    }, true);

    // 6. Tab leaves a Radzen DataGrid (ZA-652, WCAG 2.1.2). The grid (div.rz-data-grid-data, a Tab stop) has
    //    @onkeydown:preventDefault on a flag that starts true and is set again by an arrow, Page, Home, End, Enter or
    //    Space key (Radzen.Blazor 13.4, RadzenDataGrid.razor.cs): the browser applies it before the server sees the
    //    key, so a Tab on the grid, or on a link in one of its cells, did nothing. When a Tab in a grid was prevented
    //    and nothing moved the focus, it goes to the next Tab stop (Shift: the previous), as the browser would have
    //    taken it. The key still reaches Radzen and Blazor (nothing is stopped), and a filter popup's own focus trap,
    //    which moves the focus itself, is left alone.
    //    A Radzen tree (role="tree", its one Tab stop) has the same flag (RadzenTree's preventKeyPress, set by an arrow,
    //    Home, End, Enter or Space and cleared by the next other key on the server): after the arrow keys, Tab stayed
    //    on the tree (ZA-651, WCAG 2.1.2). It leaves it the same way.
    //    A Radzen select bar (div.rz-selectbar, its one Tab stop: every view bar, the content, type and media item
    //    workspaces' and the media folder's Grid | Table) has it too (RadzenSelectBar's preventKeyPress starts true, is
    //    set by an arrow, Home, End, Space or Enter and cleared by any other key on the server, Radzen.Blazor 13.4
    //    RadzenSelectBar.razor.cs): the first Tab on the bar, and the first after an arrow key, did nothing, so leaving
    //    it took two (ZA-1165, WCAG 2.1.1). It leaves it the same way, as Umbraco's view tabs never hold the Tab.
    const gridSelector = '.rz-data-grid-data, .rz-tree[role="tree"], .rz-selectbar';
    let tabFrom = null;
    document.addEventListener('keydown', e => {
        tabFrom = e.key === 'Tab' ? document.activeElement : null;
    }, true);

    function tabStop(from, step) {
        // Within the dialog or side panel the grid is in, whose own trap keeps the focus there
        const scope = from.closest('[role="dialog"], [aria-modal="true"]') ?? document;
        const stops = Array.from(scope.querySelectorAll(focusableSelector))
            .filter(candidate => candidate.tabIndex >= 0 && usable(candidate));
        const at = stops.indexOf(from);
        if (at >= 0) {
            return stops[at + step] ?? null;
        }

        // A part of the grid that is not a Tab stop itself (a cell Radzen focused): the stops either side of it
        return step > 0
            ? stops.find(candidate => from.compareDocumentPosition(candidate) & Node.DOCUMENT_POSITION_FOLLOWING &&
                !from.contains(candidate)) ?? null
            : stops.findLast(candidate => from.compareDocumentPosition(candidate) & Node.DOCUMENT_POSITION_PRECEDING) ?? null;
    }

    // On the window, after the document's listeners (Blazor's among them) have had the key
    window.addEventListener('keydown', e => {
        if (e.key !== 'Tab' || e.ctrlKey || e.altKey || e.metaKey || !e.defaultPrevented) {
            return;
        }

        const from = document.activeElement;
        if (from !== tabFrom || !(from instanceof HTMLElement) || !from.closest(gridSelector)) {
            return;
        }

        tabStop(from, e.shiftKey ? -1 : 1)?.focus();
    });

    // 6b. The navigation drawer at 768px and below is modal: the page behind it is inert (SectionLayout), so Tab on its
    //     last stop went nowhere. It goes round, the dialog pattern: Tab on the last to the first, Shift+Tab on the
    //     first to the last (ZA-727). From the key's own target, so a Tab section 6 has already moved is not moved
    //     twice; a tree's Tab that Radzen prevented (section 6) included.
    const narrowWindow = window.matchMedia('(max-width: 768px)');
    window.addEventListener('keydown', e => {
        if (e.key !== 'Tab' || e.ctrlKey || e.altKey || e.metaKey || !narrowWindow.matches) {
            return;
        }

        const drawer = document.querySelector('#zauber-drawer.zauber-drawer-open');
        const from = e.target;
        if (!drawer || !(from instanceof Element) || !drawer.contains(from)) {
            return;
        }

        const stops = Array.from(drawer.querySelectorAll(focusableSelector))
            .filter(candidate => candidate.tabIndex >= 0 && usable(candidate));
        const edge = e.shiftKey ? stops[0] : stops[stops.length - 1];
        if (stops.length > 0 && edge === from) {
            e.preventDefault();
            (e.shiftKey ? stops[stops.length - 1] : stops[0]).focus();
        }
    });

    // 7. The skip link (SectionLayout, guide §9, R2.2): "Skip to content" moves the focus to the page's main region
    //    (role="main", tabindex="-1"), so the next Tab is the page's first control. Blazor's router would take the
    //    link's #fragment as a navigation (it changes the address and only scrolls), so the click is taken here first,
    //    in the capture phase: no navigation, nothing for an unsaved-changes guard to ask about.
    document.addEventListener('click', e => {
        const skip = e.target instanceof Element ? e.target.closest('a.zauber-skip[href^="#"]') : null;
        const main = skip && document.getElementById(skip.getAttribute('href').slice(1));
        if (!main) {
            return;
        }

        e.preventDefault();
        main.focus();
    }, true);

    // 7b. On route navigation (SectionLayout, guide §9, ZA-1557): move focus to the new view's main region unless
    //     the new page already placed focus inside main or an open dialog holds focus.
    window.zauberFocusMainIfOutside = id => {
        const main = document.getElementById(id);
        if (!main) {
            return;
        }

        const active = document.activeElement;
        if (active && (active === main || main.contains(active) || active.closest?.('[role="dialog"]'))) {
            return;
        }

        main.focus();
    };

    // 8. Keys a control's own script used to add once it had loaded, an import and a round trip after the control was
    //    drawn: a key pressed before that was lost (ZA-747). This script is in the page before any of the admin is
    //    drawn (it is not prerendered), so they are taken here, for the whole document, from the first render.
    //
    // 8a. A menu button, the page's "Actions" and the header's account button (Roadmap D224, D283): the arrow keys
    //     down and up open its menu when closed, as Enter and Space do (WAI-ARIA's menu button pattern). The button is
    //     pressed; where the menu opens is the component's (it waits for its script for that). When the menu is already
    //     open (aria-expanded="true"), ArrowDown/ArrowUp must not click the trigger again — that would toggle it closed
    //     while focus is still transferring into the menu (ZA-1570).
    document.addEventListener('keydown', e => {
        if ((e.key !== 'ArrowDown' && e.key !== 'ArrowUp') || e.altKey || e.ctrlKey || e.metaKey || e.defaultPrevented) {
            return;
        }

        const button = e.target instanceof Element ? e.target.closest('[data-zauber-actions], [data-zauber-profile]') : null;
        if (button instanceof HTMLButtonElement && !button.disabled) {
            e.preventDefault();
            if (button.getAttribute('aria-expanded') !== 'true') {
                button.click();
            }
        }
    });

    // 8b. A tree (BaseTree, Roadmap D155): the Menu key or Shift+F10 opens the focused node's context menu, as a
    //     right-click does. Radzen keeps the focus on the tree and points aria-activedescendant at the focused node;
    //     the node's own contextmenu handler (Radzen's ItemContextMenu, which opens ZauberCMS's menus) is reached by
    //     giving it the event, at the node.
    const treeOf = element => element instanceof Element && element.getAttribute('role') === 'tree' &&
        element.closest('.zauber-tree') ? element : null;

    const openForFocusedNode = tree => {
        const id = tree.getAttribute('aria-activedescendant');
        const node = (id && document.getElementById(id)) || tree.querySelector('.rz-treenode-content.rz-state-focused');
        if (!node || !tree.contains(node)) {
            return false;
        }

        const rect = node.getBoundingClientRect();
        node.dispatchEvent(new MouseEvent('contextmenu', {
            bubbles: true,
            cancelable: true,
            view: window,
            clientX: Math.round(rect.left + Math.min(24, rect.width / 2)),
            clientY: Math.round(rect.bottom)
        }));
        return true;
    };

    let openedByKeyAt = 0;
    document.addEventListener('keydown', e => {
        const tree = (e.key === 'ContextMenu' || (e.key === 'F10' && e.shiftKey)) ? treeOf(e.target) : null;
        if (tree && openForFocusedNode(tree)) {
            e.preventDefault();
            openedByKeyAt = performance.now();
        }
    });

    // The browser's own event for those keys arrives on the tree itself, the focused element, not on a node: the
    // node's menu opens once, and the browser's never. A right-click on the tree's empty space is the mouse's
    // (button 2): it is left alone
    document.addEventListener('contextmenu', e => {
        const tree = e.button !== 2 ? treeOf(e.target) : null;
        if (tree) {
            e.preventDefault();
            if (performance.now() - openedByKeyAt > 1000) {
                openForFocusedNode(tree);
            }
        }
    });

    // 8c. A tree row's "…" or "+" (TreeNodeActions, R2.6) opens its menu below the button. The press reaches the
    //     server after the browser has handled it, so the button pressed last in each tree is marked here, and the
    //     tree's script reads its corner from the mark (BaseTree.razor.js lastActionAnchor).
    document.addEventListener('click', e => {
        const button = e.target instanceof Element ? e.target.closest('[data-zauber-node-action]') : null;
        const host = button?.closest('.zauber-tree');
        if (!host) {
            return;
        }

        host.querySelectorAll('[data-zauber-pressed]').forEach(pressed => pressed.removeAttribute('data-zauber-pressed'));
        button.setAttribute('data-zauber-pressed', '');
    }, true);

    // 8d. Enter in a sort order box of a content type's Reorder view (ContentTypeReorder, D330) sets the number and
    //     moves the row; it does not send the page's form, which would save the whole type.
    document.addEventListener('keydown', e => {
        if (e.key === 'Enter' && e.target instanceof HTMLInputElement && e.target.closest('.zauber-reorder')) {
            e.preventDefault();
            e.target.dispatchEvent(new Event('change', { bubbles: true }));
        }
    });

    // 8e. The Image Cropper (D244): its keys are the component's own (.NET moves the focal point or a crop's area);
    //     their defaults go here (ZA-751). The arrow and +/- keys on the focal point or a crop's area do not scroll the
    //     page or the side panel, and Escape on a crop's area ends its editing without closing the panel the editor is
    //     in (the panel leaves an Escape that was handled alone, D154). In the capture phase: the panel's listener is on
    //     its dialog, which a key in it reaches before the document.
    const cropperKeys = ['ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown', '+', '=', '-', '_'];
    document.addEventListener('keydown', e => {
        const target = e.target instanceof Element && e.target.closest('.zauber-cropper') ? e.target : null;
        if (!target) {
            return;
        }

        const escapeOnArea = e.key === 'Escape' && target.closest('.zauber-cropper-move');
        const moveOrResize = cropperKeys.includes(e.key) && target.closest('[data-cropper-keys]');
        if (escapeOnArea || moveOrResize) {
            e.preventDefault();
        }
    }, true);

    // 8f. WCAG 2.4.11 (ZA-1555): when Tab focuses a taller control (e.g. a multiline <textarea>) inside a workspace
    //     or side-panel scroll container, Chromium only scrolls the caret into view, leaving the bottom of the control
    //     and its focus ring clipped behind the sticky footer on short/mobile viewports. If the whole control fits in
    //     the scrollport, bring its full box into view (honouring scroll-padding-block).
    let tabbing = false;
    document.addEventListener('keydown', e => {
        tabbing = e.key === 'Tab' && !e.ctrlKey && !e.altKey && !e.metaKey;
    }, true);
    document.addEventListener('pointerdown', () => { tabbing = false; }, true);
    document.addEventListener('focusin', e => {
        if (!tabbing || !(e.target instanceof HTMLElement)) {
            return;
        }

        const scroller = e.target.closest('.zauber-ws-scroll, .zauber-panel-body');
        if (!scroller) {
            return;
        }

        const sr = scroller.getBoundingClientRect();
        const tr = e.target.getBoundingClientRect();
        if (tr.height > 0 && tr.height <= sr.height && (tr.top < sr.top || tr.bottom > sr.bottom)) {
            e.target.scrollIntoView({ block: 'nearest', inline: 'nearest' });
        }
    });

    // 8g. Clicking a menu button (Actions, a tree row's "…", a group's "…", a row menu, or the account button)
    //     while its Radzen context menu is already open toggles the menu closed instead of flashing it open again
    //     (ZA-1570). Radzen closes its context menu on mousedown (firing OnClose on the server), so by the time
    //     the matching pointer click arrives, Blazor would otherwise reopen it. Capture the expanded trigger on
    //     pointerdown/mousedown before Radzen closes the menu, then suppress the matching pointer click in the
    //     capture phase so it never reaches Blazor or bubbles to a parent tree row. Buttons with a live
    //     aria-controls target (e.g. the publish split-button menu) manage their own toggle and are left alone.
    let closingMenuTrigger = null;
    const isOpenContextMenu = () => {
        for (const menu of document.querySelectorAll('.rz-context-menu')) {
            if (menu instanceof HTMLElement && menu.getClientRects().length > 0 &&
                getComputedStyle(menu).visibility !== 'hidden') {
                return true;
            }
        }

        return false;
    };

    const recordClosingTrigger = e => {
        if (e.button !== 0) {
            closingMenuTrigger = null;
            return;
        }

        const button = e.target instanceof Element
            ? e.target.closest('button[aria-haspopup="menu"][aria-expanded="true"]')
            : null;
        const controls = button?.getAttribute('aria-controls');
        if (button && (!controls || !document.getElementById(controls)) && isOpenContextMenu()) {
            closingMenuTrigger = button;
        } else {
            closingMenuTrigger = null;
        }
    };

    document.addEventListener('pointerdown', recordClosingTrigger, true);
    document.addEventListener('mousedown', e => {
        if (!closingMenuTrigger) {
            recordClosingTrigger(e);
        }
    }, true);

    document.addEventListener('click', e => {
        const trigger = closingMenuTrigger;
        closingMenuTrigger = null;
        if (!trigger || e.detail === 0) {
            return;
        }

        const button = e.target instanceof Element ? e.target.closest('button') : null;
        if (button === trigger) {
            e.preventDefault();
            e.stopImmediatePropagation();
            e.stopPropagation();
        }
    }, true);

    document.addEventListener('keydown', () => { closingMenuTrigger = null; }, true);

    // 9. Radzen focus-restore guards (context menus and dialogs):
    //    (a) When a context menu item closes the menu and opens a side panel (Import…, Create folder…, Move…) or a
    //        Radzen confirm dialog, Radzen's asynchronous closePopup -> restoreContextMenuFocus calls can arrive AFTER
    //        the panel or dialog has rendered and taken focus, ripping focus back to the opener button behind the
    //        modal layer. Skip restoring focus when a panel is arriving or a modal layer above the invoker is open.
    //    (b) In Blazor, child OnAfterRenderAsync runs before parent OnAfterRenderAsync, so confirm hosts (AdminConfirm,
    //        CloseAllBlockPanelsConfirm) often focus their Cancel/Stay button inside .rz-dialog-content before
    //        Radzen.openDialog captures document.activeElement as dialogInvokerElement (which Radzen skips when focus
    //        is already inside .rz-dialog-content). Fall back to the last focus outside dialogs/menus so Escape and
    //        Cancel always restore focus to the opener immediately.
    const isVisibleLayer = el => el instanceof HTMLElement && el.isConnected &&
        el.getClientRects().length > 0 && getComputedStyle(el).visibility !== 'hidden';

    const activeModalLayer = () => {
        const dialogs = Array.from(document.querySelectorAll('.rz-dialog-wrapper')).filter(isVisibleLayer);
        if (dialogs.length > 0) {
            return dialogs[dialogs.length - 1];
        }

        const panels = Array.from(document.querySelectorAll('[data-zauber-panel]:not([data-zauber-panel-closing])'))
            .filter(isVisibleLayer);
        return panels.length > 0 ? panels[panels.length - 1] : null;
    };

    const outsideDialogs = el => el instanceof Element && el !== document.body && el !== document.documentElement &&
        !el.closest('.rz-dialog-wrapper, .rz-dialog, .rz-popup, .rz-context-menu, [role="menu"]') ? el : null;
    let lastFocusOutsideDialogs = outsideDialogs(document.activeElement);
    document.addEventListener('focusin', e => {
        const candidate = outsideDialogs(e.target);
        if (candidate) {
            lastFocusOutsideDialogs = candidate;
        }
    }, true);

    function patchRadzenFocus() {
        const radzen = window.Radzen;
        if (!radzen || radzen.__zauberFocusPatched) {
            return;
        }

        radzen.__zauberFocusPatched = true;

        if (typeof radzen.restoreContextMenuFocus === 'function') {
            const origRestoreContextMenuFocus = radzen.restoreContextMenuFocus;
            radzen.restoreContextMenuFocus = function (id) {
                const invoker = radzen[id + 'contextMenuInvoker'];
                const arriving = document.documentElement.hasAttribute('data-zauber-panel-arriving');
                const layer = activeModalLayer();
                const blockedByModal = arriving || (layer && (!(invoker instanceof Element) || !layer.contains(invoker)));
                const inertInvoker = invoker instanceof Element && !!invoker.closest('[inert], [aria-hidden="true"]');
                if (blockedByModal || inertInvoker) {
                    radzen[id + 'contextMenuInvoker'] = null;
                    const popup = document.getElementById(id);
                    if (popup) {
                        delete popup.__contextMenuClosedOnScroll;
                    }

                    return;
                }

                return origRestoreContextMenuFocus.apply(this, arguments);
            };
        }

        if (typeof radzen.openDialog === 'function') {
            const origOpenDialog = radzen.openDialog;
            radzen.openDialog = function () {
                if (!radzen.dialogInvokerElement) {
                    const active = document.activeElement;
                    const activeInOverlay = !active || active === document.body || active === document.documentElement ||
                        (active instanceof Element && !!active.closest('.rz-dialog-wrapper, .rz-dialog, .rz-popup, .rz-context-menu, [role="menu"]'));
                    if (activeInOverlay && lastFocusOutsideDialogs && lastFocusOutsideDialogs.isConnected) {
                        radzen.dialogInvokerElement = lastFocusOutsideDialogs;
                    }
                }

                return origOpenDialog.apply(this, arguments);
            };
        }

        if (typeof radzen.restoreDialogInvokerFocus === 'function') {
            const origRestoreDialogInvokerFocus = radzen.restoreDialogInvokerFocus;
            radzen.restoreDialogInvokerFocus = function () {
                const invoker = radzen.dialogInvokerElement;
                if (invoker && !invoker.isConnected && invoker.id) {
                    const replacement = document.getElementById(invoker.id);
                    if (replacement) {
                        radzen.dialogInvokerElement = replacement;
                    }
                }

                const target = radzen.dialogInvokerElement;
                if (target instanceof Element && (!usable(target) || target.closest('[inert], [aria-hidden="true"]'))) {
                    const tree = target.isConnected ? target.closest('[role="tree"]') : null;
                    radzen.dialogInvokerElement = null;
                    if (tree && usable(tree)) {
                        tree.focus({ preventScroll: true });
                    }

                    return;
                }

                return origRestoreDialogInvokerFocus.apply(this, arguments);
            };
        }
    }

    patchRadzenFocus();
    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', patchRadzenFocus, { once: true });
    }
    window.addEventListener('load', patchRadzenFocus, { once: true });

    let scheduled = false;
    const schedule = () => {
        if (scheduled) {
            return;
        }

        scheduled = true;
        requestAnimationFrame(() => {
            scheduled = false;
            nameSelectAllBoxes();
            nameEditorColourPickers();
            makeToolbars();
        });
    };

    // A tool that becomes disabled (Undo with nothing to undo) leaves the Tab order to another: "disabled" is watched too
    new MutationObserver(schedule).observe(document.body ?? document.documentElement,
        { childList: true, subtree: true, attributes: true, attributeFilter: ['disabled'] });
    schedule();
})();
