# ZauberCMS design, batch 6: F10 editor settings forms (item 10) and the feature-not-present list (item 11)

> **Status (1 Dec):** approved by Lee under L-8 ([ROADMAP.md](../../ROADMAP.md), "Mock-ups pre-approved"), with the 1 Dec pages of M4.1 (the block list settings, `f10-b*`), M5.8 (the list Data tab, `f10-j*`) and the M2.6 sidebars. The calls behind them are RV-34, RV-37 and RV-39 in the ROADMAP decision register. The pages are now the frozen record of the approved design (RV-47, [`../src/README.md`](../src/README.md)).

Each of the 17 settings forms in `ZauberCMS.Components/Editors/Settings/` (read from a read-only clone at `fee5f1f`) is drawn with exactly the fields, controls and defaults its razor file and model define. None is invented. Two are redrawn as they will be built: the block list settings (`f10-b` v2, M4.1, R4.10c) and the list Data tab (`f10-j`, M5.8, R5.5). Each one sits in the side panel that a property row's Settings button opens, over the Article design view (the batch 4 / s06 / t01 surface).

## Layout
| Path | What |
|---|---|
| `css/zauber-b6.css` | Settings controls: ListBox, CheckBoxList, list and tag editors, SelectBar, date, colour and icon pickers, crops, HtmlEditor |
| `css/zauber-f10b.css` | M4.1 (prefix `zf10-`), loaded last on `f10-b*`: the Blocks rows, the element-type picker, the minimum – maximum range, the confirm body |
| `css/zauber-f10j.css` | M5.8, loaded last on `f10-j*`: the Data tab's source row and its key and value rows at 390 |
| `html/`, `png/` | 52 HTML, 52 PNG: 26 pages, light and dark (@1x; @2x on demand). The 18 forms other than `f10-n` were re-rendered on 30 Nov after the sentence "There are no shared data types." was removed (B9 dropped by Lee, 19:14) |
| `FLAGS.md`, `FEATURE-NOT-PRESENT.md` | Flags, and the item 11 list |

The shared editor surface is not duplicated here: the pages link the existing `../css/zauber-surface.css`, `../css/zauber-components.css`, `../vendor/`, `../blocklist/css/zauber-blocks.css`, `../screens-05-12/css/zauber-screens.css` and batch 4's `../types/css/zauber-types.css`. Since 1 Dec they also link `../types/css/zauber-types-m5a.css` (the M2.6 sidebar; not on `f10-b*` and `f10-j*`), and `f10-b*` and `f10-j*` link `../editors/css/zauber-editors-a.css` and `zauber-editors-b.css` (the picker, the list editor, the key and value rows). `f10-j*` still link `../types/css/zauber-types-m5b.css`, which they used for the sidebar captions; harmless. In M0.9 (1 Dec) the sidebar captions (`.zauber-group-head`), the confirm (`.zf10-dlg` → `.zauber-dlg`) and the drawn focus and error (`.zf10-focus`, `.zf10-invalid` → `.is-focus`, `.is-invalid`) moved from `zauber-f10b.css` to `../css/zauber-components.css`; `.zauber-alert.zf10-alert` (the summary's 16px gap) stays here. No photos are used. Design's SCREENS.md changes are applied in `../../SCREENS.md`.

## Pages (each in light and dark)

Aligned on 1 Dec (every page): the Structure sidebar is `../shell/html/b06-a`'s with Journal and FAQ item (M2.6, RV-46); the page behind the panel is the redrawn `../types/t01-a` (the Display tab, full editor aliases); the panel's chip shows the full alias (`ZauberCMS.Textbox`) and the resx name in sentence case ("Text box", "Numeric text field"; RV-38). The `f10-b*` pages keep extra element types their content needs (a "Block settings" folder with Hero settings and Section settings, Image gallery).

| Page | Settings class | Task | Fields |
|---|---|---|---|
| `f10-a-content-picker-settings` | ContentPickerPropertySettings | R5.5 | Max allowed items; Content types (vertical CheckBoxList); Root content only. Replaces t03-a (superseded, `../types/html-superseded/`). |
| `f10-b-block-list-settings` | BlockListEditorSettings | M4.1 → R4.10c | **v2, redrawn 1 Dec.** Body on Article. **Blocks**: one row per block type (Hero › Hero settings, Text › No settings, Image gallery › Section settings, FAQ section › No settings): the element type as a fixed chip with its icon, its Settings type dropdown with Clear or "No settings", an outlined Remove; a dashed Add block type last. **Number of blocks** (Minimum – Maximum). **Add button label** (placeholder "Add block"). **Stylesheets** as the E11 list (one box per value with Remove, a new-value box and Add last, RV-34). No panel size (L-6). The Allowed element types ListBox is gone |
| `f10-b-2-add-block-type` | BlockListEditorSettings, Add block type | M4.1 → R4.10c | The element-type picker stacked over the settings panel (peek "1 Body"): search, "Greyed-out element types are already in this list.", the Element types tree with folders open (FAQ section, Hero, Image gallery and Text greyed out, not pickable), FAQ item chosen with a tick; Cancel / Choose. Single choice, no "Create new element type" |
| `f10-b-3-min-over-max-refused` | BlockListEditorSettings | M4.1 → R4.10c | Save with Minimum 4 and Maximum 2: the summary "One field needs correcting before this can be saved.", both steppers with the danger edge, "The minimum can't be more than the maximum." under them, focus on Minimum |
| `f10-b-4-mobile-390-block-list-settings` | BlockListEditorSettings at 390 | M4.1 → R4.10c | The full-screen sheet, top: each block type on two lines (the type, then its Settings type and a 44px Remove), a 44px Clear, Add block type |
| `f10-b-5-mobile-390-block-list-settings-end` | BlockListEditorSettings at 390 | M4.1 → R4.10c | Scrolled to the end: Minimum and Maximum stacked (a numeric is at least 200px wide at ≤768), Add button label, Stylesheets, the footer |
| `f10-b-6-remove-block-type-confirm` | BlockListEditorSettings | M4.1 → R4.10c | Remove on Hero asks first: "Remove 'Hero' from this list?", "Pages keep their Hero blocks, but a list that holds one can't be changed and saved until that block is deleted.", "Nothing changes until you save these settings.", Cancel (focused) and a primary Remove (not red: nothing is deleted, RV-37) |
| `f10-c-code-editor-settings` | CodeEditorPropertySettings | R5.5 | Editor height (200); Default language (25 languages) |
| `f10-d-colour-theme-picker-settings` | ColourThemePickerPropertySettings | R5.5 | Add colour (colour picker); swatches that remove on select |
| `f10-e-date-picker-settings` | DatePickerPropertySettings | R5.5 | Starting date; Max end date; Show time only; Inline calendar |
| `f10-f-editor-notes-settings` | EditorNotePropertySettings | R5.5 | Title; Note (HtmlEditor); Background colour + Clear; Icon; Show inline |
| `f10-g-google-map-picker-settings` | GoogleMapsPropertySettings | R5.5 | Latitude; Longitude; Zoom level (0–20) |
| `f10-h-image-cropper-settings` | ImageCropperPropertySettings + ImageCropDefinitionsEditor | R5.5 | Crops: alias, width and height (px), delete; Add crop |
| `f10-i-checkbox-list-settings` | ListPropertySettings, Settings tab | R5.5 | Amount allowed |
| `f10-j-checkbox-list-data` | ListPropertySettings, Data tab | M5.8 → R5.5 | **Redrawn 1 Dec.** Manual data on rows: "Where the items come from" as a SelectBar (Manual data / Datasource); "Items" with its help and the E11 key and value rows (Name, Value, an outlined trash Remove on each, the new row and "Add item" last; RV-34, RV-39). The + / − on every row are gone; the chip shows `ZauberCMS.CheckboxList` |
| `f10-j-b-checkbox-list-datasource` | ListPropertySettings, Data tab | M5.8 → R5.5 | Datasource mode: "Data source" with a closed dropdown ("Countries data") and Clear, the source's own description under it |
| `f10-j-c-mobile-390-checkbox-list-data` | ListPropertySettings, Data tab at 390 | M5.8 → R5.5 | Manual data in the full-screen sheet: each item's Name (with its 44px Remove) over its Value |
| `f10-k-media-picker-settings` | MediaPickerPropertySettings | R5.5 | Max allowed items; Media types (11, CheckBoxList); Focal point per item; Crops |
| `f10-l-numeric-settings` | NumericPropertySettings | R5.5 | Min; Max; Increment step; Placeholder; Format; Align right. Chip and sub "Numeric text field" |
| `f10-m-rating-settings` | RatingPropertySettings | R5.5 | Amount of stars (5) |
| `f10-n-rich-text-editor-settings` | RichTextEditorSettings | R5.5 | 26 toolbar switches |
| `f10-o-tags-settings` | TagPropertySettings + TagEditor | R5.5 | Allow tag editing; Tags |
| `f10-p-textbox-settings` | TextContentSettings | R5.5 | Max length. Chip and sub "Text box" |
| `f10-q-tinymce-settings` | TinyMcePropertySettings | R5.5 | TinyMCE API key; Show menu bar; Choose menu bar (ListBox); Choose toolbar items (ListBox) |
| `f10-r-zauber-rte-settings` | ZauberCMSEditorSettings | R5.5 | Height; Toolbar layout (Full / Minimal); Allow Base64 upload |
| `f10-s-mobile-390-numeric-settings` | NumericPropertySettings at 390 | R5.5 | Chip and sub "Numeric text field" |

## Decisions and self-critique
- **One finished form per class.**
  - Shared forms are drawn once: the list settings serve Checkbox, Dropdown and Radio button lists; the text settings serve Textbox and Text area.
  - Multi-selects are today's ListBox, not chips (T1). The block list's Allowed element types ListBox is replaced by the Blocks rows (`f10-b` v2, RV-37).
  - Footers are Cancel + Save, as `AdminFooterActions`.
- **Decided 1 Dec (ROADMAP decision register):**
  - **RV-37, block list settings (`f10-b*`):** the list's block types are inline rows (an element type and an optional settings type each), an amount range and a create-button label; no editor size (L-6). Add block type opens a single-choice picker with the types already in the list greyed out. Remove asks first, with a primary Remove. Minimum over maximum is refused on Save. An empty label gives "Add block", or "Add {type}" when the list allows one type. No Blocks keeps today's meaning: every element type is allowed.
  - **RV-39 and RV-34, list options (`f10-j*`):** values with Add after them and an outlined Remove on each, the E11 list editor's rows.
  - **RV-46, M2.6:** every sidebar is `b06-a`'s.
- **Weak spots.**
  - The 26-switch RTE form is long and repetitive. It's faithful to today, but a grouped layout would read better; that would be a proposal, not drawn.
  - The Data tab's Datasource view **is now drawn** (`f10-j-b`, M5.8; it was a weak spot on 30 Nov).
  - Article's Content tab doesn't show every property named in these panels. They're on its other tabs.
- **Real-code findings:** the Google Maps default longitude sign, the RTE "Images" row that isn't localised, and two list Data tab bugs (FLAGS R1–R3).

## QA
- **30 Nov (final run):** tag balance 38/38. Contrast WCAG 2.2 AA, light and dark: 0 fails. Tap targets at 390 and 375: 0 under 44px, **including the header logo**, now 44×44 after the main fix.
- The eye check covered every form in light, dark and mobile. Fixes after the first pass:
  - The Data tab lost its invented "Items" label. (The 1 Dec redraw has a real one: `editors_listItems`, with its help.)
  - Swatch remove icons sit on a solid disc (contrast was 1.32:1).
  - Mobile numeric arrows are 44px.
- **1 Dec:** every new and changed page: tags balanced, ids unique, every target at 390 at least 44×44, no horizontal scroll, AA contrast on visible text: 0 findings. `f10-b` and `f10-j` were pixel-diffed against before renders: only the sidebar and the panel body changed. The aligned pages changed only in the sidebar and the panel's chip and sub line.

## Render
Render with `../src/render.py` (`../src/README.md`). The original build and QA scripts are not in the repo.

**Frozen (Lee, 1 Dec; RV-47):** after the design-track commit these pages are the frozen record of the approved design. A later change to `../css/`, `../../tokens/` or the app's CSS never means re-rendering the PNGs. Only a screen whose design changes gets its own pages redrawn and rendered (`../src/README.md`).

## Strings

New or changed `.resx` keys (`Editors.resx` unless named). The pages show the wording. R1.8 takes the sentence-case and wording changes; new keys come with their task.

- **R4.10c (`f10-b*`, block list settings):** new `editors_blockTypes` "Blocks", `editors_blockTypesInfo` "The element types this list can add, each with its own settings type if it has one. None: every element type can be added.", `editors_blockTypesElementType` "Element type", `editors_blockTypesSettingsType` "Settings type", `editors_blockTypesNoSettings` "No settings", `editors_blockTypesSettingsFor` "Settings type for {0}" (the dropdown's name), `editors_blockTypesAdd` "Add block type". Picker: `editors_blockTypePickerTitle` "Choose an element type", `editors_blockTypePickerFor` "For {0}", `editors_blockTypePickerUsed` "Greyed-out element types are already in this list.", `editors_blockTypePickerSearch` "Search element types" (the search's name). Remove confirm: `editors_blockTypeRemoveTitle` "Remove '{0}' from this list?", `editors_blockTypeRemoveBody` "Pages keep their {0} blocks, but a list that holds one can't be changed and saved until that block is deleted.", `editors_blockTypeRemoveBody2` "Nothing changes until you save these settings.". Range: `editors_blockAmount` "Number of blocks" (not `editors_blockCount`, whose `_one` / `_other` forms are the list's "{0} blocks"), `editors_blockAmountInfo` "How many blocks the list must hold. Empty: no limit.", `editors_blockMinimum` "Minimum", `editors_blockMaximum` "Maximum", `editors_blockNoLimit` "No limit" (placeholder), `editors_blockMinOverMax` "The minimum can't be more than the maximum.". Label: `editors_blockCreateLabel` "Add button label", `editors_blockCreateLabelInfo` "The text on the list's Add button. Empty: “Add block”.". Change `editors_blockStylesheetsInfo` → "Stylesheets the block previews need, relative to the site root, such as /css/styles.css.". No longer used: `editors_blockElementTypes`, `editors_blockElementTypesInfo`, `editors_selectElementTypes`. Reused: `general_removeNamed` "Remove {0}", `general_remove`, `general_choose` "Choose", `general_cancel`, `general_save`; the summary is `FormErrorSummary`'s `shared_fieldsNeedAttention_*`.
- **R5.5 (`f10-j*`, list Data tab):** new `editors_listItems` "Items", `editors_listItemsHelp` "Editors see each item's name; its value is what is stored. Items with no name are left out when you save.", `editors_listNewName` "New name", `editors_listNewValue` "New value", `editors_valueOf` "Value of {0}". Change `editors_listManualData` "Manual Data" → "Manual data", `editors_listChooseDataSource` "Choose available data sources:" → "Data source", `editors_addItem` "Add Item" → "Add item", `shared_countriesSource` "Countries Data" → "Countries data". `editors_listItemsSource` "Where the items come from" is now a visible label.
- **R1.8 (panel chips and sub lines):** `editors_textbox` "Textbox" → "Text box", `editors_numeric` "Numeric Text Field" → "Numeric text field"; the full list of editor names is in `../types/README.md`.
