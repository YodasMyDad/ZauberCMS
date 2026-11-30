# ZauberCMS backoffice redesign: design index

Design Manager, 30 Nov 2026. **Specs only**: nothing here is built, uploaded, pushed or posted. Target branch for the build: `rework-2026`.
Base: **Radzen.Blazor 13.4.0, free Standard theme** (unchanged) + ZauberCMS tokens. **No premium theme is needed.** Stage 1 approved by Lee (30 Nov 16:02). **Every admin screen and state gets a mock-up before it's built**: the master work list, with status, is `SCREENS.md`.

## One editor surface (30 Nov, 17:13)
Every batch builds its workspace with one shared surface builder (kept in Design Manager's working folder, not in the repo) and styles it only with `mockups/css/zauber-surface.css`. That covers the header, the tab bar, the canvas, the group cards, the property rows and the footer. The rule is `UI-UX-GUIDE.md` hard rule 9 and §6.14.

## Batches
| Batch | Folder | Status |
|---|---|---|
| Stage 1: direction, tokens, shell, tree, workspace | this folder (`DIRECTION.md`, `mockups/`, `tokens/`, `reference/`) | Approved 16:02. Context and publish menus since updated to the Dev Manager's calls (only actions ZauberCMS has) |
| 2: Block list editor, nested to any depth | `mockups/blocklist/` (start at `mockups/blocklist/README.md`) | Drawn and QA'd 30 Nov; with Lee for review |
| 3: Stage 1 screens 5–12 (side panels, type editor, media folder, dashboards, list views, empty states, settings and sign-in, feedback states) | `mockups/screens-05-12/` (start at `mockups/screens-05-12/README.md`) | Drawn and QA'd 30 Nov; with Lee for review. Backend scope B7 (bulk) |
| 4: Content types, element types and compositions | `mockups/types/` (start at `mockups/types/README.md`) | Drawn and QA'd 30 Nov; ready for review. Lee (Lee, 30 Nov, via Jarvis, verified by DM): B8 and B10 yes, B9 dropped, T1 yes for the Structure tab; finished in batch 7 (below) |
| 7: B8, B10 and T1 finished (picker with categories, composition Used by and delete confirms, ListBox back on Templates and Settings) | `mockups/types/` (README section "Batch 7", FLAGS §5) | Drawn and QA'd 30 Nov; ready for review. Replaces batch 4 `t02-a`, `t02-b`, `t10-b`, `t08-a` (kept, marked replaced) and overwrites `t06`, `t07-a`, `t08-b`; `t11-a`, `t11-b` new |
| 5: Users, roles, members, languages, dictionary, Global settings (Media, Identity), audit log, recycle bins, Media dashboard | `mockups/admin/` (start at `mockups/admin/README.md`) | Drawn and QA'd 30 Nov; ready for review. Flags U1–U4, U6, C1–C7, D1–D2 pending with Lee; U5 decided (Lee, 30 Nov 19:15, via Jarvis, verified by DM) and drawn: `p08-a`…`p08-j`; no new backend |
| 6: F10 editor settings forms (all 17) and the "feature not present" list | `mockups/editor-settings/` (start at `mockups/editor-settings/README.md`) | Drawn and QA'd 30 Nov; ready for review. Flags S1–S6, B6-C1, B6-C2, B6-R2 pending with Lee; code bug R5.11 recorded; no new backend |

## Stage 1

### Read in this order
1. `DIRECTION.md`: the one direction (character, type, colour, density, shell, tree, workspace, mobile, buttons, states, self-critique, weak spots). One-page version: `DIRECTION.png` (1440 wide), `DIRECTION@2x.png`, `DIRECTION.pdf` (1 page).
2. `mockups/png/01-tokens-{light,dark}@{1x,2x}.png`: token sheet. Then `contrast.md` (WCAG 2.2 AA: 104 pairs, 0 failures, plus the fix log and focus notes), `tokens/tokens.md` (token → `--rz-*` map) and `tokens/overrides.css`.
3. `mockups/png/02-shell-tree-{light,dark}`: shell at 1440 with the tree, a hovered row and its entity menu open. `02b-tree-states-{light,dark}`: 14 tree states. The bin cell now shows the Recycle bin foot link (default, open, empty) instead of a tree group (U5, 30 Nov; before copies in `mockups/png/before/02b-tree-states-u5-before-*`, 4 files).
4. `mockups/png/03-workspace-content-{light,dark}`: content workspace, publish menu open (upward). `03-workspace-content-validation-light`: error state.
5. `mockups/png/04-workspace-info-{light,dark}`: Info view.
6. `mockups/png/02c-shell-mobile-390-drawer-{light,dark}` and `02d-shell-mobile-390-workspace-light`: 390 mobile shell.
7. `RADZEN-FLAGS.md`: what each design choice needs from Radzen, cross-checked against audit L1–L8, and the decisions for the Development Manager.
8. `reference/board.png`: Umbraco 17 reference board (all LIVE captures; see `reference/SOURCES.md`).

## Every file
| Path | What it is |
|---|---|
| `README.md` | This index |
| `DIRECTION.md` / `.png` / `@2x.png` / `.pdf` | Direction spec and its one-page export |
| `contrast.md` | WCAG 2.2 AA contrast table (generated), fix log, focus (2.4.7 / 2.4.11 / 2.4.13) and target-size notes |
| `RADZEN-FLAGS.md` | Radzen flags, L1–L8 cross-check, Dev decisions |
| `tokens/overrides.css` | **The deliverable CSS**: `--zauber-*` tokens (light + `:root[data-zauber-theme="dark"]`), 228 `--rz-*` mappings, and the component layer. Load after `standard.css` / `standard-dark.css` |
| `tokens/tokens.md` | Human-readable token map: name, light, dark, Radzen variables, use |
| `tokens/tokens.json` | Same tokens as JSON |
| `mockups/html/*.html` | 15 mock-up pages, real Radzen DOM + vendored CSS; open directly in a browser |
| `mockups/png/*@1x.png`, `*@2x.png` | Playwright renders of each page (desktop 1440×900, mobile 390×844; 00/01/02b full page) |
| `mockups/css/zauber-components.css` | Composed ZauberCMS components used by the mock-ups (shell, sidebar, workspace, cards, footer, Info view, mobile) |
| `mockups/vendor/_content/Radzen.Blazor/` | Unchanged Standard theme CSS and fonts from the 13.4.0 nupkg (`SOURCE.txt`) |
| `mockups/vendor/_content/ZauberCMS.Components/css/zauber-theme.css` | Copy of `tokens/overrides.css` at the path the app would serve it |
| `mockups/assets/hackney-terrace-retrofit-480.jpg` | Stand-in hero photo for the sample article (generated with gptimg, 1 call); not a ZauberCMS asset |
| `reference/board.png` | Combined reference board |
| `reference/SOURCES.md` | Capture details; all 10 shots are LIVE (local Umbraco 17.8.2) |
| `reference/raw/u17-*.png` | The 10 Umbraco 17 screenshots |
| `SCREENS.md` | Master list of every admin screen and state, with mock-up status |
| `mockups/blocklist/` | Batch 2: block list editor (own README, FLAGS, reference sub-board; 33 HTML, 66 PNG; Lee 16:43 calls drawn) |
| `mockups/screens-05-12/` | Batch 3: Stage 1 screens 5–12 (own README with index, QA, scope, decisions; `css/zauber-screens.css`; 62 HTML, 124 PNG, plus `png/before/` 29 files: s06 first-redo and second-round, s11-a Default language and API keys, and s12-f before copies) |
| `mockups/types/` | Batch 4: content types, element types and compositions and batch 7 (own README and FLAGS; `css/zauber-types.css`, `css/zauber-b7.css`; 48 HTML, 96 PNG). Uses the shared surface files already in `mockups/` |
| `mockups/admin/` | Batch 5: users, roles, members, languages, dictionary, Global settings, audit log, recycle bins, Media dashboard (own README and FLAGS; `css/zauber-b5.css`; 72 HTML, 144 PNG). Uses the shared surface files already in `mockups/` |
| `mockups/editor-settings/` | Batch 6: F10 editor settings forms (own README, FLAGS and FEATURE-NOT-PRESENT list; `css/zauber-b6.css`; 38 HTML, 76 PNG). Uses the shared surface files already in `mockups/` and batch 4's `mockups/types/css/zauber-types.css` |

## Build scripts
The build scripts (`tokens/src`, `mockups/src`, `reference/build_board.py`) and the scratch folder stay in Design Manager's working folder and aren't copied into the repo. The files here are the approved outputs.

## Sample content
Fenwick & Hale, a fictional London architecture practice. Article "Retrofit first: a Victorian terrace in Hackney" by Amara Okafor; signed-in user Lee M. No lorem ipsum.
