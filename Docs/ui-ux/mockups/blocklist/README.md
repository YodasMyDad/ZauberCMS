# Block list editor (design batch 2)

> **Status (30 Nov 2026 review):** what must be redrawn before a build, and why, is in [REVIEW.md](../../REVIEW.md) and the M-tasks in [ROADMAP.md](../../ROADMAP.md). Superseded and deferred pages are in the `*-superseded/` and `*-deferred/` folders.

Design Manager, 30 Nov 2026. **Specs only**: nothing here is built, uploaded, pushed or posted. SCREENS.md rows D01–D15 (D16 list settings is P5, not started).
Built on the Stage 1 tokens (`../../tokens/overrides.css`) and the free Radzen.Blazor 13.4.0 Standard theme, on top of today's block list (`../../BLOCKLIST-CURRENT.md`). Benchmarked live on Umbraco 17.8.2.

**Recommendation: edit every block in a side panel, stacked; never inline.** Reasons, stack rules and trade-offs: `png/bl-00-overview-light@1x.png` and `FLAGS.md` §1.

**No dead UI.** Every control drawn is one we'd build. A magenta **B#** pill marks a control that needs new backend. The pill is an annotation and never ships. The full list is in `FLAGS.md` §2.

**Lee's calls (30 Nov 16:43), drawn in this pass:**
- **B1 clipboard: DEFERRED.**
  - Copy, Clipboard and Paste are left out of every main state.
  - The clipboard versions are kept only as labelled deferred variants (`bl-01x`, `bl-02x`, `bl-06-clipboard-paste-deferred`, `bl-09x`), each with a yellow DEFERRED VARIANT note. Since the 30 Nov review they live in `html-deferred/` and `png-deferred/`.
  - From now on, every main state leaves Copy, Clipboard and Paste out.
- **B2 block settings: approved (P4).** Settings are stored as a separate row per block. The pill shows "B2 ✓".
- **B3 catalogue groups and covers: approved.** The per-type panel size is dropped: every panel has one width, min(1200px, window − 64px) (Lee, 1 Dec 2026).
- **B4 min/max and enforced allowed types: approved** (enforced on save).
- **B5 validation bubbling: phased.**
  - Bubbling for blocks opened in this session ships first (P4).
  - Validation of the whole tree, including blocks never opened, comes later.
- **Depth stays at 20.**
- **B6 block grid: out.** Not drawn.
- **Back with errors keeps the changes, as drawn.** This is P4 backend work.
- **Footer button:** block panels use **Done**. Only the page workspace has Save.
- **Mobile row menu:** the ⋮ menu is now drawn open at 390 (`bl-12`): Settings, Move up, Move down, Move to position…, Delete. There is no Copy.

## Read in this order
1. `png/bl-00-overview-light@1x.png`: recommendation, how it behaves (catalogue, stacking, reorder, clipboard, collapse, labels, settings, validation, limits, empty, a11y) and the scope legend.
2. `png/bl-00b-block-states-{light,dark}`: 16 row and list states (default, hover with insert point, focus, expanded preview, container, unpublished, error inside, no label, read-only, keyboard lifted, row menu, delete confirm, list full, depth limit 20, type not allowed, loading).
3. The screens below, each light and dark, @1x and @2x.
4. `FLAGS.md`: recommendation, backend scope, Radzen flags, weak spots, Dev decisions. The Radzen part is also in `../../RADZEN-FLAGS.md` (flags 13–19).
5. `reference/board.png`: Umbraco 17 block list and block grid, 12 LIVE captures (`reference/SOURCES.md`).

All 33 HTML files (`html/<name>.html` and `png/<name>@1x.png`, so 33 PNGs; @2x on demand). The 8 HTML files and 8 PNGs of the four deferred variants are in `html-deferred/` and `png-deferred/`:

| Page | Themes | Shows |
|---|---|---|
| `bl-00-overview` | light | Recommendation, behaviour, scope legend (approved ✓, B1 deferred, depth 20, grid out). Full page |
| `bl-00b-block-states` | light, dark | 16 row and list states. Full page |
| `bl-01-list` | light, dark | **Main.** Block list in the workspace: compact rows, FAQ section expanded, hover actions (Edit, Settings B2 ✓, ⋮), insert point, "6 of 8 blocks". No Copy |
| `bl-01x-list-deferred-clipboard` (deferred, `html-deferred/`) | light, dark | DEFERRED variant of bl-01 with the B1 Copy icon |
| `bl-02-catalogue` | light, dark | **Main.** Catalogue: search, groups (B3 ✓), schematic previews, a disabled type with its reason. No Clipboard tab |
| `bl-02x-catalogue-deferred-clipboard` (deferred, `html-deferred/`) | light, dark | DEFERRED variant of bl-02 with the Create new / Clipboard tabs |
| `bl-03-edit-panel` | light, dark | Level 1 side panel: breadcrumb, Content / Settings (B2 ✓) tabs, nested list, footer (Published, Cancel, Done) |
| `bl-04-nested-level2` | light, dark | Level 2 stacked over level 1: peek strip, breadcrumb, level chip, "2 of 3 links" (B4 ✓) |
| `bl-05-nested-level4-stacked` | light, dark | Level 4: three peeks, folded breadcrumb, Settings tab |
| `bl-06-clipboard-paste-deferred` (deferred, `html-deferred/`) | light, dark | DEFERRED variant only. The catalogue Clipboard tab (B1). There is no main state |
| `bl-07-validation-bubbled` | light, dark | Error at level 3 bubbled to the row, list, tab badge, summary and save bar (opened blocks, P4) |
| `bl-08-drag` | light, dark | Drag in progress with drop slot and ghost; keyboard-route callout |
| `bl-09-empty` | light, dark | **Main.** Empty list on a new page: explanation, Add block, "needs at least 1" (B4 ✓). No Paste |
| `bl-09x-empty-deferred-clipboard` (deferred, `html-deferred/`) | light, dark | DEFERRED variant of bl-09 with Paste (B1) |
| `bl-10-mobile-390-list` | light, dark | 390: rows with 44px handle and ⋮; tap the row to edit |
| `bl-11-mobile-390-panel` | light, dark | 390: level 2 as a full-screen sheet |
| `bl-12-mobile-390-row-menu` | light, dark | 390: the ⋮ menu open as a bottom sheet: Settings (B2 ✓), Move up, Move down, Move to position…, Delete. No Copy |

## One editor surface (30 Nov, 17:13)
The workspace and the panels already matched 03 visually. To stop drift, the panel tab bar now uses the shared `.zauber-ws-tabs` class: the old `.zp-tabs` rules are deleted, and the inset is set in `../css/zauber-surface.css`. Every page links that file.

## QA (30 Nov, re-run 17:38 on all 33 pages)
- **Contrast:** automatic scan of every page, light and dark (computed text colour against the nearest opaque background, AA thresholds): 0 failures. White on the B# magenta #A21CAF = 6.32:1. Deferred note: #3D3300 on #FFF7D6.
- **Tap targets:** an automated tap-target check at 390 and 375 on the three mobile pages, light and dark: every visible target ≥ 44px. The logo was listed at 44×44, but that was a rounding: it measured 43.56×44 (under 44px). It is now fixed in `../css/zauber-components.css` (`min-width: 44px` at ≤768px) and measures 44×44. The mobile @2x PNGs were re-rendered. No horizontal scroll.
- **HTML:** all 33 pages parse with balanced tags.
- **By eye:** checked bl-01, bl-02, bl-09x and bl-12 after the 16:43 changes, and every page after the surface change.

## Self-critique
- Fixed in QA: mobile rows lost their labels to the action icons (an inline style beat the touch rule); summaries were cut without an ellipsis; the empty state showed an error border before any save; the catalogue showed a level chip; level 1 had a back arrow it can't use; mobile handles, child links and breadcrumb links were under 44px.
- Still weak: see `FLAGS.md` §4 (mobile truncation, peeks capped at 3, empty-label fallback, no drag reference, generic catalogue schematics).

## Files
| Path | What it is |
|---|---|
| `html/*.html` | 25 HTML files of the main states; open directly (they use `../../vendor` and `../css`) |
| `png/*@1x.png` | 25 renders (@2x made on demand, not committed) (desktop 1440×900, mobile 390×844, `bl-00*` full page) |
| `html-deferred/`, `png-deferred/` | The four B1 clipboard variants: 8 HTML files, 16 renders (deferred, not built) |
| `css/zauber-blocks.css` | Block list, side panel shell (`.zp*`), catalogue, clipboard and scope-marker styles |
| `assets/*.jpg` | Studio and model photos for the gallery preview, generated with gptimg (2 calls, $0.0685 total); the terrace photo is from Stage 1 |
| `reference/` | Umbraco 17 sub-board, sources and the 12 raw captures |

Render with `../src/render.py` (`../src/README.md`). The original build, QA and capture scripts are not in the repo.

Sample content: Fenwick & Hale's page "Visiting the studio" (Hero, Text, Tabs, FAQ section › FAQ item › Link card, Image gallery, Call to action).
