# ZauberCMS design, batch 5 (items 1–9)

> **Status (30 Nov 2026 review):** what must be redrawn before a build, and why, is in [REVIEW.md](../../REVIEW.md) and the M-tasks in [ROADMAP.md](../../ROADMAP.md). Superseded and deferred pages are in the `*-superseded/` and `*-deferred/` folders.

These mock-ups (41 pages; five recycle bin pages added in M3.8, 1 Dec) cover users, roles (user groups and ZauberCMS's stand-in for member types), members, languages, dictionary, Global settings (Media and Identity tabs), the audit log ("logs"), recycle bins (including C14 Restore to a chosen place) and the Media dashboard (G01). Items 10 (F10 editor settings forms) and 11 ("feature not present" list) come in the next run.

Every control and string is read from the real code (a read-only clone at `fee5f1f`). Where the drawing deviates, FLAGS.md says so. No new backend is needed, so there are no B# markers (the next would be B12).

## Layout
| Path | What |
|---|---|
| `css/zauber-b5.css` | Styles for content inside the shared surface only |
| `css/zauber-bin.css` | The recycle bin pages (M3.8): the bin list, nested rows, the pager, the confirms |
| `html/`, `png/` | 82 HTML, 82 PNG (@1x; @2x on demand) |
| `FLAGS.md` | New flags (U1–U6, C1–C7, D1–D2), what isn't drawn, follow-ups |

The shared editor surface is not duplicated here: the pages link the existing `../css/zauber-surface.css`, `../css/zauber-components.css`, `../vendor/`, `../blocklist/css/zauber-blocks.css` and `../screens-05-12/css/zauber-screens.css`, and the photos come from `../screens-05-12/assets/`. Design's SCREENS.md changes are applied in `../../SCREENS.md`. Render them with `../src/render.py`.

## Pages (SCREENS.md order; each in light and dark)
| Item | Page | Rows |
|---|---|---|
| 1 Media types | not drawn: feature not present (fixed enum) | F16 |
| 2 Member types | `p02-a-role-member-tabs-properties`: the Members role's Profile tab with the exact s06/t01 PropertyEditor rows · `p02-b-role-empty-tab` | F17 → I04 |
| 3 Languages, dictionary | `p03-a-languages` · `p03-b-create-language` · `p03-c-delete-language-confirm` · `p03-d-dictionary` · `p03-e-dictionary-item` · `p03-f-mobile-390-dictionary` | H03, H04 |
| 4 Users, user groups | `p04-a-users-dashboard` · `p04-b-user-editor` · `p04-c-update-roles` · `p04-d-change-password` · `p04-e-delete-user-confirm` · `p04-f-role-editor-sections` · `p04-g-role-editor-administrators` · `p04-h-mobile-390-user-editor` | I01, I03, I04, B08 |
| 5 Members | `p05-a-member-editor-profile` · `p05-b-member-editor-preferences` · `p05-c-mobile-390-member-editor` | I06 (as users) |
| 6 Settings | `p06-a-settings-media-tab` · `p06-b-settings-identity-tab` · `p06-c-mobile-390-settings-identity` | H02 |
| 7 Logs | `p07-a-audit-log` · `p07-b-mobile-390-audit-log` | H05 |
| 8 Recycle bin | `p08-a-content-item-in-bin` · `p08-b-restore-to-place` (C14) · `p08-c-content-bin-menu` · `p08-d-media-bin-menu` · `p08-e-delete-media-permanently` · `p08-f-mobile-390-item-in-bin` · `p08-g-content-bin` · `p08-h-content-bin-empty` · `p08-i-mobile-390-bin-link` · `p08-j-mobile-390-content-bin` (U5 redraw, 30 Nov; all redrawn in M3.8) · `p08-k-media-bin-empty` · `p08-l-bin-item-with-descendants` · `p08-m-bin-paged` · `p08-n-empty-bin-confirm` · `p08-o-content-delete-confirm` (new in M3.8, 1 Dec) | C14, C15, C21, G08, K07 |
| 9 Media dashboard | `p09-a-media-dashboard` · `p09-b-mobile-390-media-dashboard` | G01 |

## Basis in the real code
- **UserEditor:** name in the header; Email and AdminLanguagePicker in the box; role tabs below. Header actions are Update roles, Change password and the entity ⋯ menu (Delete). ChangePassword is one RadzenPassword. UpdateRoles is a vertical CheckBoxList with "You can only give roles you are in yourself."
- **RoleEditor:** horizontal sections CheckBoxList (disabled where you can't give the section). Administrators open every section. Members are the starting role with no sections. Tabs and properties use the PropertyEditor row.
- **GlobalSettings:** General, Media and Identity tabs. Fields: Max upload file size (bytes), Max image size (px), Allowed file types, Allow registration, Allowed admin IP addresses, Admin email addresses. Lists use `Shared/ListEditor`.
- **Audit:** descriptions are drawn exactly as Core writes them (`AuditExtensions`, `ContentService`, `LanguageService`).
- **Recycle bin:** `RecycledItemNotice` (warning, "This item is in the recycle bin", Restore). `RestoreToPlace` ("{0} was in {1}, which is in the recycle bin…", "The top level", "{0} will be restored in {1}.").

## Decisions (one finished piece per screen; details in FLAGS.md)
- Checkbox lists are drawn as today's form control (U1). There are no chips (T1 stays ListBox) and no bulk bars, row checkboxes or Copy/Paste anywhere.
- Members are users; their role's tabs sit under the account card (U2–U4).
- The bin is the link pinned to the sidebar foot with a count badge (s07-a), in Content and Media. Its list opens in the workspace; each row has ⋯ with Restore and Delete (U5, resolved).
- The Users sidebar is one Roles group, as `s09-b` (redrawn 1 Dec, M2.5, AD-1). A role opens its users list; users are never tree nodes; roles have no "+"; Administrators has no "…" and the other roles have Delete; each role shows its own icon. A role's page selects its role, a user's or member's page selects none (RV-21). The header "+" is Create role (R2.15).
- Red is used only for irreversible actions: Delete user, Delete language, and Delete and Empty recycle bin on the bin pages; the bin page header's Empty recycle bin is the light red button (guide §6.1). Confirm buttons use verb labels. Text is sentence case. Side panels have the one width (min(1200px, window − 64px), Lee 1 Dec 2026), so their rows keep the label column; rows stack at ≤768.

## M3.8: recycle bin pages (1 Dec 2026)
Redrawn for P3 (ROADMAP M3.8, task R3.22; decision RV-28); awaiting Lee's review. Styles in `css/zauber-bin.css`
(`css/zauber-b5.css` untouched). Strings are in [`../workspace/README.md`](../workspace/README.md) (R3.22).
- **The sample story** (AD-13): "Materials", under Journal, was binned with its three articles; `p08-b` restores one of them
  ("was in Materials, which is in the recycle bin") to Journal.
- **A binned item** (`p08-a`, `p08-f`): the view bar (Content | Info) and Actions ▾, the tabs Content, SEO and Settings,
  read-only rows as `03`, the notice "This item is in the recycle bin" with Restore; no status badge and no footer.
- **The bin page** (`p08-g`, `p08-c`, `p08-j`; media `p08-d`): the title only (no Back, no "3 items"); Empty recycle bin
  as a light red header button (was "Delete all"); columns Name and Last updated, no sorting; an expand arrow on items
  with children. Each row's "…" has Restore and Delete in both bins (media's was "Delete permanently").
- **New pages:** `p08-k` the media bin empty; `p08-l` an item with descendants, expanded, with a child's menu open;
  `p08-m` page 2 of 2 ("51–58 of 58", the badge 58); `p08-n` the Empty recycle bin confirm ("Empty recycle bin?", a red
  "Empty recycle bin"); `p08-o` a row's Delete confirm ("Delete 'Materials'?", the same as `../workspace/c15-a`).
- **`p08-e`:** "Delete 'old-site-plan.pdf'?" with the real body (where it is still used; `MediaUsageText`). **`p08-h`:** the
  empty title is a heading.
- **Plugin items** on the bin's top-level node would show in an "Actions ▾" beside Empty recycle bin; the sample has none,
  so none is drawn (RV-28).
- **Left out:** a "Was in" column, who binned it, the item count and Back (Umbraco's bin page has none of them).

## Self-critique / weak spots
- The account card repeats on every member tab. That is faithful to today, but heavier than a single account tab would be; no account tab is drawn because the real editor has none.
- Audit rows read awkwardly ("Recycle Binned") because they're stored data (C1).
- Role-section and role checklists are bordered tiles. They are clearer than Radzen's bare boxes but taller.
- p04-b has a lot of empty canvas for an editor with two fields. That's honest to the feature.

## QA (final run, after all fixes)
- **Tag balance:** 64/64 ok.
- **Contrast (WCAG 2.2 AA, light and dark):** 72/72 pages, 0 fails (re-run 30 Nov after the U5 redraw).
- **Tap targets at 390 and 375:** all batch-5 controls are ≥ 44 px. One shared-surface item is listed on every mobile page: the header logo `.zauber-brand`, which measured 43.56 × 44. It has since been fixed in `../css/zauber-components.css` (`min-width: 44px` at ≤768px). It now measures 44 × 44, and the mobile @2x PNGs were re-rendered.
- **Eye check:** done for all 32 pages in light and dark at 1440 and 390. Fixes made after the first pass:
  - small-panel label stacking
  - Languages "Used by" column width
  - dropdown text alignment on mobile
  - the invented Account tab, Roles row, password help and show-password button removed
  - "Create under" removed from binned nodes
  - audit rows made exact
  - switch "On/Off" text removed (not in the real control)
- **Shared surface:** every file the pages link is byte-identical (sha256) to the copy in `Docs/ui-ux/mockups/`; Design's token sync check passed.

## Rebuild
Render with `../src/render.py` (`../src/README.md`). The original build, QA scripts are not in the repo.
