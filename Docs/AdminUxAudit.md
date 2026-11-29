# Admin UX audit — editing and structure

Pictures to review and to build from: the canvas
`C:\Users\LeeMessenger\.cursor\projects\c-Projects-ZauberCMS\canvases\admin-ux-target.canvas.tsx`
(Edit page, Page info, Find a page, Design a type, Type structure). The words below are that
layout. If a screen and this file disagree, the canvas is what a person should see.

Working document for the v5 admin, measured against the Umbraco 17 LTS backoffice
(docs.umbraco.com, CMS 17.latest: Interface, Creating/Saving/Publishing, Editing existing content,
Defining content, Using tabs). Screens looked at: the section bar, the content tree, a content
workspace (Home), the save footer, the Info view, a collection list, the document-type create menu,
the document-type name row, the Structure view, the Design canvas, and Reorder.

This is an information-architecture and interaction pass. It is not a reskin. ZauberCMS stays on
Radzen's WCAG material theme and the type scale in `admin-type.css` (Roadmap D360–D406). Do not
introduce Umbraco's navy bar, coral underline colour, or a second typeface. Match how a screen is
organised and how an action is reached.

Do not add a public component (`PublicApiTests`). Do not add a table or a column. Do not rename a
public type. New text is an `L["area_name"]` key in the area's `.resx`, with a `<comment>`, and
every key is read by code (`ZauberTextResourceTests` fails on a missing key and on an unused one).
No inline font size, weight or family, no raw `<h1>`–`<h6>`, no Tailwind colour utility, no hex
(`TypographyGuardTests`). Buttons stay on D372: Save is Success with the save icon; a page's other
actions are Base, outlined; a quiet action is Base, text, small. No `ButtonStyle.Info`, `Danger`,
`Warning` or `Secondary` for an action. A destructive action is not a filled red button in the
middle of a form.

## Who the screens are for

Two people, two jobs.

**An editor** opens Content, finds a page, changes its fields, and either keeps a draft or publishes.
They need to see, without hunting, whether the page is live, where they are in the tree, and the
one green action that makes it live. URL, template, id, dates and history are housekeeping. They
are not another content tab sitting next to "Hero".

**Someone defining a type** opens Structure, names the type, and designs its fields. Design,
structure, templates and settings are different jobs. They are not one System tab. A property is a
row on a canvas, not a form with a column of full-height buttons.

## What Umbraco 17 actually does

Content workspace, from the 17 docs screenshots:

- Top bar: sections as text. The current section is an underline, not a filled button.
- Tree: white, the open node tinted. The section title has `…` and `+`. Recycle bin is a node.
- Workspace header: one name field across the top. To its right, workspace views with an icon and
  a label (`Content`, `Info`), the current one underlined. `Actions` is a menu.
- Content view: groups as quiet cards. Label and grey description on the left, the editor on the
  right. Same shape as `EditorRow` + `PropertyInfo`. Do not rebuild that.
- Footer, stuck to the bottom: breadcrumb on the left (`Content / Home`). On the right, `Save and
  preview` as text, `Save` as a light button, `Save and publish` as the green button with a menu.
  Unpublish lives in that menu, not as a sibling of Save.
- Info view: publication status as a badge (`Published`), links, history, document type, template,
  id. Not mixed into the field tabs.
- Collection (list view): columns Name, Publication status (a green `Published` pill), Last edited,
  Updated by. Create sits above the list.

Document type, from the same docs:

- Header row: icon, name field, lock + alias on the same line. Description under the name.
- Workspace views on that row: `Design`, `Structure`, `Settings`, `Templates`. Icon + label,
  current one underlined.
- Design: `+ Add tab` as text. `Compositions` and `Reorder` as small buttons. Each group is a box.
  A property row is name, lock + alias, description on the left; the editor as a chip on a grey
  bar; a gear and a trash icon, small, on the right. `Add property` is inside the group. A group
  has a trash, not a red button floating in the empty space.
- Structure: a box titled Structure. Allow at root is a switch with its label. Allowed children
  are chosen items plus a dashed Choose. List view is configured here, not beside the fields.
- Reorder (the tabs article): drag handle, a number, and arrows. Arrows are not a coloured style
  of their own. The Design canvas is the normal view; Reorder is a mode you leave with
  "I am done reordering".

## What is already right — leave it

`AdminPageHeader`, `AdminBox`, `AdminFooterActions`, `EditorRow`, `PropertyInfo`, the type roles,
the resizable tree, validation under the field, unsaved-changes guard, the content editor's
breadcrumb in the footer, Save and publish as the Success button. Property rows on a **content**
page (label left, editor right) already match Umbraco. Do not turn those into the design-canvas
row. The design-canvas row is only for editing a content type or a role.

## Gaps

1. **An editor cannot see publish state.** Under the name, "last updated" and, when there is a
   draft, `(Contains Unpublished Changes)` in the error colour. There is no Published / Not
   published state. The tree only italicises those pages (contrast fix, ZA-432). The list view
   has no publication column.
2. **Housekeeping is a content tab.** System (id, template, URL, hide from navigation, redirect,
   dates, who updated) and Versions sit in the same tab strip as the page's own tabs. Umbraco's
   Info view is where that lives. An editor looking for the body copy should not pass an id.
3. **The footer is a row of equal buttons.** Clear changes, Unpublish and Save and publish share
   the right side. Save without publishing is a menu item (`Save Only`). Umbraco always shows
   Save, and puts Unpublish in the publish menu.
4. **A content type is one form with a System tab.** Allow at root, allowed views, allowed
   children, compositions, element type, list view and the dates are one tab. The header is a row
   of identical outlined buttons: Reorder, Add property, Add tab, Edit tab.
5. **A property on that form is a tall form row.** Five `ButtonStyle.Info` icon buttons at
   `height: 100%` (`keyboard_arrow_up`, `clear`, `keyboard_arrow_down`, `low_priority`,
   `settings`) beside a centred card that repeats the editor. Reorder uses the same Info arrows.
   An empty tab is a centred filled Danger "Delete this tab". A missing editor is a paragraph
   plus a filled Danger button. The media form's "Delete image" is the same filled Danger.
6. **The section bar** marks the current section with a faint wash (`section-nav-active`), not
   an underline, so the current section does not read as navigation.

## Shared classes

One place: the end of `ZauberCMS.Components/wwwroot/css/admin-type.css`. No other work package
edits that file. Use these names and no others.

```css
.zauber-status { display: inline-flex; align-items: center; gap: 0.375rem;
  font: var(--zauber-type-meta); color: var(--zauber-text-color); }
.zauber-status-mark { width: 0.5rem; height: 0.5rem; border-radius: 50%; flex: none;
  background: var(--zauber-status-color, var(--rz-text-secondary-color)); display: inline-block; }
.zauber-status-success { --zauber-status-color: var(--rz-success); }
.zauber-status-warning { --zauber-status-color: var(--rz-warning); }
.zauber-status-neutral { --zauber-status-color: var(--rz-text-secondary-color); }

.zauber-views { display: inline-flex; align-items: stretch; gap: 0.25rem; }
.zauber-view-active { box-shadow: inset 0 -2px 0 var(--rz-primary); }

.zauber-editor-status { display: flex; align-items: center; flex-wrap: wrap; gap: 0.35rem 0.75rem; }

.zauber-type-name { display: flex; align-items: center; gap: 0.5rem; width: 100%; }
.zauber-name-field { flex: 1 1 auto; min-width: 0; }
.zauber-alias { display: inline-flex; align-items: center; gap: 0.25rem; flex: none; max-width: 40%; }
.zauber-type-icon { display: flex; align-items: center; justify-content: center; flex: none;
  width: 2.5rem; height: 2.5rem; }

.zauber-footer-actions { position: sticky; bottom: 0; z-index: 2;
  padding-block: 0.75rem; background: var(--rz-base-background-color);
  border-top: var(--rz-border-base-300); }

.rz-header .section-nav-active { box-shadow: inset 0 -2px 0 var(--rz-on-primary-darker, #fff); }
```

`.zauber-footer-actions` already exists. Add the sticky rules to the existing rule. Do not
duplicate the selector.

Tree pending name: class `zauber-tree-pending` (`font-style: italic`) on the name span, full
contrast, no opacity on that span (ZA-432). A status mark is a sibling **before** the name span,
`aria-hidden="true"`, classes `zauber-status-mark` plus `zauber-status-warning` (published, with
unpublished changes) or `zauber-status-neutral` (not published). Restricted pages keep a danger
colour via `zauber-tree-restricted` on the icon, not an inline colour.

## Work packages

Files in a package are the only files that package edits. Packages run together. Do not commit.

### WP1 — Editing a page

Files: `ZauberCMS.Components/Admin/ContentSection/ContentEditor.razor`,
`ZauberCMS.Components/Resources/ZauberText/Content.resx`.

The person editing content:

- Under the name, a status instead of the red parenthetical. Not deleted, not a block:
  published with no draft → `zauber-status zauber-status-success`, text `content_statusPublished`
  ("Published"); not published → `zauber-status-neutral`, `content_statusNotPublished`
  ("Not published"); published with `UnpublishedContent` or `UnpublishedContentId` →
  `zauber-status-warning`, keep `content_containsUnpublishedChanges` and change its value to
  `Unpublished changes` (drop the parentheses). Last updated stays, in `zauber-meta`, in the same
  `zauber-editor-status` row. A block keeps the published switch it already has. A binned page
  keeps `RecycledItemNotice` and no status chip.
- Above the tabs, for a page (`IsBlockList != true`), a `zauber-views` tablist,
  `aria-label` `content_workspaceViews` ("Workspace"). Two Base text buttons, role tab,
  `aria-selected`, class `zauber-view-active` on the current one:
  Content (`article`, `content_workspaceContent`) and Info (`info`, `content_workspaceInfo`).
  A block has no switcher.
- Content shows the property tabs only, as they are now (`EditorRow`). Info shows what the
  System tab shows, grouped with `AdminHeading` role Group, level 3: Page
  (`content_groupPage`: template, URL, hide from navigation, internal redirect) and Details
  (`content_groupDetails`: id, date created, last updated, updated by), then version history
  (the existing `ContentVersions`). The URL's validation still lands on Info: `SelectFirstInvalidTab`
  sets the view to Info when the URL is invalid, and to Content and the property tab when a
  property is. The field has to be rendered before focus.
- Footer, pages only. Breadcrumb stays. Then, in order: Clear changes as Base **text** when
  `UnpublishedContentId` is set; Save as Base outlined, save icon, text `general_save` ("Save"),
  which saves without publishing; Save and publish as the Success button. When the page is
  published, Save and publish is the split button and its only item is Unpublish
  (`content_unpublish`). When it is not, Save and publish is a plain Success button (no empty
  menu). Remove the old outlined Unpublish button.
- `Save(RadzenSplitButtonItem?, bool)` today: a null item publishes; a non-null item on an
  already published page saves a draft; `unpublish: true` sets `Published` false. A block returns
  before that flag is applied. Keep that. A draft save is the non-null-item path (or an
  equivalent `draft: true` that does not set `Published` true). A block's Save still goes through
  the early return and does not force `Published`.
- `content_saveOnly` is unused after this. Remove the key. Update `content_saveOptions`'s comment:
  the arrow opens Unpublish, not Save only. Also add `content_publicationStatus` ("Publication
  status") for the list view column. WP2 reads it and does not edit `Content.resx`.

### WP2 — Finding a page

Files: `ZauberCMS.Components/Core/Extensions/TreeExtensions.cs`,
`ZauberCMS.Components/Admin/ContentSection/ContentListView.razor`,
`tests/ZauberCMS.Components.Tests/Accessibility/SharedAccessibilityTests.cs` only if the italic
assertion has to move from an inline style to `zauber-tree-pending`.

- Content tree, `ContentTreeTemplate`: a page that is not published as stored (the same cases
  that are italic today, including a draft on a published page) keeps italic at full contrast.
  Add the status mark described above. Do not put opacity on the name. The screen-reader text
  (`trees_pageUnpublished`, `trees_pageHasUnpublishedChanges`) stays. `ZA432` must still prove
  the name span has no opacity and is italic only when the theory says so. The test takes the
  last `<span` before the name text, so the mark cannot be inside the name span before the text.
- List view: a column after Name, not sortable, not filterable, title `content_publicationStatus`
  ("Publication status"). One status chip, same three states as WP1, using `Published` and
  `UnpublishedContentId`. The key is added by WP1 in `Content.resx`. WP2 does not edit that file.
  The row's name link and the recycle action stay.

### WP3 — Designing a type

Files: `ZauberCMS.Components/Admin/StructureSection/ContentTypeEditor.razor`,
`ZauberCMS.Components/Admin/Shared/PropertyEditor.razor`,
`ZauberCMS.Components/Admin/Shared/PropertyEditor.razor.css`,
`ZauberCMS.Components/Admin/StructureSection/ContentTypeReorder.razor`,
`ZauberCMS.Components/Resources/ZauberText/Structure.resx`,
`ZauberCMS.Components/Admin/UsersSection/RoleEditor.razor` (empty tab and missing editor only).

Header, still inside the `EditForm` after `FormErrorSummary` (D390 test):

- Icon button, name box (`zauber-name-field`), lock + alias (`zauber-alias`) on one
  `zauber-type-name` row. Description under that, full width. The name's `FieldMessage` stays
  under them. Alias still generated from the name.
- Actions: the workspace views, then `EntityActionsMenu`. Views, only when more than one applies,
  in a `zauber-views` tablist, `aria-label` `structure_workspaceViews` ("Workspace"):
  Design (`article`, `structure_viewDesign`) when not a folder;
  Structure (`account_tree`, `structure_viewStructure`) when not a folder, not an element, not a
  composition;
  Templates (`web`, `structure_viewTemplates`) on the same condition as Structure;
  Settings (`settings`, `structure_viewSettings`) always.
  Base text buttons, `zauber-view-active` on the current, `aria-selected`, role tab.
  Switching off Design leaves Reorder mode. A folder has Settings only, so no switcher, and the
  page shows Settings.

Design view:

- Toolbar, not the page header: Add tab (Base, text, `add`), Edit tab when the selected tab is a
  real tab (same condition as today), Reorder (Base, outlined, `swap_vert`, label flips to
  `structure_reorderDone` as today), then Add property (Primary, filled, `add`,
  `data-zauber-list-add="property"`) at the end. Reorder mode replaces the tabs with
  `ContentTypeReorder`, as today.
- Property tabs only. Do not render the System tab in this strip.
- `SelectedTabIndex` becomes the index in that strip (non-system tabs in `OrderedTabs` order).
  `TabIndex` still includes the System tab and `ContentTypeTabs.TabForNewProperty` still wants a
  `TabIndex` key. Map both ways: the design index of a tab, and the `TabIndex` key of the
  selected design tab. Fix every read and write of `SelectedTabIndex` that treats it as a
  `TabIndex` key (`SelectFirstInvalidTab`, `SortTabsKeepingSelection`, `ShowStoredTypeAsync`'s
  clamp, `DeleteTab`'s clamp, add-tab, add-property). An invalid property selects Design and
  that tab. `SelectFirstInvalidTab` also sets the view to Design and leaves Reorder.
- Empty tab: help `structure_emptyTab` ("This tab has no properties.") and
  `structure_emptyTabHint` ("Add a property, or delete the tab."), then Add property (Primary)
  and Delete this tab as Base **text**. Not filled Danger, not centred as the only thing.
  Same treatment on the role page (`users_emptyTab`, `users_emptyTabHint` in `Users.resx` —
  RoleEditor may add those two keys; it already owns that file's area).
- Missing editor: `TailwindAlert` warning whose title is `structure_editorNotFound`, then Delete
  this property as Base text with the delete icon. Same on the role page.

`PropertyEditor` (the design row, used by content types and roles):

- Not an `EditorRow`. A `zauber-design-property` row: fields (name, alias button, description,
  required, full width, validation, and the composition sort box when that shows today), then
  the editor as a chip (`zauber-property-card`, `rz-background-color-base-200`: icon, name,
  alias), then a toolbar.
- Toolbar, `role="group"`, label `shared_propertyActions` or `shared_propertyActionsOf` with the
  name. Those two keys are added by WP4 in `Shared.resx`. Use them; do not add them here.
  Order: up and down in a `zauber-sort-pair` (Base, text, small), settings, `drive_file_move`
  for change tab, `delete` for delete. No `height: 100%`. No `ButtonStyle.Info`. No `clear`,
  no `low_priority`. Focus still returns to the arrow that was pressed. Delete still uses
  `data-zauber-remove="property"` and `RemovalFocus`.
- Inherited property (composition property on a type's page): name and description read-only,
  switches disabled, alias button disabled, **no toolbar**. `ZA451` looks for `readonly` and
  `disabled`. `ZA315` looks for a `<button` with `zauber-meta` whose text is the alias.
- Styles in `PropertyEditor.razor.css` only. The chip text stays `color: inherit` on the
  on-base colour (ZA-318). Stack on a narrow window.

Structure view: Allow at root, allowed child types, list view. The existing fields and ids.
Heading `structure_viewStructure`, Group, level 3.

Templates view: allowed views. Heading `structure_viewTemplates`.

Settings view: compositions (when not a composition), is element type, preview image and block
label (when it is an element), then created and last updated under a Details heading. Use
`structure_viewSettings` and `general` keys that already exist for created and updated. Add
`structure_groupDetails` ("Details") if no details key exists. Do not show Allow at root or
allowed views here.

`ContentTypeReorder`: every `ButtonStyle.Info` arrow becomes `ButtonStyle.Base`. Nothing else.

### WP4 — Chrome the packages share

Files: `ZauberCMS.Components/wwwroot/css/admin-type.css`,
`ZauberCMS.Components/Resources/ZauberText/Shared.resx`,
`ZauberCMS.Components/Admin/MediaSection/Dialogs/UpdateMediaForm.razor`,
`Docs/AdminUI.md`.

- Add the shared classes above. Extend `.zauber-footer-actions`; do not add a second copy.
- `shared_propertyActions` ("Property actions") and `shared_propertyActionsOf` ("Actions for {0}"),
  comments saying the design-row toolbar's group name, `{0}` the property name.
- Media "Delete image": Base, outlined, delete icon, same click. Not filled Danger. Leave it
  where it is.
- `Docs/AdminUI.md`, in "Typography and page layout": the content editor's Content and Info
  views and the footer (Save, Save and publish, Unpublish on the menu); the content type's
  Design, Structure, Templates and Settings views and the design row. Short. No version numbers.
  Do not invent a Roadmap D-number.

## Done

`dotnet build ZauberCMS.sln -c Release` has no warnings. `dotnet test --solution ZauberCMS.sln -c Release`
passes, including `TypographyGuardTests`, `ZauberTextResourceTests`, `ZA315`, `ZA451`, `ZA432`,
`D390`. An editor can tell published from not, save a draft without opening a menu, and open Info
for the URL and history without leaving the page. A content type opens on Design, and Structure
is not a tab called System full of every setting.
