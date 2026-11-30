# ZauberCMS design, batch 4: content types, element types and compositions

Part B of the 30 Nov brief. Status: **QA'd, ready for review.**

## What's here

```
mockups/types/
  README.md                 this file
  FLAGS.md                  backend scope (B8+), Radzen flags (T1–T7), decisions, token fix
  css/zauber-types.css      styles only for content inside cards and panels (no surface restyling, except the 390 viewbar rule, FLAGS T3);
                            the property row CSS lives in ../screens-05-12/css/zauber-screens.css (shared with s06)
  html/  36 files           18 pages x light/dark
  png/   72 files           @1x and @2x
```

The shared editor surface is not duplicated here: the pages link the existing `../css/zauber-surface.css`, `../css/zauber-components.css`, `../vendor/`, `../blocklist/css/zauber-blocks.css` and `../screens-05-12/css/zauber-screens.css`, and the one photo comes from `../screens-05-12/assets/`. Design's build, render and QA scripts, the queued SCREENS.md changes (already applied to `../../SCREENS.md`) and the guide patch (applied to `../../UI-UX-GUIDE.md`) stay in Design Manager's working folder.

## Pages

| Page | Screen | What it shows |
|---|---|---|
| t01-a-type-design | F02, F09 | Article, Design view: tabs, real property rows, an inherited row from Page header |
| t01-b-type-empty-tab | F02 | Empty tab: Add property, Delete this tab |
| t02-a-editor-picker | F08 | Add property panel: search, "19 editors", list with active row |
| t02-b-editor-picker-search | F08 | Search "picker": "4 of 19 editors" |
| t03-a-property-editor-settings | F09, F10 | **Replaced by `f10-a`** (batch 6, [`../editor-settings/`](../editor-settings/README.md); FLAGS S1). Author (Content picker) settings: content types (chips), max items, root only. Note: no shared data types |
| t03-b-property-validation | F11 | Value required, required message, pattern preset + regex, pattern message |
| t03-c-change-alias | F11 | Warning, alias field |
| t04-a-add-tab | F07 | Tab name, sort order |
| t04-b-move-to-tab | F07 | Move Author to another tab |
| t05-type-structure-permissions | F03 | Journal: allowed at root, allowed child types, list view |
| t06-type-templates | F04 | Allowed views; "no template editor" note |
| t07-a-type-settings | F05 | Compositions, element type, Details |
| t07-b-element-type-settings | F05 | FAQ item (Design and Settings only): preview image, block label, label preview |
| t08-a-composition-design | F02 | SEO composition, Design: info note, rows with sort order |
| t08-b-composition-settings-B8 | F05 | SEO, Settings: Details and **B8 Used by** |
| t09-structure-info | F01 | Structure section, Info tab |
| t10-a-mobile-390-type-design | F02 | Type editor at 390 |
| t10-b-mobile-390-editor-picker | F08 | Picker as a full-screen sheet at 390 |

## Real-facts basis (read from a read-only clone of the repo)

`ContentTypeEditor.razor` (views and their fields), `Dialogs/{ListContentTypeProperties,AddTab,ChangeTab}.razor`, `Admin/Shared/PropertyEditor.razor` (the row), `PropertyValidationSetting(s).razor`, `ChangeAlias.razor`, `Editors/Settings/*`, `StructureInfoDashboard.razor`, `Editors.resx` (editor names; shown in sentence case). Help copy follows the real strings, tightened.

## Rules kept

- Shared editor surface only; the committed folder wasn't written to while frozen (bytecode off).
- No checkboxes or bulk bars in main states (B7 parked); no Copy, Clipboard or Paste (B1 deferred).
- Only real ZauberCMS actions; the one new backend item (B8) is marked magenta.

## QA (all 36 pages)

- **Contrast:** text scan in light and dark: 0 fails (AA, 4.5:1; 3:1 for large). Shared tokens: 104 pairs, 0 fails.
- **Tap targets:** t10-a and t10-b at 390 and 375, light and dark: all ≥44px; no horizontal scroll. The logo was listed at 44x44, but that was a rounding: it measured 43.56×44, which is under 44px and **not** a pass. It is fixed in `../css/zauber-components.css` (`min-width: 44px` at ≤768px) and now measures 44×44. t10-a's @2x PNGs were re-rendered.
- **Tags:** balanced in all 36.
- **By eye:** every page at 1x in both themes; fixed along the way: chips stacking vertically, pattern dropdown, numeric steppers, description textarea clipping, the four-view bar overflowing at 390, the description textbox overflowing at 390, and the mobile picker count (it now shows all 19).

## s06 alignment (30 Nov, 18:03)

`../screens-05-12/` `s06-a` and `s06-b` were fixed to match t01 (the real row, no "Change editor"). The row CSS moved into the shared screens CSS. All 72 batch 4 PNGs were re-rendered afterwards and are pixel-identical to the previous renders.

## Self-critique (weak spots)

1. Only one of the 17 editor settings forms is drawn (Content picker). The image crops and block list settings forms still need their own pass (F10).
2. The 390 viewbar fix (hide icons) lives in `zauber-types.css`, not in the shared surface; it should move into the surface in the next surface change.
3. Inherited rows look like disabled inputs; at a squint they read as "can't edit", which is right, but "From Page header" is small.
4. Block list and Editor notes share an icon in the picker.
5. Row actions are icon-only (with aria-labels and tooltips); the move-to-tab icon is the least obvious.
6. Desktop row icon buttons and chip × buttons are below 44px. That's fine on desktop, and on mobile they grow to 44px.
7. The SEO header's "Used by" count sits after a long description and can wrap on narrower desktops.
8. Contrast QA skips elements with opacity below 1 (disabled options, inherited flags); they're intentionally muted.

## Rebuild
The build, render and QA scripts stay in Design Manager's working folder and aren't in the repo.
