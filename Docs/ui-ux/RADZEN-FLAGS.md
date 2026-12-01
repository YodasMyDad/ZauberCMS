# Radzen flags: what the Stage 1 design needs from Radzen.Blazor 13.4.0

> **Status (30 Nov 2026 review):** every flag here now has a decision in [ROADMAP.md](ROADMAP.md) → "Decision register". Where this file says "awaiting Lee" or "recommend", the register wins.
>
> **1 Dec 2026:** the design track is finished. Every screen is drawn and approved (L-8), and the mock-ups are frozen: a later change to `mockups/css`, `tokens/` or the app's CSS never re-renders them (`mockups/src/README.md`). So drift after a Radzen upgrade or a CSS change is caught by Playwright snapshots of the real admin (guide §14), never by the mock-ups. Flags 29–35 below cover what the later batches need from Radzen.

Every screen here is drawn on the **unchanged free Standard theme** (`standard.css` / `standard-dark.css` from the 13.4.0 nupkg, vendored in `mockups/vendor/`). The markup was harvested from a static render of real Radzen components. Our styling is `tokens/overrides.css`: 228 `--rz-*` variables set from `--zauber-*` tokens, plus a 126-line selector layer with **no `!important`** (its last 7 lines are the dark-only variable re-points of flag 28).

**No premium theme is needed.** Only `standard*.css` is vendored and nothing references Material 3, Fluent or Zen (audit L2).

Target branch: `rework-2026`. Effort labels are relative only (S / M / L); no time estimates.

## Cross-check against the audit's Radzen limits ([history/AUDIT.md](history/AUDIT.md) §8)

| Audit | What the design does | Status | Dev effort |
|---|---|---|---|
| **L1** Tree: no row-action slot, `aria-activedescendant`, focus loss (ZA-472) | "…" and "+" are `RadzenButton`s inside the `RadzenTreeLevel` template, shown on `:hover` / `:focus-within` (and on touch, always). Indent is pure CSS on `[aria-level]`, so rows run full width and the tree keeps Radzen's keyboard model. | **Works with a caveat.** The template renders inside the node's `<label>`; a click on a button inside it must call `stopPropagation` so it doesn't also select the node. The buttons must be `tabindex="-1"` and reachable via a key (Shift F10 / context-menu key) because focus sits on the tree, not the row. ZA-472 is unchanged by this design; raising it upstream still needs Lee's OK. | M |
| **L2** Premium themes are paid | Free Standard base + tokens. | **Resolved.** Lee confirmed (30 Nov 15:40). | — |
| **L3** `OpenSideAsync` is single-panel | Drawn since: one shell at one width, `min(1200px, window − 64px)` (L-6, `s05-*`), stacked 64px a level with peeks; at ≤768 a full-screen sheet with no peeks, the breadcrumb's "…" opening a sheet of the hidden levels (`bl-24`, `bl-25`). Keep the Blazored.Modal stack inside one `AdminSidePanel` shell on the same tokens (R3.1). | **Decided** (M0.7, RV-36). | M |
| **L4** Overrides are fragile | Variables first (228 `--rz-*`). The selector layer covers buttons (sentence case, outlined secondary, text tertiary, split hairline), underline tabs, tree rows, inputs, badges, breadcrumb, menu rows, select bar and reduced motion, all in one file with a version note. Since M0.9 the shared mock-up files (`mockups/css/`) have **no** `!important`: the split menu row's `padding-block: 0` wins by order, and the unused `.rz-menuitem.zauber-danger` rule is gone. A destructive menu item is red through our own menu markup (`.zauber-menu .item.danger`, RV-23). A few batch files still carry `!important` (`screens-05-12/css/zauber-screens.css`, `admin/css/zauber-b5.css`); they are mock-up only, and the product has none (guide hard rule 6). | **Needs** Playwright visual snapshots of the real admin's states in CI (guide §14) so a Radzen upgrade shows drift. The frozen mock-ups are not re-rendered for this. | S |
| **L5** Layout divs have no landmarks; fixed 768px breakpoint | Skip link, then `role="banner"`, `role="navigation"` + `aria-label`, `role="main"` passed via `@attributes`. The mobile shell uses Radzen's own breakpoint (`max-width: 768px`, the same query as `.rz-sidebar-responsive`) and `rz-sidebar-expanded` for the open drawer, so `@bind-Expanded` drives it. The scrim is our own element, a sibling of `RadzenLayout`. | **Works.** | S |
| **L6** SplitButton popup opens downward; no separators | The Save and publish menu is drawn **opening upward** from the footer, with no separator: Unpublish sits last (ROADMAP RV-24). | **Verify in the browser.** Radzen positions popups to fit the viewport, so at the bottom it should flip up. If it doesn't, use `RadzenButton` + `ContextMenuService` (already used by `EntityActionsMenu`). Separators: a disabled item restyled as a hairline, or a `RadzenMenu` divider. | S–M |
| **L7** DataGrid has no card view / bulk bar | The media grid is drawn (`s07-a`, M6.4) on `RadzenDataList` (flag 20), the table on `RadzenDataGrid` (`s07-b`). The bulk bar stays parked (B7). | **Decided** for the grid; bulk parked. | S–M |
| **L8** Material Symbols only | One set: Material Symbols Outlined, weight 400, 20px (18px in the tree and menus). No second icon font. | **Resolved.** | — |

## New flags from the Stage 1 design

1. **Property groups are visual only** (Lee, 30 Nov 15:40). The data model has tabs, not groups, so **each existing content-type tab renders as one card** (`RadzenCard` + our row markup), with hairlines between properties. No group headings are invented and there's **no data-model change**. If groups land later, each becomes its own headed card in the same pattern. Dev effort: S.
2. **Dark-mode glue.** The token values switch on `:root[data-zauber-theme="dark"]`. Dev must set that attribute from the same cookie/setting that swaps `standard.css` for `standard-dark.css`, in the same render, or dark pages flash light tokens. One line in the layout. Dev effort: S.
3. **Workspace views as `RadzenSelectBar`** (Content | Info, icon + label). It replaces the second row of tabs so there's never two underline indicators stacked. Its selected look (tint + accent edge) is in the layer.
4. **Content-type tabs as underline tabs.** `RadzenTabs` Standard draws boxed tabs; the layer turns them into underline tabs with a 2px indicator and an error-count badge in the tab template.
5. **Name field** is a `RadzenTextBox` with a borderless display style (22px / 600) that shows a border on hover and focus. On mobile it truncates; a two-line auto-growing field is not stock Radzen (weak spot).
6. **Sticky footer action bar** sits outside the scrolling card area, full width of the workspace, 64px. `scroll-padding-bottom` on `html` and the workspace scroll container keeps focused fields clear of it (SC 2.4.11).
7. **Tree entity menu** uses `ContextMenuService` with our menu markup (title row, 32px items as drawn, separators, the destructive item last and red; guide §6.13). It's anchored to the row's "…" button.
8. **Rich text editor.** `RadzenHtmlEditor`'s toolbar needs restyling to the flat toolbar drawn (one row, 32px icon buttons, group separators, a paragraph-format select). Selector work inside the editor; snapshot it. Dev effort: M.
9. **Inter font.** Inter Variable already ships in Radzen (`_content/Radzen.Blazor/fonts/InterVariable.woff2`). The layer declares `@font-face` for it, so nothing new is downloaded or licensed.
10. **Checkbox, switch, inputs, badges** are themed purely through `--rz-*` variables (e.g. `--rz-checkbox-checked-*`). No selector overrides were needed for the checkbox.
11. **Hover states go darker, not lighter,** in dark mode on primary/positive/danger (contrast fixes in `contrast.md`). Radzen's default white hover gradient on buttons is switched off in the layer.
12. **Mobile tree rows are 44px**, and each row shows its "…" as a 44px target (no hover on touch); "+" moves into that menu. This is a media-query rule on the same tree markup. If a content type has more tabs than fit at 390px, the tab row needs horizontal scroll, and the underline indicator must then sit inside the scroll box (it's drawn 1px below the nav today).

## Decisions for the Development Manager

- Accept the `RadzenTreeLevel` template approach for row actions (L1), including `stopPropagation` and the keyboard route to the menu, or ask for the composed-tree fallback.
- Add the `data-zauber-theme` glue (flag 2).
- Agree a sidebar default of 296px, resizable 240–480px, with a tooltip showing the full node name on truncation.
- Scope the `RadzenHtmlEditor` restyle (flag 8).
- When (if) a property-groups data model lands, so the one-card-per-tab layout can split into headed group cards.
- Whether to raise ZA-472 upstream (needs Lee's OK).
- Verify the split-button menu flips upward in the browser (L6).

**Dev Manager's calls (30 Nov 16:09):** tree actions go in the `RadzenTreeLevel` template; add the dark-mode glue; sidebar 296px, resizable 240–480 with tooltips; `RadzenHtmlEditor` restyle is Phase 3; real property-group data is out of scope; ZA-472 held; context menus list only actions ZauberCMS has (applied to the Stage 1 mock-ups).

## Block list editor (batch 2, 30 Nov)

Full detail, backend scope and Dev decisions: `mockups/blocklist/FLAGS.md`.

13. **No stacked side panels in Radzen.** `DialogService.OpenSideAsync` opens one side dialog. Keep Blazored.Modal `OpenSidePanel` (exists, one child `ContentEditScope` per level) and restyle it as the shared panel shell (K04): one width (L-6; the sizes are gone), a 64px peek a level for up to 3 parents (M0.7), breadcrumb with "…", level chip. Dev effort: M.
14. **No sortable list.** Reorder stays on today's HTML5 drag in `BlockListItem` / `BlockListDropZone`, restyled (lifted ghost, dashed drop slot). A keyboard grab mode on the handle (Space, arrows, Esc) is new component code; Move up / Move down already exist. Dev effort: M.
15. **Catalogue is our own markup.** Radzen has no card picker. `RadzenTextBox` for search, plain cards with an arrow-key grid, `RadzenTabs` for Create new / Clipboard (deferred, B1: not built). Dev effort: S–M.
16. **Panel tabs, switch and segmented controls are stock:** `RadzenTabs` (the element type's own tabs), `RadzenSwitch` (Published), `RadzenSelectBar` (the Content \| Settings view switch in the panel's title row, its own row at ≤768, RV-36; e.g. Align). Restyled by the Stage 1 layer.
17. **Delete confirm:** superseded by R3.9, our own confirm component on `DialogService` (Radzen's `Confirm` can't make OK red or set the first focus; guide §6.6). Focus starts on Cancel.
18. **Row ⋮ menu** needs a small menu component (or `ContextMenuService` anchored to the button, as the tree does). Same markup as the tree menu.
19. **Previews** stay as today's server-rendered HTML in a shadow root; the expand/collapse wrapper and 300 ms skeleton are ours.

## Screens 5–12 (batch 3, 30 Nov)

Full detail, backend scope (B7) and Dev decisions: `mockups/screens-05-12/README.md`.

20. **Media grid view isn't a DataGrid.** `RadzenDataGrid` has no card layout. Use `RadzenDataList` (or a plain CSS grid) fed by the same paged query as today's grid. Keep the DataGrid for the Table view. A `RadzenSelectBar` switches between the two. Dev effort: S–M.
21. **No bulk-selection bar in Radzen.** It's our own sticky bar over the grid. Card checkboxes are `RadzenCheckBox`. The DataGrid's own `SelectionMode.Multiple` can drive the Table view. Needs B7 for the actions.
22. **Toasts** stay on `NotificationService` and are restyled through the layer: a left tone bar, title plus one line, a close button. No action buttons are drawn. Position and timing were settled later (RV-32, guide §6.7): bottom right above a workspace footer, 6 s for success and info (held while hovered or focused), sticky for warning and error (`Duration = null`).
23. **Confirm dialogs:** superseded by R3.9's own confirm component (flag 17); the verb on the OK button and Cancel first still hold. Restyle `.rz-dialog`: one shared class, centred on desktop, docked to the bottom with full-width buttons at ≤768. Radzen positions `.rz-dialog` absolutely; the layer overrides that inside our wrapper.
24. **Sign-in page** is in `BlankLayout`, outside the Radzen shell, so it has a plain two-column grid. Inputs are stock `RadzenTextBox`, `RadzenPassword`, `RadzenCheckBox` and `RadzenButton`, at 44px.
25. **Reorder sort order** uses `RadzenNumeric` (as today) at 64px, centred, with tabular numbers. Drag stays on today's HTML5 handlers, and keyboard lift is new code, as in flag 14.
26. **Type views and Grid/Table** use `RadzenSelectBar`, restyled as the Stage 1 view bar (icon plus label, 36px; 44px on touch).
27. **Side panel sizes:** superseded by one width for every panel (L-6, 1 Dec; L3 above). At ≤768 a panel is a full-screen sheet.

## Dark theme rework (Lee, 1 Dec 2026: "more like shadcn dark")

The dark token values are now shadcn/ui's zinc dark set (`tokens/tokens.md` → "Dark mode layering"). Almost all of it is
tokens. The `--rz-*` map in `tokens.json` is shared by both modes, so where only dark needs a different Radzen variable,
the layer sets it under `:root[data-zauber-theme="dark"]` (end of `tokens/src/layer.css`):

28. **Dark-only Radzen variables.** Snapshot both in dark.
    - `--rz-header-border` → a `color-divider` hairline. In dark the `RadzenHeader` is the page background (`#09090B`),
      so its bottom edge needs the hairline shadcn's site header has. Light keeps `none` (its ink header stands out on
      its own).
    - `--rz-grid-stripe-background-color` → `color-surface-alt`. `standard-dark` stripes `RadzenDataGrid`'s alternating
      rows with `--rz-base-900`, which is now the page black, so a grid on a card would get near-black bands. Dark now
      stripes as faintly as light does (Radzen's own `#f7f8fb` on white). No mock-up shows striped rows; this guards the
      default `AllowAlternatingRows="true"`.

## Later batches (1 Dec 2026: M4–M8, M0.9)

Full detail: each batch README and the decision register (RV-35–RV-47).

29. **Uploads use Blazor's `InputFile`, not `RadzenUpload`.** The drop target is the whole folder view or panel, with an outlined Upload button as the keyboard path; files upload on drop, one at a time, each Waiting, Uploading… and Uploaded, never a percentage, so no `RadzenProgressBar` value (RV-41; `s07-d`, `s07-g`, `media/g06-c`, `editors/e05-d`). The type import panel uses `InputFile` too (`types/t36-c`). Dev effort: S.
30. **No column filter pop-ups.** Every grid sets `AllowFiltering` off and has one toolbar `RadzenTextBox` filter, none at 390; columns sort only where the server sorts (RV-43, RV-46). Row actions are a "…" `RadzenButton` in a template column opening `ContextMenuService` (RV-46). Dev effort: S.
31. **Section dashboards.** `SectionDashboards` renders `RadzenTabs` only for two or more dashboards; one renders straight under the header (RV-45, R8.2). Dev effort: S.
32. **Chips multi-select.** `RadzenDropDown` with `Multiple` and `Chips` is restyled as `.zauber-chips` (Dropdown list, Tags, the component picker, Allowed child content types). Dev effort: S.
33. **Block panel view switch.** A `RadzenSelectBar` in the side panel's title row (flag 16); the panel breadcrumb folds at ≤768 and its "…" opens a sheet of the hidden levels: our own markup (RV-36). Dev effort: S–M.
34. **Installer before install.** With no database there are no static files, so the installer can't load Radzen's CSS, `zauber-theme.css` or the icon font; serve those few files from the installer middleware, or inline the subset (R8.5). Dev effort: S.
35. **Shared classes are the spec** (RV-47). The product's `zauber-components.css` takes the mock-ups' shared classes (guide §6) with no `!important`; where two batches draw one thing two ways, RV-47 names the look to build.
