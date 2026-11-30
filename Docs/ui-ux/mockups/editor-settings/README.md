# ZauberCMS design, batch 6: F10 editor settings forms (item 10) and the feature-not-present list (item 11)

> **Status (30 Nov 2026 review):** what must be redrawn before a build, and why, is in [REVIEW.md](../../REVIEW.md) and the M-tasks in [ROADMAP.md](../../ROADMAP.md). Superseded and deferred pages are in the `*-superseded/` and `*-deferred/` folders.

Each of the 17 settings forms in `ZauberCMS.Components/Editors/Settings/` (read from a read-only clone at `fee5f1f`) is drawn with exactly the fields, controls and defaults its razor file and model define. None is invented. Each one sits in the side panel that a property row's Settings button opens, over the Article design view (the batch 4 / s06 / t01 surface).

## Layout
| Path | What |
|---|---|
| `css/zauber-b6.css` | Settings controls: ListBox, CheckBoxList, list and tag editors, SelectBar, date, colour and icon pickers, crops, HtmlEditor |
| `html/`, `png/` | 38 HTML, 76 PNG. The 18 forms other than `f10-n` were re-rendered on 30 Nov after the sentence "There are no shared data types." was removed (B9 dropped by Lee, 19:14); Design's before copies stay in Design Manager's working folder |
| `FLAGS.md`, `FEATURE-NOT-PRESENT.md` | Flags, and the item 11 list |

The shared editor surface is not duplicated here: the pages link the existing `../css/zauber-surface.css`, `../css/zauber-components.css`, `../vendor/`, `../blocklist/css/zauber-blocks.css`, `../screens-05-12/css/zauber-screens.css` and batch 4's `../types/css/zauber-types.css` (Design's batch 6 copy of it is unchanged). No photos are used. Design's SCREENS.md changes are applied in `../../SCREENS.md`. The build, render and QA scripts stay in Design Manager's working folder and aren't in the repo.

## Pages (each in light and dark)
| Page | Settings class | Fields |
|---|---|---|
| `f10-a-content-picker-settings` | ContentPickerPropertySettings | Max allowed items; Content types (vertical CheckBoxList); Root content only. Replaces t03-a (superseded, `../types/html-superseded/`). |
| `f10-b-block-list-settings` | BlockListEditorSettings | Stylesheets (ListEditor); Allowed element types (ListBox) |
| `f10-c-code-editor-settings` | CodeEditorPropertySettings | Editor height (200); Default language (25 languages) |
| `f10-d-colour-theme-picker-settings` | ColourThemePickerPropertySettings | Add colour (colour picker); swatches that remove on select |
| `f10-e-date-picker-settings` | DatePickerPropertySettings | Starting date; Max end date; Show time only; Inline calendar |
| `f10-f-editor-notes-settings` | EditorNotePropertySettings | Title; Note (HtmlEditor); Background colour + Clear; Icon; Show inline |
| `f10-g-google-map-picker-settings` | GoogleMapsPropertySettings | Latitude; Longitude; Zoom level (0–20) |
| `f10-h-image-cropper-settings` | ImageCropperPropertySettings + ImageCropDefinitionsEditor | Crops: alias, width and height (px), delete; Add crop |
| `f10-i-checkbox-list-settings` | ListPropertySettings, Settings tab | Amount allowed |
| `f10-j-checkbox-list-data` | ListPropertySettings, Data tab | Manual data / Datasource; name and value rows with + / − |
| `f10-k-media-picker-settings` | MediaPickerPropertySettings | Max allowed items; Media types (11, CheckBoxList); Focal point per item; Crops |
| `f10-l-numeric-settings` | NumericPropertySettings | Min; Max; Increment step; Placeholder; Format; Align right |
| `f10-m-rating-settings` | RatingPropertySettings | Amount of stars (5) |
| `f10-n-rich-text-editor-settings` | RichTextEditorSettings | 26 toolbar switches |
| `f10-o-tags-settings` | TagPropertySettings + TagEditor | Allow tag editing; Tags |
| `f10-p-textbox-settings` | TextContentSettings | Max length |
| `f10-q-tinymce-settings` | TinyMcePropertySettings | TinyMCE API key; Show menu bar; Choose menu bar (ListBox); Choose toolbar items (ListBox) |
| `f10-r-zauber-rte-settings` | ZauberCMSEditorSettings | Height; Toolbar layout (Full / Minimal); Allow Base64 upload |
| `f10-s-mobile-390-numeric-settings` | NumericPropertySettings at 390 | |

## Decisions and self-critique
- **One finished form per class.**
  - Shared forms are drawn once: the list settings serve Checkbox, Dropdown and Radio button lists; the text settings serve Textbox and Text area.
  - Multi-selects are today's ListBox, not chips (T1).
  - Footers are Cancel + Save, as `AdminFooterActions`.
- **Weak spots.**
  - The 26-switch RTE form is long and repetitive. It's faithful to today, but a grouped layout would read better; that would be a proposal, not drawn.
  - The Data tab's Datasource view isn't drawn as its own state.
  - Article's Content tab doesn't show every property named in these panels. They're on its other tabs.
- **Real-code findings:** the Google Maps default longitude sign, and the RTE "Images" row that isn't localised (FLAGS R1, R2).

## QA (final run)
- Tag balance 38/38. Contrast WCAG 2.2 AA, light and dark: 0 fails. Tap targets at 390 and 375: 0 under 44px, **including the header logo**, now 44×44 after the main fix.
- The eye check covered every form in light, dark and mobile. Fixes after the first pass:
  - The Data tab lost its invented "Items" label.
  - Swatch remove icons sit on a solid disc (contrast was 1.32:1).
  - Mobile numeric arrows are 44px.
- **Shared surface:** every file the pages link is byte-identical (sha256) to the copy in `Docs/ui-ux/mockups/`; Design's token sync check passed.

## Rebuild
The build, render and QA scripts stay in Design Manager's working folder and aren't in the repo.
