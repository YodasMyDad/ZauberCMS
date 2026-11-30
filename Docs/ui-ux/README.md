# ZauberCMS backoffice redesign: Stage 1 (visual direction and first mock-ups)

Design Manager, 30 Nov 2026. **Specs only**: nothing here is built, uploaded, pushed or posted. Target branch for the build: `rework-2026`.
Base: **Radzen.Blazor 13.4.0, free Standard theme** (unchanged) + ZauberCMS tokens. **No premium theme is needed.** Screens 5–12 are not started; they wait for Lee.

## Read in this order
1. `DIRECTION.md`: the one direction (character, type, colour, density, shell, tree, workspace, mobile, buttons, states, self-critique, weak spots). One-page version: `DIRECTION.png` (1440 wide), `DIRECTION@2x.png`, `DIRECTION.pdf` (1 page).
2. `mockups/png/01-tokens-{light,dark}@{1x,2x}.png`: token sheet. Then `contrast.md` (WCAG 2.2 AA: 104 pairs, 0 failures, plus the fix log and focus notes), `tokens/tokens.md` (token → `--rz-*` map) and `tokens/overrides.css`.
3. `mockups/png/02-shell-tree-{light,dark}`: shell at 1440 with the tree, a hovered row and its entity menu open. `02b-tree-states-{light,dark}`: 14 tree states.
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
| `tokens/src/tokens.py` | Single source of every token value and the contrast pairs |
| `tokens/src/layer.css` | Selector layer over Radzen internals (no `!important`) |
| `tokens/src/build_tokens.py` | Generates `overrides.css`, `tokens.md`, `tokens.json`, `contrast.md`; validates every `--rz-*` name against the Standard light and dark themes |
| `mockups/html/*.html` | 15 mock-up pages, real Radzen DOM + vendored CSS; open directly in a browser |
| `mockups/png/*@1x.png`, `*@2x.png` | Playwright renders of each page (desktop 1440×900, mobile 390×844; 00/01/02b full page) |
| `mockups/css/zauber-components.css` | Composed ZauberCMS components used by the mock-ups (shell, sidebar, workspace, cards, footer, Info view, mobile) |
| `mockups/vendor/_content/Radzen.Blazor/` | Unchanged Standard theme CSS and fonts from the 13.4.0 nupkg (`SOURCE.txt`) |
| `mockups/vendor/_content/ZauberCMS.Components/css/zauber-theme.css` | Copy of `tokens/overrides.css` at the path the app would serve it |
| `mockups/assets/hackney-terrace-retrofit.jpg`, `-480.jpg` | Stand-in hero photo for the sample article (generated with gptimg, 1 call); not a ZauberCMS asset |
| `mockups/assets/cost-log.jsonl` | Image-generation cost log |
| `mockups/src/build_pages.py` | Builds all HTML pages (uses `parts.py`, `workspace.py`, `sheets.py`, `tokensheet.py`, `direction.py`) |
| `mockups/src/render.py` | Renders PNGs at 1x and 2x (`render.py [prefix]`) |
| `mockups/src/export_direction_pdf.py` | Exports `DIRECTION.pdf` (run from the folder root) |
| `mockups/src/qa_tap_targets.py` | Mobile QA: flags any visible target under 44px and horizontal overflow at 390 and 375 (run from the folder root) |
| `reference/board.png` / `board.html` / `build_board.py` | Combined reference board and its source |
| `reference/SOURCES.md` | Capture details; all 10 shots are LIVE (local Umbraco 17.8.2) |
| `reference/raw/u17-*.png` | The 10 Umbraco 17 screenshots |

## Rebuild
The build scripts (`tokens/src`, `mockups/src`, `reference/build_board.py`) and the scratch folder stay in Design Manager's working folder and aren't copied into the repo. The files here are the approved outputs.

## Sample content
Fenwick & Hale, a fictional London architecture practice. Article "Retrofit first: a Victorian terrace in Hackney" by Amara Okafor; signed-in user Lee M. No lorem ipsum.
