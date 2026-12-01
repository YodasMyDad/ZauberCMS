# ZauberCMS backoffice redesign: design index

The single index of the design package for the ZauberCMS admin (backoffice) redesign, 30 Nov 2026. **Specs only**: nothing here is built yet. Target branch for the build: `rework-2026`.
**The design track finished on 1 Dec:** every mock-up is approved (by Lee; the last ones under L-8, `ROADMAP.md`), and the build starts from `ROADMAP.md` P0. The mock-ups are now frozen (below).
Base: **Radzen.Blazor 13.4.0, free Standard theme** (unchanged) + ZauberCMS tokens. **No premium theme is needed.** Stage 1 approved by Lee (30 Nov 16:02). **Every admin screen and state gets a mock-up before it's built**: the master work list, with status, is `SCREENS.md`.

## Start here

1. [UI-UX-GUIDE.md](UI-UX-GUIDE.md): the rules. Read it in full before any admin UI change (AGENTS.md).
2. [ROADMAP.md](ROADMAP.md): the one phased plan (build phases, design M-tasks, status) and the decision register.
3. [SCREENS.md](SCREENS.md): every admin screen and state, with its ID, route, phase and mock-up status.
4. [REVIEW.md](REVIEW.md): the 30 Nov review findings.

Then open the batch you're working on (below): each batch folder has its own README, and most have a FLAGS file.

## The mock-ups are frozen (Lee, 1 Dec)

Lee: "I do not want these constantly redone with every CSS change." So:

- After the design-track commit, `mockups/` is the frozen record of the approved design. M0.9 was the last shared-CSS pass.
- A later change to `mockups/css`, `tokens/` or the app's CSS never means re-rendering the PNGs. They stay as approved.
- Only a screen whose design changes gets its own pages redrawn and rendered (`mockups/src/render.py` takes a glob of those pages).
- CSS drift is caught in the real app by Playwright snapshot tests (`RADZEN-FLAGS.md`, guide §14), not by the mock-ups.

## Glossary

- **Design Manager**: the design agent that drew the mock-ups. **Dev Manager** (Development Manager): the development lead agent.
- **Lee** is the owner. An agent's say-so is not Lee's approval.

## Batches

| Batch | Folder | Status |
|---|---|---|
| 1 (Stage 1): direction, tokens, shell, tree, workspace, Info view, 390 shell | this folder (`DIRECTION.md`, `tokens/`, `reference/`) and `mockups/html/`, `mockups/png/` | Approved (Lee, 30 Nov 16:02). Context and publish menus since updated to the Dev Manager's calls (only actions ZauberCMS has); `02b` bin cell redrawn for U5. M3 (1 Dec) redrew the `03` footer and menu and `04` Info, and added dark `02d` and `03-workspace-content-validation`: approved by Lee, 1 Dec |
| 2: Block list editor, nested to 20 levels | `mockups/blocklist/` | Approved under L-8 (1 Dec): the M4.1–M4.7 redraws and new `bl-13`…`bl-29`; every page aligned (no counts, no per-type tints, no scope pills). Clipboard variants (B1) deferred, in `html-deferred/`, not aligned |
| 3: Stage 1 screens 5–12 (side panels, type editor, media folder, dashboards, list views, empty states, settings and sign-in, feedback states) | `mockups/screens-05-12/` | Approved: M3.3 and M3.7 by Lee (1 Dec); the M6.4, M7.5, M7.10, M8.3 and M8.5 redraws and new `s07-h`, `s11-d`…`s11-h` under L-8 (1 Dec). Bulk bar (B7) parked, in `html-deferred/` |
| 4: Content types, element types and compositions | `mockups/types/` | Approved under L-8 (1 Dec): the M5.1–M5.9 redraws and new `t04-c`, `t04-d`, `t20`…`t39`. Five pages superseded by batches 6 and 7, in `html-superseded/` |
| 5: Users, roles, members, languages, dictionary, Global settings, audit log, SEO, recycle bins, Media dashboard, Settings landing | `mockups/admin/` | Approved: M3.8 by Lee (1 Dec); the M7.1–M7.10 and M8.1 redraws and new `p10`–`p12`, `p20`–`p26`, `p40` under L-8 (1 Dec) |
| 6: F10 editor settings forms (all 17) and the "feature not present" list | `mockups/editor-settings/` | Approved under L-8 (1 Dec): `f10-b` v2 and `f10-b-2`…`f10-b-6` (M4.1), `f10-j`, `f10-j-b`, `f10-j-c` (M5.8); every page on `b06-a`'s sidebar (M2.6) |
| 7: B8, B10 and T1 finished (picker with categories, composition Used by and delete confirms, ListBox back on Templates and Settings) | `mockups/types/` (README section "Batch 7", FLAGS §5) | Approved under L-8 (1 Dec), with the M5.1 redraws. Replaces batch 4 `t02-a`, `t02-b`, `t10-b`, `t08-a` (now in `types/html-superseded/`), overwrote `t06`, `t07-a`, `t08-b` in place; `t11-a`, `t11-b` new |
| 8: P2 shell and trees (account menu and panel, section load failure, tree menus, tree states) | `mockups/shell/` | Approved by Lee, 1 Dec (M2.1–M2.5); `b03-a` gained Export, Import… and the Clients role under L-8 (1 Dec) |
| 9: content workspace flows (states, Info, version comparison, create, copy, move, sort, public access, culture and hostnames, delete, preview, publish with descendants, unpublished content) | `mockups/workspace/` | Approved by Lee, 1 Dec (M3.1, M3.2, M3.4, M3.5); M3.9 and M8.2 (`c13-a`…`c13-e`) under L-8 |
| 10: property editors (E01–E14: every editor's states, pickers and panels) | `mockups/editors/` | Approved by Lee, 1 Dec (M3.6); M3.9 and M6.6 (`e05-b`, `e05-e`…`e05-i`) under L-8 |
| 11: media item (image, file, SVG) with Info and Referenced by, Create folder and upload panels, move panel, binned media item (G05–G07, K07) | `mockups/media/` | Approved under L-8 (1 Dec; M6.1–M6.3, M6.5) |
| 12: account pages, installer and system pages (forgot and reset password, register, access denied, installer with the existing-site path, admin 404 and 403, IP refusal, site fallbacks; J02–J08) | `mockups/account/` | Approved under L-8 (1 Dec; M8.4). The J01 sign-in pages are in batch 3 (`s11-b`…`s11-h`) |

## One editor surface (30 Nov, 17:13)

Every batch page styles its workspace only with `mockups/css/zauber-surface.css`. That covers the header, the tab bar, the canvas, the group cards, the property rows and the footer. The rule is `UI-UX-GUIDE.md` hard rule 9 and §6.14.

## Stage 1: read in this order

1. `DIRECTION.md`: the one direction (character, type, colour, density, shell, tree, workspace, mobile, buttons, states, self-critique, weak spots). One-page version: `DIRECTION.png` (1440 wide), `DIRECTION.pdf` (1 page).
2. `mockups/png/01-tokens-{light,dark}@{1x,2x}.png`: token sheet. Then `contrast.md` (WCAG 2.2 AA: 104 pairs, 0 failures, plus the fix log and focus notes), `tokens/tokens.md` (token → `--rz-*` map) and `tokens/overrides.css`.
3. `mockups/png/02-shell-tree-{light,dark}`: shell at 1440 with the tree, a hovered row and its entity menu open. `02b-tree-states-{light,dark}`: 14 tree states. The bin cell shows the Recycle bin foot link (default, open, empty) instead of a tree group (U5, 30 Nov; before copies in `mockups/png-before/02b-tree-states-u5-before-*`, 4 files).
4. `mockups/png/03-workspace-content-{light,dark}`: content workspace, publish menu open (upward). `03-workspace-content-validation-{light,dark}`: error state.
5. `mockups/png/04-workspace-info-{light,dark}`: Info view.
6. `mockups/png/02c-shell-mobile-390-drawer-{light,dark}` and `02d-shell-mobile-390-workspace-{light,dark}`: 390 mobile shell.
7. `RADZEN-FLAGS.md`: what each design choice needs from Radzen, cross-checked against audit L1–L8, and the decisions for the Dev Manager.
8. `reference/board.png`: Umbraco 17 reference board (all LIVE captures; see `reference/SOURCES.md`).

## Folder conventions

- A page is `html/<page>-{light,dark}.html` with renders `png/<page>-{light,dark}@{1x,2x}.png`, inside a batch folder. Pages link `../css`, `../../css`, `../../vendor` and `../assets`, so every sibling folder of `html/` opens the same way.
- `html/`, `png/`: the current pages.
- `html-superseded/`, `png-superseded/`: pages replaced by a later batch, kept for history. Don't build from them.
- `html-deferred/`, `png-deferred/`: deferred or parked scope (B1 clipboard, B7 bulk). Not built until Lee approves the scope.
- `png-before/`: renders from before a redraw, kept for comparison.

## File index (`Docs/ui-ux/`)

### Documents

| Path | What it is |
|---|---|
| `README.md` | This index |
| `UI-UX-GUIDE.md` | The rules (mandatory); its §18 points here |
| `ROADMAP.md` | The one phased plan: every task by phase with its status, the design M-tasks and the decision register. Agents update it |
| `SCREENS.md` | Every admin screen and state, with ID, route, component, phase and mock-up status |
| `REVIEW.md` | The 30 Nov 2026 review of the design package: findings and the decisions taken |
| `BLOCKLIST-CURRENT.md` | How the block list editor works today, and what's missing |
| `DIRECTION.md`, `DIRECTION.pdf`, `DIRECTION.png` | Stage 1 design direction and its one-page export |
| `RADZEN-FLAGS.md` | What the design needs from Radzen; L1–L8 cross-check, new flags, Dev decisions |
| `contrast.md` | WCAG 2.2 AA contrast table (104 pairs, 0 failures), fix log, focus (2.4.7 / 2.4.11 / 2.4.13) and target-size notes |
| `history/PLAN.md` | The first short plan for Lee (30 Nov). Superseded by `ROADMAP.md`; kept for history |
| `history/AUDIT.md` | The audit at `fee5f1f0`: findings, evidence, Umbraco reference. Superseded by `REVIEW.md` and `ROADMAP.md`; kept for history |

### Tokens

| Path | What it is |
|---|---|
| `tokens/tokens.json` | Token source of truth in the repo |
| `tokens/tokens.md` | Token map: name, light, dark, Radzen variables, use |
| `tokens/src/` | `build_tokens.py` (tokens.json + `layer.css` → `overrides.css`; `--check`), `layer.css` (the component layer) and its README |
| `tokens/overrides.css` | **The deliverable CSS**: `--zauber-*` tokens (light + `:root[data-zauber-theme="dark"]`), 228 `--rz-*` mappings and the component layer; the basis of `zauber-theme.css`. Load after `standard.css` / `standard-dark.css` |

### Stage 1 and shared mock-up files (`mockups/`)

| Path | What it is |
|---|---|
| `mockups/html/*.html` | 17 Stage 1 pages (00 direction, 01 tokens, 02 shell and tree, 02b tree states, 02c/02d mobile, 03 workspace, 04 Info): real Radzen DOM + vendored CSS; open directly in a browser |
| `mockups/png/*@1x.png` | 17 renders (@2x made on demand, not committed) of the same (desktop 1440×900, mobile 390×844; 00/01/02b full page) |
| `mockups/png-before/` | 4 renders of `02b-tree-states` from before the U5 bin link (`02b-tree-states-u5-before-*`) |
| `mockups/css/zauber-surface.css` | The one editor surface every batch uses (header, tabs, canvas, group cards, property rows, footer) |
| `mockups/css/zauber-components.css` | Composed ZauberCMS components (shell, sidebar and its group captions, workspace, cards, footer, Info view, confirm, toasts, empty state, read-only value, focus and error, spinner and busy button, progress bar, chips, mobile); basis of the build's `zauber-components.css`. Guide §6 names each shared class (M0.6, M0.9) |
| `mockups/vendor/_content/Radzen.Blazor/` | Unchanged Standard theme CSS and fonts from the 13.4.0 nupkg (`SOURCE.txt`) |
| `mockups/vendor/_content/ZauberCMS.Components/css/zauber-theme.css` | Copy of `tokens/overrides.css` at the path the app would serve it (written by `tokens/src/build_tokens.py`) |
| `mockups/src/` | `render.py` (HTML → PNG, @1x, @2x on demand) and the README on how to edit and render the mock-ups. The HTML pages are the source, frozen since the design-track commit (above) |
| `mockups/assets/hackney-terrace-retrofit-480.jpg` | Stand-in hero photo for the sample article (AI-generated; not a ZauberCMS asset) |

### Batch folders

| Path | What it is |
|---|---|
| `mockups/blocklist/` | Batch 2, block list editor: README, FLAGS, `css/zauber-blocks.css`, `css/zauber-blocks-m4a.css`, `css/zauber-blocks-m4b.css`, `assets/`, `reference/` (Umbraco 17 sub-board, `SOURCES.md`, 12 raw captures); `html/` 57 files, `png/` 57 (`bl-00` is light only) |
| `mockups/blocklist/html-deferred/`, `png-deferred/` | The four B1 clipboard variants (`bl-01x`, `bl-02x`, `bl-06`, `bl-09x`): 8 HTML, 8 PNG. Deferred |
| `mockups/screens-05-12/` | Batch 3, Stage 1 screens 5–12: README (index, QA, scope, decisions, strings), `css/zauber-screens.css`, `css/zauber-states.css` (the `s12-g` states kit), `css/zauber-dash.css` (dashboards), `css/zauber-media-views.css` (media folder and upload queue), `assets/`; `html/` 74 files, `png/` 74 |
| `mockups/screens-05-12/html-deferred/`, `png-deferred/` | `s07-e-media-bulk-B7`, the B7 bulk bar: 2 HTML, 2 PNG. Parked |
| `mockups/screens-05-12/png-before/` | 29 before renders: s06 first round (`*-round1-before-*`) and second round (`*-round2-before-*`), one comparison image, s11-a Default language and API keys, s12-f |
| `mockups/types/` | Batches 4 and 7, content types, element types and compositions: README, FLAGS, `css/zauber-types.css`, `css/zauber-b7.css`, `css/zauber-types-m5a.css`, `css/zauber-types-m5b.css`; `html/` 110 files, `png/` 110 |
| `mockups/types/html-superseded/`, `png-superseded/` | The five batch 4 pages replaced by batches 6 and 7 (`t02-a-editor-picker`, `t02-b-editor-picker-search`, `t03-a-property-editor-settings`, `t08-a-composition-design`, `t10-b-mobile-390-editor-picker`): 10 HTML, 20 PNG |
| `mockups/admin/` | Batch 5, users, roles, members, languages, dictionary, Global settings, audit log, SEO, recycle bins, Media dashboard, Settings landing: README, FLAGS, `css/zauber-b5.css`, `css/zauber-bin.css` (the recycle bin pages, M3.8), `css/zauber-users.css` (users and roles, M7), `css/zauber-settings.css` (settings and SEO, M7); `html/` 176 files, `png/` 176 |
| `mockups/editor-settings/` | Batch 6, F10 editor settings forms: README, FLAGS, `FEATURE-NOT-PRESENT.md`, `css/zauber-b6.css`, `css/zauber-f10b.css`, `css/zauber-f10j.css`; `html/` 52 files, `png/` 52. Also uses batch 4's `mockups/types/css/zauber-types.css` |
| `mockups/shell/` | Batch 8, P2 shell and trees (M2.1–M2.4): README (pages, decisions RV-20–RV-23, build notes), `css/zauber-shell.css`, `css/zauber-trees.css`; `html/` 26 files, `png/` 26 |
| `mockups/workspace/` | Batch 9, content workspace flows (M3.1, M3.2, M3.4, M3.5, M3.9, M8.2): README (pages, decisions RV-24–RV-31, RV-45, build notes, strings), `css/zauber-ws-states.css`, `css/zauber-flows.css`, `css/zauber-publish.css`; `html/` 82 files, `png/` 82 |
| `mockups/editors/` | Batch 10, property editors (M3.6, M3.9, M6.6): README (pages, decisions RV-33, RV-34, RV-41, build notes, strings), `css/zauber-editors-a.css` (E01–E07), `css/zauber-editors-b.css` (E08–E14), `css/zauber-editors-m66.css` (the E05 grid picker); `html/` 76 files, `png/` 76 |
| `mockups/media/` | Batch 11, media item, panels and binned item (M6.1–M6.3, M6.5): [README](mockups/media/README.md) (pages, decisions RV-40, RV-41, build notes, strings), `css/zauber-media.css`; `html/` 30 files, `png/` 30. Also loads the editors, workspace, admin, blocklist and screens-05-12 stylesheets |
| `mockups/account/` | Batch 12, account pages, installer and system pages (M8.4): [README](mockups/account/README.md) (pages, decisions RV-44, build notes, strings), `css/zauber-account.css`; `html/` 68 files, `png/` 68 |

Every batch uses the shared surface files in `mockups/` (`css/`, `vendor/`) rather than copies.

### Reference

| Path | What it is |
|---|---|
| `reference/board.png` | Combined Umbraco 17 reference board |
| `reference/SOURCES.md` | Capture details; all 10 shots are LIVE (local Umbraco 17.8.2) |
| `reference/raw/u17-*.png` | The 10 Umbraco 17 screenshots |

## Build scripts

- **Mock-ups:** the HTML pages are the source, frozen since the design-track commit (1 Dec, above). Only a screen whose design changes is edited and rendered again, with `mockups/src/render.py` on a glob of its own pages. [`mockups/src/README.md`](mockups/src/README.md) says how, including @2x on demand.
- **Tokens:** `tokens/tokens.json` is the source. `tokens/src/build_tokens.py` generates the theme CSS and checks `tokens.md` ([`tokens/src/README.md`](tokens/src/README.md)).
- **Not in the repo:** the Design Manager's own page builders, its QA script and `reference/build_board.py`. The pages and boards here are now edited directly (ROADMAP M0.3), so those builders would undo later changes.

## Sample content

Fenwick & Hale, a fictional London architecture practice. Article "Retrofit first: a Victorian terrace in Hackney" by Amara Okafor; signed-in user Lee M. No lorem ipsum.
