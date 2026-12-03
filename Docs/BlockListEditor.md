# Block List Editor

**High-risk area.** Read this before touching `ZauberCMS.Components/Editors/BlockList*`, `ContentEditScope`,
`BlockPreview`, `ContentEditor.razor` (block mode and its save), `IContentService.SaveContentAsync`
(`ContentService.Save.cs`; with its blocks `ContentService.Tree.cs`), `NestedContentTree`, `BlockListValue`,
`BlockLimits`, `IBlockClipboardService`, `ContentExtensions.GetBlocks` / `GetBlockItems`, or block snapshots in
`ContentVersioningService`.

Redesigned in the 2026 rework (Roadmap Phase 9, D5): edits live in an edit session, the page and its blocks are saved
in one call, previews are static HTML. The old design (change sets bubbled up through callbacks, one save per block,
Blazor nodes moved into a shadow root) is gone; §6 lists what it got wrong and where each is fixed.

## 1. Data model (no migration)

- Property value = the list's blocks in `ContentPropertyValue.Value`, read and written by `BlockListValue` (Core,
  UI redesign R4.10a) in either of two formats, mixed in one list too: the ids `["id", …]` every list was stored as,
  and the pairs `[{ "contentId": "id", "settingsId": "id" }, …]` of a block and its settings row. `ToJson()` writes
  the ids while no block has settings, so such a list is stored as it always was. **Order lives only in that list.**
  A block's id is kept once and an empty one left out; a settings row belongs to one block (a second use of it, or the
  id of a block in the list given as settings, is dropped when read).
- A block's **settings** (R4.10b, Lee's B2) are another nested `Content` row, of the settings element type the list
  gives the block's type, owned like the block (`RelatedContentId` = the item whose list holds the pair). It has no
  publish state of its own: it shows with its block. The block's panel makes it (R4.10d, §3): with a new block, or
  when a block without one (made before its type had settings), or with one of another type, is opened; it is kept
  only when the panel is.
- Each block is a full `Content` row: `IsNestedContent = true`, `RelatedContentId = <the item whose list holds it>`
  (the page, or the block above it), element type (`ContentType.IsElementType`). Blocks can contain block lists.
- A block's `Published` switch is part of its values. "Save only" of a published page gives the page **and** its
  edited blocks a draft (`UnpublishedContentId`, as pages have).
- Limits: `BlockLimits.MaxDepth` (20 levels; a block on the page is level 1) and `BlockLimits.MaxBlocks` (5,000 per
  tree), public in Core; `NestedContentTree` walks them. A save over either is refused with its own message
  ("Blocks can't be nested deeper than 20 levels.", `content_blocksTooDeep`; the page-wide cap, `content_tooManyBlocks`);
  a version stores the first 5000. The list adds no block at the depth limit (§10, R4.13). A block's settings row
  counts as a row of the tree, at its block's level (the list that holds the block holds it too).

## 2. How Core finds blocks: `INestedContentReferenceProvider`

Core never guesses which values hold blocks. Each property's editor alias (`PropertyType.ComponentAlias`) is matched
to a discovered `INestedContentReferenceProvider` (`EditorAlias`, `GetReferencedIds(value)`, `RemapIds(value, map)`).
The Block List editor's (`BlockListNestedContentReferenceProvider`, alias `ZauberCMS.BlockListEditor`) is built in; a
site's own provider for the same alias wins. It gives each block's id followed by its settings row's id, and remaps
both, so everything below saves, versions, copies and deletes a block's settings with it. Properties of compositions count, by the one rule
(`ContentTypeCompositions`). `NestedContentTree` (internal) walks a tree through the providers, level by level, and is
used by:

| Operation | What it does with the tree |
| --- | --- |
| `SaveContentAsync` (a save of values) | saves the blocks the new values reach, deletes the ones no longer reached |
| `DeleteContentAsync` (permanent) | deletes the blocks of every deleted item, those its draft reaches too |
| `ClearUnpublishedContentAsync` | drops the blocks' drafts and deletes blocks only the draft reached |
| `CreateVersionAsync` | snapshots every block (a draft version records the blocks' drafts) |
| `PublishVersionAsync` (restore) | a published page: saves the version's blocks as drafts, through `SaveContentAsync` with `SaveUnpublishedOnly` (a block gone since comes back as a row only the draft reaches), and the live blocks stay until it is published (RV-141); an unpublished page: writes the version's blocks, drops their drafts, deletes blocks the version doesn't have |
| `CopyContentAsync` | clones every block with a new id and rewrites the values (`RemapIds`) |
| `IBlockClipboardService` (copy and paste, §13) | a copy walks one block's tree (the editor's drafts first); a paste walks the copy, checks it and gives it new ids (`RemapIds`) |
| `DeleteContentTypeAsync` (an element type) | walks the pages its blocks are on (up their `RelatedContentId` chain), live and through drafts: a reached block refuses the delete, an unreached one goes with the type (Services.md "Content types and compositions") |
| `SaveContentTypeAsync` (a property or composition taken off) | deletes the blocks the removed values held, walked with the old definition, except those the item's other values reach |

Only rows with `IsNestedContent` are ever treated as blocks: a page id in a list is skipped, never saved, deleted,
snapshotted or cloned.

## 3. Editing: `ContentEditScope`

| Step | What happens |
| --- | --- |
| Open a page | `ContentEditor` loads it into `WorkingCopy` and makes a root `ContentEditScope`, cascaded to its property editors |
| List loads | `BlockListEditorProperty` reads the entries (`BlockListValue`, blocks and their settings ids) from its value; each block and settings row comes from the scope (`GetDraft`) or the database (with its stored draft applied) |
| Add a block | the catalogue (`ListContentTypes`, its own side panel, R4.3) returns the type, unless the list allows one; the block's panel opens on it (`ContentTypeId`), "Add {type}", its first field focused |
| Open block B1 | the list opens a side-panel `ContentEditor` (`IsBlockList`) with `EditScope = scope.BeginChild()`, and, when the list gives B1's type a settings type, `SettingsContentTypeId` and B1's settings row (`Settings`, the edit's newest first); that editor cascades its child scope to its own lists |
| Open B2 inside B1 | same again, one level down |
| Done in B2 | B2's own fields are checked, its own lists' counts with them (R4.6), then its settings' (a problem keeps the panel open on it, in the view it is in; a block inside B2 left with problems does not stop it); `EditScope.SetDraft` of B2 and its settings row, close Ok with `BlockEditResult(Block, Settings)`; B1's list `Commit()`s the child scope (B2's values, settings and problems move into B1's scope) and writes the pair into its value (B2 added when new) |
| Back, a peek, a crumb, Close all's Keep (R4.12) | the level is kept whatever its fields say: `SetDraft` of the block and its settings row, their problems recorded in its scope under the block (`SetProblems`; its own lists' counts with them, R4.6), close Ok, and the next level waits until the list under it has committed (`ContentEditScope.Settled`). A level left as it was opened closes as Cancel does |
| Cancel, Escape, Close all's Discard | the list `Rollback()`s the child scope: everything done inside, deeper blocks and their problems included, is gone (Cancel and Escape ask first when the level has changes) |
| Save the page | refused while a block the page's values reach has problems (each in the summary as the path to its field, a link that opens the panels down to it), and then the server is asked about the rest (`CheckBlocksOnly`, storing nothing) so the same summary lists every block's problem; else `SaveContentAsync` with `Content = WorkingCopy`, `Blocks = RootScope.Drafts`, `SaveUnpublishedOnly`, `ValidateBlocks` (every block the page reaches checked, opened or not, §4); on success one `NotifyContentSaved(page)`, and the editor reloads from the database with a fresh scope |

The scope only holds edited blocks. Which blocks a list holds, and their order, is the list's value on the item that
owns it, so removing a block is just removing its id: the save deletes it (and everything below it) once nothing
reaches it. A draft left behind by a cancelled or removed edit is not reached and is ignored.

`ContentEditor` loads once per (`ContentId`, `ParentId`, `Content`, `EditScope`): reloading would drop the panel's
edits. The side-panel shell hands a panel's content its parameters once (`ShieldedContent`, R3.1), even as panels open
and close over it; the rule stays for any host that renders the editor again.

Each block level is its own side panel at the one width, stacked (Docs/AdminUI.md "Dialogs, confirms,
notifications"; UI redesign R4.4, `blocklist/bl-03`, `bl-04`, `bl-13`): the panel under the top one moves 64px left a
level and shows its peek. A block panel is a level of the stack (`ContentEditor` gives the shell its
`ISidePanelLevel`): its breadcrumb starts with the page's name (the root scope's `ItemName`), then the panels under it,
then itself, with a level chip ("Level 2"); from level 2 it has Back ("Back to the level above, keeping changes"). Its
title is the block's label (a new block's "Add {type}"), its sub line "{type} · block 2 of 6 in {list}" ("· new, …"),
its icon the type's; it has no name box, the stored name staying the label's fallback (one stored without a name takes
"Block {n}"), and the type's tabs sit in its header band. The footer is Published, "Kept until you save the page",
Cancel and Done (primary). The × is "Close all panels": it closes every block panel, the top one first, asking
"Close all block panels?" (Stay, focused, and Escape; Discard changes; Keep changes) only when a level has changes;
Keep commits each level as Back does. One going back runs at a time: a Back, peek, crumb or × asked for while levels
close is let go, so a level is left only once what its child kept has reached it. At 768px and below the breadcrumb is
"… / parent / current", the "…" a menu of the folded levels ("Go back to"), each a way back that keeps every level's
changes. A list opened by its path is asked to open its block once its own blocks are read.

**Content | Settings** (UI redesign R4.10d; guide §8.6; `blocklist/bl-20`–`bl-22`, `bl-26`): a block whose list gives
its type a settings element type (§12) has two views, a select bar ("Block view") in the panel's title row after the
title (the shell's `SetTitleBar` slot; at 768px and below a full-width row of its own, each view 44px): Content
(`edit_document`) and Settings (`tune`), each with its element type's own tabs under the title, both views' cards drawn
and the other hidden. Edit opens on Content, the row's Settings on Settings. The settings row is a second working copy
in a second property form (`ContentPropertyForm`, which the editor's own form is too): the row the list holds when it
is of that type, else a new row of it ("a changed settings type gets a new row"; a block made before its type had
settings gets its first, RV-292), named by its type. A type without a settings type has no views (`bl-22`), and the
panel gives no settings back: a row the block had is then left out of the pair, and the page's save deletes it. The
panel's unsaved changes, Cancel and Close all count the settings too. A summary link to a settings field opens the
Settings view on its tab and focuses it.

A level left with problems (Back, a peek, a crumb, Keep) keeps them in its scope as `BlockProblem`s (the property and
the message; a settings field's under its block, with the settings property), so they commit and roll back with its
values. Done checks the block's own fields and its own lists' minimum and maximum (UI redesign R4.6, `bl-29`: a list
changed in the panel, or any list of a new block; one left as it was only warns when the page is saved, §12), and
stays open on a problem; Back keeps those problems too. Each scope knows the block its panel is on
(`ContentEditScope.BlockId`), so every problem is recorded with the blocks it sits in, from the page down
(`AncestorsOf`). Its row in the list under it is marked "1 problem" (danger edge, described to its Edit) and has the
focus; every block it sits in says "Contains problems" (its own count wins when it has one, RV-463); an open
container's child row is marked the same way, in words; the list says "1 problem in these blocks" under Add
(`ProblemCountWithin`); and the tab the list is on counts them (`FieldErrorCount.Extra`). Deleting a block forgets
its problems and those inside it. The page's Save and Save and publish are refused while a block its values still
reach has problems (`BlockPaths.ReachedAsync`); each joins the summary as the path to its field, the page's list, then
each block's label, then the field ("Page sections › Before you visit › Is the studio step-free? › Getting here ›
Link: Link is required"; a settings field after "Settings": "Page sections › The studio › Settings › Anchor"), a link
that opens the block panels down to the block and focuses the field (a nested list's Add for its count; a settings
field on the Settings view). After a refused save the first row in error has the focus, on the tab that holds it
(`data-zauber-problem` on its Edit). A block opened with problems shows them on its fields (its settings' on the
Settings view's) and its tabs' counts; its panel's summary shows once its Done is refused.

The server checks the blocks never opened (UI redesign R4.18, §4): what it finds (and a server refusal of a list inside
a block, §12) joins the summary the same way and is kept in the page's scope as checked problems
(`BlockProblem.Checked`), so the same marks show on the rows and a block opened by its path shows its field marked;
the next save drops them and asks again (`ClearChecked`), and a block fixed in its panel (Done, Back) replaces them.
Each list says to its editor's scope which property it edits (`AddList`), so a summary link, or an open container's
child link (§10), opens one level after another (`ContentEditScope.Target`). After a panel closes, the focus is on
its block's row.

## 4. Saving: `IContentService.SaveContentAsync`

Every save of an item's values (any save without `ExcludePropertyData`) saves the item with its blocks:
`SaveContentParameters.Blocks` lists the blocks that were added or edited (the editor passes its root scope's drafts;
code that only changes the page passes none). Saves with `ExcludePropertyData` (sort, move, restore, restrict access,
culture) change only where or how the item is shown and leave blocks alone. The steps of a save of values:

One scope, one DbContext, one transaction:

0. Refuse a stale copy: the caller's `UnpublishedContentId` (and draft `DateUpdated`, when it sends the draft) must be
   the stored one, and a "Save only" also checks the page's `DateUpdated`. A draft doesn't change `DateUpdated`, so
   without this a second editor's "Save only" would overwrite the first one's draft and delete the blocks it added.
1. Walk what the stored page reaches now, live and through drafts: its own, and those its blocks still have (`before`).
2. Walk what the new values reach (`after`), reading each block from the caller's drafts or the database. Refused: a
   tree over the limits, a "block" that is a page, an existing block not in `before` (it belongs to other content).
   Then each Block List's own rules (§12): a list the save changes that breaks them is refused under the list. With
   `ValidateBlocks` (UI redesign R4.18, off by default) every block and settings row the new values reach is checked
   by the discovered `IValidate<Content>`, as its panel checks it: a required value, a pattern, a site's own rules
   (not a block's name, which has no box). Each problem is an error keyed `ValidationFields.BlockPropertyValue(block,
   property)` (`Guid.Empty` for one about the block; a settings row's under its block, with the settings field's
   property, as its panel keeps it), the lists' refusals with them, and nothing is saved. Removed blocks
   are not reached, so they are not checked. It reads nothing per block: the walk has each row's values (the caller's
   drafts, else the stored drafts), each type's properties are read once (`ValidateContent.PropertiesOfType`), and a
   tree over the 5,000-block cap was refused before. `CheckBlocksOnly` stops here and stores nothing.
3. Stage the page (`StageContentAsync`, the same checks as `SaveContentAsync`), or its draft in "Save only".
4. Stage the blocks, parents first. Publish: edited blocks are saved live (concurrency-checked on `DateUpdated`) and
   their drafts removed; unedited blocks with a draft from an earlier "Save only" are published. "Save only": edited
   existing blocks get a draft, new blocks are inserted (only the draft reaches them, so the live site doesn't).
5. Delete `before − after` (in "Save only", the live tree stays reached): property values, drafts, rows.
6. One audit row (not for drafts), the tag links of the page and its blocks from the published values (not for
   drafts), one `SaveChangesAndLog` that runs the save hooks for every row it writes (Roadmap D28, D29): `Content`
   for the page and every block row it writes, publishes or deletes, `UnpublishedContent` for the drafts a "Save
   only" writes (a new block in a "Save only" is a row, so it fires `Content` "Added"); commit, then **one** version
   of the page, taken after the blocks are written.

It raises no `AppState` events; the editor raises one for the page. Publishing a page from code without passing any blocks (an import, a site's own
publish) publishes the whole page, its blocks' drafts included. Clear changes and version restore run the save hooks
for every block they delete or rewrite, and every draft they drop.

Restoring a version on a published page saves the version's blocks (and their settings rows) as drafts
(`SaveUnpublishedOnly`, `BlockListRulesWarnOnly`), leaving the live blocks untouched until the page is published
(RV-141); on an unpublished page it writes the version's blocks, drops their drafts, and deletes only blocks the
restored values no longer reach (a version made by the old editor may lack snapshots of blocks its save added; those
are kept as stored).

## 5. Previews: `BlockPreview`

The site's `IContentBlockPreview` (matched by `ContentTypeAlias`, else `ContentBlockPreviewFallback`) is rendered to
HTML on the server with `HtmlRenderer` and the circuit's services, one preview at a time per circuit. A preview is a
picture: it is `inert` (clicks and links in it do nothing, so a link can't navigate away from unsaved edits; edit with
the pencil), and it has no interactivity, no `OnAfterRender`/JS, no admin cascading values; scripts in it don't run.
With the editor's `Stylesheets` set (blank entries are ignored), `block-preview.js` puts the HTML in an open shadow
root with those stylesheets (site CSS styles the preview and nothing else); without them it sits in the page and takes
the admin's CSS. No global `<link>`. Editing an expanded block keeps `BlockPreview` mounted and updates the shadow
root's HTML in place without recreating the host or re-fetching unchanged `<link>` elements (`ZA-1571`); if the
configured stylesheets change on an existing preview, `block-preview.js` syncs the `<link>` tags cleanly. Because
`:root` and `body` rules do not cross a shadow boundary, target block classes/elements (or `:host`, for example to set
a site-specific background/text colour under the admin's dark theme) in preview stylesheets.
A preview re-renders only when its block, or a block inside it, was edited (a new preview copy); reorder and remove
reuse the rendered previews, and a render that finishes after a newer one is dropped. The list reads its blocks again
only for a value it has not been given before, or a new scope (a reload): the host gives the list's own value back
after each move, and the scope's cascade gives again the value it gave before, neither of which reads the database
(ZA-1135).

A preview that implements `IContentBlockSettings` is given the block's settings row as `BlockPreview`'s `Settings`
(UI redesign R4.10e; a new object renders it again); one that does not is given none. The list reads each block's
settings row with its blocks (the edit's drafts first, in the same query) and hands it to the row's preview
(`BlockListItem.PreviewSettings`), the panel's kept row once it was edited (R4.10d).

The preview gets `ContentEditScope.CreatePreviewCopy(block)`: a copy whose `PendingBlockListChanges[alias]` holds the
unsaved blocks whose ids appear in that property's value (any format), copies of their own all the way down. **A
preview only shows unsaved nested blocks if it asks for them:** call
`Content.GetBlocks(alias, contentService, includePendingChanges: true)` or
`Content.GetBlockItems(alias, contentService, includePendingChanges: true)` (or read `PendingBlockListChanges` yourself
for a custom format): unsaved blocks (and settings rows) from the copy, the rest from the database as the editor shows them (stored drafts
applied, unpublished included). A preview that reuses a front-end block view, which calls `GetBlocks` or `GetBlockItems` without the
flag, shows saved, published values below it. Front-end views call `GetBlocks` / `GetBlockItems` without the flag: one level, in order,
published only, live values (or drafts on a page preview, `Content.IsPreview`).

Checked in a browser at four levels (FAQ → item → FAQ → item, the third level with a site stylesheet): each panel's
preview shows the unsaved level below before anything is saved, cancel at level 2 drops levels 3 and 4, and after
"Save only" and a reload the level-3 preview shows the level-4 draft.

## 6. Invariants and the old failure modes

| # | Invariant | Old failure (audit id) | Now |
| --- | --- | --- | --- |
| 1 | A block row exists iff a saved value (live or draft) reaches it | cancelled adds, removed subtrees left as orphans (F4, ZA-037) | tree save deletes `before − after` |
| 2 | Nothing is stored until the page is saved, and that save is all or nothing | per-block saves, partial trees (F5, ZA-009) | one transaction |
| 3 | Cancel at any level discards everything done inside it | edits merged up immediately (F1, ZA-034) | child scope rollback |
| 4 | Block edits follow the page's publish mode | "Save only" saved blocks live (F6, ZA-038) | block drafts |
| 5 | Removing a block removes its whole subtree | as 1 | as 1 |
| 6 | A version holds the page and its blocks as saved | snapshot taken before blocks were saved (F8, ZA-008) | version after commit |
| 7 | After a save the editor equals the database | stale `DateUpdated`, kept change lists (F7, ZA-039) | reload with a fresh scope |
| 8 | Every block list of an item is saved | root replaced pending changes (F2, ZA-035) | one draft map, every value walked |
| 9 | The newest edit of a block wins | update dropped when pending as added (F3, ZA-036) | scope overwrite |
| 10 | Blazor-owned nodes never live in a shadow root; site CSS never reaches the admin | nodes moved into shadow root, global `<link>`s (F13, ZA-043, ZA-010) | static previews |
| 11 | Notifications name the content and run on the owning circuit | `NotifyContentDeleted(null)` refreshed every editor (F9, ZA-040) | delete and version restore name the item; an editor reloads only for its own item (on `InvokeAsync`); one with unsaved edits, block edits included, keeps them on top of what is stored and says so (ZA-372); a panel whose page was reloaded says its edit was not kept |
| — | Edits in a stacked panel survive re-renders | `OnParametersSetAsync` rebuilt the working copy (F12, ZA-042) | load once per parameters |
| — | No re-entrant bubbling | changes merged 2^(depth−1) times (F10, ZA-041) | no callbacks |

## 7. Extending: an editor that hosts nested content

1. Implement `IContentProperty` as usual; store your blocks' ids in the value in any shape.
2. Implement `INestedContentReferenceProvider` for your editor's alias, so Core saves, deletes, versions, copies and
   (through `IBlockClipboardService`, §13) copies/pastes your blocks with the page.
3. Take `[CascadingParameter] ContentEditScope? Scope`. Read a block with `Scope.GetDraft(id)` before the database;
   open a block's editor with `ContentEditor` (`IsBlockList = true`, `EditScope = Scope.BeginChild()`; for settings,
   `SettingsContentTypeId`, the block's `Settings` row, and `ShowSettingsView`), then `Commit()` on Ok and `Rollback()` otherwise; change
   only your value (`ValueChanged`) for adds, removes and order. The Ok result's `Data` is a `BlockEditResult`
   (`Block`, and `Settings` or null; before R4.10d it was the block itself): store the settings row's id with the
   block in your value, and give your provider both ids.
4. For previews use `BlockPreview` with `Scope.CreatePreviewCopy(block)` (and `Settings` when the block has settings).
5. For a block's name use `IBlockLabelService.GetBlockLabelAsync` (§9), falling back to the block's name.

Don't save blocks yourself, and don't use the obsolete `ISupportsBlockListChanges` / `BlockListChanges` /
`ContentEditor.OnBlockListChanges` (they are never called).

## 8. Manual check after changes

3-level nested add → reorder → edit a nested block twice before saving → delete a block with children → Cancel
inside a nested panel → save → reload: order, values, deletions and the cancel all hold; no orphan rows; front end
matches; "Save only" leaves the live page alone and the editor shows the draft; "Clear changes" drops it; restoring
an older version restores its blocks; previews update before save; two block-list properties on one type both
persist; a block's Settings (its row's Settings, or the panel's view) saved, reloaded and changed keeps one settings
row, and a type without settings has no views; copy a nested block with settings and paste it into another page; with
the keyboard only: add a block between two others, move one with its ⋮ menu, with Alt+↑ / Alt+↓ and
by lifting it with Space on its handle (the focus stays with it, each move is announced, Escape puts it back), delete
one (the focus goes to the next block); open and close rows and Expand all; a type with a label template shows it.
Tests:
- **Core (three databases where provider-tested):** `ContentTreeSaveTests`, `NestedContentTreeTests`,
  `BlockListValueTests`, `BlockSettingsTreeTests`, `BlockListLimitsTests`, `BlockItemsTests`, `BlockLabelTests`,
  `BlockTreeValidationTests`, `BlockClipboardTests`.
- **Components (bUnit):** `ContentEditScopeTests`, `BlockListStateTests`, `BlockListEditorSettingsTests`,
  `BlockPreviewTests`, `BlockListKeyboardTests`, `BlockListItemTests`, `BlockListDropZoneTests`,
  `BlockListDepthTests`, `BlockListRulesTests`, `BlockListReloadTests`, `ContentEditorBlockBackTests`,
  `BlockPathTests`, `BlockSettingsEditTests`, `BlockValidationTests`, `BlockClipboardViewTests`.
- **Admin E2E (browser):** `BlockListTests` (`Workspace` and `BlockLists`), `BlockCatalogueTests`,
  `BlockSettingsTests`, `NestedBlocksTests`, `BlockClipboardTests`.

## 9. Block labels (Roadmap D212–D214, ZP-025)

A block is named in the list by its **label**: its element type's template (`ContentType.BlockLabel`, Structure >
the element type > Settings > "Block label"), else the block's name, else its place in words ("Block two"). The label is shown above
the block's row, names the block's group and is in its buttons' names ("Edit …", "Actions for …", "Move … Press
Space to lift").

- **Syntax.** Text with property aliases in double braces: `Q: {{question}}`. An alias (matched ignoring case, the
  element type's own properties and its compositions') shows the block's value for it as plain text; `{{$index}}` is
  the block's place from 0, `{{$position}}` from 1 (another `{{$…}}` is empty); an alias the block has no
  property for is empty; the rest is kept as written. A value is found by its property's id, so a renamed alias
  still finds the values saved under the old one. A template that names properties none of which has a value yet (a new block) gives no label, so
  the block's name shows instead.
- **Plain text, never markup.** A value's HTML tags are removed (a script's or style's content too; a "<" that
  starts no tag, as in "x < 5", stays), entities are decoded, control characters and runs of white space become
  one space, invisible formatting characters are dropped (the zero-width joiners kept), and the label is cut at
  `BlockLabelText.MaxLength` (150) characters at a word, followed by "…". Blazor shows it as text, so whatever a value or
  a formatter holds cannot add markup to the admin.
- **How a value becomes text.** By the discovered `IBlockLabelValueFormatter` for the property's editor alias
  (`EditorAlias`; a site's or plugin's own wins over ZauberCMS's, a public class in a scanned assembly, constructor
  injection works; of two of a site's or plugins' own for one editor the first is used and a warning logged, and
  one whose constructor throws is logged and left out). ZauberCMS ships three: the content picker (the picked pages' names), the media picker (the
  media items' names) and the date picker (the date, and the time when it has one, or only the time for a
  time-only picker, in the admin's culture). Any
  other editor's value goes through `BlockLabelText.FromValue`: its plain text; a JSON list's words (texts,
  numbers, true/false) joined with ", "; nothing for an id or a JSON object. A formatter that throws is logged and
  the value is shown as `FromValue` would. An editor whose value means something else to a person (a code, a
  colour, a reference) ships a formatter of its own; `BlockLabelText.PlainText` and `Normalise` are there for it.
- **Replaceable.** `IBlockLabelService` (Core, scoped; default `BlockLabelService`, whose `FormatValueAsync` is
  virtual) writes the label; a site registers its own after `AddZauberCms` for other rules. The compositions'
  properties are read through the cache (`ContentType` prefix). The list writes every label when it loads, the
  edited block's after an edit, and after a move, an add or a delete only the labels that show a place.
- **Stored** in a column of the content types table (migration `AddContentTypeBlockLabel`, three providers); an
  export carries it, and an import of a package made before it (no `BlockLabel`) keeps the type's own.
- Not used for the element-type chooser: it lists types, not blocks, and searches them by name.

Umbraco keeps a label per block type in the Block List data type, in Umbraco Flavored Markdown (`{=alias}`,
`{umbValue: alias | stripHtml | truncate:30}`, `{umbContentName: picker}`); ZauberCMS has no shared data types, so the
element type is the one place every list that uses it shares, and its `{{alias}}` is Umbraco's earlier label syntax,
with the stripping and the cut done for every value.

## 10. The rows and the keyboard (Roadmap D210, D211, ZA-318; UI redesign R4.1, R4.2, R4.5, R4.13, R4.15)

- **A row** (`BlockListItem`) is a compact card, a group named by the block's label: the handle, the open/close toggle,
  the type's icon (neutral), the label over a meta line of the type's name and description, an "Unpublished" badge in
  words, then **Edit …**, **Settings for …** (a type the list gives a settings element type, R4.10d: the block's panel
  opens on its Settings view) and the **⋮ "Actions for …"** menu (`BlockRowMenu`, the shared action menu): Edit,
  Settings, Copy to clipboard (§13; not read-only), Move up (not on the first), Move down (not on the last), Delete… in
  red. Edit, Settings and ⋮ show on hover
  and while the keyboard is in the row, always on touch; at 768px and below the toggle and Expand all are left out (the
  bar keeps the list's count, §12) and Settings is in the menu. A block of a type the list no longer allows has a
  danger edge and "Not allowed" (`NotAllowed`, §12).
- **Open and closed** (R4.5, `ZA-1571`): rows start closed by default, or open automatically on page load and when
  blocks are added/pasted when the list enables **Expand previews by default** (`ExpandPreviewsByDefault` in §12). Open,
  it shows its preview (§5, a skeleton after 300 ms), or,
  for a block whose values hold blocks, those blocks' labels and type names (read when it opens, through
  `BlockListValue` in either format, so a settings row is never listed as a block; its preview too when the site has its
  own `IContentBlockPreview` for the type). Each of those is a link (R4.14): the block's panel opens, and the child's
  over it, its first field focused; read-only it is a link standing in for a button, as Open is. One "Expand all" / "Collapse all" toggle per list, at the end of the bar the
  list's count starts. Which rows are open lives in `BlockListState.Expanded` for as long as the editor is open:
  nothing is stored.
- **Adding:** before each block (none after the last) is a button, "Add a block before …", whose "+ Add here" shows on
  an accent line when the pointer or the keyboard is on it, and always at 768px and below; "Add block" (secondary)
  under the list adds at the end. Both run the list's one way in for a new block (`AddBlockAtAsync`): the catalogue
  (R4.3, its own panel: search over names and descriptions, the types' cards in their folders' groups, the arrows
  between them) gives its type, unless the list allows one type, and the block opens in its panel; Done puts it at
  that place. An existing block opens by `OpenBlockAtAsync`. A new block is named by its place ("Block two").
- **Problems** (R4.6, R4.12, R4.18): a block left with problems, or one the page's save found, has a danger edge and "1
  problem" / "N problems" on its row, described to its Edit; a block with problems inside it "Contains problems"; an
  open container's child row the same in words; the list "N problems in these blocks" under Add (§3).
- **Dragging** (R4.2): the row is dragged by the pointer; its place fades and a dashed slot the row's height shows
  where it lands (beyond the row the pointer is over); over its own place there is none, and a drop outside the list
  moves nothing. Every move is said in the status region.
- **The keyboard** (R4.15): Space or Enter on the handle lifts the block ("Lifted. ↑ ↓ to move, Space to drop, Esc to
  cancel"); the arrows move it, Space, Enter or Tab drops it where it is, and Escape puts it back where it was. The list's script (`BlockListEditorProperty.razor.js`) keeps those keys from scrolling
  the page, pressing the handle again or closing the panel the list is in. Alt+↑ / Alt+↓ move the block and Delete
  asks to delete it, from any of its buttons. After a move the focus stays on the control that moved it, in its new
  place; after a delete it goes to the block that took its place, else the one before it, else "Add block". A status
  region (`role="status"`, visually hidden) says "… moved to position 2 of 5", "… added at position 3 of 4",
  "… removed", "… lifted", "… dropped at position …", "… put back at position …".
- **Delete** asks with the admin's confirm: "Delete '{label}'?", "Everything inside it is removed too." when the block
  holds blocks, "Nothing is deleted until you save the page.", Cancel first and focused, a red Delete.
- **At the nesting limit** (R4.13): a list in a block at level `BlockLimits.MaxDepth` (its editor's
  `ContentEditScope.Depth` is 20) has no "Add block" and no insert points, and says "Blocks can't be nested deeper than
  20 levels." in their place; its blocks still open, move and delete. A list at its maximum says so in the same place
  (§12); at both limits the nesting limit's line is the one shown.

## 11. Read-only (Roadmap D460–D462, ZP-260)

On a page in the recycle bin (or wherever its host passes `ReadOnly`, Docs/Editors.md "Editor contract") the list
shows its blocks open, with their previews, and no "Add block", no places between them, no handle, no ⋮ menu, no
toggle and no drag.
Each block's one button is **Open …** (`editors_openItem`), which opens the block in the side panel as `ContentEditor`
with `ReadOnly`: its fields read-only, each value as text (the nested lists in it too, through `ReadOnlyFields`; a text
value can be selected and copied, D491), Close in place of Done
and the Published switch, nothing asked on closing and nothing kept: the child scope is rolled back, as a Cancel's is.
A block with settings keeps its Content | Settings views (UI redesign R4.8, `blocklist/bl-23`), its settings read-only
too; a read-only row has no Settings action (Open is its one), and an open container's child links open the child the
same way (§10).
Umbraco's Block List in a read-only workspace opens its blocks the same way.

## 12. The list's rules: block types, settings, minimum and maximum (UI redesign R4.7, R4.10b, R4.10c)

A Block List property's settings (`BlockListEditorSettingsModel`, set in the type editor's property settings,
`editor-settings/f10-b`; Lee's B2 and B4, RV-3):

- `Blocks`: one row per block type, `ElementTypeId` and an optional `SettingsElementTypeId`. No rows: every element
  type may be added and none has settings. Settings saved before it (`AllowedElementTypeIds`) load as rows without
  settings; the model's `AllowedElementTypeIds` is now a view of `Blocks` (setting it writes rows).
- `MinBlocks`, `MaxBlocks`: how many blocks the list holds; empty (or under 1) is no limit.
- `CreateLabel`: the text of the list's Add button; `Stylesheets`: the previews' stylesheets (§5);
  `ExpandPreviewsByDefault`: open every block's preview automatically on load and when new blocks are added/pasted
  (defaults `false`, `ZA-1571`).

Deleting a content type takes it out of every list's `Blocks` (RB.6): the row of a deleted element type goes, a deleted
settings type leaves its rows without settings.

**On save.** Saving a page with its values checks every list its new values reach, the page's and those inside its
blocks, through an internal reader of these settings (`BlockListConfiguration`, Core; Core cannot use the model):

- the number of blocks against `MinBlocks` and `MaxBlocks` (an empty value is a list with no blocks);
- each block's type against `Blocks` (a settings row is never checked against them);
- each settings row against the settings type `Blocks` gives its block's type (a type with none takes no settings).

A list the save **changes** (its blocks, their order or their settings rows differ from the stored value the editor
showed, the draft's when there is one; a row of it changed type; or its item is new) is refused if it breaks a rule:
nothing is saved, and each problem is an error keyed by the list, `ValidationFields.PropertyValue(propertyId)` for the
page's own list (shown under it and in the summary), `ValidationFields.BlockPropertyValue(blockId, propertyId)` for a
list inside a block. A list the save leaves as it was (stored before its rules were set) saves, each problem a warning
("Page sections: This list holds at most 3 blocks. Remove 1."), so a page is never locked by a rule set after it was
made; changing such a list asks it to keep them. A version restore puts the lists back as they were saved: its rules
only warn. A sort, move or restore (`ExcludePropertyData`) changes no list and warns only about types. The texts are `content_blockListUnderMin`, `content_blockListOverMax` (plural forms),
`content_disallowedBlockType` and `content_wrongBlockSettingsType`.

**In the editor.** The Add button says the settings' `CreateLabel`, else "Add {type}" when the list allows one type,
else "Add block". The bar above its blocks starts with how many it holds, "6 of 8 blocks" (the count in bold) with a
maximum, else "6 blocks", then Expand all (at 768px and below the count alone); its minimum is "At least 2" beside Add.
At the maximum Add and the insert points are left out, not disabled (a move still drops between blocks), and "Maximum
of 8 blocks reached" (`role="status"`) says why, where the nesting limit's line goes (§10). A block of a type the list
no longer allows (its types changed after it was added) has a danger edge and "Not allowed" on its row (described to
its Edit), and under the blocks, once per type, "Video isn't allowed in Page sections. Delete this block before you
change the list." (the list named by its property's name, from the cascading `DynamicContentProperty`); it still
opens, moves and deletes, and a save that changes the list refuses it (`content_disallowedBlockType`); read-only, the
row's badge only. The
page's editor shows a refusal of its own list under the list and in the summary (a list on another tab switches to it);
a refusal of a list inside a block has no field on the page, so it joins the summary headed by its block and list
("Page sections › Our services › Tabs: This list needs at least 2 blocks. Add 1 more."), not the "Not saved" toast; the summary's item
opens the block (R4.14, §3). An open block checks its own lists in the browser too (R4.6, `bl-29`): Done and Back hold
a list changed in its panel, or any list of a new block, to its minimum and maximum, with the same words under the
list and in its tab's count (§3).

## 13. Copy and paste (UI redesign R4.9, M4.8; RV-465–RV-469)

**Copy.** The row's ⋮ menu has **Copy to clipboard** (after Edit and Settings; `blocklist/bl-01x`). It copies the block
as the editor shows it (its unsaved edits included: the list passes every open level's scope drafts), its settings row
(the list's pair) and every block inside it at any depth with their settings rows, walked through each property's
`INestedContentReferenceProvider` (`NestedContentTree`; no editor alias is named), into one `BlockClipboardEntry`: each
row's id, type, name, Published and values by property id, with the label, the type and the page it came from. A
success toast says "'{label}' copied"; a copy that cannot be kept says "'{label}' not copied" and why.

**Where it is kept.** `IBlockClipboardStore` (Core interface, scoped). The default, `BrowserBlockClipboardStore`
(ZauberCMS.Components, `wwwroot/js/block-clipboard.js`), keeps the entries in the browser's local storage under a key
made from the SHA-256 of the signed-in user's id, as Umbraco does: per user, on that browser, through signing out and
restarting, with no expiry; a block copied again replaces its entry; the 20 newest are kept. A site that wants the
clipboard to follow a user between browsers registers its own store (on the server) after `AddZauberCms`. With no store
or no `IBlockClipboardService` registered, the list shows no Copy and no Paste.

**Paste.** Only while a copy on the clipboard can go in the list (its block type is one the list allows):
- the catalogue (R4.3) has two tabs in its header band, **Create new** and **Clipboard** (`bl-02x`, `bl-06`). The
  Clipboard tab (`BlockClipboardView`) lists the copies that fit, newest first, each with its type's icon, its label,
  "{type} · from {page}", **Paste** and a remove ×; a line says when copies of other types are left out; **Clear
  clipboard** asks first, then removes the copies listed. Removing the last copy takes the tabs with it (the search
  has the focus). A copy's Paste closes the panel with it (`ModalResult.Ok(BlockClipboardEntry)`), and the list pastes
  it where the catalogue was opened (an insert point's place, or the end);
- **Paste** beside Add block (`bl-09x`) opens the catalogue on its Clipboard tab, its first Paste focused, and pastes at
  the end. A list that allows one type still adds without the catalogue (R4.3); its Paste is the way to its clipboard.

`IBlockClipboardService.PasteBlockAsync` checks the copy whole with the types as they are now and refuses it, with its
reason in an error toast "'{label}' not pasted", when: its type, or the type of a block inside it, was deleted; the
list does not allow its type; the list is at its maximum; its deepest block would sit deeper than
`BlockLimits.MaxDepth` (the list's level plus the copy's depth); a list inside the copy breaks its own rules as its
property is set now (its minimum, maximum, block types; the save's own text, headed "{block} › {list}:"); or the page
would hold more than `BlockLimits.MaxBlocks` blocks (as stored, with the edit's unsaved blocks, plus the copy). Nothing
is half pasted. Values of properties a type no longer has are left out, and a settings row of another settings type
than its list gives the block's type is left out (RV-420: the block's panel makes one when opened). Accepted, every row
gets a new id, each value is rewritten by its provider's `RemapIds`, the rows become the list's scope's drafts
(`SetDraft`) and the block's id, with its settings row's, joins the list's value (the pair); the row takes the focus
and "{label} pasted at position {n} of {m}" is said. Nothing is stored until the page is saved, as any new block; a
paste into another page or another language copies the values as they are (blocks have no language). An invalid value
inside a pasted block is the page's save's to mark (R4.6, R4.18). Tests: `BlockClipboardTests` (Core, three databases;
E2E), `BlockClipboardViewTests`, `BlockListItemTests.Copy_to_clipboard_in_the_menu_only_when_the_list_copies`.
