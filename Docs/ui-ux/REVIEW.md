# Admin redesign: review of the plan, mock-ups and compositions code (30 Nov 2026)

**What this is:** a full review of the admin UI/UX redesign before any build: every planning doc in `Docs/ui-ux/`,
all seven mock-up batches (stage 1, block list, screens 5–12, types, admin, editor settings, batch 7), and a deep code
audit of compositions and element-type deletes. Each finding has an ID and points at the `ROADMAP.md` task that fixes
it. Decisions taken in the review are `RV-n` rows in the ROADMAP decision register; Lee can overturn any of them.

**Baseline:** `rework-2026` at `d58842eb` (30 Nov 2026). Code citations are `file:line` at that commit.

## 1. Verdict

The direction is sound and mostly well applied:
- Radzen free Standard theme plus tokens throughout.
- The one editor surface (header, tabs, canvas, one card per tab, rows, footer) is consistent across the workspace,
  type editor, media, dashboards, lists and settings mock-ups.
- Every fixed decision is drawn: block copy/paste kept out of main states, bulk select only on the parked page,
  recycle bin as a pinned link with a count, chips only on the Structure tab, picker categories, composition Used by
  and delete confirms, and no shared data types.
- Coverage is complete: all 127 screen IDs map to a roadmap task, and none of the 712 mock-up references in the docs is
  broken.

It was **not buildable as it stood**, for four reasons:
1. **Dead UI in the mock-ups.** About 30 controls or pieces of data have no code and no task behind them: header Search
   and Help on every page, fake Info history, a Users tree with user nodes that don't exist, block row word counts,
   a reorder sort box, and more. The rule is that every control is backed by code or a listed task (§2 hard rule 1).
2. **Three block list decisions had no design.** Settings as a separate row, picker groups/images/panel size, and
   min/max had no data design, no settings form and no acceptance tests. R4.10 had none at all.
3. **Compositions have real data-safety bugs.** Seven are confirmed by failing tests. Issue #86 still reproduces, and two
   defects silently lose content. They must be fixed before the structure editors are redesigned.
4. **The docs had drifted.** The phase plan lived in three places and the scope table in three. Statuses were stale and
   the scope table contradicted Lee's own decisions. Superseded pages sat beside current ones with near-identical names.

All four are now addressed: tasks in `ROADMAP.md`, mock-up tasks (`M…`) for every redraw, a new backend phase
**PB** for compositions, and the reorganisation described in §3.6.

## 2. Scope calls made today

| Lee, 30 Nov (this review) | Effect |
|---|---|
| Build **Preview on site** (SB1), **Publish with descendants** (SB2), **Created by** on Info (SB9) | R3.12, R3.13, R3.11 are in scope; C17 and C19 need mock-ups (M3.5) |
| **Not in this programme:** global search (SB5), scheduled publish (SB3), blueprints (SB4), invite user (SB19), system log viewer (SB21), media types (SB17), granular permissions (SB20), member types and Members section (SB18) | Their tasks move to "Not in this programme"; their controls are never drawn into main states or built |
| **Help link left out** (SB10) | No Help in the header; every mock-up header is re-rendered (M0.1) |

## 3. Findings

Severity: **Blocker** = dead UI, data loss, wrong behaviour or a broken owner decision. **Major** = a gap a builder
would hit. **Minor** = polish or consistency.

### 3.1 Compositions and element types (code)

Issue **#86** ("Error when attempting to delete existing element type") was closed on 2026-05-07 by `695a7557`.
**The reporter's exact sequence still fails today.** Issue **#50** (renaming a property loses values, closed
2025-03-15) also still reproduces. No other open issue or PR relates.

Ten throwaway tests were run on SQLite in a worktree outside the repo: nine failed (CONFIRMED below), one proved a
workaround. Nothing needs a migration.

| ID | Sev | Finding | Fix → task |
|---|---|---|---|
| COMP-1 | Blocker | **#86 not fixed (CONFIRMED).** Element-type delete decides "live" blocks with a heuristic: a block counts as live if any value whose property still exists on *any* type holds its id (`ContentService.ContentTypes.cs:350-379`). Taking a composition off a page type leaves the page's old value, and the composition's property still exists, so the block stays "live". A block inside an unreachable block also counts as live. The delete is refused, and nothing shows where the block is | Decide reachability by walking owning pages (live, draft, recycled) with `NestedContentTree`, as purge does → **RB.1** |
| COMP-2 | Blocker | **Data loss (CONFIRMED).** Deleting an element type purges a block that only a page *draft* uses: the heuristic reads `ContentPropertyValues` only, and "Save" keeps new blocks in the draft (`ContentService.Tree.cs:150`) | Same walk, drafts included → **RB.1** |
| COMP-3 | Major | **Removing a composition or property leaves its values (CONFIRMED).** The site keeps serving them through `GetValue`. The next page save then drops them silently, page by page (`ContentEditor.razor:753-768`), and blocks under that property are orphaned for good | The Umbraco way: removal deletes the data in the same save, after a warning with counts from a dry-run query → **RB.5** (backend), **R5.17** (warning UI) |
| COMP-4 | Major | **Renaming a property alias loses every page's value (CONFIRMED; #50).** `ContentPropertyValue.Alias` is never updated, and the editor regenerates the alias on every rename (`PropertyEditor.razor:14`). For a composition property, that is every type using it | Update aliases by property id in the type save and rewrite drafts → **RB.2**. The alias locks after the first save (Umbraco) → **R5.1/R5.2** |
| COMP-5 | Major | **Two compositions sharing an alias are accepted (CONFIRMED).** The clash check skips pairs where neither side is the saved type (`:192-197`). Pages then hold two values under one alias, and the composition can no longer be saved | Refuse the clash on the type that brings the pair together; the picker disables clashing compositions → **RB.3** |
| COMP-6 | Major | **Version restore drops a block's composition values (CONFIRMED).** It reads only own properties (`ContentVersioningService.cs:864-874`) | Use the effective property set → **RB.4** |
| COMP-7 | Major | **Export with content drops composition values (CONFIRMED)** (`ContentService.ImportExport.cs:127-133, 217-224`) | Same resolver → **RB.4** |
| COMP-8 | Minor | **`CompositionIds` accepts anything (CONFIRMED):** missing ids, page types, itself, compositions on a composition. Eight places each work out "effective properties" their own way, and they disagree | One internal resolver; validate on save → **RB.3** |
| COMP-9 | Minor | Deleting a type leaves its id in other types' allowed children, block-list allowed types and content-picker settings. If it was the only one, editors can add nothing | Remove the id in the delete transaction → **RB.6** |
| COMP-10 | Minor | `IsFromComposition` is a stored flag, not membership. A composition saved without it gets its properties copied into every type that uses it | Server sets it on save; ownership decided by membership → **RB.3** |
| COMP-11 | Minor | The element-type refusal gives no count or location and stops at the first hit | Name the pages and their state (live, draft, recycle bin) → **RB.1**, **RB.7** |
| COMP-12 | Minor | An open type page doesn't reload when a composition it uses changes. The composition guard loads full rows with `int.MaxValue` | Event refresh in **R5.12**; an `AnyAsync`-style query in **RB.7** |

**What checked out:**
- `WhereHasCompositionsUsing` is correct on all three providers and tested.
- Copying a type keeps its compositions and gives new ids.
- Cache prefixes are cleared on a type save.
- Restore skips blocks whose element type was deleted.

**R5.12/R5.13 corrections:**
- Adding a member to `IContentService` would break implementers (public API). Use a `QueryContentTypesParameters`
  option instead (**RB.7**).
- "Used by" should also show how many pages each type has, since that is the data removing the composition would delete.
- R5.13's names-in-the-confirm only becomes truthful once RB.1–RB.3 land. PB is therefore a hard prerequisite of P5.

### 3.2 Block list (plan vs code and mock-ups)

| ID | Sev | Finding | Fix → task |
|---|---|---|---|
| BL-1 | Blocker | Guide §8 and R4.4 still give block panels a **Save** footer, and say a breadcrumb click asks to save or discard. Lee decided **Done**, and that Back, a peek or a breadcrumb commits and keeps changes | Guide §8 rewritten; **R4.4**, **R4.12** |
| BL-2 | Blocker | The row **Settings** icon is drawn on every row, including types with no settings type (bl-01, bl-03, bl-08) | Icon and menu item only when the type has a settings type → **R4.1**, redraw **M4.7** |
| BL-3 | Blocker | bl-02's disabled "Hero · Only 1 per page" card has no setting or task behind it | Removed → **M4.7** |
| BL-4 | Blocker | Row and confirm text nothing computes: "182 words", "9 nested blocks", "It holds 4 questions and 3 links" | Meta line = type name + description; confirm says "Everything inside it is removed too" → **M4.7**, **R4.1** |
| BL-5 | Blocker | Drawn behaviour with no task: child links that open the panel stack directly, "Open and fix", the Close-all confirm, keyboard grab mode, Alt shortcuts, "Move to position…" | **R4.14** (open by path), **R4.15** (keyboard, row menu); "Move to position…" dropped (Umbraco has none) |
| BL-6 | Major | The Settings "tab" clashes with the element type's own tabs | Content \| Settings becomes the header view switch (like Content \| Info); the element's tabs sit below → **R4.10d**, **M4.2** |
| BL-7 | Major | **R4.10 (block settings) had no design and no tests** | Design below; split into **R4.10a–e** |
| BL-8 | Major | B3 notes contradict the code. Groups (element-type folders) and covers (`ContentType.MediaId`) already exist. The grid has no search. Panel size needs a separate catalogue panel and a size overload on `OpenSidePanel`. f10-b draws none of the new settings | **R4.3**, **R4.16**, **R4.10c**; f10-b v2 **M4.1** |
| BL-9 | Major | Min/max had no enforcement design. The settings model is in Components, Core only warns, and there's no field key for an error inside a nested list | **R4.7** (Core settings reader, save refusal, `ValidationFields.BlockPropertyValue`) |
| BL-10 | Major | The depth limit is invisible: Add always shows, `MaxDepth` is internal, and one message mixes both limits. The 5,000 cap is per page, so the list can't show it | **R4.13** (public `BlockLimits`, depth on the scope, separate messages) |
| BL-11 | Major | R4.11 ("past 20 levels") sat in the live P4 table without ⚑, so the phase's Definition of Done would demand it | Moved to Deferred |
| BL-12 | Major | ROADMAP's scope table still said SB11 build, SB12 build, SB13 defer, against Lee's decisions | One decision register (DOC-2) |
| BL-13 | Major | R4.6/R4.12 holes: where error marks live in the scope, Done vs a level with invalid children, removed-block drafts blocking a save, Save vs publish copy | **R4.6**, **R4.12** with the added rules and tests |
| BL-14…18 | Minor | Collapse state (session vs localStorage); Add at max (left out vs disabled); "Move it to another list" copy; "Add question" label without a setting; wrong label-fallback claim; no mobile past level 2; no focus rule after Back; Expand-all cost on 100+ blocks | Session only; Add left out; per-list `CreateLabel` (Umbraco) in **R4.10c**; **M4.5–M4.7**; lazy previews in **R4.5** |
| BL-19 | Minor | `BLOCKLIST-CURRENT.md` is mostly accurate; catalogue, per-type config and the depth decision lines were wrong | Corrected in this change |

**Block settings design (RV-3):**
- **Per list** (property settings JSON), as Umbraco: `Blocks: [{ ElementTypeId, SettingsElementTypeId? }]`,
  plus `MinBlocks`, `MaxBlocks`, `CreateLabel` and `Stylesheets`. The legacy `AllowedElementTypeIds` is still read.
  (`EditorSize` was dropped on 1 Dec: every panel has one width, L-6. The form is drawn as `f10-b`, M4.1.)
- **The list value** stores pairs, `[{ "contentId", "settingsId" }]` (Umbraco's layout shape). Plain `["id"]` is still
  read, and still written when no block in the list has settings.
- **The settings row** is an ordinary nested `Content` row with the same owner. The built-in
  `INestedContentReferenceProvider` returns both ids, so save, draft, delete, version, restore and copy follow with no
  tree changes.
- **Front end:** `GetBlockItems()` returns `BlockItem(Block, Settings)`. An opt-in `IContentBlockSettings` parameter
  serves block views and previews. This is a public API addition and goes in the release notes.
- No migrations.

### 3.3 Shell, content workspace, media, dashboards, sign-in, feedback (stage 1 and batch 3)

| ID | Sev | Finding | Fix → task |
|---|---|---|---|
| SC-1 | Blocker | **Search (Ctrl K) and Help drawn in every header**, desktop and mobile; neither is in the programme | Re-render every page with the approved header → **M0.1** |
| SC-2 | Blocker | **Info view (`04`) shows things that don't exist:** a page "Referenced by" (SB7, not in programme), "From the Article blueprint" (SB4), history badges "Created" and "Unpublished" (no such version status), change summaries and free-text notes (version comments are fixed strings) | Redraw from real version data; "Created … by" stays (SB9 approved) → **M3.1**, **R3.10** |
| SC-3 | Blocker | Info: a Template *link* (views are code), a header "Roll back…" with no behaviour, a redirect "…" with no actions | Template as a dropdown, no header Roll back (restore is per version), redirect menu = Edit, Delete → **M3.1**, **R3.10**, **R3.20** |
| SC-4 | Blocker | The content picker panel (`s05-c`) draws search and multi-choose; today one click adds one item | Kept (Umbraco 17's picker); new **R3.19** |
| SC-5 | Blocker | Data no query provides: media folder card counts ("18 files · Today"), "2 folders, 8 files", page thumbnails in Your activity, "Published, with changes" in Your activity | No folder counts; type icons; parent and status include → **M6.4**, **M8.5**, **R6.1**, **R8.2** |
| SC-6 | Blocker | Dead affordances: a "Del" shortcut on Move to recycle bin; Show password on the static sign-in page; "+ Create under" on every Structure row (Create only exists on folders) | No Del hint (**M0.4**); show-password script (**R8.4**); "+" only where Create would show (**R2.6**) |
| SC-7 | Major | Specs contradict: the Upload tab (kept vs removed); the unsaved-changes prompt copy and button colour; Unpublish drawn red; two validation summary strings | No Upload tab (drop zone + inline queue, Umbraco); the guide's prompt with a red Discard; Unpublish neutral; one summary string → **M3.2**, **M3.3**, **M6.4**, **R3.8**, **R6.2** |
| SC-8 | Major | Info drops today's editable fields: content view, URL, hide from navigation, internal redirect | Template dropdown + "Page" card → **R3.20** |
| SC-9 | Major | No "Published, with changes" state (a draft over a published page), which is when Clear changes appears | **R3.21**, **M3.2** |
| SC-10 | Major | The recycle-bin page has no route and no task since U5 | New screens C21/G08, **R3.22** |
| SC-11 | Major | The upload queue keeps rejected files with Remove; the code rejects at pick time | "These files weren't added" list → **R6.2**, **M6.4** |
| SC-12 | Major | New UI with no task: media filter and sort, list "Create article", users list filter and Edit role, Structure landing columns, the sign-in photo | Each added to **R6.1**, **R3.16**, **R7.6**, **R8.3**, **R8.4** |
| SC-13 | Major | R8.2 demands stat tiles and Continue editing; nothing draws them, and Umbraco has neither | Struck from R8.2 and guide §7.7 |
| SC-14 | Major | Links into sections the user can't open (Go to Structure, Edit role, type links) | Rendered as text without access → **R8.1** |
| SC-15 | Major | Missing states: workspace loading / not found / long name, inline error with Retry, media grid skeleton, busy Save, sign-in lockout, picked-item meta lines | **M3.2**, **M3.7**, **M6.4**, **M8.3** |
| SC-16…18 | Minor | Status drift; `02b` Scheduled state and "after 50" paging caption (it's 100); list paging text vs rows; dialog button bleed; empty-state title size; dark dialog seam; toast samples for behaviour that doesn't exist; mobile primary differs from desktop | **M0.4**, **M3.7**, **M6.4**; statuses fixed in this change |

### 3.4 Types and editor settings (batches 4, 6, 7 and s06)

The 17 settings forms match their `*Settings.razor` field for field. The pages around them draw several things the code
can't do.

| ID | Sev | Finding | Fix → task |
|---|---|---|---|
| TY-1 | Blocker | s06-b reorder draws a sort-number box on compositions (they have no sort order), a "Space lifts" hint (only Enter works) and tabs (reorder replaces them) | Redraw → **M5.1**, **R5.3** |
| TY-2 | Blocker | Data the code can't produce: types "Created … by" (types have `LastUpdatedById` only), "Journal shows 23 articles", a "Max 160 characters" summary (the code shows the pattern) | Redraw; "Last updated … by" stays → **M5.1**, **R5.1** |
| TY-3 | Blocker | t07-b "Preview" of a block label from a real block: no query finds one | Removed (Umbraco has none) → **M5.1** |
| TY-4 | Blocker | Picker "All groups" filter dropdown, an arrow-key hint, and search through descriptions: none exist or are planned | Grouped list + name search, as Umbraco → **M5.1**, **R5.4** |
| TY-5 | Major | t07-b omits Compositions, which element types have today | Redraw → **M5.1** |
| TY-6 | Major | **Aliases regenerate on every rename** (type and property); the "Unlock alias" button has nothing behind it; t03-c draws rules ChangeAlias lacks | Umbraco: alias follows the name until first save, then locks; Change alias carries values (**RB.2**) → **R5.1**, **R5.2**, **M5.6** |
| TY-7 | Major | Panel verbs ("Done", "Change alias", "Add tab", "Move") vs `AdminFooterActions` "Save" only; ChangeTab closes on pick with no footer | `SaveText` parameter and the t04-b footer → **R5.2** |
| TY-8 | Major | Nine editors have no settings, yet the row shows Settings, which opens "No settings available" | Hide the action (Umbraco) → **R5.2**, **M5.7** |
| TY-9 | Major | Batch CSS restyles the shared surface (stacked labels in panels, 390 view bar), which §6.14 forbids | Moved into `zauber-surface.css` as §6.14 rules → **M0.2** |
| TY-10 | Major | Picker groups are grab-bags, and docs disagree on the fallback (`Group`/"Other" vs `Category`/"Common") | Umbraco-style kind groups (RV-10) → **R5.14**, **M5.1** |
| TY-11 | Major | No warnings: deleting a property happens at once; deleting a type in use is refused only after a red confirm; the Is element type switch has no guard | **R5.16**, **R5.17**, **M5.3**, **M5.9** |
| TY-12 | Major | F12–F14 not drawn: new type with no tabs, copy, folder editor, move panel, export/import (no UI caller at all); R5.7 sized small | R5.7 split into **R5.7**, **R5.16**, **R5.18** → **M5.2–M5.4** |
| TY-13 | Major | No type-editor validation state: alias clashes, tab error counts | **R5.19**, **M5.5** |
| TY-14…17 | Minor | Copy differs from the resx without a flag (one changes a fact: "publish" vs "save"); a sample tab called "Settings" next to the Settings view; tall rows and a 2,900px RTE form; no mobile reorder or list Data tab | **R1.8** (fact-checked copy pass), **M5.1**, **M5.8** |

### 3.5 Users, roles, languages, settings, recycle bins (batch 5)

| ID | Sev | Finding | Fix → task |
|---|---|---|---|
| AD-1 | Blocker | **The Users tree draws users under each role**, "+ Create under" on roles and a "⋯" on Admin. The tree has no user nodes, there is no create-user feature, and Admin's menu is empty. s09-b draws it differently (and correctly) | Users sidebar as s09-b (Umbraco: no users in the tree) → **M2.5**, **R2.14** |
| AD-2 | Blocker | The sidebar header "⋯" and "+" in Users and Settings do nothing (no nav-group actions exist there) | Wire them: Create role; Create language; Create dictionary item → **R2.15** |
| AD-3 | Major | The bin page (p08-g/h/j, p08-d) has no route, component or task; Name sort is impossible (the bin query is fixed to date); "Was in" needs ancestor names | **R3.22**: routes under each section, plugin row menus kept via `ITreeContextMenu`, old bin trees `[Obsolete]`, date sort only |
| AD-4 | Major | The read-only binned item loses the view bar and Actions it has today | Redraw p08-a/p08-f → **M3.8** |
| AD-5 | Major | The delete-language confirm is drawn on a language the code refuses to delete (used by pages), and on the default | Hide Delete on the default; draw the refusal → **R7.2**, **M7.4** |
| AD-6 | Major | Dictionary placeholder promises a fallback language; a missing text is empty | Honest copy → **M7.4**, **R7.3** |
| AD-7 | Major | Users list search says "username or email" but matches username only; the list loads at most 200 users and pages them in the browser | Server paging; search by username or email (tiny Core change) → **R7.6** |
| AD-8 | Major | Header drift: "⋯" instead of "Actions ▾"; "Add tab" in the header instead of the tab row | Redraw → **M7.2** |
| AD-9 | Major | Role section icons: `ISection` has no icon, and hard-coding ours would favour built-ins over plugins | Icons dropped → **M7.3**, guide §7.10 |
| AD-10 | Major | "Ctrl S to save" drawn on every footer; R3.7 covered content only | R3.7 widened to the shared footer |
| AD-11…17 | Minor | Role editor with no tabs; Global settings details (Site name not required, list placeholders, +/− style, IP allow-list self-lockout); bin sample data contradicts itself; bin labels differ between content and media; audit log can't filter by user and pages 25, not 10; unflagged copy; seeded role names; admin language picker on members | **M7.7**, **M7.10**, **R7.1**, **M3.8**, **R3.22**, **R7.4**, **M7.8**, **R1.8**, **R7.7** |

### 3.6 Docs and organisation

| ID | Sev | Finding | Fix (done in this change unless a task is named) |
|---|---|---|---|
| DOC-1 | Major | The phase plan lived in three places (PLAN §3, guide §13, ROADMAP) and had drifted. Examples: guide §13 planned whole-tree validation against B5, sized P4 for the deferred SB12, and left out R5.11 | ROADMAP is the one plan; guide §13 and §16 are pointers; PLAN.md moved to `history/` |
| DOC-2 | Blocker | ROADMAP's scope table contradicted Lee's decisions (SB11–SB13). Decision IDs collided (B1–B11 vs SB1–SB22; batch-5 C1–C7 and D1–D2 vs screen IDs; batch-6 R1/R2 vs task IDs) | One decision register with aliases; batch-5 flags are now `B5-C1…`, `B5-D1…` |
| DOC-3 | Major | 16 ROADMAP rows said "Mock-up pending" for drawn screens; 24 used statuses outside the file's own list; nothing told "drawn" apart from "approved" | New status vocabulary in ROADMAP and SCREENS |
| DOC-4 | Major | Superseded pages (5), deferred (4), parked (1) and same-named "before" copies (8) sat beside current pages; R5.2 cited a superseded page | Moved to `*-superseded/`, `*-deferred/`, `png-before/` |
| DOC-5 | Major | Contradictions: block footer Save vs Done; Upload tab; bin as tree state 13; `Group`/"Other" vs `Category`/"Common"; six type roles in the guide vs seven in the tokens; SCREENS D16 "not started" while f10-b draws it | Fixed in the guide, ROADMAP and SCREENS |
| DOC-6 | Major | A06 and C03 are light-only, so R3.5 and R3.8 could never reach Ready under "light and dark" | **M3.2** |
| DOC-7 | Major | Project docs the redesign makes wrong, with no task to update them: AGENTS.md (Material theme, Tailwind, type roles), `Docs/AdminUI.md` Styling and Typography, `Docs/Roadmap.md` D360–D366/D392/D400, `TypographyGuardTests`, WCAG 2.1 (D150) | Named in **R1.1**, **R1.3**, **R1.6**, **R4.4**, **R9.1** |
| DOC-8 | Major | The mock-up build scripts and token build are outside the repo (and `tokens.md` called the script the source of truth), so no agent can redraw | **M0.3**; `tokens.json` is the source of truth |
| DOC-9 | Minor | R0.3's new shrinking allow-list guard conflicted with D406 (no known offenders) and the guide's "extend the existing guard" | RV-12; **R0.3**, **R1.7** |
| DOC-10 | Minor | Internal names: "via Jarvis, verified by DM" on 49 lines; "Morpheus" and a machine path | Credits now read "Lee, date"; glossary in README |
| DOC-11 | Minor | Hygiene: `.playwright-mcp/` (504 untracked files, 5.3 MB of browser-tool output from 28–29 Nov) isn't ignored. Docs/ui-ux is 118 MiB tracked (73 MiB of @2x PNGs), and 19 local commits are unpushed | `.gitignore` entry added (folder left for Lee to delete). OL-3, decided by Lee: @2x renders were dropped from the unpushed commits and are gitignored |
| DOC-12 | Minor | Reading cost: the guide plus ROADMAP was about 55k tokens before an agent starts | Guide §13, §16 and §18 cut to pointers; superseded docs moved out |

## 4. Mock-ups still needed

Every redraw and new drawing above is a design task (`M…`) in `ROADMAP.md`, in the phase it gates. A build task stays
*Blocked: mock-up* until its M-tasks are drawn **and** Lee has approved them. On 1 Dec Lee pre-approved every mock-up
(L-8); each M-task's row in `ROADMAP.md` lists the pages drawn for it.

## 5. Open for Lee

| ID | Question |
|---|---|
| OL-1 | **Settled (L-8, Lee 1 Dec):** the build starts once the design track is finished; P0 and PB first |
| OL-2 | **Settled (L-8, Lee 1 Dec):** batches 2–7 are approved once their M-task redraws are done |
| OL-3 | **Decided (Lee, 30 Nov):** @2x renders dropped from the unpushed commits and gitignored; re-rendered on demand |
| OL-4 | **Decided (Lee, 30 Nov):** sign-off per phase |
| OL-5 | Overturn any review decision (the `RV-` rows) in the ROADMAP register |
