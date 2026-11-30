# Reference sources: Umbraco 17 block list and block grid

All 12 screenshots are **LIVE** captures. None come from the web.

- **Instance:** the same local Umbraco CMS 17.8.2 scratch install used for Stage 1 (`https://127.0.0.1:5443`, SQLite, Starter Kit). Local only: nothing was published or exposed.
- **Nested blocks:** the Starter Kit has no nesting, so a local-only composer, `ReferenceBlocksComposer.cs` (in a local scratch Umbraco project, not in this repo), added element types (FAQ section › FAQ item › Link card), a nested block list, block settings and a block grid layout to the About Us page. The Management API refused the cookie session (401); session tokens were deliberately not taken from the browser.
- **Captured:** 30 Nov 2026 (Europe/London), Playwright (Chromium), 1440×900. Scripts: `../_work/c1.py` … `c6.py`.

| File | Shows |
|---|---|
| `raw/u17-bl-list-and-grid.png` | Block list (Sections) and block grid (Content) with a Two Column Layout |
| `raw/u17-bl-block-hover-actions.png` | Row actions on hover: Edit, Settings, Copy to clipboard, Delete |
| `raw/u17-bl-catalogue.png` | Catalogue: Create empty / Clipboard tabs |
| `raw/u17-bl-catalogue-clipboard.png` | Clipboard tab with a copied block |
| `raw/u17-bl-copied-toast.png` | "Copied to clipboard" toast |
| `raw/u17-bl-edit-level1-sidepanel.png` | Level 1 side panel; insert "+" line |
| `raw/u17-bl-edit-level2-stacked.png` | Level 2 stacked over level 1; inline link with an empty label |
| `raw/u17-bl-edit-level3-inline.png` | Level 3 in inline editing mode |
| `raw/u17-bl-settings.png` | Content and Settings tabs |
| `raw/u17-bl-validation-bubbled.png` | "!" on the property and the block's edit button |
| `raw/u17-bg-layout-areas-hover.png` | Block grid areas on hover |
| `raw/u17-bg-catalogue.png` | Block grid catalogue with groups |

**Gap:** drag in progress couldn't be captured. Umbraco uses HTML5 drag, which doesn't fire in a headless browser, so `bl-08-drag` has no Umbraco reference.

`board.png` combines them; `board.html` and `build_board.py` rebuild it.
