# Batch 3: Stage 1 screens 5–12 (history/AUDIT.md §7)

> **Status (1 Dec):** every page here is approved by Lee under L-8 ([ROADMAP.md](../../ROADMAP.md), "Mock-ups pre-approved"): M3.3 and M3.7, then M6.4, M7.5, M7.10, M8.3 and M8.5, with the M2.6 sidebars and the M0.9 CSS pass. The design track is finished and these pages are frozen (see "Rebuild"). The 30 Nov review that asked for the redraws is in [REVIEW.md](../../REVIEW.md). Superseded and deferred pages are in the `*-superseded/` and `*-deferred/` folders.

Design Manager, 30 Nov 2026. **Specs only.** Nothing here is built, uploaded, pushed or posted.
Every page loads Radzen's Standard theme and `zauber-theme.css` (from `../../vendor/`), `../css/zauber-components.css`, `../css/zauber-surface.css` and the block list panel shell `../blocklist/css/zauber-blocks.css`, then this batch's CSS:

- `css/zauber-screens.css` on every page;
- `css/zauber-states.css` (M3.7, the states kit) on `s07-h`, `s09-a`, `s09-c`, `s10-*`, and `s12-*` except `s12-c`;
- `css/zauber-media-views.css` (M6.4) on `s07-*`; `../editors/e05-d` and `../media/g06-c` load it too;
- `css/zauber-dash.css` (M8.5) on `s08-*` and `s10-b`; `../workspace/c13-*` load it too.

Some pages add another batch's file: `s06-*` `../types/css/zauber-types-m5a.css`; `s11-a` `../admin/css/zauber-b5.css`, `zauber-bin.css`, `zauber-settings.css` and `../editors/css/zauber-editors-b.css`; `s12-f` `zauber-settings.css`; `s11-d`–`s11-h` `../account/css/zauber-account.css`.
There are 38 pages, each in light and dark. That makes 76 HTML files and 76 PNGs (`png/<page>-<theme>@1x.png`; @2x renders are made on demand and not committed); the parked `s07-e` (2 HTML, 2 PNGs) is in `html-deferred/` and `png-deferred/`, the other 37 in `html/` and `png/` (`s12-g` added in M3.7, `s07-h` in M6.4, `s11-d`–`s11-h` in M8.3). `png-before/` (moved from `png/before/` in the 30 Nov review) holds 29 files: the 8 s06 first-redo before copies (`*-round1-before-*`, renamed so they no longer share names with the current pages), one comparison image, the 8 s06 second-round before copies (`*-round2-before-*`), the 4 s11-a copies from before the Default language fix (`s11-a-global-settings-dlang-before-{light,dark}@{1x,2x}.png`), the 4 s11-a copies from before the API keys fix (`s11-a-global-settings-apikeys-before-*`), and 4 s12-f copies (`s12-f-save-error-toast-s11-before-*`).
- Desktop pages render at 1440×900.
- Pages with `mobile-390` in the name render at 390×844.
- Pages with `sheet` in the name render at full page height.

## The rest of the design track (1 Dec): M6.4, M7.5, M7.10, M8.3, M8.5, M2.6, M0.9
Drawn and aligned on 1 Dec, and approved by Lee under L-8 the same day. Each R-task builds from its pages, its ROADMAP
row and the strings at the end of this file.
- **Media folder, M6.4 → R6.1, R6.2 (RV-41; `css/zauber-media-views.css`):**
  - `s07-a` grid, `s07-b` table, `s07-c` drag-over and `s07-f` 390 are redrawn. There is no tab strip and no Upload tab.
    The sidebar is `b05-a`'s. The meta is "Media folder · Projects › Hackney", and folder cards have no counts. The
    toolbar is Filter by name, the sort "Last updated, newest first", Grid/Table, then an outlined Upload.
  - In the table only Name and Last updated sort. Type is the media type's name, and sizes are formatted.
  - At 390 Create folder (split, with Create file) is the primary, as on desktop.
  - `s07-d`: five files dropped, two refused. The danger alert "These files weren't added" lists each as "name – reason",
    with Close. Under it, the queue card "Uploading 3 files to Hackney" saves one file at a time: Uploaded, Uploading…,
    Waiting. There is no staging step, no Clear, no "Upload {n} files" button and no footer.
  - `s07-g`: three files chosen with the Upload button, just started: the first Uploading…, two Waiting.
  - New `s07-h-media-folder-states`: loading (10 skeleton cards), Show more at the end of a 248-item folder ("Show 100
    more (148 not shown)"), the sort menu open (7 orders), and Could not load with Retry.
- **Content dashboard, M8.5 → R8.2 (RV-45; `css/zauber-dash.css`):**
  - `s08-a` and `s08-c` are redrawn. There is no tab strip: Content has one dashboard. The header icon is `article`.
  - The welcome is "Welcome, Lee M" and one line, with no time-of-day greeting and no links.
  - The "Unpublished content" card gives the count as a sentence, with an outlined "Show the list" that opens C13
    (`../workspace/c13-*`). There are no stat tiles and no Continue editing.
  - Your activity has type icons and "parent · status" under each name. Recent activity has the updater and Filter by
    name (no filter at 390). Dates are what `Humanize()` writes. Each card has 5 rows, then Show more.
  - `s10-b` (new site) has the welcome and the `article` icon, and no Unpublished content card (it is hidden at 0).
    `s12-c` has the `article` icon and no tab strip.
- **Users in a role, M7.5 → R7.6 (RV-42):** `s09-b` is redrawn. The h1 is the role, with "Role · 6 users". The header
  has Edit role, then Actions ▾. There is one filter box, "Filter by username or email", and no column sorting or column
  filters. Rows are newest updated first. The roles are M7.1's: Admin, Clients, Editor, Member. In `s09-c` the empty
  role is Member, with no sort arrow. Page 3 of 3, no matches and 390 are `../admin/p10-*`.
- **Global settings, M7.10 → R7.1 (RV-43):** `s11-a` is redrawn with `b07-a`'s sidebar. Site name has no required star.
  API keys use E11's key/value layout: Name and Value captions, a row per saved key with an outlined trash Remove, the
  new key's two boxes and an outlined Add last, then the line naming the keys set in the site's configuration. `s12-f`
  draws the same form and sidebar. The Media and Identity tabs are `../admin/p06-*`.
- **Sign-in, M8.3 → R8.4 (RV-44):**
  - `s11-b` and `s11-c` are redrawn: no image caption, the site name as the lede, Remember me unchecked, no icon on the
    provider button. At 390 the password is cleared after the refused post, and both boxes are `aria-invalid` and
    described by the alert.
  - New: `s11-d` the base page (neither Register nor an external login; Show password focused, with its tooltip),
    `s11-e` the password shown ("Hide password"), `s11-f` locked out after six wrong passwords (the alert only, no field
    marked), `s11-g` the password shown at 390, `s11-h` already signed in ("You are already logged in." and Log out).
  - The other account pages, the installer and the system pages are batch `../account/`.
- **Older pages aligned, M2.6 (RV-46):**
  - Every sidebar matches its approved source: Structure (`s06-*`, `s08-b`) `b06-a`; Media (`s07-*`) `b05-a`; Settings
    (`s11-a`, `s12-f`) `b07-a`; content (`s08-a`, `s12-c`) `02-shell-tree`; Users (`s09-b`) with the M7.1 roles.
  - The content list view (`s05-b`/`c`/`d`, `s09-a`, `s09-c`, `s12-b`, `s12-g`) puts Move to recycle bin in the row's
    "…" menu and keeps only the toolbar filter (no column filter buttons). `s08-b` gains the toolbar filter, and its
    note says tabs show only with two or more dashboards.
  - Dates are what `Humanize()` writes ("yesterday", "27 days ago") wherever the code humanises: the list view
    (`s05-b`/`c`/`d`, `s09-a`/`c`/`d`, `s12-b`/`d`/`e`/`g`) and the dashboards (`s08-*`).
- **Shared CSS, M0.9 (RV-47):** the confirm, toasts, empty state, read-only value, drawn focus and error, spinner and
  busy button moved to `../css/zauber-components.css` (`.zauber-dlg`, `.zauber-toasts`, `.zauber-empty`, `.zauber-ro`,
  `.is-focus`, `.is-invalid`, `.zauber-spin`, `.zauber-btn-state`); the batch copies (`.zs-dlg`, `.zs-toast`,
  `.zs-empty`, `.zs-spin`, `.zst-btn`) are gone. Card titles are
  `h2` under the page's `h1`. Only `s07-a`/`b`/`c`/`d`/`g` changed picture: a header without view tabs is the plain
  64px row (`.no-tabs` is gone). The rules left in this batch, and which look the build uses, are in RV-47.
- **The Journal sample (RV-46):** on the list-view pages (`s05-b`, `s05-c`, `s05-d`, `s09-a`, `s09-d`, `s12-b`, `s12-d`,
  `s12-e`) Journal's type has list view on, so Journal has no caret and its articles are not in the tree. Everywhere
  else (`s08-a`, `s12-c` and the other batches) Journal is an ordinary folder of pages, with its caret. Both follow the
  tree rule (`ZC/Trees/ContentTree.razor:389-390`, ZA-470: a list-view node has no caret, its pages are never in the
  tree, and a page under it leaves it closed with nothing selected), so nothing is redrawn. Build from the rule, not from
  the sample.

## M3.3 and M3.7: feedback and states (1 Dec 2026)
Redrawn for P3 (ROADMAP M3.3, M3.7; decision RV-32); approved by Lee under L-8 on 1 Dec. Build notes and strings are in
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
  - No main state has checkboxes or a bulk bar: `s07-a`, `s07-b`, `s07-c`, `s07-d`, `s07-f`, `s07-g` and `s07-h`. The content list (`s09-*`) and users list don't either.
  - This holds for every later media, content-list and users screen.
- **Upload shows busy and ready states only, never a progress %.** Since M6.4 (1 Dec, RV-41) these are each queued
  file's states, not a staged list and a button:
  - files upload as soon as they are dropped on the folder or chosen with the Upload button, one at a time;
  - each file is Waiting, Uploading… (a spinner) and then Uploaded, with its type icon;
  - the queue card has `aria-busy`, and a polite status message is announced;
  - `s07-d-media-upload-queue` is mid-upload with two refused files listed above the queue; `s07-g-media-upload-busy`
    is three files just started. The old "3 files ready" state and the "Uploading 3 files…" button are gone.
- The s07 pages were rebuilt and re-QA'd on 30 Nov: contrast, tags, and tap targets at 390 and 375. All passed.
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
| 7 | Media folder: grid, table, drag-over, upload on drop (mid-upload with refused files; just started), the folder states (loading, Show more, sort menu, could not load), mobile; bulk bar PARKED | `s07-a-media-grid`, `s07-b-media-table`, `s07-c-media-drag-over`, `s07-d-media-upload-queue`, `s07-g-media-upload-busy`, `s07-h-media-folder-states`, `s07-f-mobile-390-media`; parked: `s07-e-media-bulk-B7` (`html-deferred/`) | G02, G03, G04 (B7) |
| 8 | Section dashboards: Content (welcome, Unpublished content card, no tab strip), plus the generic template (Structure, with tabs), mobile. The unpublished list panel is `../workspace/c13-*` | `s08-a-dashboard-content`, `s08-b-dashboard-generic`, `s08-c-mobile-390-dashboard` | C01, F01 (partly); C13 in `../workspace/` |
| 9 | List views: content children, users per role, states sheet (loading, empty, no matches, empty role, pager), mobile | `s09-a-list-view-content`, `s09-b-list-view-users`, `s09-c-list-states-sheet`, `s09-d-mobile-390-list-view` | C09, I02, K02 (partly) |
| 10 | Empty states: no content, no content types, empty folder, empty bin, no results, no activity, empty Structure, plus the new-site page | `s10-a-empty-states-sheet`, `s10-b-empty-new-site` | K01 |
| 11 | Global settings (General tab), sign-in (desktop with Register and an external login, mobile with an error, the base page, password shown, locked out, mobile with the password shown, already signed in) | `s11-a-global-settings`, `s11-b-sign-in`, `s11-c-mobile-390-sign-in-error`, `s11-d-sign-in-plain`, `s11-e-sign-in-password-shown`, `s11-f-sign-in-locked-out`, `s11-g-mobile-390-sign-in-password-shown`, `s11-h-sign-in-already-signed-in` | H02 (partly), J01 |
| 12 | Toasts, confirms, unsaved-changes prompt, error boundary, unhandled-error bar; the states kit (busy, success, inline error, skeleton timing) | `s12-a-feedback-sheet`, `s12-b-confirm-list-view`, `s12-c-error-boundary`, `s12-d-mobile-390-confirm`, `s12-e-mobile-390-toast`, `s12-f-save-error-toast`, `s12-g-states-kit-sheet` | K03, K02, A11, A12, C05, C15 (partly) |

Mobile pages are drawn only where the screen has a real phone use. The type editor (6), Global settings (11a) and the media table (7b) have no 390 version. Structure and settings work is a desktop task. At 390 they reflow with the same rules as the Stage 1 workspace, and Lee can ask for 390 versions.

## Only real ZauberCMS actions
Every button and menu was checked against the repo at commit `fee5f1f` (read-only clone).
- **Type editor:** icon picker; name; locked alias; description; Design / Structure / Templates / Settings; Add tab, Edit tab, Reorder, Add property.
- **Property row:** name (inline); change alias; description; read-only editor chip; Value required; Full width; Validation; up/down; settings; move to another tab; delete. Composition rows are read-only.
- **Reorder:** drag handle, sort order number, up/down; composition order; locked composition rows.
- **Media:** Create folder / Create file; Edit; Actions; Filter by name, the sort, Grid/Table, Upload; Show more. There are no Media and Upload tabs (M6.4). Upload rules: 30 files at most, max size and file types from Global settings, unreadable files. Files upload as they are dropped or chosen: there is no Save or Clear.
- **Content dashboard:** the welcome; the Unpublished content card (its "Show the list" opens C13); Your activity; Recent activity (Filter by name); Show more.
- **List view:** Name link, status, last updated, updated by, the row "…" with Move to recycle bin (with its confirm), Filter by name, pager, Edit (opens the parent in a side panel).
- **Users list:** Username, Email, Last updated; Filter by username or email; Edit role; Actions ▾. There is **no** "create user" or "invite user", so none is drawn (I05 is not present).
- **Global settings:** Site name, Default language, API keys (the saved-value placeholder; Remove; Add).
- **s11-a Default language (fixed 30 Nov):** it is now a text box holding a culture code such as `en-GB`, as the real `RadzenTextBox MaxLength="14"` in `GlobalSettings.razor`, with the real description. It was drawn as a dropdown. Before copies are in `png-before/s11-a-global-settings-dlang-before-*`.
- **s11-a API keys (fixed 30 Nov, round 7):** now today's control from `GlobalSettings.razor`: a Name + Value row with a primary + IconButton ("Add the key" is its accessible label, not visible text), then one row per saved key (name, a value box with the placeholder "Saved: type a new value to replace it", and a primary − IconButton). There is no red delete. The description is the real `settings_apiKeysDescription`. Before copies: `png-before/s11-a-global-settings-apikeys-before-*`. Done in main, not as batch 7 replacement pages. **Replaced 1 Dec (M7.10, RV-43):** the API keys are now E11's key/value layout, saved keys first with an outlined trash Remove and the new key's row with an outlined Add last; `s12-f` matches.
- **s12-f** (the save-error toast over Global settings) draws the same form. Its HTML had not been rebuilt after the Default language fix, so it still showed the dropdown; it now shows the text box and the new API key rows. Before copies: `png-before/s12-f-save-error-toast-s11-before-*`.
- **Sign-in:** Email, Password (with Show password inside the box), Remember me, Forgot password. "Register" shows only when Allow registration is on. External providers show only when they are configured. The lede is the site name (Global settings), left out when it is empty.
- **Errors:** AdminErrorBoundary ("could not be shown", "The details are in the site's log", Try again) and `#blazor-error-ui` (Reload).

New UI with **no new backend** (it uses data the page already loads):
- the media grid view (thumbnails from `GetResizeUrl`) and its sort control
- the drag-over drop target on the folder view (it uses the same `MultipleMediaUpload` code, without its staging step, R6.2)
- the dashboard's welcome (the user's name and one line)
- the empty-state copy
- the sign-in split layout (the photo is a static file the site supplies, with a plain fallback)

Small backend changes in the R-tasks (not new backend scope): R8.2 includes each page's parent in the dashboard's
activity lists and reads the unpublished count from `TotalItems` (today it stops at 100); R6.1 lists the folder
through `QueryMediaAsync` (filter, sort, paging).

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
The checks below are from 30 Nov. The pages drawn or redrawn on 1 Dec were checked by eye in light and dark at their
widths, and the 390 ones for 44px targets and no horizontal scroll. M0.9 rendered every page before and after its CSS
pass, and only the pictures it meant to change changed (RV-47).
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
  - The new site showed a recycle bin count. An empty bin shows none, as the approved shell tree draws it.

## Self-critique and weak spots
- **s06 redo:** the type header is taller than 03's (`.has-sub`) because it carries the alias and description line. That is the one sanctioned header variant.
- **s06 redo:** in reorder mode the tab bar still shows Content selected, even though the list covers every tab. The tools swap to "Reordering · Done reordering". A developer could hide the tab selection in this mode.
- **s06 second round:** the inline name, alias and description put inputs in the label column. That is today's `PropertyEditor.razor`, and it still fits the shared row, but rows are taller than a read-only label would be.
- **No Umbraco reference sub-board this batch.** For comparison, use the Stage 1 board (`../../reference/board.png`: media, list, dashboard and settings shots).
- **The type editor has no mobile drawing**, and neither do Global settings' Media and Identity tabs. The Structure, Templates and Settings type views (F03–F05), the Info dashboard tab and a 390 type editor are drawn in batch 4 (`../types/`).
- **Copy.** The repo strings are Title Case ("Add Property", "Done reordering", "Optional Description"). I drew sentence case and plain-English rewrites, for example "The email or password is wrong" instead of "Invalid login credentials". The `.resx` changes are listed under "Strings" below; R1.8 takes the sentence-case pass.
- **Upload progress** is per file: Waiting, Uploading…, Uploaded. There is no percentage, because `MultipleMediaUpload` doesn't report one (RV-41). A real progress bar would be new code.
- **The grid view is new UI.** It is cheap, but Dev should confirm that thumbnails come from `GetResizeUrl` at about 352px, so the media grid doesn't load full-size images.
- **The 20 MB limit** and the file types shown are example values. The real values come from Global settings (`MaxUploadFileSizeInBytes`, Allowed file types).
- **Stretched-link rows** on mobile lists and dashboards make the whole row the target, which is 60px or taller. Their ⋮ buttons sit above the link (z-index).
- **The skeleton** shows only after 300 ms, as Stage 1 set out. `s12-g` draws the timing as three stills (M3.7).
- **The panel** for "Edit Journal" from a list view (`s05-b`, file name kept) uses today's `ContentEditor` in a side panel. Its form is just the parent page's own fields.

## Decisions for the Development Manager
1. **Confirm buttons say what happens** ("Move to recycle bin", "Empty recycle bin", "Discard") rather than Yes/No. Focus starts on Cancel. Red is only for permanent actions. (1 Dec: Radzen's `Confirm` can't make OK red or set the first focus, so R3.9 builds our own confirm component; RV-32.)
2. **Toasts have no Undo or action button.** Success and info toasts close after 6 s and hold while hovered or focused (RV-32, 1 Dec; was 5 s). Warnings and errors stay until dismissed.
3. **Media grid view:** add a Grid/Table switch, Grid by default; the view and the sort are remembered per user in local storage. The table stays the existing DataGrid.
4. **Upload on drop, no Upload tab (RV-41, 1 Dec):** files dropped anywhere on the folder view, or chosen with the Upload button, upload at once through the existing component, one at a time. There is no staging step and no Upload tab.
5. **B7 bulk actions:** parked (Lee, 30 Nov).
6. **Sentence-case copy pass** in the resource files (R1.8; the keys are under "Strings").
7. **Sign-in split layout:** the photo is a static file in the site's `wwwroot`. If there isn't one, the form shows on its own.
8. **Mobile list views** use "Show more" instead of the pager, with the same query and page size as the desktop list: 20 for the content list view, 50 for users (RV-42).
9. **Media folder order (RV-41):** a folder lists by Last updated, newest first (a release note); the table sorts by Name and Last updated only.
10. **One dashboard, no tab strip (RV-45):** Content and Media show their dashboard straight under the header; Structure and Users keep tabs (`s08-b`). The welcome is the user's name and one line, on a new site too; the unpublished count is a sentence on a card, hidden at 0.
11. **Lists (RV-46):** row actions in the row's "…" menu; one toolbar filter and no column filter pop-ups, none at 390; dates as `Humanize()` writes them where the code humanises.
12. **Users in a role (RV-42):** one filter over username and email, no column sorting, newest updated first, Edit role then Actions ▾.
13. **Global settings (RV-43):** Site name is not required; lists and API keys use the E11 editor, with Add last.
14. **Sign-in (RV-44):** Show password is an icon button inside the box; a lockout is an alert with no field marked; an external login button carries the sentence and no icon.
15. **Shared CSS (RV-47):** the classes in `../css/` are the spec for the product's CSS; where two batches still draw one thing two ways, RV-47 says which look the build uses.

## Image generation
4 gptimg calls: kitchen extension, sash window, insulation and street front at dusk. Cost: $0.1367. Two images are reused from the block list batch and one from Stage 1. These are stand-in photos for the sample site, not ZauberCMS assets. They are part of the frozen pages (see "Rebuild") and are not generated again.

## Rebuild
Render with `../src/render.py` (`../src/README.md`). The original build and QA scripts are not in the repo.
**Frozen (Lee, 1 Dec; RV-47):** after the design-track commit these pages are the frozen record of the approved design. A later change to `mockups/css`, `tokens/` or the app's CSS never means re-rendering the PNGs. Only a screen whose design changes gets its own pages redrawn and rendered (`../src/README.md`).

## Strings

New or changed `.resx` keys for the R-tasks built from these pages (the pages show the wording). R1.8 takes the
sentence-case and wording changes; new keys come with their task. Where a key isn't named yet, it is named when built.
P3's feedback and states keys (`s12-*`, `s09-c`) are in [`../workspace/README.md`](../workspace/README.md).

- **R6.1, the folder view** (`s07-a`, `s07-b`, `s07-f`, `s07-h`): new `shared_filterByName` "Filter by name" (the
  placeholder, shared by every list's toolbar filter), `shared_filterNamed` "Filter {0} by name" (its label),
  `media_showAs` "Show as", `media_viewGrid` "Grid", `media_viewTable` "Table", `media_gridLabel` "Media in {0}",
  `media_folderMeta` "Media folder", `shared_sortByDateUpdatedDescending` "Last updated, newest first",
  `shared_sortByDateUpdatedAscending` "Last updated, oldest first", `shared_sortByTreeOrder` "Tree order" (with the
  existing `shared_sortBy`, `shared_sortByDateCreated*` and `shared_sortByName*`), `media_folderLoadFailed` "The media in
  {0} could not be loaded" (with `shared_errorDetailsInLog` and R3.3's `general_retry`). Show more is the existing
  `shared_treeShowMore_other`.
- **R6.2, upload on drop** (`s07-c`, `s07-d`, `s07-g`; also `../media/g06-c`, `g06-d` and `../editors/e05-d`): new
  `media_dropToUpload` "Drop files to upload to {0}", `media_dropLimits_one` "One file at a time, up to {1}." /
  `_other` "Up to {0} files at a time, each up to {1}.", `media_uploadQueue_one` "Uploading {0} file to {1}" / `_other`
  "Uploading {0} files to {1}" (the queue's heading), `media_uploadStatus_one` / `_other` the same with a full stop
  (the polite status), `media_uploadWaiting` "Waiting", `media_uploadBusy` "Uploading…", `media_uploadDone` "Uploaded",
  `media_filesNotAdded` "These files weren't added", `media_fileRefusedRow` "{0} – {1}" (file name, reason), Core
  `media_fileTooLargeLimit` "Larger than the {0} limit.", `editors_fileNotReadReason` "It could not be read. Choose it
  again.". Change Core `media_fileNotAllowed` "File not allowed" → "This type of file isn't allowed.",
  `media_fileContentsMismatch` → "Its contents don't match its file extension.", and `editors_mediaSaved_other`
  "{0} Media Saved" → "{0} files uploaded", with a new `editors_mediaSaved_one` "{0} file uploaded" (the toast when the
  queue is done). After
  R6.2 ZauberCMS's own provider no longer uses `media_fileTooLarge`; keep it for plugin providers. Nothing is staged, so
  there is no "ready to upload" line and no "Upload {n} files" button text. The Upload button is the existing
  `general_upload`.
- **R8.2, the content dashboard** (`s08-a`, `s08-c`, `s10-b`): new `dashboards_welcome` "Welcome, {0}",
  `dashboards_welcomeHelp` "Pick up where you left off, or see what the team has changed.",
  `dashboards_unpublishedContentCount_one` "{0} page is saved but not published." / `_other` "{0} pages are saved but not
  published." (replaces `dashboards_unpublishedContentHelp`, read with `L.Plural`), `dashboards_showUnpublishedContent`
  "Show the list", `dashboards_filterRecentActivity` "Filter recent activity by name" (the box's label; the placeholder
  is `shared_filterByName`), `general_showMore` "Show more". Sentence case: `dashboards_latestContent` "Latest
  content", `dashboards_unpublishedContent` "Unpublished content", `dashboards_yourActivity` "Your activity",
  `dashboards_recentActivity` "Recent activity", `content_createContent` "Create content", `general_lastUpdated` "Last
  updated", `general_updatedBy` "Updated by". Reworded: `dashboards_yourActivityHelp` "Pages you changed most recently",
  `dashboards_recentActivityHelp` "Everyone's changes, newest first". The status line reuses `content_statusPublished`,
  `content_statusNotPublished` and `content_containsUnpublishedChanges` ("Published, with changes", R3.21). The
  unpublished list panel's keys (C13) are in [`../workspace/README.md`](../workspace/README.md).
- **R8.3, the landings' filter** (`s08-b`; the Media and Users landings are `../admin/p09-a` and `p04-a`): new
  `dashboards_filterLatestContentTypes` "Filter latest content types by name", `dashboards_filterLatestMedia` "Filter
  latest media by name" and `dashboards_filterLatestUsers` "Filter latest users" (each box's label). The placeholder is
  `shared_filterByName`, or `users_filterPlaceholder` for users.
- **R3.16, the list view** (`s05-b`/`c`/`d`, `s09-a`, `s09-c`, `s09-d`, `s12-b`, `s12-g`): the row "…" is the existing
  `general_actionsFor` "Actions for {0}", its item `content_moveToRecycleBin`; the filter is `shared_filterByName` /
  `shared_filterNamed`. The rest of R3.16's keys are in [`../workspace/README.md`](../workspace/README.md).
- **R7.6, users in a role** (`s09-b`, `s09-c`): new `users_editRole` "Edit role", `users_roleUserCount_one` "Role · 1
  user" / `_other` "Role · {0} users", `users_filterPlaceholder` "Filter by username or email", `users_filterLabel`
  "Filter users", `users_usersInRole` "Users in {0}" (the grid's name), `users_noMatches` "No users match “{0}”",
  `users_noMatchesHelp` "Filtering looks at usernames and email addresses. Try fewer letters.", `shared_clearFilter`
  "Clear filter" (one key for every list's no-matches state). The empty role's title "No users in {0} yet"; its line
  says roles are given in Update roles: "People join {0} when they register on the site, or when an administrator gives
  them the role in Update roles." (`s09-c` still draws the older "adds the role to their profile"). The rest of R7.6's
  keys are in [`../admin/README.md`](../admin/README.md).
- **R7.1, Global settings** (`s11-a`, `s12-f`): sentence case `settings_globalSettings` "Global settings",
  `settings_siteName` "Site name", `settings_defaultLanguage` "Default language", `settings_apiKeys` "API keys";
  `settings_siteNameDescription` and `settings_defaultLanguageDescription` end with a full stop; new
  `settings_globalSettingsTabs` "Global settings tabs" (the tab list's name). Used as they are:
  `settings_apiKeySavedPlaceholder`, `settings_apiKeysInConfiguration`, `settings_removeApiKeyLabel`, `general_name`,
  `general_value`, `general_add` (now visible text). The Media and Identity tabs' keys are in
  [`../admin/README.md`](../admin/README.md).
- **R8.4, sign-in** (`s11-b`–`s11-h`): change `account_logInHeading` "Log in." → "Log in", `account_alreadyLoggedIn`
  "You are already logged in" → "You are already logged in.", `account_logOutHere` "You can log out here" → "Log out",
  and Core `membership_invalidLogin` "Invalid login credentials" → "The email or password is wrong. Check them and try
  again.". New `account_showPassword` "Show password", `account_hidePassword` "Hide password" (the toggle's label and
  tooltip), `account_or` "or". Used as they are: `membership_tooManySignInAttempts` (`s11-f`),
  `account_logInWithProvider` "Log in using your {0} account", `account_registerAsNewUser`, `account_forgotPassword`,
  `account_rememberMe`. The other account pages' keys are in `../account/README.md`.
