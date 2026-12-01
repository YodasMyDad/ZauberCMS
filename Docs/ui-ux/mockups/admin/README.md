# ZauberCMS design, batch 5: users, roles, members, Settings and the recycle bins

> **Status (1 Dec):** every page here is approved. M2.5 (the Users sidebar) and M3.8 (the recycle bin pages) were approved by Lee on 1 Dec. M2.6 (sidebars), M7.1–M7.10 (users, roles, members, languages, dictionary, audit log, SEO, Global settings), M8.1 (the Settings landing) and M0.9 (shared CSS) were approved under L-8 on 1 Dec ([ROADMAP.md](../../ROADMAP.md), "Mock-ups pre-approved"). The 30 Nov review that asked for the redraws is in [REVIEW.md](../../REVIEW.md). The build takes its tasks from the ROADMAP rows R3.22, R7.1–R7.8 and R8.3.

These mock-ups (88 pages, light and dark: 176 HTML, 176 PNG) cover users, roles (user groups and ZauberCMS's stand-in for member types), members, languages, dictionary, Global settings (Media and Identity tabs), the audit log ("logs"), SEO (checker, redirects, sitemaps), the recycle bins (including C14 Restore to a chosen place), the Media dashboard (G01) and the Settings landing (H01). The batch had 41 pages after M3.8; M7 added 45 and M8.1 two on 1 Dec. F10 editor settings forms and the "feature not present" list are batch 6 (`../editor-settings/`).

Every control and string is read from the real code: the first run read a clone at `fee5f1f`, the 1 Dec pages read `rework-2026`. Where the drawing deviates, FLAGS.md says so. No page draws new backend, so there are no B# markers (the next would be B12); the code changes the pages need are in their R-task rows.

## Layout
| Path | What |
|---|---|
| `css/zauber-b5.css` | Batch helpers for content inside the shared surface (`.mono`, `.z5-*`); every page but `p40-*` loads it |
| `css/zauber-bin.css` | The recycle bin pages (M3.8): the bin list, nested rows, the row menu; the Settings pages load it too |
| `css/zauber-users.css` | Users, roles and members (M7.1–M7.3, M7.5–M7.7): Radzen's checkbox list (`.zu-checks`, `.v` vertical, `[data-invalid]` the app's 3 px danger line), the "Add a tab first" hint (`.zu-hint`), an empty role tab's title, a grid cell holding a list state, a 390 list drawn scrolled to its end (mock-up only) |
| `css/zauber-settings.css` | The Settings pages (M7.4, M7.8–M7.10; prefix `zset-`): grid state cells, the per-language check or alert, the arrow between From and To URL, row menus placed by the page's script, the Global settings numeric boxes and the IP warning, the SEO checker's run row and result rows, the sitemap content type list, the ≤768 rules |
| `html/`, `png/` | 88 pages: 176 HTML, 176 PNG (@1x; @2x on demand, gitignored) |
| `FLAGS.md` | The batch 5 flags (U1–U6, C1–C7, D1–D2) and their decisions, what isn't drawn, follow-ups |

The shared surface is not duplicated here. Since M0.9 the shared parts are in `../css/zauber-components.css` and `../css/zauber-surface.css`: the confirm (`.zauber-dlg`, `.zauber-dlg-inset`), the empty state (`.zauber-empty`), the read-only value (`.zauber-ro`, `.zauber-card-ro`), drawn focus and error (`.is-focus`, `.is-invalid`), the open "…" (`.is-open`), the sidebar group captions (`.zauber-group-head`, `.zauber-group-actions`), the side panel's summary spacing, and card titles as `h2`. M0.9 removed this batch's copies: `.z5-ro`, `zb-dlg`, `zb-empty-title`, `zu-empty`, `zu-ro`, `zu-summary`, `zset-boxh`, `zset-lead-info` and `zset-summary` are gone, so build from the shared classes.

The pages also link `../vendor/`, `../blocklist/css/zauber-blocks.css` and `../screens-05-12/css/zauber-screens.css` (grid, toolbar, pager, dialogs). Some link more: the Settings pages `../editors/css/zauber-editors-b.css` (the E11 list editor, the key/value grid, the SEO property's tabs); `p08-a`, `p08-b`, `p08-f`, `p25-b`, `p25-c` `../editors/css/zauber-editors-a.css` (picked cards); `p02-a`, `p12-e` `../types/css/zauber-types.css` (property rows at 390); `p11-b`, `p11-c`, `p12-c` `../workspace/css/zauber-ws-states.css`; `p40-*` `../screens-05-12/css/zauber-dash.css` and `zauber-states.css`. The photos come from `../screens-05-12/assets/`. Design's SCREENS.md changes are applied in `../../SCREENS.md`. Render with `../src/render.py`; the pages are frozen (see "Rebuild").

## Pages (SCREENS.md order; each in light and dark)
| Item | Page | Rows |
|---|---|---|
| 1 Media types | not drawn: feature not present (fixed enum) | F16 |
| 2 Member types | `p02-a-role-member-tabs-properties`: the Member role, tabs Sections \| Profile \| Preferences with Profile selected, the exact s06/t01 PropertyEditor rows, Add tab, Edit tab and Add property in the tab row, Actions ▾ · `p02-b-role-empty-tab`: a new empty "Address" tab, "This tab has no properties." with Add property and Delete this tab (both redrawn in M7.2) | F17 → I04 |
| 3 Languages, dictionary | `p03-a-languages`: name order, columns Name, ISO code, Default, Used by, a row "…" (none on the default) · `p03-b-create-language`: the Language drop-down and a read-only ISO code row · `p03-c-delete-language-confirm`: "Delete 'French (France)'?" with its texts counted, a red Delete · `p03-d-dictionary`: Filter by key; Key, then a column per language · `p03-e-dictionary-item`: one row per language, French empty with the "No text yet" placeholder · `p03-f-mobile-390-dictionary` (all redrawn in M7.4) | H03, H04 |
| 4 Users, user groups | `p04-a-users-dashboard`: the Latest users and Latest roles tabs, one toolbar filter, dates as `Humanize()` writes them · `p04-b-user-editor`: Update roles, then Actions ▾; no role tabs, so no tab row; breadcrumb Users / Amara Okafor · `p04-c-update-roles`: Radzen's vertical checkboxes, names only · `p04-d-change-password` · `p04-e-delete-user-confirm`: "Delete 'Amara Okafor'?", a red Delete · `p04-f-role-editor-sections`: Editor seen by Priya Shah, a non-administrator: the Sections tab only, the "Add a tab first" hint, sections she can't open disabled · `p04-g-role-editor-administrators`: the Admin role, a read-only name, no Actions · `p04-h-mobile-390-user-editor` (redrawn in M7.1, M7.2, M7.3, M7.6) | I01, I03, I04, B08 |
| 5 Members | `p05-a-member-editor-profile`: Clara Whitfield, tabs Account \| Profile \| Preferences \| Billing, no admin language · `p05-b-member-editor-preferences` · `p05-c-mobile-390-member-editor` (redrawn in M7.1, M7.2) | I06 (as users) |
| 6 Settings | `p06-a-settings-media-tab`: numeric boxes with their units, Allowed file types as the E11 list · `p06-b-settings-identity-tab` · `p06-c-mobile-390-settings-identity` (redrawn in M7.10; the General tab is `../screens-05-12/s11-a`) | H02 |
| 7 Logs | `p07-a-audit-log`: one toolbar filter, date and time, 25 a page · `p07-b-mobile-390-audit-log`: stacked rows and the pager (redrawn in M7.8) | H05 |
| 8 Recycle bin | `p08-a-content-item-in-bin` · `p08-b-restore-to-place` (C14) · `p08-c-content-bin-menu` · `p08-d-media-bin-menu` · `p08-e-delete-media-permanently` · `p08-f-mobile-390-item-in-bin` · `p08-g-content-bin` · `p08-h-content-bin-empty` · `p08-i-mobile-390-bin-link` · `p08-j-mobile-390-content-bin` (U5 redraw, 30 Nov; all redrawn in M3.8) · `p08-k-media-bin-empty` · `p08-l-bin-item-with-descendants` · `p08-m-bin-paged` · `p08-n-empty-bin-confirm` · `p08-o-content-delete-confirm` (new in M3.8, 1 Dec); `p08-a`, `p08-b`, `p08-f` read-only as `../media/k07-a` since 1 Dec (RV-46) | C14, C15, C21, G08, K07 |
| 9 Media dashboard | `p09-a-media-dashboard`: one dashboard, so no tab strip; one toolbar filter; dates as `Humanize()` writes them; b05-a's sidebar · `p09-b-mobile-390-media-dashboard` (aligned 1 Dec, RV-45, RV-46) | G01 |
| 10 Users list (M7.5) | The list itself is `../screens-05-12/s09-b-list-view-users`: the role's name as the title, one filter box, no column sorting or filters, Edit role, then Actions ▾ | I02 |
| | `p10-a-users-list-paged`: Member, page 3 of 3, "101–108 of 108", the pager as `p08-m` | I02 |
| | `p10-b-users-filter-no-results`: Editor filtered by "gabriel": "No users match “gabriel”", the help line, Clear filter | I02 |
| | `p10-c-mobile-390-users-list`: Member at 390 as the stacked list (the HTML holds the first 50 rows; the PNG shows the top) | I02 |
| | `p10-d-mobile-390-users-list-end`: the same list at its end, "Show 50 more (58 not shown)" in place of the pager | I02 |
| 11 User states (M7.2, M7.6) | `p11-a-own-account`: Lee M on his own page: Email as read-only text with the "Your account" caption, Admin language, Actions ▾ open with only "Change password…" | I03 |
| | `p11-b-user-no-access`: Priya Shah on an administrator's page, in place: "You cannot change this user", "Only an administrator can change an administrator.", Go to Users | I03 |
| | `p11-c-user-not-found`: in place: "User not found", the help line, Go to Users | I03 |
| | `p11-d-user-field-errors`: Clara's Profile tab with the error count 2: the summary, "Company is required" (focused), Phone's pattern message | I03, I06 |
| | `p11-e-two-roles-account-tab`: Clara, in Member and Clients: the Account tab (Email only) and the tabs of both roles | I03, I06 |
| | `p11-f-update-roles-at-least-one`: Update roles with nothing ticked: the summary, and "Choose at least one role." under the group's danger line | I03 |
| | `p11-g-two-roles-second-role-tab`: Clara's Billing tab, from the Clients role | I03, I06 |
| | `p11-h-user-actions-menu`: Amara's Actions ▾ open: the title row, Change password…, a separator, Delete in red | I03 |
| 12 Role states (M7.7) | `p12-a-create-role`: a new role: the `shield_person` icon tile, the empty name box focused with no placeholder, the Sections tab, the "Add a tab first" hint, no Actions; breadcrumb Users / Create role | I04 |
| | `p12-b-delete-role-confirm`: "Delete 'Editor'?" with what its users lose, a red Delete | I04 |
| | `p12-c-role-no-access`: Priya Shah opens Admin, in place: "You cannot change this role", Go to Users; Admin selected in the tree | I04 |
| | `p12-d-mobile-390-role-sections`: Editor at 390: the hint on its own line, Add tab full width, the checkboxes wrap with 44 px targets | I04 |
| | `p12-e-mobile-390-role-properties`: Member's Profile tab at 390: the tab tools wrap, the property rows stack | I04 |
| 20 Languages, dictionary states (M7.4) | `p20-a-language-delete-refused`: a language in use (Welsh): "Welsh (United Kingdom) can't be deleted", the service's reason, Close (as `../types/t11-a`) | H03 |
| | `p20-b-edit-language`: "Edit language" with French (France) as sub-title: the drop-down, its help, the read-only ISO code | H03 |
| | `p20-c-language-row-menu`: French's row "…" open: the title row, Delete in red | H03 |
| | `p20-d-mobile-390-languages`: stacked rows, the "…" on non-default rows only | H03 |
| | `p20-e-mobile-390-dictionary-item`: the dictionary item panel as the 390 sheet | H04 |
| 21 Audit log states (M7.8) | `p21-a-audit-log-end-of-page`: `p07-a` scrolled to its end: rows 13–25 and the pager | H05 |
| | `p21-b-audit-log-no-matches`: "No entries match “Islington rooftop”", the help line, Clear filter; no pager | H05 |
| | `p21-c-audit-log-empty`: a new site: "Nothing in the audit log yet" and its help line; no filter, no pager | H05 |
| 22 Global settings (M7.10) | `p22-a-ip-list-without-your-address`: your own address removed from the list, not saved yet: "Your address, 81.2.69.142, isn't in the list." under the list | H02 |
| 23 SEO checker (M7.9) | `p23-a-seo-checker`: the page "SEO checker": the Page address row with Run SEO checks beside the box | H07 |
| | `p23-b-seo-checker-running`: Run busy ("Running SEO checks…") with Stop; the results so far and a skeleton row | H07 |
| | `p23-c-seo-checker-results`: the Results card: a row per result (status tile, the check's name with its kind as screen-reader text, the message, extra lines), all 11 built-in checks in run order | H07 |
| | `p23-d-seo-checker-page-not-loaded`: the danger alert in place of results | H07 |
| | `p23-e-seo-checker-address-refused`: an address without the scheme: the field error under the box | H07 |
| | `p23-f-mobile-390-seo-checker-results`: at 390, the box and a full-width Run stacked, then the results | H07 |
| 24 Redirects (M7.9) | `p24-a-redirects`: "SEO redirects": Filter by From URL; Domain, From URL, To URL (an arrow, cut with an ellipsis), Match, Type, Last updated ↓, a row "…" | H08 |
| | `p24-b-create-redirect`: the panel: Domain, From URL (focused), Regular expression, To URL, Permanent redirect (on) | H08 |
| | `p24-c-edit-redirect-regex`: "Edit redirect" with "^/news/.*" as sub-title, the regex note and its link | H08 |
| | `p24-d-redirect-refused`: a loop refused: the summary and the message under To URL; no toast | H08 |
| | `p24-e-delete-redirect-confirm`: "Delete '/about-us'?", a red Delete | H08 |
| | `p24-f-redirects-empty`: "No redirects yet" and its help line | H08 |
| | `p24-g-mobile-390-redirects`: stacked rows: From URL; → To URL; type, regex, domain | H08 |
| 25 Sitemaps (M7.9) | `p25-a-sitemaps`: "Sitemaps": Name, Website root, File, a row "…"; no sorting, no paging | H09 |
| | `p25-b-create-sitemap`: "Create sitemap": Website root (the content picker), Domain (filled in), Name, Content types (today's ListBox, page types only) | H09 |
| | `p25-c-create-sitemap-no-root`: before a root is chosen: Save disabled with "Choose a website root first" beside it | H09 |
| | `p25-d-sitemaps-empty`: "No sitemaps yet" and its help line | H09 |
| 26 SEO checker panel and tab (M7.9) | `p26-a-seo-checker-panel`: the panel over a page (`../html/03-workspace-content`): the page's name as sub-title, the address filled in, the results (it runs as it opens), Close | C16 |
| | `p26-b-seo-property-checker-tab`: the page's SEO tab, the SEO property's "SEO checker" tab: Page address, Run, the results under a "Results" caption | E13 |
| 40 Settings landing (M8.1) | `p40-a-settings-landing`: for a non-administrator with no Settings dashboards: "Settings" with no tabs and no Create content type, one empty-state card "Choose a setting from the navigation"; b07-a's sidebar without Global settings, nothing selected | H01, K01 |
| | `p40-b-mobile-390-settings-landing`: the same at 390, the drawer closed | H01 |

**Sample data on the M7 pages:** the roles are Admin (`admin_panel_settings`, no "…"), Clients (a site-made role with no icon, so `shield_person`), Editor (`edit_note`) and Member (`badge`, the starting role), in name order. Lee M is an administrator. Priya Shah (an editor) is the viewer on the D68 pages (`p04-f`, `p11-b`, `p12-c`), as an administrator never sees them; her header shows Content, Media and Users. Editor opens Content, Media and Users on this site. Member has 108 users. Clara Whitfield is in Member and Clients. Member's tabs are Profile and Preferences; Clients has Billing; Editor and Admin have none.

## Basis in the real code
Code is cited as `path:line`; `ZC/` = `ZauberCMS.Components/`.
- **Users tree:** one Roles group sorted by name (`ZC/Admin/UsersSection/Navigation/UsersSectionTree.razor:79-81`); each role's own icon; "…" (Delete) on every role but Admin (R2.14, RV-21).
- **UsersList** (`ZC/Admin/UsersSection/UsersList.razor`): columns Username, Email, Last updated (`:27-39`). The pages draw R7.6: the role's name as the title, server paging at 50 a page, one filter over username and email, ordered by last updated (today `DateCreatedDescending`, `:71`).
- **UserEditor** (`ZC/Admin/UsersSection/UserEditor.razor`): the name in the header. The header has Update roles (`:56`), then Actions ▾ (`EntityActionsMenu`) with Change password… and, after a separator, Delete (`DeleteUserContextMenu.cs`); your own page has no Delete. Today Change password is a header button (`:57`); R7.7 moves it into Actions. Role tabs sit in the header tab row, with "Account" (Email, Admin language) first when role tabs exist; without role tabs there is no tab row. Admin language shows only when the user's roles open a section. ChangePassword is one RadzenPassword. UpdateRoles is a vertical CheckBoxList of role names with no icons (`ZC/Admin/UsersSection/Dialogs/UpdateRoles.razor:20-22`); "You can only give roles you are in yourself." shows only when a role is disabled (`:23-26`).
- **RoleEditor** (`ZC/Admin/UsersSection/RoleEditor.razor`): Sections is the first tab: the horizontal CheckBoxList of section names, no icons, disabled where you can't give the section (`:104-115`). Admin opens every section; its name is read-only and it has no Actions. Member is the starting role with no sections. The role's own tabs follow Sections; Add tab, Edit tab and Add property sit in the tab row; tab properties use the PropertyEditor row (as s06/t01).
- **GlobalSettings** (`ZC/Admin/SettingsSection/GlobalSettings.razor`): General (`../screens-05-12/s11-a`), Media and Identity tabs. Fields: Site name (not required), Default language (a text box, MaxLength 14), API keys; Max upload file size (bytes), Max image size (px), Allowed file types; Allow registration, Allowed admin IP addresses, Admin email addresses. Lists use `ZC/Shared/ListEditor.razor`, drawn as the E11 list editor (`../editors/e11-a`): the values first with an outlined trash Remove on each, then the new value box and an outlined Add. API keys use the same layout as a key/value grid. The IP warning uses the middleware's own check (`ZauberCMS.Core/Membership/Middleware/AdminAccessMiddleware.cs:180-195`).
- **Languages and dictionary:** `ZC/Admin/SettingsSection/Languages.razor` (today an inline Delete on each row, `:62-73`; R7.2 makes it a row "…"), `Dialogs/CreateLanguage.razor`, `LanguageDictionaries.razor`, `Dialogs/SaveLanguageDictionary.razor`; the refusals come from `LanguageService.cs:450-484`.
- **Audit:** descriptions are drawn exactly as Core writes them (`AuditExtensions`, `ContentService`, `LanguageService`); `ZC/Admin/SettingsSection/AuditLog.razor` pages 25 rows.
- **SEO:** `ZC/Seo/PageChecker.razor`, `SeoChecker.razor`, `SeoRedirects.razor`, `SeoSitemaps.razor`, `Seo/Dialogs/AddEditRedirect.razor`, `Seo/Dialogs/NewSitemap.razor`; the checks' names, messages and run order from `ZauberCMS.Core/Seo/Checks/`; the panel from `ZC/ContextMenus/ContentMenus/SeoCheckerContextMenu.cs`.
- **Settings landing:** `ZC/Admin/SettingsSection/SettingsIndex.razor`: with no dashboards a non-administrator sees the message (drawn as `p40-a`); an administrator goes to Global settings (`:67-71`, D444).
- **Media dashboard:** `ZC/Admin/Dashboards/MainMediaDashboard.razor`, dates as `Humanize()` writes them (`:40`); the Users landing `LatestUsersDashboard.razor` likewise (`:29`).
- **Recycle bin:** `RecycledItemNotice` (warning, "This item is in the recycle bin", Restore). `RestoreToPlace` ("{0} was in {1}, which is in the recycle bin…", "The top level", "{0} will be restored in {1}.").

## Decisions (one finished piece per screen; details in FLAGS.md)
- Checkbox lists are today's form control, drawn as Radzen's own checkboxes with names only (U1, RV-1; M7.3). There are no chips (T1 stays ListBox) and no bulk bars, row checkboxes or Copy/Paste anywhere.
- Members are users. When their roles have tabs, the account box is the first "Account" tab and the roles' tabs follow (RV-1: B5-U4 approved with a change; U3 and U4 superseded).
- The bin is the link pinned to the sidebar foot with a count badge (s07-a), in Content and Media. Its list opens in the workspace; each row has ⋯ with Restore and Delete (U5, resolved).
- The Users sidebar is one Roles group, as `s09-b` (redrawn 1 Dec, M2.5, AD-1). A role opens its users list; users are never tree nodes; roles have no "+"; Admin has no "…" and the other roles have Delete; each role shows its own icon. A role's page selects its role, a user's or member's page selects none (RV-21). The header "+" is Create role (R2.15).
- Red is used only for irreversible actions: Delete on a user, role, language, redirect or sitemap (the confirm's OK is "Delete", RV-1), and Delete and Empty recycle bin on the bin pages; the bin page header's Empty recycle bin is the light red button (guide §6.1). In a menu the destructive item comes last, in red, after a separator (RV-23). Confirm buttons use verb labels. Text is sentence case. Side panels have the one width (min(1200px, window − 64px), Lee 1 Dec 2026), so their rows keep the label column; rows stack at ≤768.
- **RV-42, users and roles:** the users list has one filter box over username and email, no column filters or sorting, newest updated first, 50 a page. Change password is an item in Actions ▾ (for yourself it opens Your account); Update roles stays a header button. No Delete on your own user. Not found and no access are shown in place with Go to Users. In the role editor Sections is the first tab, the tab tools sit in the tab row, and a role with no tabs says "Add a tab first, then add properties to it." A new role shows `shield_person`. A user's role tabs are ordered by role, then by tab order.
- **RV-43, Settings:** languages list Name, ISO code, Default and a row "…" with Delete, none on the default; the panel shows the ISO code as its own read-only row; a used language's refusal is a dialog. The dictionary has a column per language, and its item one row per language. Collections have one toolbar text filter. SEO checker results are Umbraco's health-check rows. Redirects are searched by From URL. Global settings lists are the E11 list editor.
- **RV-45, dashboards and landings:** a section with one dashboard shows no tab strip (Media, `p09-a`, `p09-b`); Users keeps its two tabs (`p04-a`). With no Settings dashboards a non-administrator sees an empty-state card (`p40-a`); an administrator goes to Global settings. Dashboard dates are as the code writes them (`Humanize()`).
- **RV-46, older pages aligned:** entity lists put their actions in a row "…" menu (languages, dictionary, redirects, sitemaps, the bins); every list and dashboard grid has one toolbar filter and no column filter pop-ups (`p04-a`, `p09-a`), none at 390; read-only values are text on `color-surface-alt` with no border and picked items read-only cards (`p08-a`, `p08-b`, `p08-f`, as `../media/k07-a`).
- **RV-47, shared CSS:** the shared classes in `../css/` are the spec for the product's CSS; this batch's copies were removed in M0.9. The pages are frozen from that pass.

## M3.8: recycle bin pages (1 Dec 2026)
Redrawn for P3 (ROADMAP M3.8, task R3.22; decision RV-28); approved by Lee on 1 Dec. Styles in `css/zauber-bin.css`
(`css/zauber-b5.css` untouched). Strings are in [`../workspace/README.md`](../workspace/README.md) (R3.22).
- **The sample story** (AD-13): "Materials", under Journal, was binned with its three articles; `p08-b` restores one of them
  ("was in Materials, which is in the recycle bin") to Journal.
- **A binned item** (`p08-a`, `p08-f`): the view bar (Content | Info) and Actions ▾, the tabs Content, SEO and Settings,
  the notice "This item is in the recycle bin" with Restore; no status badge and no footer. Since 1 Dec its values are
  read-only as `../media/k07-a`: text on `color-surface-alt` with no border (`.zauber-ro`), Hero image and Author as
  read-only picked cards (`.zauber-card-ro`) (RV-46).
- **The bin page** (`p08-g`, `p08-c`, `p08-j`; media `p08-d`): the title only (no Back, no "3 items"); Empty recycle bin
  as a light red header button (was "Delete all"); columns Name and Last updated, no sorting; an expand arrow on items
  with children. Each row's "…" has Restore and Delete in both bins (media's was "Delete permanently").
- **New pages:** `p08-k` the media bin empty; `p08-l` an item with descendants, expanded, with a child's menu open;
  `p08-m` page 2 of 2 ("51–58 of 58", the badge 58); `p08-n` the Empty recycle bin confirm ("Empty recycle bin?", a red
  "Empty recycle bin"); `p08-o` a row's Delete confirm ("Delete 'Materials'?", the same as `../workspace/c15-a`).
- **`p08-e`:** "Delete 'old-site-plan.pdf'?" with the real body (where it is still used; `MediaUsageText`). **`p08-h`:** the
  empty title is a heading.
- **Media sidebar:** `p08-d`, `p08-e`, `p08-i` and `p08-k` use `../shell/b05-a`'s sidebar since M2.6 (1 Dec).
- **Plugin items** on the bin's top-level node would show in an "Actions ▾" beside Empty recycle bin; the sample has none,
  so none is drawn (RV-28).
- **Left out:** a "Was in" column, who binned it, the item count and Back (Umbraco's bin page has none of them).

## Strings

New or changed `.resx` keys for the P7 and P8 tasks, from the pages here (the pages show the wording). R1.8 takes the
sentence-case changes; new keys come with their task. Keys are in ZauberCMS.Components unless "Core" is named. Every list
uses one key for "Clear filter" (`shared_clearFilter`) and one for "Filter by name" (`shared_filterByName`, shared with
the media folder and the content list view); "Last updated" is `general_lastUpdated` (R3.10). The recycle bin keys
(R3.22) are in `../workspace/README.md`.

- **R7.1** (`../screens-05-12/s11-a`, `p06-*`, `p22-a`): sentence case for `settings_globalSettings` "Global settings",
  `settings_siteName` "Site name", `settings_defaultLanguage` "Default language", `settings_apiKeys` "API keys",
  `settings_maxUploadFileSize` "Max upload file size", `settings_maxImageSize` "Max image size",
  `settings_allowedFileTypes` "Allowed file types", `settings_allowRegistration` "Allow registration",
  `settings_allowedAdminIpAddresses` "Allowed admin IP addresses", `settings_adminEmailAddresses` "Admin email
  addresses". Descriptions (C6): `settings_maxUploadFileSizeDescription` "The largest file that can be uploaded.",
  `settings_maxImageSizeDescription` "The widest or tallest an image can be. Bigger images are resized where possible.",
  `settings_allowedFileTypesDescription` "The file types that can be uploaded.",
  `settings_allowedAdminIpAddressesDescription` "Only these addresses can open the admin. Empty: any address can.",
  `settings_adminEmailAddressesDescription` "An account with one of these addresses becomes an administrator once its
  owner has proven the address."; `settings_allowRegistrationDescription` ends "Off: the registration page answers 404
  and its link on the login page is hidden."; `settings_siteNameDescription` and `settings_defaultLanguageDescription`
  end with a full stop. New: `settings_allowedFileTypesPlaceholder` ".gif", `settings_allowedAdminIpAddressesPlaceholder`
  "203.0.113.7", `settings_adminEmailAddressesPlaceholder` "name@example.com",
  `settings_allowedAdminIpAddressesMissesYou` "Your address, {0}, isn't in the list.",
  `settings_allowedAdminIpAddressesMissesYouHelp` "Once you save, you can't open the admin from here.",
  `settings_globalSettingsTabs` "Global settings tabs" (the tab list's name). `ListEditor` no longer uses
  `shared_addValuePlaceholder` ("Add a value and click plus") by default.
- **R7.2** (`p03-a`–`p03-c`, `p20-a`–`p20-d`): `settings_createLanguage` "Create language", `settings_editLanguage` "Edit
  language", `settings_isoCode` "ISO code". New `settings_languageCultureHelp` "Every culture .NET knows. Type in the open
  list to filter it.", `settings_editLanguageHelp` "Pages, domains and dictionary texts in this language stay with it when
  you choose another.", `settings_deleteLanguageRefusedTitle` "{0} can't be deleted", `shared_deleteNamedTitle` "Delete
  '{0}'?". Core: `languages_deleteRefusedInUse` and `languages_deleteRefusedInUseRecycleBin` end "Choose another language
  in Culture and hostnames first.", `languages_deleteRefusedDefault` ends "in Global settings first.". Reused:
  `general_language`, `settings_deleteLanguageWithTextsConfirm_*`, `settings_languageUsage*`.
- **R7.3** (`p03-d`–`p03-f`, `p20-e`): `settings_createDictionary` and `settings_createLanguageDictionary` "Create
  dictionary item" (C4), `settings_updateLanguageDictionary` "Edit dictionary item", `settings_dictionaryKeyDescription`
  "The text key the site's code uses to get the values.", `settings_dictionaryValuesCaption` "Set the value for each
  language". New `settings_dictionaryNoTextPlaceholder` "No text yet: pages in this language show nothing",
  `settings_dictionaryHasText` "Text in {0}", `settings_dictionaryNoText` "No text in {0}",
  `settings_dictionaryAllLanguages` "Text in every language", `settings_dictionaryFilter` "Filter by key",
  `settings_dictionaryFilterLabel` "Filter dictionary items by key".
- **R7.4** (`p07-*`, `p21-*`): `settings_auditLog` "Audit log". New `settings_auditLogFilter` "Filter by description",
  `settings_auditLogFilterLabel` "Filter the audit log", `settings_auditLogEmpty` "Nothing in the audit log yet",
  `settings_auditLogEmptyHelp` "Changes made in the admin are listed here, newest first.", `settings_auditLogNoMatch`
  "No entries match “{0}”", `settings_auditLogNoMatchHelp` "The filter looks for this text in each description.",
  `shared_clearFilter` "Clear filter". Reused: `general_date`.
- **R7.5** (`p23-*`–`p26-*`): `seo_seoChecker` "SEO checker" (also the page title; `seo_pageCheckerTitle` retired),
  `seo_runChecks` "Run SEO checks", `seo_redirects` "SEO redirects", `seo_createRedirect` "Create redirect",
  `seo_redirectType` "Type", `seo_regularExpression` "Regular expression", `seo_permanentRedirect` "Permanent redirect",
  `seo_permanentRedirectDescription` "On: permanent (301), which search engines remember. Off: temporary (302).",
  `seo_toUrlDescription` "Where visitors are sent: a path on this site (/new-page) or a full https:// address.";
  `seo_redirectDomainDescription` and `seo_fromUrlDescription` end with a full stop; `seo_addSitemap` and
  `seo_addNewSitemap` "Create sitemap", `seo_selectWebsiteRoot` "Website root", `seo_selectWebsiteRootDescription` "The
  top page of the pages the sitemap lists.", `seo_sitemapDomainDescription` "The address every page's address in the
  sitemap starts with.", `seo_sitemapNameDescription` "The file is named after it: /{0}.xml.", `seo_contentTypes`
  "Content types"; `contextMenus_seoChecker` and `editors_seoChecker` "SEO checker", `editors_addContent` "Add content",
  `editors_replaceContent` "Replace content". New `seo_runningChecks` "Running SEO checks…", `seo_results` "Results",
  `seo_editRedirect` "Edit redirect", `seo_permanent301` "Permanent (301)", `seo_temporary302` "Temporary (302)",
  `seo_redirectsFilter` "Filter by From URL", `seo_redirectsFilterLabel` "Filter redirects by From URL",
  `seo_redirectsEmpty` "No redirects yet", `seo_redirectsEmptyHelp` "A redirect sends visitors from an old address to a
  new one.", `seo_editSitemapTitle` "Edit sitemap", `seo_websiteRoot` "Website root", `seo_file` "File",
  `seo_chooseRootFirst` "Choose a website root first", `seo_sitemapsEmpty` "No sitemaps yet", `seo_sitemapsEmptyHelp` "A
  sitemap lists a site's pages for search engines. Each website root can have one." Core, sentence case for the check
  names and lines: `seo_aiContentCheck` "AI content analysis", `seo_wordCountCheck` "Word count check",
  `seo_headingOneCheck` "H1 checker", `seo_metaDescriptionCheck` "Meta description checker", `seo_pageTitleCheck` "Page
  title checker", `seo_canonicalLinkCheck` "Canonical link checker", `seo_imageAltCheck` "Image alt checker",
  `seo_responseStatusCheck` "Response status code checker", `seo_brokenLinksCheck` "Broken links checker",
  `seo_mobileFriendlyCheck` "Mobile-friendliness check", `seo_keywordMatchCheck` "Keyword match check",
  `seo_aiAverageSentenceLength` "Average sentence length: {0:F2} characters", `seo_aiShortSentenceRatio` "Short sentence
  ratio: {0:P2}", `seo_aiTransitionDensity` "Transition density: {0:P2}", `seo_aiRepeatedPhrases` "Repeated AI phrases:
  {0}", `seo_aiContentDetected` "Potential AI-generated content detected"; Core new `seo_wordCountGood` "Page contains {0}
  words.".
- **R7.6** (`../screens-05-12/s09-b`, `p10-*`): new `users_editRole` "Edit role", `users_roleUserCount_one` "Role · 1
  user" / `_other` "Role · {0} users", `users_filterByUsernameOrEmail` "Filter by username or email" (also the Users
  landing's placeholder), `users_filterLabel` "Filter users", `users_usersInRole` "Users in {0}" (the grid's name),
  `users_noMatches` "No users match “{0}”", `users_noMatchesHelp` "Filtering looks at usernames and email addresses. Try
  fewer letters.", `shared_clearFilter` "Clear filter". Reused: the pager's "{0}–{1} of {2}" (R3.20) and
  `shared_treeShowMore_*` with its "not shown" count.
- **R7.7** (`p04-b`–`p04-e`, `p04-h`, `p05-*`, `p11-*`): new `users_accountTab` "Account", `users_userNotFoundText`
  "There’s no user at this address. They may have been deleted, or the link is out of date." (the title is Core
  `membership_userNotFound` "User not found"), `users_goToUsers` "Go to Users", `users_changePasswordAction` "Change
  password…", `users_tabsOn` "Tabs on {0}" (the tab list's name, also on the role editor). Changed:
  `users_ownAccountCaption` "Change your own email address and password in “Your account”, from the account menu.",
  `users_atLeastOneRole` "Choose at least one role.", `users_deleteUser` "Delete '{0}'?", `users_deleteUserConfirm`
  "Their name, email address, password and profile are erased. This can't be undone." (C2), `users_updateUsersRoles`
  "Update roles", `users_lastUpdatedAgo` "Last updated {0}"; sentence case for `users_changePassword` "Change password",
  `users_updateRoles` "Update roles", `users_newPassword` "New password", `users_rolesUpdated` "Roles updated",
  `users_passwordUpdated` "Password updated", `users_saved` "'{0}' saved". Optional, Core: `membership_propertyRequired`
  "{0} is required." (with a full stop, as the pattern message). Reused: `users_cannotChangeUserTitle`, Core
  `sections_onlyAdminChangesAdmin`, `shared_fieldsNeedAttention_*`, `shared_propertyPatternMismatch`.
- **R7.8** (`p02-*`, `p04-f`, `p04-g`, `p12-*`): changed `users_roleSectionsHelp` "Users in this role can open these
  sections of the admin. With none ticked, the role gives no access to the admin.", `users_addTabFirst` "Add a tab first,
  then add properties to it.", `users_deleteRole` "Delete '{0}'?", `users_deleteRoleConfirm` "Its users lose the role,
  and with it the sections it opens. This can't be undone."; sentence case for `users_addProperty` "Add property",
  `users_addTab` "Add tab", `users_editTab` "Edit tab", `users_createRole` "Create role", `users_deleteThisTab` "Delete
  this tab", `users_chooseIcon` "Choose icon". Reused: `users_cannotChangeRole`, Core
  `sections_onlyAdminChangesAdminRole` and `membership_adminRoleCannotBeRenamed`, `users_onlyYourSections`,
  `users_adminRoleSections`, `users_startingRoleSections`, `users_emptyTab`, `users_emptyTabHint`.
- **R8.3** (`p40-*`, `p09-*`, `p04-a`, `../screens-05-12/s08-b`): `settings_chooseFromNavigation` "Choose a setting from
  the navigation." becomes "Choose a setting from the navigation" (now the empty state's title); new
  `settings_chooseFromNavigationHelp` "Each item in the Settings navigation opens its own page here."; the landing no
  longer shows `settings_createContentType`. The landings' filter labels: new `dashboards_filterLatestMedia` "Filter
  latest media by name", `dashboards_filterLatestContentTypes` "Filter latest content types by name",
  `dashboards_filterLatestUsers` "Filter latest users", with the placeholders `shared_filterByName` "Filter by name" and
  `users_filterByUsernameOrEmail`.

## Self-critique / weak spots
- Audit rows read awkwardly ("Recycle Binned") because they're stored data (C1).
- p04-b has a lot of empty canvas for an editor with two fields. That's honest to the feature.
- The dictionary placeholder "No text yet: pages in this language show nothing" is a statement, where placeholders are
  usually examples (guide §6.2). It is kept because AD-6 names it.
- The empty role tab keeps a primary Add property beside the footer's Save, as the approved `../types/t01-b` does; Add
  property in the tab row is outlined.
- At 390 the users list's "Show more" loads 50, the same query as the desktop page; the screens README's rule 8 says 20
  for list views.
- Menu rows are drawn with the shared `.zauber-menu .item` at 32 px (`p11-h`, `p20-c`); check guide §6.13 for the row
  height the build uses.

## QA (final run, after all fixes)
- **Tag balance:** 64/64 ok.
- **Contrast (WCAG 2.2 AA, light and dark):** 72/72 pages, 0 fails (re-run 30 Nov after the U5 redraw).
- **Tap targets at 390 and 375:** all batch-5 controls are ≥ 44 px. One shared-surface item is listed on every mobile page: the header logo `.zauber-brand`, which measured 43.56 × 44. It has since been fixed in `../css/zauber-components.css` (`min-width: 44px` at ≤768px). It now measures 44 × 44, and the mobile @2x PNGs were re-rendered.
- **Eye check:** done for all 32 pages in light and dark at 1440 and 390. Fixes made after the first pass:
  - small-panel label stacking
  - Languages "Used by" column width
  - dropdown text alignment on mobile
  - the invented Account tab, Roles row, password help and show-password button removed (the Account tab came back in M7.2 under RV-1)
  - "Create under" removed from binned nodes
  - audit rows made exact
  - switch "On/Off" text removed (not in the real control)
- **Shared surface:** every file the pages link is byte-identical (sha256) to the copy in `Docs/ui-ux/mockups/`; Design's token sync check passed.
- **1 Dec (M7, M8.1):** tag balance and unique ids clean on every new and redrawn file; 44 px targets at 390 clean (the one gap, a short alias chip, is fixed by `min-width: 44px` on `.zt-palias` in `../types/css/zauber-types.css`); eye check in light and dark at 1440 and 390; each redraw compared with a render taken before it.
- **1 Dec (alignment and M0.9):** every page was rendered before and after both passes. The pictures that changed on purpose: `p04-a`, `p08-a`, `p08-f`, `p09-a`, `p09-b` (the alignment above); `p08-h`, `p08-k`, `p10-b`, `p21-b`, `p21-c`, `p24-f`, `p25-d` (the empty state's title and line in their type roles); `p11-a` (the shared read-only value, a sub-pixel shift). `p08-b` (under its panel), the sidebars of `p08-d`, `p08-e`, `p08-i`, `p08-k` (markup only) and the dialog titles of `p03-c`, `p04-e`, `p08-e` render as before.

## Rebuild
Render with `../src/render.py` (`../src/README.md`). The original build, QA scripts are not in the repo.

**Frozen (Lee, 1 Dec; RV-47):** after the design-track commit these pages are the frozen record of the approved design. A
later change to `../css/`, `tokens/` or the app's CSS never means re-rendering the PNGs; only a screen whose design
changes gets its own pages redrawn (`../src/README.md`).
