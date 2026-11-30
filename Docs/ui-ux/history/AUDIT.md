# ZauberCMS backoffice: UI/UX audit against Umbraco (Bellissima, v14+)

> **Superseded (30 Nov 2026).** Kept for history. The live plan is [ROADMAP.md](../ROADMAP.md); the review is [REVIEW.md](../REVIEW.md).

Date: Mon 30 Nov 2026. Read-only. Scope: the **admin/backoffice only** (`/admin`, its side panels and dialogs, and the
admin sign-in/account pages). Front-end sites are out of scope. Constraint (Lee, 30 Nov 15:02–15:03): **stay on Radzen
Blazor**. Every recommendation below can be done inside Radzen with theming, CSS variables, layout, custom styling and
composed components. The places where Radzen really gets in the way are listed in §8, "Radzen limits".

---

## 0. Commit audited and repo state

| Item | Value |
| --- | --- |
| Machine | Morpheus, `C:\Projects\ZauberCMS` |
| Branch | `rework-2026` (**not** `main`, so no pull was run) |
| Commit audited | **`fee5f1f021b5e96336cd7a00e9aa40879a64e51f`** (29 Nov 2026 16:23 GMT, "docs: describe the content and content-type workspaces as they are") |
| Upstream | `origin/rework-2026` = the same commit after `git fetch`: 0 ahead, 0 behind |
| Working tree | Clean apart from the untracked `.playwright-mcp/` folder (old screenshots and logs; the handoff says to leave it alone) |
| Remote | `github.com/YodasMyDad/ZauberCMS`. The repo has no `origin/main`. `main-static` publishes to nuget.org. |
| How it was read | `git status`, `git log` and `git fetch` on Morpheus, plus a directory listing. The code was read from a clone on the box at the same commit. Nothing was edited, built or run on Morpheus. |
| Not done | No `dotnet build` and no running app. This is a code-level audit. The newest screenshots in `.playwright-mcp/` are from 28 Nov 19:14 GMT, before the 10ui pass, so none of them shows the current UI. A visual baseline is the first step of Phase 0 (§10). |

Stack: .NET 11, Blazor `InteractiveServer` (not prerendered), **Radzen.Blazor 13.4.0** with the free **Material** theme
plus its WCAG colour file (`material` / `material-dark`), Blazored.Modal (vendored into `ZauberCMS.Components/Modal`)
for side panels, Tailwind 3 (compiled into `wwwroot/css/admin.css`), and a hand-written token layer
`wwwroot/css/admin-type.css`.

---

## 1. What the previous "UI/UX pass" did, and why it falls short

### What it did (Roadmap Phase 10ui-1 → 10ui-3, 28–29 Nov, commits `41b81275` → `c0d642cf`)
The pass was started by Lee's instruction on 28 Nov: *"make sure we have consistent fonts… We must have consistent fonts and UI
through everything"* (`Docs/handoff/process/brief-10ui-common.md`). It delivered:
- **A type scale of six text roles** (`admin-type.css`): page title 20px, box title 16px, group title, label and help at 14px, meta at 12px.
  All are built on Radzen's Roboto Flex.
- **Five wrapper components**: `AdminPageHeader`, `AdminBox`, `AdminHeading`, `AdminFooterActions` (a sticky footer) and `PropertyInfo`.
  `EditorRow` and `TailwindAlert` were restyled.
- **A guard test** (`tests/ZauberCMS.Components.Tests/Admin/TypographyGuardTests`) that fails on inline font styles, raw
  `<h*>`, Radzen `TextStyle.H*`, Tailwind colour/type utilities, hard-coded colours and undefined classes.
- **Clean-up**: hard-coded colours became theme tokens, links use the primary colour, the WCAG theme files are on, notification
  contrast was fixed, the dark side panel was fixed, and the account pages and installer moved to the same type.
- **Workspace commit `a027c140`** (29 Nov): the content and content-type editors became a single "workspace" with a name row,
  Content/Info/Actions buttons at the top right and a sticky Save bar.
- In total, 233 files changed in `ZauberCMS.Components` since `0ecb465b` (+8,873 / −2,758 lines), and most of that is
  convention conversion.

### Why it is poor
1. **It was a consistency clean-up, not a design.** No visual direction, layout system, spacing scale, colour palette,
   elevation model, motion or icon policy was set. No screen was designed. The brief itself says "Visual change only…
   don't change behaviour." The result is the **stock Radzen Material 2 look**, applied consistently.
2. **The theme was never really chosen or tuned.** The Material defaults are still in place: `#4340D2` primary, pink `#e31c65` secondary,
   **UPPERCASE buttons with 1.25px letter-spacing** (`material-base.scss` button typography; nothing in ZauberCMS
   overrides `text-transform` on buttons), Material 2 shadows (`--rz-shadow-1` on cards and buttons) and a 4px radius
   everywhere. Material 2 reads as a 2018 Google admin template, not an editorial CMS.
3. **Only spacing got a "scale", and it is ad hoc.** There are 215 inline `Style="…"` attributes and 156 Tailwind layout utility uses
   (`p-2`, `px-4 pt-3 pb-1 h-14`, `grid grid-cols-2 gap-4`, `space-x-2`) across the admin. They sit beside Radzen's `rz-p-*` / `rz-mb-*` and
   `RadzenStack Gap="5"` (unitless) next to `Gap="0.5rem"` and `Gap="1rem"`. Three layout systems are in play, and there is no space token.
4. **The shell is unchanged.** The header is a solid `rz-background-color-primary-darker` bar of Radzen **text buttons** for sections
   (`SectionLinks.razor`). The sidebar is plain white with group titles. The tree is a bare `RadzenTree`. Umbraco's
   recognisable structure (sections header, tree sidebar with node actions, workspace header and footer) was only
   partly copied, inside the page body.
5. **The guard measures the wrong thing.** It enforces *absence* of offences (no raw `<h2>`, no inline font) and says
   nothing about the *quality* of a screen. There are no visual snapshots, no design review step, and the "final check" (10ui-3) was a
   token and contrast sweep, not a UX walkthrough.
6. **The UX patterns are thin.** There are no empty states, no skeleton loaders, no landmarks or skip link, no hover actions in the tree,
   a media library that is a table only with 25px thumbnails, dashboards that are a pair of filterable grids, and two dialog systems.
   §4 has the evidence.
7. **The process optimised for rules and documentation volume, not outcome.** `Docs/AdminUI.md` has 1,350 lines of rules. The pass recorded
   D360–D406 decision rows but produced no reference mock-ups and no before/after screenshots.

---

## 2. Stack and architecture map (admin)

| Area | Where | What it is now |
| --- | --- | --- |
| Host page | `ZauberCMS/Components/App.razor` | `<RadzenTheme Theme="material" Wcag="true">`. Loads `admin.css` (Tailwind build), `validation.css`, `admin-type.css` and the scoped bundle. Theme cookie through `AdminTheme`/`CookieThemeService`. |
| Shell | `Admin/Layout/SectionLayout.razor` (+`.razor.css`) | `RadzenLayout` › `RadzenHeader` (primary-darker bar: `RadzenSidebarToggle`, logo, `SectionLinks`, `RadzenAppearanceToggle`, `UserProfile`) › `RadzenSidebar` (resizable 200–720px, `admin-sidebar.js`) › `RadzenBody`. A single `<RadzenComponents/>` host. Wrapped in `CascadingBlazoredModal`. |
| Sections | `Admin/Layout/SectionLinks.razor`, `I*Section` (`ContentIndex`, `MediaIndex`, `StructureIndex`, `SettingsIndex`, `UsersIndex`) | `RadzenButton Variant.Text ButtonStyle.Light` per section, active = `section-nav-active` (12% tint + 2px underline). Navigates in code, so these are **buttons, not links**. |
| Sidebar content | `Admin/Layout/SectionTrees.razor` | Nav groups (`ISectionNavGroup`), each with a `zauber-box-title` heading and an optional "…" (`IconButton more_horiz`) context menu, then `ISectionNav` items (trees, `TreeButton` links). |
| Trees | `Trees/BaseTree.razor` (411 lines + `BaseTree.razor.js` 250), `ContentTree`, `MediaTree`, `ContentTypeTree`, `UsersTree`, `GenericTree`, `TreeButton`, `TreeLevelPages` ("Show more"), `TreeAddressFollower` | One `RadzenTree` + `RadzenTreeLevel` with a `Template`. The context menu opens on **right-click or the Menu/Shift+F10 key only** (`ITreeContextMenu`, `ContextMenus/*`). There is no visible per-node action button. |
| Dashboards | `Admin/Layout/SectionDashboards.razor`, `Admin/Dashboards/*` (Content, Media, Structure, Users, Roles) | The section's dashboards as `RadzenTabs` in one `AdminBox`. The content dashboard shows an "unpublished" count chip and two `RadzenDataGrid`s in `grid grid-cols-2`. |
| Content editor | `Admin/ContentSection/ContentEditor.razor` (1,190 lines), `EditContent.razor`, `ContentListView.razor`, `ContentVersions.razor`, `Dialogs/*` | `AdminPageHeader` (icon, name `RadzenTextBox`, status dot, "last updated") with Content/Info view buttons and the `EntityActionsMenu`. `RadzenTabs` per content-type tab, each with `EditorRow`s (`RadzenRow` 4/8 columns). The Info view is a form. `AdminFooterActions` is sticky: breadcrumb on the left, then Clear changes, Save (outlined) and Save and publish (`RadzenSplitButton` Success, Unpublish in the menu). |
| Content types | `Admin/StructureSection/ContentTypeEditor.razor` (1,323), `ContentTypeReorder`, `ContentTypeTabs`, `Dialogs/*` | The same workspace header. Tabs, a property list and drag reorder (Sortable.js). |
| Property editors | `Editors/*` (`*Property.razor`, `Settings/*Settings.razor`, `Dialogs/*`), `Admin/Shared/PropertyEditor.razor`, `Admin/DynamicContentProperty.razor` | Radzen inputs, the Block List (`Editors/Components/BlockListItem`), media/content pickers (`PickerItem`), the image cropper and the RTE (`RadzenHtmlEditor`). |
| Media | `Admin/MediaSection/Folder.razor`, `UpdateMedia.razor`, `CreateMedia.razor`, `Dialogs/UpdateMediaForm.razor` (604), `Editors/MultipleMediaUpload.razor` | A folder is a `RadzenDataGrid` (25px thumbnail, name, size, date) on one tab and **Upload on a second tab**. |
| Settings | `Admin/SettingsSection/*` (GlobalSettings, Languages, LanguageDictionaries, AuditLog, ApiKeys) + `Seo/*` | Forms and grids in `AdminBox`. |
| Users | `Admin/UsersSection/*` (UserEditor 589, RoleEditor 719, UsersList, AdminLanguagePicker) | Forms and grids, with a role permissions editor. |
| Dialogs / side panels | `Core/Extensions/DialogExtensions.cs` → Blazored.Modal with `PositionCustomClass="side-panel"` (117 `ModalService` uses), styled in `Tailwind/input.css` (`min-width: 80%`, 60% at ≥1400px). Also Radzen `DialogService` (18 uses: confirms, some dialogs). | **Two modal systems**. Side panels are stacked Blazored modals (the "infinite editing" equivalent). |
| Feedback | `NotificationService` (≈60 calls: Error 22, Success 14, Warning 11, Info 9), `FieldMessage`, `FormErrorSummary`, `FieldErrorCount`, `UnsavedChangesGuard` (+js), `RecycledItemNotice`, `AdminErrorBoundary` | The validation and unsaved-changes plumbing is good. The visual side is stock. |
| Tokens / CSS | `wwwroot/css/admin-type.css` (440 lines, `--zauber-type-*`), `Tailwind/input.css` → `admin.css`, `validation.css`, `account.css`, 20 `.razor.css` files | Type roles only. **No space, radius, elevation, surface, size or motion tokens.** 6 `@media` rules in the whole admin. |
| A11y helpers | `wwwroot/js/admin-accessibility.js`, `Docs/AdminUI.md` "Accessibility" (D150–D156), `tests/…/Accessibility/*` | Patches names that Radzen leaves out. A lot of careful ARIA work. |
| Tests | `tests/ZauberCMS.Components.Tests` (xUnit, renders with `HtmlRenderer` through `AdminRenderer`, string and regex asserts) | **No bUnit, no Playwright, no axe, no visual snapshots** in the repo. Browser checks were manual through Playwright MCP. |

---

## 3. Umbraco reference (what "Umbraco-level" means here)

Umbraco 14+ ("Bellissima") is built on its UI library **UUI**: web components with CSS custom-property tokens for colour,
size and space. The patterns that matter:

| Pattern | Umbraco behaviour | Source |
| --- | --- | --- |
| Sections header | A dark top bar. The logo, then the sections as tabs (Content, Media, Settings, Users, Members, Translation…) with a clear selected underline. On the right: search, help and the current-user avatar. | [Backoffice overview](https://docs.umbraco.com/umbraco-cms/fundamentals/backoffice), [Heartcore tour](https://docs.umbraco.com/umbraco-heartcore/getting-started/the-umbraco-backoffice) |
| Tree sidebar | A light surface. Each node shows its icon and name. **On hover or focus the row shows "…" (entity actions) and often "+" (create)**. Selected and active rows are clearly marked, children expand with a caret, and a trashed or unpublished state is shown by dimming or an icon. | [Entity actions](https://docs.umbraco.com/umbraco-cms/extend-your-project/backoffice-extensions/extending-overview/extension-types/entity-actions) (sidebar context menu, workspace entity menu, collection menu) |
| Entity action flow | An action opens a **sidebar modal from the right**, not a centred dialog. | [Umbraco discussion #16527](https://github.com/umbraco/Umbraco-CMS/discussions/16527) |
| Workspace | Header: back arrow, icon, **large editable name**, then the **workspace views as icon+label tabs at the top right** (Content, Info…), then the entity "Actions" menu. Body: the content-type **tabs** under the header, each holding **groups as `uui-box` cards with headlines**, and properties in a 2-column label/editor layout. | [Workspace views](https://docs.umbraco.com/umbraco-cms/17.latest/extend-your-project/backoffice-extensions/extending-overview/extension-types/workspaces/workspace-views) |
| Workspace footer | A full-width sticky footer bar: breadcrumb on the left; **Save and preview, Save, and Save and publish (green, primary) with a dropdown** (Schedule, Publish with descendants, then a separator, then Unpublish). | [Saving and publishing](https://docs.umbraco.com/umbraco-cms/get-started/backoffice-essentials/creating-saving-and-publishing-content), [Workspace action menu items](https://docs.umbraco.com/umbraco-cms/19.latest/extend-your-project/backoffice-extensions/extending-overview/extension-types/workspaces/workspace-action-menu-items) |
| Info view | Two columns. Left: links (URLs per culture) and history (timeline of who did what). Right: a general box (status, created, ID, document type as a link, template). Read-only. | Heartcore tour (above) |
| Infinite editing | Nested editing opens a stack of sidebar modals sliding over each other, each with its own header and footer and a dimmed backdrop. | Discussion #16527, UUI `uui-modal-sidebar` |
| Dashboards | The section landing page is a set of tabs (Welcome/Getting started, Redirects, Health…) with card-based content, illustrations and calls to action. | [Backoffice overview](https://docs.umbraco.com/umbraco-cms/fundamentals/backoffice) |
| Collections | List views of children with a **table/grid toggle**, bulk selection with a bulk action bar, and search. Media uses a **thumbnail grid** by default with drag-and-drop upload onto the view. | Entity actions "collection menu" (above) |
| Tokens | `--uui-color-*` (surface, surface-alt, divider, text, text-alt, interactive, positive, danger…), `--uui-size-space-1…6`, `--uui-size-layout-*`, `--uui-border-radius`, plus component variables like `--uui-button-background`. | [UI library](https://docs.umbraco.com/umbraco-cms/extend-your-project/backoffice-extensions/ui-library), [UUI RFC 0022](https://github.com/umbraco/rfcs/blob/main/cms/0022-ui-library.md), [UUI Storybook sizing](https://uui.umbraco.com/?path=/story/design-custom-properties--sizing), [colours](https://uui.umbraco.com/?path=/story/design-custom-properties--interface-colors) |
| Feedback | Toasts bottom-right with a clear positive/danger look. Buttons show inline busy then success/fail states. Validation badges on tabs. | [Foundation → Notifications](https://docs.umbraco.com/umbraco-cms/customizing/foundation/working-with-data) |

> Note: the Umbraco behaviour above comes from Umbraco's docs and RFCs. Small visual details (exact paddings, the hover "+" button,
> the history timeline layout) should be confirmed against **live screenshots of an Umbraco 17 LTS backoffice**. Design Manager
> should capture those as the reference board (§9).

---

## 4. Findings by area

Severity: **Critical** blocks the "enterprise / top London studio" bar or WCAG AA. **High** is a clearly visible gap with Umbraco.
**Medium** is polish or consistency. **Low** is a nice-to-have.

### 4.1 Foundation: theme, tokens, typography, colour, spacing
| # | Sev | Finding | Evidence | Umbraco reference | Fix within Radzen |
| --- | --- | --- | --- | --- | --- |
| F1 | Critical | Stock **Material 2** look: uppercase, letter-spaced buttons, Material shadows, Google purple-blue `#4340D2` and pink secondary. No brand palette. | `App.razor:18` `Theme="material"`; Radzen `material-base.scss` (button `text-transform: uppercase`, `letter-spacing:1.25px`; `$rz-secondary:#e31c65`); no button override in `admin-type.css` | UUI: sentence-case buttons, flat surfaces, restrained palette | Base on **Standard** or **Software** (free, flatter) or keep Material, and override `--rz-primary*`, `--rz-secondary*`, `--rz-base-*`, `--rz-shadow-*`, `--rz-border-radius`, `--rz-button-*`. Add `.rz-button{text-transform:none;letter-spacing:normal}` in a single `zauber-theme.css`. |
| F2 | High | **No spacing, radius, elevation, surface or size tokens**. Spacing comes from three systems (Tailwind utilities ×156, Radzen `rz-p-*`, `RadzenStack Gap` in mixed units) plus 215 inline `Style=` attributes. | e.g. `SectionTrees.razor` `px-4 pt-3 pb-1 flex h-14`; `MainContentDashboard.razor` `grid grid-cols-2 gap-4`, `p-2`; `SectionLayout.razor` `Gap="5"` beside `Gap="0.5rem"` elsewhere | `--uui-size-space-1…6`, `--uui-size-layout-1…4` | Add `--zauber-space-1…8` (4px base), `--zauber-radius-*`, `--zauber-surface-*`, `--zauber-elevation-*` mapped onto `--rz-*`. Small layout helper classes (`zauber-stack`, `zauber-cluster`, `zauber-grid`). Extend the guard to ban new inline `Style=` and Tailwind spacing in the admin. |
| F3 | High | **Type is flat**: everything is 14–20px. There is no display size for the workspace name and no tabular numerals. Body and labels are both 14px/600, so labels shout. | `admin-type.css:20-33` | UUI: a larger workspace name, quiet labels, clear hierarchy | Add `--zauber-type-display` (24–28px) for the workspace name and `--zauber-type-body`. Make the label 500 weight. Consider Inter or a similar humanist face through `--rz-text-font-family`. |
| F4 | Medium | Tailwind is still compiled into `admin.css` for layout only, beside Radzen. That doubles the mental model for anyone extending the admin. | `Tailwind/input.css`, `wwwroot/css/admin.css` (10 KB minified, with Tailwind preflight `*,:after,:before{--tw-…}`) | One system (UUI) | Move to the `--zauber-*` tokens and Radzen utilities, then drop Tailwind from the admin (keep it for sites if wanted). Preflight also resets some Radzen element styles, so removing it is a risk to check visually. |
| F5 | Medium | The dark theme is an afterthought (`material-dark` plus fixes). Contrast was patched case by case with `color-mix`. | `admin-type.css` notification/input-border overrides (D400) | UUI has a defined dark/high-contrast mode | Define the light and dark palettes as one token set. Measure every token pair once with a contrast table in the design spec. |

### 4.2 Shell and navigation (IA)
| # | Sev | Finding | Evidence | Umbraco reference | Fix within Radzen |
| --- | --- | --- | --- | --- | --- |
| N1 | High | The sections are **Radzen text buttons that navigate in code**: you can't open one in a new tab, middle-click, or see the URL. The active state is a faint 12% tint and a 2px underline. | `SectionLinks.razor` (`RadzenButton … Click=NavigateTo`), `admin-type.css:430`, `input.css .section-nav-active` | Section tabs are links with a strong selected indicator | Render `<a href>` (`RadzenLink`, or a plain anchor styled as a tab) inside `<nav>`, with `aria-current="page"` and a 3px accent bar. Add optional section icons. |
| N2 | High | The header is a saturated primary-darker slab. The appearance toggle and a gravatar-only profile button are the only utilities: there is **no global search** and no help. | `SectionLayout.razor:37-55` | Dark neutral header with search, help and the user | Set `--rz-header-background-color` to a neutral near-black (brand-tinted) and `--rz-header-color`. Add a search button (opens a `DialogService` command palette, Ctrl+K) and a help menu. |
| N3 | Critical (a11y) | **No landmarks or skip link**. `RadzenHeader`, `RadzenSidebar` and `RadzenBody` all render plain `<div>`s. Only the section list has a `<nav>`. There is no `<main>` and no "Skip to content". | `SectionLayout.razor`; Radzen `RadzenBody.razor`/`RadzenHeader.razor` = `<div>`; grep finds no `<main`/`role="main"` in the admin (only `BlankLayout`) | WCAG 1.3.1 / 2.4.1 | Pass `role="banner"`, `role="navigation" aria-label` and `role="main" id="main"` through `@attributes` on the Radzen components. Add a visually hidden skip link as the first element. |
| N4 | Medium | The sidebar has no structure of its own: group titles use the box-title role in `h-14` rows, and trees and links are visually identical. There is no surface separation from the body. | `SectionTrees.razor:292-300` | Tree sidebar on its own surface, a section name at the top, clear groups | `--rz-sidebar-background-color` = surface-alt, a section title at the top, group headings as small overline text, consistent 32–36px rows. |
| N5 | Medium | Responsive: there are only 6 `@media` rules in the admin. At ≤768px the sidebar overlays (Radzen default), but editor rows don't stack (see E5) and side panels are 80% wide at every size. | `grep @media` (6 hits); `input.css .side-panel .blazored-modal{min-width:80%}` | Backoffice usable down to tablet | Breakpoint tokens: rows stack below `md`, side panels go full-width below `md`, and the header collapses sections into a menu. |

### 4.3 Tree
| # | Sev | Finding | Evidence | Umbraco reference | Fix within Radzen |
| --- | --- | --- | --- | --- | --- |
| T1 | High | **No visible node actions.** The context menu needs a right-click or Menu/Shift+F10. A mouse user has no affordance for Create, Move, Sort or Delete from the tree. | `Trees/BaseTree.razor` (`ItemContextMenu` only); no `more_horiz` in `Trees/` (the only one is the group header in `SectionTrees.razor:22`) | Hover/focus shows "…" and "+" on each row | Inside `RadzenTreeLevel Template`, render a trailing `IconButton more_horiz` (and `add` where Create applies). Show it on `:hover`/`:focus-within` and keep it in the DOM for keyboard and screen readers (`aria-label="Actions for {name}"`). It opens the same `TreeContextMenuSource`. |
| T2 | Medium | The tree is Radzen's default styling: secondary-coloured selection (`--rz-secondary-light`), small toggles, no row height rhythm, and no unpublished/protected/trashed visual language beyond `zauber-tree-pending`. | Radzen `_tree.scss` vars (`--rz-tree-node-selected-*` default to secondary); `admin-type.css` `.zauber-tree-pending` | Clear selected bar, dimmed unpublished, small state icons | Set `--rz-tree-node-selected-background-color/-color`, `--rz-tree-node-hover-*`, `--rz-tree-node-padding-*` and `--rz-tree-node-toggle-*` on the zauber tokens. Add state badges in the Template. |
| T3 | Low | "Show more" paging rows and the recycle bin are plain tree rows. | `Trees/TreeLevelPages.cs`, `RecycleBinTree.razor` | Recycle bin pinned at the bottom with its own icon and count | Style it in the Template and add a count badge. |
| T4 | Low (known) | Keyboard focus is lost after the tree redraws (ZA-472, a Radzen bug; 2 tests skipped). | `Docs/handoff/README.md` | — | See §8 L1. |

### 4.4 Content editing workspace
| # | Sev | Finding | Evidence | Umbraco reference | Fix within Radzen |
| --- | --- | --- | --- | --- | --- |
| E1 | High | The workspace header is **inside the page body** at body type size. The name is a normal 40px `RadzenTextBox`, the views (Content/Info) are text buttons with a 2px inset underline, and there is no back/up arrow. It doesn't read as a workspace. | `ContentEditor.razor:40-73`, `admin-type.css .zauber-page-header*`, `.zauber-view-active` | A fixed workspace header band: large borderless name, icon+label view tabs at the right, Actions | `AdminPageHeader` v2: a full-width band on `surface`, a 56–64px row, the name as a borderless input at display size that gets a border on hover/focus, and the views as a styled `RadzenSelectBar` or icon+label tab buttons with `aria-pressed`/`role=tab`. |
| E2 | High | **No groups.** All of a tab's properties are in one `RadzenStack` separated by hairlines. Umbraco's tab › group (box with headline) structure doesn't exist in the data model (tabs only). | `ContentEditor.razor:78-131` (`RadzenTabs` › `EditorRow`s) | Tabs › groups as `uui-box` cards | Short term: render each tab's properties in an `AdminBox` card on a `surface-alt` page so the editor reads as cards. Real groups need a data-model change; that's a decision for Lee. |
| E3 | High | The **Info view is a form**: Created is an editable date picker, and the ID and dates sit in label/value rows. There's no history timeline (versions sit underneath as a grid) and no link to the document type. | `ContentEditor.razor:141-240` (`RadzenDatePicker @bind-Value=DateCreated`), `ContentVersions.razor` | Two columns: Links and History timeline on the left, General box (status, IDs, type link, template) on the right | Compose with `RadzenRow`/`RadzenColumn SizeMD`, `AdminBox` and a timeline (`RadzenTimeline` exists in Radzen). Key/value pairs as a definition list. |
| E4 | High | The footer is right, but it's styled as a strip *inside the card* (`margin-inline: -card-padding`) and the buttons are Material UPPERCASE. **Save and preview is missing.** The split button has only Unpublish, and only when published. The breadcrumb starts with a blank item (`Text=" "`). | `ContentEditor.razor:246-300`, `admin-type.css .zauber-footer-actions` | A full-width workspace footer, Save and preview / Save / Save and publish ▾ (Schedule, Publish with descendants, then Unpublish) | Pin the footer to the `RadzenBody` bottom, full width, on `surface`, with a top divider and a 56px height. Sentence-case buttons. Add Preview (opens the front end) when it exists. The `RadzenSplitButton` items are already a supported pattern. |
| E5 | Medium | The `EditorRow` label/editor split is fixed at `Size=4/8` at **every** width (no `SizeMD`/`SizeSM`), so labels squeeze on narrow screens. Labels at 14px/600 compete with values. | `Shared/EditorRow.razor` (`RadzenColumn Size=@LeftColumnSize`) | Label column ~200–300px, stacks on narrow screens | `RadzenColumn Size="12" SizeMD="4"` (and 3 at xl), plus quieter label type. |
| E6 | Medium | Loading is a centred `RadzenProgressBarCircular` with "Loading" text. Nothing uses skeletons. Saving relies on toasts. | `ContentEditor.razor:19-27`; `RadzenSkeleton` used 0 times | Skeleton placeholders; the button shows busy, then a success tick | `RadzenSkeleton` (Radzen ≥5) for header, tabs and rows. Use the button `IsBusy` state, then a short success state. |
| E7 | Medium | Property editors look uneven (pickers as bordered rows, block list cards, the RTE toolbar Radzen-default). Button sizes differ: 44 Small, 4 ExtraSmall and 3 Medium buttons are mixed. | grep `ButtonSize.*` counts; `Shared/PickerItem.razor`, `Editors/Components/BlockListItem.razor.css` | UUI's consistent `uui-ref-node` cards for picked items and the block list | One "picked item" card component (icon/thumbnail, name, meta, actions) for content, media and blocks. Two button sizes only (default and small). |
| E8 | Low | No keyboard shortcut for save (Ctrl/Cmd+S). | grep shows no handler | Expected in enterprise editors (check against Umbraco 17) | A small JS keydown handler that calls the footer's primary action. |

### 4.5 Dashboards, lists and media
| # | Sev | Finding | Evidence | Umbraco reference | Fix within Radzen |
| --- | --- | --- | --- | --- | --- |
| D1 | High | Section landing pages are a header, a "Create" button and a box of tabs holding **two filterable DataGrids side by side** (`grid-cols-2`, not responsive). There's no welcome, no getting started, no quick actions and no illustrations. | `Admin/ContentSection/ContentIndex.razor`, `Admin/Dashboards/MainContentDashboard.razor` | Card-based dashboards with clear calls to action | Dashboard kit: `zauber-card` stat tiles, "Continue editing" list, quick actions, getting-started card. Compose from `RadzenCard`, `RadzenRow SizeMD`, `RadzenDataList`. |
| D2 | High | Media is **table only** with 25px thumbnails, and **Upload is a separate tab**. There's no grid view, no drag-and-drop onto the folder, and no bulk selection. | `Admin/MediaSection/Folder.razor` (`RadzenDataGrid`, `GetResizeUrl(25,25)`, tab "Upload") | Thumbnail grid default, table toggle, drop to upload, bulk actions | `RadzenDataList` (or a CSS grid) for the thumbnail view, a grid/table toggle (`RadzenSelectBar`), `RadzenUpload` as a page-wide drop zone (`.rz-upload` styled), and multi-select with a sticky bulk bar. |
| D3 | Medium | The DataGrids are Radzen defaults (filter row on, centred pager, single select). Row heights and headers don't match the admin's type. | `MainContentDashboard.razor`, `ContentListView.razor`, `UsersList.razor` | UUI table: quiet header, 48px rows, row hover, inline actions | Grid tokens (`--rz-grid-*`), a shared `AdminGrid` wrapper with defaults (density, pager left, empty template, loading skeleton). |

### 4.6 Interactions, feedback and dialogs
| # | Sev | Finding | Evidence | Umbraco reference | Fix within Radzen |
| --- | --- | --- | --- | --- | --- |
| I1 | High | **Two dialog systems**: Blazored.Modal side panels (117 uses) and Radzen `DialogService` (18). They differ in header, close, footer, backdrop and motion. Side panels are 80%/60% min-width with ad hoc padding (`padding-bottom:10px !important`). | `Core/Extensions/DialogExtensions.cs:22-24`; `Tailwind/input.css .side-panel …` | One `uui-modal-sidebar` pattern, stacked | Keep Blazored for stacking (see §8 L3) but give it **one** shell component: a header (title, close), a scrolling body and a sticky footer (Cancel/Submit), with sizes S/M/L/XL (480/720/960/1200px), a slide-in animation and a dimmed backdrop. Restyle Radzen confirm dialogs with the same tokens. |
| I2 | Medium | Toasts are Radzen growls with width hacks (`.rz-notification-item-wrapper{width:30rem!important}`, `.rz-growl{max-width:400px!important}`) and no consistent wording or duration. | `Tailwind/input.css` | Bottom-right toasts, positive/danger looks | `--rz-notification-*` vars and one `Notify` helper (severity, title, detail, duration, optional action). |
| I3 | Low | Validation and unsaved changes work functionally (`FieldMessage`, `FormErrorSummary`, `FieldErrorCount`, `UnsavedChangesGuard`). The styling is generic. | `Shared/*`, `validation.css` | Tab badges, inline messages | Restyle only. The plumbing is good; keep it. |
| I4 | Low | There's no motion design (no transitions on panels, tabs or tree expand beyond Radzen defaults) and no `prefers-reduced-motion` handling. | grep finds no `prefers-reduced-motion` | — | `--zauber-motion-*` tokens, a reduced-motion media query. |

### 4.7 Empty states
| # | Sev | Finding | Evidence | Umbraco reference | Fix |
| --- | --- | --- | --- | --- | --- |
| S1 | High | **No empty-state component.** Empty tabs show two `zauber-help` paragraphs. Empty grids show Radzen's "No records to display". An empty site, folder or recycle bin gets no guidance. | `ContentTypeEditor.razor:200-201`, `RoleEditor.razor:177-178`; no `EmptyState` component | Illustrated empty states with a primary action | `AdminEmptyState` (icon or illustration, title, text, primary/secondary action), used in grids (`EmptyTemplate`), folders, trees, dashboards and tabs. |

### 4.8 Accessibility (WCAG 2.2 AA)
The ARIA work is strong: names, menus, keyboard tree, validation links and focus after removal, with many tests. The gaps:
| # | Sev | Finding | Evidence | Fix |
| --- | --- | --- | --- | --- |
| A1 | Critical | No landmarks or skip link (see N3). SC 1.3.1, 2.4.1. | `SectionLayout.razor` | Roles through `@attributes` and a skip link |
| A2 | High | Section navigation uses buttons for navigation (see N1). SC 4.1.2 role semantics, and it breaks expected link behaviour. | `SectionLinks.razor` | Anchors |
| A3 | Medium | Focus appearance: Radzen default outlines in places, a custom 2px outline in others. SC 2.4.11 (focus not obscured) is at risk under the sticky footer and header. | `admin-type.css .zauber-footer-actions{position:sticky}`, `input.css .zauber-plain-button:focus-visible` | A single focus ring token (`--rz-outline-focus`) and `scroll-padding-bottom` equal to the footer height |
| A4 | Medium | Target size (SC 2.5.8, 24×24): there are ExtraSmall buttons and icon buttons in the tree and pickers. | `ButtonSize.ExtraSmall` ×4, `TreeButton` icons | Minimum 24px targets, 32px preferred |
| A5 | Medium | Mobile and reflow (SC 1.4.10): fixed 4/8 rows and 80% side panels. | E5, I1 | Stack below `md` |
| A6 | Low (known) | Tree focus after redraw (ZA-472). | handoff | §8 L1 |

### 4.9 Consistency
| # | Sev | Finding | Evidence |
| --- | --- | --- | --- |
| C1 | Medium | The button vocabulary is not designed: `Base`×57, `Primary`×20, `Success`×11 and others; `Text`×65 / `Outlined`×31 / `Filled`×13 used with no rule for primary vs secondary. | grep of `ButtonStyle.*`/`Variant.*` in the admin |
| C2 | Medium | Page header patterns improved (`AdminPageHeader` is used 22 times), but some pages still start straight with a box, and Actions sit in different places (in the header for content, beside Edit/Create for media). | `Folder.razor`, `ContentIndex.razor`, survey §2g |
| C3 | Low | Icons: Material Symbols via Radzen. The weight (300 "muted") and size (20px) vary. | `admin-type.css .zauber-icon-*` |

---

## 5. Target design (summary for Design Manager)
- **Character:** calm, editorial and precise. Neutral surfaces, one confident accent, generous but tight spacing, sentence case, flat
  with subtle elevation only for overlays. Think Umbraco 17, Linear and Vercel dashboards, not Material.
- **Shell:** a 56px neutral-dark header with the logo, section tabs as links with an accent underline, search (Ctrl+K), help and the user.
  A 280–320px tree sidebar on surface-alt with a section title, grouped trees and hover "…"/"+". The body on a light grey page
  background with white cards.
- **Workspace:** a header band (back, icon, large name, views as icon tabs, Actions), the content-type tabs under it, groups or tabs as
  cards, two-column properties, and a full-width sticky footer (breadcrumb · Save and preview · Save · **Save and publish ▾**).
- **Side panels:** one shell, S/M/L/XL widths, stacking with offsets, a header/body/footer layout.
- **Lists:** a shared grid with density, hover, inline row actions, empty and loading states, and bulk selection. Media as a thumbnail grid with drag-drop.
- **Dashboards:** a welcome/getting-started card, stat tiles, "continue where you left off", and recent activity.

---

## 6. Candidate scope in phases (sizes only)

| Phase | Contents | Size |
| --- | --- | --- |
| **0. Baseline and harness** | Playwright (.NET) project with a seeded scratch DB. Screenshots of the ~25 key screens at 1280/1440/1920 and 390 (mobile), light and dark. axe-core scan. Keyboard scripts. Captures "before". | small |
| **1. Foundation tokens and theme** | Decide the base theme (Standard/Software free, or keep Material). `zauber-theme.css`: palette, surfaces, space, radius, elevation, motion and focus tokens mapped onto `--rz-*`. Sentence-case buttons. Button vocabulary (primary, secondary, tertiary, danger; 2 sizes). Font decision. Remove Tailwind from the admin. Extend the guard (no inline `Style=`, no Tailwind spacing). | large |
| **2. Shell and navigation and tree** | New header (link tabs, search/command palette, help, user), landmarks and skip link, sidebar surface and structure, tree restyle and hover/focus node actions, state badges, responsive sidebar. | large |
| **3. Editor workspace** | `AdminPageHeader` v2 workspace band, view tabs, tab › card groups, `EditorRow` responsive, Info view redesign (timeline, general box), full-width footer with Save and preview, Ctrl+S, skeletons, busy/success button states. Same for the content type, media item, user and role editors. A unified side-panel shell. A picked-item card for pickers and blocks. | huge |
| **4. Dashboards, lists, media and empty states** | `AdminEmptyState`, `AdminGrid` defaults, dashboard kit and content/media/settings/users dashboards, media grid view with drag-drop upload and bulk bar, toasts helper. | large |
| **5. Accessibility and polish** | WCAG 2.2 AA sweep (focus not obscured, target size, reflow, contrast table for both themes), reduced motion, dark theme pass, microcopy pass, final visual QA against the mock-ups. | medium |

A data-model change for real **property groups** (tab › group) is a separate decision for Lee (medium). Phase 3 can fake groups visually without it.

---

## 7. Screens that need Design Manager mock-ups (before any build)
1. **Design tokens sheet**: palette (light and dark), type scale, space, radius, elevation, focus, buttons (all variants and sizes), inputs. *(Phase 1 gate)*
2. **Shell**: header + sidebar + tree (hover, selected, unpublished, trashed, context menu open), collapsed and mobile.
3. **Content workspace, Content view**: header band, tabs, cards/groups, property rows, footer with the split-button menu open, validation state.
4. **Content workspace, Info view**: links, history timeline, general box.
5. **Side panel**: stacked (2 deep), e.g. block editor over content, with the footer.
6. **Content type editor**: tabs, property list, reorder mode.
7. **Media folder**: grid view, table view, drag-over upload state, bulk bar.
8. **Section dashboard**: Content (welcome, continue editing, recent) plus one generic dashboard template.
9. **List/collection view** (content children, users list) with empty, loading and populated states.
10. **Empty-state set** (site with no content, empty folder, empty recycle bin, no results).
11. **Settings form page** (Global settings) and the **sign-in page**.
12. **Toasts, confirm dialog, error boundary** states.
Design Manager should start with a reference board of live **Umbraco 17 LTS** screenshots for screens 2–8.

---

## 8. Radzen limits (where Radzen really constrains Umbraco-level polish, and the workaround)

| # | Limit | Impact | Workaround inside Radzen |
| --- | --- | --- | --- |
| L1 | **RadzenTree** has no row-action slot, uses `aria-activedescendant` focus, and loses focus after a redraw (ZA-472, still in 13.4.0). | Hover "…"/"+" and roving focus aren't native. | Put the action buttons in `RadzenTreeLevel.Template` and show them on `:hover`/`:focus-within`. Keep `BaseTree.razor.js` for keys. Raising ZA-472 upstream needs Lee's OK (per the handoff). Last resort: a composed tree (`RadzenStack` + own ARIA tree pattern) using Radzen icons and buttons, but that's a bigger build and a maintenance cost. |
| L2 | **Premium themes** (Material 3, Fluent, Zen) need a Radzen Pro subscription ($699/yr per seat, Nov 2026) and are not in the NuGet package. Shipping their CSS inside an open-source NuGet package is likely a licence problem. | The best-looking stock themes aren't usable for a distributed CMS. | Use a **free** base theme (Standard or Software are flatter than Material) and theme it ourselves through `--rz-*` variables plus a `zauber-theme.css` layer. That's fully achievable and keeps the MIT story. Licence question for Lee if he wants a premium theme. |
| L3 | **Side dialogs**: Radzen's `OpenSideAsync` targets a single side panel. Stacked, offset, infinite-editing panels aren't a first-class feature. | The Umbraco-style stacked sidebars are hard with Radzen alone. | Keep the vendored Blazored.Modal stack for side panels (it already stacks), wrap it in one `AdminSidePanel` shell styled on the same tokens, and use Radzen `DialogService` only for confirms and small dialogs, also restyled. Check `OpenSideAsync` stacking in 13.4 during Phase 3 before deciding. |
| L4 | **Component internals**: Radzen styles come from theme CSS with fairly specific selectors. Some states (text-button box-shadow, notification widths) need `!important` today. Scoped CSS needs `::deep`. | Overrides are fragile across Radzen upgrades. | Prefer the documented `--rz-<component>-*` variables (the tree, tabs, dialog, notification, sidebar, header, button and grid all expose dozens). Put any remaining selector overrides in **one** `zauber-theme.css` with a Radzen version note, and cover them with visual snapshots so an upgrade shows the drift. |
| L5 | **Layout components** (`RadzenHeader`/`Sidebar`/`Body`) render bare `<div>`s with no landmark roles and a fixed responsive breakpoint (768px). | Accessibility and responsive control. | Pass `role`/`aria-label` through `@attributes`. Override widths and `--rz-sidebar-width`. Handle custom breakpoints with `RadzenMediaQuery` or CSS. |
| L6 | **SplitButton / menus**: the popup opens downward by default. A bottom footer needs an upward menu, and there are no group separators. | The Save and publish menu at the bottom of the screen. | Radzen positions popups to fit the viewport. Verify in the browser. If it doesn't fit, use a `RadzenButton` + `ContextMenuService` (already used by `EntityActionsMenu`) with separators as disabled items or `RadzenMenu` dividers. |
| L7 | **DataGrid** is a heavy table. It has no card/grid view or built-in bulk action bar. | Media grid, collections. | Use `RadzenDataList` (or a CSS grid of composed cards) for grid views, and a custom sticky bulk bar driven by the grid's selection. |
| L8 | **Icons**: Radzen ships Material Symbols. Umbraco uses Lucide. | The look of the icon set. | Material Symbols Rounded/Outlined at weight 300–400 with consistent sizes is fine. A different icon set is possible via `RadzenIcon` with a custom font, but it's optional. |

Nothing above stops an Umbraco-level result. Most of the gap is in tokens, the shell and composition, not Radzen.

---

## 9. How the result could be tested locally
- **Harness**: add a `tests/ZauberCMS.Admin.E2E` project using **Microsoft.Playwright** (.NET) and xUnit. It starts the dev site on a **scratch copy** of `app.db`
  (never the working copy) with a seeded admin and fixed sample content and media.
- **Visual snapshots**: Playwright `ToHaveScreenshotAsync` on ~25 screens × {1280, 1440, 1920, 390} × {light, dark}, with masked dynamic
  text (dates, gravatars). The Phase 0 baseline lets Lee compare before and after. Diffs are reviewed per PR.
- **axe**: `Deque.AxeCore.Playwright` on every snapshot screen and on open states (menus, side panels, dialogs). It fails on any WCAG 2.2 AA violation.
- **Keyboard scripts**: Playwright keyboard-only journeys: skip link → section → tree (arrows, Menu key, "…") → edit name → tab switch →
  Ctrl+S → Save and publish menu → side panel open/close (focus return). Assert focus visibility and order.
- **Component tests**: keep the existing `HtmlRenderer` tests. Add **bUnit** for the new shell components (`AdminPageHeader` v2,
  `AdminSidePanel`, `AdminEmptyState`, `AdminGrid`, tree row actions) for parameters, ARIA and states.
- **Guard**: extend `TypographyGuardTests` into a design-system guard: no inline `Style=`, no Tailwind spacing utilities, only the approved
  `ButtonStyle`/`Variant`/`Size` combinations, and `--zauber-*` tokens only.
- **Contrast**: a token contrast table (both themes) generated by a small test that reads computed styles in Playwright.
- **Manual**: Lee and Design Manager walk the mock-up screens on the dev site at 1440 and mobile before sign-off.

---

## 10. Suggested next steps
1. Lee chooses the base theme approach (free theme and our tokens, recommended) and whether real property groups are in scope.
2. Design Manager produces the reference board, then the token sheet and screens 2–4 (§7) for approval.
3. Phase 0 harness and baseline, then Phase 1, built by Lee via Claude Code, with no pushes or merges without Lee's approval.
