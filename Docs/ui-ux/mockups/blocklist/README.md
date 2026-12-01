# Block list editor (design batch 2)

> **Status (1 Dec):** approved by Lee under L-8 ([ROADMAP.md](../../ROADMAP.md), "Mock-ups pre-approved"), with the 1 Dec redraws and new pages of M4.2–M4.7 and the M2.6 sidebars. M4.1, the list's settings form, is in [`../editor-settings/`](../editor-settings/README.md). The calls behind the pages are L-6, RV-3 and RV-35–RV-37 in the ROADMAP decision register. Deferred pages are in `html-deferred/` and `png-deferred/`. The pages are now the frozen record of the approved design (RV-47, [`../src/README.md`](../src/README.md)).

Design Manager, 30 Nov 2026; redrawn and extended 1 Dec. **Specs only**: nothing here is built, uploaded, pushed or posted. SCREENS.md rows D01–D16 (D16, the list settings, is `../editor-settings/f10-b`, M4.1).
Built on the Stage 1 tokens (`../../tokens/overrides.css`) and the free Radzen.Blazor Standard theme (version: `Directory.Packages.props`), on top of today's block list (`../../BLOCKLIST-CURRENT.md`). Benchmarked live on Umbraco 17 (`reference/`).

**Recommendation: edit every block in a side panel, stacked; never inline.** Reasons, stack rules and trade-offs: `png/bl-00-overview-light@1x.png` and `FLAGS.md` §1.

**No dead UI.** Every control drawn is one we'd build. Since 1 Dec no main page carries a magenta **B#** pill: the pills were annotations, not UI, and the backend behind each state is in ROADMAP (P4 and the RB tasks). `bl-00`'s table keeps B1–B6 as plain row keys. Only the deferred clipboard pages still show pills. The B# list is in `FLAGS.md` §2.

**Lee's calls (30 Nov 16:43), drawn in this pass:**
- **B1 clipboard: DEFERRED.**
  - Copy, Clipboard and Paste are left out of every main state.
  - The clipboard versions are kept only as labelled deferred variants (`bl-01x`, `bl-02x`, `bl-06-clipboard-paste-deferred`, `bl-09x`), each with a yellow DEFERRED VARIANT note. Since the 30 Nov review they live in `html-deferred/` and `png-deferred/`.
  - From now on, every main state leaves Copy, Clipboard and Paste out.
- **B2 block settings: approved (P4).** Settings are stored as a separate row per block. Since 1 Dec they show as a Content | Settings view switch in the panel header, only for a type with a settings element type (RV-36).
- **B3 catalogue groups and covers: approved.** The per-type panel size is dropped: every panel has one width, min(1200px, window − 64px) (Lee, 1 Dec 2026).
- **B4 min/max and enforced allowed types: approved** (enforced on save).
- **B5 validation bubbling: phased.**
  - Bubbling for blocks opened in this session ships first (P4).
  - Validation of the whole tree, including blocks never opened, comes later.
- **Depth stays at 20.**
- **B6 block grid: out.** Not drawn.
- **Back with errors keeps the changes, as drawn.** This is P4 backend work.
- **Footer button:** block panels use **Done** (primary), with Cancel (secondary) and Published. Only the page workspace has Save (RV-36).
- **Mobile row menu:** the ⋮ menu is drawn open at 390 (`bl-12`): Edit, Move up, Move down, Delete…, Cancel. Settings shows only on a type with a settings type (Before you visit, a FAQ section, has none). There is no "Move to position…" (dropped, RV-3) and no Copy.

## Decisions (1 Dec, ROADMAP decision register)
- **L-6, one width:** every panel, block or catalogue, is min(1200px, window − 64px); no panel size per block type.
- **L-8:** every page here is approved as drawn.
- **RV-35, rows and catalogue:** Settings (icon and ⋮ item) only on a type with a settings type. The meta line is type name · description, never counts or values. Row icons are neutral: no per-type tint (`ContentType` stores only `Icon`). The ⋮ is a menu button: Edit, Settings, Move up, Move down, Delete…. The delete confirm is "Delete '{label}'?", focus on Cancel, a red Delete. The label fallback stays ZauberCMS's. The catalogue is its own panel with one card layout (the type's icon where there is no cover); group headings only when a listed type sits in a folder; "No block types match" is its own message. A new block's panel is titled "Add {type}".
- **RV-36, block panels:** Done primary, Cancel secondary, Published. The breadcrumb is the panel stack, page › block › block, never the property's name; the catalogue's ends "Add block". Content | Settings are two views; Settings only with a settings type. A read-only block keeps its views and has Close only. No Name box. Close all asks Stay / Discard changes / Keep changes. At ≤768 there are no peeks: the crumbs fold to "… / parent / current" and the "…" opens a sheet of the hidden levels.
- **RV-37, settings and limits:** the list settings (`../editor-settings/f10-b`); the list checks its own min/max in the browser, so a nested list's count error joins the page's summary. One summary string per action: "Fix N problems before this page can be saved" after Save, "Fix N problems before publishing" after Save and publish.
- **RV-46, M2.6:** every sidebar here matches `../html/02-shell-tree` node for node; only the selected node and its expansion differ (`bl-09` Careers, `bl-14` Contact, `bl-23` Recycle bin).

## Read in this order
1. `png/bl-00-overview-light@1x.png`: recommendation, how it behaves (catalogue, stacking, reorder, clipboard, collapse, labels, settings, validation, limits, empty, a11y) and the scope table. Its prose is older than 1 Dec in five places; the pages and the RV rows win:
   - "Close asks 'Keep changes from 3 panels?'" → Close all asks three ways (`bl-16`).
   - Collapse "remembered per user in the browser" → for the session only, nothing stored (R4.5).
   - Labels "then 'type + position'" → the label, then the block's name, then its place in words (`bl-00b` No label).
   - "Two tabs in the panel" → the Content | Settings view switch (`bl-20`).
   - Limits "disabled cards with the reason" → no disabled card: only allowed types are listed, and at the maximum Add is left out (`bl-02`, `bl-00b` List full).
2. `png/bl-00b-block-states-{light,dark}`: 16 row and list states (default, hover with insert point, focus, expanded preview, container, unpublished, error inside, no label, read-only, keyboard lifted, row menu, delete confirm, list full, depth limit 20, type not allowed, loading).
3. The pages below, each light and dark.
4. `FLAGS.md`: recommendation, backend scope, Radzen flags, weak spots, Dev decisions. The Radzen part is also in `../../RADZEN-FLAGS.md` (flags 13–19).
5. `reference/board.png`: Umbraco 17 block list and block grid, 12 LIVE captures (`reference/SOURCES.md`).

## Pages

29 pages, each light and dark except `bl-00-overview` (light only): 57 HTML files in `html/` and 57 PNGs in `png/` (@1x; @2x on demand, never committed). Desktop pages are 1440×900, mobile ones 390×844 (the name has `390`), `bl-00*` full page.

Aligned on 1 Dec (every page): the sidebar is `../html/02-shell-tree`'s node for node (M2.6); rows follow RV-35 (meta line, Settings only with a settings type, insert buttons "Add a block before {label}", ⋮ "Actions for {label}" with `aria-haspopup="menu"`, one Expand all / Collapse all toggle, open containers' child links with the child's type); no per-type tints; no B# pills; crumbs page › block › block; the approved `03` footer (Save and preview, Save, Save and publish ▾).

| Page | Screen | Task | Shows |
|---|---|---|---|
| `bl-00-overview` | — | — | Light only. Recommendation, behaviour, the B1–B6 scope table (plain row keys since 1 Dec: B1 deferred, B2–B4 approved, B5 phased, B6 out), depth 20. Full page. Its prose is overtaken in places: see "Read in this order" |
| `bl-00b-block-states` | D02, D03, D04, D08, D10, D11, D12, D15 | M4.7 → R4.1, R4.5, R4.7, R4.13, R4.15 | 16 states, redrawn. Hover on "The studio" (Settings shows: it has a settings type). Expanded: session only. Container: child type names, no counts. Error inside: "Contains problems" on parents, "1 problem inside: … › Related links › Block three: Title is required.", Open and fix. No label: the real fallback, the block's name "Block three". Row menu: Edit, Settings, Move up (Alt ↑), Move down (Alt ↓), Delete… (Del). Delete confirm: "Delete 'Before you visit'?", "Everything inside it is removed too. Nothing is deleted until you save the page.", Cancel focused, red Delete. List full: "Maximum of 8 blocks reached", no Add, no insert points. Depth limit: "Blocks can't be nested deeper than 20 levels." Type not allowed: "Video isn't allowed in Page sections. Delete this block before you change the list." The lede points at ROADMAP for the backend |
| `bl-01-list` | D01, D02, D03, D12 | M4.7 → R4.1, R4.5 | **Main.** The list in the workspace: compact rows (type name · description), FAQ section expanded (child links with their type), hover Edit and ⋮ (the Settings icon only on Hero, Two columns, Image gallery and Quote), insert point "Add here", one Collapse all toggle, "6 of 8 blocks", the approved footer. No Copy |
| `bl-01x-list-deferred-clipboard` (deferred, `html-deferred/`) | D13 | — | DEFERRED variant of bl-01 with the B1 Copy icon. Unchanged since 30 Nov |
| `bl-02-catalogue` | D05 | M4.7 → R4.3 | **Main.** The catalogue in its own panel: "Search 9 block types", groups and covers, schematic previews; Hero is an ordinary card ("Heading, image and button"), no disabled card; crumbs end "Add block". No Clipboard tab |
| `bl-02x-catalogue-deferred-clipboard` (deferred, `html-deferred/`) | D13 | — | DEFERRED variant of bl-02 with the Create new / Clipboard tabs. Unchanged since 30 Nov |
| `bl-03-edit-panel` | D06, D15 | M4.7 → R4.4 | Level 1, FAQ section (no settings type, so no view switch, one Content tab; no Name box): crumbs page › block, the nested FAQ item list (no Settings icons), Expand all, "At least 1"; footer Published, Cancel, Done (primary) |
| `bl-04-nested-level2` | D07, D08 | M4.7 (aligned) → R4.4, R4.7 | Level 2 stacked over level 1: peek, crumbs, Level 2 chip, sub "FAQ item · block 1 of 4 in Questions", Related links with "2 of 3 blocks" in its count bar |
| `bl-05-nested-level4-stacked` | D07, D08, D14 | M4.2 (aligned) → R4.4, R4.10d | Level 4 (Quote, which has settings): three peeks, folded crumbs, the Content \| Settings view switch (Content selected). The crumb folds at 1440 too; R4.4 asks folding at ≤768 only, so build R4.4 |
| `bl-06-clipboard-paste-deferred` (deferred, `html-deferred/`) | D13 | — | DEFERRED variant only. The catalogue Clipboard tab (B1). There is no main state. Unchanged since 30 Nov |
| `bl-07-validation-bubbled` | D09 | M4.7 (aligned) → R4.6, R4.14 | An error at level 3 bubbled to the row, list, tab count, summary and save bar; parents say "Contains problems"; the label fallback "Block three" (opened blocks, P4). The footer chip still reads "1 error · Go to error": build guide §8.7's "problem" |
| `bl-08-drag` | D04 | M4.7 → R4.2, R4.15 | Drag in progress: the dashed drop slot (it wins over guide §8.4's 2px line, R4.2) and the ghost; the callout quotes the live string "Book a visit moved to position 3 of 6"; keyboard-route callout; Expand all |
| `bl-09-empty` | D01, D15 | M4.7 (aligned) → R4.7 | **Main.** An empty list on a new page: the explanation, Add block, "This page needs at least 1 section before it can be published." No Paste |
| `bl-09x-empty-deferred-clipboard` (deferred, `html-deferred/`) | D13 | — | DEFERRED variant of bl-09 with Paste (B1). Unchanged since 30 Nov |
| `bl-10-mobile-390-list` | D01 | M4.7 (aligned) → R4.1 | 390: rows with the 44px handle and ⋮; Settings only on types with settings; tap the row to edit |
| `bl-11-mobile-390-panel` | D06, D07 | M4.7 (aligned) → R4.4 | 390: level 2 as a full-screen sheet; the crumbs fold to "… / Before you visit / current" |
| `bl-12-mobile-390-row-menu` | D04 | M4.4 → R4.15 | 390: the ⋮ menu of Before you visit as a bottom sheet: Edit, Move up, Move down, Delete…, Cancel. No Settings (a FAQ section has no settings type), no "Move to position…", no Copy |
| `bl-13-block-new-panel` | D06 | M4.3 → R4.3, R4.4 | A new Text block, after its type was chosen: title "Add Text", sub "Text · new, block 3 of 7 in Page sections", crumbs ending "Add Text", Level 1, × "Close all panels"; one Content tab (Text has no settings type); Heading empty with the focus, Body an empty rich text editor; footer Published (on), "Kept until you save the page", Cancel, Done |
| `bl-14-catalogue-icons-no-folders` | D05 | M4.3 → R4.3 | The catalogue for Contact › "Ways to reach us", whose five types have no covers and no folders: one flat grid, no group headings, each card the type's icon in the cover area; "Search 5 block types" focused; sub "To Ways to reach us, at the end (position 3 of 3)" |
| `bl-15-catalogue-no-match` | D05 | M4.3 → R4.3 | The Page sections catalogue with "video" typed: "No block types match “video”", "The search looks at names and descriptions. Only the block types allowed in Page sections are listed.", Clear search |
| `bl-16-close-all-confirm` | D07 | M4.4 → R4.4 | Level 2 over level 1 after × "Close all panels": "Close all block panels?", "The open blocks have unsaved changes. Keep them to save with the page, or discard them.", Stay (focused), Discard changes (red), Keep changes (primary) |
| `bl-17-mobile-390-close-all-confirm` | D07 | M4.4 → R4.4 | The same at 390 over the level 2 sheet, docked to the bottom: full-width Keep changes, Discard changes, Stay |
| `bl-18-mobile-390-catalogue` | D05 | M4.3 → R4.3 | The catalogue at 390 as a full-screen sheet: groups and covers in two card columns (160px minimum), the sub line wraps, a 44px search, Close in the footer |
| `bl-20-settings-view` | D14 | M4.2 → R4.10d | Level 1 "The studio" (Image gallery, settings type Section settings): the Content \| Settings switch after the title, Settings selected; the settings type's own tab "Layout" with Background, Spacing, Anchor, Hide on small screens; footer Published, the hint, Cancel, Done |
| `bl-21-multi-tab-element-type` | D14 | M4.2 → R4.10d | Level 1 "Visit our Clerkenwell studio" (Hero, settings type Hero settings): Content selected; the element type's own tabs Content, Image, Button under the switch |
| `bl-22-type-without-settings` | D14 | M4.2 → R4.10d | Level 1 "How visits work" (Text, no settings type): no switch, one Content tab, Heading and rich text |
| `bl-23-settings-view-read-only` | D10, D14 | M4.2 → R4.8 | A block of a binned page ("Lime plaster, explained" › Lime in practice) opened read-only: the switch stays, Settings selected, each value as text on `color-surface-alt` (a switch reads "Off"); footer Close only, no Published; Recycle bin current in the sidebar |
| `bl-24-mobile-390-level5` | D07 | M4.5 → R4.4 | Level 5 at 390 (Our services › Retrofit › Two columns › Retrofit FAQs › How long does it take?): crumbs "… / Retrofit FAQs / current" with a 44px "…", the Level 5 chip, Back, Close all panels, a nested list "1 of 3 blocks", footer |
| `bl-25-mobile-390-level5-levels-menu` | D07 | M4.5 → R4.4 | The "…" pressed: a bottom sheet "Go back to", "Your changes on each level are kept", one item per hidden level (Visiting the studio · Page, Our services · Level 1, Retrofit · Level 2, Two columns · Level 3), Cancel. It replaces the peeks at ≤768 |
| `bl-26-mobile-390-settings-view` | D14 | M4.5 → R4.10d | "The studio" at 390 in the Settings view: the switch on its own full-width row (each view 44px), the Layout tab, fields stacked |
| `bl-27-page-save-refused` | D09 | M4.6 → R4.6, R4.14 | The page after a refused **Save**: "Fix 2 problems before this page can be saved", the items as paths ("Page sections › Our services › Tabs: This list needs at least 2 blocks. Add 1 more.", "Page sections › Before you visit › Is the studio step-free? › Getting here › Link: Link is required"); tab count Content 2; Our services "1 problem" (focused: the first row in error), Before you visit "Contains problems"; "2 problems in these blocks" under the list |
| `bl-28-level2-after-back-with-errors` | D09 | M4.6 → R4.12, R4.14 | Level 2 "Is the studio step-free?" right after Back from level 3 with its Link emptied: the level was committed with its error; the "Getting here" row marked "1 problem" and focused; "1 problem in these blocks"; tab count Content 1; Done stays enabled |
| `bl-29-nested-list-under-minimum` | D11, D15 | M4.6 → R4.7 | Opened from the summary link "Page sections › Our services › Tabs": level 1 Our services, the Tabs list "1 of 6 blocks", "At least 2" by Add tab, "This list needs at least 2 blocks. Add 1 more.", focus on Add tab |

Not drawn: a 390 copy of the new-block panel (it is `bl-11`'s sheet) and "Move to position…" (dropped, RV-3).

The four deferred clipboard variants (8 HTML files, 16 PNGs with their @2x) are in `html-deferred/` and `png-deferred/`. They are unchanged since 30 Nov: the old sidebar, counts in the meta line, per-type tints and B# pills. They are redrawn only when B1 (R4.11) is picked up.

## One editor surface (30 Nov, 17:13)
The workspace and the panels already matched 03 visually. To stop drift, the panel tab bar now uses the shared `.zauber-ws-tabs` class: the old `.zp-tabs` rules are deleted, and the inset is set in `../css/zauber-surface.css`. Every page links that file.

## QA
- **30 Nov (re-run 17:38 on the 33 pages of then):**
  - **Contrast:** automatic scan of every page, light and dark (computed text colour against the nearest opaque background, AA thresholds): 0 failures. White on the B# magenta #A21CAF = 6.32:1. Deferred note: #3D3300 on #FFF7D6.
  - **Tap targets:** an automated tap-target check at 390 and 375 on the three mobile pages, light and dark: every visible target ≥ 44px. The logo was listed at 44×44, but that was a rounding: it measured 43.56×44 (under 44px). It is now fixed in `../css/zauber-components.css` (`min-width: 44px` at ≤768px) and measures 44×44. No horizontal scroll.
  - **HTML:** all 33 pages parse with balanced tags.
  - **By eye:** checked bl-01, bl-02, bl-09x and bl-12 after the 16:43 changes, and every page after the surface change.
- **1 Dec (every new and changed page):** HTML balanced, ids unique, every target at 390 ≥ 44px, no horizontal scroll, AA contrast on visible text: 0 findings. Each redrawn or aligned page was pixel-diffed against a before render: only the intended regions changed. Every PNG was looked at in light and dark. In M0.9 two pictures changed on purpose: `bl-15` (the empty-state title in its type role) and `bl-25` (the open "…" drawn pressed).

## Self-critique
- Fixed in QA: mobile rows lost their labels to the action icons (an inline style beat the touch rule); summaries were cut without an ellipsis; the empty state showed an error border before any save; the catalogue showed a level chip; level 1 had a back arrow it can't use; mobile handles, child links and breadcrumb links were under 44px.
- Still weak: see `FLAGS.md` §4 (mobile truncation, peeks capped at 3, no drag reference, generic catalogue schematics). The empty-label weak spot is answered by `bl-00b`'s real fallback.

## Files
| Path | What it is |
|---|---|
| `html/*.html` | 57 HTML files: 29 pages, light and dark (`bl-00` light only); open directly (they use `../../vendor` and `../../css`) |
| `png/*@1x.png` | 57 renders (@2x made on demand, not committed) (desktop 1440×900, mobile 390×844, `bl-00*` full page) |
| `html-deferred/`, `png-deferred/` | The four B1 clipboard variants: 8 HTML files, 16 renders (deferred, not built, unchanged since 30 Nov) |
| `css/zauber-blocks.css` | Block list, side panel shell (`.zp*`), catalogue, clipboard and scope-marker styles (the markers now only on the deferred pages; the unused `.zscope-ring` removed 1 Dec) |
| `css/zauber-blocks-m4a.css` | M4.3, M4.4, M4.7, loaded last: the limit line in place of Add (`p.zbl-limit`), icon cards (`.zcat-card .thumb.is-icon`), the catalogue at ≤768 and the panel sub line that wraps at ≤768 |
| `css/zauber-blocks-m4b.css` | M4.2, M4.5, M4.6 (prefix `zb4-`), loaded last: the Content \| Settings switch in the panel title row (`.zb4-views`, also on `bl-05`), the levels sheet and the problem marks |
| `assets/*.jpg` | Studio and model photos for the gallery preview, generated with gptimg (2 calls, $0.0685 total); the terrace photo is from Stage 1 |
| `reference/` | Umbraco 17 sub-board, sources and the 12 raw captures |

The pages also link the shared `../css/zauber-components.css` and `../css/zauber-surface.css`, and some link `../screens-05-12/css/zauber-screens.css`, `zauber-states.css` and `../editors/css/zauber-editors-a.css`. Since M0.9 (1 Dec) the confirm (`.zauber-dlg`, `.zauber-dlg-inset`, was `.zs-dlg` and `.zst-indent`), the drawn focus and error (`.is-focus`, `.is-invalid`, was `.zb4-focus`), the empty state (`.zauber-empty`), the read-only value (`.zauber-ro`) and the open "…" (`.is-open`) come from `../css/zauber-components.css`; no batch copy of them is left here. `.zb4-views` and `.zbl-icon.t-accent` (the catalogue panel's own icon) stay in this batch.

Render with `../src/render.py` (`../src/README.md`). The original build, QA and capture scripts are not in the repo.

**Frozen (Lee, 1 Dec; RV-47):** after the design-track commit these pages are the frozen record of the approved design. A later change to `../css/`, `../../tokens/` or the app's CSS never means re-rendering the PNGs. Only a screen whose design changes gets its own pages redrawn and rendered (`../src/README.md`).

Sample content: Fenwick & Hale's page "Visiting the studio" (Hero, Text, Tabs, FAQ section › FAQ item › Link card, Image gallery, Call to action). Types with a settings element type: Hero, Two columns, Image gallery and Quote; none on Text, Tabs, FAQ section, FAQ item, Call to action, Latest journal posts, Link card and Video. `bl-14` uses Contact › "Ways to reach us"; `bl-23` a binned page; `bl-24`, `bl-25` a five-level stack under Our services.

## Strings

New or changed `.resx` keys for the P4 block list tasks (`Editors.resx` unless named). The pages show the wording. R1.8 takes the sentence-case and wording changes; new keys come with their task. The list settings form's keys (R4.10c) are in `../editor-settings/README.md`.

- **R4.1, R3.9 (rows and the delete confirm):** change `editors_deleteBlock` "Delete Block" → "Delete '{0}'?" (the confirm title; {0} the label) and `editors_deleteBlockConfirm` → "Nothing is deleted until you save the page."; new `editors_deleteBlockNested` "Everything inside it is removed too." (only when the block holds nested blocks). Retire `editors_addNewBlock` "Add New Block": use `editors_addBlock` "Add block" or the list's `CreateLabel`. New `editors_addHere` "Add here", `editors_blockSettingsFor` "Settings for {0}". Reused: `general_actionsFor` "Actions for {0}" on the ⋮ (replaces the unkeyed "More actions for {0}"), `editors_addBlockBefore` "Add a block before {0}", `editors_editItem` "Edit {0}", `editors_deleteItem` "Delete {0}", `editors_blockUnpublished` "Unpublished", `editors_blockDefaultName` "Block {0}", `editors_openItem` "Open {0}", `general_edit`, `general_delete`, `general_settings`.
- **R4.15 (row menu and grab mode):** new `editors_moveUp` "Move up", `editors_moveDown` "Move down", `editors_deleteBlockMenu` "Delete…", `editors_blockHandle` "Move {0}. Press Space to lift", `editors_blockGrabHelp` "Space lifts the block. Arrow keys move it. Space drops it. Escape cancels.", `editors_blockLifted` "Lifted. ↑ ↓ to move, Space to drop, Esc to cancel". Reused: `editors_blockMoved` "{0} moved to position {1} of {2}", and the added and removed announcements.
- **R4.5:** new `editors_expandBlock` "Expand {0}", `editors_collapseBlock` "Collapse {0}", `editors_expandAll` "Expand all", `editors_collapseAll` "Collapse all".
- **R4.7, R4.13 (limits):** new `editors_blockCount_one` / `_other` "{0} block" / "{0} blocks", `editors_blockCountOfMax` "{0} of {1} blocks", `editors_blockAtLeast` "At least {0}", `editors_blockMaxReached_one` / `_other` "Maximum of {0} block reached" / "Maximum of {0} blocks reached", `editors_blockDepthLimit` "Blocks can't be nested deeper than {0} levels.", `editors_blockNotAllowed` "Not allowed", `editors_blockTypeNotAllowed` "{0} isn't allowed in {1}. Delete this block before you change the list." (beside the save error `content_disallowedBlockType`). Core `Content.resx`, shared by the server refusal and the browser check: `content_blockListUnderMin_one` / `_other` "This list needs at least 1 block. Add {1} more." / "This list needs at least {0} blocks. Add {1} more.", `content_blockListOverMax_one` / `_other` "This list holds at most 1 block. Remove {1}." / "This list holds at most {0} blocks. Remove {1}.".
- **R4.6, R4.12, R4.14 (problems):** new `editors_blockProblems_one` / `_other` "1 problem" / "{0} problems", `editors_blockContainsProblems` "Contains problems", `editors_blockListProblems_one` / `_other` "1 problem in these blocks" / "{0} problems in these blocks", `editors_blockProblemsInside_one` / `_other` "{0} problem inside:" / "{0} problems inside:", `editors_openAndFix` "Open and fix". Components `Content.resx`: new `content_fixProblemsSave_one` / `_other` "Fix 1 problem before this page can be saved" / "Fix {0} problems before this page can be saved" (a refused Save, RV-37); R3.8's `content_fixProblems_*` stays for Save and publish. Reused: `content_propertyRequired` "{0} is required".
- **R4.4 (block panels):** new `editors_addBlockOfType` "Add {0}" (a new block's title; an existing block's title is its label, so `editors_editBlock` is no longer the title), `editors_blockPosition` "{0} · block {1} of {2} in {3}", `editors_blockPositionNew` "{0} · new, block {1} of {2} in {3}", `editors_blockLevel` "Level {0}", `editors_blockLevelTitle` "Nesting depth (max {0})", `editors_blockBack` "Back to the level above, keeping changes", `editors_blockPeek` "Back to level {0}, {1}", `editors_blockKeptUntilSave` "Kept until you save the page", `editors_closeAllPanels` "Close all panels", `editors_closeAllBlocksTitle` "Close all block panels?", `editors_closeAllBlocksText` "The open blocks have unsaved changes. Keep them to save with the page, or discard them.", `editors_keepChanges` "Keep changes". At ≤768: `editors_blockLevelsAbove` "Show the levels above" (the "…"; replaces `bl-05`'s unkeyed "Show hidden levels"), `editors_blockGoBackTo` "Go back to", `editors_blockGoBackToInfo` "Your changes on each level are kept", `editors_blockLevelPage` "Page". `General.resx`: new `general_done` "Done" (only `editors_imageCropperDone` exists today). Reused: `shared_stay` "Stay", `shared_discardChanges` "Discard changes", `content_published` "Published", `general_cancel`.
- **R4.10d, R4.8 (views):** new `editors_blockView` "Block view" (the switch's name; the views are `general_content` and `general_settings`). The read-only footer is `general_close`.
- **R4.3 (catalogue):** new `editors_addBlockTo` "To {0}, after “{1}” (position {2} of {3})", `editors_addBlockToEnd` "To {0}, at the end (position {1} of {1})", `editors_searchBlockTypes` "Search {0} block types", `editors_searchBlockTypesLabel` "Search block types", `editors_catalogueTypes` "Block types" (the results list's name; `editors_blockTypes` is the settings form's "Blocks"), `editors_noBlockTypesMatch` "No block types match “{0}”", `editors_noBlockTypesMatchHelp` "The search looks at names and descriptions. Only the block types allowed in {0} are listed.", `editors_clearSearch` "Clear search", `editors_catalogueHintMove` "move", `editors_catalogueHintAdd` "adds". Reused: `editors_addBlock` "Add block" (the title), `editorDialogs_otherElementTypes` "Other", `general_close`.
