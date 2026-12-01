# ZauberCMS admin UI & UX: the build roadmap

**What this is:** the one phased plan for the admin/backoffice redesign. Agents work through it top to bottom. It
holds every build task (`R…`), every backend fix (`RB…`), every mock-up still to draw (`M…`), what is deferred or out of
scope, and the **one decision register** for the programme. Nothing about phases or scope lives anywhere else: the guide's
§13 and §16 point here.

**Read first:**
1. `UI-UX-GUIDE.md`: the rules, tokens and component specs. Mandatory.
2. This file.
3. `SCREENS.md`: screen IDs and mock-up status.
4. `REVIEW.md`: the 30 Nov 2026 review. Every `COMP-`, `BL-`, `SC-`, `TY-`, `AD-` and `DOC-` ID in this file is explained there.
5. `BLOCKLIST-CURRENT.md`, before P4.

**Baseline:** `rework-2026` at `d58842eb` (30 Nov 2026). Code citations are `file:line` at that commit; re-check them
before editing.

## Where things stand (30 Nov 2026)

- **The build is not approved yet** (OL-1). No app code until Lee says go. P0 and PB start first.
- **Stage 1 mock-ups are approved.** So are M0.1–M0.4, M0.7 (one side-panel width), M0.8 (the dark theme) and
  M2.1–M2.5 (shell and trees), approved by Lee on 1 Dec: P2 has every mock-up it needs. Batches 2–7 are drawn and
  awaiting Lee's review. The 30 Nov review found
  redraws they need first; they are the M-tasks below.
- **Scope is settled.** Lee decided on 30 Nov to build Preview on site, Publish with descendants and Created by. Search,
  scheduling, blueprints, invite, log viewer, media types, member types, granular permissions and the Help link are not
  in this programme. See "Not in this programme".
- **Compositions have proven data-safety bugs** (REVIEW §3.1, GitHub #86 and #50 still reproduce). Phase PB fixes them,
  and it must be done before P5.

## How to work through this file

**Rules for every task:**
1. **No dead or placeholder UI.** Every control is wired and tested end to end on a scratch database. A control whose
   feature isn't built is left out: never stubbed, never "coming soon", never disabled for show. This also applies to
   what a mock-up draws. If it draws something no task here builds, leave it out and record it in the Progress log.
2. **No build without an approved mock-up.** A task that lists screens or M-tasks stays *Blocked: mock-up* until every
   one is drawn in light and dark and approved by Lee.
3. **Lee decides scope.** Nothing in "Deferred" or "Not in this programme" is built, and none of its controls appear,
   until Lee moves it into a phase.
4. **Keep this file current.** Set Status when a task starts and when it finishes. Put the commit hash in the Progress
   log (`UI-UX-GUIDE.md` §17) and commit this file with the work. *Done* only when the acceptance tests pass locally and
   exist under the names given.
5. **Never push, merge or force-push** without Lee's explicit OK. Make small local commits on `rework-2026`.

**Build task status** (use exactly these):

| Status | Meaning |
|---|---|
| *Not started* | Waits only for the build go-ahead and its dependencies |
| *Blocked: mock-up (M…)* | Waits for the named M-tasks to be drawn and approved |
| *Ready* | Go-ahead given, mock-ups approved, dependencies *Done* |
| *In progress* | Being built |
| *Done* | Acceptance tests pass locally |

**Design task (M…) status:** *To draw* · *Drawn, awaiting Lee* · *Approved*.

**Sizes:** tiny, small, medium, large or huge. These are relative effort, never hours.

**Tests:**

| Kind | Where |
|---|---|
| **E2E** | Playwright for .NET in `tests/ZauberCMS.Admin.E2E` (made in R0.1), on a scratch database only |
| **bUnit** | `tests/ZauberCMS.Components.Tests` |
| **Unit** | `tests/ZauberCMS.Core.Tests`. "(3 DBs)" means SQLite, SQL Server and PostgreSQL, as `ProviderQueryTests` does |
| **Guard** | The design-system guard (R0.3, R1.7) |
| **Snap** | Visual snapshots at 390/768/1280/1440/1920, light and dark (768 from guide §10 rules; RV-9) |
| **Axe** | axe-core WCAG 2.2 AA |

Test names are the names to create. Keep them, so this file stays traceable.

**Definition of done (every phase):**
1. Every task in the phase is *Done*, and every acceptance test passes locally on the scratch DB.
2. The full suite (`dotnet test --solution ZauberCMS.sln -c Release`), the guard, Snap and Axe (0 violations) are green.
   A release build has 0 warnings.
3. The phase's keyboard journeys pass (guide §14.2).
4. A fresh doublecheck review (a new agent with no build context) has run over the phase's whole diff, and its findings
   are fixed.
5. Docs that the phase made wrong are updated in the same change: the project docs named in the tasks, and release notes
   for anything a consumer could notice (AGENTS.md "Definition of Done").
6. Before/after pairs are saved for Lee. This file's statuses and the Progress log row are updated.
7. Lee has signed off the phase (per phase; OL-4).

**Parallel work:**
- **PB** touches Core only, so it runs in its own worktree alongside P0–P4.
- **P5, P6 and P7** can run in parallel after P3. They each touch their own section folders; keep shared-component
  edits small and additive.
- Parts that edit the same markup run one after another.

## Phase overview

| Phase | Name | Size | Starts when |
|---|---|---|---|
| P0 | Baseline and test harness | small | Build go-ahead (OL-1) |
| **PB** | **Backend fixes: compositions and element types** | large | Build go-ahead; alongside P0–P4; **done before P5** |
| P1 | Foundation: theme, tokens, buttons, forms, Tailwind out | large | P0 done |
| P2 | Shell, navigation and trees | large | P1 done; M0.1, M0.4, M2.* approved |
| P3 | Content workspace, side panels, states kit, property editors, recycle bin | huge | P2 done; M3.* approved |
| P4 | Block list editor, including nesting and block settings | huge | R3.1, R3.4–R3.8 done; M4.* approved |
| P5 | Structure: content, element type and composition editors | large | P3 and **PB** done; M5.* approved |
| P6 | Media | medium | P3 done; M6.* approved |
| P7 | Settings, languages, dictionary, SEO, logs, users and roles | large | P3 done; M7.* approved |
| P8 | Dashboards, sign-in, installer, system and empty states | medium | P6 and P7 done; M8.* approved |
| P9 | Accessibility and polish sweep | medium | All above done |

## Design track: mock-ups to draw before each phase (M-tasks)

Any agent can draw these: the HTML pages are the source and `mockups/src/render.py` renders them (`mockups/src/README.md`, M0.3). Lee approves each before its phase starts. Every drawing is light and dark, desktop 1440, plus 390 where the screen has a mobile layout. Mark
superseded pages by moving them to the batch's `*-superseded/` folder.

| ID | Gates | What to draw or redraw (REVIEW refs) | Status |
|---|---|---|---|
| M0.1 | P2+ | **Header on every page:** logo, sections, appearance toggle, avatar. No Search (SB5) and no Help (SB10). Mobile: menu, logo, section name, avatar. Re-render every batch; update DIRECTION.md and `00-direction` (SC-1, AD-17) **Drawn 1 Dec:** 238 pages (every current and deferred page) re-rendered; `00-direction`, `DIRECTION.md`, `DIRECTION.png` and `DIRECTION.pdf` updated **Approved by Lee, 1 Dec.** | Approved |
| M0.2 | P2+ | Move batch-local surface overrides into `mockups/css/zauber-surface.css` and write them into guide §6.14: stacked labels in M/L side panels (S2; superseded on 1 Dec by L-6: rows keep the label column at the one width), 44×44 numeric steppers at ≤768 (S3), the 390 view bar and header meta (TY-9). No non-token values **Drawn 1 Dec:** S2 as one panel-size rule (RV-19); S3 as `.zauber-num` in `zauber-components.css` and guide §6.2; the 390 view bar (three or more views), header meta, actions and tab tools in `zauber-surface.css` and §6.14 **Approved by Lee, 1 Dec.** | Approved |
| M0.3 | all | Commit the mock-up build sources (shared surface builder, render scripts, `tokens/src`) to `Docs/ui-ux/mockups/src/` and `Docs/ui-ux/tokens/src/` with a README on how to rebuild, including @2x renders on demand (they are gitignored, OL-3); `tokens.json` stays the source of truth (DOC-8) **Done 1 Dec, differently (RV-18):** the Design Manager's builders weren't on this machine, so the HTML pages are now the source. Added `mockups/src/render.py` + README and `tokens/src/build_tokens.py` + `layer.css` + README; the token build reproduces `overrides.css` exactly and `--check` guards it **Approved by Lee, 1 Dec.** | Approved |
| M0.4 | P2 | Reference-sheet fixes: `02b` without the Scheduled state (SB3) and with the "Show 100 more" paging caption (`TreeLoadMore.PageSize` = 100); `02` tree menu without the "Del" hint (SC-6, SC-17) **Drawn 1 Dec:** `02b` Protected cell only, "100 children a page" caption; `02` menu without "Del"; every paging row uses the real string "Show 12 more (12 not shown)" (`shared_treeShowMore`) **Approved by Lee, 1 Dec.** | Approved |
| M0.6 | P3+ | Move rules every batch copies into `mockups/css/zauber-components.css` and guide §6: the closed dropdown (`.z5-dd`, `.zt-dd`, `.zsh-dd` → `.zauber-dd`), alert tones (`.zauber-alert.ok`/`.warn`) and the text-box focus ring (`.rz-textbox.is-focus`); batch copies removed, pages re-rendered only where the picture changes **Drawn 1 Dec:** `.zauber-dd`, `.zauber-alert.info`/`.warn` and `.rz-textbox.is-focus` in `zauber-components.css` (guide §6.2, §6.13); the batch copies removed, each batch keeps only the width it sets; 38 PNGs re-rendered where the picture changed | Drawn, awaiting Lee |
| M0.7 | P2+ | **One side-panel width (L-6):** every panel at `min(1200px, window − gap)`, stacked as Umbraco stacks same-width sidebars; size classes removed from every page; `s05-a` reworked; `f10-b` drew no panel size, and M4.1's v2 must not add one **Drawn 1 Dec:** 92 pages; stacked panels 64px a level; catalogue and editor picker use auto-fill grids; Your account rows labelled **Approved by Lee, 1 Dec.** | Approved |
| M0.8 | P1+ | **Dark theme like shadcn/ui's (L-7):** new dark token values and ramp, dark fixes in the component layer and mock-up CSS, `01-tokens-dark`, `contrast.md`; every dark page re-rendered **Drawn 1 Dec:** shadcn zinc dark palette (accent kept), header = page background + hairline, 2 dark-only layer settings (flag 28), `contrast.py` (104 pairs pass), every dark page re-rendered **Approved by Lee, 1 Dec.** | Approved |
| M2.1 | R2.10 | A08: account menu and the current-user panel ("Your account": name, email, password, admin language, sign out) **Drawn 1 Dec:** `shell/a08-a` menu, `a08-b` Your account (the one panel width; Name and Admin language as labelled rows), `a08-c` email link sent, `a08-d` password refused, `a08-e`/`a08-f` the panel at 390, `a08-g` the 390 menu with the appearance item (RV-20) **Approved by Lee, 1 Dec.** | Approved |
| M2.2 | R2.13 | A10: section load failure with Retry **Drawn 1 Dec:** `shell/a10-a` (1440), `a10-b` (390, drawer open) **Approved by Lee, 1 Dec.** | Approved |
| M2.3 | R2.6, R2.15 | B03: the "…" menus for Media, Structure, Settings and Users trees (real items only), and the Users/Settings nav-group "+" and "…" (Create role; Create language; Create dictionary item) **Drawn 1 Dec:** `shell/b03-a-tree-menus` (RV-23) **Approved by Lee, 1 Dec.** | Approved |
| M2.4 | R2.5 | B05–B07: tree states in Media, Structure (folders; "+" only on folders) and Settings **Drawn 1 Dec:** `shell/b05-a` Media, `b06-a` Structure, `b07-a` Settings tree-state sheets; the older sidebars on `s06`/`s07`/`s11-a` follow in M2.6 **Approved by Lee, 1 Dec.** | Approved |
| M2.5 | R2.14 | B08: the Users sidebar on `p02-*`, `p04-*`, `p05-*` redrawn as `s09-b` (one Roles group, roles open the users list, no user nodes, no "+ Create under", no "⋯" on Admin) (AD-1) **Drawn 1 Dec:** the 26 batch 5 pages and `s09-b`: one Roles group, the role's own icon, "…" (Delete) on every role but Administrators, a role's page selects its role, a user's or member's page selects none (RV-21) **Approved by Lee, 1 Dec.** | Approved |
| M2.6 | P5, P6, P7 | Bring the sidebars drawn on other pages in line with `shell/b05-a`–`b07-a`: `s06-*` (types in name order, "+" on folders only, actions on the group captions), `s07-*` (level-2 rows are `aria-level="2"`), `s11-a-*` (a Languages group; groups in code order Settings, SEO, Languages, Advanced; real labels and icons; actions on the captions), and every batch 4–7 page that copies those sidebars | To draw |
| M3.1 | R3.10, R3.11, R3.20 | C06 Info view `04`: "Created … by" (SB9 approved); no page "Referenced by" (SB7); no blueprint line; history rows show only version number, Draft/Published badge, by, date and stored comment; Template as a dropdown; a "Page" card (URL, Hide from navigation, Internal redirect); no header "Roll back…"; redirect "…" = Edit, Delete (SC-2, SC-3, SC-8) | To draw |
| M3.2 | R3.4–R3.8, R3.21 | C02/C03/C04/A06: "Published, with changes" badge; loading; not found; a long name at 1280; dark `02d` (A06) and dark `03-workspace-content-validation` (C03); one validation summary string; Unpublish neutral (not red); publish menu with "Publish with descendants…" (SB2) (SC-7, SC-9, SC-15, DOC-6) | To draw |
| M3.3 | R3.9 | C05 unsaved prompt per guide §7.3: "Discard unsaved changes?", "Keep editing", danger "Discard" (SC-7) | To draw |
| M3.4 | R3.16 | C07 version comparison; C08 create content (choose a type, with and without a parent); C10 Copy, Move, Sort; C11 Public access; C12 Culture and hostnames; C15 delete-permanently confirm | To draw |
| M3.5 | R3.12, R3.13 | C17 Save and preview / Preview on site (SB1); C19 Publish with descendants dialog with its summary (SB2) | To draw |
| M3.6 | R3.17–R3.19 | E01–E14: every property editor in default, focus, error and read-only states; E04 picker panel (`s05-c` meta lines limited to name, icon, image, path); E05 crops panel; E07 Insert link / Insert media | To draw (partly in `03`) |
| M3.7 | R3.2, R3.3 | K02 busy buttons; the inline error with Retry; `s09-a`/`s12-b` paging text matching the rows; `s12-a` button inside the dialog; empty-state title size; `s12-b` dark seam; toast samples only for real behaviour (SC-15, SC-18) | To draw |
| M3.8 | R3.22 | C21/G08 recycle bin pages: `p08-a`/`p08-f` with the view bar and Actions ▾; media bin empty; a binned item with descendants; more than one page; the Empty recycle bin confirm from the page header; labels "Empty recycle bin" and "Delete" with a verb on the OK button; fix the `p08-b` sample data; date order only (no Name sort); K07 content read-only (AD-3, AD-4, AD-13, AD-14) | To draw |
| M4.1 | R4.7, R4.10c | D16 `f10-b` v2: per-block-type rows (element type, settings element type; no panel size, L-6), Min, Max, Add-button label, Stylesheets; a "min greater than max" error; mobile | To draw |
| M4.2 | R4.8, R4.10d | D14: the Content \| Settings header view switch with the Settings view filled in; a type without settings (no switch); a multi-tab element type; the read-only Settings view | To draw |
| M4.3 | R4.3 | A block opened in the side panel (one width, L-6); the catalogue in its own panel with no covers and no folders; "No block types match" | To draw |
| M4.4 | R4.4 | The Close-all confirm (Keep / Discard / Stay). No "Move to position…" (dropped) | To draw |
| M4.5 | R4.4 | Mobile: level 5+ at 390 (breadcrumb "…", peeks) and the Settings view at 390 | To draw |
| M4.6 | R4.6, R4.7, R4.12 | A refused page Save ("before this page can be saved"); level 2 after Back with errors; a nested list's min/max error after a refused save | To draw |
| M4.7 | R4.1, R4.2, R4.5 | Redraws: `bl-01`, `bl-03`, `bl-08` with Settings only on types that have settings and a meta line of type name + description; `bl-02` without the "Hero · Only 1 per page" card; `bl-00b` with Add left out at max (§8.8), corrected not-allowed copy, the real label fallback, session-only collapse, a delete confirm saying "Everything inside it is removed too" (BL-2–BL-5, BL-14–BL-18) | To draw |
| M5.1 | R5.1–R5.6, R5.14 | Redraws: `s06-b` (no composition number box, the real hint, no tab strip in reorder); `t07-b` (Compositions ListBox, no Preview row); data text on `t01-a`, `t05`, `t07-a`, `t08-b` ("Last updated … by" only, no child count, the validation pattern); `t02-a/b` and `t10-b` with the RV-10 groups, no group dropdown, no arrow-key hint, `t02-b` showing the 9 name matches; footers of `t03-b`, `t03-c`, `t04-a`, `t04-b`; rename the sample tab called "Settings" (TY-1–TY-5, TY-7, TY-10, TY-15) | To draw |
| M5.2 | R5.7 | F12: create type, element type and composition (a new type opens with one "Content" tab), copy, folder editor (TY-12) | To draw |
| M5.3 | R5.16 | F13: move panel; delete refused for a type in use and for a folder with types; element-type delete refused naming pages and state; property and tab delete confirms; the Is element type switch refused when in use (TY-11, COMP-11) | To draw |
| M5.4 | R5.18 | F14: Export on a type's "…", Import on the Structure group "…", an alias clash refused, missing compositions reported | To draw |
| M5.5 | R5.19 | Type editor validation: alias clashes (own, composition, between two compositions) and tab error counts (TY-13) | To draw |
| M5.6 | R5.1, R5.2 | Alias behaviour: following the name before the first save, locked after, the header unlock state (TY-6) | To draw |
| M5.7 | R5.2 | A property row whose editor has no settings (no Settings action) (TY-8) | To draw |
| M5.8 | R5.5 | `f10-j-b` list Data tab in Datasource mode; mobile reorder; mobile list Data tab (S6, TY-17) | To draw |
| M5.9 | R5.17 | The removal warning: removing a composition, property or tab shows the pages, values and blocks that will be deleted (COMP-3) | To draw |
| M6.1 | R6.3 | G05: media item workspace (image, file, SVG) with Referenced by | To draw |
| M6.2 | R6.4 | G06: create media, create folder | To draw |
| M6.3 | R6.4 | G07: move media panel | To draw |
| M6.4 | R6.1, R6.2 | G02/G03 redraws: no Upload tab (drop zone and inline queue on the Media view, Upload button as the keyboard path); rejected files listed as "These files weren't added"; busy and ready only; no folder card counts; grid skeleton and "Show more"; filter by name and sort kept; `s07-f` primary action the same as desktop (SC-5, SC-7, SC-11) | To draw |
| M6.5 | R6.3 | K07: binned media item, read-only | To draw |
| M7.1 | R7.7 | Sample data: seeded role names ("Admin", "Member"), in the sidebar and the page content together (M2.5 kept "Administrators", "Editors", "Members" on both); no admin language picker on members (their roles open no section) (AD-17) | To draw |
| M7.2 | R7.7, R7.8 | I03/I04 headers: "Actions ▾" not "⋯"; tab tools in the tab row; the user's account box as the first "Account" tab when role tabs exist (B5-U4); role Sections as a tab (AD-8) | To draw |
| M7.3 | R7.8 | I04: role section access without section icons (AD-9) | To draw |
| M7.4 | R7.2, R7.3 | H03/H04: delete confirm on a deletable language; the refusal for a used language; no Delete on the default; Edit language panel; dictionary placeholder "No text yet: pages in this language show nothing"; mobile (AD-5, AD-6) | To draw |
| M7.5 | R7.6 | I02: server paging, filter with no results, mobile 390 | To draw |
| M7.6 | R7.7 | I03 states: your own account, no access (D68), not found, field errors, two roles with tabs, "at least one role" error; the footer breadcrumb on a user's or member's page is Users / name, without a role (the address carries none, RV-21) | To draw |
| M7.7 | R7.8 | I04: create role, delete role confirm, no access, mobile, a role with no tabs (AD-11) | To draw |
| M7.8 | R7.4 | H05: empty, filter with no results, 25 rows a page, text filter (AD-15) | To draw |
| M7.9 | R7.5 | H07–H09 and C16: page checker, redirects (+ add/edit), sitemaps (+ new), SEO checker panel | To draw |
| M7.10 | R7.1 | H02: Site name not required; per-list placeholders; one +/− style; the IP allow-list warning when your own address is missing (AD-12) | To draw |
| M8.1 | R8.3 | H01: Settings landing | To draw |
| M8.2 | R8.2 | C13: unpublished content list panel | To draw |
| M8.3 | R8.4 | J01: lockout state (after 6 wrong passwords); the base page with neither Register nor an external login; Show password | To draw |
| M8.4 | R8.4–R8.6 | J02 forgot/reset; J03 register, confirm email, external login; J04 access denied; J05 every installer step plus the existing-site path (D500); J06 admin 404/403; J07 IP refusal page (RV-11); J08 site fallbacks | To draw |
| M8.5 | R8.2 | C01 `s08-a`/`s08-c`: type icons (not thumbnails) in Your activity; parent and status lines from real data; no stat tiles, no Continue editing (SC-5, SC-13) | To draw |

## P0. Baseline and test harness

**Size:** small. **Goal:** nothing changes visually. Every later phase gets a safety net and a "before" picture.

| ID | Task | Screens | Depends on | Size | Acceptance | Status |
|---|---|---|---|---|---|---|
| R0.1 | Create `tests/ZauberCMS.Admin.E2E` (Playwright .NET, xUnit). A fixture starts the app on a **scratch SQLite DB**, seeded through the real services with fixed sample content (pages with blocks nested 3 deep, a page whose block list has a composition-provided property, media, types incl. compositions, users, roles, languages), signs in as admin and tears down. Never `app.db` or a live DB | — | go-ahead | small | E2E `SmokeTests.Admin_signs_in_and_opens_every_section` passes twice in a row with a fresh DB each time | Not started |
| R0.2 | Before-snapshots of about 25 screens (A02–A05, B01, C02–C06, D01, D06, F02, F09, G02, G05, H02–H05, I02–I04, J01) at the Snap widths, light and dark; an axe report and a keyboard baseline, saved as artefacts (not committed) | today's screens | R0.1 | small | E2E `BaselineSnapshotTests` writes the full set; known axe failures listed in the Progress log | Not started |
| R0.3 | Design-system guard baseline: new `DesignSystemGuardTests` counting inline `Style=`, Tailwind classes in admin files, `!important`, raw hex and off-vocabulary buttons into an allow-list that may only shrink. It lives only through P1: R1.7 folds it into the existing typography guard with an empty list, so D406 (no known offenders) holds after P1 (RV-12) | — | R0.1 | tiny | Unit `DesignSystemGuardTests.Violations_never_exceed_baseline` passes, and fails when one inline style is added | Not started |

## PB. Backend fixes: compositions and element types

**Size:** large. **Goal:** composition and element-type changes never lose or strand content, and deletes say exactly
what blocks them. All of it is Core work with no admin markup, so there is no mock-up gate. **No migrations.** Every
task needs a release note (behaviour a consumer can notice). Writes go through `SaveChangesAndLog` (AGENTS rule 5).
Evidence and repro notes: REVIEW §3.1.

| ID | Task | Depends on | Size | Acceptance | Status |
|---|---|---|---|---|---|
| RB.1 | **Element-type delete by reachability** (COMP-1, COMP-2, COMP-11; GitHub #86). Replace the "live block" heuristic (`ContentService.ContentTypes.cs:336-416`) with a walk from owning pages (live values, stored drafts and recycled pages) through `NestedContentTree` and the `RelatedContentId` chain (`ContentService.Tree.cs:272`), as purge does (`ContentService.Delete.cs:104-115`). Rows nothing reaches are orphans, purged with their tag links in the same save. The refusal names the pages and their state (live, draft, recycle bin) (`Content.resx:82`) | go-ahead | medium | Unit (3 DBs) `ElementTypeDeleteTests.Blocks_only_a_removed_composition_reached_do_not_block_the_delete`, `A_block_only_a_page_draft_reaches_blocks_the_delete`, `A_block_inside_an_unreachable_block_is_purged`, `A_recycled_pages_block_blocks_the_delete_and_says_recycle_bin` | Not started |
| RB.2 | **Property alias rename carries values** (COMP-4; GitHub #50). The type save updates `ContentPropertyValue.Alias` by `ContentTypePropertyId`, for the type and, for a composition, every type using it; rewrites stored drafts; version restore takes the alias from the current type (`ContentVersioningService.cs:571-600, 1000-1080`; `ContentService.Save.cs:640-661`) | go-ahead | small–medium | Unit `PropertyAliasRenameTests.Renaming_an_alias_keeps_page_values`, `Renaming_a_composition_alias_keeps_values_on_every_type`, `Renaming_keeps_draft_values` | Not started |
| RB.3 | **One effective-properties resolver and composition rules** (COMP-5, COMP-8, COMP-10). One resolver (own + direct compositions, only `IsComposition` ids) used by all eight places that work it out today: `ContentEditor.razor:705-729`, `ContentTypeEditor.razor:786-814`, `NestedContentTree.cs:76-107`, `ContentTagLinks.cs:100-125`, `ValidateContent.cs:34-41`, `BlockLabelService.cs:188-206`, `SitemapGeneratorService.cs:480-492`, the clash check `ContentService.ContentTypes.cs:150-210`. If Components needs it, it is public and goes in the `PublicApiTests` snapshot. The type save refuses missing, non-composition and self ids, compositions on a composition, and a clash between two of the type's compositions; the server sets `IsFromComposition` | go-ahead | medium | Unit `CompositionRulesTests.Two_compositions_sharing_an_alias_are_refused_on_the_type`, `Composition_ids_must_be_compositions`, `A_composition_cannot_have_compositions`, `Server_marks_composition_properties` | Not started |
| RB.4 | **Restore and export/import see compositions** (COMP-6, COMP-7). Use RB.3's resolver in `ContentVersioningService.cs:864-874` and `ContentService.ImportExport.cs:127-133, 217-245, 440-455`; import's composition lookup checks `IsComposition` | RB.3 | small | Unit `ContentVersionRestoreTests.Restoring_keeps_a_blocks_composition_values`, `ContentTypeImportExportTests.Export_with_content_keeps_composition_values`, `Import_maps_composition_values_by_alias` | Not started |
| RB.5 | **Removing a composition, property or tab deletes its data** (COMP-3; the Umbraco way). The type save diffs old against new effective properties, for a composition across every type using it, and stages deletes of the values, the blocks they reached (walked with the *old* definition) and their tag links in the same save. Add an impact dry run (pages, values, blocks) that R5.17's warning shows | RB.3 | large | Unit `CompositionRemovalTests.Removing_a_composition_deletes_its_values_and_blocks`, `Removing_a_composition_property_deletes_it_on_every_type_using_it`, `Removal_impact_counts_pages_and_blocks` | Not started |
| RB.6 | **Clean references on type delete** (COMP-9). A type delete removes its id from other types' `AllowedChildContentTypes`, block-list allowed types (and R4.10c's `Blocks`) and content-picker `AllowedContentTypes`, in the same transaction | go-ahead | small | Unit `ContentTypeDeleteTests.Deleting_a_type_removes_it_from_allowed_children_and_block_list_settings` | Not started |
| RB.7 | **Type usage query** (B8; the backend for R5.12/R5.13; COMP-11, COMP-12). An option on `QueryContentTypesParameters` (e.g. `UsingCompositionId`) returning id, name, icon, kind and page count (drafts and recycle bin included), ordered by name. **No new `IContentService` member**, because that would break implementers. Element-type usage counts blocks as live, draft-only and recycled (for RB.1's message and R5.16). The composition delete guard uses an existence query, not a full load with `int.MaxValue` (`ContentService.ContentTypes.cs:499-504`) | RB.1 | small–medium | Unit (3 DBs) `CompositionUsageTests.Used_by_lists_types_that_include_the_composition`; Unit `ContentTypeUsageTests.Element_type_usage_counts_live_draft_and_recycled_blocks` | Not started |

## P1. Foundation: theme, tokens, buttons, forms, Tailwind out

**Size:** large. **Goal:** every admin screen renders on Radzen Standard plus `zauber-theme.css`, with no Material look
left.

| ID | Task | Screens | Depends on | Size | Acceptance | Status |
|---|---|---|---|---|---|---|
| R1.1 | Switch to Radzen **Standard** / **standard-dark** (the version in `Directory.Packages.props`). `AdminTheme.cs`: new theme names; old cookie values (`material`, `material-dark` …) map to the new ones; `CookieThemeService` setup. **Docs:** AGENTS.md admin row (theme), `Docs/AdminUI.md` "Styling", a `Docs/Roadmap.md` row superseding D400, and `TypographyGuardTests` (Material asserts, `:93-101`, `:199`) (DOC-7) | A01 | P0 | small | Unit `AdminThemeTests.Old_cookie_maps_to_standard`; E2E `ThemeTests.Dark_toggle_persists_after_reload` | Not started |
| R1.2 | Add `zauber-theme.css` (tokens from `tokens/overrides.css` + the selector layer) at the RCL path in guide §5.1, loaded after the Radzen theme; dark-mode glue (`data-zauber-theme`) | A01 | R1.1 | medium | Guard `Theme_file_has_no_important_and_only_token_values`; Snap C02 vs `03-workspace-content-*`; Axe contrast in both themes | Not started |
| R1.3 | Inter from Radzen's own fonts folder; move `admin-type.css` onto the seven type tokens and delete it. **Docs:** `Docs/AdminUI.md` "Typography and page layout", `Docs/Roadmap.md` rows superseding D360–D366 and D400–D406, AGENTS.md type-scale line | A01 | R1.2 | small | Guard `No_font_size_outside_type_tokens`; Snap C02 | Not started |
| R1.4 | Sentence case; the button vocabulary (primary, secondary, tertiary/text, danger; default and small); migrate every `RadzenButton` | A01 | R1.2 | medium | Guard `Buttons_use_the_vocabulary`; bUnit `ButtonVocabularyTests` | Not started |
| R1.5 | Inputs, selects, switches, checkboxes, radios and validation colours on tokens | A01 | R1.2 | small | Snap of the inputs on C02/C03; Axe | Not started |
| R1.6 | Remove Tailwind and inline `Style=` from the admin (about 215 inline styles, 156 Tailwind utilities) onto tokens and the selector layer; drop the admin Tailwind build input once unused. **Docs:** AGENTS.md ("+ Tailwind for admin CSS"), `Docs/AdminUI.md` (`npm run site-css`) | all | R1.2–R1.5 | large | Guard baseline reaches 0 for admin files; every R0.2 screen re-snapped with no layout regressions | Not started |
| R1.7 | Fold R0.3 into the existing typography guard with an empty known-offenders list (D406): no `!important`, no inline `Style=`, no Tailwind in admin files, no raw hex, buttons in the vocabulary, every `--zauber-*` used exists in `tokens.json` | — | R1.6 | small | Guard tests fail on a seeded violation and pass on the tree | Not started |
| R1.8 | Copy pass on the resx, to match the mock-ups: sentence case; B6-C1 (settings labels, with a per-key diff checked for facts, e.g. "publish" vs "save", TY-14); B6-C2 (UK "colour" in English values, keys unchanged); B5-C2 (`users_deleteUserConfirm` no longer mentions a lock action that doesn't exist); B5-C4, B5-C6, B5-C7; AD-16's items. B5-C5 is rejected: the button stays "Delete" | all | R1.4 | small | Unit `ZauberTextResourceTests` (existing) pass; the per-key diff in the Progress log | Not started |
| R1.9 | One display name per editor: the picker and the property row's editor chip both read `IContentProperty.Name` (`ListContentTypeProperties.razor:5,20-21`; `PropertyEditor.razor:32`; `TextProperty.razor:50`). Settle the wording in `Editors.resx` ("Textbox" vs "Text box") in the R1.8 pass, and align the mock-up text when it is next redrawn | F02, F08 | R1.8 | tiny | Unit `ZauberTextResourceTests` pass; bUnit `EditorDisplayNameTests.Picker_and_property_row_show_the_same_editor_name` | Not started |

## P2. Shell, navigation and trees

**Size:** large. **Goal:** the header, sidebar and trees match stage 1, and every tree action is reachable by keyboard.

| ID | Task | Screens | Depends on | Size | Acceptance | Status |
|---|---|---|---|---|---|---|
| R2.1 | Dark neutral header; section tabs as real `<a href>` with an accent underline and `aria-current`; right-hand tools are the appearance toggle and the account menu only (no Search, no Help) | A02 | P1 | small | E2E `HeaderTests.Section_links_are_links_and_navigate`; Snap A02; Axe | Not started |
| R2.2 | Landmarks (`header`, `nav`, `main`); a skip link to main | A09 | R2.1 | tiny | E2E `ShellA11yTests.Skip_link_moves_focus_to_main`; Axe landmark rules | Not started |
| R2.3 | Sidebar surface, nav groups, 296px default, resize 240–480, 48px rail when collapsed, tooltips on truncated names; Ctrl+[ toggles (JS) | A03, A04 | R2.1 | small | E2E `SidebarTests.Collapse_with_ctrl_bracket_and_resize_persists` | Not started |
| R2.4 | Drawer navigation at 390 and 768; 44px targets | A05 | R2.3 | small | E2E `MobileShellTests.Drawer_opens_navigates_and_closes` at 390 | Not started |
| R2.5 | The `02b` tree states in every section tree (Scheduled is not built: SB3 is not in this programme); "Show N more" paging. Per section as `shell/b05-a`, `b06-a`, `b07-a`. Global settings (a `TreeButton` link) gets the current-page state; the paging row may wrap (drop `nowrap`, `TreeExtensions.cs:241`); new empty-state strings for Media and Structure | B01, B04–B07 | R2.3 | medium | Snap B01 per state; E2E `TreeTests.Show_more_loads_next_page`; Axe | Not started |
| R2.6 | "…" and "+" row actions in the `RadzenTreeLevel` template, shown on hover/focus; Shift+F10 / Menu key; menus list **only real ZauberCMS actions**; "+" shows only where the node's Create action would show (SC-6). Menus as `shell/b03-a` (RV-23), with the wording, icon and `SortOrder` changes listed in `mockups/shell/README.md`. `ITreeContextMenu` and `ISectionNavGroupAction` gain a default-implemented member that marks a Create action (for "+") and a way to group items for separators (additive; `PublicApiTests` snapshot). A node with no items shows no "…" and opens nothing (`BaseTree.razor:349-353`) | B02, B03 | R2.5 | medium | E2E `TreeActionsTests.Every_menu_action_runs` (create, copy, move, sort, public access, culture and hostnames, refresh, SEO checker, bin) and `TreeKeyboardTests.Menu_key_opens_actions` | Not started |
| R2.7 | "Publish" and "Unpublish" in the content tree menu: two `ITreeContextMenu`s that call the same save path, permission checks and audit as the editor | B02 | R2.6 | small | E2E `TreeActionsTests.Publish_from_tree_publishes_and_audits` | Not started |
| R2.8 | Unsaved-changes dot on the node open in the editor (read `ContentChangeTracker`) | B01 | R2.5 | small | E2E `TreeTests.Editing_shows_unsaved_dot_and_save_clears_it` | Not started |
| ~~R2.9~~ | ~~Recycle bin link~~: merged into **R3.22** (the link needs the bin page it opens; 30 Nov review) | — | — | — | — | Moved |
| R2.10 | Account menu and current-user panel (name, email, password, admin language, sign out), as `shell/a08-*` (RV-20). The menu reads `account_signOut` (not `layout_logout`). The panel has the one panel width (L-6); each field is a labelled row, stacking at ≤768 (RV-19). A disabled "Save language" has a tooltip (new key `users_saveAdminLanguageUnchanged`). **At ≤768 the appearance toggle is the menu's first item** ("Switch to dark theme" / "Switch to light theme", new keys `layout_switchToDarkTheme`, `layout_switchToLightTheme`; the desktop toggle takes the same text as its `AriaLabel`). Radzen's `ContextMenuItem` takes no class, so add that item only when a ≤768 media check says so, or render the menu from a RenderFragment | A08 | R2.1, R3.1 | small | E2E `AccountMenuTests.Change_admin_language_and_sign_out` | Not started |
| ~~R2.11~~ | ~~Help link~~: not in this programme (SB10, Lee 30 Nov) | — | — | — | — | Not in programme |
| ~~R2.12~~ | ~~Ctrl+K search~~: not in this programme (SB5, Lee 30 Nov) | — | — | — | — | Not in programme |
| R2.13 | Section load failure with Retry, as `shell/a10-*`: an inline error in place of the section links, `layout_sectionsFailed` changed to "The sections could not be shown", and a "Try again" button (`general_tryAgain`) | A10 | R2.1 | tiny | bUnit `SectionLinksTests.Failure_shows_retry_and_retry_reloads` | Not started |
| R2.14 | Users tree as one Roles group: a role opens its users list; no user nodes; no "⋯" where a node has no menu items (`UsersSectionTree.razor:79-123`; `DeleteRoleContextMenu.cs:36-38`) (AD-1). The node is the Role branch type, so Delete shows; its icon is the role's own (`Role.Icon`); a role's page and its users list select the role; a user's or member's page selects nothing (RV-21). The installer seeds Admin with `admin_panel_settings` and Member with `badge` (Editor has `edit_note`); a role without an icon shows `shield_person` | B08 | R2.5 | small | E2E `UsersTreeTests.Role_opens_users_list_and_admin_has_no_menu` | Not started |
| R2.15 | Nav-group "+" and "…" for Users (Create role → `Urls.AdminUsersAddRole`) and Settings (Create language; Create dictionary item), as `ISectionNavGroupAction`s like Content, Media and Structure have (AD-2), plus a Create dictionary item action on the Dictionary node (Umbraco has one). Structure and Settings show their actions on each group caption; Content, Media and Users on the section header (RV-23, `shell/b03-a`) | A03 | R2.6 | small | E2E `SectionNavActionsTests.Users_plus_opens_create_role` and `Settings_plus_opens_create_language` | Not started |

## P3. Content workspace, side panels, states kit, property editors and recycle bin

**Size:** huge. **Goal:** editing a page matches stage 1 end to end: header band, cards, footer, validation, Info,
preview, publish with descendants, panels, every property editor and the recycle bin pages.

| ID | Task | Screens | Depends on | Size | Acceptance | Status |
|---|---|---|---|---|---|---|
| R3.1 | One side-panel shell at **one width**, `min(1200px, window − 64px)` (token `size-panel`; the gap is `space-10`, as Umbraco's `--uui-modal-sidebar-left-gap` is 64px from 600px up; L-6), with no per-call size. Stacked: each panel below moves 64px left a level (`uui-modal-container` sidebar gap 64), and its visible edge is the R4.4 peek; at most three, only those that fit the window; header/body/footer, focus trap and return; on Blazored.Modal (`DialogExtensions.OpenSidePanel` loses its size overload). Radzen dialogs for confirms only | K04 | P2 | medium | E2E `SidePanelTests.Stacked_panels_trap_and_return_focus`; Axe with a panel open | Not started |
| R3.2 | One toast helper (success, info, warning, error) and the confirm-dialog style; route the ≈60 `NotificationService` calls through it | K03 | R3.1 | small | bUnit `ToastHelperTests`; E2E `ContentWorkspaceTests.Save_shows_success_toast` | Blocked: mock-up (M3.7) |
| R3.3 | Skeleton (after 300ms), empty-state and error-state (inline, with Retry) components; busy and success states on buttons | K01, K02 | P1 | small | bUnit `StatesKitTests.Skeleton_waits_300ms`, `Empty_state_requires_a_real_action`, `Error_state_retry_reloads` | Blocked: mock-up (M3.7) |
| R3.4 | Header band: back, icon, name (type-display), Content/Info views as tabs, status badges, Actions ▾ | C02 | R3.1 | medium | E2E `ContentWorkspaceTests.Rename_and_switch_views`; Snap C02 | Blocked: mock-up (M3.2) |
| R3.5 | Visual-only group cards (one per content-type tab, no data change); responsive `EditorRow` (label above the field below 768) | C02, A06 | R3.4 | medium | Snap C02 and A06; bUnit `EditorRowTests.Stacks_below_768` | Blocked: mock-up (M3.2) |
| R3.6 | Full-width sticky footer: Save, Save and publish ▾ (Unpublish (neutral), Clear changes, and Publish with descendants… once R3.13 lands). Only real items | C04 | R3.4 | small | E2E `ContentWorkspaceTests.Save_draft_then_publish_then_unpublish` and `Clear_changes_restores_published` | Blocked: mock-up (M3.2) |
| R3.7 | Ctrl+S saves in **every workspace** through the shared footer (content, types, media, users, roles, settings) (AD-10) | C04 | R3.6 | tiny | E2E `ContentWorkspaceTests.CtrlS_saves_draft`; E2E `WorkspaceKeysTests.CtrlS_saves_user_role_settings` | Not started |
| R3.8 | Validation: summary with links (one wording: guide §7.3), field messages, tab error counts | C03 | R3.5 | small | E2E `ContentWorkspaceTests.Required_field_blocks_publish_and_summary_link_focuses_field` | Blocked: mock-up (M3.2) |
| R3.9 | Unsaved status and the "Discard unsaved changes?" prompt on leave (Keep editing / Discard) | C05 | R3.4 | small | E2E `UnsavedChangesTests.Leaving_with_changes_prompts_and_keep_editing_keeps_edits` | Blocked: mock-up (M3.3) |
| R3.10 | Info view: links (URL, culture, redirects with Edit and Delete), history timeline from versions only (number, Draft/Published, by, date, stored comment; compare, restore), general box (status, dates, updated by, type link, ID copy). No page "Referenced by" (SB7). Backend: a per-page redirects query (small) | C06, C07 | R3.4 | medium | E2E `InfoViewTests.History_restore_rolls_back` and `Links_show_redirects_for_page`; Snap C06 | Blocked: mock-up (M3.1, M3.4) |
| R3.11 | "Created … by" in the general box. Backend SB9: `CreatedById` on content, with three migrations (`./migrations.ps1`); existing rows show the date only | C06 | R3.10 | small | Unit `ContentCreatedByTests`; E2E `InfoViewTests.Shows_created_by` | Blocked: mock-up (M3.1) |
| R3.12 | Save and preview, Preview on site, Ctrl+Shift+P. Backend SB1: a preview route that renders the saved draft for signed-in users who may open Content, never cached and `noindex`; Save and preview saves first. Path base aware (D101) | C17 | R3.6 | medium | E2E `PreviewTests.Preview_shows_unsaved_draft_not_published` and `Preview_refused_when_signed_out` | Blocked: mock-up (M3.5) |
| R3.13 | Publish with descendants… with a summary. Backend SB2: recursive publish with per-item permission checks, unpublished ancestors refused, a progress summary and one audit entry per page | C19 | R3.6 | medium | Unit `PublishDescendantsTests`; E2E `PublishTests.Publish_with_descendants_publishes_children` | Blocked: mock-up (M3.5) |
| ~~R3.14~~ | ~~Schedule publish~~: not in this programme (SB3, Lee 30 Nov) | — | — | — | — | Not in programme |
| ~~R3.15~~ | ~~Create from blueprint~~: not in this programme (SB4, Lee 30 Nov) | — | — | — | — | Not in programme |
| R3.16 | Content flows: create content (type chooser), list view (incl. its "Create <type>" action), copy/move/sort panels, public access, culture and hostnames, recycled-item notice and Restore to a chosen place, delete confirms | C08–C12, C14, C15 | R3.1, R3.4 | medium | E2E `ContentFlowsTests.Create_copy_move_sort_restrict_domains_restore` (one test per flow) | Blocked: mock-up (M3.4) |
| R3.17 | Restyle every property editor and its dialogs; one picked-item card for content, media and blocks; default, focus, error and read-only states | E01–E14 | R3.5 | large | bUnit per editor (`<Editor>VisualStateTests`); E2E `PropertyEditorsTests.Every_editor_saves_and_reloads_its_value` | Blocked: mock-up (M3.6) |
| R3.18 | Radzen HtmlEditor toolbar restyle; Insert link / Insert media panels | E07 | R3.17 | small | E2E `RichTextTests.Insert_link_and_media_and_save` | Blocked: mock-up (M3.6) |
| R3.19 | Content picker panel: search by name (`QueryContentAsync`) and choose several up to the editor's maximum (today one click adds one: `ContentPickerProperty.razor:116-150`) (SC-4) | E04 | R3.17 | small | E2E `ContentPickerTests.Search_and_choose_two_adds_both` | Blocked: mock-up (M3.6) |
| R3.20 | Info keeps today's editable page fields (`ContentEditor.razor` ~151–205): Template dropdown in General; a "Page" card with URL, Hide from navigation and Internal redirect (SC-8) | C06 | R3.10 | small | E2E `InfoViewTests.Change_template_url_and_hide_from_nav_saves` | Blocked: mock-up (M3.1) |
| R3.21 | "Published, with changes" status when a saved draft sits over the published page (`UnpublishedContentId`, `ContentEditor.razor:305-308, 439-449`); Clear changes reverts to the published version, as guide §7.3 says (SC-9) | C02, C04 | R3.4 | small | E2E `ContentWorkspaceTests.Saved_draft_over_published_shows_pending_changes_and_clear_reverts` | Blocked: mock-up (M3.2) |
| R3.22 | **Recycle bin link and pages** (U5; was R2.9; AD-3, SC-10). **Link:** pinned to the foot of the Content and Media sidebars with a count badge. The count is `TreeLevel.TotalItems` from `GetContentTreeLevelAsync`/`GetMediaTreeLevelAsync` with `InRecycleBin = true`, `Take = 1`, refreshed on `AppState.OnContentChanged`/`OnMediaChanged`. **Pages:** `/admin/content/recyclebin` and `/admin/media/recyclebin`, under each section's IndexUrl so section access applies (D66). Paged rows, nested children, date order only. The row "⋯" is built from `ITreeContextMenu` by tree alias so plugin menus keep working; Empty recycle bin in the page header. **API:** the two public bin trees get `[Obsolete]` and a release note | C21, G08, C14, K07 | R2.5, R3.4 | medium | E2E `TreeTests.Bin_count_updates_after_delete_and_restore`; E2E `RecycleBinPageTests.Lists_nested_restores_and_empties` and `Plugin_bin_menu_shows_on_row` | Blocked: mock-up (M3.8) |

## P4. Block list editor, including nesting and block settings

**Size:** huge. **Goal:** building a page out of blocks, nested up to 20 levels, is fast, clear and safe. An error in any
opened block can't be missed. Blocks can carry settings.

**Lee's calls (30 Nov 16:43):**
- B1 copy/paste deferred.
- B2 per-block settings yes, as a separate row.
- B3 picker groups and cover images yes. Panel size per block type was dropped on 1 Dec: every panel has one width (L-6).
- B4 min/max and allowed types enforced on save.
- B5 opened blocks validated first; the whole-tree check deferred.
- Depth stays 20.
- B6 block grid deferred.

**The design for B2/B3/B4 (RV-3; REVIEW §3.2):**
- **Per list** (property settings JSON): `Blocks: [{ ElementTypeId, SettingsElementTypeId? }]`, plus
  `MinBlocks`, `MaxBlocks`, `CreateLabel` and `Stylesheets`. The legacy `AllowedElementTypeIds` is still read.
- **Groups and cover images** are the element type's folder and cover (`ContentType.MediaId`), which exist today.
- **The list value** stores `[{ "contentId", "settingsId" }]`. Plain `["id"]` is still read, and still written when no
  block has settings.
- **The settings row** is an ordinary nested `Content` row. No migrations.

**Hard rule:** no Copy icon, Clipboard tab or Paste button until Lee approves B1.

| ID | Task | Screens | Depends on | Size | Acceptance | Status |
|---|---|---|---|---|---|---|
| R4.1 | Block row redesign: compact card with icon, label, type, status, preview; meta line = type name + element description; drag handle; actions on hover/focus; move up/down; Settings action only for types with a settings type; preview skeleton; Tailwind and inline styles out of the block list files | D01, D02 | R3.17 | medium | E2E `BlockListTests.Add_edit_move_delete_block_and_save_page`; bUnit `BlockListItemTests.Settings_action_only_for_types_with_settings`; existing `BlockListKeyboardTests` pass; Snap D01/D02 | Blocked: mock-up (M4.7) |
| R4.2 | Insert points between blocks; clear drag drop indicators | D03, D04 | R4.1 | small | E2E `BlockListTests.Drag_block_to_new_position_and_insert_between` | Blocked: mock-up (Lee's review of `bl-00b`, `bl-08`) |
| R4.3 | Catalogue in its own M side panel that returns the type, then opens the block. Search always on; folder groups always (with covers or icons); keyboard grid; "No block types match"; disallowed types hidden (`ListContentTypes.razor`; the new-block path in `ContentEditor.razor` ~351–355) | D05 | R3.1, R4.1 | medium | E2E `BlockCatalogueTests.Search_and_pick_with_keyboard`; bUnit `ListContentTypesTests.Groups_by_folder_without_covers` | Blocked: mock-up (M4.3) |
| R4.4 | Block panel stack on the R3.1 shell: 64px offsets a level, a breadcrumb (page › block › block; names passed in, since the scope has none), Back, ≤3 peeks, level chip, "n of m in X". Footer: **Done**, Cancel, Published. Back, a peek or a breadcrumb link commits the level and keeps its changes (R4.12). Close all asks Keep / Discard / Stay. **Docs:** `Docs/BlockListEditor.md`, and a `Docs/Roadmap.md` row next to D392 (block panels say Done) | D06, D07, D08 | R3.1, R4.1 | medium | E2E `NestedBlocksTests.Edit_three_levels_deep_save_and_reload`, `Cancel_at_level_2_rolls_back_level_3`, `Close_all_keep_commits_every_level`, `Close_all_discard_rolls_back` | Blocked: mock-up (M4.4, M4.5) |
| R4.5 | Collapse / expand and Collapse all (state per editor session only, no data, no localStorage); previews render lazily when Expand all opens 100+ blocks | D12 | R4.1 | small | E2E `BlockListTests.Collapse_all_then_expand_one_keeps_order` | Blocked: mock-up (M4.7) |
| R4.6 | Opened-block validation (B5): the page save validates the root-scope drafts that the current values reach, not removed blocks. Marks on the row, its ancestors, the list, the tab (`FieldErrorCount`) and the summary. Both Save and Save and publish are refused (today's `CanSave`, `ContentEditor.razor:910-914`), and the copy says "saved". Error marks live in the scope, so they commit and roll back with it. Unopened invalid blocks still save until D-SB11; release note | D09 | R3.8, R4.12, R4.14 | medium | E2E `NestedBlocksTests.Summary_link_opens_invalid_nested_block`; bUnit `BlockValidationTests.Removed_invalid_block_does_not_block_save`, `Cancel_parent_drops_child_errors`, `Fixed_block_clears_ancestor_marks` | Blocked: mock-up (M4.6) |
| R4.7 | Min/max and allowed types enforced on save (B4/SB15). `MinBlocks`/`MaxBlocks` in the R4.10c model; an internal Core settings reader replaces the two warning paths (`ContentService.Tree.cs:120, 329-384`; `ContentService.Save.cs:469-474`). The save refuses a *changed* list over max, under min or with a disallowed type, and warns on unchanged legacy lists. A new `ValidationFields.BlockPropertyValue(blockId, propertyId)` key; count bar; Add left out at max; min hint | D11, D15 | R4.10c | medium | Unit (3 DBs) `BlockListLimitsTests.Over_max_refused_with_field`, `Nested_under_min_refused_with_block_field`, `Disallowed_type_refused`, `Unchanged_legacy_list_warns`; E2E `BlockListTests.Max_reached_hides_add_and_explains` | Blocked: mock-up (M4.1, M4.6) |
| R4.8 | Read-only lists (recycle bin): rows, child links and the Settings view open read-only | D10, K07 | R4.10d | tiny | E2E `BlockListTests.Binned_page_blocks_open_read_only`, `Binned_block_settings_open_read_only` | Blocked: mock-up (M4.2) |
| R4.10a | Block list value read and write for both formats (`BlockListValue`); the built-in `INestedContentReferenceProvider` returns and remaps both ids; `GetBlocks` and the editor read both. **API** (release note) | — | — | small | Unit `BlockListValueTests.Reads_ids_and_pairs`, `Writes_ids_when_no_settings`, `Remaps_content_and_settings` | Not started |
| R4.10b | Tree rules for settings rows: the settings type must match the list config; settings ids are excluded from allowed-type checks; settings rows are saved, drafted, versioned, copied, restored and deleted with their block | — | R4.10a | medium | Unit (3 DBs) `BlockSettingsTreeTests.Save_publish_reload`, `Save_only_drafts_settings`, `Remove_block_deletes_settings`, `Copy_clones_settings_new_ids`, `Restore_version_restores_settings`, `Permanent_delete_removes_settings`, `Wrong_settings_type_refused` | Not started |
| R4.10c | The per-list `Blocks` model (element type, settings element type) plus `MinBlocks`, `MaxBlocks`, `CreateLabel`, `Stylesheets`, in `BlockListEditorSettingsModel` and the `f10-b` form; legacy ids load as rows. Built on today's settings panel (R5.5 restyles it later) | D16 | M4.1 | small | bUnit `BlockListEditorSettingsTests.Legacy_ids_load_as_blocks`; E2E `PropertySettingsTests.Block_list_settings_types_save` | Blocked: mock-up (M4.1) |
| R4.10d | Content \| Settings header views in the block panel. The settings row is created with the block; a second working copy (extract the property form out of `ContentEditor`); Done and Back commit both; the list writes the pair; a changed settings type gets a new row. **API** (edit result type) | D14 | R4.4, R4.10a, R4.10c | large | bUnit `BlockSettingsEditTests.Done_commits_both`, `Cancel_rolls_back_settings`, `No_view_without_settings_type`; E2E `BlockSettingsTests.Edit_settings_save_and_reload` | Blocked: mock-up (M4.2) |
| R4.10e | Front end and previews read settings. `GetBlockItems(...)` → `BlockItem(Block, Settings)`, one cached query under the Content prefix. An opt-in `IContentBlockSettings { Content? Settings }` is set by `RenderBlock` and `BlockPreview` only when a view implements it (`DynamicComponent` throws on undeclared parameters, `RenderBlock.razor:9`). **API**; docs in `Docs/FrontEnd.md` | — | R4.10a | medium | Unit `BlockItemsTests.Front_end_gets_published_settings`; bUnit `BlockPreviewTests.Preview_shows_unsaved_settings` | Not started |
| R4.12 | The commit rule: Back, a peek, a breadcrumb or Close-all Keep commits the level with errors marked. Done validates its own block and stays open if it's invalid. A child's errors never block Done. Needs a commit path that skips `CanSave` (`ContentEditor.razor:910-913`; `ContentEditScope.Commit()` `ContentEditScope.cs:72-80`). **No Back button ships without this task** | D06, D07 | R4.4 | small–medium | bUnit `ContentEditorBlockBackTests.Back_with_errors_commits_and_marks_block_invalid`, `Done_with_invalid_child_commits_and_keeps_mark`; E2E `NestedBlocksTests.Back_with_errors_then_page_save_refused_with_path` | Blocked: mock-up (M4.6) |
| R4.13 | Limits in the UI: public `BlockLimits` (20 levels, 5,000 blocks); `ContentEditScope.Depth`. At level 20 the list leaves out Add and insert points and says why. The page-wide 5,000 cap stays a save refusal with its own message (`Content.resx:179` split in two) | D07, D11 | R4.1 | small | bUnit `BlockListDepthTests.Add_left_out_at_level_20`; Unit `NestedContentTreeTests.Depth_and_size_refusals_have_own_messages` | Blocked: mock-up (M4.7) |
| R4.14 | Open the panel stack by block path, from summary links and from nested child links; focus the field; after Back, focus returns to the child's row | D08, D09 | R4.4 | medium | E2E `NestedBlocksTests.Child_link_opens_level_2_directly`; bUnit `BlockPathTests.Path_labels_from_scope_chain` | Blocked: mock-up (M4.7) |
| R4.15 | Keyboard grab mode (Space lifts, arrows move, Esc cancels); the ⋮ row menu (Edit, Settings, Move up/down, Delete); Alt+↑/↓ and Delete shortcuts. No "Move to position…" | D02, D04 | R4.1 | small–medium | bUnit `BlockListKeyboardTests.Space_lifts_arrows_move_escape_cancels`; E2E `BlockListTests.Row_menu_move_and_delete` | Blocked: mock-up (M4.7) |
| ~~R4.16~~ | ~~B3 panel size per block type~~: dropped by Lee on 1 Dec (L-6); every block opens at the one panel width | — | — | — | — | Dropped |
| R4.17 | Docs and release notes for P4: `Docs/BlockListEditor.md` §1/2/4/7, `Docs/FrontEnd.md`, `Docs/Editors.md`, `BLOCKLIST-CURRENT.md`. Release notes: value format, warnings becoming refusals, settings API | — | all P4 | small | Docs reviewed in the phase doublecheck | Not started |

## P5. Structure: content, element type and composition editors

**Size:** large. **Goal:** building and changing types feels like the content workspace, every editor's settings form
follows one pattern, and changing a type never loses content without saying so. **Needs PB done.**

**Lee's calls (30 Nov):**
- B8 "Used by" and delete guard for compositions: yes.
- B10 categories in the property editor picker: yes.
- T1 chips on the Structure tab's allowed child types only.
- B9 shared data types: dropped.

| ID | Task | Screens | Depends on | Size | Acceptance | Status |
|---|---|---|---|---|---|---|
| R5.1 | Workspace header band (icon picker, name, alias) and Design / Structure / Templates / Settings views as tabs (element types and compositions: Design and Settings only). The alias follows the name until the first save, then locks; the header Unlock edits it (TY-6). "Last updated … by" (types have no created-by) | F02–F05 | P3, PB | medium | E2E `TypeEditorTests.Create_type_rename_and_switch_views`, `Renaming_saved_type_keeps_alias`, `Settings_shows_last_updated_by`; Snap F02 | Blocked: mock-up (M5.1, M5.6) |
| R5.2 | Design view: one tab card per tab; property rows as today's `PropertyEditor.razor` on the shared row. A saved property's alias changes only through Change alias, which carries values (RB.2). The Settings action is hidden when the editor has none. Deleting a property asks first. Panel primary verbs via a `SaveText` parameter on `AdminFooterActions`; ChangeTab gets the `t04-b` footer. Empty tab state; Add property; Add/edit tab; move to tab (TY-6, TY-7, TY-8, TY-11) | F02, F07, F11 | R5.1, RB.2 | medium | E2E `TypeEditorTests.Add_tab_and_property_then_save_and_use_in_content`, `Renaming_saved_property_keeps_alias`, `Settings_action_hidden_when_editor_has_none`, `Delete_property_asks_first` | Blocked: mock-up (M5.1, M5.6, M5.7) |
| R5.3 | Reorder mode for tabs, properties and compositions: drag handle and Up/Down; compositions have no number box; tabs are hidden in reorder mode | F06 | R5.2 | small | E2E `TypeEditorTests.Reorder_properties_persists` | Blocked: mock-up (M5.1) |
| R5.4 | Property editor picker panel: groups (R5.14), search by name across all groups, icons, descriptions; no group filter dropdown | F08 | R5.2, R3.1 | small | E2E `TypeEditorTests.Pick_editor_by_search` | Blocked: mock-up (M5.1) |
| R5.5 | Property settings panel: the 17 editor settings forms on one form pattern; validation settings; change alias. Rows use the label column at the one panel width and stack at ≤768 (RV-19, L-6). The "These settings belong to…" line says, for a composition property, that it applies to every type using it (S4). Tags: the tag list sits in its own "Saved at once" card with "Remove tag" / "Cancel" (S5) | F09–F11 | R5.4 | medium | E2E `PropertySettingsTests.Every_editor_settings_form_saves` (one case per editor); existing `PropertySettingsChangesTests` pass | Blocked: mock-up (M5.8) |
| R5.6 | Structure view: allowed at root, allowed children as `RadzenDropDown` Multiple + Chips (T1), list view. Compositions (Settings) and allowed views stay `RadzenListBox`. The composition picker disables compositions that would clash (RB.3) | F03, F05 | R5.1, RB.3 | small | E2E `TypeStructureTests.Allowed_children_limit_create_menu`, `Clashing_composition_is_disabled` | Blocked: mock-up (M5.1) |
| R5.7 | Create type / element type / composition / folder and copy type. A new type opens with one "Content" tab, so Add property works at once. Copy gives a "Copy of" name and a fresh alias (TY-12) | F12 | R5.1 | small | E2E `TypeFlowsTests.Create_each_kind_and_add_a_property`, `Copy_type_keeps_compositions` | Blocked: mock-up (M5.2) |
| ~~R5.8~~ | ~~Data types~~: dropped (B9/SB16) | — | — | — | — | Dropped |
| ~~R5.9~~ | ~~Media types~~: not in this programme (SB17, Lee 30 Nov) | — | — | — | — | Not in programme |
| ~~R5.10~~ | ~~Member types~~: not in this programme (SB18, Lee 30 Nov) | — | — | — | — | Not in programme |
| R5.11 | Bug: the Google Maps default longitude is `0.1278` (east of Greenwich); London is `-0.1278` (`GoogleMapsSettingsModel.cs:6`, fallback `GoogleMapsProperty.razor:87`). Only new properties pick it up; release note (B6-R1) | F10 | go-ahead | tiny | Unit `GoogleMapsSettingsModelTests.Default_longitude_is_London` | Not started |
| R5.12 | Composition "Used by" on composition Settings, plus the header count: the types whose `CompositionIds` include it, each with its page count, from RB.7. An open type page reloads when a composition it uses is saved (COMP-12) | F02, F05 | R5.1, RB.7 | small | E2E `TypeFlowsTests.Composition_settings_lists_used_by_and_header_count` | Blocked: mock-up (Lee's review of `t08-*-B8`) |
| R5.13 | Composition delete: a composition in use gets the `t11-a` dialog, which names the types and offers Close only; an unused one gets `t11-b`. The service refusal stays as the safety net and names the types (`DeleteContentTypeContextMenu.cs:61-64, 70-75`; `content_compositionInUse`) | F13 | RB.1, RB.7 | tiny | Unit `CompositionDeleteGuardTests.In_use_composition_is_refused_and_named`; E2E `TypeFlowsTests.Delete_composition_in_use_names_its_types_and_keeps_it` | Blocked: mock-up (Lee's review of `t11-*`) |
| R5.14 | Picker grouped by category. Add `string Category => "Common";` as a default member on `IContentProperty` (`IContentProperty.cs:6-35`), so plugin editors still compile and land in Common. Set it on the 29 built-in editors, with localised category names in `Editors.resx`. `ItemChooser.razor` gains an optional group key and group headings. Groups per RV-10 | F08 | R5.4 | small | bUnit `ListContentTypePropertiesTests.Editors_are_grouped_by_category_and_search_spans_groups`, `ContentPropertyCategoryTests.Editor_without_category_is_in_Common` | Blocked: mock-up (M5.1) |
| R5.15 | Localise the rich text editor settings "Images" row (`Name="Images"`, hard-coded English) as `editors_rteImages` / `editors_rteImagesInfo` (B6-R2) | F10 | — | tiny | bUnit `RichTextEditorSettingsTests.Images_row_is_localised` | Not started |
| R5.16 | Move and delete: move panel (`MoveContentType.razor`). A type in use, or a folder with types, gets a refusal that explains *before* any red confirm (`ContentService.ContentTypes.cs:326-333`). An element type in use names its pages and their state (RB.1, RB.7). Property and tab delete confirms (TY-11) | F13 | R5.1, RB.1, RB.7 | small | E2E `TypeFlowsTests.Move_type_to_folder`, `Delete_type_in_use_explains_and_keeps_it`, `Delete_element_type_in_use_names_pages` | Blocked: mock-up (M5.3) |
| R5.17 | Removal warnings: removing a composition from a type, or a property or tab, shows RB.5's impact (pages, values, blocks) and asks first. Turning "Is element type" on or off is refused while the type is in use (TY-11, COMP-3) | F02, F05 | R5.2, RB.5 | small | E2E `TypeEditorTests.Removing_composition_warns_with_counts_then_deletes_values`, `Element_type_flip_refused_when_in_use` | Blocked: mock-up (M5.9) |
| R5.18 | Export/import UI, as Umbraco does: Export on a type's "…" downloads the file; Import on the Structure group "…" uploads it. An alias clash is refused, naming it; missing compositions are reported (`IContentService.ExportContentTypeAsync`/`ImportContentTypeAsync`) | F14 | R5.1, RB.4 | small | E2E `TypeFlowsTests.Export_then_import_into_fresh_site`, `Import_with_existing_alias_is_refused` | Blocked: mock-up (M5.4) |
| R5.19 | Type editor validation display: alias clashes (`content_propertyAliasUsedTwice`, `content_propertyAliasUsedByTwoTypes`, `content_contentTypeAliasExists`) next to the field, and tab error counts (TY-13) | F02 | R5.2 | small | E2E `TypeEditorTests.Alias_clash_shows_on_field_and_tab_count` | Blocked: mock-up (M5.5) |

## P6. Media

**Size:** medium. **Goal:** Media is a visual library with a grid, upload by drop and a proper item workspace. Bulk
select is parked (B7). The bin pages are in R3.22.

| ID | Task | Screens | Depends on | Size | Acceptance | Status |
|---|---|---|---|---|---|---|
| R6.1 | Folder grid view (Radzen DataList) with a table toggle; "Show more" paging; empty and loading states; filter by name and sort through `QueryMediaAsync` (`OrderBy`, `WhereClause`); folder cards without counts | G02 | P3 | medium | E2E `MediaFolderTests.Toggle_grid_table_and_page`, `Filter_by_name_and_sort_by_date`; Snap G02 | Blocked: mock-up (M6.4) |
| R6.2 | Page-wide drag-and-drop upload on the Media view, with no Upload tab: an inline queue (busy and ready, never a %), rejected files listed as "These files weren't added", and an Upload button as the keyboard path. Reuses the `MultipleMediaUpload` path (`MultipleMediaUpload.razor:221-250`) | G03 | R6.1 | small | E2E `MediaUploadTests.Drop_two_files_uploads_both_and_reports_bad_type` | Blocked: mock-up (M6.4) |
| R6.3 | Media item workspace (image, file, SVG) with Referenced by (usage); read-only when binned | G05, K07 | R6.1, R3.4 | small | E2E `MediaItemTests.Edit_alt_text_and_see_usage`, `Binned_media_opens_read_only` | Blocked: mock-up (M6.1, M6.5) |
| R6.4 | Create media and folder, move panel, delete to the bin | G06, G07 | R6.1 | small | E2E `MediaFlowsTests.Create_move_and_bin` | Blocked: mock-up (M6.2, M6.3) |

## P7. Settings, languages, dictionary, SEO, logs, users and roles

**Size:** large. **Goal:** every settings and user screen follows the workspace and list patterns, with no stock grids
left. Batch 5 flags are decided in RV-1.

| ID | Task | Screens | Depends on | Size | Acceptance | Status |
|---|---|---|---|---|---|---|
| R7.1 | Global settings (General, Media, Identity tabs; API keys; admin IP allow-list) on the workspace pattern. Site name is not required (as the code). `ListEditor` gets a `Placeholder` parameter (public component: update the `PublicApiTests` snapshot). One +/− style. A warning when the IP allow-list leaves out your own address. B5-D1/D2 size readings | H02 | P3 | small | E2E `GlobalSettingsTests.Change_setting_saves_and_reloads`, `Ip_list_without_own_address_warns` | Blocked: mock-up (M7.10) |
| R7.2 | Languages list and Create/Edit language panel. No Delete on the default language; a language used by pages or domains shows the refusal (`LanguageService.cs:450-464`) | H03 | P3 | small | E2E `LanguagesTests.Add_language_and_set_default`, `Default_has_no_delete_and_used_language_says_why` | Blocked: mock-up (M7.4) |
| R7.3 | Dictionary list and Save item panel, with honest copy for a missing text | H04 | R7.2 | small | E2E `DictionaryTests.Add_item_with_two_languages` | Blocked: mock-up (M7.4) |
| R7.4 | Audit log on the shared grid defaults: text filter (audit rows hold a description only, `Audit.cs:11`), 25 rows a page, empty and no-results states; wording shown as stored (B5-C1) | H05 | P3 | small | E2E `AuditLogTests.Filter_by_text_shows_matching_save` | Blocked: mock-up (M7.8) |
| R7.5 | Page checker, redirects (+ add/edit), sitemaps (+ new), SEO checker panel | H07–H09, C16 | P3 | medium | E2E `SeoTests.Add_redirect_and_it_redirects`, `New_sitemap_lists_page`, `Page_checker_runs` | Blocked: mock-up (M7.9) |
| R7.6 | Users list per role on the shared list pattern. Server paging replaces the 200 cap and the browser paging (`UsersList.razor:21, 68-74`). Search by username or email (`MembershipService.cs:512-518`, tiny Core change). "Edit role" in the header (AD-7) | I02 | R2.14 | small | E2E `UsersTests.List_shows_role_members`, `List_pages_past_200_and_filters` | Blocked: mock-up (M7.5) |
| R7.7 | User editor: profile, roles, change password, admin language, delete. Role tabs in the header; the account box is the first "Account" tab when role tabs exist (B5-U4). The admin language picker only shows when the user's roles open a section. Members are users in member roles (B5-U3) | I03 | R7.6 | small | E2E `UsersTests.Edit_user_roles_and_password`, `Member_has_no_admin_language` | Blocked: mock-up (M7.1, M7.2, M7.6) |
| R7.8 | Role editor: name, section access (today's `RadzenCheckBoxList`, no section icons: `ISection` has none, B5-U1, AD-9), role tabs and properties (B5-U2); Sections as a tab; a role with no tabs hides Add property behind "Add a tab first" | I04 | R7.6 | medium | E2E `RolesTests.Remove_section_access_hides_section_for_user`, `Role_without_tabs_asks_for_a_tab_first` | Blocked: mock-up (M7.2, M7.3, M7.7) |
| ~~R7.9~~ | ~~Invite user~~: not in this programme (SB19) | — | — | — | — | Not in programme |
| ~~R7.10~~ | ~~Members section~~: not in this programme (SB18) | — | — | — | — | Not in programme |
| ~~R7.11~~ | ~~Granular permissions~~: not in this programme (SB20) | — | — | — | — | Not in programme |
| ~~R7.12~~ | ~~System log viewer~~: not in this programme (SB21) | — | — | — | — | Not in programme |

## P8. Dashboards, sign-in, installer, system and empty states

**Size:** medium. **Goal:** every landing page is useful, every empty list offers a real next step, and sign-in and the
error pages match the brand.

| ID | Task | Screens | Depends on | Size | Acceptance | Status |
|---|---|---|---|---|---|---|
| R8.1 | Apply the R3.3 empty state to every list, tree, folder and bin, each with a real action. A link into a section the user can't open renders as text (SC-14) | K01 | R3.3, P5–P7 | small | E2E `EmptyStatesTests.Every_empty_list_shows_a_working_action` (fresh DB), `Links_to_closed_sections_are_text` | Not started |
| R8.2 | Content dashboard: welcome (links to real screens only), recent activity, your activity (type icons, parent and status from real data), unpublished list panel. No stat tiles and no Continue editing (Umbraco has neither; SC-13). Backend: include parent and status in `LoadYourUserData` | C01, C13 | R3.3 | medium | E2E `ContentDashboardTests.Your_activity_opens_the_page`, `Unpublished_panel_lists_drafts` | Blocked: mock-up (M8.2, M8.5) |
| R8.3 | Media, Structure (with Kind and Updated by columns), Settings and Users landings on the card pattern; remove the stray "Create content type" on Settings (`SettingsIndex.razor:17`) | G01, F01, H01, I01 | R8.2 | small | E2E `DashboardsTests.Each_section_landing_links_work` | Blocked: mock-up (M8.1) |
| R8.4 | Sign in (lockout state; Show password via a small script, since the page is static SSR), forgot/reset password, register, confirm email, external login, access denied; site fallback pages in the same card. A bundled sign-in image in the default `BlankLayout`; a site replaces it through `IAccountLayout` (RV-11) | J01–J04, J08 | P1 | small | E2E `AccountTests.Sign_in_wrong_password_then_right`, `Forgot_password_sends_link` (fake email), `Show_password_toggles_type` | Blocked: mock-up (M8.3, M8.4) |
| R8.5 | Installer steps, messages and notices, incl. the existing-site (administrator only) path (D500) | J05 | P1 | small | E2E `InstallerTests.Fresh_install_completes_on_empty_db` | Blocked: mock-up (M8.4) |
| R8.6 | Admin 404 and 403 pages, error boundary panel, Blazor error bar; the IP allow-list refusal gets a static page in the account card (RV-11) | A11, A12, J06, J07 | P2 | small | E2E `SystemStatesTests.Unknown_admin_route_shows_404_with_way_back`, `Ip_refusal_shows_page`; bUnit `AdminErrorBoundaryTests` | Blocked: mock-up (M8.4) |

## P9. Accessibility and polish sweep

**Size:** medium. **Goal:** zero axe failures, every keyboard journey passes, and Lee signs off the final before/after
pairs.

| ID | Task | Screens | Depends on | Size | Acceptance | Status |
|---|---|---|---|---|---|---|
| R9.1 | WCAG 2.2 AA sweep: focus not obscured by sticky bars (2.4.11), 24px targets (2.5.8), reflow at 320 (1.4.10), contrast, labels. **Docs:** WCAG 2.1 → 2.2 AA in `Docs/AdminUI.md` (~1180), `Docs/Standards.md` (~118), AGENTS.md (D150), plus a `Docs/Roadmap.md` row | all | P1–P8 | medium | Axe across the whole E2E suite: 0 violations; E2E `KeyboardJourneyTests` (all) pass | Not started |
| R9.2 | Reduced motion respected | all | P1–P8 | tiny | E2E `MotionTests.Reduced_motion_disables_transitions` | Not started |
| R9.3 | Dark-theme pass on every screen | all (K05) | P1–P8 | small | Snap dark set reviewed; Axe contrast in dark | Not started |
| R9.4 | Wording pass: sentence case, verbs on buttons, plain messages (resx only) | all | P1–P8 | small | Unit `ZauberTextResourceTests` pass; review list in the Progress log | Not started |
| R9.5 | Final before/after pairs for Lee | all | R9.1–R9.4 | small | Lee's sign-off recorded in the Progress log | Not started |
| R9.6 | ZA-472 (tree focus after redraw): keep our workaround; **held, not raised upstream without Lee** | B01 | R2.6 | tiny | E2E `TreeKeyboardTests.Focus_survives_expand_and_refresh` | Not started |

## Cross-cutting screens (every phase)

- **K05 (dark), K06 (390; 768 from §10), K07 (read-only) and K08 (focus, keyboard, reduced motion)** belong to every
  task that touches a screen. A task isn't *Done* until its screens pass Snap in both themes at every width, and Axe and
  keyboard checks pass. R9.1–R9.3 do the final sweep.
- **H10** (`/admin/forms`) is a URL constant only, so it has no task. A plugin's screens follow the guide.
- **Coverage:** every screen ID in `SCREENS.md` is listed against at least one task or M-task here. When you add a screen
  to `SCREENS.md`, add or extend a task in the same commit.

## Deferred (Lee's calls; not scheduled)

Nothing here is built, and none of its controls appear, until Lee moves it into a phase.

| ID | Item | Mock-ups | Lee's call |
|---|---|---|---|
| R4.9 | B1 / SB12 block copy, paste and clipboard (D13). Copy a subtree with new ids; paste at any depth with allowed-type and depth checks; per-user clipboard. Tests when scheduled: Unit `BlockClipboardTests.Paste_remaps_ids_and_respects_allowed_types`; E2E `BlockClipboardTests.Copy_nested_block_paste_into_other_page` | `mockups/blocklist/html-deferred/`: `bl-06`, `bl-01x`, `bl-02x`, `bl-09x` | Deferred, 30 Nov 16:43 |
| D-SB11 | B5 / SB11 whole-tree server validation on page save, including unopened blocks, with errors mapped to block paths. Test when scheduled: Unit `BlockTreeValidationTests.Invalid_level3_block_fails_page_publish` | `bl-07-validation-bubbled` | Deferred, 30 Nov 16:43 |
| D-B6 | B6 block grid layouts (areas, column spans) | not drawn | Deferred, 30 Nov 16:43 |
| R4.11 | SB14 nesting past 20 levels (raise `NestedContentTree.MaxDepth` after a performance proof). Revisit only if a real site needs it | — | Keep the 20-level limit, 30 Nov 16:43 |
| R6.5 | B7 / SB8 bulk select in Media and content lists (G04, C09) ("Move…", "Move to recycle bin"). Tests when scheduled: Unit `BulkActionsTests`; E2E `BulkTests.Select_three_and_move` | `mockups/screens-05-12/html-deferred/s07-e-media-bulk-B7` | Parked, 30 Nov 17:14 |

## Not in this programme

Recorded so nothing is forgotten. None of these is drawn into a main state or built.

| ID | Feature | Task | Decided |
|---|---|---|---|
| SB3 | Scheduled publish / unpublish (C18) | ~~R3.14~~ | Lee, 30 Nov |
| SB4 | Blueprints (C20) | ~~R3.15~~ | Lee, 30 Nov |
| SB5 | Global search (Ctrl+K) (A07) | ~~R2.12~~ | Lee, 30 Nov |
| SB10 | Header Help link | ~~R2.11~~ | Lee, 30 Nov (left out) |
| SB17 | Media types (F16) | ~~R5.9~~ | Lee, 30 Nov |
| SB18 | Member types and a Members section (F17, I06) | ~~R5.10~~, ~~R7.10~~ | Lee, 30 Nov (members stay users in member roles) |
| SB19 | Invite user (I05) | ~~R7.9~~ | Lee, 30 Nov |
| SB20 | Granular per-node permissions (I07) | ~~R7.11~~ | Lee, 30 Nov |
| SB21 | System log viewer (H06) | ~~R7.12~~ | Lee, 30 Nov |
| SB6 | Per-page action history from the audit log on Info | — (Info shows versions only) | Review recommendation; Lee can add it |
| SB7 | "Referenced by" between pages | — (media usage only, R6.3) | Review recommendation; Lee can add it |
| SB22 | Template editor | — (views are code) | Not wanted: code-first by design |

**Dropped:**
- ~~R5.8~~ data types (F15; B9 / SB16), by Lee: editor configuration stays per property.
- ~~R4.16~~ panel size per block type, by Lee (L-6): every panel has one width.
- B11 property groups inside a tab: clashes with Lee's visual-only grouping call.

## Decision register

The one record of every decision in the programme. Batch flag files (`mockups/*/FLAGS.md`) point here. Where they
disagree, this wins.

**IDs:**
- `B…` and `SB…` are scope items; where both exist they are the same item (B1 = SB12, B2 = SB13, B4 = SB15, B5 = SB11,
  B7 = SB8, B9 = SB16).
- `B5-…` are batch 5 flags, `B6-…` batch 6 flags, `S…` and `T…` batch 6 and 4 flags, `U…` batch 5 shell flags.
- `RV-…` are review decisions (30 Nov), taken the way Umbraco 17 does it. Lee can overturn any of them.
- `OL-…` are still open for Lee.

| ID | Decision | By, date | Tasks |
|---|---|---|---|
| L-1 | Radzen.Blazor, free **Standard** theme + `zauber-theme.css`; no premium theme | Lee, 30 Nov 15:40 | P1 |
| L-2 | Property groups are visual only: one card per content-type tab, no data change | Lee, 30 Nov 15:40 | R3.5 |
| L-3 | No dead or placeholder UI | Lee, 30 Nov 16:04 | all |
| L-4 | No screen built without an approved mock-up | Lee, 30 Nov 16:09 | all |
| L-5 | One editor surface in every workspace (guide §6.14) | Lee, 30 Nov 17:13 | all |
| L-6 | **Side panels: one width**, "much wider and consistent": every slide-out panel is `min(1200px, window − gap)`, Umbraco's large sidebar (`@umbraco-ui/uui-modal`); no S/M/L/XL and no panel size per block type (reverses that part of B3; R4.16 dropped). At ≤768 a panel is a full-screen sheet | Lee, 1 Dec | R3.1, R4.10c, M0.7, M4.1, M4.3 |
| L-7 | **Dark theme like shadcn/ui's** ("the current Radzen one is pretty poor"): neutral near-black layers, hairline borders, crisp text, the Zauber accent kept; light unchanged | Lee, 1 Dec | M0.8, R1.2 |
| B1 / SB12 | Block copy/paste: deferred; no Copy, Clipboard or Paste until approved | Lee, 30 Nov 16:43 | R4.9 |
| B2 / SB13 | Block settings: yes; each block's settings a separate Content row, saved, versioned, copied and deleted with the tree | Lee, 30 Nov 16:43 | R4.10a–e |
| B3 | Picker groups and cover images per block type: yes. (Panel size per block type was also yes, then dropped by L-6) | Lee, 30 Nov 16:43; 1 Dec | R4.3 |
| B4 / SB15 | Min/max counts and allowed types, enforced on save: yes | Lee, 30 Nov 16:43 | R4.7 |
| B5 / SB11 | Opened blocks validated first (P4); whole-tree server validation deferred | Lee, 30 Nov 16:43 | R4.6, D-SB11 |
| SB14 | Keep the 20-level safety limit | Lee, 30 Nov 16:43 | R4.13, R4.11 |
| B6 | Block grid: deferred | Lee, 30 Nov 16:43 | D-B6 |
| B7 / SB8 | Bulk select in Media and content lists: parked | Lee, 30 Nov 17:14 | R6.5 |
| B8 | Compositions: "Used by" list with header count, and a delete guard that names the types | Lee, 30 Nov | R5.12, R5.13, RB.7 |
| B9 / SB16 | Shared data types: dropped | Lee, 30 Nov | ~~R5.8~~ |
| B10 | Categories in the property editor picker | Lee, 30 Nov | R5.14 |
| T1 | Chips multi-select on the Structure tab's allowed child types only; views, compositions and F10 forms stay `RadzenListBox` | Lee, 30 Nov | R5.6 |
| U5 | Recycle bin as a link pinned to the foot of the Content and Media sidebars, with a count badge | Lee, 30 Nov 19:15 | R3.22 |
| SB1, SB2, SB9 | Build Preview on site, Publish with descendants, and Created by | Lee, 30 Nov (review) | R3.12, R3.13, R3.11 |
| SB3, SB4, SB5, SB17–SB21 | Not in this programme | Lee, 30 Nov (review) | see "Not in this programme" |
| SB10 | Help link left out | Lee, 30 Nov (review) | ~~R2.11~~ |
| B11 | Property groups inside a tab: not planned (clashes with L-2) | Dev Manager, 30 Nov | — |
| RV-1 | **Batch 5 flags.** Approved: B5-U1 (today's checkbox list), U2 (member types drawn as role tabs), U3 (members drawn as users), U6 (no create under binned items), B5-C1 (audit wording as stored), C2 (and fix the shipping resx), C3 ("Restore"), C4 ("Create dictionary item"), C6, C7 (contractions are fine), B5-D1, D2 (display only). B5-U4 approved with a change: the account box is the first "Account" tab when role tabs exist, and role Sections are a tab. B5-C5 rejected: the button stays "Delete", as Umbraco | Review, 30 Nov | R1.8, R7.1–R7.8 |
| RV-2 | **Batch 6 flags.** S1 closed by T1. S2 and S3 become surface rules (M0.2). S4 kept, with composition wording. S5 accepted with a "Saved at once" card. S6: draw `f10-j-b`. B6-C1 via R1.8 with a fact check. B6-C2: UK "colour" in English values. B6-R2: localise (R5.15). B6-R1: Google Maps longitude fix (R5.11) | Review, 30 Nov | R1.8, R5.5, R5.11, R5.15 |
| RV-3 | **Block list design.** Per-list `Blocks` config (element type, settings element type) and `MinBlocks`/`MaxBlocks`/`CreateLabel`; groups and covers from the element type; `{contentId, settingsId}` pairs in the value; Content \| Settings as header views; Done footer; Back commits with errors; session-only collapse; no "Only 1 per page"; no "Move to position…"; R4.11 deferred | Review, 30 Nov | P4 |
| RV-4 | **Compositions.** Removing a composition, property or tab deletes its data after a counted warning. A saved alias locks; Change alias carries values. An element-type delete refusal names pages with their state. Usage comes through `QueryContentTypesParameters`, not a new `IContentService` member | Review, 30 Nov | PB, R5.1, R5.2, R5.16, R5.17 |
| RV-5 | **Media.** No Upload tab: drop zone and inline queue; rejected files listed; no folder counts; filter by name and sort kept | Review, 30 Nov | R6.1, R6.2 |
| RV-6 | **Content workspace.** "Published, with changes" status; Unpublish neutral; the guide's prompt copy; Info keeps its editable fields and shows history from versions only; no page "Referenced by"; content picker with search and multi-choose; dashboard without stat tiles or Continue editing | Review, 30 Nov | P3, R8.2 |
| RV-7 | **Users and settings shell.** Users tree as `s09-b` (no user nodes); "Actions ▾" everywhere; no section icons; Users and Settings nav-group actions wired | Review, 30 Nov | R2.14, R2.15, R7.7, R7.8 |
| RV-8 | **Recycle bin pages.** New screens C21/G08 at `/admin/content/recyclebin` and `/admin/media/recyclebin`; the public bin trees `[Obsolete]`; date order only; labels "Empty recycle bin" and "Delete" with a verb on the OK button | Review, 30 Nov | R3.22 |
| RV-9 | 768 has no separate mock-ups: it is built from guide §10 and checked by Snap | Review, 30 Nov | all |
| RV-10 | **Picker groups:** Common (Textbox, Text area, Numeric, True/False, Rating, Tags, SEO); Rich content (the three rich text editors, Code editor, Editor notes); Lists (Checkbox, Dropdown, Radio, Simple list, Simple dictionary); Pickers (Content, Date, Colour, Colour theme, Icon, Map, Api key, Custom component); Media (Media picker, Image cropper); Structure (Block list, Navigation tree). Plugins default to Common; search by name only | Review, 30 Nov | R5.14 |
| RV-11 | **Sign-in and system pages.** Show password via a small script; a bundled sign-in image, replaceable through `IAccountLayout`; the IP refusal gets a static page in the account card | Review, 30 Nov | R8.4, R8.6 |
| RV-12 | **Guard.** R0.3's shrinking allow-list lives only through P1; R1.7 folds it into the existing guard with an empty list (D406) | Review, 30 Nov | R0.3, R1.7 |
| RV-13 | **Users list.** Server paging; search by username or email | Review, 30 Nov | R7.6 |
| RV-14 | **Languages.** No Delete on the default; a used language shows why it can't be deleted | Review, 30 Nov | R7.2 |
| RV-15 | **Ctrl+S** saves in every workspace | Review, 30 Nov | R3.7 |
| RV-16 | **Type editor.** A new type opens with one "Content" tab; no Settings action for editors without settings; property and tab deletes ask first; the element-type switch is refused while in use; Export on a type's "…", Import on the Structure group "…", a clash refused | Review, 30 Nov | R5.2, R5.7, R5.16–R5.18 |
| RV-17 | **Trees.** "+" only where Create exists; no "Del" shortcut hint | Review, 30 Nov | R2.6 |
| RV-18 | **Mock-up HTML is the source.** The Design Manager's page builders (`surface.py` and batch builders) were never committed and weren't available, so pages are edited directly and rendered by `mockups/src/render.py`. If those builders are used again, they must first carry every change committed since 1 Dec, or a rebuild undoes them | Review, 1 Dec | M0.3 |
| RV-19 | **A property row stacks when it is narrower than 700px**, Umbraco's rule (`umb-property-layout`: a container query on the row, `property-layout.element.ts`), the same in the workspace and in side panels. With one 1200px panel width (L-6), rows in panels use the label column (240px, one width everywhere); they stack at ≤768 and in narrow windows. In the app, `EditorRow` uses the container query | Review, 1 Dec; Umbraco basis; updated for L-6 | M0.2, R3.1, R5.5 |
| RV-20 | **Account menu and Your account (A08).** The avatar keeps its menu (Your account, Sign out), as the approved DIRECTION and today's code have; Umbraco opens its panel straight from the avatar. The panel follows Umbraco's current-user modal: a side panel (Umbraco's is small, `current-user-modal.token.ts`; ours has the one width, L-6, so each field is a labelled row), Close in the footer, the "Open your page in Users" action first and only with access to Users (`current-user-profile-user-profile-app.element.ts`), labels above each field (`change-password-modal.element.ts`). At ≤768 the appearance toggle is the menu's first item (DIRECTION) | Review, 1 Dec; Umbraco basis | M2.1, R2.10 |
| RV-21 | **Users tree details.** No users in the tree (Umbraco has none: `user/menu-item/manifests.ts`); each role shows its own icon (`Role.Icon`); a user's or member's page selects no role, as today's code and Umbraco (`menu-item-layout.element.ts:69-71`) | Review, 1 Dec; Umbraco basis | M2.5, R2.14, M7.6 |
| RV-22 | **Appearance toggle** shows the mode it switches to: the moon and "Switch to dark theme" in light, the sun and "Switch to light theme" in dark (Radzen's `RadzenAppearanceToggle` icons). Every dark page was fixed on 1 Dec | Review, 1 Dec | M0.1, R2.10 |
| RV-23 | **Tree menus (B03).** "…" lists every action, Create included; "+" runs the Create action, and opens a menu only when there are several (`core/components/entity-actions-bundle/entity-actions-bundle.element.ts`). Order by Umbraco's weights: Create, Copy/Move, Sort children, Refresh (`create.action.kind.ts`, the tree entity-action kinds); destructive last, in red, after a separator (approved `02`). Items that ask for more end in "…". Each Umbraco tree root carries its own actions, so Structure and Settings put theirs on each group caption; one-group sections keep them on the section header. A media item has Move and Move to recycle bin; a role has Delete (none on Admin); the Dictionary node has Create (`dictionary/entity-action/manifests.ts`) | Review, 1 Dec; Umbraco basis | M2.3, R2.6, R2.15 |
| OL-1 | **Open:** the build go-ahead | Lee | P0, PB |
| OL-2 | **Open:** approve batches 2–7 once their M-task redraws are done | Lee | all M-tasks |
| OL-3 | **Decided:** @2x mock-up renders are not committed. They were dropped from the 20 unpushed commits (no pushed history changed), `.gitignore` keeps them out, and they are re-rendered from the HTML on demand (M0.3) | Lee, 30 Nov | M0.3 |
| OL-4 | **Decided:** Lee signs off **per phase** (before/after pairs and the test report) before the next phase starts | Lee, 30 Nov | Definition of done |

## How to update this file

1. **Starting a task:** set its Status to *In progress*.
2. **Finishing:** set *Done* only when its acceptance tests pass locally and exist under the names given.
3. **A change to size or dependencies:** change the row and say why in the Progress log (`UI-UX-GUIDE.md` §17).
4. **New tasks:** take the next ID in the phase (for example R3.23, RB.8, M3.9). Never reuse an ID. Strike a dropped task
   through and keep it.
5. **A new decision:** add a row to the decision register in the same commit as the change it causes.
6. **Commit** this file with the work it describes, on `rework-2026`. Never push without Lee's OK.
