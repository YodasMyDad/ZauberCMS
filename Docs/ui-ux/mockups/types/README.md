# ZauberCMS design, batch 4: content types, element types and compositions

> **Status (1 Dec):** approved by Lee under L-8 ([ROADMAP.md](../../ROADMAP.md), "Mock-ups pre-approved"), with the 1 Dec redraws and new pages of M5.1–M5.9 and the M2.6 sidebars. The calls behind them are RV-10, RV-16, RV-38, RV-39 and RV-46 in the ROADMAP decision register. Superseded pages are in `html-superseded/` and `png-superseded/`. The pages are now the frozen record of the approved design (RV-47, [`../src/README.md`](../src/README.md)).

Part B of the 30 Nov brief; batch 7 added on 30 Nov, M5 on 1 Dec. The list settings and editor settings forms are in [`../editor-settings/`](../editor-settings/README.md); the type editor's Design and Reorder views are also drawn as `../screens-05-12/` `s06-a` and `s06-b` (one design with `t01-a`, M5.1).

## What's here

```
mockups/types/
  README.md                 this file
  FLAGS.md                  backend scope (B8+), Radzen flags (T1–T7), decisions, token fix
  css/zauber-b7.css         batch 7: styles only for content inside the shared surface
  css/zauber-types.css      styles only for content inside cards and panels (no surface restyling, except the 390 viewbar rule, FLAGS T3);
                            the property row CSS lives in ../screens-05-12/css/zauber-screens.css (shared with s06)
  css/zauber-types-m5a.css  1 Dec, M5.1, M5.6, M5.7, loaded last: the alias states, the grouped editor picker, the no-settings slot, reorder
  css/zauber-types-m5b.css  1 Dec, M5.2–M5.5, M5.8, M5.9, loaded last: create, folder, move, refusals, import, validation, removal warnings, reorder at 390
  html/  110 files          55 current pages x light/dark
  png/   110 files          @1x (@2x made on demand, not committed)
  html-superseded/  10 files  the 5 batch 4 pages replaced by batch 6 and 7 (moved here in the 30 Nov review)
  png-superseded/   20 files  their @1x and @2x
```

The shared editor surface is not duplicated here: the pages link the existing `../css/zauber-surface.css`, `../css/zauber-components.css`, `../vendor/`, `../blocklist/css/zauber-blocks.css` and `../screens-05-12/css/zauber-screens.css`; the import pages and `t34-a` also link `../editors/css/zauber-editors-a.css`, and `t31-a` links `../workspace/css/zauber-flows.css`. The one photo comes from `../screens-05-12/assets/`. Design's build, render and QA scripts, the queued SCREENS.md changes (already applied to `../../SCREENS.md`) and the guide patch (applied to `../../UI-UX-GUIDE.md`) stay in Design Manager's working folder.

**M0.9 (1 Dec), the shared-CSS pass:** the sidebar group captions (`.zauber-group-head`, `.zauber-group-actions`) moved from `zauber-types-m5a.css` and `zauber-types-m5b.css` to `../css/zauber-components.css`, with the confirm (`.zs-dlg` → `.zauber-dlg`; the `.ztb-dlg` inset and `t11-a`'s and `t11-b`'s inline `padding-left:72px` → `.zauber-dlg-inset`), the drawn focus and error (`.rz-button.is-focus`, `.ztb-invalid` → `.is-focus`, `.is-invalid`) and the open "…" (`.is-open`). `.no-tabs` is gone: one header without tabs, the plain row, in `../css/zauber-surface.css` (`t20-a`'s strips now take their natural height; its picture changed). A header without Actions keeps its right-hand gap from the same file, so the empty `.zauber-ws-actions` slots were removed from `t30-a`, `t30-b`, `t30-c`, `t30-f` and `t35-d`. `zauber-types.css`'s `.zt-c .rz-button` colour no longer uses `!important`.

## Pages

Aligned on 1 Dec (every page): the Structure sidebar is `../shell/html/b06-a`'s (M2.6): no "…" or "+" on the section header; each group caption (Content types, Element types, Compositions) has its own "…" and "+"; types and folders in name order; "+" on folders only. The sample tree is b06-a's plus Journal and FAQ item: Content types: Article, Home, Journal, Pages ▾ (Contact, Landing page), Project · Element types: Cards ▾ (Link card), FAQ item, FAQ section, Hero, Text · Compositions: Archive (an empty folder), Page header, SEO. Extras only where a page needs them (`t36-f`'s imported Event). Every page behind a panel is the redrawn `t01-a`.

| Page | Screen | Task | What it shows |
|---|---|---|---|
| t01-a-type-design | F02, F09 | M5.1 → R5.1, R5.2 | Article, Design view: tabs Content, Media, SEO, Display (the sample tab "Settings" renamed, RV-38); real property rows: name inline, alias under it, the editor chip with the resx name and the full alias (`ZauberCMS.Textbox`), "Pattern: ^.{0,160}$" under Validation, the code's row labels; an inherited row from Page header. One design with `s06-a` |
| t01-b-type-empty-tab | F02 | M2.6 (aligned) → R5.2 | Article with a new empty "Downloads" tab (the old "Settings" tab is now Display, which holds properties): "This tab has no properties. Add a property, or delete the tab.", Add property, Delete this tab (it opens `t33-a`'s confirm) |
| t02-a-editor-picker (superseded, `html-superseded/`) | F08 | — | **Replaced by `t02-a-editor-picker-categories-B10`** (batch 7, B10). Add property panel: search, "19 editors", list with active row |
| t02-a-editor-picker-categories-B10 | F08 | M5.1 → R5.4, R5.14 | Add property: the RV-10 groups (Common, Lists, Media, Pickers, Rich content, Structure), groups and editors in name order under plain headings, no counts; each editor a button with its icon, name and description; the search focused, placeholder "Search"; no group dropdown, no count line, no arrow-key hint, no crumbs (one panel). The B10 marker sits on the first group heading |
| t02-b-editor-picker-search (superseded, `html-superseded/`) | F08 | — | **Replaced by `t02-b-editor-picker-search-B10`** (batch 7, B10). Search "picker": "4 of 19 editors" |
| t02-b-editor-picker-search-B10 | F08 | M5.1 → R5.4, R5.14 | Search "picker": the 9 name matches in 2 groups (Media: Media picker; Pickers: 8), the status "9 items match."; True/false is gone (it matched only by its description) |
| t03-a-property-editor-settings (superseded, `html-superseded/`) | F09, F10 | — | **Replaced by `f10-a`** (batch 6, [`../editor-settings/`](../editor-settings/README.md); FLAGS S1). Author (Content picker) settings: content types (chips), max items, root only. Re-rendered 30 Nov without the sentence "There are no shared data types." (B9 dropped by Lee, 19:14) |
| t03-b-property-validation | F11 | M5.1 (aligned) → R5.5 | Value required, required message, pattern preset + regex, pattern message; footer Cancel / Done |
| t03-c-change-alias | F11 | M5.1 (aligned) → R5.5 | Warning, alias field; footer Cancel / Change alias |
| t04-a-add-tab | F07 | M5.1 (aligned) → R5.2 | Tab name, sort order; footer Cancel / Add tab |
| t04-b-move-to-tab | F07 | M5.1 (aligned) → R5.2 | Move Author to another tab: Content (current tab, disabled), Media (chosen), SEO, Display: every non-system tab, composition tabs too (`ZC/Admin/StructureSection/ContentTypeEditor.razor:989-992`); footer Cancel / Move |
| t04-c-edit-tab-delete | F07 | M5.3 → R5.2, R5.17 | The Edit tab panel for Display ("Edit tab: Display", sub Article; Tab name, Sort order 4): **Delete tab** (danger text, delete icon) at the start of the footer, apart from Cancel and Save at the end; it opens `t39-d`. Left out on a composition's tab |
| t04-d-edit-empty-tab-delete | F07 | M5.3 → R5.2 | The same panel for the empty "Downloads" tab (Sort order 5): Delete tab opens `t33-a` |
| t05-type-structure-permissions | F03 | M5.1 → R5.6 | Journal: allowed at root, allowed child types (chips, T1), list view; no child count |
| t06-type-templates | F04 | — | **Batch 7 (overwritten in place):** Allowed views as today's `RadzenListBox` (Multiple, filter, Select all, 250 px), real label and description; "no template editor" note |
| t07-a-type-settings | F05 | M5.1 → R5.6 | Compositions as today's `RadzenListBox`, Is element type with its On/Off text, Details ("Created" with the date, no "by") |
| t07-b-element-type-settings | F05 | M5.1 → R5.6 | FAQ item (Design and Settings only): Compositions as t07-a's ListBox (none ticked), Is element type, Preview image, Block label, Details. No label preview row |
| t08-a-composition-design (superseded, `html-superseded/`) | F02 | — | **Replaced by `t08-a-composition-design-B8`** (batch 7, B8). SEO composition, Design: info note, rows with sort order |
| t08-a-composition-design-B8 | F02 | M2.6 (aligned) → R5.12 | SEO composition, Design: full aliases, the code's row labels, no "Max 60/160 characters" lines; "Used by 4 content types" in the header links to the list on Settings (B8) |
| t08-b-composition-settings-B8 | F05 | M5.1 → R5.12 | SEO, Settings: Details ("Created", no "by"), then "Used by 4 content types", each type a link with its page count ("1 page", "23 pages") (B8) |
| t09-structure-info | F01 | M2.6 (aligned) | Structure section, Info tab |
| t10-a-mobile-390-type-design | F02 | M2.6 (aligned) | Type editor at 390: the Display tab, the rows as `t01-a` |
| t10-b-mobile-390-editor-picker (superseded, `html-superseded/`) | F08 | — | **Replaced by `t10-b-mobile-390-editor-picker-B10`** (batch 7, B10). Picker as a full-screen sheet at 390 |
| t10-b-mobile-390-editor-picker-B10 | F08 | M5.1 → R5.4, R5.14 | The grouped list as a 390 full-screen sheet; sub line "Choose its editor. You name it on the row." |
| t11-a-delete-composition-in-use-B8 | F13 | — (aligned) → R5.13 | Batch 7. Delete on a composition in use: the dialog names the 4 types and says to remove it from them first; one Close button, no red (B8) |
| t11-b-delete-composition-unused | F13 | — (aligned) → R5.13 | Batch 7. Not in use: today's confirm text, red Delete (can't be undone), plus "No content types use it." (B8) |
| t20-a-alias-states | F02 | M5.6 → R5.1, R5.2 | Sheet (1440, tall), five states with notes: a new type (the alias follows the name; name focused; no Actions), a saved type (locked), unlocked (a mono text box with the focus, an open-lock "Lock alias" button), a new property row (the alias follows), a saved property row (alias button focused → Change alias) |
| t20-b-type-alias-unlocked | F02 | M5.6 → R5.1 | Article, Design view: the header alias unlocked and being edited ("journalArticle") |
| t20-c-property-alias-follows | F02 | M5.6 → R5.2 | Article, Media tab: a just-added "Image credit" (Text box), name focused, the alias "imageCredit" following it |
| t21-a-property-no-settings | F09 | M5.7 → R5.2 | Article, Display tab: Featured (True/false) and Accent colour (Colour picker) without a Settings action, the slot kept so Move to tab and Delete line up with Related articles (Content picker), which has Settings |
| t30-a-create-content-type | F12 | M5.2 → R5.7 | A new content type "Event": icon tile with the "add" placeholder, name focused, alias `event` locked and following the name, empty description, four views, no Actions, one "Content" tab in the empty-tab state |
| t30-b-create-element-type | F12 | M5.2 → R5.7 | A new element type "Quote": Design and Settings only, one "Content" tab |
| t30-c-create-composition | F12 | M5.2 → R5.7 | A new composition "Social sharing" (`socialSharing`): Design and Settings, one "Content" tab, no "Used by" |
| t30-d-create-folder | F12 | M5.2 → R5.7 | The "Create folder" side panel ("in Pages"): one Name row (required), Cancel and "Create folder" |
| t30-e-folder-workspace | F12 | M5.2 → R5.7 | The folder "Pages" opened: a static folder icon, name, alias, no description, no view bar, Actions ▾, a Details card (Created, Last updated … by), Save |
| t30-f-copy-type | F12 | M5.2 → R5.7 | A copy of Article, unsaved: "Copy of Article", alias `copyOfArticle` following the name, every tab and property copied, the Page header composition kept, no Actions |
| t31-a-move-type | F13 | M5.3 → R5.16 | Move panel for Article: lede, "Only folders are listed: a type goes at the top level or in a folder.", The top level, then the folders only (Pages chosen), status line, Cancel and Move |
| t32-a-delete-type-in-use | F13 | M5.3 → R5.16 | Refused before any red confirm: "Article can't be deleted yet", 23 pages, 2 of them in the recycle bin, Close only |
| t32-b-delete-folder-with-types | F13 | M5.3 → R5.16 | "Pages can't be deleted yet": its two types as links with their kind, Close only |
| t32-c-delete-element-type-in-use | F13 | M5.3 → R5.16 | "Hero can't be deleted yet": the 3 pages with its blocks, each a link with its path and the block's state (Published, Draft, In the recycle bin), a line on "Draft", Close only |
| t32-d-mobile-390-delete-element-type-in-use | F13 | M5.3 → R5.16 | The same at 390: docked to the bottom, rows truncate with a tooltip, a full-width 44px Close |
| t33-a-delete-tab-confirm | F13 | M5.3 → R5.2 | The new empty "Downloads" tab: "Delete the Downloads tab?", "It has no properties. It goes from Article when you save.", Cancel, red Delete |
| t33-b-delete-property-confirm | F13 | M5.3 → R5.16 | A property added since the last save: "Delete Reading time?", "No page has a value for it yet. It goes from Article when you save." |
| t34-a-element-type-switch-refused | F05, F13 | M5.3 → R5.16 | Article, Settings: Is element type as the read-only value "Off" with "Article is used by 23 pages, so it can't become an element type." |
| t35-a-alias-clash-own | F02 | M5.5 → R5.19 | A refused save: "2 fields need correcting before this can be saved.", error counts on Media (1) and Display (1), the Media tab with the second "Hero image" (`heroImage`) in error under its name |
| t35-b-alias-clash-composition | F02 | M5.5 → R5.19 | The same save, Display tab, scrolled to "Meta title" (`metaTitle`) clashing with the SEO composition, focused |
| t35-c-alias-clash-two-compositions | F02 | M5.5 → R5.19 | The SEO composition's page: a new "Page header" (`pageHeader`) clashes with the Page header composition on Article; the SEO tab counts 1 |
| t35-d-type-alias-exists | F02, F12 | M5.5 → R5.19 | A new content type named "Article": the name box in error, the message under the header's alias line, the summary |
| t36-a-export-menu | F14 | M5.4 → R5.18 | Article's "…" in the tree: Copy…, Move…, Export (hovered), separator, Delete |
| t36-b-import-menu | F14 | M5.4 → R5.18 | The Content types caption's "…": Create content type…, Create folder…, separator, Import… |
| t36-c-import-panel | F14 | M5.4 → R5.18 | The Import panel, nothing chosen: lede, a drop zone ("Choose a file" / "or drop it here"), the file hint, Import disabled ("Choose a file first") |
| t36-d-import-file-chosen | F14 | M5.4 → R5.18 | The file read: a card with the type's icon, name, alias, kind and file name, Remove; Import enabled |
| t36-e-import-alias-refused | F14 | M5.4 → R5.18 | "Not imported": another type already has the alias `article` (a link to it); delete it or change its alias, then import again |
| t36-f-import-missing-compositions | F14 | M5.4 → R5.18 | Imported with warnings: the panel stays open with a warning listing the composition and folder the site lacks; Event is in the tree; Close only |
| t36-g-mobile-390-import-panel | F14 | M5.4 → R5.18 | The file card at 390, a full-screen sheet (the card's meta line wraps) |
| t38-a-mobile-390-reorder | F06 | M5.8 → R5.3 | Reorder at 390, scrolled to "Tabs and properties": a 44px handle, name over alias, a 52px sort box, 44px Up and Down; the composition row locked with its number; the tab strip hidden, "Done reordering" in the tools row; the Compositions card without number boxes |
| t39-a-remove-property-with-data | F13 | M5.9 → R5.17 | "Delete Body?": what saving deletes, 23 values on 23 pages and 86 blocks in them; "This can't be undone."; red Delete |
| t39-b-remove-composition | F13 | M5.9 → R5.17 | SEO unticked in Article's Compositions: "Remove SEO from Article?", its properties named, 41 values on 23 pages, "The SEO composition itself stays.", red Remove |
| t39-c-remove-composition-property | F13 | M5.9 → R5.17 | On SEO: "Delete Meta description?", the 4 types using SEO named, 31 values on 31 pages of those types |
| t39-d-remove-tab-with-data | F13 | M5.9 → R5.17 | Article, Display tab, under the confirm: "Delete the Display tab?", "The Display tab holds 3 properties: Featured, Accent colour and Related articles. They are deleted with the tab. When you save Article, these are deleted:", "56 values, on 23 pages", "This can't be undone.", Cancel (focused), red Delete. No blocks line: Display's editors hold no blocks. Opened from `t04-c` |

Not drawn: a 390 copy of `t20-*` and `t21-a` (the rules are the same; at ≤768 the empty Settings slot is 44px).

## Decisions (1 Dec, ROADMAP decision register)
- **L-8:** every page here is approved as drawn.
- **RV-10, editor picker groups:** Common, Lists, Media, Pickers, Rich content, Structure; plugins default to Common; search by name only.
- **RV-16, type editor:** a new type opens with one "Content" tab; no Settings action for an editor without settings; property and tab deletes ask first; the element-type switch is refused while in use; Export and Import.
- **RV-38, type editor (M5.1, M5.6, M5.7):** the alias follows the name while new and locks once saved; the lock button unlocks it in place; the picker's groups and editors in name order, plain headings, the focus in the filter; reorder hides Add tab; no Settings action, the slot kept; a single panel shows no crumbs; a chip shows the resx name in sentence case and the full alias; the sample tab "Settings" is now "Display".
- **RV-39, type flows (M5.2–M5.5, M5.8, M5.9):** Create folder is a side panel; Move lists folders only, and the top level; Export on every type's "…", Import… on each Structure caption's "…"; an existing alias is not imported over (a release note); warnings keep the import panel open. **A tab that holds properties can be deleted** after the counted confirm (`t39-d`), from Delete tab at the start of the Edit tab panel's footer (`t04-c`, `t04-d`), never on a composition's tab. Removing a composition warns with RB.5's counts. Is element type is read-only with its reason while in use. A type in use is refused, not deleted with its pages; Copy opens an unsaved copy.
- **RV-46, M2.6:** one Structure sample tree on every page (above).

## Real-facts basis (read from a read-only clone of the repo)

`ContentTypeEditor.razor` (views and their fields), `Dialogs/{ListContentTypeProperties,AddTab,ChangeTab}.razor`, `Admin/Shared/PropertyEditor.razor` (the row), `PropertyValidationSetting(s).razor`, `ChangeAlias.razor`, `Editors/Settings/*`, `StructureInfoDashboard.razor`, `Editors.resx` (editor names; shown in sentence case). Help copy follows the real strings, tightened. The 1 Dec pages add `MoveContentType.razor`, `ContentTypeReorder.razor`, `ItemChooser.razor`, `DeleteContentTypeContextMenu.cs` and `ContentService.{ContentTypes,ImportExport}.cs`.

## Rules kept

- Shared editor surface only; the committed folder wasn't written to while frozen (bytecode off).
- No checkboxes or bulk bars in main states (B7 parked); no Copy, Clipboard or Paste (B1 deferred).
- Only real ZauberCMS actions. The B8 and B10 pages keep their magenta marker (they are named for it); the 1 Dec pages carry none: their backend is in ROADMAP (RB.1, RB.2, RB.5, RB.7, RB.8).

## QA (all 36 pages, 30 Nov)

- **Contrast:** text scan in light and dark: 0 fails (AA, 4.5:1; 3:1 for large). Shared tokens: 104 pairs, 0 fails.
- **Tap targets:** t10-a and t10-b at 390 and 375, light and dark: all ≥44px; no horizontal scroll. The logo was listed at 44x44, but that was a rounding: it measured 43.56×44, which is under 44px and **not** a pass. It is fixed in `../css/zauber-components.css` (`min-width: 44px` at ≤768px) and now measures 44×44.
- **Tags:** balanced in all 36.
- **By eye:** every page at 1x in both themes; fixed along the way: chips stacking vertically, pattern dropdown, numeric steppers, description textarea clipping, the four-view bar overflowing at 390, the description textbox overflowing at 390, and the mobile picker count (it now shows all 19).

## QA (1 Dec)

- Every new and changed page: tags balanced, ids unique, no inline style except the frame's avatar, no `!important`, no horizontal scroll at 390, every control in a sheet, dialog or reorder list at least 44×44. Every redraw was pixel-diffed against a before render: only the intended regions changed. At ≤768 a property's alias button (`.zt-palias`, `css/zauber-types.css`) is at least 44px wide; `../admin/p12-e` loads it ("phone" was 35px wide), and its picture did not change (the button has no fill or border).
- In M0.9 one picture changed on purpose here: `t20-a` (the header strips without `.no-tabs`).

## s06 alignment (30 Nov, 18:03)

`../screens-05-12/` `s06-a` and `s06-b` were fixed to match t01 (the real row, no "Change editor"). The row CSS moved into the shared screens CSS. All 72 batch 4 PNGs were re-rendered afterwards and are pixel-identical to the previous renders. On 1 Dec M5.1 redrew `s06-a` with `t01-a` (one design) and `s06-b` (no tab strip in reorder, only "Done reordering", the real hint, no number box on compositions).

## Self-critique (weak spots)

1. **Superseded:** "Only one of the 17 editor settings forms is drawn". Batch 6 drew all 17 (`../editor-settings/`), with the block list settings redrawn in M4.1 and the list Data tab in M5.8.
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

**Editor groups. Superseded (RV-10, M5.1):** batch 7's six categories (Text; Lists and choices; Numbers and dates; Content and media; Colour, icons, maps and keys; Layout and page tools), its group dropdown and its "N of 29 editors" count are replaced. The groups are now, in name order: Common (Text box, Text area, Numeric text field, True/false, Rating, Tags, SEO); Lists (Checkbox list, Dropdown list, Radio button list, Simple list manager, Simple dictionary manager); Media (Media picker, Image cropper); Pickers (Content picker, Date picker, Colour picker, Colour theme picker, Material icon picker, Google map picker, API key picker, Custom component picker); Rich content (the three rich text editors, Code editor, Editor notes); Structure (Block list, Navigation tree). A plugin's editor defaults to Common.

### Batch 7 QA (30 Nov)
- **Contrast (WCAG 2.2 AA, light and dark):** 18/18 HTML, 0 fails.
- **Tap targets at 390 and 375:** t10-b, light and dark: 0 under 44 px, no horizontal scroll (logo included).
- **Tags:** 18/18 balanced.
- **Eye check:** all 9 pages at 1440 and 390, light and dark.
- **Shared surface:** every file the pages link is byte-identical (sha256) to the copy in `Docs/ui-ux/mockups/`; batch 7's copy of `zauber-types.css` is identical to this folder's, so the pages link it; Design's token sync check passed.

## Render
Render with `../src/render.py` (`../src/README.md`). The original build and QA scripts are not in the repo.

**Frozen (Lee, 1 Dec; RV-47):** after the design-track commit these pages are the frozen record of the approved design. A later change to `../css/`, `../../tokens/` or the app's CSS never means re-rendering the PNGs. Only a screen whose design changes gets its own pages redrawn and rendered (`../src/README.md`).

## Strings

New or changed `.resx` keys for the P5 Structure tasks (Components `Structure.resx` unless named). The pages show the wording. R1.8 takes the sentence-case and wording changes; new keys come with their task. The list Data tab's keys (R5.5) are in `../editor-settings/README.md`.

- **R5.1, R5.2 (alias):** new `structure_unlockAlias` "Unlock alias", `structure_lockAlias` "Lock alias", `structure_aliasLocked` "Alias is locked. Unlock to change it." (tooltip). The text box's name is `general_alias` "Alias" (exists).
- **R5.2 (rows and tabs):** new `structure_deleteTab` "Delete tab" (the Edit tab panel's footer, `t04-c`, `t04-d`); `structure_deleteThisTab` "Delete This Tab" → "Delete this tab". The row controls keep the code's labels: `shared_propertyName`, `shared_changeAliasOf`, `shared_editSettingsOf`, `shared_changeTabOf`, `shared_deleteNamed`, `shared_moveUpNamed` / `shared_moveDownNamed`, `shared_propertyActionsOf`, `shared_valueRequiredFor`, `shared_fullWidthFor`, `shared_propertyDescriptionOf`, `shared_descriptionPlaceholder`; the pattern line is `shared_validationPatternIs`.
- **R5.3 (reorder), used as they are:** `structure_reorderHint`, `structure_reorderCompositionsDescription`, `structure_reorderTabsAndProperties`, `structure_reorderDone`, `structure_reorderStarted`, `shared_propertyMoved`.
- **R5.4, R5.14 (editor picker):** new `structure_addPropertyHelp` "Choose its editor. You name it on the row." (the panel's sub line). `Editors.resx` groups: `editors_categoryCommon` "Common", `editors_categoryLists` "Lists", `editors_categoryMedia` "Media", `editors_categoryPickers` "Pickers", `editors_categoryRichContent` "Rich content", `editors_categoryStructure` "Structure". Used as they are: `general_search`, `structure_selectProperty`, `shared_chooserMatches_other`.
- **R1.8 (editor names on the picker and the chips, `Editors.resx`, sentence case):** `editors_textbox` "Text box", `editors_textArea` "Text area", `editors_numeric` "Numeric text field", `editors_trueFalse` "True/false", `editors_checkboxList` "Checkbox list", `editors_dropdownList` "Dropdown list", `editors_radioButtonList` "Radio button list", `editors_dictionaryManager` "Simple dictionary manager", `editors_listManager` "Simple list manager", `editors_imageCropper` "Image cropper", `editors_mediaPicker` "Media picker", `editors_apiKeyPicker` "API key picker", `editors_colourPicker` "Colour picker", `editors_colourThemePicker` "Colour theme picker", `editors_contentPicker` "Content picker", `editors_customComponentPicker` "Custom component picker", `editors_datePicker` "Date picker", `editors_googleMapPicker` "Google map picker", `editors_materialIconPicker` "Material icon picker", `editors_codeEditor` "Code editor", `editors_editorNotes` "Editor notes", `editors_radzenEditor` "Text editor (Radzen)", `editors_tinyMce` "Text editor (TinyMCE)", `editors_zauberEditor` "Text editor (ZauberCMS RTE)", `editors_blockList` "Block list" (was "Block List Editor"), `editors_navigationTree` "Navigation tree"; `editors_rating`, `editors_tags`, `editors_seo` unchanged. Descriptions: `editors_trueFalseInfo` "A true or false switch", `editors_radzenEditorInfo` "Radzen’s rich text editor", `editors_tinyMceInfo` "TinyMCE rich text editor", `editors_zauberEditorInfo` "ZauberCMS rich text editor, a modern Blazor-native editor".
- **R5.6:** `structure_isElementType` "Is element type", `general_lastUpdated` "Last updated" in sentence case.
- **R5.12:** new `structure_usedByPages_one` / `_other` "{0} page" / "{0} pages".
- **R5.7 (create, folder, copy):** new `structure_defaultTabName` "Content", `structure_createFolderIn` "in {0}", `structure_createFolderLede` "The new folder goes in {0}."; `structure_copyOf` "Copy Of {0}" → "Copy of {0}"; `structure_createContentType`, `…ElementType`, `…Composition`, `…Folder` and `contextMenus_create*` in sentence case ("Create folder").
- **R5.16 (move, refusals, Is element type, simple confirms):** new `structure_moveFoldersOnly` "Only folders are listed: a type goes at the top level or in a folder.", `structure_moveStatus` "{0} will be moved into {1}."; `structure_chooseWhereToMove` → "Choose where to move {0} to in the tree structure below."; `content_moveToRoot` "Move To Root" → "The top level". New `structure_deleteRefusedTitle` "{0} can't be deleted yet", `structure_typeInUsePages_one` / `_other` "{1} is used by one page." / "{1} is used by {0} pages.", `structure_typeInUseRecycled_one` / `_other` "It is in the recycle bin." / "{0} of them are in the recycle bin.", `structure_typeInUseHelp` "Delete those pages, and delete them from the recycle bin too, before you delete {0}.", `structure_folderNotEmpty` "{0} isn't empty. Move the types in it somewhere else, or delete them, first.", `structure_elementTypeInUse_one` / `_other` "Blocks of {1} are on one page." / "Blocks of {1} are on {0} pages.", `structure_elementTypeInUseHelp` "Remove those blocks first; a page in the recycle bin is deleted from there.", `structure_elementTypeInUseDraft` "Draft: the block is in the page's saved draft only.", `content_inRecycleBin` "In the recycle bin", `structure_kindContentType` "Content type", `structure_kindElementType` "Element type", `structure_kindComposition` "Composition". Is element type: `structure_isElementTypeLockedPages_one` / `_other` "{1} is used by one page, so it can't become an element type." / "{1} is used by {0} pages, so it can't become an element type.", `structure_isElementTypeLockedBlocks_one` / `_other` "Blocks of {1} are on one page, so it can't stop being an element type." / "Blocks of {1} are on {0} pages, so it can't stop being an element type.". Confirms: `structure_deleteTabTitle` "Delete the {0} tab?", `structure_deleteTabEmpty` "It has no properties. It goes from {0} when you save.", `structure_deletePropertyTitle` "Delete {0}?", `structure_deletePropertyNoValues` "No page has a value for it yet. It goes from {0} when you save.".
- **R5.17 (counted confirms):** new `structure_removalDeletes` "{0} has values on pages of {1}. When you save {1}, these are deleted:", `structure_removalValues_one` / `_other` "{0} value, on {1} page" / "{0} values, on {1} pages", `structure_removalValuesOfTypes_other` "{0} values, on {1} pages of those types", `structure_removalBlocks_one` / `_other` "{0} block in those values, with everything inside it" / "{0} blocks in those values, with everything inside them", `shared_cannotBeUndone` "This can't be undone.", `structure_removeCompositionTitle` "Remove {0} from {1}?", `structure_removeCompositionText` "Its properties, {0}, come off {1}. When you save {1}, these are deleted:", `structure_removeCompositionStays` "The {0} composition itself stays.", `structure_compositionPropertyRemoval` "{0} is on {1} content types: {2}. When you save {0}, these are deleted:", `structure_deleteTabHolds_one` / `_other` "The {0} tab holds one property: {1}. It is deleted with the tab. When you save {2}, these are deleted:" / "The {0} tab holds {3} properties: {1}. They are deleted with the tab. When you save {2}, these are deleted:" ({0} the tab, {1} the names, {2} the type, {3} the count).
- **R5.18 (export and import):** `ContextMenus.resx` new `contextMenus_export` "Export", `contextMenus_import` "Import…". New `structure_importTitle` "Import", `structure_importLede` "Import a type from a file exported from a ZauberCMS site. It goes into Content types, Element types or Compositions, as the file says.", `structure_importDrop` "or drop it here" (the button is `media_chooseFile` "Choose a file"), `structure_importFileHelp` "A .json file made by Export on a type's “…” menu.", `structure_importChooseFirst` "Choose a file first", `structure_importNotImported` "Not imported", `structure_importedWithout` "{0} was imported, without what this site doesn't have", `structure_imported` "'{0}' imported" (toast). Core: new `content_importAliasExists` "Another type on this site already has the alias {0}: {1}, in {2}. Delete it, or change its alias, then import again."; change `content_importCompositionNotFound` → "The composition {0} isn't on this site, so {1} doesn't use it.", `content_importParentNotFound` → "The folder {0} isn't on this site, so {1} is at the top level.", `content_importChildTypeNotFound` → "The child type {0} isn't on this site, so {1} doesn't allow it.", `content_importInvalidJson` → "This file isn't a type exported from ZauberCMS.".
- **R5.19 (validation):** Core: new `content_propertyAliasUsedByComposition` "'{0}' already has a property with the alias '{1}'. Give this property another alias."; change `content_contentTypeAliasExists` → "Another type already has the alias '{0}'. Give this one another name, or unlock the alias and change it." (gains `{0}`). The summary is `FormErrorSummary`'s `shared_fieldsNeedAttention_*`, not the content's "Fix N problems before publishing".
