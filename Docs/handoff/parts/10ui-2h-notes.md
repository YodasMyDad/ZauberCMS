# 10ui-2h notes (worktree C:\Projects\ZauberCMS-10ui2h, branch phase-10ui-2h, base 2e0a607c, port 5700)
IDs: D460–D469, ZA-610–619, ZP-300–309. One commit, not pushed. Return <=200 words.

## Items
- ZP-260 read-only state for property editors (contract + every built-in editor + Block List read-only panel)
- ZA-571 NavigationItemSort Up/Down + focus + polite status (reuse SortChilden)
- ZP-281 sort by name / date created (each way) in SortChilden (+ nav sort by name)
- ZP-231 remainder: Editors/** and Media panels as forms (SaveSubmitsForm + Cancel)

## Decisions (planned)
- D460 contract: IContentProperty.ReadOnly default interface member (get=>false,set{}); DynamicContentProperty
  [Parameter] ReadOnly + cascaded ReadOnlyFields; passes ReadOnly only when editor declares [Parameter] ReadOnly.
- D461 built-in editors' read-only look/behaviour
- D462 Block List read-only: blocks open in a read-only panel (ContentEditor.ReadOnly), Close only
- D463 nav sort Up/Down (shared rows component)
- D464 sort by name/date
- D465 Editors/Media panels as forms

## Progress
- DONE (Components builds 0 warnings): IContentProperty.ReadOnly (=> false default), DynamicContentProperty ReadOnly/Fields/
  IsReadOnly/DeclaresReadOnly + ValueChanged dropped; ReadOnlyFields cascades itself; every Editors/*Property has
  [Parameter] ReadOnly (subagent did simple ones; I did Content/Media pickers, ImageCropper(+js readonly mode),
  Navigation(+NavigationItemEditor ReadOnly), BlockList(+BlockListItem ReadOnly, editors_openItem), ContentEditor ReadOnly
  (IsReadOnly; block panel Close), PickerItem.Draggable (new public param).
- Sort: new public Shared/SortRows<TItem>; SortChilden uses it + 4 sort-by buttons; SortChildrenOrder.SortBy;
  NavigationItemSort uses it + name sort; keys shared_sortBy*, shared_rowsSorted.
- Forms: 17 Editors/Settings panels, ContentLinkDialog, NavigationItemEditor (EditForm + Cancel), NavigationItemSort,
  MoveMedia, UpdateMediaForm (Cancel in panel only), MultipleMediaUpload (ShowCancel param, set by UploadMediaContextMenu).
  Skipped: MediaPickerCropPanel (Done, live changes), TagEditor (writes at once), choosers.
- ZA-610 (Low, older) TagEditor added tag listed with wrong id -> duplicates: reload after add. FIXED.
- ZA-611 to record: TagEditor sort drag-only (Medium, Phase 12).
- DONE: tests Editors/ReadOnlyEditorsAndSortTests.cs (new); updated EditorTypographyTests (D380 two), ContentMediaLayoutTests
  ZA522 (submit form), EditorAndMediaFixesTests ZA539 (submit form); PublicTypes.txt +SortRows`1.
- VERIFIED: Release build 0 warn; full suite 2728 (2726 pass, 2 skipped ZA-472) SQLite+PG+SQL LocalDB+Redis (before doc edits).
- DOCS done: AdminUI.md (binned para, Sort bullet, panel forms list, settings footer), Editors.md (contract ReadOnly
  bullet, settings look, smaller dialogs), BlockListEditor.md §11, Roadmap D460–D465 rows inserted after D445.
- TODO: Roadmap phase section + status line + open list (ZA-571->ZA-611); audit report + history; browser (subagent,
  site on 127.0.0.1:5700, scratch DB scratchpad/10ui2h-site/app.db = worktree's tracked app.db, installer first);
  doublecheck; audit changed (diff 2e0a607c); rebuild+retest; one commit (no app.db).
- Site run: cd ZauberCMS.Web; Zauber__ConnectionString=DataSource=<scratch>/app.db;Cache=Shared; dotnet run -c Release --no-build --urls http://127.0.0.1:5700
