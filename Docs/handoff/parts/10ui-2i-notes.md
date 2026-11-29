# 10ui-2i notes (checkpoint)
Worktree C:\Projects\ZauberCMS-10ui2i, branch phase-10ui-2i, base 2e0a607c, port 5710. IDs D470-479, ZA-620-629, ZP-310-319.
Not my files: Editors/**, SortChilden.razor (10ui-2h), MediaSection/Dialogs/MoveMedia (2h: media panels as forms), languages/sitemaps (2g).

## Plan
- ZA-597 (D471): MediaService.GetMediaTreeLevelAsync folder levels OrderBy SortOrder, Name, Id (bin top unchanged);
  GetMediaOrderBy.SortOrder appended; new media in a sorted folder (max>0) gets max+1; SortMediaContextMenu gives the
  children in the tree's order (level query). Test on 3 DBs in TreeLevelTargetTests.
- ZP-262 (D470): restore panel (new) when parent binned or gone; content via SaveContentAsync ParentId changed;
  media RestoreMediaParameters + parent. RecycleBinRestore owns the flow; RestoreContextMenu, RestoreMediaContextMenu,
  ContentEditor + UpdateMediaForm restore callbacks.
- ZA-598 (D472): ContentTypeEditor listens OnContentTypeChanged: fingerprint baseline; clean -> reload, edited -> notice.
- ZP-280 (D473): DeleteContentTypeContextMenu, DeleteRoleContextMenu, DeleteUserContextMenu; pages' Delete buttons
  removed; pages leave on delete (content type: parent folder else Structure; role/user: Users).

## Status (compiles, Components project)
Built: MediaService level order + GetMediaOrderBy.SortOrder + new item max+1 in sorted folder; RestoreMediaParameters
ChangeParent/ParentId; ZA-620 (media move into itself refused, paths below rewritten, StorePathsBelow);
RestoreToPlace.razor (Admin/Shared/Dialogs, public, AllowTopLevel); RecycleBinRestore (RestorePlace record,
ChooseContentPlaceAsync, ChooseMediaPlaceAsync, MediaParameters); callers updated (RestoreContextMenu,
RestoreMediaContextMenu, ContentEditor, UpdateMediaForm). Delete menus: Structure/DeleteContentTypeContextMenu,
UsersMenus/DeleteRoleContextMenu, DeleteUserContextMenu. Pages: Delete buttons + methods removed; ContentTypeEditor
listens (StoredValues/_stored, notice, ShowStoredTypeAsync, LeaveDeletedAsync); RoleEditor/UserEditor leave on delete;
role Save notifies the Users tree (ZA-621 Low). resx: Core Media (2), Shared (8), Structure (8 added, 2 removed),
Users (2). Tests touched: AdminRenderer (IBackOfficeAccessService TryAdd), EditorPanelFixesTests D441.
Findings: ZA-620 (Medium, media move into own folder + stale paths below), ZA-621 (Low, role save not in tree).
UPDATE 2: tests written & passing (Core: Media/MediaOrderAndPlacesTests 3 DBs, Content/ContentRestorePlaceTests 3 DBs,
Content/ContentTypeFolderDeleteTests; Components: Admin/RestoreAndDeleteActionsTests 14). PublicTypes +4. resx removed
users_saveError. EntityActionsMenu: _noneForItem (no button when no item for the loaded item; Admin role).
ZA-622 (Medium) found in browser: folder holding element types/compositions/folders deleted -> orphans; fixed in
ContentService.DeleteContentTypeAsync (AnyAsync ParentId). Docs done: Services.md, AdminUI.md, FrontEnd.md.
Browser verified: media sort (list order, new item last), media restore to top level (light, keyboard, axe),
content restore to Home (dark, axe), deletes (type in use refused, new type deleted+page leaves, role deleted+leaves,
Admin role no Actions, own user refused, new role in tree). Scripts: scratchpad/10ui2i-browser/s2..s6. Site: run.sh/stop.sh.
Full suite before ZA-622: 2700 (2 expected guard failures, fixed).
TODO left: ZA-598 2-session browser check, dark run s6, Roadmap (D470-D473 rows, section, status), report.md,
history.md, doublecheck, audit, full tests, commit.
OLD TODO: tests (new file Admin/RestoreAndDeleteActionsTests.cs; Core media tests 3 DBs), PublicTypes snapshot (+4:
RestoreToPlace, 3 menus), docs, roadmap, audit, browser.
