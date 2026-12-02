# Batch 11: media item, panels and the binned item (M6.1, M6.2, M6.3, M6.5)

The mock-ups that P6 builds the media item workspace (G05), its create and move panels (G06, G07) and the binned media
item (K07) from: R6.3 and R6.4. The media folder view and its upload (G02, G03, M6.4) are in `../screens-05-12/`
(`s07-*`, `s10-a`), the media picker (E05, M6.6) in `../editors/` (`e05-*`), the media recycle bin in `../admin/` (`p08-d`,
`p08-e`, `p08-k`) and the tree menus in `../shell/b03-a`. Drawn 1 Dec; approved by Lee under L-8 on 1 Dec (ROADMAP "Mock-ups
pre-approved").

**Frozen (Lee, 1 Dec):** after the design-track commit these pages are the frozen record of the approved design; a later change to `mockups/css`, `tokens/` or the app's CSS never means re-rendering the PNGs; only a screen whose design changes gets its own pages redrawn ([`../src/README.md`](../src/README.md)).

Every page is light and dark: 15 pages, 30 HTML and 30 PNG (@1x). Render with `../src/render.py`
([`../src/README.md`](../src/README.md)). The HTML pages are the source (RV-18). Pages render at 1440×900, full page;
`g05-g` (its name has `390`) at 390×844.

## Pages

| Pages | Screen | Task | Shows |
|---|---|---|---|
| `g05-a-media-image` | G05 | M6.1 → R6.3 | sash-window.jpg in Projects › Hackney, Details view. Header: Back to Hackney, the image type's tile, the name in the header, Details \| Info, Actions ▾. One card: **Image** (the file bar: `sash-window.jpg` and Remove image; the image with its focal point, the hint, the two % fields, Centre the focal point), **Alt text**, **Requires authentication** (a switch, off). Footer: Media / Projects / Hackney / sash-window.jpg, Ctrl S, Save |
| `g05-b-media-image-info` | G05 | M6.1 → R6.3 | Info, two columns as `../html/04-*`: left **Links** (`/media/{id}/sash-window.jpg`, Copy link) and **Referenced by** (three pages, one "In the recycle bin", and one member); right **General** (Created, Last updated, Type Image, Size 268 KB, Dimensions 1536 × 1024 px, ID with Copy ID) |
| `g05-c-media-file-actions` | G05 | M6.1 → R6.3 | planning-statement.pdf: the row **File** (the bar with the name and Remove file; a tile with the PDF icon and "PDF"), Requires authentication on. **Actions ▾ open**: its title, Move…, a separator, Move to recycle bin (red) |
| `g05-d-media-svg` | G05 | M6.1 → R6.3 | fenwick-hale-logo.svg in Studio: the row **Image** with the bar and a plain preview, no focal point (an SVG can't be cropped), Alt text, Requires authentication |
| `g05-e-media-file-info` | G05 | M6.1 → R6.3 | The PDF's Info: Links; Referenced by empty ("No page or member uses this item."); General without Dimensions |
| `g05-f-media-no-file-refused` | G05 | M6.1 → R6.3 | sash-window.jpg after Remove image and Save: the summary "One field needs correcting before this can be saved."; the Image row is the single-file drop zone ("Choose a file / or drop it here") with the danger edge and "Choose a file for this item." under it; no toast |
| `g05-g-mobile-390-media-image` | G05 | M6.1 → R6.3 | `g05-a` at 390: rows stacked, 44px targets (Remove image, Centre the focal point, the switch), the Save footer |
| `g06-a-create-folder-panel` | G06 | M6.2 → R6.4 | Side panel "Create folder", sub "In Hackney": one Name row (required, its help, focused); Cancel, **Create folder** |
| `g06-b-create-folder-name-required` | G06 | M6.2 → R6.4 | The same after Create folder with no name: the summary, and "Enter a name." under the box (`aria-invalid`) |
| `g06-c-upload-media-panel` | G06 | M6.2 → R6.2, R6.4 | Side panel "Upload media", sub "In Hackney" (a folder's "…" › Upload media…), uploading on drop: the drop zone ("Choose files to upload / or drop them here"), "These files weren't added" with two refused files and their reasons, the queue "Uploading 3 files to Hackney" (Uploaded, Uploading…, Waiting; never a %) and its polite status line; footer **Close** only |
| `g06-d-create-media-top-level` | G06 | M6.2 → R6.2, R6.4 | Side panel "Create media", sub "At the top level" (the section header's "…" or "+" › Create media…): the drop zone only; footer **Close** only |
| `g07-a-move-folder` | G07 | M6.3 → R6.4 | Move, sub Hackney: the lede, the line saying why places are greyed out, The top level, the media tree with Hackney (itself), its subtree and every file greyed out, Studio chosen; "Hackney will be moved into Studio."; Cancel, Move |
| `g07-b-move-image-top-level` | G07 | M6.3 → R6.4 | Move, sub sash-window.jpg: Hackney open, its folders (Before, Drawings) choosable, every file greyed (the item too); **The top level** chosen (`aria-pressed`); "sash-window.jpg will be moved to the top level." |
| `k07-a-media-item-in-bin` | K07 | M6.5 → R6.3 | hero-draft.jpg, opened from the media bin (`../admin/p08-d`): Back to Recycle bin, the name read-only, Details \| Info, Actions ▾; the recycle bin notice with Restore; the image read-only (its focal point shown, not a control; no Remove); Alt text and Requires authentication ("Off") as text; no footer; Recycle bin current in the sidebar |
| `k07-b-media-item-in-bin-info` | K07 | M6.5 → R6.3 | old-site-plan.pdf, binned and used by Contact (as `../admin/p08-e` says): the notice above both columns; Links; Referenced by Contact; General with **Status: In the recycle bin** first |

Stylesheets: every page loads Radzen's `standard(-dark).css`, `zauber-theme.css`, `../css/zauber-components.css`,
`../css/zauber-surface.css` and `../editors/css/zauber-editors-a.css` (the focal point and the drop zone), then
`css/zauber-media.css` last (prefix `zm-`: the file bar and tile, the SVG preview, Referenced by, the notice above the
Info grid, the chosen "The top level", 44px targets at ≤768). Info pages (`g05-b`, `g05-e`, `k07-b`) add
`../workspace/css/zauber-ws-states.css`. The panels (`g06-*`, `g07-*`) add `../blocklist/css/zauber-blocks.css` and
`../workspace/css/zauber-flows.css` (the side panel and the place picker, `.zf-top`/`.zf-pick`); `g06-c` adds
`../screens-05-12/css/zauber-media-views.css` for the upload queue and the refused list (`.zmv-*`). The K07 pages add
`../admin/css/zauber-b5.css` for the bin notice. Read-only values are the shared `.zauber-ro` and the busy spinner the
shared `.zauber-spin` (M0.9).

## Decisions (Umbraco basis; ROADMAP decision register)

Umbraco files are under `src/Umbraco.Web.UI.Client/src/packages/`.

- **RV-40, the media item (G05):** the views Details \| Info, Save only, no Save when binned
  (`media/media/workspace/manifests.ts`). The name is in the header, as the content workspace's. The header has Actions ▾
  only: nothing is created under a file, so no Create (`../shell/b03-a`, RV-23: a media item has Move… and Move to recycle
  bin).
- **RV-40, the file row:** the file's name and Remove image (or Remove file) above the preview, then a new file can be
  chosen (`media/media/components/input-image-cropper/input-image-cropper.element.ts:195`); Centre the focal point is
  Umbraco's reset (`media/media/components/input-image-cropper/image-cropper-field.element.ts:183`). An SVG has no focal point.
- **RV-40, Info:** Links and Referenced by on the left, General on the right (Status first when binned, Created, Last
  updated, type, size, dimensions, ID) (`media/media/workspace/views/info/media-workspace-view-info.element.ts`,
  `media/media/url/info-app/manifests.ts`).
- **RV-40, Referenced by:** 10 a page, one line when nothing uses the item, an "In the recycle bin" tag, nothing on a new
  item (`media/media/reference/info-app/manifests.ts`,
  `relations/relations/reference/workspace-info-app/entity-references-workspace-view-info.element.ts`). A use inside a
  block names its page.
- **RV-40, Create folder:** a side panel with one Name row and a primary "Create folder"
  (`core/tree/folder/modal/folder-create-modal.token.ts`, `core/tree/folder/modal/folder-modal-element-base.ts:61-94`), not
  Umbraco's green (guide §6.1).
- **RV-40, Create media is the upload panel:** Umbraco's Create asks for a media type first
  (`media/media/entity-actions/create/media-create-options-modal.token.ts:19`); ZauberCMS's type comes from the file
  (`ZauberCMS.Core/Extensions/MediaExtensions.cs:19`), so that step is skipped and Create media and Upload media open the
  same panel.
- **RV-41, upload on drop, no staging (decided 1 Dec):** files dropped or chosen upload at once, one at a time; each row
  Waiting, Uploading…, then Uploaded, never a % (`media/media/collection/media-collection.element.ts:85-99`,
  `media/dropzone/dropzone-manager.class.ts`). Nothing is staged, so there is nothing to cancel: the Upload media and
  Create media panels have **Close only**, with no Clear and no Upload button.
- **RV-40, Move:** the picker shows every item and disables what can't take it: the item, its subtree and every file; the
  top level is allowed (`media/media/entity-actions/move-to/media-move-to.action.ts`,
  `core/tree/entity-actions/move/move-to.action.ts`). Choose, then press Move (RV-29).
- **RV-46, read-only values:** a binned item's values are text on `color-surface-alt` with no border, and picked items are
  read-only cards (guide §6.2). `k07-a` is the reference; the content bin pages (`../admin/p08-a`, `p08-b`, `p08-f`) were
  aligned to it.
- **RV-27, footer breadcrumb:** Media, the ancestors, then the item, with a CSS ellipsis.
- **RV-47, shared CSS:** the place picker is the content panels' (`.zf-top`/`.zf-pick`, `../workspace/c10-*`).

## Build notes (what the code must change to match)

`ZC/` = `ZauberCMS.Components/`. `UpdateMediaForm` is `ZC/Admin/MediaSection/Dialogs/UpdateMediaForm.razor`.

- **R6.3:** the view bar replaces the RadzenTabs "Update"/"Info" (`UpdateMediaForm.razor:33-35`); `CreateMediaButtons`
  leaves the item header (`:233-236`); the "Delete Image" row (`:126-135`) moves into the file bar; the file's
  `PickerItem` (`:76-82`) becomes the tile. Info: Last updated as an absolute date (today `Humanize()`, `:170`); Size
  formatted (today raw bytes, `:191`); Dimensions only when `Width` and `Height` are above 0: the disk provider sets them
  for raster images only (`ZauberCMS.Core/Providers/DiskStorageProvider.cs:230-244`), so today an SVG shows "0". A binned
  image keeps its focal point, read-only: `ShowsFocalPoint` excludes `Deleted` (`:301-302`), while the cropper already
  takes `ReadOnly` (`:122`). Footer breadcrumb: today a blank first crumb and no current item (`:20-27`) and a 30-character
  cut (`:490-491`).
- **R6.3, Referenced by:** `IMediaService.GetMediaUsageAsync` (`ZauberCMS.Core/Media/Services/MediaService.cs:475`) with
  `MediaIds = [id]`, `IncludeDescendants = false`; `Max` is 100 by default, so say when only the first {0} are shown. A
  use inside a block comes back as the block's own row (`Content.IsNestedContent`, `ZauberCMS.Core/Content/Models/Content.cs:92`):
  map it to its owning page and de-duplicate.
- **R6.4, Create folder and Create media:** the section header's items go to pages today
  (`ZC/ContextMenus/SectionNavGroups/CreateMediaFolderNavMenu.cs:24`, `CreateMediaNavMenu.cs:24`); a folder's menus
  already open side panels (`ZC/ContextMenus/MediaMenus/CreateFolderContextMenu.cs:41`, `UploadMediaContextMenu.cs:43`).
  `AdminFooterActions` always says Save (`ZC/Shared/AdminFooterActions.razor:25, 30`): the panels need the verb (R3.16's
  `SaveText`) and a Close-only footer. The folder line in the upload body (`ZC/Editors/MultipleMediaUpload.razor:17-26`)
  becomes a parameter, so the picker's Upload tab keeps it. The routes `/admin/media/createfolder[/{parent}]` and
  `/createmedia[/{parent}]` are public `Urls` constants: they keep working (the panel over the parent's folder page, or
  the Media start); release note.
- **R6.4, Move:** "Move To Root" moves at once (`ZC/Admin/MediaSection/Dialogs/MoveMedia.razor:9-14, 45-48`); any tree
  item can be chosen (`:15, 28-37`); the footer says Save (`:20`). **Bug:** Core refuses only a move below itself
  (`MediaService.cs:158-170`), so a file chosen as the parent is saved: add the refusal `media_parentNotFolder` and the unit
  test `MediaMoveTests.File_as_parent_is_refused` (release note). The toast says the item's name (today "Media Moved",
  `ZC/ContextMenus/MediaMenus/MoveMediaContextMenu.cs:78`).
- **R6.2:** `g06-c` and `g06-d` are R6.2's upload-on-drop mode in a panel (the queue and refused list as
  `../screens-05-12/s07-d`).
- **R6.1:** the folder header's Create ▾ opens these panels (Create folder…, Upload media…), not the old pages.

## Not drawn or left out

- **Left out (nothing loads it):** "by {user}" under Last updated (`GetMediaAsync` doesn't include `LastUpdatedBy`);
  content type icons on Referenced by rows (`MediaUsage` has none, so the rows use a page or a member icon); media roles
  (`MediaRoles` has no admin UI); size and type on the Details view (they are on Info, as Umbraco's).
- **Not drawn:** whether Close during an upload lets the queue finish (today Cancel stays enabled while saving; R6.2
  decides); Referenced by's pager, its "first {0}" line and its loading skeleton (the sample has four uses); the "'{0}'
  created" and "'{0}' moved" toasts (the toast rules are in `../screens-05-12/README.md`). The menus that open these
  panels are drawn in `../shell/b03-a`.
- At 390 the focal point's handle is 24px; the two % fields are its 44px equivalent.
- Sample data follows `../screens-05-12/s07-a` (Hackney holds Before, Drawings and 8 files; sash-window.jpg 268 KB).
  `../shell/b05-a` shows Hackney with 6 items; it is not redrawn.

## Strings

New or changed `.resx` keys (Components `Media.resx` unless noted). The pages show the wording. R1.8 takes the
sentence-case changes; new keys come with their task.

- **R6.3, changed:** `media_altTag` "Alt Tag" → "Alt text"; `media_altTagDescription` → "Optional: describes the image for
  people who can't see it."; `media_requiresAuthentication` → "Requires authentication";
  `media_requiresAuthenticationDescription` → "Only visitors who are signed in can open the file.";
  `media_focalPointDescription` → "The focal point is the part that crops keep in view wherever the image is used. A media
  picker or an image cropper can set its own."; `media_deleteImage` "Delete Image" → "Remove image"; `media_saved` "Saved"
  → `media_itemSaved` "'{0}' saved" (done in ZA-781); `general_lastUpdated` in sentence case; Core `media_urlRequired` "Choose a file" → "Choose a file for
  this item.".
- **R6.3, new:** `media_image` "Image"; `media_file` "File"; `media_removeFile` "Remove file"; `media_dropFileHere` "or drop
  it here" (under `media_chooseFile`); `media_dimensions` "Dimensions" (the value is `editors_imageCropperCropSize` "{0} ×
  {1} px"); `media_referencedBy` "Referenced by"; `media_referencedByHelp` "Pages and members whose fields use this item";
  `media_referencedByNone` "No page or member uses this item."; `media_referencedByFirst` "The first {0} are shown.";
  `media_usagePage` "Page"; `media_usageMember` "Member"; `media_inRecycleBin` "In the recycle bin" (the tag and the
  Status).
- **R6.3, reused:** `general_details`, `general_info`, `general_created`, `general_type`, `general_size`,
  `general_status`, `editors_mediaType*`, `editors_imageCropper*`, `editors_switchOn` / `editors_switchOff` (R3.17),
  `shared_fieldsNeedAttention_one`, `shared_recycledItem*` (R3.22's wording). R3.10's "Links", "Copy link" and "Copy ID"
  become `general_*` keys so media shares them; `content_id` "Id" → "ID" (R3.10).
- **R6.4, changed:** `media_createFolder` → "Create folder"; `media_createMedia` → "Create media";
  `contextMenus_uploadMedia` → "Upload media"; `contextMenus_createMedia` → "Create media"; `media_chooseWhereToMove` gets
  its full stop; `contextMenus_mediaMoved` "Media Moved" → `content_movedNamed` "'{0}' moved" (done in ZA-781); Core `media_nameRequired` → "Enter a name.".
- **R6.4, new:** `media_inFolder` "In {0}"; `media_atTopLevel` "At the top level"; `media_folderCreated` "'{0}' created";
  `media_placesGreyedOutFolder` "{0} can't go inside itself, or into a file: those places are greyed out.";
  `media_placesGreyedOutFile` "{0} can go only into a folder: files are greyed out."; `media_moveDestination` "{0} will be
  moved into {1}."; `media_moveDestinationTopLevel` "{0} will be moved to the top level."; Core `media_parentNotFolder`
  "Media can only go into a folder".
- **R6.4, reused:** `general_name`, `media_nameDescription` (the Create folder help; it leaves the item page),
  `general_cancel`, `general_move`, `general_close`, `content_theTopLevel` (R3.16). `media_moveToRoot` ("Move To Root") is
  no longer used.
- **R6.2, the upload panels:** the drop zone is `editors_dropFilesHere` (R3.17); the queue and the refused list use R6.2's
  keys (`media_uploadQueue_one` / `_other`, `media_uploadStatus_one` / `_other`, `media_uploadDone`, `media_uploadBusy`,
  `media_uploadWaiting`, `media_filesNotAdded`, `media_fileRefusedRow`, Core `media_fileTooLargeLimit`, the changed Core
  `media_fileNotAllowed`), listed with the folder pages in `../screens-05-12/README.md`. With no staging step the panels
  need no "Choose files to upload first", Clear or Upload text.
