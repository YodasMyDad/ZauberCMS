# ZauberCMS admin redesign: plan for Lee

> **Superseded (30 Nov 2026).** Kept for history. The live plan is [ROADMAP.md](../ROADMAP.md); the review is [REVIEW.md](../REVIEW.md).

30 Nov 2026. Covers the admin/backoffice only. It's based on `AUDIT.md` (same folder), which audited commit `fee5f1f0` on `rework-2026`.
**Your decisions (15:40):**
- Build on `rework-2026`.
- Use a free Radzen base theme with our own tokens and styling. No paid premium theme.
- Property groups are visual only, with no data-model change.
- Stay on Radzen.
Companion docs (in the repo at `Docs/ui-ux/`):
- `UI-UX-GUIDE.md`: the detailed rules any agent follows.
- `ROADMAP.md`: every task, by phase, with its status.
- `SCREENS.md`: every screen and state.
- `BLOCKLIST-CURRENT.md`: how the block list works today.

**Hard rules (your 16:04 and 16:09 instructions):**
1. **No dead or placeholder UI ships.** Every control is fully wired to working functionality and tested end to end. A control whose feature isn't built yet is left out. It's never stubbed or disabled for show.
2. **No screen is built without an approved mock-up.**

## 1. What's wrong
1. **It looks like stock Radzen Material from 2018.** It has UPPERCASE buttons, Google purple with a pink secondary colour, Material shadows and no brand.
2. **There's no design system.** Only type has tokens. Spacing comes from three systems at once, with 215 inline styles and 156 Tailwind utilities.
3. **The shell is weak.** The header is a coloured slab. Section tabs are buttons rather than links. There's no search or help, and the sidebar has no structure.
4. **Tree actions are hidden.** Create, Move and Delete need a right-click or the Menu key. There's no "…" or "+" on hover.
5. **The editor doesn't read as a workspace.** Problems:
   - The header sits inside the page.
   - Properties have no grouping.
   - The Info view is an editable form, not a summary with history.
   - The footer is squeezed into the card and has no "Save and preview".
6. **Dashboards and media are bare.** Dashboards are two data grids side by side. Media is a table with tiny thumbnails, and Upload is on a separate tab.
7. **Shared patterns are missing.**
   - There are no empty states and no loading skeletons.
   - Two different dialog systems are in use.
   - The layout barely adapts to smaller screens.
8. **Accessibility gaps.** There are no page landmarks and no skip link, which is a WCAG failure. Small targets and focus hidden under the sticky bars are also risks.

**Why the last pass failed.** It was a font-consistency clean-up, and its own brief said "visual change only". It set rules and a test that bans bad markup. Nobody designed a screen, chose a look or reviewed before/after screenshots, so the result is the same stock look applied consistently.

## 2. Target design
- **Character:** calm, editorial and precise. Neutral surfaces with one confident accent, and sentence-case labels. Surfaces are flat, with subtle depth only on overlays. Spacing is tight but generous. The benchmark is Umbraco 17, finished to a top London studio standard.
- **Base theme: Radzen *Standard*** (free, MIT), not *Software*. Reasons:
  - Standard is Radzen's most fully specified free theme: about 600 lines of component defaults, against about 110 for Software, which is mainly a teal palette layer.
  - It's already flat, with no button shadows and no uppercase.
  - It has neutral table headers and ships WCAG and dark variants.
  - We replace its colours and font with our own tokens anyway, so the theme that gives the cleanest, most complete base wins.
- **Key patterns:**
  - **Header:** dark neutral. Section tabs are real links with an accent underline. Search (Ctrl+K), help and the user menu sit on the right.
  - **Sidebar:** a tree on its own surface, with a "…" and "+" on hover or focus, and clear marks for selected, unpublished and binned items.
  - **Workspace:** a header band with back, icon, a large name, the views as tabs and Actions. Below it are the content-type tabs, then properties shown as visual group cards in two columns. A full-width sticky footer holds Save and preview, Save and **Save and publish ▾**.
  - **Side panels:** one shell in four sizes, stacked.
  - **Lists:** one shared style with hover, row actions, empty and loading states, and bulk select. Media gets a thumbnail grid with drag-and-drop upload.
  - **Dashboards:** card-based, with welcome, continue editing and recent activity.
- Screens: see Design Manager stage 1 in `Docs/ui-ux/mockups/`. The full screen list is `SCREENS.md`: 127 screens and states, from the shell to content/element types, data types, users, roles, languages, logs and the recycle bins.

**Design stage 1 (Design Manager, 30 Nov 15:55, QA'd):** `Docs/ui-ux/` (README.md indexes it). Includes: one-page direction (DIRECTION.png/pdf), a reference board of 10 live Umbraco 17.8.2 captures, a token sheet in light and dark (Radzen Standard 13.4.0 + `zauber-theme.css`: 228 `--rz-*` variables + a 118-line selector layer, no `!important`), a WCAG 2.2 AA contrast table (104 pairs, 0 fails), the shell and tree (14 states), the content workspace (with validation), the Info view, and the 390 px mobile shell. Radzen flags are in RADZEN-FLAGS.md.
Build notes, decided by Development: tree row actions go in the RadzenTreeLevel template (keyboard route: Shift+F10 or the Menu key); add the one-line dark-mode glue; sidebar 296 px, resizable 240–480 px, with tooltips on truncated names; restyle the HtmlEditor toolbar in P3; the split-button menu gets a browser check, falling back to a button plus ContextMenuService; context-menu items show only actions ZauberCMS actually has (the mock-ups show Umbraco's full set). Screens 5–12 follow once the plan is approved.

## 3. Phases (full task list in `ROADMAP.md`)
Re-phased so the block list and the type editors each have their own home. Each phase includes the backend work its controls need. "Done" always means: the end-to-end tests named in `ROADMAP.md` pass on the scratch DB, axe is clean, snapshots are reviewed, a fresh doublecheck has run, and before/after pairs are ready for you.

| Phase | Contents (UI + backend) | Size | Done when | Design screens needed |
| --- | --- | --- | --- | --- |
| **P0 Baseline** | Playwright .NET project, scratch DB with sample data, "before" set, axe and keyboard baseline, guard baseline | small | The suite runs green against today's UI | none |
| **P1 Foundation** | Radzen Standard + `zauber-theme.css` tokens, Inter, button vocabulary, forms, Tailwind and inline styles out of the admin, guard extended. *Backend:* theme cookie mapping | large | Guard at zero; all screens re-snapped; contrast AA in both themes | Token sheet ✔ |
| **P2 Shell, nav, tree, search** | Header with link tabs, landmarks, skip link, sidebar rail and resize, mobile drawer, 13 tree states, "…" and "+" actions (real ones only), account menu. *Backend:* tree Publish/Unpublish menus, unsaved dot, bin counts; **search (Ctrl+K)** if you approve it | large (+medium for search) | Every tree action runs from the keyboard; header and tree match the mock-ups | Shell and tree ✔; other section trees, account menu, search |
| **P3 Content workspace** | Header band, visual-only group cards, full-width footer, Ctrl+S, validation, unsaved prompt, Info view (links, history from versions, general box), one side-panel shell, toasts, skeletons and empty/error states, every property editor, the content flows (create, copy, move, sort, public access, hostnames, recycle bin). *Backend:* per-page redirects query; **preview on site**, **publish with descendants** and **"created by"** if approved | huge (+medium for each of preview and publish-with-descendants) | Save, publish, unpublish, clear, Ctrl+S and every editor save and reload end to end | Content ✔, validation ✔, Info ✔; side panel, prompts, flows, editors |
| **P4 Block list editor** | Compact block rows, insert points, drag indicators, catalogue panel, stacked panels with a breadcrumb, nesting, collapse/expand. *Backend:* **validation bubbling** for opened blocks (client-side), min/max and allowed types enforced on save, **block settings** (a separate Content row per block: data-model change), catalogue groups, cover images and panel size per block type. Copy/paste is **deferred** (Lee, 30 Nov) | large (+large for block settings) | A page with blocks 3 levels deep is built, edited, reordered, validated and saved end to end; an error in an opened nested block bubbles up and the summary opens it | Block list set (Design Manager drawing now) |
| **P5 Structure (types)** | Content/element type and composition editors on the workspace pattern: Design/Structure/Templates/Settings views, tabs and properties, reorder, property editor picker, property settings and the 17 editor settings forms, allowed children, compositions, create/copy/move/export | large | A new type is built, used in content and changed, end to end | Type editor set |
| **P6 Media** | Grid view, page-wide drop upload, media workspace with usage, create/move/bin. *Backend:* **bulk actions** if approved | medium (+small) | A drop upload, edit and move work end to end | Media folder, item |
| **P7 Settings and users** | Global settings, languages, dictionary, audit log, SEO tools, users, user editor, roles with section access | large | Each screen saves and reloads end to end | Settings, users, roles |
| **P8 Dashboards and system** | Dashboards (continue editing, activity, stat tiles), empty states everywhere, sign-in and account pages, installer, 404/403/error states. *Backend:* "my drafts" and count queries | medium | Every empty list offers a working action; sign-in works | Dashboards, sign-in, errors |
| **P9 Polish** | WCAG 2.2 AA sweep, reduced motion, dark pass, wording, final before/after for you | medium | Zero axe failures; all keyboard journeys pass; your sign-off | none new |

**Deferred (after P9, not scheduled; Lee, 30 Nov 16:43; see `ROADMAP.md` Deferred):** block copy/paste and clipboard (B1), whole-tree server validation of blocks (B5 server side) and the block grid (B6). **Hard rule:** no Copy icon, Clipboard tab or Paste button is built until Lee approves B1 (no dead UI).

**Block list editor (its own phase, P4).** Today it's solid underneath:
- one-transaction saves;
- nesting to **20 levels**;
- drag and keyboard reorder;
- side-panel editing, stacked per level, with Cancel that rolls back.

It's weak on the surface: always-full previews, no collapse, no copy/paste, no settings per block, no min/max, and **errors in nested blocks don't bubble up**. The UI follows Design Manager's block-list mock-ups in `Docs/ui-ux/mockups/` once they're approved. Details are in `BLOCKLIST-CURRENT.md` and the guide.

**Feature inventory:** 79 controls from the mock-ups and specs were checked against the code.
- **41 work fully today**, so they need UI only.
- **20 work partly**, so they need small backend pieces, which are included in the phases.
- **18 don't exist.**

Missing features are left out of the UI unless you approve them. The full list with file evidence is in the guide.

**Significant new backend (your scope calls; sizes and our recommendations; full table in `ROADMAP.md`):**

| Feature | Size | We recommend |
|---|---|---|
| Preview on site | medium | Build (P3) |
| Publish with descendants | medium | Build (P3) or defer |
| Global search (Ctrl+K) | medium | Build (P2) |
| Block validation bubbling | medium | **Lee, 30 Nov:** opened blocks only in P4 (client-side); whole-tree server validation deferred |
| Block copy/paste and clipboard | medium | **Lee, 30 Nov:** deferred (not in P4); no Copy, Clipboard or Paste UI until approved |
| Block min/max, hard allowed types | small | **Lee, 30 Nov:** yes (P4), enforced on save |
| Bulk actions (media, lists) | small | Build (P6) |
| "Created by" on pages | small | Build if you want it |
| Scheduled publishing | large | Defer |
| Block settings (per-block layout element) | large | **Lee, 30 Nov:** yes (P4); a separate Content row per block (data-model change) |
| Per-page action history; page "Referenced by" | medium each | Defer |
| Invite user; system log viewer | small–medium; medium | Defer |
| Media types; member types / Members section | large each | Defer; drop |
| Data types; granular permissions | huge each | Defer / drop |
| Blueprints; template editor | large; n/a | Drop |
| Block depth past 20 levels | small–medium | **Lee, 30 Nov:** keep 20 |

## 4. Radzen limits and workarounds
- **Tree:** no built-in row actions, and its focus is lost after a redraw (known bug ZA-472). We'll add the action buttons in the row template and keep our own keyboard script. Replacing the tree is a last resort only.
- **Premium themes are paid and not in the NuGet package.** That's covered by your decision: Standard plus our tokens.
- **Stacked side panels aren't native to Radzen.** We'll keep the existing modal stack for side panels inside one styled shell, and use Radzen dialogs only for confirms.
- **Some overrides are fragile.** We'll use Radzen's per-component CSS variables first and keep any remaining overrides in one file. Snapshots catch drift when Radzen is upgraded.
- **Layout parts render plain `<div>`s.** We'll add page roles through attributes, and handle breakpoints with our own CSS.
- **Footer publish menu and media grid view:** we'll check how the menu opens at the bottom of the screen and fall back to our existing Actions menu pattern if needed. The media grid view is built from Radzen's DataList.

## 5. Local testing
- **Scratch database only:** a copy of `app.db` with seeded sample data. The working copy is never used.
- **Visual snapshots:** Playwright (.NET) at 390, 1280, 1440 and 1920 wide, light and dark, about 25 screens, with dates and avatars masked.
- **Accessibility:** axe (Deque.AxeCore.Playwright) to WCAG 2.2 AA on every screen and on open menus, panels and dialogs.
- **Keyboard journeys:** keyboard-only Playwright scripts that check focus is visible and focus order is right.
- **Component tests:** bUnit tests for the new shared components. The existing tests are kept.
- **Design-system guard:** fails on inline styles, Tailwind in the admin, off-system button styles or untokenised colours and spacing.
- **Before/after pairs:** a side-by-side screenshot pair for each changed screen, saved each phase for you to review.

## 6. How it will be built
- **Who and where:** Developer on Morpheus, `C:\Projects\ZauberCMS`, branch `rework-2026`.
- **Commits:** small, one per logical step, following the repo's own rules. Notably, `app.db` is never committed and `main-static` is never pushed or merged.
- **Model:** the best available coding model on high reasoning, confirmed with you before coding starts.
- **Order:** Design Manager mock-ups for a phase are approved before that phase's build starts. Agents keep `ROADMAP.md` statuses and the guide's Progress log up to date.
- **Review:** each phase ends with a fresh, independent doublecheck review and the full test suite plus the checks above, all green.
- **Push:** no push or merge without your OK.
- **How you approve:**
  - **Option A (recommended):** you approve each phase's result (before/after pairs and the test report) before the next phase starts. It's slower, but it catches direction problems early.
  - **Option B:** you approve the whole plan once, and the phases run back to back. You review at the end of P3, at the end of P4 and at the end of the project.

## 7. Decisions still needed
1. Option A or Option B in §6.
2. The scope calls in the table in §3. "Go with your recommendations" is a fine answer.

(Font: settled as Inter, from Radzen's own fonts folder, in Design stage 1.)
