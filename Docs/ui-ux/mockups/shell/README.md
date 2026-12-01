# Batch 8: shell and trees (M2.1–M2.4)

The mock-ups that P2 builds from, apart from the approved stage 1 shell (`../html/02-*`, `02b`, `02c`) and the Users
sidebar (M2.5, drawn on `../admin/` and `../screens-05-12/html/s09-b-*`). Drawn 1 Dec 2026; approved by Lee on 1 Dec.

Every page is light and dark. Render with `../src/render.py` (`../src/README.md`). The HTML pages are the source.

| Pages | Screen | Task | Shows |
|---|---|---|---|
| `a08-a-account-menu` | A08 | M2.1 → R2.10 | The avatar menu open on the content workspace: Your account, Sign out |
| `a08-b-your-account-panel` | A08 | M2.1 | Your account (the one panel width): roles line and "Open your page in Users", Name, Email address, Password, Admin language |
| `a08-c-email-link-sent` | A08 | M2.1 | After "Send the link": the success line, both boxes cleared |
| `a08-d-password-refused` | A08 | M2.1 | The server refuses the current password: summary, field message, current password cleared and focused |
| `a08-e-mobile-390-your-account-panel`, `a08-f-…-end` | A08 | M2.1 | The panel as a full-screen sheet at 390, top and end |
| `a08-g-mobile-390-account-menu` | A08 | M2.1 | At 390 the menu's first item is the appearance toggle ("Switch to dark/light theme") |
| `a10-a-section-load-failure`, `a10-b-mobile-390-…` | A10 | M2.2 → R2.13 | "The sections could not be shown" with "Try again", in the header (1440) and the drawer (390) |
| `b03-a-tree-menus` | B03 | M2.3 → R2.6, R2.15 | Every real row menu in Media, Structure, Settings and Users, and the header and group-caption menus |
| `b05-a-media-tree-states` | B05 | M2.4 → R2.5 | Media tree: folders, images, files, empty, loading, paging, selection, the bin link |
| `b06-a-structure-tree-states` | B06 | M2.4 | Structure trees: three groups, nested folders, empty group, actions on captions |
| `b07-a-settings-tree-states` | B07 | M2.4 | Settings trees in code order, as an administrator and as a non-administrator |

Stylesheets: `css/zauber-shell.css` (A08, A10) and `css/zauber-trees.css` (B03–B07). They style only content inside
menus, panels and sheet cells. The closed dropdown, alert tones and text-box focus ring are shared since M0.6
(`../css/zauber-components.css`); the group-caption actions stay here until M2.6 draws them on a second batch.

## Decisions (Umbraco basis; ROADMAP decision register)
- **RV-20, account:** the avatar keeps its menu (approved DIRECTION); the panel follows Umbraco's current-user modal
  (Close in the footer, "Open your page in Users" first and only with Users access). It has the one panel width (Lee,
  1 Dec 2026), so every field is a row with its label in the label column; Name and Admin language are one-row cards
  whose row label names them. At ≤768 the rows stack and the appearance toggle is the menu's first item.
- **RV-21, Users tree:** no user nodes; each role shows its own icon; a user's page selects no role.
- **RV-22, appearance toggle:** shows the mode it switches to (moon "Switch to dark theme" in light, sun "Switch to
  light theme" in dark). Every dark page was fixed on 1 Dec.
- **RV-23, tree menus:** "…" lists every action, Create included; "+" runs the Create action. Order by Umbraco's
  weights: Create, Copy/Move, Sort children, Refresh; destructive last in red after a separator. Structure and Settings
  put their actions on each group caption; Content, Media and Users on the section header. A media item has Move and
  Move to recycle bin; a role has Delete (none on Admin); the Dictionary node has Create.

## Build notes (what the code must change to match)
- **R2.10:** the menu reads `account_signOut` (not `layout_logout`). New keys: `layout_switchToDarkTheme`,
  `layout_switchToLightTheme` (also the desktop toggle's `AriaLabel`), `users_saveAdminLanguageUnchanged` (tooltip on the
  disabled "Save language"). Radzen's `ContextMenuItem` takes no class, so the ≤768 appearance item is added from a
  media check or the menu is rendered from a RenderFragment. The menu opens below the header, not over it.
- **R2.13:** `layout_sectionsFailed` becomes "The sections could not be shown"; the button is `general_tryAgain`.
- **R2.6 wording and icons:** media "Delete" → "Move to recycle bin" (`contextMenus_moveToRecycleBin`); "Sort" →
  "Sort children…" (`contextMenus_sortChildren`); sentence case (R1.8); icons `move_up` → `drive_file_move`,
  `frame_reload` → `refresh`, `close` → `delete`; the media Create folder icon is `folder`.
- **R2.6 order (`SortOrder`):** Upload media below -98 (today -90); Refresh below Delete (today 150, Delete 100); Copy
  content type -99 (today -90); Content's Sort content above Create content (both -100 today).
- **R2.6 contracts:** `ITreeContextMenu` and `ISectionNavGroupAction` need a default-implemented member that marks a
  Create action (for "+") and a way to group items for separators (additive; update the `PublicApiTests` snapshot). A
  node with no items shows no "…" and opens nothing (today `BaseTree.razor:349-353` opens an empty menu).
- **R2.5:** Global settings (a `TreeButton` link) gets the current-page state; the paging row may wrap (drop `nowrap`,
  `TreeExtensions.cs:241`); new empty-state strings for Media and Structure.
- **R2.14:** the node is the Role branch type (so Delete shows); icon from `Role.Icon`; the installer seeds Admin with
  `admin_panel_settings` and Member with `badge` (Editor already has `edit_note`); a role without an icon shows
  `shield_person`.
- **R2.15:** Users header "+" = Create role (`Urls.AdminUsersAddRole`); Settings › Languages caption = Create language,
  Create dictionary item; a Create dictionary item action on the Dictionary node.

## Known differences on older pages
The sidebars drawn on `s06-*`, `s07-*` and `s11-a-*` (and pages that copy them) predate these sheets: types out of name
order, "+" on every type, no Languages group in Settings, old labels and icons, actions on the section header. ROADMAP
M2.6 brings them in line. Until then, build trees from this batch.
