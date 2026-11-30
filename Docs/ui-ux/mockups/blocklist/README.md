# Block list editor (design batch 2)

Design Manager, 30 Nov 2026. **Specs only**: nothing here is built, uploaded, pushed or posted. SCREENS.md rows D01–D15 (D16 list settings is P5, not started).
Built on the Stage 1 tokens (`../../tokens/overrides.css`) and the free Radzen.Blazor 13.4.0 Standard theme, on top of today's block list (`../../BLOCKLIST-CURRENT.md`). Benchmarked live on Umbraco 17.8.2.

**Recommendation: edit every block in a side panel, stacked; never inline.** Reasons, stack rules and trade-offs: `png/bl-00-overview-light@1x.png` and `FLAGS.md` §1.

**No dead UI.** Every control drawn is one we'd build. A magenta **B#** pill marks a control that needs significant new backend; it's drawn so Lee can decide and isn't built until he approves it. The list is in `FLAGS.md` §2 (B1 clipboard, B2 block settings, B3 catalogue groups, B4 min/max and allowed types, B5 server-side validation bubbling, B6 block grid, not drawn). The pill is an annotation and never ships.

## Read in this order
1. `png/bl-00-overview-light@1x.png`: recommendation, how it behaves (catalogue, stacking, reorder, clipboard, collapse, labels, settings, validation, limits, empty, a11y) and the scope legend.
2. `png/bl-00b-block-states-{light,dark}`: 16 row and list states (default, hover with insert point, focus, expanded preview, container, unpublished, error inside, no label, read-only, keyboard lifted, row menu, delete confirm, list full, depth limit 20, type not allowed, loading).
3. The 11 screens below, each light and dark, @1x and @2x.
4. `FLAGS.md`: recommendation, backend scope, Radzen flags, weak spots, Dev decisions. The Radzen part is also in `../../RADZEN-FLAGS.md` (flags 13–19).
5. `reference/board.png`: Umbraco 17 block list and block grid, 12 LIVE captures (`reference/SOURCES.md`).

| File (`png/…-{light,dark}@{1x,2x}.png`) | Shows |
|---|---|
| `bl-01-list` | Block list in the workspace: compact rows, FAQ section expanded to its nested summary, hover actions, insert point, "6 of 8 blocks" |
| `bl-02-catalogue` | Catalogue open (panel M): search, groups (B3), schematic previews, a disabled type with its reason, keyboard hint |
| `bl-03-edit-panel` | Level 1 side panel: breadcrumb, Content / Settings (B2) tabs, nested list inside, footer (Published, Cancel, Done) |
| `bl-04-nested-level2` | Level 2 stacked over level 1: peek strip, breadcrumb, level chip, "2 of 3 links" (B4) |
| `bl-05-nested-level4-stacked` | Level 4: three peeks, breadcrumb folded with "…", Settings tab |
| `bl-06-clipboard-paste` | Catalogue Clipboard tab (B1): blocks with their nested content, source and time, one not allowed here |
| `bl-07-validation-bubbled` | Error at level 3 bubbled to the row, list, tab badge, error summary with the full path, and the save bar |
| `bl-08-drag` | Drag in progress with drop slot and ghost; callout for the keyboard route |
| `bl-09-empty` | Empty list on a new page: explanation, Add block, Paste (B1), "needs at least 1" (B4) |
| `bl-10-mobile-390-list` | 390: rows with 44px handle and ⋮; tap the row to edit |
| `bl-11-mobile-390-panel` | 390: level 2 as a full-screen sheet |

## QA (30 Nov)
- **Contrast:** automatic scan of every page, light and dark (computed text colour against the nearest opaque background, AA thresholds): 0 failures. New pair: white on the B# magenta #A21CAF = 6.32:1. The yellow spec callout is #3D3300 on #FFF7D6.
- **Tap targets:** `src/qa.py` at 390 and 375 on both mobile pages, light and dark: every visible target ≥ 44px, no horizontal scroll. Desktop targets meet WCAG 2.2 SC 2.5.8 (24px minimum).
- **HTML:** all 25 pages parse with balanced tags.
- **By eye:** every PNG checked; fixes made in this pass are in the self-critique below.

## Self-critique
- Fixed in QA: mobile rows lost their labels to the action icons (an inline style beat the touch rule); summaries were cut without an ellipsis; the empty state showed an error border before any save; the catalogue showed a level chip; level 1 had a back arrow it can't use; mobile handles, child links and breadcrumb links were under 44px.
- Still weak: see `FLAGS.md` §4 (mobile truncation, mobile ⋮ menu not drawn open, peeks capped at 3, empty-label fallback, no drag reference, generic catalogue schematics).

## Files
| Path | What it is |
|---|---|
| `html/*.html` | 25 pages; open directly (they use `../../vendor` and `../css`) |
| `png/*@1x.png`, `*@2x.png` | Renders (desktop 1440×900, mobile 390×844, `bl-00*` full page) |
| `css/zauber-blocks.css` | Block list, side panel shell (`.zp*`), catalogue, clipboard and scope-marker styles |
| `src/bl.py` | Builds every page (`python3 src/bl.py`); `src/bl_sheets.py` adds the overview and states sheet |
| `src/render.py` | PNG renders (`../_work/venv/bin/python src/render.py [prefix]`) |
| `src/qa.py` | Tap targets, contrast scan, tag balance |
| `assets/*.jpg` | Studio and model photos for the gallery preview, generated with gptimg (2 calls, $0.0685 total, `assets/cost-log.jsonl`); the terrace photo is from Stage 1 |
| `reference/` | Umbraco 17 sub-board, sources and the 12 raw captures |
| `_work/` | Capture scripts for the reference (Playwright). Not a deliverable |

Sample content: Fenwick & Hale's page "Visiting the studio" (Hero, Text, Tabs, FAQ section › FAQ item › Link card, Image gallery, Call to action).
