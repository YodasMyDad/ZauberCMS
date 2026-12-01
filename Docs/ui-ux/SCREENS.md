# ZauberCMS admin: complete screen and state inventory

The work list for Design Manager (update the **Mock-up** column as you go) and the screen IDs used in `ROADMAP.md`.
Taken from the code at `origin/rework-2026` **`fee5f1f0`** (30 Nov 2026): every admin route (`@page` / `[Route]`), section, tree, editor, property editor, settings panel, dialog and side panel. Paths are relative to the repo root. `ZC` = `ZauberCMS.Components`.

**Hard rule (Lee, 30 Nov 16:09):** no admin screen or state is built without an approved mock-up. A phase's build starts only when **all** its screens below are mocked up and Lee has seen them.
**Hard rule (Lee, 16:04):** no dead UI. A screen marked **Feature not present** is listed so nothing is forgotten, but it gets **no UI and no mock-up** until Lee approves the feature (see the decision register in `ROADMAP.md`).

Mock-up status values: `Approved` (stage 1, Lee 30 Nov 16:02) · `Drawn, awaiting Lee` · `Redraw needed (M-id)` · `Partly drawn (M-id)` · `Not drawn (M-id)` · `Deferred` · `Parked` · `Not in programme` · `Dropped` · `n/a`. M-ids are design tasks defined in `ROADMAP.md`. Each Mock-up cell starts with its status, then the files drawn so far. Superseded and deferred pages are in the batch folders' `html-superseded/` and `html-deferred/` (see `README.md`).

Phases (see `ROADMAP.md`): P1 Foundation · P2 Shell, navigation and tree · P3 Content workspace · P4 Block list editor · P5 Structure (types) · P6 Media · P7 Settings, languages, SEO, users and roles · P8 Dashboards, sign-in, installer and system states · P9 Accessibility and polish (all) · PB Backend fixes: compositions and element types. Phase `—` = not in the programme.

## A. Foundation and shell
| ID | Area | Screen or state | Route / component | Phase | Mock-up | Notes |
|---|---|---|---|---|---|---|
| A01 | Foundation | Token sheet (palette, type, space, buttons, inputs), light and dark | `Docs/ui-ux/tokens/*` | P1 | Approved: `01-tokens-light`, `01-tokens-dark`; dark values reworked like shadcn's, approved by Lee 1 Dec (M0.8, L-7) | |
| A02 | Shell | Header: sections, search, help, appearance, account | `ZC/Admin/Layout/SectionLayout.razor`, `SectionLinks.razor`, `UserProfile.razor` | P2 | Approved: `02-shell-tree-light/dark`; re-rendered without Search and Help, approved by Lee 1 Dec (M0.1: SB5 and SB10 not in programme, Lee 30 Nov) | No Search and no Help in the header (SB5, SB10: not in programme, Lee 30 Nov) |
| A03 | Shell | Sidebar with nav groups and the "…" group menu | `ZC/Admin/Layout/SectionTrees.razor` | P2 | Approved: `02-shell-tree-*`; re-rendered without Search and Help, approved by Lee 1 Dec (M0.1: SB5 and SB10 not in programme, Lee 30 Nov) | |
| A04 | Shell | Sidebar collapsed (48px rail) and resize | `SectionLayout.razor`, `ZC/wwwroot/js/admin-sidebar.js` | P2 | Approved: `02b-tree-states-*`, last panel; re-rendered without Search and Help, approved by Lee 1 Dec (M0.1: SB5 and SB10 not in programme, Lee 30 Nov) | |
| A05 | Shell | Mobile 390: header, navigation drawer | `SectionLayout.razor` | P2 | Approved: `02c-shell-mobile-390-drawer-*`; re-rendered without Search and Help, approved by Lee 1 Dec (M0.1: SB5 and SB10 not in programme, Lee 30 Nov) | |
| A06 | Shell | Mobile 390: workspace | — | P3 | Approved (light): `02d-shell-mobile-390-workspace-light`; dark not drawn (M3.2) | Dark version not drawn |
| A07 | Shell | Search / command palette (Ctrl+K): empty, typing, results, no results | — (new) | — | Not in programme (SB5, Lee 30 Nov) | Global search is not in the programme (SB5, Lee 30 Nov) |
| A08 | Shell | Account menu and the current-user side panel (name, email, password, admin language) | `ZC/Admin/Layout/UserProfile.razor`, `CurrentUserPanel.razor`, `ProfileMenuItem.razor`, `ZC/Admin/UsersSection/YourAdminLanguage.razor`, `AdminLanguagePicker.razor` | P2 | Approved (Lee, 1 Dec; M2.1): `shell/a08-a` menu, `a08-b` Your account, `a08-c` email link sent, `a08-d` password refused, `a08-e`/`a08-f` panel at 390, `a08-g` 390 menu with the appearance item | |
| A09 | Shell | Skip link and focus order | `SectionLayout.razor` | P2 | Approved: in `02-*`, `03-*` | |
| A10 | Shell | Section load failure ("sections failed", retry) | `SectionLinks.razor` (`_failed`) | P2 | Approved (Lee, 1 Dec; M2.2): `shell/a10-a`, `a10-b` (390) | |
| A11 | Shell | Error boundary in page, navigation and dialogs | `ZC/Shared/AdminErrorBoundary` usages in `SectionLayout.razor` | P8 | Drawn, awaiting Lee: `mockups/screens-05-12/png/s12-a-*`, `s12-c-*` | |
| A12 | Shell | Blazor "unhandled error" bar | `SectionLayout.razor` `#blazor-error-ui` | P8 | Drawn, awaiting Lee: `s12-a-*` | |

## B. Trees (all sections)
| ID | Area | Screen or state | Route / component | Phase | Mock-up | Notes |
|---|---|---|---|---|---|---|
| B01 | Tree | 14 tree states: default, hover, focus, selected, expanded, loading, empty, unsaved, draft, protected, paging, recycle bin link, menu open, collapsed | `ZC/Trees/BaseTree.razor`, `TreeExtensions.cs` | P2 | Approved: `02b-tree-states-light/dark`; Scheduled state removed and paging caption fixed, approved by Lee 1 Dec (M0.4) | No Scheduled state: scheduled publishing is not in the programme (C18) |
| B02 | Tree | Entity actions menu ("…") for content | `ZC/ContextMenus/ContentMenus/*` | P2 | Approved: `02-shell-tree-*`; "Del" hint removed, approved by Lee 1 Dec (M0.4) | The mock-up shows ZauberCMS's own actions. **Build only these:** Create, Copy, Move, Sort, Public access, Culture and hostnames, Refresh, SEO checker, Move to recycle bin |
| B03 | Tree | Entity menus for media, recycle bins, content types, settings, users and roles | `ZC/ContextMenus/{MediaMenus,MediaRecycleBinMenus,RecycleBinMenus,Structure,SettingsMenus,UsersMenus,SectionNavGroups}/*` | P2 | Approved (Lee, 1 Dec; M2.3): `shell/b03-a-tree-menus-*`: row menus for Media, Structure, Settings and Users, and the header and group-caption menus with R2.15's Create role, Create language, Create dictionary item | The same pattern, with each section's real items |
| B04 | Tree | Content tree, Content recycle bin | `ZC/Admin/ContentSection/Navigation/ContentSectionTree.razor`, `RecycleBinTree.razor` | P2 | Approved: `02-*`, `02b-*` | |
| B05 | Tree | Media tree, Media recycle bin | `ZC/Admin/MediaSection/Navigation/MediaSectionTree.razor`, `MediaRecycleBinTree.razor` | P2 | Approved (Lee, 1 Dec; M2.4): `shell/b05-a-media-tree-states-*`; the `s07-*` sidebars follow in M2.6 | |
| B06 | Tree | Structure trees: content types, element types, compositions (with folders) | `ZC/Admin/StructureSection/Navigation/{ContentTypeSectionTree,ElementTypesTree,CompositionsTree}.razor` | P2 | Approved (Lee, 1 Dec; M2.4): `shell/b06-a-structure-tree-states-*`; the `s06-*` sidebars follow in M2.6 | |
| B07 | Tree | Settings trees: settings, languages, advanced (audit log), SEO | `ZC/Admin/SettingsSection/Navigation/*`, `ZC/Seo/Navigation/SettingsSeoTree.razor` | P2 | Approved (Lee, 1 Dec; M2.4): `shell/b07-a-settings-tree-states-*`; the `s11-a-*` sidebars follow in M2.6 | |
| B08 | Tree | Users tree: roles and their users | `ZC/Admin/UsersSection/Navigation/UsersSectionTree.razor`, `ZC/Trees/UsersTree.razor` | P2 | Approved (Lee, 1 Dec; M2.5): `s09-b`, and batch 5 `p02-a/b`, `p04-a…h`, `p05-a…c` redrawn to match: one Roles group, no user nodes, no "+" on roles, "…" (Delete) on every role but Administrators, the role's own icon; a user's page selects no role (RV-21) | |

## C. Content
| ID | Area | Screen or state | Route / component | Phase | Mock-up | Notes |
|---|---|---|---|---|---|---|
| C01 | Content | Content section landing (header + dashboards) | `/admin/content` `ZC/Admin/ContentSection/ContentIndex.razor` | P8 | Drawn, awaiting Lee: `s08-a-*`, `s08-c-*`; new site `s10-b-*`; fixes M8.5 | |
| C02 | Content | Content workspace, Content view | `/admin/content/updatecontent/{id}` `EditContent.razor` › `ContentEditor.razor` | P3 | Approved: `03-workspace-content-light/dark`; variants M3.2 | Visual-only groups: one card per tab |
| C03 | Content | Content workspace, validation errors | `ContentEditor.razor`, `ZC/Shared/FormErrorSummary.razor`, `FieldMessage.razor`, `FieldErrorCount` | P3 | Approved (light): `03-workspace-content-validation-light`; dark M3.2 | Dark not drawn |
| C04 | Content | Footer: Save, Save and publish ▾ (Unpublish, Clear changes) | `ContentEditor.razor`, `ZC/Shared/AdminFooterActions.razor` | P3 | Approved: `03-*`, menu open; Unpublish becomes neutral (M3.2) | Save and preview and Publish with descendants are now approved (SB1, SB2, Lee 30 Nov); Schedule is not in the programme |
| C05 | Content | Unsaved changes: status, "Discard changes?" prompt | `ZC/Shared/UnsavedChangesGuard.razor` | P3 | Redraw needed (M3.3): prompt `s12-a-*`; status in Stage 1 `03-*` | |
| C06 | Content | Info view: links, history (versions), general | `ContentEditor.razor` (`_showInfo`), `ContentVersions.razor` | P3 | Redraw needed (M3.1): `04-workspace-info-light/dark` | "Created by" and page "Referenced by" are scope decisions |
| C07 | Content | Version comparison panel | `ZC/Admin/ContentSection/Dialogs/VersionComparison.razor` | P3 | Not drawn (M3.4) | |
| C08 | Content | Create content: choose a type (with or without a parent) | `/admin/content/createcontent[/{parentId}]` `EditContent.razor` | P3 | Not drawn (M3.4) | |
| C09 | Content | Content list view (children grid) | `ZC/Admin/ContentSection/ContentListView.razor` | P3 | Drawn, awaiting Lee: `s09-a-*`, `s09-c-*`, `s09-d-*`, confirm `s12-b-*` | Bulk selection PARKED (B7, Lee 30 Nov; `s07-e-*` is a parked reference, in `screens-05-12/html-deferred/`). No checkboxes or bulk bar in main states |
| C10 | Content | Copy, Move, Sort children panels | `Dialogs/CopyContent.razor`, `Dialogs/MoveContent.razor`, `ZC/Shared/SortRows.razor` / `SortableList.razor` | P3 | Not drawn (M3.4) | |
| C11 | Content | Public access (restrict to roles) | `Dialogs/RestrictAccess.razor` | P3 | Not drawn (M3.4) | |
| C12 | Content | Culture and hostnames | `Dialogs/CultureDomains.razor` | P3 | Not drawn (M3.4) | |
| C13 | Content | Unpublished content list | `Dialogs/UnpublishedContentList.razor` | P8 | Not drawn (M8.2) | Opened from the dashboard |
| C14 | Content | Recycle bin item (read-only) and "Restore to a chosen place" | `ZC/Admin/Shared/RecycledItemNotice.razor`, `ZC/Admin/Shared/Dialogs/RestoreToPlace.razor` | P3 | Redraw needed (M3.8): batch 5, redrawn 30 Nov for U5: `p08-a`…`p08-j` (read-only item `p08-a-*`, Restore to a chosen place `p08-b-*`, bin row menu `p08-c-*`, mobile item `p08-f-*`, bin list `p08-g-*`, empty `p08-h-*`, mobile drawer link `p08-i-*`, mobile list `p08-j-*`) | U5 resolved (Lee 19:15): the recycle bin is the link pinned to the sidebar foot with a count badge (s07-a), in Content and Media, never a tree group. The badge is `TreeLevel.TotalItems`, a plain number: no new backend. Opening it lists the binned items in the workspace; Restore and Delete stay on each row's menu. That list page is its own screen: **C21** (Content) and **G08** (Media). |
| C15 | Content | Delete, empty bin and delete-permanently confirms | `DeleteContentContextMenu.cs`, `RecycleBinMenus/*` (Radzen confirm) | P3 | Partly drawn (M3.4): screens 5–12 batch (move-to-bin and empty-bin confirms `s12-a/b/d-*`; delete permanently uses the same destructive pattern) | |
| C16 | Content | SEO checker panel (from the tree) | `ZC/Seo/SeoChecker.razor`, `SeoCheckerContextMenu.cs` | P7 | Not drawn (M7.9) | |
| C17 | Content | Save and preview / Preview on site | — | P3 | Not drawn (M3.5) | Approved: SB1, Lee 30 Nov |
| C18 | Content | Schedule publish | — | — | Not in programme (Lee 30 Nov) | |
| C19 | Content | Publish with descendants | — | P3 | Not drawn (M3.5) | Approved: SB2, Lee 30 Nov |
| C20 | Content | Create from blueprint / blueprints | — | — | Not in programme (Lee 30 Nov) | Recommended: drop |
| C21 | Content | Content recycle bin page: list, row menus, Empty recycle bin, read-only item | `/admin/content/recyclebin` (new) | P3 | Drawn, awaiting Lee: `p08-g`, `p08-h`, `p08-j`, `p08-c`; redraws M3.8 | New screen (review AD-3): the pinned bin link opens it |

## D. Block list editor (incl. nested to any depth)
| ID | Area | Screen or state | Route / component | Phase | Mock-up | Notes |
|---|---|---|---|---|---|---|
| D01 | Block list | List in a property: empty, one block, many blocks | `ZC/Editors/BlockListEditorProperty.razor`, `Components/BlockListItem.razor` | P4 | Drawn, awaiting Lee: `mockups/blocklist/png/bl-01-list`, `bl-09-empty`, `bl-10-mobile-390-list`; redraws M4.7 | See `BLOCKLIST-CURRENT.md`. Copy/clipboard parts of `bl-01` and `bl-09`: DEFERRED (B1, Lee 30 Nov); main states drawn without them, clipboard versions in `bl-01x-list-deferred-clipboard`, `bl-09x-empty-deferred-clipboard` (`blocklist/html-deferred/`). Mobile ⋮ menu open: `bl-12-mobile-390-row-menu` |
| D02 | Block list | Block row: preview, label, unpublished, hover, focus, drag handle, move up/down, edit, delete | `BlockListItem.razor`, `BlockPreview.razor` | P4 | Drawn, awaiting Lee: `bl-00b-block-states`, `bl-01-list`; redraws M4.7 | |
| D03 | Block list | Insert points between blocks ("Add a block before …") | `Components/BlockListDropZone.razor` | P4 | Drawn, awaiting Lee: `bl-00b-block-states` Hover; redraws M4.7 | |
| D04 | Block list | Drag in progress, drop targets | `BlockListItem.razor`, `BlockListDropZone.razor` | P4 | Drawn, awaiting Lee: `bl-08-drag`, keyboard lift in `bl-00b`; redraws M4.7 | No Umbraco drag reference (headless capture gap) |
| D05 | Block list | Block catalogue (choose element type): cover images, search, empty | `ZC/Editors/Dialogs/ListContentTypes.razor` | P4 | Drawn, awaiting Lee: `bl-02-catalogue`; redraws M4.7 | Groups and cover images per type: B3 yes (Lee, 30 Nov); panel size per type dropped (L-6, 1 Dec). Clipboard tab: DEFERRED (B1); main `bl-02` has none, clipboard version in `bl-02x-catalogue-deferred-clipboard` (`blocklist/html-deferred/`) |
| D06 | Block list | Block editing side panel (level 1) with block footer (Save, Cancel, Published) | `ContentEditor.razor` (`IsBlockList`) via `ModalService.OpenSidePanel` | P4 | Drawn, awaiting Lee: `bl-03-edit-panel`, `bl-11-mobile-390-panel`; redraws M4.7 | Footer Save renamed Done: Dev decision |
| D07 | Block list | Stacked panels at depth 2, 3 … 20 (offsets, breadcrumb, back) | `ContentEditScope.BeginChild()` | P4 | Drawn, awaiting Lee: `bl-04-nested-level2`, `bl-05-nested-level4-stacked`; redraws M4.7 | Depth limit `NestedContentTree.MaxDepth = 20` (state in `bl-00b`) |
| D08 | Block list | Nested list inside a block, inside a block | — | P4 | Drawn, awaiting Lee: `bl-04`, `bl-05`, container rows in `bl-00b`; redraws M4.7 | |
| D09 | Block list | Validation in a nested block (and bubbling to parents) | — | P4 | Drawn, awaiting Lee: `bl-07-validation-bubbled`; redraws M4.7 | P4: opened blocks only (Lee, 30 Nov). Bubbling from unopened blocks (B5 server-side) deferred. Copy/clipboard parts: DEFERRED (B1) |
| D10 | Block list | Read-only list (recycle bin): Open … | `BlockListEditorProperty.razor` (`ReadOnly`) | P4 | Drawn, awaiting Lee: `bl-00b` Read-only; redraws M4.7 | |
| D11 | Block list | Delete-block confirm, and limit messages (5,000 blocks, depth) | `DialogService.Confirm` in `BlockListEditorProperty.razor` | P4 | Drawn, awaiting Lee: `bl-00b` Delete confirm, List full, Depth limit; redraws M4.7 | 5,000-block cap reuses the List full message |
| D12 | Block list | Collapse / expand, collapse all | — | P4 | Drawn, awaiting Lee: `bl-01-list`, `bl-00b` Expanded; redraws M4.7 | New UI (no backend). Lee approves the mock-up |
| D13 | Block list | Copy / paste / clipboard | — | Deferred | Deferred (B1, Lee 30 Nov): its pages are now in `blocklist/html-deferred/`: `bl-06-clipboard-paste-deferred`, `bl-01x-list-deferred-clipboard`, `bl-02x-catalogue-deferred-clipboard`, `bl-09x-empty-deferred-clipboard` | Not in scope now. No Copy icon, Clipboard tab or Paste button until Lee approves B1 |
| D14 | Block list | Block settings (a second element per block) | — | P4 | Partly drawn (M4.2): Settings tab in `bl-05`; row icon | B2 yes (Lee, 30 Nov): a separate Content row per block (data-model change) |
| D15 | Block list | Min/max and hard allowed-types messages | — | P4 | Drawn, awaiting Lee: `bl-00b` List full, Type not allowed; `bl-09`; redraws M4.7 | Small backend (B4 yes, Lee 30 Nov: enforced on save) |
| D16 | Block list | List settings panel (stylesheets, allowed element types) | `ZC/Editors/Settings/BlockListEditorSettings.razor` | P4 | Drawn, awaiting Lee: `editor-settings` `f10-b`; v2 M4.1 | |

## E. Property editors (in the content workspace) and their dialogs
| ID | Area | Screen or state | Route / component | Phase | Mock-up | Notes |
|---|---|---|---|---|---|---|
| E01 | Editors | Text, Text area, Numeric, Switch, Rating | `ZC/Editors/{TextProperty,TextAreaProperty,NumericProperty,SwitchProperty,RatingProperty}.razor` | P3 | Partly drawn (M3.6): text rows in `03-*` | Each with default, focus, error, read-only |
| E02 | Editors | Dropdown, Checkbox list, Radio list, Tags | `{DropdownListProperty,CheckboxListProperty,RadioButtonListProperty,TagsProperty}.razor` | P3 | Not drawn (M3.6) | |
| E03 | Editors | Date picker, Colour picker, Colour theme picker | `{DatePickerProperty,ColourPickerProperty,ColourThemePickerProperty}.razor` | P3 | Not drawn (M3.6) | |
| E04 | Editors | Content picker and its picker panel | `ContentPickerProperty.razor`, `ZC/Shared/ItemChooser.razor`, `PickerItem.razor` | P3 | Partly drawn (M3.6): picked-item card in `03-*` | |
| E05 | Editors | Media picker, crops panel, multiple upload | `MediaPickerProperty.razor`, `Components/MediaPickerCropPanel.razor`, `MultipleMediaUpload.razor` | P3 | Partly drawn (M3.6): media card in `03-*` | |
| E06 | Editors | Image cropper (focal point, named crops) | `ImageCropperProperty.razor` | P3 | Not drawn (M3.6) | |
| E07 | Editors | Rich text editor (Radzen) toolbar and Insert link / Insert media | `RichTextEditorProperty.razor`, `Dialogs/RichTextEditor/{InsertLink,InsertMedia}.razor` | P3 | Partly drawn (M3.6): toolbar in `03-*` | |
| E08 | Editors | TinyMCE, ZauberCMS editor, Code editor | `TinyMceProperty.razor`, `ZauberCMSEditorProperty.razor`, `CodeEditorProperty.razor` | P3 | Not drawn (M3.6) | |
| E09 | Editors | Navigation editor, item editor, item sort | `NavigationProperty.razor`, `Dialogs/NavigationItemEditor.razor`, `NavigationItemSort.razor` | P3 | Not drawn (M3.6) | |
| E10 | Editors | Content link dialog | `Dialogs/ContentLinkDialog.razor` | P3 | Not drawn (M3.6) | |
| E11 | Editors | List manager, Dictionary manager, API keys picker | `ListManagerProperty.razor`, `DictionaryManagerProperty.razor`, `ApiKeysPickerProperty.razor`, `ZC/Shared/ListEditor.razor`, `DictionaryEditor.razor` | P3 | Not drawn (M3.6) | |
| E12 | Editors | Material icon picker and icon dialog | `MaterialIconsPickerProperty.razor`, `Dialogs/ListMaterialIconsDialog.razor` | P3 | Not drawn (M3.6) | Also used by the type editor |
| E13 | Editors | Google Maps, Custom component picker, SEO property | `GoogleMapsProperty.razor`, `CustomComponentPicker.razor`, `SeoProperty.razor` | P3 | Not drawn (M3.6) | |
| E14 | Editors | Editor notes and notes dialog | `EditorNotesProperty.razor`, `Dialogs/EditorNotesDialog.razor` | P3 | Not drawn (M3.6) | |

## F. Structure: content types, element types, compositions
| ID | Area | Screen or state | Route / component | Phase | Mock-up | Notes |
|---|---|---|---|---|---|---|
| F01 | Structure | Structure landing (dashboards: main, info) | `/admin/structure` `StructureIndex.razor`, `ZC/Admin/Dashboards/{MainStructureDashboard,StructureInfoDashboard}.razor` | P8 | Drawn, awaiting Lee: screens 5–12 batch (`s08-b-*`, Latest content types tab and the dashboard template) + batch 4 (`t09-structure-info`, Info tab) | |
| F02 | Structure | Type editor, **Design** view: name, alias, icon, tabs, property rows (as group cards) | `/admin/structure/updatecontentype/{id}` `ContentTypeEditor.razor` | P5 | Redraw needed (M5.1): screens 5–12 batch (`s06-a-*`, second round 30 Nov: today's `PropertyEditor` row, name inline, no "Change editor") + batch 4 (`t01-a-type-design`, `t01-b-type-empty-tab`, mobile `t10-a-mobile-390-type-design`); composition Design: batch 7 `t08-a-composition-design-B8` (replaces batch 4 `t08-a-composition-design`, superseded, `types/html-superseded/`; header count, B8 yes, Lee, 30 Nov) | The same workspace pattern as C02. **Detailed reference: batch 4 `t01`** (`mockups/types/`) |
| F03 | Structure | Type editor, **Structure** view: allowed at root, allowed children, compositions | `ContentTypeEditor.razor` (`structure_viewStructure`; `ContentType.AllowAtRoot`, `AllowedChildContentTypes`) | P5 | Redraw needed (M5.1): batch 4 `t05-type-structure-permissions`; T1 decided (Lee, 30 Nov): Allowed child content types is the chips multi-select, as drawn in `t05` | This is ZauberCMS's "permissions / allowed children": allowed at root, allowed child types, list view. Compositions are in Settings (F05) T1 (Lee 19:14): chips on Allowed child content types only. `t05` (batch 4) is final. |
| F04 | Structure | Type editor, **Templates** view (choose views) | `ContentTypeEditor.razor` (`structure_viewTemplates`) | P5 | Drawn, awaiting Lee: batch 7 `t06-type-templates` (today's `RadzenListBox`, replaces batch 4 `t06`; T1 chips is for the Structure tab only, Lee, 30 Nov) | Views are code. **A template editor is not present** (and not wanted, code-first) |
| F05 | Structure | Type editor, **Settings** view (block label, element options …) | `ContentTypeEditor.razor` (`structure_viewSettings`) | P5 | Redraw needed (M5.1): batch 7 (`t07-a-type-settings`, Compositions as today's `RadzenListBox`, and `t08-b-composition-settings-B8`, Used by, replace batch 4's) + batch 4 (`t07-b-element-type-settings`); composition Design `t08-a-composition-design-B8` (batch 7) | Element types and compositions have only Design and Settings. "Used by" (B8): yes, Lee 19:14, batch 7 (R5.12). Compositions stay `RadzenListBox` (T1 is for the Structure tab only) |
| F06 | Structure | Reorder mode (tabs and properties, composition order) | `ContentTypeReorder.razor` | P5 | Redraw needed (M5.1): `s06-b-*` | Detailed reference for the type header and rows: batch 4 `t01` |
| F07 | Structure | Add tab, Change tab | `Dialogs/AddTab.razor`, `Dialogs/ChangeTab.razor` | P5 | Redraw needed (M5.1): batch 4 `t04-a-add-tab`, `t04-b-move-to-tab` | |
| F08 | Structure | **Property editor picker** (choose an editor for a new property) | `Dialogs/ListContentTypeProperties.razor` | P5 | Redraw needed (M5.1): batch 7 with categories (B10): `t02-a-editor-picker-categories-B10`, `t02-b-editor-picker-search-B10`, mobile `t10-b-mobile-390-editor-picker-B10`. All 29 real editors. Replaces batch 4 `t02-a-editor-picker`, `t02-b-editor-picker-search`, `t10-b-mobile-390-editor-picker` (superseded, `types/html-superseded/`) (B10 yes, Lee, 30 Nov; R5.14) | |
| F09 | Structure | **Property settings panel** (name, alias, description, editor config) | `Dialogs/ContentTypePropertySettingsEditor.razor`, `ZC/Admin/Shared/PropertyEditor.razor` | P5 | Drawn, awaiting Lee: batch 4 (row in `t01-a`; panel `t03-a-property-editor-settings`, superseded, `types/html-superseded/`, replaced by `f10-a` in batch 6) | This is where editor configuration lives (per property; B9 shared data types dropped) |
| F10 | Structure | Each editor's settings form (17) | `ZC/Editors/Settings/*Settings.razor` (block list, code, colour theme, content picker, date, editor note, Google Maps, image crops and cropper, list, media picker, numeric, rating, RTE, tags, text, TinyMCE, ZauberCMS editor) | P5 | Drawn, awaiting Lee: batch 6, all 17 forms, `f10-a`…`f10-r`, plus mobile `f10-s`; add `f10-j-b` (M5.8). f10-a replaces batch 4 `t03-a` (FLAGS S1; superseded, `types/html-superseded/`). The list form has two pages, Settings and Data (`f10-i`, `f10-j`). Crops are `f10-h`, and also in media picker `f10-k`. Block list is `f10-b`. | Drawn from `ZC/Editors/Settings/*.razor` and their models. ListPropertySettings is shared by Checkbox, Dropdown and Radio button lists; TextContentSettings by Textbox and Text area. Multi-selects are today's ListBox (T1). |
| F11 | Structure | Property validation settings, Change alias | `ZC/Admin/Shared/Dialogs/PropertyValidationSettings.razor`, `ChangeAlias.razor`, `PropertyValidationSetting.razor` | P5 | Redraw needed (M5.1): batch 4 `t03-b-property-validation`, `t03-c-change-alias` | |
| F12 | Structure | Create type / element type / composition / folder; copy type | `/admin/structure/create*` routes in `ContentTypeEditor.razor` | P5 | Not drawn (M5.2) | |
| F13 | Structure | Move type panel; delete-type confirm | `Dialogs/MoveContentType.razor`, `DeleteContentTypeContextMenu.cs` | P5 | Partly drawn (M5.3): batch 7 `t11-a-delete-composition-in-use-B8` (names the types, Close only) and `t11-b-delete-composition-unused` (B8, Lee, 30 Nov; R5.13); move type panel not drawn | |
| F14 | Structure | Type export / import | `IContentService.ExportContentTypeAsync` / `ImportContentTypeAsync` (find the UI entry point in P5) | P5 | Not drawn (M5.4) | |
| F15 | Structure | **Data types** (list and editor) | — | Scope | Dropped | Editor settings are per property (F09). Shared data types would be new backend. **Dropped** (B9 / SB16, Lee, 30 Nov; R5.8 in `ROADMAP.md` Dropped). Not drawn |
| F16 | Structure | **Media types** (list and editor) | — (`MediaType` is a fixed enum) | Scope | Not in programme | Batch 5: not drawn (hard rule). The fixed types show only as G01's Type column and H02's Allowed file types. |
| F17 | Structure | **Member types** | — | Scope | Not in programme | Roles carry their own tabs and properties (I04); there are no member types. Batch 5: drawn as role tabs and properties, `p02-a-*`, `p02-b-*` (FLAGS U2) |

## G. Media
| ID | Area | Screen or state | Route / component | Phase | Mock-up | Notes |
|---|---|---|---|---|---|---|
| G01 | Media | Media landing (dashboard) | `/admin/media` `MediaIndex.razor`, `Dashboards/MainMediaDashboard.razor` | P8 | Drawn, awaiting Lee: batch 5 `p09-a-*`, mobile `p09-b-*` | |
| G02 | Media | Folder: grid view, table view, empty, loading, "Show more" | `/admin/media/folder/{id}` `Folder.razor` | P6 | Redraw needed (M6.4): `s07-a/b/f-*`; empty `s10-a-*`; loading uses the `s09-c-*` skeleton | |
| G03 | Media | Folder: drag-over upload, upload progress, upload errors | `Folder.razor`, `ZC/Editors/MultipleMediaUpload.razor` | P6 | Redraw needed (M6.4): `s07-c-*`, ready `s07-d-*`, busy `s07-g-media-upload-busy-*` (busy and ready only, never a % progress) | |
| G04 | Media | Folder: bulk selection bar | — | Parked | Parked (B7, Lee 30 Nov): its page is now in `screens-05-12/html-deferred/` (`s07-e-media-bulk-B7`) | Bulk backend (small). No checkboxes, bulk bar or bulk actions until Lee approves B7 |
| G05 | Media | Media item workspace (image, file, SVG), with usage ("Referenced by") | `/admin/media/updatemedia/{id}` `UpdateMedia.razor`, `Dialogs/UpdateMediaForm.razor` | P6 | Not drawn (M6.1) | |
| G06 | Media | Create media, Create folder | `/admin/media/createmedia[/{parent}]` `CreateMedia.razor`; `/admin/media/createfolder[/{parent}]` | P6 | Not drawn (M6.2) | |
| G07 | Media | Move media panel; delete / empty bin / restore | `Dialogs/MoveMedia.razor`, `MediaRecycleBinMenus/*` | P6 | Partly drawn (M6.3): batch 5 (media bin list and row menu `p08-d-*`, delete permanently `p08-e-*`; Empty recycle bin in the bin page header, U5). Move media panel not drawn | The media bin list page is **G08**. |
| G08 | Media | Media recycle bin page | `/admin/media/recyclebin` (new) | P3 | Drawn, awaiting Lee: `p08-d`, `p08-e`; redraws M3.8 | New screen (review AD-3) |

## H. Settings, languages, SEO, logs
| ID | Area | Screen or state | Route / component | Phase | Mock-up | Notes |
|---|---|---|---|---|---|---|
| H01 | Settings | Settings landing | `/admin/settings` `SettingsIndex.razor` | P8 | Not drawn (M8.1) | |
| H02 | Settings | **Global settings**: General, Media and Identity tabs | `/admin/settings/globalsettings` `GlobalSettings.razor` | P7 | Drawn, awaiting Lee: General `s11-a-*`, save error `s12-f-*`, Media `p06-a-*`, Identity `p06-b-*`, mobile `p06-c-*` in batch 5; fixes M7.10 | Also API keys (`ApiKeyEdits.cs`), admin IP allow-list. s11-a Default language redrawn as today's text box (MaxLength 14), 30 Nov. s11-a API keys redrawn as today's control (+ / − IconButtons, no red delete), 30 Nov; s12-f re-rendered to match. |
| H03 | Settings | **Languages** list, Create language | `/admin/settings/languages` `Languages.razor`, `Dialogs/CreateLanguage.razor` | P7 | Redraw needed (M7.4): batch 5 list `p03-a-*`, Create language `p03-b-*`, delete confirm `p03-c-*` | |
| H04 | Settings | **Dictionary** list, Save dictionary item | `/admin/settings/languagedictionaries` `LanguageDictionaries.razor`, `Dialogs/SaveLanguageDictionary.razor` | P7 | Redraw needed (M7.4): batch 5 list `p03-d-*`, dictionary item `p03-e-*`, mobile `p03-f-*` | |
| H05 | Settings | **Audit log** | `/admin/settings/auditlog` `AuditLog.razor` | P7 | Drawn, awaiting Lee: batch 5 `p07-a-*`, mobile `p07-b-*`; fixes M7.8 | This is ZauberCMS's "logs" |
| H06 | Settings | System log viewer (application logs) | — | Scope | Not in programme | |
| H07 | SEO | Page checker | `/admin/seo/pagechecker` `ZC/Seo/PageChecker.razor` | P7 | Not drawn (M7.9) | |
| H08 | SEO | Redirects list, Add/edit redirect | `/admin/seo/redirects` `SeoRedirects.razor`, `Seo/Dialogs/AddEditRedirect.razor` | P7 | Not drawn (M7.9) | |
| H09 | SEO | Sitemaps list, New sitemap | `/admin/seo/sitemaps` `SeoSitemaps.razor`, `Seo/Dialogs/NewSitemap.razor` | P7 | Not drawn (M7.9) | |
| H10 | Plugins | `/admin/forms` route constant | `ZauberCMS.Core/Urls.cs:11` (`AdminFormsBaseUrl`) | — | n/a | Constant only; no screen in this repo. A plugin's screens follow the guide |

## I. Users, roles, members
| ID | Area | Screen or state | Route / component | Phase | Mock-up | Notes |
|---|---|---|---|---|---|---|
| I01 | Users | Users landing (latest users, latest roles) | `/admin/users` `UsersIndex.razor`, `Dashboards/{LatestUsersDashboard,LatestRolesDashboard}.razor` | P8 | Drawn, awaiting Lee: batch 5 `p04-a-*` | |
| I02 | Users | Users list per role | `/admin/users/list/{roleId}` `UsersList.razor` | P7 | Drawn, awaiting Lee: `s09-b-*`; empty role `s09-c-*`; fixes M7.5 | |
| I03 | Users | **User editor** (profile, roles, password, admin language, delete) | `/admin/users/edit/{id}` `UserEditor.razor`, `Dialogs/UpdateRoles.razor`, `Dialogs/ChangePassword.razor` | P7 | Redraw needed (M7.2, M7.6): batch 5 `p04-b-*`, Update roles `p04-c-*`, Change password `p04-d-*`, delete `p04-e-*`, mobile `p04-h-*` | |
| I04 | Users | **Role editor** (user groups): name, **section access (permissions)**, role tabs and properties | `/admin/users/addrole`, `/admin/users/editrole/{id}` `RoleEditor.razor` | P7 | Redraw needed (M7.2, M7.3, M7.7): batch 5 sections `p04-f-*`, Administrators `p04-g-*`, role tabs and properties `p02-a-*`, empty tab `p02-b-*` | Roles are the user groups. Section access per role (D38) |
| I05 | Users | **Invite user** | — | Scope | Not in programme | |
| I06 | Members | **Members** as a separate section (list, editor) | — | Scope | Not in programme | Members are users in member roles, managed through I02–I04. Batch 5: a member is drawn in the user editor with the role's tabs, `p05-a-*`, `p05-b-*`, `p05-c-*` (FLAGS U3) |
| I07 | Users | Granular permissions (per node, per action) | — | Scope | Not in programme | Only section access and per-page "Public access" for members exist |

## J. Sign-in, account, installer and system states
| ID | Area | Screen or state | Route / component | Phase | Mock-up | Notes |
|---|---|---|---|---|---|---|
| J01 | Account | Sign in | `/Account/Login` `ZC/Account/Pages/Login.razor` (in `ZC/Pages/BlankLayout.razor`) | P8 | Drawn, awaiting Lee: `s11-b-*`, `s11-c-*`; fixes M8.3 | |
| J02 | Account | Forgot password, Reset password | `/Account/ForgotPassword`, `/Account/ResetPassword` | P8 | Not drawn (M8.4) | |
| J03 | Account | Register, Confirm email, External login | `/Account/Register`, `/Account/ConfirmEmail`, `/Account/ExternalLogin` | P8 | Not drawn (M8.4) | Register only when the registration switch is on |
| J04 | Account | Access denied (403) | `/Account/AccessDenied` | P8 | Not drawn (M8.4) | |
| J05 | Installer | Database step, Setup step, Manual step, Messages and notices | `ZauberCMS.Core/Installer/Components/Installer*.razor` | P8 | Not drawn (M8.4) | Also the "existing site: administrator only" path (D500) |
| J06 | System | Admin 404 (unknown admin route) and 403 (section not allowed) | `Routes.razor` / `AuthorizeSection` | P8 | Not drawn (M8.4) | |
| J07 | System | Admin IP allow-list refusal (403) | `ZauberCMS.Core/Membership/Middleware/AdminAccessMiddleware.cs` | P8 | Not drawn (M8.4) | A plain response today; it gets a static page in the account card (review decision RV-11) |
| J08 | Site fallbacks | New install, missing view, 404 (in the account card layout) | `ZC/Pages/{NewSite,MissingView,NotFound404}.razor` | P8 | Not drawn (M8.4) | Front-end fallbacks that share the account layout. Restyle only, to match J01 |

## K. Cross-cutting states (every screen)
| ID | State | Applies to | Phase | Mock-up | Notes |
|---|---|---|---|---|---|
| K01 | Empty states (section, folder, list, tree, search, recycle bin) | All lists, trees and dashboards | P8 (component in P3) | Drawn, awaiting Lee: `s10-a-*`, `s10-b-*`, `s09-c-*`; tree empty Stage 1 `02b-*` | Each one must use real data and offer a real action |
| K02 | Loading (skeletons after 300 ms; busy buttons) | All | P3 | Partly drawn (M3.7): tree loading `02b-*`; list skeleton `s09-c-*`; busy buttons not drawn | |
| K03 | Toasts (success, info, warning, error) and confirm dialogs | All | P3 | Drawn, awaiting Lee: `s12-a…f-*` | |
| K04 | Side panel shell: one width `min(1200px, window − 64px)`, stacked 64px a level, header, body, footer | All side panels | P3 | Approved (Lee, 1 Dec; M0.7, the one width): width sheet `s05-a-*`, a whole page `s05-b-*`, stacked `s05-c-*`, mobile `s05-d-*`; stacked also in `bl-04`, `bl-05` (M0.7, L-6) | One width since 1 Dec (L-6) |
| K05 | Dark theme of every screen | All | per phase | Every mock-up has light and dark, except `00-direction`, `02d-shell-mobile-390-workspace`, `03-workspace-content-validation` and `bl-00-overview` (overview boards; A06 and C03 dark are M3.2) | Every new mock-up needs light and dark |
| K06 | Mobile 390 and tablet 768 of every screen | All | per phase | 390 drawn per screen; 768 is built from the guide's §10 responsive rules and checked by snapshots, with no separate mock-ups (review decision RV-9) | |
| K07 | Read-only (recycle bin) variants | Content, media, block list | P3/P4/P6 | Partly drawn (M3.8, M4.2, M6.5): batch 5 (content `p08-a-*`, `p08-f-*`); media and block list read-only not drawn | |
| K08 | Focus, keyboard and reduced motion | All | P9 | Partly drawn (P9): focus rings in stage 1 | |
