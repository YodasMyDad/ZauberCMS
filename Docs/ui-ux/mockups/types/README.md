# ZauberCMS design, batch 4: content types, element types and compositions

> **Status (30 Nov 2026 review):** what must be redrawn before a build, and why, is in [REVIEW.md](../../REVIEW.md) and the M-tasks in [ROADMAP.md](../../ROADMAP.md). Superseded and deferred pages are in the `*-superseded/` and `*-deferred/` folders.

Part B of the 30 Nov brief. Status: **QA'd, ready for review.**

## What's here

```
mockups/types/
  README.md                 this file
  FLAGS.md                  backend scope (B8+), Radzen flags (T1–T7), decisions, token fix
  css/zauber-b7.css         batch 7: styles only for content inside the shared surface
  css/zauber-types.css      styles only for content inside cards and panels (no surface restyling, except the 390 viewbar rule, FLAGS T3);
                            the property row CSS lives in ../screens-05-12/css/zauber-screens.css (shared with s06)
  html/  38 files           19 current pages x light/dark (10 batch 4, 9 batch 7; batch 7's t06, t07-a and t08-b overwrote batch 4's in place)
  png/   38 files           @1x (@2x made on demand, not committed)
  html-superseded/  10 files  the 5 batch 4 pages replaced by batch 6 and 7 (moved here in the 30 Nov review)
  png-superseded/   10 files  their @1x
```

The shared editor surface is not duplicated here: the pages link the existing `../css/zauber-surface.css`, `../css/zauber-components.css`, `../vendor/`, `../blocklist/css/zauber-blocks.css` and `../screens-05-12/css/zauber-screens.css`, and the one photo comes from `../screens-05-12/assets/`. Design's build, render and QA scripts, the queued SCREENS.md changes (already applied to `../../SCREENS.md`) and the guide patch (applied to `../../UI-UX-GUIDE.md`) stay in Design Manager's working folder.

## Pages

| Page | Screen | What it shows |
|---|---|---|
| t01-a-type-design | F02, F09 | Article, Design view: tabs, real property rows, an inherited row from Page header |
| t01-b-type-empty-tab | F02 | Empty tab: Add property, Delete this tab |
| t02-a-editor-picker (superseded, `html-superseded/`) | F08 | **Replaced by `t02-a-editor-picker-categories-B10`** (batch 7, B10). Add property panel: search, "19 editors", list with active row |
| t02-b-editor-picker-search (superseded, `html-superseded/`) | F08 | **Replaced by `t02-b-editor-picker-search-B10`** (batch 7, B10). Search "picker": "4 of 19 editors" |
| t03-a-property-editor-settings (superseded, `html-superseded/`) | F09, F10 | **Replaced by `f10-a`** (batch 6, [`../editor-settings/`](../editor-settings/README.md); FLAGS S1). Author (Content picker) settings: content types (chips), max items, root only. Re-rendered 30 Nov without the sentence "There are no shared data types." (B9 dropped by Lee, 19:14) |
| t03-b-property-validation | F11 | Value required, required message, pattern preset + regex, pattern message |
| t03-c-change-alias | F11 | Warning, alias field |
| t04-a-add-tab | F07 | Tab name, sort order |
| t04-b-move-to-tab | F07 | Move Author to another tab |
| t05-type-structure-permissions | F03 | Journal: allowed at root, allowed child types, list view |
| t06-type-templates | F04 | **Batch 7 (overwritten in place):** Allowed views as today's `RadzenListBox` (Multiple, filter, Select all, 250 px), real label and description; "no template editor" note |
| t07-a-type-settings | F05 | **Batch 7 (overwritten in place):** Compositions as today's `RadzenListBox`, Is element type switch, Details |
| t07-b-element-type-settings | F05 | FAQ item (Design and Settings only): preview image, block label, label preview |
| t08-a-composition-design (superseded, `html-superseded/`) | F02 | **Replaced by `t08-a-composition-design-B8`** (batch 7, B8). SEO composition, Design: info note, rows with sort order |
| t08-b-composition-settings-B8 | F05 | **Batch 7 (overwritten in place):** SEO, Settings: Details, then "Used by 4 content types" listing each type as a link (B8) |
| t09-structure-info | F01 | Structure section, Info tab |
| t10-a-mobile-390-type-design | F02 | Type editor at 390 |
| t10-b-mobile-390-editor-picker (superseded, `html-superseded/`) | F08 | **Replaced by `t10-b-mobile-390-editor-picker-B10`** (batch 7, B10). Picker as a full-screen sheet at 390 |
| t02-a-editor-picker-categories-B10 | F08 | Batch 7. Add property: all 29 real editors in 6 groups, a group dropdown beside the search (B10) |
| t02-b-editor-picker-search-B10 | F08 | Batch 7. Search "picker": 9 of 29, still grouped (B10) |
| t08-a-composition-design-B8 | F02 | Batch 7. Composition Design view; "Used by 4 content types" in the header links to the list on Settings (B8) |
| t10-b-mobile-390-editor-picker-B10 | F08 | Batch 7. The grouped picker as a 390 full-screen sheet (no group dropdown, no keyboard hint) (B10) |
| t11-a-delete-composition-in-use-B8 | F13 | Batch 7, new. Delete on a composition in use: the dialog names the 4 types and says to remove it from them first; one Close button, no red (B8) |
| t11-b-delete-composition-unused | F13 | Batch 7, new. Not in use: today's confirm text, red Delete (can't be undone), plus "No content types use it." (B8) |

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

## Batch 7 (30 Nov, round 7)

Batch 7 finishes Lee's answers of 30 Nov 19:14: **B8** (composition "Used by" and delete), **B10** (property editor picker with categories) and **T1** (chips on the Structure tab's Allowed child content types only, so `t05` stays as drawn; Allowed views and Compositions go back to today's `RadzenListBox`). Flags: `FLAGS.md` §5. Styles: `css/zauber-b7.css` (content inside the shared surface only).

**Overwrite or add:** pages with the same name as batch 4's (`t06-type-templates`, `t07-a-type-settings`, `t08-b-composition-settings-B8`) were overwritten in place, so every existing link to them shows batch 7. Pages with new names were added beside batch 4's; those batch 4 pages are marked **Replaced** in the table above and, since the 30 Nov review, live in `html-superseded/` and `png-superseded/`: `t02-a-editor-picker` → `t02-a-editor-picker-categories-B10`, `t02-b-editor-picker-search` → `t02-b-editor-picker-search-B10`, `t10-b-mobile-390-editor-picker` → `t10-b-mobile-390-editor-picker-B10`, `t08-a-composition-design` → `t08-a-composition-design-B8`. `t11-a` and `t11-b` are new.

Editor categories (B10), derived from the 29 real editors only:
Text (6): Textbox, TextArea, Text Editor (Radzen), Text Editor (TinyMCE), Text Editor (ZauberCMS RTE), Code Editor ·
Lists and choices (7): Checkbox List, Dropdown List, Radio Button List, True/False, Tags, Simple List Manager, Simple Dictionary Manager ·
Numbers and dates (3): Numeric Text Field, Date Picker, Rating ·
Content and media (4): Content Picker, Media Picker, Image Cropper, Navigation Tree ·
Colour, icons, maps and keys (5): Colour Picker, Colour Theme Picker, Material Icon Picker, Google Map Picker, Api Key Picker ·
Layout and page tools (4): Block List Editor, Custom Component Picker, SEO, Editor Notes.

### Batch 7 QA (30 Nov)
- **Contrast (WCAG 2.2 AA, light and dark):** 18/18 HTML, 0 fails.
- **Tap targets at 390 and 375:** t10-b, light and dark: 0 under 44 px, no horizontal scroll (logo included).
- **Tags:** 18/18 balanced.
- **Eye check:** all 9 pages at 1440 and 390, light and dark.
- **Shared surface:** every file the pages link is byte-identical (sha256) to the copy in `Docs/ui-ux/mockups/`; batch 7's copy of `zauber-types.css` is identical to this folder's, so the pages link it; Design's token sync check passed.

## Rebuild
Render with `../src/render.py` (`../src/README.md`). The original build, QA scripts are not in the repo.
