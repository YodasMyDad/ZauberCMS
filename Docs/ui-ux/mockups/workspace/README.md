# Batch 9: content workspace flows (M3.1, M3.2, M3.4, M3.5, M3.9)

The mock-ups that P3 builds the content workspace from, beside the stage 1 pages redrawn in M3 (`../html/03-*`, `04-*`,
`02d-*`), the feedback and states sheets (`../screens-05-12/`, M3.3 and M3.7) and the recycle bin pages (`../admin/p08-*`,
M3.8). Drawn 1 Dec 2026, with the M3.9 states the same day; awaiting Lee's review.

Every page is light and dark: 36 pages here, 72 HTML and 72 PNG (@1x). Render with `../src/render.py`
(`../src/README.md`). The HTML pages are the source. `c02-d` renders at 1280×800 (its name has `1280`); `mobile-390` pages
at 390×844.

## Pages

Redrawn in the stage 1 folder (`../html/`, `../png/`):

| Pages | Screen | Task | Shows |
|---|---|---|---|
| `03-workspace-content` | C02, C04 | M3.2 → R3.6 | The footer: Save and preview, Save, Save and publish ▾ open with Publish with descendants… and a neutral Unpublish, no separator. No Clear changes: this page has no saved draft. M3.9: the Hero image card's meta line is "1536 × 1024 · JPG · 377 KB", without the folder path "· Media › Projects › Hackney" (nothing loads it; as `../editors/e05-a`) |
| `03-workspace-content-validation` (dark is new) | C03 | M3.2 → R3.8 | "Fix 2 problems before publishing"; each item the field's label as a link, then its message |
| `02d-shell-mobile-390-workspace` (dark is new) | A06 | M3.2 → R3.5, R3.12 | The workspace at 390; the footer has the Save and preview icon, Save and a full-width Save and publish |
| `04-workspace-info` | C06 | M3.1 → R3.10, R3.11, R3.20 | Links (URL, copy; a redirect with "…"); Version history (avatar, who, badge, "Version N · comment", date, the "…" open with Compare and Restore, Current on version 12, "1–10 of 12"); General (Status, Created … by, Last updated … by, type, Template, ID); the Page card |

In this folder:

| Pages | Screen | Task | Shows |
|---|---|---|---|
| `c02-a-published-with-changes` | C02, C04 | M3.2 → R3.21 | The amber "Published, with changes" badge; the ▾ menu with Clear changes |
| `c02-b-loading` | C02 | M3.2 → R3.4 | The header band stays; the rest is skeleton |
| `c02-c-not-found` | C02 | M3.2 → R3.4 | "Content not found" in place, with Go to Content |
| `c02-d-long-name-1280` | C02 | M3.2 → R3.4, R3.6 | A long name truncated with a tooltip; the footer breadcrumb's ellipsis; at 1280 |
| `c06-a-info-redirect-menu` | C06 | M3.1 → R3.10 | A redirect's "…": Edit, Delete |
| `c06-b-info-scrolled` | C06 | M3.1 | Info scrolled to the pager and the Page card |
| `c07-a-version-comparison` | C07 | M3.4 → R3.10 | Version 7 against 11 (Current): status, author, comment; field changes (Name, URL); property changes; Close, "Restore version 7" (primary) |
| `c07-b-version-comparison-blocks` | C07 | M3.4 | Scrolled to the block changes (Modified, Added, Removed) and the footer |
| `c07-c-version-comparison-loading` | C07 | M3.9 → R3.10 | Loading: the panel's header stays, its cards are skeletons, "Loading comparison…" for screen readers; Close only until it has loaded (as `c02-b`'s footer) |
| `c07-d-version-comparison-no-changes` | C07 | M3.9 | Version 10 (Draft) against 11 (Current), nothing differs: the empty state in a card; Close, "Restore version 10" |
| `c08-a-create-choose-type` | C08 | M3.4 → R3.16 | "Create under Home": four types, each icon, name and description; Cancel |
| `c08-b-create-at-root` | C08 | M3.4 | At the top level: the two types allowed there |
| `c08-c-create-at-root-none-allowed` | C08 | M3.4 | No type allowed at the top level: the empty state with Go to Structure |
| `c10-a-copy` | C10 | M3.4 → R3.16 | Copy Careers: the tree, "The copy goes in Studio.", Include descendants (a checkbox); Cancel, Copy |
| `c10-b-move` | C10 | M3.4 | Move Careers: The top level, the tree, "Careers will be moved into Studio."; Cancel, Move |
| `c10-c-sort-children` | C10 | M3.4 | 16 children: four Sort by buttons, handle, Name, Created, up and down, a status line; Cancel, Sort |
| `c10-d-mobile-390-move` | C10 | M3.4 | Move as a full-screen sheet at 390 |
| `c10-e-move-refused` | C10 | M3.4 | A move the server refuses: the "Content can't be moved below itself" error toast |
| `c10-f-move-places-disabled` | C10 | M3.9 → R3.16 | Move Careers: Careers and the pages under it, and Projects, Journal and Contact (types that don't allow it), greyed out; the line above the tree says why; Studio chosen |
| `c10-g-sort-no-children` | C10 | M3.9 → R3.16 | Sort children of Contact, which has none: "There are no children"; Cancel only |
| `c11-a-public-access` | C11 | M3.4 → R3.16 | Client area: the roles as a checkbox list, the scope line; Cancel, Save |
| `c11-b-public-access-inherited` | C11 | M3.9 → R3.16 | Highbury Fields, under Client area: the notice "Access is set on Client area" on opening, the roles as text; Cancel only |
| `c12-a-culture-hostnames` | C12 | M3.4 → R3.16 | Home: Language, Domains (three rows), Add domain; Cancel, Save |
| `c12-b-domain-refused` | C12 | M3.4 | A domain already used: the summary and the field message, no toast |
| `c15-a-delete-permanently-confirm` | C15 | M3.4 → R3.16, R3.22 | "Delete 'Materials'?" over the bin page, with the with-children text; Cancel, Delete (red). The same confirm as `../admin/p08-o` |
| `c17-a-save-and-preview` | C17 | M3.5 → R3.12 | Save and preview focused: its tooltip "Save, then open the draft in a new tab" and Ctrl Shift P |
| `c17-b-preview-tab` | C17 | M3.5 | The preview tab (`/admin/content/preview/{id}`): the page, with the bar "Preview mode" and Exit preview (a button that closes the tab) |
| `c17-c-preview-refused` | C17 | M3.5 | Signed in without Content: Access denied |
| `c17-d-preview-signed-out` | C17 | M3.5 | Signed out: Log in, with the preview as the return address |
| `c17-e-mobile-390-save-and-preview` | C17 | M3.5 | Save and preview at 390 |
| `c19-a-publish-with-descendants` | C19 | M3.5 → R3.13 | The confirm: "Publish 'Journal' and the pages under it?", Include unpublished pages (off), Cancel (focused), Publish with descendants |
| `c19-b-publish-with-descendants-progress` | C19 | M3.5 | "Publishing page 10 of 19…", the bar, no Cancel |
| `c19-c-publish-with-descendants-summary` | C19 | M3.5 | "Publishing finished": the published count, Not published (2) with reasons, Left unpublished (2); Close |
| `c19-d-unpublished-parent-refused` | C19 | M3.5 | The top page's parent isn't published: "Nothing was published"; Close |
| `c19-e-mobile-390-…`, `c19-f-mobile-390-…-summary` | C19 | M3.5 | The confirm and the summary at 390, full width at the top |

Stylesheets: every page loads `zauber-theme.css`, `../css/zauber-components.css` and `../css/zauber-surface.css`; then
`css/zauber-ws-states.css` (C02, C06; `../html/04-*` loads it too), `css/zauber-flows.css` (C07–C15, with
`../blocklist/css/zauber-blocks.css`; `c07-d`, `c08-c`, `c10-e`, `c10-g`, `c12-b` and `c15-a` add `../screens-05-12/css/zauber-screens.css`, `c07-c` adds `css/zauber-ws-states.css`
for its skeleton,
and `c15-a` adds `../admin/css/zauber-b5.css` and `zauber-bin.css` for the bin page behind it) and `css/zauber-publish.css`
(C17, C19; `c17-c` and `c17-d` add `zauber-screens.css` for the account card). They style only content inside panels,
dialogs, sheets and cells. M0.9 moves the rules several batches copy (dialogs, toasts, empty states, the states kit, the
place picker and its greyed-out rows, chooser rows) into the shared files.

## Decisions (Umbraco basis; ROADMAP decision register)
- **RV-24, footer and menu:** Save and preview, Save, Save and publish ▾. The menu shows on every saved page: Publish with
  descendants…, Clear changes only with a saved draft, Unpublish last, only when published, neutral, no separator. Plain
  Save and publish is refused when the parent isn't published.
- **RV-25, Info:** Links and History left, General and Page right (`1fr 350px`); history rows with avatar, who, badge,
  "Version N · comment", absolute date, a pager of 10; Compare and Restore in the row's "…"; no Refresh.
- **RV-26, Restore saves, never publishes:** a published page then shows "Published, with changes"; release note.
  Restore is primary in the comparison panel.
- **RV-27, workspace states:** not found in place; loading keeps the header band; a long name truncates with a tooltip;
  the footer breadcrumb is ancestors then the current page, with a CSS ellipsis.
- **RV-28, recycle bin pages:** in `../admin/README.md`.
- **RV-29, content flows:** create as a side panel of rows, Cancel only; Copy's Include descendants checkbox; places
  that refuse the page disabled in the picker; Move chooses, then moves; Sort's "There are no children"; Public access as a
  checkbox list with the ancestor notice; "Culture and hostnames" on every page; the comparison skips the block list's raw
  JSON; "Delete '{0}'?" with a with-children text.
- **M3.9, the RV-29 states (Umbraco basis):**
  - **Places that can't take the page are greyed out, not hidden** (`c10-f`): Umbraco's document move disables the page itself
    and a parent whose type isn't an allowed parent (`documents/documents/entity-actions/move-to/document-move-to.action.ts`),
    and the tree item renders `disabled` (`core/tree/tree-item/tree-item-base/tree-item-element-base.ts:231`). ZauberCMS
    disables the page's whole subtree too (the server refuses a move below itself). A greyed place's caret still opens it.
    Umbraco gives no reason on the row, so one line above the tree says why (guide §2 rule 1: a disabled control says why).
    Copy uses the same picker and the same line.
  - **Sort children with none** (`c10-g`): Umbraco's "There are no children" (`sort-children-of-modal.element.ts:222`) in the
    shared empty state, with a help line. Umbraco keeps its Sort button; hard rule 1 drops it, so Cancel only.
  - **Public access under a restricted page** (`c11-b`): Umbraco lets a page below override the inherited access
    (`members/member-public-access/modal/public-access-modal.element.ts:111-118`); ZauberCMS refuses that change
    (`ContentService.Access.cs:31-38`), so the panel says so on opening, shows the roles that apply as text (guide §6.2)
    and has nothing to save: Cancel only.
  - **Comparison loading and no differences** (`c07-c`, `c07-d`): skeleton cards (guide §7.9, as `c02-b`); nothing differs →
    the empty state. Restore stays with no differences, as Umbraco's rollback button does
    (`content/content/rollback/modal/content-rollback-modal.element.ts`).
- **RV-30, preview:** Save and preview is the one preview control; one named tab per page; signed out → sign in and back;
  the preview bar with "Preview mode" and Exit preview, which closes the tab.
- **RV-31, publish with descendants:** only in the ▾ menu; Include unpublished pages, off; saved versions only; nothing
  if the top page can't be published; the dialog stays open for progress and the summary; Cancel, not Close; primary, not
  green.
- **RV-32, feedback:** the dialogs here keep focus on Cancel and follow the toast rules (`../screens-05-12/README.md`).

## Build notes (what the code must change to match)
- **R3.4:** not found replaces today's toast and redirect (`ContentEditor.razor:634-645`); loading replaces today's
  spinner (`ContentEditor.razor:19-27`) and keeps the header band.
- **R3.6:** the breadcrumb is the ancestors, then the current page, with a CSS ellipsis (today ancestors only, cut at 30
  characters, `ContentEditor.razor:295-300`). Clear changes only when a saved draft exists (`ContentEditor.razor:305`).
  The parent-published check for plain Save and publish is new (Umbraco `src/Umbraco.Core/Services/ContentService.cs:2294-2303`):
  release note.
- **R3.8:** focus moves to the first field in error, as `FormErrorSummary` does; no toast.
- **R3.9:** one confirm component for every confirm (Radzen's `Confirm` can't make OK red or set the first focus). Opened
  through `DialogService`, it isn't `.rz-dialog-confirm`, so at ≤768 Radzen would pin it to the top: keep the confirm's
  bottom sheet (`../screens-05-12/s12-d`).
- **R3.10:** the comparison's loading state is skeleton cards (`c07-c`), replacing the spinner (`VersionComparison.razor:9-16`);
  no differences is the empty state in a card (`c07-d`; today a centred icon and heading, `:177-183`). Restore saves the version as the draft (today `ContentVersioningService.cs:209-215` publishes a published page
  at once). The comparison skips the block list property's raw JSON row (`ComparePropertySnapshots`); other values show
  as stored. Version comments show as stored, in English.
- **R3.12:** the preview route renders static (`App.razor` makes `/admin` interactive). Open the named tab on the click and
  point it at the preview after the save, or popup blockers stop it. Firefox keeps Ctrl+Shift+P for a private window. The
  acceptance test says "saved draft".
- **R3.13:** the check before it starts is the Content section's (D27); each page can still fail validation or a save hook,
  which the summary gives as its reason. The open page's unsaved changes aren't included.
- **R3.16:** Create becomes a side panel (today a full page). Move no longer moves at once on "Move to root"
  (`MoveContent.razor:43-46`). The Copy and Move tree greys out the page's subtree and every page whose type isn't an
  allowed parent of the page's type (today any page can be chosen; a move below itself, or to the top level for a type not allowed there, is refused
  afterwards: `ContentService.Save.cs:382`, `MoveContentContextMenu.cs:72`). Sort with no children opens the panel with "There are no children" instead of the "Hmmmm"
  toast (`SortContentContextMenu.cs:42-50`; the media one too). Public access reads the ancestor's restriction on opening
  (`ContentService.Access.cs:31-38`) and shows `c11-b` instead of refusing the save. The label "Culture and hostnames" on every page
  (`CultureDomainsContentContextMenu.cs:30`). `FinalDeleteContentContextMenu.cs` and the list view's move confirm
  (`ContentListView.razor:108`) say the verb instead of Yes/No. Panel verbs through a new `SaveText` parameter on
  `AdminFooterActions`.
- **R3.20:** the label is "Template"; Hide from navigation is a switch (a stored true/false, guide §6.2).

## Not drawn or left out
- **Left out (no data behind them):** "Last published by" (not stored); a version's name (`VersionName` is never set, so
  versions are named by number); Public access's login and error pages (a members feature; visitors go to ZauberCMS's
  sign-in page); search in Create (Umbraco's create dialog has none).
- **Shown as the error toast, not drawn separately:** the rare `content_deleteHasChildren` refusal (a live page under a
  binned one) and a move to the top level the server refuses; the picker disables places that refuse the page first.
- **For Lee:** Copy, Move and Public access are offered only on published pages today; Umbraco offers them on every saved
  page (R3.16).
- `c17-b` draws the sample site's own front end with fixed colours on purpose: it is a consumer's page, not the admin.
- The `c07`–`c15` frames were copied from `03` and `p08-g` and checked against their final versions.

## Strings

New or changed `.resx` keys for the P3 workspace tasks, from the M3 pages (the pages show the wording). R1.8 takes the
sentence-case and wording changes; new keys come with their task. Where a key isn't named yet, it is named when built.

- **R3.2, R3.3, R3.9** (`../screens-05-12/s12-*`, `s09-c`): change `shared_discardChangesTitle` ("Discard changes?" →
  "Discard unsaved changes?"), `content_itemSaved` ("'{0}' saved"), `content_changedElsewhere` (as `s12-a`),
  `content_moveToRecycleBinConfirm` ("Move '{0}' to the recycle bin?"), `settings_saveError` (copy pass). New
  `shared_keepEditing` "Keep editing", `shared_discard` "Discard", `general_saving` "Saving…", `content_publishing`
  "Publishing…", `general_saved` "Saved", `general_retry` "Retry", `shared_loadFailed` "{0} could not be loaded",
  `content_listLoadFailed` "The pages under {0} could not be loaded", `content_moveToRecycleBinDetail` "You can restore it
  from the recycle bin.". The polite "loading finished" announcement needs one too.
- **R3.4:** new "Content not found", "There's no page at this address. It may have been deleted permanently, or the link
  is out of date.", "Go to Content".
- **R3.6, R3.21:** `content_containsUnpublishedChanges` "Unpublished changes" → "Published, with changes";
  `content_saveAndPublish` "Save &amp; Publish" → "Save and publish"; `content_clearChanges` in sentence case; new
  `content_publishWithDescendants` "Publish with descendants…"; Core `content_publishRefusedParentNotPublished` (the refusal
  of a plain Save and publish; also `c19-d`'s text).
- **R3.8:** new `content_fixProblems_one` / `_other` ("Fix {0} problems before publishing", read with `L.Plural`).
- **R3.10, R3.11, R3.20:** `content_contentView` "Content View" → "Template"; `content_versionHistory` "Version history";
  `general_lastUpdated`, `content_hideFromNavigation`, `content_internalRedirect` in sentence case; `content_id` "Id" →
  "ID"; `editors_addContent` "Add content"; `content_versionComparison` "Version comparison"; no colons in
  `content_statusLabel`, `content_createdByLabel`, `content_commentsLabel`. New: "Links", "Copy link", "Copy ID", "redirects
  here", "{0} · since {1}" (code, date), "Actions for version {0}", "Actions for redirect {0}", "Restore to any previous
  version", "Restore version {0}", and the pager's "{0}–{1} of {2}" (shared with `s09-c`).
- **R3.12:** new `content_saveAndPreview` "Save and preview", `content_saveAndPreviewTooltip` "Save, then open the draft in
  a new tab", `content_saveAndPreviewKeys` "Ctrl Shift P"; the bar's "Preview mode" and "Exit preview".
- **R3.13:** new `content_publishDescendantsTitle` "Publish '{0}' and the pages under it?", `…Text` and `…DraftsText` (the
  two body lines on `c19-a`), the checkbox "Include unpublished pages", `…Confirm` "Publish with descendants",
  `…RunningTitle` "Publishing '{0}' and the pages under it", `…Progress` "Publishing page {0} of {1}…", `…ProgressValue`,
  `…ProgressLabel` (the bar), `…Busy` "Publishing…", `…FinishedTitle` "Publishing finished", `…Published_one` / `_other`
  ("{0} and {1} pages under it published"), `…NotPublishedGroup` "Not published ({0})",
  `content_publishDescendantsUnpublishedGroup` "Left unpublished ({0})", `…NothingPublished` "Nothing was published"; Core
  `content_publishSkippedParentNotPublished` "Its parent page isn't published". All `…` keys start
  `content_publishDescendants`.
- **R3.16:** new `content_createUnder` "Create under {0}", `content_chooseContentType` "Choose a content type",
  `content_noTypesHere`, `content_noTypesAtRoot` (`c08-c`), `content_includeDescendants` "Include descendants",
  `content_includeDescendantsHelp` "Copy the pages below {0} too.", `content_copyGoesIn` "The copy goes in {0}.",
  `content_theTopLevel` "The top level" (shared with `../admin/p08-b`; replaces "Move To Root"), `content_moveDestination`
  "{0} will be moved into {1}.", `contextMenus_sortChildren` "Sort children…", `contextMenus_publicAccess` "Public
  access", `content_publicAccessScope` (the line under the roles), `contextMenus_cultureAndHostnames` "Culture and
  hostnames" (replaces `contextMenus_cultureAndDomains` and `contextMenus_culture`), `content_domains` "Domains",
  `contextMenus_deletePermanentlyTitle` "Delete '{0}'?", `contextMenus_deletePermanentlyConfirm` and
  `contextMenus_deletePermanentlyConfirmWithChildren` "Permanently delete this page and the pages below it? This can't be
  undone."; and the list view's "Filter by name".
- **R3.16, M3.9:** new `content_placesGreyedOut` "{0} can't go inside itself, or under a page whose type doesn't allow it:
  those places are greyed out." (Copy and Move, `c10-f`); new `contextMenus_noChildren` "There are no children"; reword
  `contextMenus_contentHasNoChildrenToSort` to "When {0} has pages under it, you can sort them here." and
  `contextMenus_folderHasNoChildrenToSort` to "When {0} has media in it, you can sort it here." (`c10-g`);
  `contextMenus_nothingToSort` ("Hmmmm") is no longer used. New `content_accessSetByAncestorTitle` "Access is set on {0}"
  and `content_accessSetByAncestorText` "{0} and the pages below it follow the access set on {1}, a page above it. To
  change it, open Public access on {1}." (`c11-b`); Core `content_accessSetByAncestor`, the server's refusal for other
  callers, in plain words: "Access to this page is set on a page above it, and can only be changed there."
- **R3.10, M3.9:** `content_loadingComparison` "Loading comparison..." → "Loading comparison…" (the screen-reader status
  on `c07-c`); new `content_noChangesBetweenVersionsHelp` "The two versions have the same fields, properties and blocks."
  under `content_noChangesBetweenVersions` (`c07-d`).
- **R3.22** (`../admin/p08-*`): `contextMenus_deleteAll` ("Delete All") and `contextMenus_deletePermanently` are no longer
  used: the labels are "Empty recycle bin" and "Delete"; the Empty recycle bin confirm's title "Empty recycle bin?"; new
  help lines for the empty bins, "Pages you move to the recycle bin wait here until you restore them or delete them for
  good." (`p08-h`) and "Media you move to the recycle bin waits here until you restore it or delete it for good."
  (`p08-k`). R1.8: "Recycle Bin" and "Last Updated" in sentence case.
