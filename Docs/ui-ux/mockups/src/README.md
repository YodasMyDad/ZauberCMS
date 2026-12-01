# Mock-up sources: how to edit and render

The HTML pages are the source of every mock-up. There is no generator: edit the page, then render it to PNG with
`render.py`. Anyone with Python can redraw a screen.

Before 1 Dec 2026, the Design Manager built the pages with its own scripts (`surface.py` and per-batch builders),
outside the repo. ROADMAP task M0.3 asked for those scripts to be committed. They were not on the machine that did
M0.3, so the pages themselves became the source. If those scripts are used again, they must first carry every change
committed here since. Otherwise a rebuild would undo them.

## Render

```
pip install playwright
python -m playwright install chromium

python Docs/ui-ux/mockups/src/render.py                          # every current page, @1x
python Docs/ui-ux/mockups/src/render.py "admin/html/p08-a*"      # some pages (globs, relative to mockups/)
python Docs/ui-ux/mockups/src/render.py --2x "html/03-*"         # also @2x, for a close look (never committed)
python Docs/ui-ux/mockups/src/render.py --out C:/temp/before ... # render somewhere else, e.g. a "before" set
```

- `<batch>/html/<name>.html` renders to `<batch>/png/<name>@1x.png`.
- `html-deferred` and `html-superseded` render to `png-deferred` and `png-superseded`, only when you name them.
  Superseded pages are frozen history: never edit or re-render them.
- The viewport is 1440×900; 390×844 when the page name contains `390`; 1280×800 when it contains `1280`. The screenshot is full page, so tall
  reference sheets keep their height.
- `html/00-direction.html` shows other renders as pictures, so render it last. Then copy its PNG to
  `Docs/ui-ux/DIRECTION.png`.
- `@2x.png` files are gitignored (Lee, 30 Nov 2026). Render them when you need them.
- Text rasterises slightly differently on each operating system. Compare a change against a "before" set rendered on
  the same machine (`--out`), never against the committed PNGs.

## Edit

- **Light and dark are separate pages.** `<html data-zauber-theme="light|dark">` and the matching Radzen
  `standard.css` / `standard-dark.css` link. Make every change in both.
- **Stylesheets, in load order:**
  1. Radzen's free Standard theme, unchanged (`vendor/`).
  2. `zauber-theme.css`, which is generated: see `tokens/src/README.md`.
  3. `css/zauber-components.css`: the shell, tree, menus, numeric stepper, closed dropdown (`.zauber-dd`), alert tones, the drawn focus state
     (`.is-focus`) and other composed components.
  4. `css/zauber-surface.css`: the one editor surface (guide §6.14).
  5. The batch's own CSS, which may style only content inside a card or a row.
- **Never restyle surface classes in batch CSS** (`.zauber-ws-*`, `.zauber-box*`, `.zauber-prop*`,
  `.zauber-viewbar`). If a screen needs a different surface, change `zauber-surface.css` and guide §6.14 together.
- **Draw only what a task builds.** Every control on a page must be backed by code or by a ROADMAP task (hard rule 1).
  When you remove a control, remove its CSS too.
- **Real strings.** Text that the app already has comes from its `.resx` (for example, the tree paging row is
  `shared_treeShowMore`: "Show 100 more (240 not shown)").

## Check a change

1. Render the affected pages before your edit, with `--out` to a temporary folder.
2. Edit, then render again into the batch `png/` folder.
3. Diff the two sets. Only the regions you meant to change should differ.
4. Open the PNGs in light and dark, at 1440 and 390.
