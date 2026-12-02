# ZauberCMS block list editor: pre-P4 baseline snapshot

> **Historical snapshot (30 Nov 2026, at `fee5f1f0`) — superseded by P4 (2 Dec 2026).**
> Everything below records how the Block List editor worked *before* P4 was built, kept for comparison. For how it works
> now, read [`Docs/BlockListEditor.md`](../BlockListEditor.md) (and the P4 upgrader summary in [`Docs/Roadmap.md`](../Roadmap.md)).
>
> **What P4 built on top of this baseline (R4.1–R4.18, `rework-2026`):**
> - **Value format & per-block settings (R4.10a–e):** `BlockListValue` reads both `["id"]` and `[{ "contentId", "settingsId" }]` pairs (writing ids while no block has settings); settings are nested `Content` rows edited in a Content | Settings view bar in the block panel (`BlockEditResult`); front end and previews read them via `GetBlockItems` / `BlockItem` and opt-in `IContentBlockSettings`.
> - **Rows, collapse, drag & keyboard (R4.1, R4.2, R4.5, R4.15):** compact token-styled cards starting closed with session-only Expand all / Collapse all; "+ Add here" insert points and dashed drop slots; shared ⋮ row menu (`BlockRowMenu`); keyboard grab mode on the handle (Space/arrows/Esc, Alt+↑/↓, Delete); R3.9 delete confirm.
> - **Catalogue & panel stack (R4.3, R4.4, R4.12, R4.14):** `ListContentTypes` in its own side panel (one card layout, covers or icons, folder groups, always-on search over name and description, arrow-key grid); stacked side panels (`ISidePanelLevel`) with page › block › block breadcrumb, level chip, no Name box, Done footer, Back/peek/crumb committing with errors, Close all (Stay / Discard changes / Keep changes), and opening the stack by path from summary or container child links.
> - **Settings, limits & enforcement (R4.7, R4.10c, R4.13):** `BlockListEditorSettingsModel` (`Blocks`, `MinBlocks`, `MaxBlocks`, `CreateLabel`, `Stylesheets`, legacy `AllowedElementTypeIds` read); changed lists violating min/max, allowed types or settings types refused on save (unchanged legacy lists and restores still warn); public `BlockLimits` (20 levels, 5,000 blocks) with separate messages and Add hidden at depth/max limits.
> - **Validation bubbling & whole-tree server check (R4.6, R4.18):** row "N problems" / "Contains problems", list count, tab count (`FieldErrorCount.Extra`), summary path links; `SaveContentParameters.ValidateBlocks` (admin saves, tree Publish, Publish with descendants) and `CheckBlocksOnly`.
> - **Read-only (R4.8):** binned page rows open read-only with Content | Settings views kept, values as text, Close only.
> - **Copy, paste & clipboard (R4.9):** Copy to clipboard in ⋮, catalogue Create new | Clipboard tabs (`BlockClipboardView`), Paste beside Add block; replaceable `IBlockClipboardService` and `IBlockClipboardStore` (default `BrowserBlockClipboardStore`, per user in localStorage, 20 newest kept, pasted whole-checked with new ids).
> - **Still deferred / out of P4:** inline editing, block grid (B6), nesting past 20 levels (R4.11), range/multi-select.

Read-only check of `origin/rework-2026` at **`fee5f1f021b5e96336cd7a00e9aa40879a64e51f`** (30 Nov 2026). Paths are relative to the repo root. `ZC` = `ZauberCMS.Components`. The detailed design note in the repo is `Docs/BlockListEditor.md` (it's marked "High-risk area"). The catalogue, per-type configuration, groups and depth notes were corrected against the code in the 30 Nov review.

## Files
- **Editor:** `ZC/Editors/BlockListEditorProperty.razor` (598 lines). Editor alias `ZauberCMS.BlockListEditor`.
- **One block:** `ZC/Editors/Components/BlockListItem.razor` (+`.razor.css`).
- **Gaps and drop zones:** `ZC/Editors/Components/BlockListDropZone.razor`.
- **Preview:** `ZC/Editors/Components/BlockPreview.razor` + `ZC/wwwroot/js/block-preview.js`.
- **Picker:** `ZC/Editors/Dialogs/ListContentTypes.razor`.
- **Settings panel:** `ZC/Editors/Settings/BlockListEditorSettings.razor` with `ZC/Editors/Models/BlockListEditorSettingsModel.cs`.
- **Editing a block:** `ZC/Admin/ContentSection/ContentEditor.razor` in block mode (`IsBlockList`).
- **Edit session:** `ContentEditScope`.
- **Core:** `NestedContentTree`, `BlockListNestedContentReferenceProvider`, `IContentService.SaveContentAsync` (`ContentService.Save.cs` / `.Tree.cs`), `IBlockLabelService`.
- **Tests:** `ContentTreeSaveTests`, `ContentEditScopeTests`, `BlockListStateTests`, `BlockLabelTests`, `BlockListKeyboardTests` (`tests/ZauberCMS.Components.Tests/Editors/BlockListKeyboardTests.cs`) and `ReadOnlyEditorsAndSortTests`.

## Data model and storage
- **The property value** is a JSON `List<Guid>` of block ids, and the order lives only in that list.
- **Each block is a full `Content` row** with `IsNestedContent = true` and `RelatedContentId` = its owner (the page, or the block above it). Its type is an element type (`ContentType.IsElementType`). (`Docs/BlockListEditor.md` §1)
- **Nesting:** blocks can contain block lists. The depth limit is `NestedContentTree.MaxDepth = 20` levels and 5,000 blocks per tree (`MaxBlocks`). A save over either limit is refused. Copy stops at the depth limit (`ZauberCMS.Core/Content/Services/ContentService.Copy.cs:37`). So nesting is **deep but not unlimited**: 20 levels.
- **Saving:** the page and its whole block tree are saved in **one transaction** by `SaveContentAsync` (`Blocks = RootScope.Drafts`). Blocks no longer reached are deleted. "Save only" gives edited blocks drafts, the same as pages.
- **Versions** snapshot every block. Restore, copy (new ids, `RemapIds`) and delete all walk the tree (§2, §4).
- **Rendering:** front-end views call `GetBlocks`, which returns one level at a time, in order, published only. Nested levels render by recursion in the site's views. Admin previews can include unsaved nested blocks (`includePendingChanges: true`).

## Adding blocks (catalogue/picker)
- There's an "Add New Block" round `RadzenButton` under the list, plus an "Add a block before …" button in each gap between blocks (`BlockListDropZone`).
- Both open the new block's own side panel (`ContentEditor` through `ModalService.OpenSidePanel<ContentEditor>`, `BlockListEditorProperty.razor:524`). Until a type is chosen, that panel shows the catalogue, `ListContentTypes` (`ContentEditor.razor:351–355`), filtered by `AllowedElementTypeIds`. A lone allowed type is picked automatically, so the catalogue never shows.
- **Two layouts.** When any allowed type has a **cover image** (`ContentType.MediaId`), it's a grid of cards (Tailwind `grid-cols-1 sm:grid-cols-4 lg:grid-cols-6 xl:grid-cols-8`, image `h-48`, else the type's icon) grouped by element-type folder, with a group for types in no folder (a flat grid if there are no folders). Otherwise it's a flat list (`ItemChooser`: icon, name, description).
- **Search by name is in the list layout only.** The grid has no search.

## Editing a block
- **In a side panel**, not inline. Pressing Edit opens `ContentEditor` with `IsBlockList` through `ModalService.OpenSidePanel<ContentEditor>` (`BlockListEditorProperty.razor:524`, Blazored.Modal).
- **Stacking:** nested blocks open further side panels on top (B1 › B2 › …). Each panel has a **child `ContentEditScope`**: Save **commits** into the parent scope and Cancel **rolls back** everything inside, deeper levels included. Nothing is stored until the page is saved.
- The block panel's footer has Save, Cancel and a **Published** switch for the block (`ContentEditor.razor` block-mode `AdminFooterActions`).
- **Read-only** (recycle bin): each block has an "Open …" button, and the panel shows Close with no Save (§11).

## Reorder and drag
- **Mouse:** native HTML5 drag (`BlockListItem.razor:10-11` `draggable`, `@ondragstart`) onto drop zones or other items.
- **Keyboard:** "Move … up" and "Move … down" buttons on each block, with focus kept on the pressed button and an `aria-live` announcement ("moved to position 2 of 5").
- **Delete** asks for confirmation (`DialogService.Confirm`, `BlockListEditorProperty.razor:384`). Focus then goes to the next block.

## Copy, paste and clipboard
- **None.** There's no copy or paste of blocks, no clipboard and no "copy block to another list" (nothing found in the block list files).

## Collapse
- **None.** Every block always shows its full preview. There's no collapse or expand and no "collapse all".

## Validation
- Each block's panel validates **its own** fields when it's saved (the `ContentEditor` form, `FormValidation`).
- Nothing was found that **bubbles a nested block's error up** to the parent block, the list, the tab count or the page's error summary. A page save doesn't re-validate blocks that were never opened. *(Inferred from code: no block-aware path in `ZC/Shared/FormValidation.cs` or `ZC/Core/Shared/Services/ValidateService.cs`; confirm in the browser.)*

## Block settings vs content
- **Content only.** A block is one element-type `Content` row. There's **no separate "settings" element** per block (Umbraco's settings model). Per-type presentation already lives on the element type: icon, description, cover image (`ContentType.MediaId`), folder (`ParentId`) and block label (`BlockLabel`). What's absent is per-list configuration of each type (settings type, editor size, min/max).
- The list's settings (`BlockListEditorSettingsModel`) are only:
  - **Stylesheets** (CSS for previews in a shadow root);
  - **`AllowedElementTypeIds`**. The docs say it's "still a warning only" on save (§4).

## Labels and previews
- **Label:** the element type's `BlockLabel` template (`{{alias}}`, `{{$index}}`, `{{$position}}`), else the block's name, else its place in words. It's plain text, cut at 150 characters, and replaceable through `IBlockLabelService` and `IBlockLabelValueFormatter` (§9).
- **Preview:** the site's `IContentBlockPreview` (or a fallback) is rendered to static HTML on the server. It's `inert` and sits in a shadow root with the list's stylesheets (§5). An "Unpublished" word and icon appear on draft blocks.

## Limits
- **Min/max number of blocks: none.** The settings model has no such fields.
- **Allowed types:** yes (`AllowedElementTypeIds`), but it's only enforced as a warning.
- **Depth:** 20 levels. **Size:** 5,000 blocks per tree.

## Keyboard and accessibility
- Each block is a labelled group (`aria-label` = label), with named Move up, Move down, Edit and Delete buttons.
- The gaps are real buttons, and the picker returns focus when it closes.
- Moves, adds and removals are announced in a live region (§10).

## Radzen components used
- **Few:** `RadzenButton` (add), `RadzenStack`, `RadzenIcon`, and `DialogService.Confirm` for delete.
- Blocks, drop zones and move buttons are plain HTML styled with Tailwind utilities and `BlockListItem.razor.css`.
- Side panels come from Blazored.Modal, not Radzen.

## What's missing for an Umbraco 17-level block list with deep nesting
1. **Inline editing.** Umbraco offers inline (expand in place) as well as an overlay. ZauberCMS has side panels only.
2. **Collapse and expand**, including "collapse all", with a compact row view (icon, label, type, status) instead of always-full previews.
3. **Copy, paste and a clipboard.** Copy one or many blocks, and paste into the same or another list at any level (the clipboard has to clone a block's subtree with new ids, as `CopyContentAsync` does).
4. **Settings per block** (a second element type for layout options), plus per-list configuration of each type: the editor size of the overlay, a colour, and "hide content editor". (Label, icon, description, catalogue thumbnail and folder already come from the element type.)
5. **Min/max validation and hard allowed-type enforcement**, with clear messages at the list.
6. **Validation that bubbles up**: an invalid nested block marks its block, its parents, the list, the tab count and the page's error summary, with a link that opens the right panel stack.
7. **Catalogue polish**: groups already exist (element-type folders, in the grid layout). Missing: search in the grid layout, larger card previews, recent types, and arrow-key movement between cards. The grid is raw Tailwind today.
8. **A breadcrumb for deep panel stacks** (page › block › block …) and a way to jump back up without cancelling.
9. **Depth:** "unlimited" nesting would need `MaxDepth` raised or removed, with care for performance (save, copy, versions and previews all walk the tree). **Lee decided (30 Nov): keep the 20-level limit.**
10. **Range or multi-select** for moving or deleting several blocks at once.
11. **A design-system pass.** Tailwind and inline layout in the block list files should move onto the tokens, and drag should give clear drop indicators.
