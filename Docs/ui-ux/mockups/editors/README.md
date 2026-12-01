# Batch 10: property editors (M3.6, M3.9, M6.6)

The mock-ups that R3.17–R3.19 build every property editor from (E01–E14): each editor in a property row as the content
workspace draws it, in its default, focus, error and read-only states, and the panels and dialogs it opens. R6.6 builds
the media picker panel from the E05 grid pages. Drawn 1 Dec 2026, with the M3.9 states and the M6.6 media picker the
same day. All approved by Lee under L-8 on 1 Dec (M3.6, M3.9, M6.6).

Every page is light and dark: 38 pages, 76 HTML and 76 PNG (@1x). Render with `../src/render.py` (`../src/README.md`).
**Frozen (Lee, 1 Dec; RV-47):** after the design-track commit these pages are the frozen record of the approved design.
A later change to `mockups/css`, `tokens/` or the app's CSS never means re-rendering the PNGs. Only a screen whose
design changes gets its own pages redrawn and rendered (`../src/README.md`).
The HTML pages are the source. `mobile-390` pages render at 390×844; the state sheets at full page height. E01–E03 sheets
put two states on a line (Default and Focus, Error and Read-only, 640px each); E04–E14 one state per line, full width.
Each cell names the code it is drawn from.

## Pages

| Pages | Screen | Task | Shows |
|---|---|---|---|
| `e01-a-text-numeric-switch-rating-states` | E01 | M3.6 → R3.17 | Text, text area, numeric, switch, rating; the counter "46 / 70" |
| `e01-b-mobile-390-editors` | E01 | M3.6 | Rows stacked at 390, 44px targets, one field in error |
| `e02-a-choice-and-tags-states` | E02 | M3.6 | Dropdown (always several, as chips; "Max allowed" under the box), checkbox list with a filter and Select all, radio list, tags with Edit tags |
| `e03-a-date-and-colour-states` | E03 | M3.6 | Date (the calendar button), colour (swatch and hex), colour theme (swatches with a tick) |
| `e04-a-content-picker-states` | E04 | M3.6 → R3.17 | Picked cards with handle, up and down, open, remove; a "Draft" badge; Add content as a dashed placeholder; at the maximum; a single pick with Replace |
| `e04-b-content-picker-panel` | E04 | M3.6 → R3.19 | The panel searched: results replace the tree, "3 items match.", checkboxes, "2 of 3 chosen"; Cancel, Choose |
| `e04-c-mobile-390-content-picker-panel` | E04 | M3.6 | The panel's tree as a sheet at 390 |
| `e04-d-content-picker-types-not-allowed` | E04 | M3.9 → R3.19 | The panel for Author (a picker of one; Person pages only): every other page greyed out, the line above the tree says why, Amara Okafor chosen; Cancel, Choose |
| `e05-a-media-picker-states` | E05 | M3.6 → R3.17 | Image and PDF cards, Crop, a single pick with Replace |
| `e05-b-media-picker-panel` | E05 | M6.6 → R6.6 | The grid picker: Media \| Upload tabs, Search, the folder path "Media / Projects / Hackney", 2 folders and 8 files as cards, the property's 3 picks chosen and 1 new, "4 of 6 chosen", one card focused; Cancel, Choose |
| `e05-c-crops-panel` | E05 | M3.6 | A pick's crops: focal point, "Use the media item's focal point", the gallery crop; Done |
| `e05-d-multiple-upload` | E05 | M3.6, M6.6 → R6.6 | The Upload tab in the grid picker: Select folder (Hackney), the drop zone, "These files weren't added" with the reason, the queue "Uploading 3 files to Hackney" (Uploaded, Uploading…, Waiting; never a %); footer "4 of 6 chosen", Cancel, Choose. Files upload on drop: no staged list, no Clear, no Upload |
| `e05-e-media-picker-search` | E05 | M6.6 → R6.6 | Searched for "hackney": "3 items match.", the results as cards (the folder and two files, the match in bold), the path hidden, "4 of 6 chosen" kept |
| `e05-f-media-picker-at-maximum` | E05 | M6.6 | 6 of 6 chosen: the unchosen files greyed out (`aria-disabled`), the line "You can pick up to 6 items: remove one to pick another."; folders still open |
| `e05-g-mobile-390-media-picker` | E05 | M6.6 | The panel as a full-screen sheet at 390, two cards a row |
| `e05-h-media-picker-states` | E05 | M6.6 → R6.6 | Loading (skeleton cards); an empty folder ("Events is empty", "Upload files to it from the Upload tab."); no matches; could not load (Retry, choices kept); a picker of one, images only (a PDF greyed with the hint, no count); folders that can be chosen (the corner checkbox chooses, the card opens) |
| `e05-i-media-picker-tree-panel` | E05 | M3.6 → R3.17 | Today's panel, restored from the approved `e05-b` before M6.6 (title "Choose media, today's tree"): Media and Upload tabs, the tree, one click picks. R3.17's picture until R6.6 |
| `e06-a-image-cropper-states` | E06 | M3.6 → R3.17 | The image with its focal point and the crops beside it (inline, no panel); the focal point focused; editing a crop; error; read-only |
| `e06-b-image-cropper-missing` | E06 | M3.9 → R3.17 | The image is no longer in the media library: the warning alert, the stored address, Change image and Remove image, a tile where the image was; and read-only |
| `e07-a-rich-text-states` | E07 | M3.6 → R3.18 | The tools a site switched on, the focus ring round the whole editor, error, read-only, every tool wrapping |
| `e07-b-insert-link` | E07 | M3.6 → R3.18 | Insert link, Content tab: the tree, the chosen page as a card; Cancel, Add |
| `e07-d-insert-link-manual` | E07 | M3.6 | Manual tab: URL, Link text, Title, Target, Rel; Cancel, Add |
| `e07-c-insert-media` | E07 | M3.6 | Insert image: the media tree; Close |
| `e08-a-tinymce-zauber-code-states` | E08 | M3.6 → R3.17 | TinyMCE, the ZauberCMS editor and the code editor: default, focus, error, read-only |
| `e09-a-navigation-states` | E09 | M3.6 → R3.17 | The items as a tree: default, focus, a row's "…" open (Create…, Sort children…, Delete), required error, read-only |
| `e09-b-navigation-item-editor` | E09 | M3.6 | The item panel for an item linked to a page; Cancel, Save |
| `e09-c-navigation-item-sort` | E09 | M3.6 | Sort items: Journal moved up, focus kept; Cancel, Save |
| `e09-d-mobile-390-navigation-item-editor` | E09 | M3.6 | A new item at 390, refused: the summary and two field errors |
| `e10-a-content-link-dialog` | E10 | M3.6 → R3.17 | Editing an existing link (Manual tab); Cancel, Update |
| `e10-b-switch-link-type-confirm` | E10 | M3.6 | "Switch to Content?" after typing in Manual (replaces `window.confirm`). M0.9: the shared confirm (title `type-title`) |
| `e11-a-list-dictionary-apikeys-states` | E11 | M3.6 → R3.17 | List, Dictionary and API key picker states; the key list open; a saved key the site no longer has |
| `e11-b-mobile-390-list-editor` | E11 | M3.6 | List and Dictionary at 390 |
| `e11-c-list-entry-refused` | E11 | M3.9 → R3.17 | A refused entry, its message under the box: a value already in the list; a key already used; no key; a key edited to one in use |
| `e12-a-icon-picker-states` | E12 | M3.6 → R3.17 | One button showing the icon: empty, chosen, focus, error, read-only |
| `e12-b-icon-dialog` | E12 | M3.6 | The icon panel searched for "arch" (16 matches); Close |
| `e13-a-maps-component-seo-states` | E13 | M3.6 → R3.17 | The map (incl. no API key), the custom component picker (list open), SEO full width (a long-title warning, the Sitemap tab). M0.9: the refused component picker shows its 2px danger edge |
| `e14-a-editor-notes-states` | E14 | M3.6 → R3.17 | The note inline, the panel button, focus (error and read-only don't apply) |
| `e14-b-editor-notes-dialog` | E14 | M3.6 | The note panel; Close |

`e07-b`/`e07-d` add a new link (footer "Add"); `e10-a` edits an existing one (footer "Update").

Stylesheets: every page loads `zauber-theme.css`, `../css/zauber-components.css`, `../css/zauber-surface.css` and
`../blocklist/css/zauber-blocks.css`; then `css/zauber-editors-a.css` (E01–E07) or `css/zauber-editors-b.css`
(E08–E14). The M6.6 pages (`e05-b`, `e05-d`–`e05-h`) add `css/zauber-editors-m66.css` (the grid picker's cards, search,
path and states), and `e05-d` also `../screens-05-12/css/zauber-media-views.css` (the refused list and the upload queue).
`e05-i` is the M3.6 page and loads `zauber-editors-a.css` only. They style only content inside rows, panels and sheet
cells. M0.9 (1 Dec) moved the shared parts into `../css/`: drawn focus and error on any control (`.is-focus`,
`.is-invalid`), the read-only value and card (`.zauber-ro`, `.zauber-card-ro`), chips (`.zauber-chips`), the confirm
(`.zauber-dlg`), the sheet layout (`.zauber-sheet*`, once the `zea-` and `zeb-` copies), the spinner (`.zauber-spin`)
and `.zauber-prop.is-full`. Still in this batch: the dashed Add, the open dropdown list (`.zeb-pop`), list editor rows,
the small alert (`.zea-alert-sm` beside `.zeb-alert-sm`) and the media card (`.zm6-card`); RV-47 says which look the build
uses where two batches differ (the dashed Add is `.zea-add`, the media card `.zm6-card`, list rows E11's `.zeb-list`).
Only `e10-b` and `e13-a` changed picture in M0.9.

## Decisions (Umbraco basis; ROADMAP decision register)
- **RV-33, E01–E07:** Add/Replace as a dashed placeholder; a "Draft" badge on a picked page; in the picker panel search
  results replace the tree, footer Cancel / Choose; types not allowed greyed out, not hidden; the cropper's crops beside
  the image, in the row; the link panel's main button "Add", the chosen page as a card; a colour's hex beside its swatch;
  the counter always "46 / 70" (guide §7.3, not Umbraco's "N characters left"); read-only as text.
- **RV-34, E08–E14:** the code editor's theme follows the admin's; a rich text editor shows focus and error on its whole
  frame; List and Dictionary add after the values with an outlined trash Remove; navigation Add as a dashed placeholder,
  icon and URL per row, removing an item asks first; the link dialog's "Update" and its switch confirm; the icon picker as
  one button, its panel an auto-fit grid; Sort items laid out as Sort children; navigation items stay a tree and API keys
  a dropdown; SEO full width by default.
- **M3.9 (Umbraco basis):**
  - **E04, types not allowed greyed out** (`e04-d`): Umbraco's content picker passes a `pickableFilter` of the allowed types
    (`documents/documents/components/input-document/input-document.context.ts:73-85`), and the tree item and the search
    result render `disabled` (`core/tree/tree-item/tree-item-base/tree-item-element-base.ts:231`,
    `core/picker/search/picker-search-result.element.ts:141-150`). A greyed page's caret still opens it. Umbraco gives no
    reason on the row; one line above the tree says why (guide §2 rule 1). A picker of one has no "up to" and no count, as
    Umbraco's single picker.
  - **E06, image missing** (`e06-b`): Umbraco's media picker tags a trashed item and keeps Remove
    (`media/media/components/input-rich-media/input-rich-media.element.ts:439-446`); here the cropper keeps Change image and
    Remove image and drops the stage and crops, which need the image.
  - **E11, a refused entry** (`e11-c`): the message under the box concerned, as Umbraco's multiple text string puts its
    validation message under the item (`core/components/multiple-text-string-input/input-multiple-text-string-item.element.ts:90-102`).
    No toast: nothing was saved (guide §6.7).
- **RV-41, E05 media picker (M6.6):** a grid of cards (a folder card opens, a file card chooses); search replaces the
  grid and hides the folder path, always across every folder; it opens with the property's picks chosen; items that
  can't be chosen are greyed with a hint, not hidden; an allowed folder is chosen by its corner checkbox; the folder path
  is a breadcrumb in the body; Show more, 100 at a time; footer Cancel / Choose. The maximum is enforced in the panel,
  greyed and explained, where Umbraco only checks the property afterwards. The Upload tab uploads on drop, as the folder
  view does.
- **RV-47, shared CSS and frozen pages:** the classes in `../css/` are the spec; where two batches still draw one thing
  two ways, RV-47 names the look the build uses.
- **Guide §6.2:** switches stay for stored true/false values; `aria-invalid` only where the control's role supports it
  (pickers, colour, swatch and checkbox groups take `aria-describedby` only).

## Build notes (what the code must change to match)
- **R3.17, E01–E07:** the counter replaces "Max Length: 70" (`editors_maxLength`) and is the input's description; the
  dropdown's "Max allowed" sits under the box; Edit tags is a small text button with an icon; the media picker keeps
  today's tree, restyled as `e05-i` (one click picks), and its Upload tab keeps today's flow with the button "Upload",
  not "Save", until R6.2 and R6.6 make it upload on drop (`e05-d`). `03` draws things these editors don't have (a
  switch's side text, typing new tags, a date with a time, the rich text Paragraph and Quote): build from these pages.
  The media card's folder path is gone from every page (M3.9): nothing loads it.
- **R3.17, E08–E14:** TinyMCE read-only as sanitised HTML (today a greyed toolbar, `TinyMceProperty.razor:16`), its skin and
  `content_css` from the admin theme (`:65-69`), the focus ring on its container; the ZauberCMS editor starts in the admin
  theme (`ZauberCMSEditorProperty.razor:63-64`), read-only as text (`:17`); the code editor `vs-dark` in dark
  (`CodeEditorProperty.razor:109`), read-only as monospace text (`:78-87`). Navigation: page and link icons (today
  `note_add` and `description`, `NavigationProperty.razor:206`), the URL after the name, each row's "…" and "+" as R2.6 in
  its own template, the menu Create…, Sort children…, a separator and a red Delete that asks first; Sort hidden with no
  items; the item panel's Choose content and Remove on the URL row (`NavigationItemEditor.razor:23-32`); "ID: {0}" becomes
  "Linked to a page: the URL follows the page when it moves."; the caller passes the panel's subtitle
  (`NavigationProperty.razor:135` passes the alias today). List and Dictionary: the add row after the values with a
  labelled Add, an outlined trash Remove, Key and Value captions. The API key and map warnings use the warning alert. The
  icon picker is one button with the icon and its name. SEO: tabs on top (`SeoProperty.razor:9`), `TailwindAlert` → the
  warning alert. `ContentLinkDialog.razor:196`'s `window.confirm` → the confirm (`e10-b`).
- **R3.17, M3.9:** the image cropper whose media item is gone (`_missing`, `ImageCropperProperty.razor:234-252`) shows
  `editors_imageCropperMissing` in the warning alert (today plain help, `:15-18`) and draws neither the stage nor the crops
  (today the stage loads the stored address, a broken image once the file is gone). List and Dictionary say why an entry is
  refused, under its box, with `aria-invalid` and `aria-describedby`, and keep what was typed (today `ListEditor.razor:58` and
  `DictionaryEditor.razor:49-59, 82-88` drop it silently); typing clears the message.
- **R3.17 bugs:** `NumericProperty.razor:51` shows 0 for an empty value; a required switch passes once turned off (it must
  be on, as Umbraco's mandatory toggle).
- **R3.17, for Lee at the M3 review:** the SEO meta description's warning over 160 can't show (its box stops at 160,
  `SeoProperty.razor:45` against `:46-51`); the map loads without an API key and Google shows its own error
  (`GoogleMapsProperty.razor:19`; drawn as it is on `e13-a`); the editor note's custom background colour is an inline
  `!important` literal that fails contrast in dark (`EditorNotesProperty.razor:83-86`; `e14-*` draw the accent tint).
- **R3.18:** Insert link's main button "Add" ("Update" for an existing link); Insert image has no alt text or size, as
  today.
- **R3.19:** multi-choose replaces one click adds one (`ContentPickerProperty.razor:116-165`); types not allowed greyed out
  (`e04-d`), in the tree and in search results, replacing the `editors_contentTypeNotAllowed` toast (`:138-145`). Only root
  content (`OnlyRootContent`) greys out the pages below the top level the same way, its hint the reworded
  `editors_pickRootContentOnly`, replacing that toast (`:147-153`).
- **R6.6:** the media picker panel becomes Umbraco's grid with search and multi-choose, as `e05-b`, `e05-e`–`e05-h`;
  until then R3.17 restyles today's tree (`e05-i`). The Media tab of `MediaTreeWithUpload` becomes search (debounced,
  names, every folder, not deleted), the folder path as a breadcrumb opening at "Media", a grid of cards (a folder opens;
  a file toggles `aria-pressed`), Show more (100), and the footer "{n} of {max} chosen", Cancel, Choose. It opens with
  the property's picks chosen; Choose keeps existing picks' crops and focal points and appends new ones in click order;
  Cancel, Close and Escape change nothing. At `MaxAllowed` the unchosen files are `aria-disabled` with the
  `editors_pickerFull` line; a picker of one moves the choice and shows no count. Types outside `AllowedMediaTypes` are
  greyed with a hint, replacing the `editors_pickMax` and `editors_mediaTypeNotAllowed` toasts
  (`MediaPickerProperty.razor:148-152, 157-163`); folders can be chosen only when Folder is allowed. The Upload tab
  (`e05-d`) keeps Select folder and uploads on drop, R6.2's mode, then shows that folder on the Media tab with the new
  files chosen up to the maximum (not drawn).

## Not drawn or left out
- **Elsewhere:** the SEO property's checker tab (M7.9, R7.5).
- **Not drawn (R6.6):** the Media tab after an upload on the Upload tab (the folder shown, the new files chosen).
- **Not in this programme unless Lee adds them** (ROADMAP SB23–SB25): reordering List and Dictionary values by drag; the
  icon picker's clear, current-icon mark and colour; searching the map and dragging its marker.
- The List editor's style is settled (M7.10, RV-43): Global settings' lists and API keys use E11's rows, an outlined
  trash Remove and Add last (`../screens-05-12/s11-a`, `../admin/p06-*`).
- `e08-a` draws TinyMCE's "Build with TinyMCE" link because TinyMCE shows it.

## Strings

New or changed `.resx` keys for R3.17–R3.19, from these pages. R1.8 takes the sentence-case and wording changes; new
keys come with their task.

- **R3.17, E01–E07:** new `editors_characterCount` "{0} / {1}", `editors_characterCountLabel` "{0} of {1} characters"
  (replaces `editors_maxLength`), `editors_switchOn`, `editors_switchOff`, `editors_ratingValue`, `editors_datePickerOpen`
  "Choose a date", `general_openNamed` "Open {0}", `editors_dropFilesHere` "Choose files to upload or drop them here",
  `editorDialogs_selectedContent` "Selected". Sentence case: `editors_addContent`, `editors_replaceContent`,
  `editors_addMedia`, `editors_replaceMedia`, `editors_chooseContent`, `editors_chooseMedia`, `editors_editTags`,
  `editors_insertLink`, `editors_selectFolder`, `editorDialogs_linkText`. Optional: UK spellings in `radzen_*`.
- **R3.17, E08–E14:** new `editorDialogs_navigationItemLinked` "Linked to a page: the URL follows the page when it moves.",
  `editorDialogs_switchToContentTitle` "Switch to Content?", `editorDialogs_switchToContentBody` "The URL and link text you
  typed are cleared.", `editorDialogs_switchToContent` "Switch to Content", `editors_chooseIconCurrent` "Choose an icon.
  Current icon: {0}". Change `editorDialogs_navigationItemSortOrderDescription` to "The position of this item in the
  tree.". Sentence case and full stops: Add item, Sort items, Navigation item, Sort order, Open in new window, Choose
  content, Link text, Choose icon, Search icons, Insert link, Sort children…, the SEO labels, the editor names.
  `shared_addValuePlaceholder` is unused.
- **R3.19:** new `editors_pickerPanelFor` "For {0}", `editors_pickerPanelMax_other` "up to {0}", `editors_pickerChosen_other`
  "{0} of {1} chosen".
- **R3.19, M3.9:** new `editors_pickerTypesNotAllowed` "Greyed-out pages are of a type that can't be chosen here." (`e04-d`);
  `editors_pickRootContentOnly` "You can only pick content at the root of the tree" → "Only pages at the top level can be
  chosen here." (the same hint, for Only root content); `editors_contentTypeNotAllowed` is no longer used.
- **R3.17, M3.9:** `editors_imageCropperMissing` as it is, in the warning alert (`e06-b`). New `shared_valueInList` "{0} is
  already in the list", `shared_keyTaken` "There is already a key named {0}" (the wording of `settings_apiKeyNameTaken`),
  `shared_keyRequired` "Enter a key for this value" (`e11-c`).
- **R6.6, the grid picker** (`e05-b`, `e05-e`–`e05-h`): new `editors_searchMedia` "Search media", `editors_folderPath`
  "Folder path", `editors_mediaSearchHint` "Search looks at names only. Try fewer words.",
  `editors_mediaTypesNotAllowed` "Greyed-out files are of a type that can't be chosen here.", `editors_mediaFolderEmpty`
  "{0} is empty", `editors_mediaFolderEmptyHint` "Upload files to it from the Upload tab.", `editors_chooseNamed` "Choose
  {0}". Reused from R3.17 and R3.19: `editors_pickerPanelFor`, `editors_pickerPanelMax_other`,
  `editors_pickerChosen_other`, `general_openNamed`; existing `editors_pickerFull_other`, `shared_chooserMatches_other`,
  `shared_chooserNoMatches`, `general_removeNamed`, `general_close`, `general_folder`, `general_upload`,
  `editors_mediaType*`; could not load is `shared_loadFailed`, `shared_errorDetailsInLog` and `general_retry` (R3.3).
  `editors_chooseMedia` "Choose Media" → "Choose media". No longer used after R6.6: `editors_pickMax`,
  `editors_mediaTypeNotAllowed`.
- **R6.6, the Upload tab** (`e05-d`): R6.2's upload keys (`media_filesNotAdded`, `media_fileRefusedRow`,
  `media_uploadQueue_*`, `media_uploadStatus_*`, `media_uploadWaiting`, `media_uploadBusy`, `media_uploadDone`, Core
  `media_fileTooLargeLimit`, the changed `media_fileNotAllowed`; listed in
  [`../screens-05-12/README.md`](../screens-05-12/README.md)), with the existing `editors_selectFolder` and
  `editors_chooseFiles` and R3.17's `editors_dropFilesHere`. `editors_mediaSaved_other` "{0} Media Saved" → "{0} files
  uploaded", with a new `editors_mediaSaved_one` "{0} file uploaded". Nothing is staged, so there is no Clear and no
  Upload button text.
