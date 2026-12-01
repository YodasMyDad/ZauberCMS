# Batch 3: Stage 1 screens 5–12 (history/AUDIT.md §7)

> **Status (30 Nov 2026 review):** what must be redrawn before a build, and why, is in [REVIEW.md](../../REVIEW.md) and the M-tasks in [ROADMAP.md](../../ROADMAP.md). Superseded and deferred pages are in the `*-superseded/` and `*-deferred/` folders.

Design Manager, 30 Nov 2026. **Specs only.** Nothing here is built, uploaded, pushed or posted.
This batch uses the Stage 1 system unchanged: Radzen.Blazor 13.4.0 Standard theme, `../../tokens/overrides.css`, `../css/zauber-components.css`, and the block list panel shell `../blocklist/css/zauber-blocks.css`. The new CSS for this batch is in `css/zauber-screens.css`.
There are 32 pages, each in light and dark. That makes 64 HTML files and 64 PNGs (`png/<page>-<theme>@1x.png`; @2x renders are made on demand and not committed); the parked `s07-e` (2 HTML, 2 PNGs) is in `html-deferred/` and `png-deferred/`, the other 31 in `html/` and `png/` (`s12-g` added in M3.7). `png-before/` (moved from `png/before/` in the 30 Nov review) holds 29 files: the 8 s06 first-redo before copies (`*-round1-before-*`, renamed so they no longer share names with the current pages), one comparison image, the 8 s06 second-round before copies (`*-round2-before-*`), the 4 s11-a copies from before the Default language fix (`s11-a-global-settings-dlang-before-{light,dark}@{1x,2x}.png`), the 4 s11-a copies from before the API keys fix (`s11-a-global-settings-apikeys-before-*`), and 4 s12-f copies (`s12-f-save-error-toast-s11-before-*`).
- Desktop pages render at 1440×900.
- Pages with `mobile-390` in the name render at 390×844.
- Pages with `sheet` in the name render at full page height.

## M3.3 and M3.7: feedback and states (1 Dec 2026)
Redrawn for P3 (ROADMAP M3.3, M3.7; decision RV-32); awaiting Lee's review. Build notes and strings are in
[`../workspace/README.md`](../workspace/README.md) (R3.2, R3.3, R3.9).
- **New `s12-g-states-kit-sheet`** (K02, R3.3; `css/zauber-states.css`): the content footer's Save and Save and publish idle,
  busy and success; the one Save of `AdminFooterActions` (Cancel disabled while it saves); the footer at 390; the inline
  error with Retry; which message for which failure; skeleton timing (nothing for 300 ms, then the skeleton, then the rows
  at the same heights).
- **`s12-a`:** four real toasts (a page saved; Actions on an item that has none; the open page changed elsewhere; an action
  that failed); the move-to-bin confirm "Move '…' to the recycle bin?" with "You can restore it from the recycle bin.";
  the unsaved prompt "Discard unsaved changes?" with Keep editing focused and a red Discard; the error boundary and the
  error bar in the code's words. The buttons sit inside the dialog; the dialog title is `type-title`; the 72px body inset is
  a class, not an inline style.
- **List view:** `s09-a` and `s12-b` show 20 rows and "1–20 of 23"; `s12-d` "Show 3 more", `s12-e` the bottom-centre toast
  "Moved to the recycle bin" over 22 articles. The header keeps only Filter by name (`s09-a`, `s09-d`, `s12-b`, `s12-d`,
  `s12-e`): no "List view · N articles" meta line and no "Sorted by…" caption (R3.16).
- **`s09-c`:** a new "Could not load" cell (the pages under Journal could not be loaded, Retry), the pager cell "21–23 of 23".
  **`s10-a`:** the Upload note follows R6.2. Empty-state titles are `type-heading` (`s09-c`, `s10-a`, `s10-b`).
- **`s12-f`:** "Not saved" bottom right, above the footer: the toast for a save that fails, not for a validation refusal.
- **Dark:** the seam between a dialog's title bar and body is gone; dialogs now sit on `color-surface-raised` (a token
  change, `tokens.md`).
- **Toast rules (RV-32, guide §6.7):** bottom right, bottom centre at 390, stacking upward with the newest nearest the
  corner; success and info close after 6 s and hold while hovered or focused; warning and error stay until closed; a title
  and at most one sentence; Close only. No toast for a validation refusal.

## Media regeneration (30 Nov, 17:35)
- **B7 bulk selection is PARKED** (Lee, 30 Nov).
  - `s07-e-media-bulk-B7` (parked, `html-deferred/`) is kept only as a parked reference, with a yellow PARKED note on the page. Its main state is `s07-a-media-grid`.
  - No main state has checkboxes or a bulk bar: `s07-a`, `s07-b`, `s07-c`, `s07-d`, `s07-f` and `s07-g`. The content list (`s09-*`) and users list don't either.
  - This holds for every later media, content-list and users screen.
- **Upload shows busy and ready states only, never a progress %.**
  - `s07-d-media-upload-queue` is the ready state: 3 files ready and 2 with errors.
  - `s07-g-media-upload-busy` (new) is the busy state:
    - each file shows a spinner with "Uploading…" or "Waiting"
    - the button shows a spinner and reads "Uploading 3 files…"
    - the queue has `aria-busy`, and a polite status message is announced
- The s07 pages were rebuilt and re-QA'd: contrast, tags, and tap targets at 390 and 375. All passed.
- SCREENS.md: G03 lists `s07-g`; G04 and C09 say PARKED.

## s06 second round: the real property row (30 Nov, 18:00)
Dev Mgr, on Lee's ask: s06-a and s06-b now match batch 4's `t01` (`../types/`, the detailed reference).
- **Property rows are today's `PropertyEditor.razor` row** on the shared `.zauber-prop` row: the name is edited **inline** (text box), with the alias under it (button: Change alias) and a description text area. The editor column has a **read-only** editor chip, the Value required and Full width switches, and Validation (with the pattern summary). The actions are Move up, Move down, Settings, Move to another tab and Delete.
- **The "Change editor" swap button is removed.** ZauberCMS can't change a property's editor; you delete the property and add it again.
- The composition row ("From Page header") is read-only and sits last, as in t01.
- Add property moved into the tab tools row (primary), as in t01.
- s06-b: the same header; the row icons now match s06-a's editor icons.
- Row CSS: the `.zt-*` row block in `css/zauber-screens.css` (shared with batch 4). The old `.zs-chip` and `.zs-flags` rules are deleted.
- **Before copies:** `png-before/s06-a-type-editor-design-round2-before-{light,dark}@{1x,2x}.png` and the matching `s06-b-…-round2-before-…` files.
- Re-rendered light and dark, @1x and @2x, and re-QA'd with the rest of the batch: contrast, tag balance, and tap targets at 390 and 375. All passed.

## One editor surface (30 Nov, 17:13 redo)
Lee on s06-a: *"it's got like a white tab and then a grey background, and then the property editors are on like a white bubble... the tabs don't match... there needs to be consistency."*

**What changed in s06-a and s06-b:** both are rebuilt on the shared surface that `03-workspace-content` uses, with the same DOM, classes and tokens:
- **Header:** `.zauber-ws-head`. It has the borderless name, the alias and description line, the view selectbar and Actions.
- **Tabs:** `.zauber-ws-tabs` sits inside the white header. Add tab, Edit tab and Reorder are on the same row.
- **Canvas:** `.zauber-ws-scroll` / `.zauber-ws-inner`.
- **Properties:** one `zauber-tabcard` of `.zauber-prop` rows. Name, alias and description sit in the label column. The property editor and its flags sit in the editor column. The row actions sit in a fixed 160px column. (Second round: the name is an inline text box; see above.)
- **Reorder lists:** in s06-b they now sit inside the same cards.

**Before copies:** `png-before/s06-a-type-editor-design-round1-before-*` and `png-before/s06-b-type-editor-reorder-round1-before-*`.

**Shared files:** every batch imports `../css/zauber-surface.css` for its workspace.
- `sc.page_head`, `sc.page`, `sc.tabs` and `sc.save_foot` are thin wrappers over it.
- The old parallel classes (`zs-head`, `zs-tabs`, `zs-page`, `zs-scroll`, `zs-inner`, `zs-typehead`, `zs-dprop`, `zs-tabbar`) are deleted.
- **Side effects:**
  - List, dashboard, media and settings headers now use the same header row (`.zauber-ws-title` for read-only titles).
  - The wide column is the new token `--zauber-size-content-wide` (1280).
  - Header action buttons get an 8px gap.
  - Icon-only header actions are 44px on mobile.

The rule is in `../../UI-UX-GUIDE.md`: hard rule 9 and §6.14.

## Index (AUDIT §7 → SCREENS.md rows)
| § | Screen | Pages | SCREENS.md |
|---|---|---|---|
| 5 | Side panel shell: the one width (1440 and 1280), a whole page in a panel, stacked 2 deep, footer, mobile sheet | `s05-a-panel-sizes-sheet`, `s05-b-panel-xl`, `s05-c-panels-stacked`, `s05-d-mobile-390-panel-sheet` | K04 |
| 6 | Content type editor: header, Design view (tabs, the real property rows, an inherited row), reorder mode. Detailed reference: batch 4 `t01` | `s06-a-type-editor-design`, `s06-b-type-editor-reorder` | F02, F06 |
| 7 | Media folder: grid, table, drag-over, upload queue ready with errors, upload busy, mobile; bulk bar PARKED | `s07-a-media-grid`, `s07-b-media-table`, `s07-c-media-drag-over`, `s07-d-media-upload-queue`, `s07-g-media-upload-busy`, `s07-f-mobile-390-media`; parked: `s07-e-media-bulk-B7` (`html-deferred/`) | G02, G03, G04 (B7) |
| 8 | Section dashboards: Content, plus the generic template (Structure), mobile | `s08-a-dashboard-content`, `s08-b-dashboard-generic`, `s08-c-mobile-390-dashboard` | C01, F01 (partly) |
| 9 | List views: content children, users per role, states sheet (loading, empty, no matches, empty role, pager), mobile | `s09-a-list-view-content`, `s09-b-list-view-users`, `s09-c-list-states-sheet`, `s09-d-mobile-390-list-view` | C09, I02, K02 (partly) |
| 10 | Empty states: no content, no content types, empty folder, empty bin, no results, no activity, empty Structure, plus the new-site page | `s10-a-empty-states-sheet`, `s10-b-empty-new-site` | K01 |
| 11 | Global settings (General tab), sign-in (desktop, and mobile with an error) | `s11-a-global-settings`, `s11-b-sign-in`, `s11-c-mobile-390-sign-in-error` | H02 (partly), J01 |
| 12 | Toasts, confirms, unsaved-changes prompt, error boundary, unhandled-error bar; the states kit (busy, success, inline error, skeleton timing) | `s12-a-feedback-sheet`, `s12-b-confirm-list-view`, `s12-c-error-boundary`, `s12-d-mobile-390-confirm`, `s12-e-mobile-390-toast`, `s12-f-save-error-toast`, `s12-g-states-kit-sheet` | K03, K02, A11, A12, C05, C15 (partly) |

Mobile pages are drawn only where the screen has a real phone use. The type editor (6), Global settings (11a) and the media table (7b) have no 390 version. Structure and settings work is a desktop task. At 390 they reflow with the same rules as the Stage 1 workspace, and Lee can ask for 390 versions.

## Only real ZauberCMS actions
Every button and menu was checked against the repo at commit `fee5f1f` (read-only clone).
- **Type editor:** icon picker; name; locked alias; description; Design / Structure / Templates / Settings; Add tab, Edit tab, Reorder, Add property.
- **Property row:** name (inline); change alias; description; read-only editor chip; Value required; Full width; Validation; up/down; settings; move to another tab; delete. Composition rows are read-only.
- **Reorder:** drag handle, sort order number, up/down; composition order; locked composition rows.
- **Media:** Create folder / Create file; Edit; the Media and Upload tabs; Show more. Upload rules: 30 files at most, max size from Global settings, unreadable files, Save and Clear.
- **Content dashboard:** unpublished count (opens the list), Your activity, Recent activity (filterable).
- **List view:** Name link, status, last updated, updated by, Move to recycle bin with confirm, filters, pager, Edit (opens the parent in a side panel).
- **Users list:** Username, Email, Last updated. There is **no** "create user" or "invite user", so none is drawn (I05 is not present).
- **Global settings:** Site name, Default language, API keys (the saved-value placeholder; "Add the key").
- **s11-a Default language (fixed 30 Nov):** it is now a text box holding a culture code such as `en-GB`, as the real `RadzenTextBox MaxLength="14"` in `GlobalSettings.razor`, with the real description. It was drawn as a dropdown. Before copies are in `png-before/s11-a-global-settings-dlang-before-*`.
- **s11-a API keys (fixed 30 Nov, round 7):** now today's control from `GlobalSettings.razor`: a Name + Value row with a primary + IconButton ("Add the key" is its accessible label, not visible text), then one row per saved key (name, a value box with the placeholder "Saved: type a new value to replace it", and a primary − IconButton). There is no red delete. The description is the real `settings_apiKeysDescription`. Before copies: `png-before/s11-a-global-settings-apikeys-before-*`. Done in main, not as batch 7 replacement pages.
- **s12-f** (the save-error toast over Global settings) draws the same form. Its HTML had not been rebuilt after the Default language fix, so it still showed the dropdown; it now shows the text box and the new API key rows. Before copies: `png-before/s12-f-save-error-toast-s11-before-*`.
- **Sign-in:** Email, Password, Remember me, Forgot password. "Register" shows only when Allow registration is on. External providers show only when they are configured.
- **Errors:** AdminErrorBoundary ("could not be shown", "The details are in the site's log", Try again) and `#blazor-error-ui` (Reload).

New UI with **no new backend** (it uses data the page already loads):
- the media grid view (thumbnails from `GetResizeUrl`) and its sort control
- the drag-over drop target on the Media tab (it uses the same `MultipleMediaUpload` code)
- the dashboard greeting
- the empty-state copy
- the sign-in split layout (the photo is a static file the site supplies, with a plain fallback)

## Backend scope (magenta markers)
- **B7: Bulk selection and actions. PARKED (Lee, 30 Nov)** (`s07-e`, parked reference; the same bar would serve the content list view, C09). Select several items, then Move… or Move to recycle bin. Today Move and Delete are single-item. The bulk calls are new: either a loop over the existing commands with one result toast, or a batch command. The SCREENS.md row G04 says "Bulk backend (small)". Not built until Lee approves it.

No other new backend in this batch. B1–B6 are in `../blocklist/FLAGS.md`.

## Radzen flags
These are flags 20–27 in `../../RADZEN-FLAGS.md`:
- grid view without a DataGrid
- the bulk bar
- toast restyle (no actions)
- confirm text and focus
- sign-in outside the Radzen layout
- RadzenNumeric sort order
- SelectBar for views
- side panel S/XL sizes (replaced 1 Dec 2026 by one width for every panel, min(1200px, window − 64px))

## QA
- **Script:** a Playwright QA script (kept in Design Manager's working folder, not in the repo).
  - **Tap targets** at 390 and at 375 on all 7 mobile pages, light and dark. The script skips anything covered by a scrim or panel. It also skips stretched-link rows whose row is 44px or taller, and checkboxes inside a 44px label. Result: none under 44px. The logo link measured 44×44 only after rounding (43.56×44 unrounded, so under 44px). It is now fixed in `../css/zauber-components.css` (`min-width: 44px` at ≤768px) and measures 44×44. The mobile @2x PNGs were re-rendered.
  - **No horizontal scroll** at 390 or 375.
  - **Text contrast scan** on all 62 pages: 0 failures, AA in light and dark. Fixes along the way:
    - text-primary buttons in dark now use `accent-text`
    - danger icon buttons in dark now use `danger-text`
    - the PDF badge is opaque
  - **Tag balance:** 62 of 62 OK.
- **By eye:** every page, in both themes. I ran a squint test on each desktop page. Each region has at most one filled primary: the header or toolbar action, plus the footer Save on editing pages. Hierarchy reads from the title, then the primary, then the content.
- **Fixes made by eye:**
  - DataGrid column borders were removed and the name column widened.
  - Header and cell padding were aligned.
  - Sheet grids that overflowed were made full width.
  - The mobile dashboard overflowed. The dashboard grid now uses `minmax(0, 1fr)`.
  - The box-head filter collided with its title.
  - Radzen's `.rz-dialog` absolute positioning broke centring. The dialog now centres on desktop and docks to the bottom on mobile.
  - The type-editor tab badges showed counts in error red. They were removed: in ZauberCMS those badges are **error** counts.
  - A toast said "page wasn't saved" on a dashboard. Errors are now in context: the boundary on the dashboard, and the save-error toast on Global settings (`s12-f`).
  - The mobile toast list still showed the item that had been binned.
  - "Move to recycle bin" was red, but it can be undone, so it is now blue. Red is kept for permanent actions only.
  - "Register" note text sat on the live sign-in screen. It was moved here.
  - The new site showed a recycle bin count.

## Self-critique and weak spots
- **s06 redo:** the type header is taller than 03's (`.has-sub`) because it carries the alias and description line. That is the one sanctioned header variant.
- **s06 redo:** in reorder mode the tab bar still shows Content selected, even though the list covers every tab. The tools swap to "Reordering · Done reordering". A developer could hide the tab selection in this mode.
- **s06 second round:** the inline name, alias and description put inputs in the label column. That is today's `PropertyEditor.razor`, and it still fits the shared row, but rows are taller than a read-only label would be.
- **No Umbraco reference sub-board this batch.** For comparison, use the Stage 1 board (`../../reference/board.png`: media, list, dashboard and settings shots).
- **The type editor has no mobile drawing**, and neither do Global settings' Media and Identity tabs. The Structure, Templates and Settings type views (F03–F05), the Info dashboard tab and a 390 type editor are drawn in batch 4 (`../types/`).
- **Copy.** The repo strings are Title Case ("Add Property", "Done reordering", "Optional Description"). I drew sentence case and plain-English rewrites, for example "The email or password is wrong" instead of "Invalid login credentials". That needs a copy pass in the `.resx` files: a Dev decision.
- **Upload progress** is busy/ready only. There is no percentage, because `MultipleMediaUpload` doesn't report one. A real progress bar would be new code.
- **The grid view is new UI.** It is cheap, but Dev should confirm that thumbnails come from `GetResizeUrl` at about 352px, so the media grid doesn't load full-size images.
- **The 20 MB limit** and the file types shown are example values. The real values come from Global settings (`MaxUploadFileSizeInBytes`, Allowed file types).
- **Stretched-link rows** on mobile lists and dashboards make the whole row the target, which is 60px or taller. Their ⋮ buttons sit above the link (z-index).
- **The skeleton** shows only after 300 ms, as Stage 1 set out. `s12-g` draws the timing as three stills (M3.7).
- **The panel** for "Edit Journal" from a list view (`s05-b`, file name kept) uses today's `ContentEditor` in a side panel. Its form is just the parent page's own fields.

## Decisions for the Development Manager
1. **Confirm buttons say what happens** ("Move to recycle bin", "Empty recycle bin", "Discard") rather than Yes/No. Focus starts on Cancel. Red is only for permanent actions. (1 Dec: Radzen's `Confirm` can't make OK red or set the first focus, so R3.9 builds our own confirm component; RV-32.)
2. **Toasts have no Undo or action button.** Success and info toasts close after 6 s and hold while hovered or focused (RV-32, 1 Dec; was 5 s). Warnings and errors stay until dismissed.
3. **Media grid view:** add a Grid/Table switch, Grid by default, remembered per user in local storage. The table stays the existing DataGrid.
4. **Drag-over on the Media tab:** dropping files anywhere on the folder uploads them through the existing component. Upload keeps its own tab.
5. **B7 bulk actions:** approve or park (Lee scopes first).
6. **Sentence-case copy pass** in the resource files.
7. **Sign-in split layout:** the photo is a static file in the site's `wwwroot`. If there isn't one, the form shows on its own.
8. **Mobile list views** use "Show more" instead of the pager (the same query, page size 20).

## Image generation
4 gptimg calls: kitchen extension, sash window, insulation and street front at dusk. Cost: $0.1367. Two images are reused from the block list batch and one from Stage 1. These are stand-in photos for the sample site, not ZauberCMS assets.

## Rebuild
Render with `../src/render.py` (`../src/README.md`). The original build and QA scripts are not in the repo.
