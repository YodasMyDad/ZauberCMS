# Admin UI

`/admin` is `InteractiveServer` + Radzen + Blazored.Modal. Code lives in `ZauberCMS.Components/` (paths below are
relative to it unless prefixed). Everything is discovered by interface (see AGENTS.md → Extension points); public
non-abstract types only, keyed by `Type.FullName`. Metadata properties (names, aliases, sort orders) are read from
instances created by `ActivatorUtilities` — `[Inject]` is **not** populated there, so keep metadata as plain values.
Radzen, the modal and the contracts that take their types (`IContentProperty`, `ISectionNavGroupAction`, the
notification, dialog and tree extensions, `ValidateService<T>`, `MediaValidationService`) are in this assembly under
their `ZauberCMS.Core.*` / `Blazored.Modal*` namespaces (`Core/`, `Modal/`; Roadmap D51); their services are
registered by `Startup/AdminUiStartup.cs`. A plugin with admin UI references `ZauberCMS.Components`.

## Page skeleton

```razor
@page "/admin/myfeature"
@layout SectionLayout
@attribute [AuthorizeSection(MySection.SectionAlias)]   @* ZauberCMS.Core.Sections.Authorization; automatic inside each Components/Admin/<Section>/ folder *@

@code {
    [CascadingParameter] public SectionLayout? Layout { get; set; }
    protected override void OnInitialized() => Layout?.SetSection(MySection.SectionAlias); // also sets TreeState.CurrentSection
}
```

- Route under `/admin` — that is what gives InteractiveServer and loads Radzen/admin assets (`ZauberCMS/Components/App.razor`).
  The admin is **not prerendered** (ZA-101): a page initialises once, in the circuit, and `HttpContext` is null in
  it. An admin page is always loaded as a full page: `AdminAccessMiddleware` drops Blazor's `blazor-enhanced-nav`
  response header, so a link from a static page (a site's view, an account page) does not patch the admin into that
  page with its scripts not run (ZA-096). A link of your own into `/admin` can add `data-enhance-nav="false"` to skip
  the browser's fallback warning.
- Inside the admin, links are the router's, but only from its after-render, one round trip after the first render
  drew them. A click in between was an enhanced navigation that ended in a full page load once its fetch came back,
  after any navigation made meanwhile, so the user was sent back to the page they had left (ZA-732). An admin page's
  `<body>` therefore has `data-enhance-nav="false"`, and `admin-navigation.js` holds such a click (a plain left click
  on a link to this site, not to a place on the same page, whose `@onclick` did not prevent it) and makes it through
  the router once `Routes.razor`'s internal `AdminNavigationReady` says the router is ready; the latest click wins.
- Admin scripts are served with fingerprinted names (`@Assets[...]`): Radzen, `block-preview.js`, Sortable.js
  (shipped in the Components package under `wwwroot/lib/sortablejs`, MIT; no CDN), and each editor's `Scripts` and
  `Styles` (a path that is not a static web asset, such as a CDN address, is used as it is).
- `Admin/Layout/SectionLayout.razor`: the header, the sidebar trees (`SectionTrees`), the cascading modal, and the
  single host of Radzen's dialogs, context menus and tooltips (`RadzenComponents`' parts, written out; the context
  menu as `AdminContextMenu`, which ends with its circuit without an error, ZA-782) and of the toasts (`AdminToastHost`, in place of `RadzenNotification`; "Dialogs, confirms, notifications" below). A second one
  doubles every dialog and toast. The shell's look is in
  `zauber-components.css` ("The shell"), as the UI guide §6.9, §7.1 and §10 draw it.
- **The header** (UI redesign R2.1): 56px of the header's ink (in dark the page background with a hairline), the logo
  and the product's name (a link to `/admin`, the user's first section), the sections as links (`SectionLinks`: real
  `<a href>`s through `ToSiteUrl`, `aria-current="page"` and a 3px bar on the current one, so Ctrl+click opens a
  section in a new tab), then the appearance button and the account menu, whose button shows the user's initials.
  The appearance button is an icon button (`IconButton`, `ThemeService.SetTheme`) showing, named and tooltipped by the
  theme it switches to ("Switch to dark theme", "Switch to light theme"; RV-22): a plain choice, as Umbraco's is, not a
  pressed toggle (ZA-730; Radzen's `RadzenAppearanceToggle` was read as "pressed" in dark). At 768px and below the
  header hides it and it is the account menu's first item instead (R2.10), as the layout's own breakpoint says (ZA-735).
  When the sections cannot be read, "The sections could not be shown" shows in their place with **Try again**, which
  reads them again (R2.13).
- **Landmarks and the skip link** (R2.2): the header is the `banner`, the sidebar a `navigation` named "*Section*
  tree" (the section links are a second one, "Sections"), the body the `main` region (`#zauber-main`). "Skip to
  content" is the first Tab stop on every admin page and moves the focus to `main` (`admin-accessibility.js` takes
  its click, so the router does not treat the `#fragment` as a navigation).
- **The sidebar's frame** (R2.3; owner request, Phase 10d): the divider on its edge (`.zauber-sidebar-resizer`,
  `wwwroot/js/admin-sidebar.js`) sets Radzen's `--rz-sidebar-width` on `<html>`, from 240 to 480px (and at most 60% of
  the window; 296px by default), and keeps it per browser in `localStorage` (`zauber.admin.sidebarWidth`). Keyboard:
  focus the divider, arrow keys (Shift for bigger steps), Home, End; Enter or a double-click goes back to 296px.
  **Ctrl+[** anywhere (a control that handles the keys itself, such as a code editor's outdent, keeps them; not while
  a side panel, a dialog or a menu is open, ZA-718), or letting go of the divider near the window's edge, collapses the navigation to a 48px rail whose **Show navigation**
  opens it again; that is kept per browser too (`zauber.admin.sidebarRail`, `data-zauber-sidebar="rail"` on `<html>`,
  set before the first paint). The trees scroll inside `.zauber-sidebar-scroll`.
- **768px and below** (R2.4): the header is the menu button, the logo's star, the section's name and the tools (44px
  targets), and the sidebar is a drawer over the page (`#zauber-drawer`, `min(336px, 88%)` wide, a scrim behind it)
  with the sections as icon-and-label tiles at its top (`SectionLinks Tiles="true"`; each tile shows its section's
  `ISection.Icon`). The menu button, the scrim, Escape and Ctrl+[ close it, and so does going to another page. The
  page under it is `inert` while it is open, and Tab goes round the drawer: on its last stop to its first, Shift+Tab on
  its first to its last (the dialog pattern, ZA-727). Until a page has set its section (`SetSection`), the drawer holds the
  sections only and there is no sidebar beside the page.
- Access: per section and role, see "Access" below. The admin IP allow-list (`GlobalSettings.AllowedAdminIpAddress`)
  is enforced by `AdminAccessMiddleware` for every `/admin` request: 403. Global settings warns while the list as edited
  leaves out the address the admin is using (R7.1, `admin/p22-a`), by the middleware's own check
  (`AdminAccess.IsAllowedAddress`): the admin is not prerendered, so `App` gives `Routes` the request's address
  (`RemoteAddress`, after the forwarded headers) and `Routes` cascades it as `"ZauberRemoteAddress"` to the pages; a
  page of a site's own reads it with `[CascadingParameter(Name = "ZauberRemoteAddress")] string?`.
  The layout is cascaded with `IsFixed="true"`: use it to call `SetSection`, don't read changing state from it.
- An editor page loads its model when its route values change, not on every `OnParametersSetAsync` — parameters
  are set again whenever a parent re-renders, and reloading there drops unsaved edits (see `ContentTypeEditor`).
- Context-menu actions (`ITreeContextMenu`, `ISectionNavGroupAction`) are run by `BaseTree` / `SectionTrees`, which
  log an exception and show a generic error. Still report expected failures yourself (`HandlerResult.Messages`).
- Routes are found because `Routes.razor` passes `ExtensionManager.GetFilteredAssemblies(null)` as additional assemblies.
- Admin URLs live in `ZauberCMS.Core/Urls.cs` (e.g. `Urls.AdminUpdateContent`). Plugins use their own constants.

## Access: sections and roles (Roadmap D38, D66–D71)

Umbraco's user groups, first step: which roles may open each section. Start nodes and per-action permissions
(publish, delete, move) are not part of it; a user who may open a section can do everything its pages offer.

- **Stored on the role.** `Role.ExtendedData["AllowedSections"]`, a list of `ISection.Alias`es, read and written with
  `RoleExtensions.GetAllowedSections()` / `SetAllowedSections()`, saved with the role (`SaveRoleAsync`). No table or
  column. A user opens the sections of all their roles together; `Admin` opens every section, plugins' included,
  without a list. Set on the role's page in Users (the "Sections" box lists every discovered section). The role
  every registration gets (`Zauber:NewUserStartingRole`, default `Member`) opens no section, whatever is stored on
  it, and its page refuses sections (D71).
- **Seeded:** an `Editor` role with Content and Media, once per database (`SeedEditorRole`, marker `GlobalData`
  `ZauberEditorRoleSeeded`), and only when no role of that name exists: a site's own `Editor` (perhaps a front-end
  members' role) is left as it is, and a deleted one does not come back. A plugin section is in no role until an
  administrator ticks it.
- **The decision** is `IBackOfficeAccessService` (`ZauberCMS.Core.Sections.Interfaces`, scoped, replaceable):
  `GetSectionsAsync(user)`, `CanOpenSectionAsync(user, alias)`, `GetSectionForPath(path)`, and the user and role
  rules below. The role → sections list is cached under the `Role` prefix, cleared by every role save and delete
  (with the restricted-media lookup, which compares role names too). For pages and the navigation a user's roles are
  the ones their sign-in carries, as for every other role check: a page request renews them every five minutes, an
  open admin tab at its next full load (a circuit checks the security stamp every ten minutes), so a role renamed or
  taken away reaches an open session then. The checks that could give access (users, roles, sections) read the
  editor's roles as stored, not the sign-in's.
- **Pages.** `[AuthorizeSection("Alias", …)]` (an `[Authorize]` whose policy, `SectionPolicies.ForSections(...)`,
  the ZauberCMS policy provider builds by name: no registration) lets in whoever may open any of the named sections;
  with no alias, anyone who may open at least one (`SectionPolicies.BackOffice`). The pages in each
  `Components/Admin/<Section>/` folder get it from that folder's `_Imports.razor`; the SEO pages carry Settings. A page
  under `/admin` that declares nothing (`[Authorize]`/`[AllowAnonymous]`) is for the users of the section whose
  `IndexUrl` its address is under (longest match, whole segments; `/admin` itself and an address under no section:
  administrators only), in `AdminAccessMiddleware` for requests and `Routes.razor` for navigation in a circuit.
- **Landing and refusal.** A request for `/admin` is redirected by `AdminAccessMiddleware` to the first section the
  user may open (navigating to `/admin` inside a circuit, `Admin/AdminIndex.razor` does the same); signing in
  without a return address sends anyone with a section there, and with one (a page that sent the visitor to sign
  in) back to it when it is on this site (ZA-201). Nobody signed in goes to the login page.
  - **Refused admin or plugin page (R8.6, `j06-b`):** a signed-in user who opens at least one section and is refused
    an `/admin` address (whether a built-in section, a plugin section or an administrators-only page) stays inside the
    admin shell: in a circuit `RedirectNotAuthorized` renders `AdminNoAccess` inside `SectionLayout`, and on an HTTP
    GET request (`ForbidAsync` from `AdminAccessMiddleware` or `[AuthorizeSection]`) the cookie's access-denied event
    redirects to `/admin/noaccess?path=…` (`Urls.AdminNoAccess`). The header shows only the user's allowed sections
    (none current), there is no sidebar, the refused section is named when the address sits under a section the user
    cannot open (otherwise the page wording is shown, RV-520), and the primary button returns to the user's first
    allowed section. A signed-in user with **no** allowed sections, a refused draft preview (`/admin/content/preview/…`),
    and any refused page outside `/admin` still go to `/account/accessdenied` (status 403; links to sign in as someone
    else).
  - **Unknown admin route (R8.6, `j06-a`):** an unmatched route under `/admin` renders `AdminNotFound` inside
    `SectionLayout` (preserving the sidebar of the section whose `IndexUrl` the path is under when the user can open it,
    or hiding the sidebar with a link to the user's first section otherwise, RV-521).
  - **IP allow-list refusal (R8.6, `j07-a`):** when `GlobalSettings.AllowedAdminIpAddress` is set and refuses a GET or
    HEAD request to `/admin`, `AdminAccessMiddleware` re-executes the static SSR `/account/adminaddressrefused` page
    (`Urls.Account.AdminAddressRefused`, inside `IAccountLayout` / `BlankLayout`, outside `/admin` with no circuit) with
    HTTP status 403 and `Cache-Control: no-store`, showing the visitor's remote address (after forwarded
    headers) and a link to the home page; non-GET/HEAD requests keep a bare 403 (RV-523).
- **The preview of a saved draft (R3.12).** `/admin/content/preview/{id}` and its frame `…/page` are Content's pages
  (`Admin/ContentSection/Preview/`, the folder's `[AuthorizeSection]`), but render static, outside the admin's
  interactive mode and error boundary (`App.razor`, `Routes.razor`: `ContentPreview.IsPreviewPath`), as the site's pages
  do. Signed out, the sign-in page comes back to the preview; without Content, `/account/accessdenied`. With Content, a
  page's member roles (Public access) are not asked: they are the live page's check (ZA-963, RV-267). Both are
  `no-store` and `noindex`. A plugin opens a page's preview with `ContentPreview.Url(id)` through
  `NavigationManager.ToSiteUrl`, in the tab `ContentPreview.WindowName(id)` (one per page); nothing else to register.
  What a site's views see in it: [FrontEnd.md](FrontEnd.md) "Preview of a saved draft".
- **Navigation and extensions.** `SectionLinks` shows the user's sections only. A nav item (`ISectionNav`), nav group
  action (`ISectionNavGroupAction`), dashboard (`ISectionDashboard`) or tree context menu (`ITreeContextMenu`) whose
  type carries `[Authorize]`/`[AuthorizeSection]` shows only to users who pass it (a nav group left with no item is
  hidden): a plugin keeps an administrators-only tool in a section other roles open with
  `[Authorize(Roles = Constants.Roles.AdminRoleName)]` on its type.
- **Your account (D72, Umbraco's current-user panel).** The header's account menu (a menu button with the user's
  initials, named by them first, "AA, your account menu", so a voice user can say what they see (WCAG 2.5.3, ZA-717),
  `Admin/Layout/UserProfile.razor`, keyed as the Actions menu is, D283; Radzen's context menu drawn as the
  action menus are, `zauber-action-menu`, under the header with its end under the button's) has "Your account", then
  "Sign out" (R2.10). "Your account" opens `Admin/Layout/CurrentUserPanel.razor` for every back-office user, in the
  one side-panel shell with their name as its
  sub line (the name saved, which the panel sets itself, `BlazoredModalInstance.SetSubtitle`, and follows when it is
  changed: ZA-736): a first card that says who sets the roles and sections (with the way to the user's page in Users),
  then one card per form, each field a row with its label and help in the label column (stacked when the card is under
  700px), the form's button at its end, what it did in a note under its fields (in the form's live region, there from
  the start, so it is read out: ZA-737), and Close in the footer. Its parts are: their name (changed at once, no session ends),
  their email address (a link goes to the new address and the account moves when it is opened; needs the current
  password) and their password (the current one, then the new one twice; the other sessions end and this page
  reloads through the sign-in refresh). Nothing else: roles, sections and profile properties stay on the user's page
  in Users, which the panel links to for users who may open Users (on their own page there the address is
  read-only text, "Change password…" in its Actions opens the panel, and there is no Delete). The panel acts only on the signed-in user, read from their
  sign-in for each change, never from a parameter (D27); a wrong current password counts towards the lockout as at
  sign-in, one link a minute is sent per account, and only the newest link works. The sign-in renewal after a
  password change (`/api/auth/refreshsignin` with the change's ticket) also takes a cookie the five-minute stamp
  check has just refused (ZA-218). The service side is
  `IMembershipService.ChangeUserNameAsync`, `ChangePasswordAsync` and `RequestEmailChangeAsync`; a plugin's own
  account page can call them the same way, for the signed-in user only.
- **Admin language (D180–D185, Umbraco's "UI Culture").** "Your account" also has the user's admin language
  (`Admin/UsersSection/YourAdminLanguage.razor`: saving it, `ChangeAdminLanguageAsync`, reloads the admin in it; Save
  language is off, and its tooltip says why, until another language is picked), and
  so does the user's page in Users, inside its form (`AdminLanguagePicker`: saved with the user, so the D68 check
  before each save covers it; saving your own reloads the admin). The list is "Default (…)", which stores nothing
  and follows `Zauber:AdminDefaultLanguage`, then the languages the admin has text in ("Localisation" below). Saving
  a user's page ends their sessions only when it changes their roles, name or address (the roles through a new
  security stamp, the name and address through `UserManager`, as before; ZA-330), so neither a language nor a
  profile property signs anybody out; the page's save never touches a pending email change (ZA-331). The page writes
  what it shows: a language the user picked in "Your account" after the page was opened is replaced by the page's,
  as their name would be.
- **Endpoints.** Recycled and role-restricted media files are served to whoever may open Media (before D38: Admin
  only). A controller or minimal API the admin calls carries `[AuthorizeSection(...)]` or
  `.RequireAuthorization(SectionPolicies.ForSections(...))`.
- **Administrators only, whoever else may open Settings (D70):** Global Settings (who gets in, uploads, API keys): its
  page and nav item carry `[Authorize(Roles = Admin)]`. The Settings start page shows the dashboards the user may
  open (an `ISectionDashboard` whose `SectionAlias` is the section's in any case, `[Authorize]` passed, as
  `SectionDashboards` shows them); with none, an administrator goes to Global Settings and anyone else is told to
  choose from the navigation (D444). Its API keys show names only (D73): a saved value is never
  sent back to the page, an empty box keeps it, a typed one replaces it; keys set in configuration
  (`Zauber:ApiKeys`, which win) are listed by name.
- **Users and roles without widening access (D68), as Umbraco's user and user-group editors check:** someone who may
  open Users but is not an administrator cannot change, delete, set the password of, or change the roles of an
  administrator, or of a user who opens a section they cannot (that would hand them the section); can give only
  roles they are in (never `Admin`); can open and save only roles they are in (never
  `Admin`) and give a role only sections they can open; can make a new role with those sections, and is put in it
  (as Umbraco puts a group's maker in the group), so they can go on managing and giving it. The pages ask
  `CanEditUserAsync`, `CanSetUserRolesAsync`, `CanEditRoleAsync`, `CanSaveRoleAsync`, `CanDeleteRoleAsync` before
  each change (D27: the services do not check), at the write itself and not only when a panel or confirm opens (the
  Change password panel before the reset, each Delete once confirmed, Update roles once chosen; ZA-1210), and the
  dialogs disable what cannot be given. The `Admin` role
  cannot be renamed or deleted by anyone (`IMembershipService` refuses, as it refuses removing the last
  administrator). No role that pages or media are restricted to can be deleted (it would open them to everyone,
  ZA-202); the role page asks before it deletes.
- **A plugin section:** implement `ISection` (its index page, as below), put its pages under its `IndexUrl`, and
  they are opened to the section's users without an attribute; or put `[AuthorizeSection("MySection")]` on each
  (needed for a page elsewhere, and for a controller). A page meant for administrators only says
  `[Authorize(Roles = Constants.Roles.AdminRoleName)]`. A site that registers its own
  `IAuthorizationPolicyProvider` derives it from `SectionAuthorizationPolicyProvider`, or the section policies are
  not found.

## Building blocks

| Need | Implement | Copy |
| --- | --- | --- |
| Top-level section (header link + index page) | routable page `@implements ISection` (Name, Alias, IndexUrl, SortOrder, and `Icon`, a Material Symbols name for its tile in the drawer at 768px and below; `apps` when not set, and declared on the class that implements `ISection`); roles are given it on the role page, pages under `IndexUrl` follow it ("Access") | `Admin/ContentSection/ContentIndex.razor` |
| Sidebar group | `ISectionNavGroup` (Heading, Alias, SortOrder, SectionAlias) | `ContentNavGroup.cs` (its `Actions` is obsolete and never read: group actions are `ISectionNavGroupAction`s) |
| Sidebar item/tree | component `@implements ISectionNav` (SortOrder, SectionNavGroupAlias, **Dispose**) | `Admin/SettingsSection/Navigation/SettingsTree.razor` |
| Group "…" and "+" action | `ISectionNavGroupAction` (`ContextMenuAction(...)`; call `contextMenuService.Close()` first); its `Group` places it in the menu, and `ContextMenuGroup.Create` puts it on "+" too ("Tree and sidebar menus" below) | `ContextMenus/SectionNavGroups/CreateContentNavMenu.cs` |
| Tree node "…" item (right-click, Menu key) | `ITreeContextMenu` — shown when `Sections` contains the current section or `TreeAlias` matches; gate with `CanShowContextMenu`; `Group` places it (`ContextMenuGroup.Create` also puts it on the node's "+"); also in the item page's "Actions" menu (below) unless `ShowInActionsMenu` is false | `ContextMenus/ContentMenus/CopyContentContextMenu.cs` |
| Dashboard tab | component `@implements ISectionDashboard` (TabName, SortOrder, SectionAlias) | `Admin/Dashboards/LatestUsersDashboard.razor` |

Tree aliases: `Constants.Sections.Trees`. Trees are built on `Trees/BaseTree.razor` / `GenericTree` / `ContentTree` /
`MediaTree`, plus `Shared/TreeButton.razor` for single links — not raw `RadzenTree`.

Tree data (Phase 10, D26): `ContentTree` and `MediaTree` load and refresh themselves (leave `Data` empty) a page of a
node at a time through `IContentService.GetContentTreeLevelAsync` / `IMediaService.GetMediaTreeLevelAsync`, which
also say which items have children; the rest of a node is a `TreeLoadMore` row ("Show 100 more"). The row is a
button (`TreeExtensions.Create…TreeTemplate(this, LoadMoreAsync, L)`: the localiser gives its text,
`L.ShowMoreText(more)`, in the admin's language, ZA-270; a level's `Text` is `TreeExtensions.TreeNodeText(L)`) whose click never selects it, so the selected
node keeps its highlight (ZA-161); a tree still handles the row being selected, which the keyboard can do. `HasChildren` and
`ShouldBeExpanded` are called while rendering: they must read memory (each tree keeps the flags it loaded), never
query.
An item past its level's "Show more" (ZA-417, Roadmap D320–D322): `ContentTree` and `MediaTree` bring each level on
the way to the item they show (their `Value`, which a section tree sets to the page shown; its `Path` gives the levels
above it) to the node in it, as the level opens or at once when it is open: the pages up to the node's when that is
at most ten pages (as "Show more" would load them), else a page of 100 around it (the first page for a node on it)
with a "Show previous" row above (a `TreeLoadMore` with `Previous`, which loads the 100 before; its text is
`L.ShowMoreText(more)` too); then the item is selected and the tree scrolls to it. A navigation since wins over a
reveal still loading. The level query does it: `TargetId` with `Before` and `After` on `ContentTreeLevelParameters` /
`MediaTreeLevelParameters` is the page around an item (Umbraco's tree "siblings"), the result's `Skip` the number
before it; the item's position is read from the level's ids in its own order (all of them on SQL Server and
PostgreSQL, whose readers finish a result closed early). A level is kept while its node is open; closed, it is
dropped and loaded again when opened, and a content or media change (this server's `AppState`) reloads the tree.
Items put before ones Radzen has drawn are drawn again as a new tree, `BaseTree.RebuildAsync()` (the node shown first
before a "Show previous" stays where it was on the screen): Radzen keeps a level's items in the order it first drew
them, which the arrow keys and `aria-posinset` follow; the new tree's arrow keys start at its first node, and after
"Show more" chosen by the keyboard in an opened node the focus is on the removed row (no node shows it) until an arrow
key moves it, the next one down being the first item loaded (ZA-472, Radzen, D341).
A media level (a folder's children, the top level, what is in a binned folder) is in its sort order, then name order
(ZA-597, Roadmap D471; Umbraco's media tree is in sort order): a folder's Sort shows in the Media tree and the media
picker, and in the folder's list in its Tree order (its default is Last updated, newest first since R6.1), and media
never sorted (all 0) are in name order; a new item in a sorted folder goes last. The
folder's Sort panel gets the children in that order. A site lists a folder the same way with
`QueryMediaParameters.OrderBy = GetMediaOrderBy.SortOrder` (Docs/FrontEnd.md).
A root page with pages opens by itself until the editor closes it (ZA-473). `BaseTree.ScrollToItemAsync(id)` scrolls
to a node marked with `TreeExtensions.TreeItemAttribute` (`data-zauber-tree-item`; the content, media and standard
templates mark theirs, a `TreeStub` or `TreeBranch` by its `Id`); a plugin's tree on `ContentTree` or `MediaTree`
that binds `Value` gets all of it, one with its own template marks its nodes.

A plugin's own tree on `BaseTree` pages and follows the item shown the same way with `Trees/TreeLevelPages` (public,
ZP-160, D340), as Umbraco gives package authors its tree data sources with paging. `Rows(level, parentId)` gives a
level's rows (its items, a "Show previous" row before them and a "Show more" row after them when the level has items
there); `LoadPageAsync(rows, row, load)` loads a row's page in its place; `RevealAsync(rows, parentId, targetId,
idOf, load, isCurrent)` brings the level to an item past what it shows (the ten-page rule above;
`LevelsTo(id, parentId, path)` lists the levels on the way to it, for a tree whose nodes open). `LoadPageAsync` and
`RevealAsync` change `rows` in place and say how (`TreeLevelChange`): `Added` needs only a render, `Reordered` needs
`BaseTree.RebuildAsync`. The tree draws each level's list itself (`Data`, a node's `Children.Data`), never a copy, so
a load that ends after another one on the same level is drawn too and `RebuildAsync` draws the level as it is now
(ZA-491). To load a level again, put a new list of new objects in its place (`BaseTree` then draws a new tree,
ZA-318); with the same objects, or the level's list changed in place, call `RebuildAsync` too, so open nodes load
their levels again (ZA-492). A load still running on a list the tree no longer draws is not drawn (check it, as
`ContentTree` does). `load` is the tree's own query and
answers a `TreeLevelRequest`: the whole page `Skip`/`Take` (up to ten pages when a level is brought to an item), or
with `TargetId` just that item, with `Skip` the number before it in the order the pages use (an item not in the
level: no items); `ContentTreeLevelParameters` and `MediaTreeLevelParameters` answer it with `TargetId` and
`Before = After = 0`, a plugin's EF Core query with `TreeLevelTarget.IndexOfAsync(orderedIds, targetId)`
(`ZauberCMS.Core.Shared`, public, ZP-181, D411), which reads the position from the level's own ordered query of ids
as D320 does, so ties and each database's ordering are the pages' own (counting the rows before the item by its keys
is not: each database orders GUIDs, NULLs and text its own way). A section tree follows the page shown with
`TreeAddressFollower` (public, ZP-180, D410; "A section tree follows the page shown" below): its function is given the
address shown (below the path base, unescaped, without its query) on every navigation and after an editor kept one
("Discard unsaved changes?", Keep editing), with whether that is still the latest, which `RevealAsync` takes as `isCurrent`. A plugin's section
tree of products (`ProductTree.razor`), a page of 100 at a time, selecting and scrolling to the product whose page is
open (the `@code` is tested as written, `tests/ZauberCMS.Components.Tests/Shared/ExampleProductTree.cs`):

```razor
@using Microsoft.Extensions.Localization
@using Microsoft.Extensions.Logging
@using ZauberCMS.Components.Trees
@using ZauberCMS.Core.Extensions
@using ZauberCMS.Core.Localization
@using ZauberCMS.Core.Shared
@using ZauberCMS.Core.Shared.Models
@implements IDisposable
@inject IProductTreeService Products
@inject IStringLocalizer<ZauberText> L
@inject NavigationManager NavigationManager
@inject TreeState TreeState
@inject ILogger<ProductTree> Logger

@* No AriaLabel: the tree is named by its nav group's heading *@
<BaseTree @ref="_tree" T="object" Data="@_level" @bind-Value="_value" Change="OnChangeAsync"
          HasChildren="@(_ => false)" ShouldBeExpanded="@(_ => false)"
          Template="@(TreeExtensions.CreateStandardTreeTemplate<object>(this, LoadMoreAsync, L))" />

@code {
    private const string ProductPages = "/admin/products"; // a product's page is /admin/products/{id}

    private BaseTree<object>? _tree;
    private readonly List<object> _level = []; // the level the tree draws, changed in place by TreeLevelPages
    private object? _value;
    private Guid? _shownId; // the product whose page is open
    private Guid? _scrollTo;
    private TreeAddressFollower? _follower;
    private Task _firstPage = Task.CompletedTask;

    protected override async Task OnInitializedAsync()
    {
        // The tree follows the page shown: on every navigation, and after one an editor kept ("Discard unsaved changes?", Keep editing).
        // Made before the first await, so no navigation is missed while the first page loads
        _follower = new TreeAddressFollower(NavigationManager, TreeState, FollowAsync, Logger);
        _firstPage = LoadFirstPageAsync();
        await _firstPage;
    }

    private async Task LoadFirstPageAsync() =>
        _level.AddRange(TreeLevelPages.Rows(await LoadAsync(new TreeLevelRequest(0, TreeLoadMore.PageSize)), parentId: null));

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender && _follower != null)
        {
            await _follower.FollowShownAsync(); // the page open when the tree is first drawn
        }

        if (_scrollTo is { } id && _tree != null)
        {
            _scrollTo = null;
            await _tree.ScrollToItemAsync(id);
        }
    }

    // The product shown is loaded into the level when it is past "Show more", then selected and scrolled to
    private async Task FollowAsync(string path, Func<bool> isCurrent)
    {
        _shownId = TreeAddressFollower.IdAfter(path, ProductPages);
        if (_shownId is not { } id)
        {
            _value = null; // a page with no product: nothing selected
            StateHasChanged();
            return;
        }

        if ((_value as TreeStub)?.Id == id)
        {
            return;
        }

        await _firstPage; // the level's first page is in before the level is brought to the product
        var change = await TreeLevelPages.RevealAsync<TreeStub>(_level, null, id, s => s.Id, LoadAsync, isCurrent);
        if (!isCurrent())
        {
            return; // a navigation since wins
        }

        _value = _level.OfType<TreeStub>().FirstOrDefault(s => s.Id == id);
        _scrollTo = _value != null ? id : null;
        await DrawAsync(change, keepInPlace: null);
    }

    // The keyboard chooses a "Show more" or "Show previous" row by selecting it (Enter): its page is loaded
    private async Task OnChangeAsync()
    {
        if (_value is TreeLoadMore row)
        {
            _value = _level.OfType<TreeStub>().FirstOrDefault(s => s.Id == _shownId);
            await LoadMoreAsync(row);
        }
        else if (_value is TreeStub product && product.Id != _shownId) // the product shown, chosen again: no change
        {
            NavigationManager.NavigateTo(NavigationManager.ToSiteUrl(product.Url!));
        }
    }

    // A row's button, or the row chosen with the keyboard
    private async Task LoadMoreAsync(TreeLoadMore row)
    {
        // After "Show previous" the product that was first stays where it is on the screen
        var first = row.Previous ? _level.OfType<TreeStub>().FirstOrDefault()?.Id : null;
        await DrawAsync(await TreeLevelPages.LoadPageAsync<TreeStub>(_level, row, LoadAsync), first);
    }

    private async Task DrawAsync(TreeLevelChange change, Guid? keepInPlace)
    {
        if (change == TreeLevelChange.Reordered && _tree != null)
        {
            await _tree.RebuildAsync(keepInPlace); // items put before drawn ones: drawn again, in order
        }

        StateHasChanged();
    }

    // The plugin's own query: a page, or where one product is (TargetId: just it, Skip = how many come before it)
    private async Task<TreeLevel<TreeStub>> LoadAsync(TreeLevelRequest request)
    {
        var page = await Products.GetPageAsync(request.Skip, request.Take, request.TargetId);
        return new TreeLevel<TreeStub>
        {
            Items = page.Items.Select(p => new TreeStub
            {
                Id = p.Id, Name = p.Name, Icon = "inventory_2", Url = $"{ProductPages}/{p.Id}"
            }).ToList(),
            Skip = page.Skip,
            TotalItems = page.Total
        };
    }

    public void Dispose() => _follower?.Dispose();
}
```

Its `IProductTreeService` on the plugin's own EF Core `DbContext`, answering `TargetId` with `TreeLevelTarget`
(tested as written on SQLite, SQL Server and PostgreSQL, `tests/ZauberCMS.Core.Tests/Shared/ExampleProductQuery.cs`).
The tree asks again before an answer is in (a follow and "Show more" at once), and a `DbContext` runs one query at a
time, so the service takes a context per call from the `IDbContextFactory<ProductsDbContext>` it is given
(`dbFactory`, registered with `AddDbContextFactory`), never one context for the circuit:

```csharp
public async Task<ProductPage> GetPageAsync(int skip, int take, Guid? targetId)
{
    // A context per call: the tree asks again before an answer is in (its first follow, "Show more" meanwhile)
    await using var db = await dbFactory.CreateDbContextAsync();
    // The tree's order, then the id: an order with no ties, the same for every page and for the position
    var ordered = db.Products.AsNoTracking().Where(p => !p.Archived).OrderBy(p => p.Name).ThenBy(p => p.Id);
    var total = await ordered.CountAsync();
    if (targetId is { } id)
    {
        // Where the product is, read from the level's own ordered query (-1: it is not in the level)
        var index = await TreeLevelTarget.IndexOfAsync(ordered.Select(p => p.Id), id);
        List<Product> found = index < 0
            ? []
            : await ordered.Where(p => p.Id == id).Select(p => new Product(p.Id, p.Name)).ToListAsync();
        return new ProductPage(found, Math.Max(index, 0), total);
    }

    var items = await ordered.Skip(skip).Take(take).Select(p => new Product(p.Id, p.Name)).ToListAsync();
    return new ProductPage(items, skip, total);
}
```

A tree whose nodes open keeps a list of rows per open node (`args.Children.Data` in its `Expand`), brings each level
of the item's `LevelsTo` to its node, and drops a level when its node closes, as `ContentTree` does.
`ContentTypeTree` loads the whole type tree once (`OnlyElementTypes` / `OnlyCompositions` pick the kind). Tree nodes
carry no property values: a context menu that needs them loads the item by id. A level that mixes item types sets
`Text = TreeExtensions.TreeNodeText(L)`, not `TextProperty` (Radzen reads it as the first item's type).

Recycle bins (UI redesign R3.22, RV-200–RV-207): each is a page, `/admin/content/recyclebin` and
`/admin/media/recyclebin` (`Urls.AdminContentRecycleBin`, `AdminMediaRecycleBin`; `Admin/Shared/RecycleBinList`), in its
section's folder so the section's access applies (D66; recycled media is served only to users who may open Media),
opened from the link at the foot of the Content and Media sidebars (`Admin/Layout/RecycleBinLink`): its count is what
is at the top of the bin (`TreeLevel.TotalItems` with `InRecycleBin = true`, `Take = 1`; no badge when empty), kept up
to date on `AppState`'s content and media changes, and it is the current page on the bin's page and on a binned item's.
The page lists the top of the bin through the same tree-level methods (ZA-156), most recently binned first, 50 a page
with Radzen's pager, Name and Last updated, no sorting; an item with others below it opens them in its row (each level
loaded whole); at 768px and below the rows are a list. Its header has the title only, Empty recycle bin (a light red
button) while the bin has items, and an "Actions" menu only when an item is for the bin's top level. Empty recycle bin
is busy ("Emptying…", `aria-busy`) from the confirm's yes until the deletes end, and a press meanwhile does nothing;
when the bin is then empty the button goes, and the focus it had goes to the bin's region (ZA-966, RV-271). A page
turn keeps the rows and the pager drawn while it loads (ZA-964). A row opened while the bin loads again (a change
elsewhere) stays open (ZA-991). An empty bin is the empty state with its help line. `RecycleBinTree` and `MediaRecycleBinTree` are obsolete and no longer in the
sidebar (they are not `ISectionNav` any more).
Restore of an item whose parent is still in the bin, or gone, asks where to put it (ZP-262, Roadmap D470; Umbraco's
Restore offers another location): a side panel, `Admin/Shared/Dialogs/RestoreToPlace` (public, `p08-b`), says where it
was and offers the live tree (the pages, or the media folders) in a box with the top level (not for a page whose type
is not allowed at the root, as Move refuses it); for a page (`RestoreToPlace.Page`) the pages that can't take it are
greyed out, with one line under where it was that says why, by the Copy and Move picker's rule (`ContentPlaces.CanTake`,
`ContentTree.Selectable`; ZA-916, RV-245). It says the choice in a polite status and restores only once one is made; the item comes back there with what went to the bin with it, each with its new path. The bin's Restore and the
item page's do the same (`RecycleBinRestore`, internal); without a place the service still refuses ("Restore the parent
… first"), and a media place must be a live folder, not the item or one below it. Delete removes the item and
everything below it, after our confirm ("Delete '{0}'?", what goes, a red Delete; C15); Empty recycle bin asks
"Empty recycle bin?" (`RecycleBinEmpty`, internal, for the button and the root's tree items alike).
**A plugin's items in a bin** are tree context menus for the bin's tree alias, as before: each row's "…" on the bin
page is the `ITreeContextMenu` items that list `Constants.Sections.Trees.RecycleBinTree` (or `MediaRecycleBinTree`),
never a section's (`Sections = [MediaSection]` items, such as Delete or Move, never act on a binned item), given the
item as the bin's tree gave it: in the content bin a `TreeBranch` (its `Id` the page's) at any depth, in the media bin
the `Media`; a binned item's page has the same items in its Actions. An item for the bin's top-level node (`args.Value`
a `TreeStub` with `Constants.Guids.RecycleBinRootId` or `MediaRecycleBinRootId`) shows in the bin page header's
"Actions" menu, which shows only when there is one; the built-in Empty recycle bin items opt out of it
(`ShowInActionsMenu => false`), since the page has the button. The built-in actions are in
`ContextMenus/MediaRecycleBinMenus/` and `ContextMenus/RecycleBinMenus/`. An item in either bin opens (its name on
the bin page) its page, read-only with Restore ("An item in the recycle bin, an item not stored" below, D421).

**The Actions menu on a page (Roadmap D220–D224, Umbraco's workspace "Actions").** The content page (the editor and
the list view) and the media pages (an item and a folder) have an "Actions" button in their header,
`Admin/Shared/EntityActionsMenu.razor`, with the same `ITreeContextMenu` items as the item's tree, from the same
place (`ContextMenus/TreeContextMenuSource`, which `BaseTree` uses too): the discovered items the user may use (an
item whose type carries `[Authorize]` only for those who pass it, D67), the section's items then those listing the
tree (`ContentTree`, `MediaTree`), in their parts (`Group`), each part in its `SortOrder`, `CanShowContextMenu` asked for the item, the action run
with the same error handling (logged, "Action failed" shown). A plugin's item is in both places with nothing
registered. An item that only makes sense in the tree sets `public bool ShowInActionsMenu => false;` (a default
interface member, true: the built-in Refresh items are the only ones that set it), on the class that lists
`ITreeContextMenu`: C# maps a default member there, so items sharing a base class put
`public virtual bool ShowInActionsMenu => true;` on the base and override it. An item whose constructor or
`[Authorize]` check throws is left out of the trees and the menus and logged once (ZA-374). The item the actions get
(`args.Value`) is the stored one, read when the menu opens, as the tree gives it: a live `Content` or `Media`; a page
in the content recycle bin (opened from the bin's page) as the bin's `TreeBranch`, with the bin's items only
(Restore, Delete), as the bin's tree has them; never the page's unsaved copy, so an action changes what is stored.
`args.ClientX`/`ClientY` are where the menu opens. After an action the page shows what is stored: the content
editor reloads on the change (its breadcrumb shows a page's new place after a Move), the list view reloads its
list when its page or a child changes, and a content or media page whose item went to the recycle bin or was
deleted, from its Actions or the tree, goes to its parent's page while the parent is live, else to the section
(`EntityPages`); a content page another user's delete took away says so (ZA-375). A permanent delete no longer
reloads the admin (ZA-373). Not offered: in a side panel (a block, the list view's "Edit"),
and on a page for an item not saved yet. A plugin page for its own item adds
`<EntityActionsMenu Item="@item" TreeAlias="MyTree" Section="MySection"/>` (the item as its tree gives it; the
section defaults to the current one) and gets the same menu; a page that edits its item passes
`LoadItem="@LoadStoredAsync"` instead (a `Func<Task<object?>>` that reads the stored item, as its tree gives it, each
time the menu opens; null when it is gone), so an action never saves the page's unsaved copy.

The content type page (a content type, element type, composition or folder), the role page and the user page have it
too (Roadmap D441, ZP-230), at the end of their header's tools, from their tree's items: the content type page's item
is the stored `ContentType` with its tree (`StructureContentTypeTree`, `StructureElementTypeTree` or
`StructureCompositionsTree`) and the Structure section (Create and Create Folder on a folder, Copy, Move, Export); the role
page's the role's node under Roles (a `TreeBranch` with `BranchType` `Role`, `UsersSectionTree.RoleNode`); the user
page's the stored `User` (the Users tree has no node for a user, R2.14), both with `UsersTree` and the Users section. A page
whose tree has no item for it shows no button (a plugin's tree with none). Delete is a tree action of the Structure and
Users trees (ZP-280, Roadmap D473; Umbraco's entity actions include Delete for document types, user groups and users),
so it is in the trees' menus and these pages' Actions, and the pages have no Delete button of their own:
`DeleteContentTypeContextMenu` (`ContextMenus/Structure`: a type, element type, composition or folder; Structure access
asked first), `DeleteRoleContextMenu` and `DeleteUserContextMenu` (`ContextMenus/UsersMenus`: a role's node under
Roles, never Admin and only on a role the signed-in user may delete, `CanGiveRole` from their sign-in, then
`CanDeleteRoleAsync`; the `User` the user page gives, after `CanEditUserAsync`, D68). Each asks the access service
again once the answer is yes (ZA-1210, RV-410) and asks first, naming the item, and shows the service's reason when it refuses (a role pages are restricted to, your own
account, the last administrator). A type's delete says what holds it back before it asks (below, "Structure: delete,
move, export and import"). A page whose item is deleted, from its Actions,
the tree or by someone else, leaves without asking, as D223's content pages do: the content type page for its folder
while that is there, else Structure; the role and user pages for Users; someone else's delete is said ("{name} was
deleted by {user}"). The content type page's Save keeps the parent the type is stored under, so a Move from the
menu or the tree is not undone by the page (ZA-590).

**The content type workspace (UI redesign R5.1; UI-UX guide §6.14, §7.10; mock-ups `types/t01-a`, `t20-a`, `t20-b`,
`t07-a`).** A content type, element type, composition or folder opens in the content page's workspace
(`Admin/StructureSection/ContentTypeEditor.razor`): the header band (`.zauber-ws-head`) holds Back (to the type's
folder, else the Structure section's start, RV-310), the icon tile (a button that opens the icon picker; a folder's is
its folder icon), the name in `type-display` with the alias and the description on a second line (`.zauber-ws-sub`,
`.zauber-ws-meta`), the views as a select bar (Design, Structure, Templates and Settings; an element type and a
composition Design and Settings, a folder none) and, once the type is saved, its Actions. Design's tabs sit in the band
with Add tab, Edit tab, Reorder and Add property at the row's end (`.zauber-ws-tools`); each tab is a card on the canvas.
The other views are cards too, Settings ending with Details: "Created" (the date) and "Last updated" (when, and by
whom). The footer is the breadcrumb (Structure, the tree's caption as text, the folders, the name as typed), Ctrl S and
Save. The whole workspace is the type's form (`EditForm class="zauber-ws"`), so Enter in the name box saves. **The
alias** follows the name while the type is new (as it is typed) and is locked once saved: the lock button ("Unlock
alias") turns it into a mono box, focused with its text selected; leaving the box or the open lock ("Lock alias")
locks it again (a save with it unlocked does too): an emptied alias is made from the name, one left as it was is kept,
and a typed one loses spaces and characters an alias can't have, its case kept, as Change alias does; unlocking a new
type's alias stops the following (RV-38, RV-311, ZA-1061, ZA-1062). The lock is one button across both states, so it
keeps the focus. A changed alias is carried to the type's pages by the save (RB.8). An
alias made from a name is camel case (`SlugHelper` with `UseCamelCase`: "Social sharing" is `socialSharing`, ZA-1060).

**The type's Design view (R5.2; mock-ups `types/t01-a`, `t04-a`…`t04-d`, `t20-c`, `t21-a`, `t33-a`, `t33-b`, `t39-a`).**
Each tab is a card; each property is `Admin/Shared/PropertyEditor.razor` on the shared property row with the type
editor's actions column (`.zauber-prop.has-actions.zauber-type-prop`): its name edited inline, its alias under it (a
button that opens Change alias), its description; the editor's chip (icon, sentence-case name, full alias); Value
required, Full width and Validation; then Move up and Move down (off on the tab's first and last row, RV-312), Settings
(left out, its slot kept, when the editor's `SettingsComponent` is null), Change tab (left out, its slot kept, while
the type shows one tab: `PropertyEditor.CanChangeTab`, RV-452) and Delete. A composition's row on a type's page is read
only, with "From {composition}" in place of the actions. A new property's alias follows its name until the type is saved
with it (`AliasFollowsName`), and Change alias stops the following. Change alias refuses an alias that cleans to nothing,
under its box, and the type's validator a named property with no alias (`content_propertyAliasRequired`); a row with no
alias shows "Change alias" to give it one (ZA-1289). One removal at a time: a second Delete while a confirm is on its
way does nothing (ZA-1295). The focus stays with the keyboard: Reorder and Done reordering are one button; Move to
another tab shows the tab the row went to and gives the focus back to its Change tab; after a tab's delete the focus
goes to the tab now shown, else Add tab; Enter in the unlocked alias box saves with the focus on the lock (ZA-1290–ZA-1293). **Deletes ask first**, in
red: a property, with what saving deletes (RB.5's dry run, `SaveContentTypeParameters.ImpactOnly`, run on the stored
type without it: values and the pages they are on, the blocks they held; RV-313); a tab, from the empty tab's "Delete
this tab" or the Edit tab panel's Delete tab (at the footer's start, `AdminFooterActions.StartContent`; not on a
composition's tab), which deletes its own properties with it after the counted confirm. Add tab and Edit tab are
property rows in a card ("Add tab", "Save"); Change tab opens "Move to another tab" (every tab the type shows, its own
listed but not chosen; Move).

**The type page's validation (R5.19; mock-ups `types/t35-a`, `t35-b`, `t35-d`).** A refused save shows the form's summary
("N fields need correcting before this can be saved."), the message under the field it is about (a property's name,
the type's name for its alias), the tab with the field shown and every tab counting its fields in error, and the focus
on the first. The service names the alias: two of the type's own properties (`content_propertyAliasUsedTwice`), its own
against a composition's (`content_propertyAliasUsedByComposition`, under its own), two compositions' (on the type, in
the "Not saved" toast; on the composition's own page, under its property), another type's alias
(`content_contentTypeAliasExists`, under the name).

**Removal warnings (R5.17; mock-ups `types/t39-b`, `t39-d`, `t34-a`).** Unticking a composition the type was saved
with asks first (its properties named, RB.5's count, "The {composition} composition itself stays."; Cancel ticks it
again); one ticked since the last save goes without asking. Is element type is a value to read with why while the
stored type has pages (an element type: blocks), from RB.7's usage read when Settings is first shown; the service
refuses the flip too (`content_elementTypeChangeInUse`, in the "Not saved" toast), as Umbraco's does.

**The Structure and Settings views, a composition's Used by (R5.6, R5.12; mock-ups `types/t05`, `t07-a`, `t07-b`,
`t08-a`, `t08-b`; RV-400, RV-401, RV-403, RV-404).** Structure is one card: Allowed at root, Allowed child content
types as the chips drop-down (`.zauber-chips`; none chosen means any type, `ContentType.AllowsChildContentType`) and
Enable list view; each type switch (Is element type too) says On or Off beside it. In Settings' Compositions list a
composition not chosen whose property alias the type or a chosen composition already has is off, with why under its
name and in the option's name (the save refuses the clash as well, RB.3). A composition's page counts the types that
use it in its header ("Used by N content types", a button to the list) and lists them in Settings under Details
(`QueryContentTypesParameters.UsingCompositionId` with `IncludeUsage`: each type a link, its pages under it; an element
type, the pages its blocks are on), read again when another type is saved; its Design view says changes reach those
types. A type page open when a composition it uses is saved (`AppState.OnContentTypeChanged`) takes that composition's
properties and tabs as saved, keeping its own unsaved edits (COMP-12).

**Create, copy and folders (R5.7; mock-ups `types/t30-a`…`t30-f`; RV-402).** A new content type, element type or
composition opens with one "Content" tab, so Add property works at once. Copy… opens an unsaved copy, "Copy of {name}",
its alias made from that name and following it until the first save; when that alias is taken, "Copy of {name} (2)",
"(3)"… (`structure_copyOfNumbered`, RV-451). Create folder… (a folder's "…", each caption's
"…" and "+") opens `Dialogs/CreateTypeFolderPanel` through `StructurePanels.CreateFolder`: one Name row, the folder made
in that tree (its alias from the name, a number added when another type has it), the trees reloaded with its parent
opened; the `Urls.AdminStructureCreateFolder*` addresses still open the folder page, which shows Details only.

**Structure: delete, move, export and import (UI redesign R5.13, R5.16, R5.18; mock-ups `types/t11-*`, `t31-a`,
`t32-*`, `t36-*`; RV-370–RV-375).** `DeleteContentTypeContextMenu` reads what holds an item back before it asks: a
content type's pages (`QueryContentTypesParameters.IncludeUsage`: its pages, those in the recycle bin counted), an
element type's pages that hold its blocks (`ContentTypeUsage.BlockPages`, each once with its address and how it holds
them: live, draft only, recycle bin), a composition's types (`UsingCompositionId`), a folder's contents (any kind). Any
of those is said in the admin's confirm as a short alert (`AdminConfirmOptions.Alert`: Close only, the primary role
and focused, `Danger` and `RunAsync` not read on it, ZA-1219; body
`ContentTypeDeleteRefusal`, each type or page a link); only an item nothing holds back gets the red confirm. The
service refuses the same deletes as the safety net, a composition's naming its types. `MoveContentType` (the Move
panel) lists "The top level" and then the folders of the item's own tree only (`ContentTypeTree.FoldersOnly`), a
folder's own subtree greyed out (`ContentTypeTree.Selectable`), and saves the move itself when Move is pressed.
`ExportContentTypeContextMenu` (every type, not a folder) downloads `{alias}.json`, the type without its pages
(`ExportContentTypeAsync`), through `wwwroot/js/admin-download.js`, with no dialog or toast; it checks Structure access
first. Move and Create folder… check it before their panels open, and the Move, Create folder and Import panels again
right before they save (a role may lose Structure while a panel is open; ZA-1281), each refusal the "Action failed"
toast. Import… is an `ISectionNavGroupAction` on each Structure caption (`ImportTypeNavMenu`: General part, so not on
"+") that opens `ImportContentType`: a drop zone over an `InputFile` (`.json`), the file read as it is chosen
(`ContentTypePackage.Read`) and shown as a card, Import unavailable until then; a type the site has is refused in the
panel with a link to it (the service's `content_importAliasExists`), warnings keep the panel open with Close, and with
none it closes with a toast. The panel imports the type alone: a file's pages are never imported from Structure (it
leaves `ImportContentTypeParameters.IncludeContent` off), and its report says how many were left out (ZA-1280, RV-450).
An element type's refusal badges a page whose saved values hold the blocks and that is not published "Not published"
(`ContentTypeUsageState.NotPublished`, RV-454). A plugin adds its own import or export the same way: an `ITreeContextMenu` on the
Structure trees or an `ISectionNavGroupAction` on a caption.

**A tab shared with a composition (Roadmap D275, D300, D350).** A content type's tab and a composition's tab of the same
name are one tab on the content type page and the content page, and both order its properties the same way
(`Admin/Shared/TabPropertyOrder`, internal): by sort order; at an equal one the type's own first, then the
compositions' in the order the type lists them (`CompositionIds`), each in its own list's order. Up/Down on the type's
own property moves it past the composition's too, giving only the type's own properties new sort orders (the
composition's are the composition's, changed on its own page); a move past two of the composition's that share a
sort order passes both. A move writes only the numbers it has to, as Umbraco's sorter (D350): the moved row its previous
neighbour's sort order + 1 (0 when first), each of the type's own after it that then ties with it or falls below it
one more, until a gap; where they reach the composition's next number they share it and the type's own list orders
them. Opening a type and deleting a property number nothing, so a composition's own page keeps the gaps the types'
properties sit in. A move undone is no change: the page remembers its own rows' numbers and list places with what it
loaded or saved, and the rows the moves have written since with the number each had before them
(`Admin/Shared/RememberedSortOrders`, internal); a move that puts a tab's rows, or the tabs, back in the order they had
before the moves gives those numbers back, and one that puts them back in the order they were loaded in the loaded
ones. A number set by hand (Reorder's box, the design view's on a composition's page, Edit Tab) counts as the row's
own, and a row no move wrote keeps its number.
A new property, and one moved to another tab, goes at the end of the tab, and a new tab after every tab shown, the
compositions' too (`TabPropertyOrder.NextTabSortOrder`, ZA-484). The tab of the type's own that its save makes for a
property on a composition's tab (D275) stays where that tab was shown (`ContentTypeTabs.KeepPlaces`, ZA-481). A
composition's rows are read-only on a type's page (ZA-451): the type's save writes only its own properties.

**Reorder (Roadmap D330, D331; Umbraco's "Reorder").** On the content type's Design view, Reorder (not on a folder)
shows every property tab (the settings views are left out) with its properties in one list, and hides Add property,
Add tab and Edit tab; "Done reordering" shows the tabs again. The type's own tab or property is moved by dragging its handle (in its own
list: a property on its tab, a tab among the tabs; Change tab moves a property to another tab), by its Up and Down
(the focus stays on the control, and a polite status region says the new place), or by typing its sort order
(Umbraco's box: the sort order itself, the row going where the number puts it; only that row is written). A composition's tabs and properties
are shown where they sit, with a lock, "From {composition}" and their sort order, and are never written from the
type. Every move goes through `TabPropertyOrder` (D300): the tabs are ordered as a tab's properties are (by sort
order; at an equal one the type's own first, then the compositions' in the type's order; `TabPropertyOrder.MergedTabs`,
which the content page uses too), so the content page shows what Reorder showed. Above the tabs the type's
compositions are listed in the order the type lists them (`CompositionIds`), which decides a tie between two of
theirs, with Up, Down and a handle to change it (Umbraco has no such order, D331). The compositions box keeps that
order, a newly chosen one last, and a composition chosen or taken off there shows or takes away its tabs and
properties at once (ZA-480); the type's own property on a removed one's tab keeps that tab, made the type's own.
Enter in a sort order box moves the row and does not save the type, from the first render (`admin-accessibility.js`,
ZA-747). Every move is an unsaved change ("Unsaved changes" below); a refused save whose message
is about a property goes back to the tabs, where the message is under it. Since R5.3 (mock-ups `screens-05-12/s06-b`, `types/t38-a`) the hint is an info notice and the view is two cards, the
compositions (no number boxes) and the tabs with their properties, each row with its icon (the composition's, `tab`,
the editor's), its name and alias; Up is off on a list's first row and Down on its last (RV-312), and the tab row holds
only "Done reordering". The view is
`Admin/StructureSection/ContentTypeReorder.razor` (the page's own: the drag is SortableJS through
`ContentTypeReorder.razor.js`, which puts the row back and lets the rule place it).

## Tree and sidebar menus, row actions and tree states (UI redesign P2: R2.5–R2.8, R2.14, R2.15)

The sidebar works as Umbraco's tree does (Docs/ui-ux/UI-UX-GUIDE.md §6.3, §6.9, §7.2; mock-ups `shell/b03-a`,
`b05-a`…`b07-a`, `02b-tree-states`).

**Row actions.** A node with items has a **"…"** (every item it has, `ITreeContextMenu`) and, when one of them is a
Create item, a **"+"**. `BaseTree` adds them after the node's template, on every level (`TreeNodeActions`): 24px icon
buttons shown on hover and keyboard focus, always on touch, out of the Tab order (Shift+F10 or the Menu key opens the
"…" menu); at 768px and below the rows are 44px, "…" always shows and "+" folds into it. "+" runs the node's one Create item at once, or opens a menu of them
when there are several. A node with no item has no "…", and the Menu key opens nothing on it. A tree with
`DisableContextMenu` (a picker) or its own `ItemContextMenu` callback has no row actions.

**The menu.** Its title row is the item's name; the items come in four parts, `ContextMenuGroup`, with a separator
between parts: `Create` (also what "+" runs), `Organise` (copy, move, sort, export), `General` (the rest: publish,
access, culture, checks, refresh, import) and `Destructive` (last, in the danger colour). Within a part items go by
`SortOrder`. An item names its part with a default interface member, declared on the class:
`public ContextMenuGroup Group => ContextMenuGroup.Create;` on an `ITreeContextMenu` or an `ISectionNavGroupAction`.
An item that names none is `General`, so a site's existing items show as they did, before the destructive ones. Text
of an item that asks for more ends in "…" ("Copy…", "Create folder…"); one that acts at once does not ("Refresh",
"Publish"). The menus are Radzen's (`ContextMenuService` with `ContextMenus/ActionMenu`), so the arrow keys, Enter and
Escape are Radzen's; while a menu is open its "…" or "+" stays pressed (`.is-open`, `aria-expanded`).

**Nav groups.** A section with **one** nav group (Content, Media, Users) has that group's actions
(`ISectionNavGroupAction`) as "…" and "+" on its **header**, the section's name at the top of the sidebar
(`SectionSidebarHead`); a section with **several** (Structure, Settings) has each group's on its **caption**
(`.zauber-group-head`, `SectionNavGroupActions`), as each Umbraco tree root carries its own. A lone group's caption is
read by screen readers only when it repeats the section's name (Content, Media); the Users group is captioned Roles. A
plugin adds an action to a group by its `SectionNavGroupAlias`; a plugin that adds a second group to Content or Media
moves the actions from the header to the captions. The groups counted are those shown: a group with no nav item the
user may use (`[Authorize]` on each) is not shown, by the header nor the captions (`SectionNavigation`, read once for
the layout, ZA-723).

**The built-in items** (R2.6, R2.7, R2.15): Content: Create…, Copy…, Move…, Sort children…, Publish (a page not
published as stored: never published, or with a saved draft), Unpublish (a published page), Public access…, Culture
and hostnames…, SEO checker, Refresh (root pages), Move to recycle bin. Media folder: Create folder…, Upload media…,
Move…, Sort children…, Refresh, Move to recycle bin; a file: Move…, Move to recycle bin. Structure: a type: Copy…,
Move…, Export, Delete; a folder: Create (kind)…, Create folder…, Move…, Delete. Settings: the Languages node Create… and the
Dictionary node Create dictionary item… (each opens its page with the Create panel open, `?create=true`, so the page's
list shows the new item); the other Settings nodes have none. Users: a role, Delete (none on Admin). Headers and
captions: Content Create content… and Sort content…; Media Create folder… and Create media…; Users Create role…;
Structure's captions Create (kind)…, Create folder… and, after a separator, Import… (not on "+"); Settings › Languages Create language… and Create dictionary
item…. The tree's **Publish** and **Unpublish** (`ContextMenus/ContentMenus/PublishContentContextMenu.cs`) act on the
page as it is stored, and check first that the user may open Content (`IBackOfficeAccessService`; services do no
authorisation, D27). Publish takes the editor's path: it loads the page with its saved draft's values over it, runs the
editor's validators (`ValidateService<Content>`) and saves it with `SaveContentAsync` with `ValidateBlocks = true`
(its blocks' drafts go with it, every block the page reaches is validated — a problem refuses Publish with "Blocks on
this page have problems. Open the page to fix them.", `content_blockProblemsOnPage`, R4.18 — and on success the save
writes the audit row and the version). Unpublish, the tree's and the editor's ▾ alike, is
`IContentPublishingService.UnpublishContentAsync` (ZA-902, RV-235, as Umbraco's): only the stored page's published state
changes, with no field validation, so a page with an empty required field can be taken off; a saved draft stays a draft,
and the audit row ("… Unpublished …") is written in the same change. The pages under it stay published but are not
served until it is published again (ZA-960, [FrontEnd.md](FrontEnd.md) "Request flow"). Both raise
`AppState.NotifyContentSaved`, so the trees and an open editor reload.

**Tree states** (R2.5, R2.8). A page not published as stored (never published, or a saved draft over it) has its name
in italics in the secondary text colour, said as ", draft" or ", published, with changes"; a page with public access
set has a lock at its row's end (", protected"); the page open in the content editor with changes not saved has an
amber dot (", unsaved changes"; `UnsavedContentState`, which the editor of a page, not a block's panel, sets after
each render from `ContentChangeTracker`). Every name is cut with an ellipsis and has its whole text as its tooltip
(`title`). A level that loads for longer than 300ms shows three skeleton rows under its node, kept 300ms once shown,
with the tree `aria-busy`. "Show N more" is text only, lined up with the names, and wraps. A section tree that loads
its own top level and finds nothing shows the compact empty state in its place (`TreeEmptyState`, given as
`EmptyContent` to `ContentTree`, `MediaTree` and `ContentTypeTree`): a title, one line of help, and a button for the
Create actions of the tree's nav group (its `GroupAlias`), found as the header's or caption's "+" finds them, a site's
own included, and doing what that "+" does: the one runs at once, several are a menu of them (ZA-724); none when the
user may use none. A `TreeButton` link (Global settings)
to the page shown is marked as the current page (`aria-current="page"`) with the selected row's look.

**Users** (R2.14). The Users section's one tree is its roles, captioned Roles: a role's node (a `TreeBranch` with
`BranchType` `Role`, `UsersSectionTree.RoleNode`) opens its users list, shows the role's own icon (`Role.Icon`;
`shield_person` when it has none) and is selected on that list and on the role's page; a user's page selects none.
There are no user nodes. The installer gives the Admin role `admin_panel_settings` and the standard Member role
`badge` (the seeded Editor role has `edit_note`); roles made before have no icon until one is chosen on the role page.

**A role's users list** (`UsersList.razor`, R7.6, I02; the list view's pattern, as `ContentListView`): the band has
the role's icon, its name as the h1 and "Role · {n} users" (the role's count, not the filter's), Edit role (only for a
role the signed-in user may change, `CanEditRoleAsync`, RV-350) and the role's Actions (the Users tree's items for the
role node, so a plugin's item for a role shows there too; the Admin role has none, and Delete shows only on a role the
user may delete, RV-411, so a role they are not in has no button). A role read for an address no longer shown (two
roles chosen quickly in the tree, which reuses the page) is dropped (ZA-1211). One filter box over
username and email (`QueryUsersParameters.SearchTerm`, which matches either, case-insensitive on every provider),
no column filters or sorting; the users newest updated first, 50 a page on the server (`PageIndex`, no cap), with
the pager; at 768px and below the stacked list with "Show 50 more". A role nobody has says so with no action
(RV-351); a role that isn't there shows "Role not found" in place with Go to Users.

**A user's page** (`UserEditor.razor`, R7.7, I03; the one editor surface, guide §6.14): the form is the workspace
(`<EditForm class="zauber-ws">`), so Enter in the name box and Ctrl S save. The band: Back to Users, the person tile,
the name box with "Last updated …" under it, Update roles (its own panel, which saves the page and the roles at once,
then shows the stored user with the new roles' tabs) and the user's Actions: the Users tree's items for the stored
`User`, which are `ChangePasswordContextMenu` ("Change password…": for the signed-in user it opens Your account,
else the Change password panel after `CanEditUserAsync`, which the panel asks again before it sets the password,
ZA-1210) and `DeleteUserContextMenu` (never on your own account),
and any plugin's. The page Actions menu is drawn as a tree's menu (`ActionMenu`: the item's name as its title row,
the parts, the destructive item last in red; RV-353). When the user's roles have tabs they sit in the band,
"Account" first, then each role's tabs, by role name and then by the role's tab order (ZA-1120); without them there
is no tab row. The Account card holds the email address (your own as read-only text, D72) and the admin language,
which shows only when the user's roles open a section (`IBackOfficeAccessService.GetSectionsAsync` asked with the
stored roles, so a site's own access service counts; a member never sees the admin). The footer: Users / name, the
Ctrl S hint and Save. A user who isn't there, and one the signed-in user may not change (D68), are said in place
(`AdminPageState`) with Go to Users, not a toast and a redirect.

**A role's page** (`RoleEditor.razor`, R7.8, I04; the one editor surface): the form is the workspace. The band: Back to
Users, the role's icon as a button that chooses another (`shield_person` until one is chosen), the name box (the
Admin role's is read-only, its tooltip saying why; a new role's takes the focus) and the role's Actions (the Users
tree's items for its node; Admin has none, so no Actions slot). The tabs in the band: Sections first, then the role's
own tabs (`RoleEditor.OwnTabs`: not the hidden system tab every role has, ZA-1123); at the right of the tab row Add
tab, and Edit tab and Add property while a role tab is shown; while the role has no tab of its own, "Add a tab first,
then add properties to it." in Add property's place. Sections is one row: the label with its help, then a checkbox per
discovered `ISection` by its name, the ones the editor can't open disabled with "You can only give sections you can
open yourself." (D68); the Admin role says it opens every section, the starting role that it opens none (D71). A role
tab's card holds its properties (`PropertyEditor`); an empty one says so with Add property and Delete this tab. A
role that isn't there, and one the editor may not change (D68), are said in place with Go to Users.

## Errors in the admin (D32)

One exception in an editor, dashboard or plugin no longer ends the circuit. `ZauberCMS.Components.Shared.AdminErrorBoundary`
(an `ErrorBoundary`) shows "*Name* could not be shown" with a **Try again** button in place of what failed; the rest
of the page, its unsaved changes included, carries on. Boundaries sit round each property editor
(`DynamicContentProperty`), each dashboard tab, the sidebar navigation (its head, the section's name with a lone
group's "…" and "+", included: ZA-721) and the page body (`SectionLayout`; cleared on navigation), and the vendored modal puts one round each side panel's content (with **Close**). The access
checks that read the roles on a cache miss are covered too (ZA-215): the header's `SectionLinks` shows "The
sections could not be shown" with **Try again** in its place (the drawer's tiles show the same read, `SectionList`,
so Try again in either shows both, ZA-729), and `Routes.razor` puts a boundary ("This page") round the
admin's route and its `AuthorizeView`/`AuthorizeRouteView`, cleared by the next navigation, for a check that fails
before the layout is there. Radzen's own
dialogs and side panels (`DialogService`) are inside one round the layout's Radzen host (its dialogs, context menus and tooltips, and the toasts): an error there closes the
open Radzen dialogs and shows a box over the page with **Close**. The exception is
logged; its message is shown only when Blazor's detailed errors are on (`CircuitOptions.DetailedErrors`, which
`Zauber:ShowDetailedErrors` outside Production, or the `DetailedErrors` setting, turns on), otherwise "The details are in the site's log".
A property editor that fails keeps the value it last reported, so saving the page does not lose it. Block previews
already render apart (`BlockPreview` catches a preview that throws). A plugin page can use `<AdminErrorBoundary
Name="The report">…</AdminErrorBoundary>` round its own parts (`Describe(exception)` gives the same text for an `ErrorContent` of its own). Errors in event handlers and lifecycle methods are
caught; work started without awaiting it (`async void`, `Task.Run`) is not.

## Loading, empty and failed regions (UI redesign R3.3)

The states kit (UI guide §6.1, §6.12, §7.9, §9; mock-ups `screens-05-12/s12-g`, `s09-c`, `s10-a`), in
`ZauberCMS.Components/Shared`. Each failure has one way to show (the `s12-g` table): a load, the inline error; a part
that throws, `AdminErrorBoundary`; a save, the fields and the summary or the "Not saved" toast; a tree or Actions menu
action, the "Action failed" toast.

- **`AdminLoadRegion`** round a region the page loads: `<AdminLoadRegion Name="@L["dashboards_recentActivity"]"
  Loading="_loading" Failed="_failed" OnRetry="LoadAsync"><Skeleton>…</Skeleton>…content…</AdminLoadRegion>`. The page
  owns the load (it sets `Loading` while it runs and `Failed` when it failed). A first load draws nothing for the first
  300 ms, so a fast load shows no skeleton; a reload (the content was shown when it started: a list's sort or pager, a
  change) keeps the content drawn for those 300 ms, so its controls and the focus on them stay (ZA-964, RV-270); then
  the `Skeleton` (the content's layout in `<RadzenSkeleton class="zauber-skel"/>` bars at its final row heights;
  without one, `Rows` bars), kept at least 300 ms once shown, and when a reload's bars take the place of content that
  had the focus, the region takes it first (`AdminLoadRegion.razor.js`). The region is `aria-busy` while it loads, and
  a load that showed its skeleton ends with a polite "{Name} loaded." (RV-110). When `Failed`, the inline error takes
  the content's place; its Retry runs `OnRetry`, shows the skeleton and moves the focus to the region. `ErrorTitle`
  replaces "{Name} could not be loaded" when that does not fit; `Id` gives the region an id, for a page that gives it
  the focus once what had it is gone (the bin's Empty recycle bin, ZA-966).
- **`AdminLoadError`** is that inline error on its own (a list puts it in its grid's body, the header kept):
  `<AdminLoadError Name="…" OnRetry="…"/>` or `Title="…"`; "{0} could not be loaded", "The details are in the site's
  log." and Retry (`general_retry`), only with `OnRetry`: no Retry where trying again can't work. `role="alert"`.
- **`AdminEmptyState`**: `Icon`, `Title` ("No pages yet"), `Text` (one line), `HeadingLevel` (2, or 3 in a box or a
  panel), one primary action (`ActionText`, `ActionIcon`, `OnAction`) and an optional outlined one
  (`SecondaryActionText`, `SecondaryActionIcon`, `OnSecondaryAction`: "Create folder" beside Upload, "Clear filter").
  An action shows only with both its text and its handler, so a dead button can't be drawn; the tile is the accent's
  with a primary action and neutral without. A tree's own is `TreeEmptyState`.
- **`AdminStateButton`**: a button with busy and success faces (`Text`, `BusyText` "Saving…", `SuccessText` "Saved";
  "Publishing…"/"Published" for Save and publish), every face in one grid cell so its width never changes. `Run` (a
  `Func<Task<bool>>`) is its work: true shows the success face for 2 s, false goes straight back to idle; `Click` (no
  outcome) shows busy only; `IsBusy` shows busy from outside (a form's submit). `BusyOnClick="false"`: a `Click` that
  asks first (our confirm, which may be cancelled) shows no busy face of its own, and the page shows the work through
  `IsBusy` once it starts (the bin's Empty recycle bin, ZA-966); a press while the click runs is still ignored. Busy is
  `aria-busy` and `aria-disabled`, never `disabled`, and clicks are ignored; `BusyChanged` tells the footer to disable
  its other buttons; `RunAsync()` runs it as a click does. `AdminFooterActions`' Save is one.
- **`AdminLoadRegion.SkeletonChanged`** (`EventCallback<bool>`): true when the skeleton's bars show, false when the
  region shows its content again (after their 300 ms), so a page that draws more of its skeleton outside the region
  shows it with the region's and never flashes it (the content workspace's band and footer, `c02-b`).
- **`AdminPageState`**: a whole page's state in place of its workspace, at its address (`c02-c`; the 404 and no-access
  pages `j06-a`, `j06-b`, `p11-b`, `p11-c`, `p12-c` have the same look): `Icon` ("search_off"), `Title` (the page's
  `h1`, "Content not found"), `Text`, and a link back to the section's start (`ActionText`, `ActionUrl`, a site
  address), drawn as the primary button; shown only with both.

## Content flows (UI redesign R3.16)

The content section's panels for making and arranging pages (guide §7.5; mock-ups `workspace/c08`–`c12`,
`screens-05-12/s09-*`; RV-170–RV-177). Every one is the one side-panel shell, titled by its action with the page under
it, and run from the tree's "…" or "+", the page's Actions, the section's header or the list view.

- **Create content** (`ContentCreate`, `Dialogs/CreateContentPanel.razor`): the content types a page can be where it
  goes (`ContentPlaces.CreatableTypesAsync`: the types allowed at the root, or those the parent's type allows, every
  type when it names none), one row each with its icon, name and description, Cancel only. A row opens the new page's
  editor at `Urls.AdminCreateContent/{parentId}?contentType={typeId}` (`ContentCreate.Url`; `EditContent` hands the type
  to `ContentEditor.ContentTypeId`). With one type allowed the panel is skipped; with none it says so, with Go to
  Structure for a user who may open Structure. The address without a type still lists the types. The service keeps
  the same rule for a new page (ZA-915, RV-246), so a type changed while the editor was open is refused on Save with
  the reason in the "Not saved" toast.
- **Copy and Move** (`Dialogs/CopyContent.razor`, `MoveContent.razor` on `ContentPlacePicker`): the instruction, one
  line on why places are greyed out, the content tree in a card, and a status line (`role="status"`) on where the page
  goes or what to choose first; the verb waits for a place. A place that can't take the page is greyed out, not hidden
  (`ContentPlaces.CanTake`: the page and the pages below it, a page whose type doesn't allow its type); "The top
  level" comes first (`CopyContentParameters.CopyToTopLevel` for Copy), greyed out with a tooltip when the type isn't allowed at the root. `ContentTree.Selectable`
  is the rule (the content picker's panel uses it too, R3.19): the template marks a refused node
  (`TreeExtensions.TreeItemOffAttribute`) and says ", can't be chosen" after its name, the tree's script sets its
  row's `aria-disabled`, and choosing it chooses nothing. The panel copies or moves (busy "Copying…"/"Moving…",
  `AdminFooterActions.SaveText` and `SaveBusyText`), raises `AppState.NotifyContentChanged` and closes with
  "'…' copied" or "'…' moved"; a refusal closes it with the error toast, its text the service's reason. The service
  keeps the picker's rule (`ContentType.AllowsChildContentType`, ZA-842), so a place whose type changed while the panel
  was open is refused there ("… can't go under …, because the content type of … doesn't allow it"). Copy's Include
  descendants is a checkbox.
- **Sort children** (`Admin/Shared/SortChilden.razor`, `SortRows.RowColumns`): one card, the four Sort by buttons in
  its head, then a row per child with its drag handle, name, date created and Move up and down; Sort saves the sort
  orders that changed. With no children (and for the root with no pages) it says "There are no children", Cancel
  only. Media's Sort children still says so in a toast (P6).
- **Public access** (`Dialogs/RestrictAccess.razor`): the roles as checkboxes, ticked for the roles that may open the
  page and the pages below it, none for everyone; Save sets them (`SetContentRolesAsync`). When a page above already
  sets access (the top-most page above with roles), the panel says so on opening and shows its roles as text, Cancel
  only: access is changed on that page.
- **Culture and hostnames** (`Dialogs/CultureDomains.razor`): the page's language, and on a root page its domains,
  one row each (address, language, when it was added, Delete) on the columns of a header row, then Add domain. A
  refused domain shows the summary and the message under its row, no toast.
- **The list view** (`ContentListView.razor`): a page whose type has list view on. The workspace's header band (Back,
  the type's icon, the name as the h1, Actions, Edit, "Create <type>" or Create), one "Filter by name" over the list
  (`DataGridContentParameters.SearchTerm`, 500 ms after the last key), the children's name (a link), status, last
  updated (`Humanize()`) and by whom, sortable by Name and Last updated, 20 a page with a pager; at 768px and below a
  stacked list with "Show N more". Each row's "…" holds Move to recycle bin, asked first with the tree's question; a
  move that fails is logged and shows the "Action failed" toast (ZA-965). The list loads again when one of its pages
  or the page itself changes (`AppState.OnContentChanged`); a sort, a page or that reload keeps the rows drawn while it
  loads (ZA-964).

Create, Copy, Move and Public access are offered on every saved page (not in the recycle bin), as Umbraco offers
them; a plugin's own `ITreeContextMenu` sits beside them as before.

## SEO pages (UI redesign R7.5)

Settings › SEO (guide §7.5 C16, §7.10 H07–H09; mock-ups `admin/p23-*`–`p26-*`; RV-43, RV-46, RV-390–RV-398).

- **The SEO checker** (`Seo/SeoChecker.razor`) is one component in three places, laid out by `SeoCheckerLayout`: the
  page (`PageChecker`, Settings › SEO checker: the address in a card, the results in a "Results" card, `h2`), the
  side panel over a page (`SeoCheckerContextMenu`, the tree's "SEO checker": the same cards, `h3` under the panel's
  title, Close in the footer, "SEO checker" with the page's name under it, run as it opens through `RunNow`) and the
  SEO property's "SEO checker" tab (`SeoProperty`: the address row, the results under a "Results" caption). The
  address is a labelled row with its help; Run SEO checks is busy ("Running SEO checks…") with Stop beside it while
  the checks run, one at a time, each result shown as it comes as one of Umbraco's health-check rows (a status tile,
  the check's name with its kind as screen-reader text, its message and extra lines), a skeleton row for the next
  check. An address that is not a full http(s) address is the field's error (`aria-invalid`, the focus on the box);
  a page that cannot be loaded, the time running out or Stop is the notice above the results. Stop goes when the run
  ends: when it was pressed or had the focus, Run beside it takes the focus (`AdminStateButton.FocusAsync`, ZA-1218).
- **What a check is given** (`ISeoCheck`, an extension point): the address, the fetched HTML and the page being
  checked. The panel gives the page as stored (with its values; the menu loads it through `IContentService`) and the
  property's tab its page; the SEO checker page checks any address and gives **none** (`content` is `null` there), so
  a site's check that reads the page must allow for that. A check that throws is shown as failed and the others run.
- **SEO redirects** (`SeoRedirects.razor`): Create redirect in the header; one toolbar filter on the From URL (any
  letter case, 500 ms after the last key); the shared list (`.zauber-list-*`, as the list view): Domain, From URL (the
  button that opens the redirect), an arrow and the To URL cut with an ellipsis (the whole address in its title),
  Match, Type ("Permanent (301)", "Temporary (302)"), Last updated ("Today, 08:57", "Yesterday, 17:40", else the date
  and time), sortable but for Match, newest first, 20 a page; at 768px and below a stacked list with "Show N more".
  The list reads every stored redirect (`QueryRedirectsAsync`, uncached; the redirect middleware reads them all too)
  and filters, sorts and pages them in the circuit (RV-390). A row's "…" (`ContentInfoRowMenu`) holds Delete, asked
  with our confirm ("Delete '/about-us'?", a red Delete, `seo_deleteRedirectTitle`); the focus then goes to the next
  row's "…", else Create redirect (`SeoListFocus`, the list drawn twice by width). No redirects: the empty state; no
  match: the no-match state with Clear filter.
- **The redirect panel** (`Dialogs/AddEditRedirect.razor`, opened with `AddEditRedirect.Open`: "Create redirect", or
  "Edit redirect" with the From URL under it, on a copy; the content workspace's Info view opens it the same way): one
  card, From URL and To URL required and in the system monospace, the regular expression's note while it is on. Each
  refusal is said under its field with the summary above, never as a toast; a redirect that would go round in circles
  is the service's message under To URL (`seo_redirectLoop`).
- **Sitemaps** (`SeoSitemaps.razor`): Create sitemap in the header; Name (the button that opens it), Website root and
  File; a row "…" with Delete (our confirm, `seo_deleteSitemapTitle`); no sorting or pages (a sitemap a website root
  at most: a stored list with a repeated root, which a released version could save, ZA-427, reads the first stored
  for it everywhere, the page, each change and the generator, so the next change saves the list without the repeat;
  `SeoSitemapList.OnePerRoot`, ZA-1216); the empty state. **The sitemap panel** (`Dialogs/NewSitemap.razor`, "Create sitemap" or "Edit sitemap"
  with the name under it): Website root (a root page, required), then Domain (a warning under it while it holds
  localhost; it was a toast after Save), Name (required; its help names the file as it is typed, "/sitemap.xml") and
  Content types (required; page types only: no element types, compositions or folders, ZA-1183). Save waits for a
  website root and says why beside it ("Choose a website root first", guide §2.1).
## Media (UI redesign P6: R6.1–R6.4, R6.6)

The Media section's folder view, upload, panels, the media item and the media picker (guide §7.6, §7.8; mock-ups
`screens-05-12/s07-*`, `s10-a`, `media/g05-*`, `g06-*`, `g07-*`, `k07-*`, `editors/e05-*`; RV-40, RV-41,
RV-330–RV-338, RV-380–RV-385).

- **A folder** (`Admin/MediaSection/Folder.razor`, `/admin/media/folder/{id}`) is the workspace band (Back to the
  folder above or the section's start, the folder's icon, its name as the h1 with "Media folder · Projects › Hackney"
  under it from its `Path`, then Actions, Edit and Create folder ▾), no tab strip, over a canvas: Filter by name
  (case-insensitive, 500 ms after the last key), the order (the grid's drop-down with the seven `GetMediaOrderBy`
  orders; the table's Name and Last updated headings set the same order), Grid | Table, and Upload. The items come
  from `QueryMediaAsync` (`WhereClause` the folder's children and the filter, `OrderBy`, a hundred a page with "Show
  100 more", the focus to the first new card; each order ends with the id, so pages never repeat an item). **The
  default order is Last updated, newest first** (Umbraco's media collection). The view and the order are kept for the
  user in local storage (`zauber-media-folder:{user id}`; RV-333). A card is `Shared/MediaCard.razor` (below); the
  table is the list view's (`zauber-list-table`): Name with a 32px picture or icon, the type's name, the size
  formatted ("—" for a folder), Last updated as `Humanize()` writes it. Loading is the grid's skeleton (ten cards) or
  the table's rows after 300 ms (`AdminLoadRegion`); an empty folder says so with Upload files and Create folder
  (`s10-a`); a filter that finds nothing says so with Clear filter; a failed load is the region's error with Retry
  (`s07-h`). A change elsewhere (the tree, an upload, a move) loads the list again with the pages shown; the folder's
  handler is not awaited by the save that raised it, and changes that come while a reload runs load it once more
  when it ends, so an upload's queue never waits for a page's reload (ZA-1265). A rename or move of the folder, or of
  a folder above it, reads its place again: the meta line and Back follow (ZA-1267). While files upload, the
  folder's Upload and the empty state's Upload files are `aria-disabled` (the focus stays) with "Files are
  uploading: wait until they're done" as their tooltip (ZA-1268; `MultipleMediaUpload.BusyChanged`). Create folder ▾
  acts on the folder shown: pressed while the next folder loads, it waits for it, and a late answer for a folder
  left behind is dropped (ZA-1264).
- **The media card** (`Shared/MediaCard.razor`, public, RV-47: one card for the folder view and the picker): the
  picture at 4:3 (an image through the site's `IImageUrlGenerator`, 352px wide, so it is signed when the site signs; a
  folder's or a file's icon, a file's type as a badge), the name and one meta line ("JPG · 412 KB", with when it was
  last updated in the folder view; a folder says "Folder", never a count). With `Href` it is a link; else a button,
  with `Pressed` a toggle with its choose mark; `Disabled` is `aria-disabled` and greyed, its reason the caller's.
  Other attributes go to the card (`data-zauber-media-item` is how pages and tests find one).
- **Upload on drop** (`Editors/MultipleMediaUpload.razor`, RV-41): files dropped or chosen upload at once, one at a
  time; nothing is staged, so there is no Clear and no Upload button. Each file is checked first (the storage
  provider's `CanUseFile`): a refused one is listed under "These files weren't added" as "name – reason" (the reason
  is the provider's, RV-330) and never queued; too many files and no storage provider are one-line alerts. The queue,
  "Uploading 3 files to Hackney", shows each file Waiting, Uploading…, then Uploaded, never a percentage; when it is
  done it goes, a toast says "3 files uploaded" and `ValueChanged` has the new items. The queue keeps the folder it
  started in, by name too: a page that moves to another folder meanwhile still says where the files go (ZA-1266).
  `BusyChanged` says when a run of files starts and ends (`IsBusy`). A drop while it runs is ignored. Closing its panel lets the queue finish (RV-331). Select folder's choice stays when the page round it
  renders again (ZA-1090). Where files land: its drop zone (`DropZone`, the panels
  and the picker's Upload tab), or a page's own target (`DropTargetId`, the folder's canvas, which shows "Drop files to
  upload to {folder}" while files are dragged over it; pointer only), whose Upload buttons, marked
  `data-zauber-upload-choose`, the script opens the chooser from in the click (Safari opens it from a click only;
  `ChooseFilesAsync` is the way without the script);
  pasting files works on either. `ShowFolder` (default on) shows the folder line and Select folder; `ShowClose` is its
  own panel's Close-only footer (`ShowCancel` is its obsolete name); `OnSave` hands a caller the checked files at once
  (temporary copies, deleted when it returns) instead of saving them.
- **Create folder** (`Dialogs/CreateMediaFolderPanel.razor`, public) is a side panel from every place that offers it:
  a folder's "…" and "+", the section header's "…" and "+", Create folder in a folder's band and an empty folder's
  state. Titled "Create folder" with "In {folder}" or "At the top level" under it, one Name row (focused; a field
  keeps Escape, ZA-317, RV-337), Cancel and Create folder; a name left empty is the media validators' "Enter a name."
  with the summary, no toast. **Upload media** (a folder's) and **Create media** (the top level's) are one panel, the
  upload with Close only (Umbraco's media-type step is skipped: the type comes from the file, RV-40). All three are
  opened through `MediaPanels` (internal). The old `/admin/media/createmedia[/{parent}]` addresses open the upload
  panel over the folder's page or the Media start (`?panel=upload`, opened once the query has left the address, since
  a navigation closes every panel); `/admin/media/createfolder[/{parent}]` opens Create folder the same way
  (`CreateMediaFolder`, `?panel=createfolder`). A parent that is not a live folder (a file, a folder in the recycle
  bin, an id not stored) is refused with its reason as a toast ("Media can only go into a folder", "The folder is in
  the recycle bin: restore it first", "Media item not found") and the address goes to the Media start (ZA-1271).
- **A media item** (`Admin/MediaSection/UpdateMedia.razor` with `Dialogs/UpdateMediaForm.razor`,
  `/admin/media/updatemedia/{id}`; R6.3, RV-40, RV-380–RV-385) is the content workspace's surface, as the type
  workspace is: the band (Back to its folder, or the Media start at the top level, or the recycle bin for a binned
  item, named by where it goes; the type's icon; the name in the borderless box, its h1 for screen readers; Details |
  Info; the item's Actions, the tree's menus, no Create), the canvas, and the footer (Media, the folders above it, its
  name as typed; Ctrl S and Save, the form's submit, so Enter in a box saves). **Details** is one card: the file's row
  ("Image" or "File"): its file name (from its address) with Remove image or Remove file over the Image Cropper with
  the item's own focal point (an image the crop step can cut, `MediaPickerItemCrops.CanCrop`; `FixedImage`, the bar's
  Remove through `FileActions`, the name through `FileName`), an SVG's or other image's picture, or a file's tile (its
  type's icon and name); after Remove, the single-file drop zone (the file input over the zone: click, drop or the
  keyboard), and a file chosen there shows by name with its tile until Save (the input stays in the page, hidden, so
  the file can be read; the focus goes to the chosen file's Remove, ZA-1269); Save with no file is the service's
  refusal under the zone ("Choose a file for this item.") with the summary and no toast, and a refusal about a field
  of Details made while Info shows shows Details, so the field takes the focus (ZA-1270). A new file in place of the
  item's file replaces it: the old file and its resized copies are removed with the save (ZA-1260; `Docs/Services.md`
  "Deletes"). Then Alt text (an image) and Requires authentication. **Info** is `MediaInfoView`
  (public): Links (the file's address, opened in a new tab, Copy link; none for a folder), Referenced by
  (`GetMediaUsageAsync` for the item alone, pages then members by name, ten a page with the version history's pager,
  "In the recycle bin" on a binned page, "The first 100 are shown." when there are more, one line when nothing
  uses it; a name is a link only for a user who may open Content, or Users for a member; read when Info is first
  shown) and General (Status first in the bin, Created and Last updated as dates, Type, Size formatted, Dimensions
  only when the file has them, ID with Copy ID); it is given the item as stored, not the form's edits, and once shown
  stays drawn (hidden) as Details does while Info shows, so a file chosen or a focal point moved stays. A use inside a
  block names the page that holds the block (Core, ZA-1166). Remove image or Remove file moves the focus to the drop
  zone's input. **A folder's item page** (its Edit, to rename it) has Info only and no views; its Back goes to the
  folder's own page. **In the recycle bin** the name is read-only, the notice offers Restore (to a user who may open
  Media), the values are text (`.zauber-ro`), the focal point is shown read-only and there is no footer. Not stored:
  a toast and the Media start (ZA-524).
- **Move** (`Dialogs/MoveMedia.razor`, from Move… on a "…" or the Actions) is titled "Move" with the item under it:
  choose, then press Move (RV-29). "The top level" first (`aria-pressed`), then the media tree, where the item, what is
  below it and every file are greyed out (`MediaTree.Selectable`: `aria-disabled`, ", can't be chosen", a click
  chooses nothing; the line above says why and describes the tree); a status line says where it goes. Move saves the
  stored item with its new parent, says "'{0}' moved" and closes with the item. The media service refuses a parent that
  is a file for every caller (`media_parentNotFolder`).
- **Move to recycle bin** on a media "…" asks with our confirm (the verb, not red; "Move 'Hackney' and everything in it
  to the recycle bin?" for a folder; RV-334).
- **The media picker** (`Trees/MediaTreeWithUpload.razor`, the Media Picker's and the Image Cropper's panel, RV-41) is
  Umbraco's grid: the Media and Upload tabs and one footer, "{n} of {max} chosen" (a picker of more than one with a
  maximum), Cancel and Choose. Media: the search (names, every folder, 250 ms after the last key, "3 items match.",
  the match in bold; the path hidden), the folder's path as a breadcrumb from "Media", and the items as cards a
  hundred at a time (a folder in the tree's order, a search by name; RV-332): a folder's card opens it, a file's is
  chosen and unchosen (`aria-pressed`); a folder is chosen by its corner checkbox only when `AllowedMediaTypes` lists
  Folder (RV-276). It opens at the top level with `Chosen` chosen. Files of a type the property doesn't take are
  greyed out with "Greyed-out files are of a type that can't be chosen here." (a caller's own rule too, `Choosable`:
  the Image Cropper's images it can't cut), and at `MaxAllowed` the files not chosen
  are greyed out with the "remove one" line; a picker of one (`MaxAllowed` 1) moves its choice and shows no count. The
  Upload tab is the upload above into the folder open on Media (Select folder changes it); when it is done the Media tab
  shows that folder with the new files chosen up to the maximum. Choose closes the panel with the chosen items
  (`List<Media>`: the picks first, then the new ones in the order chosen) and raises `ValueChanged` with each new one
  (the Image Cropper's way, a picker of one image, RV-338); Cancel, Close and Escape change nothing. Images show as
  pictures in the grid (RV-336, superseding RV-281's icons for the picker).

## Dialogs, confirms, notifications

```csharp
var modal = ModalService.OpenSidePanel<MyDialog>("Title", new Dictionary<string, object> { ["Id"] = id });
var result = await modal.Result;
if (result is { Confirmed: true, Data: MyType value }) { … }

// With a sub line under the title and an icon tile before it (the panel header of UI guide §6.6)
ModalService.OpenSidePanel<MoveContent>("Move", subtitle: content.Name, icon: "drive_file_move", parameters);
```

- **One side-panel shell** (UI redesign R3.1, UI guide §6.6, mock-ups K04): every panel `OpenSidePanel` opens has the
  one width, `min(size-panel, window − space-10)` (1200px, a 64px gap on a smaller window; a full-screen sheet at
  768px and below). There is no size to choose (Lee, L-6): `OpenSidePanel` sets none, and a `ModalSize` given to a
  side panel some other way is ignored. The header (on `color-surface`) has the title (`<h2>`), the sub line and icon
  when given (`ModalOptions.Subtitle`, `ModalOptions.Icon`, which the overload above sets), and Close; the body
  scrolls on `color-canvas`, laid out as the workspace at the panel's width; the panel's `AdminFooterActions` (its
  own, or its form's: a direct child of the panel's content or of its one `<form>`) is the footer, a 64px bar on
  `color-surface` across the bottom, sticky while the body scrolls. The vendored modal's dialog surface
  (`--rz-dialog-background-color`, `color-surface-raised`) is not a side panel's.
- **Stacked panels.** A panel opened from a panel stacks over it at the same width; each panel under the top one
  moves 64px left a level (Umbraco's `uui-modal-container`), and its visible edge is its **peek**: its level and title,
  and a click there goes back to it. At most three peeks, and only those that fit the window (a panel whose edge
  would not fit is drawn off the window); none at 768px and below. From level 2 the top panel's header has a
  **breadcrumb** (the panels under it, then itself) and **Back**. Back, a peek and a crumb close the panels over that
  level, the top one first, each as its close button does (so one with unsaved changes asks first). A panel whose
  content is a level of a stack of its own (`BlazoredModalInstance.SetLevel` with an internal `ISidePanelLevel`: a
  block's panel, UI redesign R4.4) changes three things: its breadcrumb starts with the item the stack is on (the
  page) and ends with a level chip, Back, a peek and a crumb leave it as it says (a block panel keeps its changes,
  R4.12), and its close button is its own (a block panel's closes every block panel, "Close all panels"). At 768px
  and below the breadcrumb is "… / parent / current": the crumbs before the last fold into a 44px "…" whose menu lists
  them. A slot in the title row after the title (`SetTitleBar`) holds a block's Content | Settings views (R4.10d, a
  full-width row of its own at 768px and below); nothing is drawn while it is empty. One scrim,
  the first panel's: a click on it closes the top panel. Panels under the top one are `inert`. The panels sit at
  `z-panel`, over the drawer and under Radzen's dialogs, so a confirm opened from a panel shows over it.
- **The content is drawn once.** The shell draws again as the stack changes; a panel's content is not handed its
  parameters again then (`ShieldedContent`), so a panel that sets itself up in `OnParametersSet` keeps what was typed
  in it when a picker opens over it. `BlazoredModalInstance.SetTitle` changes the title the panel and the panels over
  it show, `SetSubtitle` its sub line (Your account's, once a new name is saved) and `SetIcon` the icon in its head
  tile, so a panel whose opener gave none draws its own (the editor picker, a property's settings, Validation and
  Change alias, R5.4, R5.5).

- Dialog: `[CascadingParameter] BlazoredModalInstance BlazoredModal { get; set; } = default!;` close with
  `BlazoredModal.CloseAsync(ModalResult.Ok(value))` / `BlazoredModal.CloseAsync(ModalResult.Cancel())`. Put dialogs in a `Dialogs/` folder.
  The modal is the vendored Blazored.Modal source in `ZauberCMS.Components/Modal/` (not a NuGet package; namespaces
  `Blazored.Modal*`): panels nest, and fixes go there.
- Closing: the panel's close button, Escape and a click beside it call `BlazoredModal.RequestCloseAsync()`, which
  asks "Discard unsaved changes?" first when an `UnsavedChangesGuard` in the panel has changes (below); a panel's own Cancel
  button calls it too. `CloseAsync`/`CancelAsync` close without asking (a save, or code that is done).
- **Confirms: our own** (UI redesign R3.9, UI guide §6.6, mock-ups `s12-a`, `s12-d`), never Radzen's
  `DialogService.Confirm`, which can't make the verb red or start the focus on Cancel. `await
  DialogService.ConfirmAsync(new AdminConfirmOptions { Title = L["…"], Text = L["…"], ConfirmText = L["…"], Danger =
  true, Icon = "delete_forever" })` (`Shared/AdminConfirmExtensions.cs`) opens `AdminConfirm` in Radzen's dialog and
  returns true for the verb, false for Cancel, Escape or any other close. The title says what will happen and ends
  with "?" (it names the dialog), `Text` is the consequence, `ConfirmText` the verb (never Yes or OK), `CancelText`
  "Cancel" unless set ("Keep editing"); `Danger` makes the verb red, only for what can't be undone (Move to recycle bin
  and Unpublish are not red); `Icon` is the optional lead icon, in the danger tone with `Danger`, else the
  information tone, or `IconTone` (`AdminConfirmTone`: Danger, Warning, Info). The focus starts on Cancel (RV-32)
  and stays in the confirm while it is open, even when the menu it was chosen from hands it back, then goes back to
  what opened it (`AdminConfirm.razor.js`, ZA-770); a focus already moved on in the confirm when that script starts
  (Tab to the verb on a slow circuit) is left where it is (ZA-1258);
  at 768px and below it is a sheet at the bottom with the verb on top. The tree's Move to recycle bin uses it; the
  other confirms move onto it screen by screen (R3.16, R3.22 and the rest).
- **A short alert** (guide §6.6 "confirms and short alerts"; R7.2, `admin/p20-a`): `Alert = true` on
  `AdminConfirmOptions` shows only the verb (`ConfirmText`, "Close"), primary and focused, no Cancel; the title says
  what is so ("Welsh (United Kingdom) can't be deleted"), `Text` why (the service's reason). For a refusal that is a
  sentence to read and changed nothing (a language in use; `types/t11-a`), in place of a toast. An alert only tells:
  `Danger` and `RunAsync` are not read on it, so its one button is never red, starts nothing and always has the
  focus (ZA-1219, RV-415).
- **A confirm that stays open for what it starts** (R3.13, guide §6.6, `workspace/c19-*`, RV-227): `Body` adds to the
  question (a name in bold, an option such as a check box: a component of its own, so it draws its own clicks);
  `RunAsync` (`Func<IProgress<AdminConfirmProgress>, Task<AdminConfirmResult>>`) is what the verb starts. The confirm
  then shows `RunningTitle`, the progress it reports (`AdminConfirmProgress(Current, Total, Text, ValueText)`: the
  text, said politely, the percentage and a `RadzenProgressBar` named `ProgressLabel`, the bar alone `aria-busy`, ZA-970), the verb busy (`BusyText`), no
  Cancel, and Escape does nothing; then the `AdminConfirmResult` it gives (title, body, optional icon and tone, `Wide`
  for a summary that lists what it did) with Close, focused; `ConfirmAsync` answers true once it ran, however it is
  closed. One that throws shows "Action failed" (the details in the log). Such a confirm is its own dialog, not a
  sheet: `size-dialog-wide`, `size-dialog-summary` while `Wide`, full width at the top at 768px and below. Work that
  never yields (SQLite's calls) runs on the thread pool so the progress is drawn (`Task.Run`, ZA-901); report from any
  thread. Publish with descendants (`ContentEditor`, `Dialogs/PublishDescendantsQuestion`, `PublishDescendantsSummary`)
  is the first.
- A list row's Delete asks first (Roadmap D431, ZA-545; Umbraco asks before every delete): the question names the item
  and says what goes with it ("Delete the language French (France) and its texts in 2 dictionary items?"), its title
  is `shared_deleteNamed` ("Delete French (France)"), its buttons `general_delete` and `general_cancel`, as the role
  page's. When the service can say in advance that the delete will be refused (a language in use,
  `ILanguageService.CanDeleteLanguageAsync`, D430), the page shows the service's reason and asks nothing. The row's
  Delete is named with its item (`aria-label="@L["shared_deleteNamed", name]"`) and keeps the focus in the list
  ("Accessibility", Grids). The SEO lists ask with our confirm from a row "…" since R7.5 ("SEO
  pages", above).
- A list kept as one `GlobalData` value (the Sitemaps page) changes one item at a time (D452, ZA-587): it reads the
  stored list, applies the one add, edit or delete and saves it, as Umbraco saves each item on its own, so another
  admin's change since the page loaded stays; a change that no longer fits (the item deleted meanwhile, its root page
  or file name taken) is refused with a message and the list shows what is stored. Never save a page's own copy of
  the whole list. What the panel can check itself it checks before it closes, under the field (the New sitemap panel:
  a root page or a file name another sitemap has, a name that makes no file name), so its input is not lost. The Languages list shows, Umbraco's way, which language is the default (a tick, "The default
  language" for a screen reader) and what uses each (Used by: pages, the recycle bin's among them, domains, dictionary
  texts; D450). The default language has no "…": it can't be deleted; one in use gets the alert with the service's
  reason (R7.2). The dictionary has a column per language, a check or an alert icon with its words for a screen
  reader (R7.3).
- Toasts (UI redesign R3.2, UI guide §6.7): the one helper, `AdminToast`
  (`ZauberCMS.Components/Core/Extensions/AdminToast.cs`), extension methods on Radzen's `NotificationService`:
  `ToastSuccess(title, text)`, `ToastInfo`, `ToastWarning`, `ToastError` and `Toast(kind, title, text)`; a service's
  messages `ToastMessages(handlerResult.Messages, L)` (each titled with its type in the admin's language, "Localisation"
  below); a result `ToastResult(handlerResult, successTitle, L)`; a save that failed for a reason the form does not show
  `ToastNotSaved(validation, others, L)` (below). The title says what happened and to what ("'Home' saved"), the text is
  at most one sentence, and Close is the only action. `AdminToastHost` (in `SectionLayout`) shows them bottom right,
  above a footer, bottom centre at 768px and below, the newest nearest the corner. **The kind decides how long a toast
  stays:** success and info close after six seconds and wait while the pointer is over the toasts or the focus is in
  them (leaving starts the six seconds again; a toast taken away with the focus in it, as the same toast again takes
  its place, lets go of the focus's hold, ZA-969); a warning and an error stay until closed. Errors are announced
  assertively, the rest politely. A plugin's own `NotificationService.Notify` is shown the same way, by the same rule
  (its `Duration` does not apply), and so are the older `NotificationServiceExtensions` (`ShowSuccessNotification`,
  `ShowNotifications`, `ShowSaveRefused`, ...), kept for a plugin's code. The admin's own screens call `AdminToast`
  (the content page `ToastNotSaved`, `ToastMessages` and the four kinds since R3.8); the only call into the older
  helpers left is `ShowSaveRefused`, from `ValidateService<T>.CanSave(item, validation)` (the two-argument call, which
  the user page's roles save makes, "Validation next to the field" below).
- Form layout: `<EditorRow>` with `<LeftColumn><PropertyInfo Name Alias Description/></LeftColumn><CentreColumn>…`
  (`Shared/EditorRow.razor`, `Shared/PropertyInfo.razor`); Save and Cancel in `<AdminFooterActions>` ("Typography and
  page layout" above).
- A form's validation messages go under their fields, not in toasts: "Validation next to the field" below.

## Validation next to the field (Roadmap D230–D233)

As in Umbraco, a form shows a validation message under the field it is about, marks the input invalid
(`aria-invalid="true"`, `aria-describedby` the message), says at its top how many fields need correcting and lists
the messages that belong to no field it shows, and after a failed save puts the focus on the first field with a
message, showing its tab first (a tab's title counts its fields with a message). A message without a field (a
validator written before fields) is in the summary. **A refusal the form shows has no toast** (UI guide §6.7, UI
redesign R3.2, RV-122; Umbraco's workspace shows none for an invalid submit): the "Not saved" error toast is only for
the reasons no field or summary shows (a service's reason about the whole change, a server error), or, alone, for a
save that failed with nothing said at all (`ToastNotSaved`). Every save form of the admin does this: media, content
types and their tabs, properties and property validation, roles, users and their password and roles panels,
languages, dictionary items, Global Settings, Culture and hostnames, SEO redirects and sitemaps, and the Image
Cropper's and Media Picker's settings (their crops), and the content page and its blocks (R3.8). **The one exception
is the user page's roles save:** the roles chosen in its panel are saved with the page's own edits, so the page's
validators run first through `ValidateService<User>.CanSave(user, validation)`, the two-argument call that keeps the
"Not saved" toast (`UserEditor.UpdateRoles`). A refusal marks the page's fields and its summary and says "Not saved"
too, on purpose: the roles just chosen are dropped with it, and nothing on the page says so. "Your account"
says what happened in its own status lines (its saves never notify), so it has the field messages and those lines.

**Where messages come from (D230).** An `IValidate<T>`: `result.AddFieldError(nameof(Item.Name), text["…"])`; a
service: `handlerResult.AddMessage(text["…"], ResultMessageType.Error, nameof(Item.Url))`; FluentValidation: a
failure's `PropertyName` (Services.md "Validation" has the keys). The keys ZauberCMS's forms show:

| Form | Keys |
| --- | --- |
| Page, block | `Name`, `Url`, `ValidationFields.PropertyValue(propertyTypeId)` for each property; on a page, `ValidationFields.BlockPropertyValue(blockId, propertyTypeId)` for a block's or its settings row's property (`Guid.Empty` for a block-level error; R4.7, R4.18) |
| Media | `Name`, `FileToSave` (no file) |
| Content type | `Name`, `Alias` (shown under the name), `ValidationFields.PropertyName(id)` and `PropertyValidation(id)` (under its Validation button) for each property; tab panel `Name`; validation panel `ValidationPattern` |
| Role | `Name`, `ValidationFields.PropertyName(id)` and `PropertyValidation(id)` for each property |
| User | `UserName`, `Email`, `ValidationFields.PropertyValue(id)`; password panel `Password`; roles panel `Roles` |
| Your account | `UserName`; `NewEmailAddress`, `CurrentPassword`; `CurrentPassword`, `NewPassword`, `ConfirmPassword` |
| Language, dictionary item | `CultureInfo`; `Key`, `ValidationFields.DictionaryText(languageId)` |
| Global Settings | `DefaultLanguage`, `ApiKeys`, `NewApiKey` |
| SEO redirect, sitemap | `FromUrl`, `ToUrl` (the panel's checks and the service's, D274); `Name`, `ContentTypeIds` |
| Culture and hostnames | the page's `LanguageId` (a language deleted since the panel opened, D453); `Domains[{id}].Url`, `Domains[{id}].LanguageId` for each row (`id` the domain's; the service's `Url`, `LanguageId` keyed to its row, D274) |
| Image Cropper settings | `Crops[i].Alias`, `Crops[i].Width`, `Crops[i].Height` (`i` the crop's place in the list) |
| Navigation item (the navigation editor's panel) | `Name`, `Url` (its `[ZauberRequired]` checks, read with the panel's services so they are in the admin's language; ZA-537) |

A site's validator keys its own message to one of these to show it under that field; a key no form shows goes to
the summary, so nothing is lost.

**A form of your own (D232).** `ZauberCMS.Components.Shared` has the pieces:

```razor
<FormErrorSummary Validation="@_validation"/>
<RadzenTextBox Name="myPluginTitle" @bind-Value="@_item.Title"
               @attributes="@_validation.InputAttributes("myPluginTitle", nameof(MyItem.Title))"/>
<FieldMessage Validation="@_validation" For="myPluginTitle" Field="@nameof(MyItem.Title)"/>

@code {
    private readonly FormValidation _validation = new();

    private async Task Save()
    {
        if (!await ValidateService.CanSave(_item, _validation, notify: false)) return;   // IValidate<MyItem>, focus
        var result = await MyService.SaveAsync(_item);
        if (!result.Success)
        {
            var others = _validation.Add(result.Messages);   // the ones with a field this form shows
            _validation.FocusFirstError();
            NotificationService.ToastNotSaved(_validation, others, L);   // "Not saved", only with the rest
            return;
        }

        NotificationService.ToastSuccess(L["myPlugin_itemSaved", _item.Title]);   // "'Spring sale' saved"
    }
}
```

- `FormValidation` holds the messages (`AddFieldError`, `AddError`, `Add(ValidateResult)`, `Add(ResultMessage…)`,
  with `formFields` for fields on a tab Radzen renders only when open, as the content type page passes its properties;
  `Add(FluentValidation…ValidationResult)`, `ClearField` when a value changes, `Clear`), one per form. It can be
  passed to each part (`Validation="…"`) or cascaded (`<CascadingValue Value="@_validation" IsFixed="true">`), as
  the content, content type, role and user pages do.
- `InputAttributes(inputId, field, describedBy)` gives the input `aria-invalid` and `aria-describedby` while the field
  has a message; pass the input's own description id as `describedBy` instead of an `aria-describedby` of its own
  (the later of the two attributes wins). Several keys shown at one input: `InputAttributes(inputId, [a, b])` and
  `<FieldMessage Fields="…">`. `zauber-theme.css` draws a 2px danger edge on Radzen's boxes from `aria-invalid`,
  kept on hover and focus (the focus ring shows outside it: every focused text box, text area, number box, date
  picker's box and list box filter draws the one 2px ring at a 2px offset, `--rz-input-focus-outline` set on them,
  ZA-1340, and a drop-down, multi-select or colour box the keyboard reaches does too, ZA-1342; their 1px focus shadow
  gives way to the ring, so the 2px gap shows, as the mock-ups draw it); the message, the summary and a tab's count are in
  `zauber-components.css`, on the danger tokens (`color-danger-text`, the danger notice's tint), readable in both
  themes. A plugin's form in the admin's layout gets them; one with a layout of its own links the two files.
- `FieldMessage` (`For` = the input's `Name`, unique on the page) shows the field's messages with the id the input
  points at (`FormValidation.MessageId(For)`), and takes its field out of the summary while it is shown.
- `FormErrorSummary` is a live region (`role="alert"`) from the start, the danger notice with its icon; after
  `FocusFirstError()` (which `CanSave(item, validation)` calls) it moves the focus to the first
  `[aria-invalid="true"]`, `[data-zauber-problem="true"]` (a control that opens where a problem is: a block row's Edit,
  R4.6) or `[data-zauber-invalid="true"]` in its workspace (`.zauber-ws`), else its form, else its
  side panel, else the page, and to itself when none is shown. Show the tab with the first message before
  (`SelectedIndex`); `FieldErrorCount Fields="…"` in a tab's `Template` is its count, and its `Extra` adds problems
  the tab holds that are no field of the form (the problems of the blocks its block lists hold, UI redesign R4.6).
- **A summary that lists each problem** (R3.8, `03-workspace-content-validation`, RV-226): give it `Fields` (a
  `Func<IReadOnlyList<FormErrorSummaryField>>`, the form's fields in its order, each `(Field, Label)`; read again on
  every change, so a label can say where its field is, "SEO › Meta description"), `Title` (`Func<int, string>`, the
  title for N problems) and `FieldChosen` (show the part the field is on). Each field with a message is an item, its
  label a link to the control its `FieldMessage` describes, then the message (`shared_problemItem`); messages no
  listed field shows are items without a link; after a refused save the first item's field takes the focus. The
  content page's: "Fix N problems before publishing" after Save and publish, "Fix N problems before this page can be
  saved" after Save or Save and preview.
- **Property editors (D231).** The page passes `ValidationField="@ValidationFields.PropertyValue(property.Id)"` to
  `DynamicContentProperty`, which reads the cascading `FormValidation`: the editor's group is marked
  (`data-zauber-invalid`, `aria-describedby`), the message is under it, and a new value clears it. An editor needs
  nothing for that; one whose control is a single input marks it too, with `aria-invalid="@Host?.AriaInvalid"` and
  `aria-describedby="@Host?.ValidationMessageId"` (with a hint of its own: both ids, the message's first), as the
  built-in text, text area, drop-down, numeric and date editors do.
- **A property's validation (D270–D272, Umbraco's property "Validation").** Each property row on a content type or
  role has a Validation button (`Admin/Shared/PropertyValidationSetting`, beside "Value required" and "Full width";
  the row shows the pattern it has) that opens a side panel (`Dialogs/PropertyValidationSettings`): Value Required
  and its message, a pattern (a preset, Umbraco's: an email address, a number, a URL, or one typed) and its
  message. A message written there is shown as written (plain text, any language); left empty, ZauberCMS's is shown in
  the admin's language. A pattern .NET cannot read is marked as it is typed and refused by the panel's Done (its verb, R5.5, `t03-b`), and the type's save
  refuses one stored that way, under the row's button (`PropertyValidation(id)`). On the page and the user, the save
  refuses a value that does not match (`ValidateContent`, `ValidateUser`; Services.md "Validation"), and the host
  marks it as soon as the editor reports it: give `DynamicContentProperty` the property (`Property="@property"`), as
  the content and user pages do. The pattern is matched against the value as stored (a text box's text; a picker's
  JSON), so it is for text-like editors.
- Forms on `EditForm` with Blazor's `DataAnnotationsValidator` or `<FluentValidationValidator/>` and
  `<ValidationMessage>` (the account pages) keep working as they are. The navigation item panel was one; since ZA-537
  it reads its DataAnnotations itself on submit (`Validator.TryValidateObject` with the panel's services) into a
  `FormValidation`, so each message is under its box and the box points at it.

## Unsaved changes (ZA-317, ZP-040, Roadmap D201, D202, D260, D261)

An editor that holds changes until a Save puts `<UnsavedChangesGuard HasChanges="@HasUnsavedChanges"/>`
(`Shared/UnsavedChangesGuard.razor`) inside its markup, next to its fields. `HasChanges` is a `Func<bool>` asked each
time something would drop the changes: return whether the values differ from the ones loaded or saved (compare
them; don't count events, so a value set back is no change). The guard then asks "Discard unsaved changes?" with our
confirm (R3.9, `s12-a`: "Keep editing" first with the focus, a red "Discard"; Escape keeps editing) before:

- a navigation inside the admin (a tree item, a link, Back): `NavigationLock`; Keep editing keeps the page, and the trees
  select its node again (`TreeState.OnNavigationKept`, which a plugin's tree can follow too). A navigation to the
  address already shown (a save that reloads its page) does not ask;
- a reload, closing the tab or an address outside the admin: the browser's own question;
- closing its side panel (the close button, Escape, a click beside it, `RequestCloseAsync`).

A text field typed in and not yet left counts as a change (a field sends its value when it is left), so typing
followed straight by Back or a reload asks too (`UnsavedChangesGuard.razor.js`, which also asks the browser's
question; a page load right after "Discard" is not asked about twice). A change in the guard's region that
does not render the editor (a child that edits its own part, such as a content type's property row) makes the script
ask the guard again (`RecheckChanges`), so the browser's question is right too. Escape in a field being typed in
still belongs to the field (D154): Tab to a button, or use the close button.

Every editor that saves with a button has one (D260): `ContentEditor` (a page and a block panel: its values and the
block edits in its scope), the media form and Create media (files chosen), the content type, element type and
composition page, the role and user pages, Global Settings and "Your account" (its admin language too), and the
panels that edit something (a tab, an alias, a property's settings, a navigation item, the dictionary item, a
language, a redirect, a sitemap, Culture and hostnames, Public access, Sort, a user's roles, a password). The pages and most panels remember what they loaded or
saved with `EditedValues` (`Shared`, internal: the values they edit as JSON, so a value set back is no change and no
text and an empty one are the same) and compare it in `HasChanges`; a plugin's editor compares its own way. A panel
that edits an object of the page below it edits a copy kept in a field (the tab and alias panels: a panel's
parameters are handed in again on every render), its caller puts the object back when it closes unsaved (a
navigation item), or the list below reads its rows again (the dictionary, redirects and sitemaps), so "Discard
changes" discards; the navigation editor's Sort panel orders a copy of the list and closes with it on Save, which
the editor then applies (ZA-539). The property
settings panel compares the settings component's `IContentPropertySettings<T>.Settings` with the settings it was given
and with what it held once loaded (`PropertySettingsChanges`, internal), so a plugin's settings component is asked
about too (Editors.md "Settings round-trip").

**Leaving when there is nothing left to save** (D261): a page whose item was binned or deleted (from the page, the
tree or by someone else), or that was just saved before a full page load, leaves through
`UnsavedChangesNavigation.NavigateWithoutAskingAsync(uri, forceLoad, replace)` (`Shared`, public, scoped): every guard
on the page and in the panels over it lets that one navigation go, and with `forceLoad` the browser does not ask
either. The content page, the media item and folder pages, the content type, role and user pages and "Your account"
use it; a plugin's page whose item is gone does the same. The guard takes the service when it is registered (the
admin registers it), so a host that renders the guard without it still can.

**An item in the recycle bin, an item not stored** (ZA-524, Roadmap D421; Umbraco's workspace shows a trashed item
read-only with "in the Recycle Bin" and Restore). The content page and the media item page load their item with
`IncludeDeleted`: one in the bin opens with `RecycledItemNotice` (`Admin/Shared`, public: "This item is in the recycle
bin", and Restore when the page passes `Restore`, which it does for a user who may open the section whose bin it is,
`IBackOfficeAccessService.CanOpenSectionAsync`), its fields in `ReadOnlyFields` (`Shared`, public), no Save and no
Create; its Actions are the bin's (Restore, Delete). A content page in the bin (`p08-a`, RV-247) has Back to the bin's
page ("Back to Recycle bin"), no status badge, its name and values read-only (each editor's read-only state) and no
footer; so does a media item in the bin (`k07-a`, R6.3: its values as text, its focal point read-only). Restore
takes it out with what went to the bin with it (an item
whose page or folder is still in the bin, or gone, asks where to put it, D470: "Recycle bins" above) and the page is
editable again. A list-view page in
the bin opens in the editor, and a folder page for a binned folder opens the folder's item page. An id not stored
says so: a content page in place, at its address (R3.4, `AdminPageState`); the other pages say "not found" and go to
the section's start in place of the address; such a page leaves
once it is drawn (`OnAfterRender`), since a navigation while a full page load draws its first page loads the next one
in full and the notification is lost (ZA-570; the content type page does the same). A plugin's page for its own
binned item uses the same two parts: `<RecycledItemNotice Binned="…" Restore="…"/>` above its tabs and
`<ReadOnlyFields ReadOnly="…">` round each tab's fields (not round the tabs: Radzen's tabs are buttons, which a
disabled fieldset disables). By default `ReadOnlyFields` disables every native box and button in it and takes the
pointer off Radzen's switches, drop-downs and check boxes; a rich text area keeps the pointer, so a long text can be
scrolled and copied. The content and media pages pass `DisableNativeControls="false"` (Roadmap D491): a disabled
fieldset would also disable a read-only text box, so its text could not be selected or copied. Their own boxes that
are not property editors are `ReadOnly` or `Disabled` themselves (the content URL, the media name and alt text). The
property editors in it are read-only too (ZP-260, D460): `ReadOnlyFields` cascades its state to each
`DynamicContentProperty`, which gives its editor `ReadOnly` (an editor that declares it: every built-in one) and
drops any change an editor reports anyway, and puts an editor that declares none in its own disabled fieldset, so
the page also shows no Save and reports no unsaved changes. Each built-in editor shows its value to read (boxes
read-only, not disabled, so a value can be selected and copied; a drop-down's, list's, radio list's, tags' or colour's
value as text on `zauber-ro`, guide §6.2; the rich text
editors not editable; no add, remove, sort or drag in the pickers, the navigation tree, the tags and the lists), and
the Block List opens its blocks in a read-only panel (`ContentEditor.ReadOnly`: their fields read-only, Close in
place of Save, nothing kept), as Umbraco's readonly property editors do (Editors.md "Editor contract"). The version history of a binned page compares versions and restores none (`ContentVersions`
`ReadOnly`). The page follows a restore made anywhere (its Actions, the bin's tree, someone else, a page or folder
above it restored): it reloads and is editable again, the focus on its name.

A plugin's editor uses the guard the same way. When the page is changed elsewhere while it has unsaved changes (a tree action such as Move, another person's
save), the editor shows what is stored now with the unsaved changes kept on top and says so when something stored
changed: a save then keeps the rest (the move) and replaces the fields you changed (ZA-372, D202); with no changes it
reloads quietly, and so it does for the user's own change from the page's Actions menu or its tree row in the same
browser tab (Publish or Unpublish of the stored page, D222: the unsaved edits stay on top, nothing is said; ZA-725,
`ContentActionsInProgress`), and for the footer ▾'s Unpublish, which takes the tree's path (ZA-902). Clear changes
and restoring a version ask "Discard unsaved changes?" first (`ContentVersions`'
`ConfirmRestoreAsync`). The content type page follows its stored type too (ZA-598, Roadmap D472, as Umbraco's workspace
reloads an entity an action changed): on `AppState.OnContentTypeChanged` for its type, with no unsaved edits it reads the
type again (on the tab that was open); with them it keeps them and says above its box, in a polite region, who changed
the type, with "Show the stored type" (which asks "Discard unsaved changes?" first); a change of what it does not show (a
Move: its Save keeps the stored parent, ZA-590) and its own save say nothing. It compares what it edits of the type as
stored when it loaded or last saved it. The question is `IUnsavedChangesPrompt` (scoped, replaceable: register your own after `AddZauberCms`); guards
asking for one navigation share its one question. A property editor reports a value through `ValueChanged` when the
person changes it: one that rewrites its value as it loads makes the page ask before it is left (Editors.md).

## State & events

- `AppState` (singleton, weak refs): subscribe in `OnInitialized` with a method group, unsubscribe in `Dispose`.
  Handlers run on the publisher's thread in every admin circuit → `await InvokeAsync(StateHasChanged)`.
  Who raises which event: [Services.md → AppState events](Services.md#appstate-events). Don't double-notify.
- `TreeState` (scoped per circuit): selected node, expanded nodes, `CurrentSection`, and an old shared child cache
  (`HasChildrenCache`, `ClearChildCache`) that the built-in content, media and content-type trees no longer use.
- **A section tree follows the page shown (ZA-369, D262).** On every navigation (a click in the tree, Back, a link,
  the address bar, a full page load) and after an editor kept one (Keep editing, `TreeState.OnNavigationKept`), the built-in
  section trees select the node of the address shown and open the levels above it (`TreeState.NodeExpanded`, which
  Radzen expands as the tree renders): Content and Media read the item and open its `Path`, Structure opens a type's
  folders, Users, Settings and a `GenericTree` match a (top-level) node's `Url`, the recycle bins a binned item they
have loaded. A page with no node here (the section's start, a
  new item, an item in a recycle bin) leaves nothing selected and the other trees keep theirs. The node of the page
  shown does nothing when clicked again; a tree in a dialog (the Move panel's) leaves the section's selection alone.
  An item past a level's "Show more" is loaded into its level, selected and scrolled to (ZA-417, D321; "Tree data" above). `TreeAddressFollower` (`Trees`, public, ZP-180, D410) gives a tree the address, below
  the path base, unescaped and without its query, with whether it is still the latest (a navigation since, or the tree
  disposed, wins); `IdAfter(path, prefixes)` reads an item's id from it and `IsPage(path, url)` matches a node's
  `Url`. A tree that matches the address against nodes it loads after its first draw follows it again once they
  are in (`FollowShownAsync`: the recycle bins after their first load, ZA-560; a `GenericTree` matches nodes its
  caller gives it later). A plugin's tree that opens pages uses it the same way ("Tree data" above has an example), or
  is a `GenericTree` of nodes with a `Url`. A save of a page does not
  add a history entry: a new page's address replaces the create form's (`replace: true`, as Umbraco's workspace
  replaces its "create" route), a saved one stays where it is.

## Styling

The admin is Radzen's free **Standard** theme (`standard`, dark `standard-dark`; no WCAG file, D505) under
ZauberCMS's design tokens (D506; the design system is `Docs/ui-ux/UI-UX-GUIDE.md`, the token values
`Docs/ui-ux/tokens/tokens.json`). Its stylesheets, in this order (`App.razor`; guide §5.2):

1. Radzen's theme (`RadzenTheme`), light or dark as the theme cookie says.
2. `wwwroot/css/zauber-theme.css`: the tokens (`--zauber-*`, light under `:root`, dark under
   `:root[data-zauber-theme="dark"]`), the `--rz-*` variables set from them, and a small selector layer for what
   Radzen's variables cannot reach. After Radzen's theme, so its `--rz-*` values win without `!important`. The token
   block is generated (`Docs/ui-ux/tokens/src/build_tokens.py` writes `Docs/ui-ux/tokens/overrides.css`) and copied
   in unchanged; `ThemeGuardTests` checks it against `tokens.json`.
3. `wwwroot/css/zauber-components.css`: ZauberCMS's own classes (the shared layout classes below; later the composed
   header, tree rows, workspace band, footer and cards).
4. The scoped bundle (`*.razor.css`). The validation styles are in the two files above (R1.5: `validation.css` is
   gone).
5. The property editors' and plugins' stylesheets last, so they can use the tokens.

There is no Tailwind build: it left the admin in R1.6. No `!important` and no raw colour or size outside the token block: a value with no token is added to
`tokens.json` first (guide §5.5). A `.razor.css` uses `var(--zauber-*)` and `var(--rz-*)` values only.

**Light and dark.** The header's toggle is kept in the cookie `ZauberAdminTheme` (Radzen's `CookieThemeService`, a
year), and `App.razor` reads it before the page is drawn, so a full page load keeps the dark theme without a light
first paint (ZA-319, D204; per browser). It gives `RadzenTheme` the theme and writes `data-zauber-theme="light"` or
`"dark"` on `<html>` in the same render; the toggle sets the attribute again with one script call
(`wwwroot/js/admin-theme.js`, from `SectionLayout`), so the tokens change without a reload. Outside the admin the
attribute is written only as `dark`, for a browser whose admin was left dark: the account pages and ZauberCMS's
fallback views load `zauber-theme.css` and follow it; a site page that does not load it is unchanged.
`AdminTheme` (public) names the pair (`AdminTheme.Light`, `AdminTheme.Dark`); `AdminTheme.FromCookie` maps a cookie
written on the old material theme (`material` → `standard`, `material-dark` → `standard-dark`, anything else →
`standard`), and `App.razor` writes such a cookie again with its new value, because `CookieThemeService` reads the
browser's cookie when the circuit starts and would set the old theme back. The contrast comes from the tokens,
measured on Standard without Radzen's WCAG file (`Docs/ui-ux/contrast.md`); turn `Wcag` on only after measuring
again.

**Shared layout classes** (`zauber-components.css`), in place of an inline `Style=` or a Tailwind utility where they
fit; a one-off layout goes in the component's `.razor.css`, and a `RadzenStack` takes `Gap="var(--zauber-space-N)"`:

| Class | For |
| --- | --- |
| `zauber-full-width` | a control, stack or button as wide as its container |
| `zauber-row` (+ `zauber-row-between`, `zauber-row-wrap`) | a flex row, items centred, `space-2` gap (ends apart; wrapping) |
| `zauber-stack` | a flex column, `space-2` gap |
| `zauber-center` | content centred both ways (a spinner, an icon box) |
| `zauber-grow` / `zauber-no-shrink` | a flex child that takes the room left (and may shrink) / keeps its size |
| `zauber-truncate` | one line, cut with an ellipsis (the full text in `title` or the accessible name) |
| `zauber-visually-hidden` | read by screen readers, not shown |
| `zauber-listbox` | a `RadzenListBox` of choices: full width, `size-listbox` high (256px), the list scrolls inside |
| `zauber-gravatar` | a person's small round picture beside their name |
| `zauber-plain-button` (+ `zauber-tree-button`) | a `<button>` or `<a>` that looks like the content it holds (a row, a card, a swatch); as wide as its row |
| `zauber-height-5`, `-6`, `-8` / `zauber-max-height-6` | a box that scrolls inside, in 64px (`space-10`) steps: a picker's lists, a map, a rich text editor / a list of choices |
| `zauber-field-narrow` | a field as wide as its row up to 400px |
| `zauber-cell-wrap` | a grid cell's text that wraps (Radzen's cells do not) |
| `zauber-media-thumb` | an image's small copy in a row or the media tree |
| `zauber-swatches` + `zauber-swatch` (`-remove`) | colours to remove (the colour theme picker's settings), each a plain button holding a swatch (its colour in `--zc-swatch-colour`); the editor's own are `zauber-colour-swatch` buttons (R3.17) |
| `zauber-icon-chooser` | the icon button beside a name (with `zauber-type-icon`), in a control's border |
| `zauber-drag-handle` | a row's drag handle |
| `zauber-intro` | a side panel's or dialog's lead paragraph, `space-3` above what follows |
| `zauber-lead` | a line that introduces a list or a part, `space-2` above it |
| `zauber-field-hint` | a hint or warning under a field, `space-1` below it |
| `zauber-loading` | a spinner's box while a part loads (with `zauber-center`) |
| `zauber-tree-top` | "The top level" above a tree in a panel |
| `zauber-picker-actions` | Add (Replace, Sort) under a list or a picker: a wrapping row, `space-3` under the list |
| `zauber-show-more` | "Show N more" under a list |
| `zauber-sort-by` | "Sort by" and its buttons above the rows (`space-4`) |

The step classes (`zauber-intro` to `zauber-sort-by`) come after the type roles in the file, so they win over a
role's `margin: 0` on the same element (`zauber-help zauber-lead`). A value set from code on one element (a swatch's
colour, a crop's position) is a component property, `--zc-<component>-<name>`, never a `--zauber-*` name: those
are the design tokens, and each one is in `tokens.json`.

**For a plugin:** a page in the admin's layout gets all of this. A plugin's stylesheet (an editor's `Styles`, or a
link of its own) loads after ZauberCMS's, so it can use `var(--zauber-*)` and its rules win a tie. A plugin page
with a layout of its own links `_content/ZauberCMS.Components/css/zauber-theme.css` and `zauber-components.css`
after `RadzenTheme`.

**No Tailwind, no build step.** The admin has no utility-class CSS (R1.6: `admin.css`, `Tailwind/input.css`, the
`npm run site-css` script and the npm manifests are gone). Layout comes from the shared classes above, a component's
own `.razor.css` (token values only) and a `RadzenStack`'s `Gap`; type and colour from the roles below and the theme.
A plugin page that used Tailwind's utilities from `admin.css` (`flex`, `p-4`, `grid-cols-2` …) uses these instead,
or ships its own stylesheet.

## Typography and page layout (Roadmap D360–D366, D507)

The owner's rule (2026-11-28): consistent fonts and UI through everything, the admin, its side panels, the account
pages and the installer. Umbraco's back office gets this from one design system (UUI: type tokens, one workspace
header, boxes with headlines, one sidebar-modal headline, one property layout); ZauberCMS's is a small layer on
Radzen's theme, so a plugin's page looks like a core page without trying.

**One family, seven roles** (D507; UI-UX guide §4.3). The family is **Inter Variable**, which Radzen.Blazor ships
(`_content/Radzen.Blazor/fonts/InterVariable.woff2`, declared by `@font-face` in `zauber-theme.css`;
`--zauber-font-sans`, which sets `--rz-text-font-family`), on `body` too, so a plugin page with a layout of its own
has it. The sizes are seven type tokens in `zauber-theme.css`, each a weight, size and line height
(`--zauber-type-label: 500 14px/20px`): a rule sets `font: var(--zauber-type-label) var(--zauber-font-sans)`, since a
`font` shorthand needs the family. Nothing else sets a font size or line height (`No_font_size_outside_type_tokens`);
an icon's glyph is `--zauber-size-icon` (20px) or `--zauber-size-icon-sm` (18px, in buttons, tree rows and menus).
The role classes are in `zauber-components.css` (`App.razor` and the account layout load it):

| Class | Token | Size / weight | For |
| --- | --- | --- | --- |
| `zauber-display` | `type-display` | 24px / 600, title colour, -0.015em | a workspace's name |
| `zauber-page-title` | `type-title` | 18px / 600, title colour | a page's h1, a side panel's or dialog's title |
| `zauber-box-title` | `type-heading` | 15px / 600, title colour | a card's headline (`AdminBox`), a dashboard part |
| `zauber-group-title` | `type-heading` | 15px / 600, title colour | a group of fields in a box or a side panel |
| (the page's body) | `type-body` | 14px / 400 | text, values, tree rows; buttons at 500 |
| `zauber-label` | `type-label` | 14px / 500, title colour | a field's name (`PropertyInfo`) |
| `zauber-help` | `type-small` | 13px / 400, secondary colour | a field's description, a sentence that explains |
| `zauber-meta` | `type-small` | 13px / 400, secondary colour | an alias, "Last updated", a count |
| `zauber-caption` | `type-caption` | 12px / 600, secondary colour, +0.01em | a group's caption in the sidebar, a column's header |

Also `zauber-code` (`--zauber-font-mono`, the system monospace: code, a GUID, a pattern, a path),
`zauber-tabular-nums` (dates, counts, sizes, IDs), `zauber-icon-sm` (a 20px icon beside text, in place of an inline
size) and `zauber-icon-muted` (an icon quieter than its name). Sentence case everywhere, no letter-spaced capitals.
A site retheming the admin sets the `--zauber-*` tokens (or Radzen's `--rz-*` ones) in a stylesheet that loads after
`zauber-theme.css`.

**The parts** (`ZauberCMS.Components.Shared`, public; Roadmap D361):

- **A page** starts with `<AdminPageHeader Title="…" Icon="…" Description="…">` and its `Actions` (Create, Add, the
  item's `EntityActionsMenu`) at the end of the same row: the title is the page's `<h1>` (Umbraco's workspace
  header). An editor gives its name box as `TitleContent`; its `Title` is then the h1 for screen readers only.
  The shapes in use (Phase 10ui-2c, D390, D391): the lists (the content list view, R3.16; Languages, Dictionary and
  the audit log, R7.2–R7.4; Redirects and Sitemaps, R7.5; a role's users, R7.6) are the **list pattern** (guide §6.5;
  no list is left on the old shape, the grid in an `AdminBox`, ZA-1220): the workspace header band
  (`.zauber-ws-head`: the icon tile, the title as the h1, Create in `.zauber-ws-actions`), one toolbar filter
  (`.zauber-list-search`, filtered on the server after 500 ms; Settings builds the grid filter string with
  `SettingsFilters.Contains`, the typed text a literal), then `.zauber-list-table` (named with the title, sortable
  headers as `.zauber-list-sort` buttons with `aria-sort`) and at 768px and below `.zauber-list-stack`, a row's actions
  in its "…" (`SettingsRowMenu` in Settings: "Actions for {0}", Delete in red after the title row, the focus to the
  next row's "…" after a delete), the empty and no-match states (`AdminEmptyState`, Clear filter) and the
  `.zauber-list-pager`; at 768px and below "Show N more", and a list that loads again (a change made anywhere, a
  row's panel closed, a row deleted) reads every page it shows, from its first row, in one query (`ListPages`), so
  the rows Show more added stay and the focus stays on them or goes to the next row (ZA-1213, ZA-1217); a date in a list that is read as a time is `AdminDateText` ("Today, 09:12"); a **section's start page** has
  the section's name, Create in `Actions` and its dashboards as tabs in one `AdminBox` (`SectionDashboards`), each
  dashboard's parts headed `AdminHeading` (h2); an **editor** (the content type, role and user pages) puts the header
  inside its `EditForm` (Enter in the name box saves, the name's message shows under it; the summary stays first).
  A content type's `TitleContent` is the icon, the name field with the alias at its end, and the description; its
  `Actions` are the workspace views (Design, Structure, Templates, Settings; a folder has Settings only) and the
  item's `EntityActionsMenu` last (D441), Delete among its items (D473). Add tab, Edit tab, Reorder and Add property
  are on the Design view, Add property at the end of that row. A role or user page keeps its tools (Update roles,
  Change password) in `Actions` with the menu last. The rest of an editor is one `AdminBox` ending in
  `AdminFooterActions`. An editor opened for an item that is not there says so and goes back to its section once the
  page is drawn (`OnAfterRender`: a navigation in the circuit's first render reloads the browser's page, and a
  notification shown before it is lost; D442).
- **A section of a page** is an `<AdminBox Headline="…">` (a Radzen card; `HeaderActions` at the end of the
  headline's row; `HeadlineLevel` when it sits deeper than under the page's h1). Umbraco's `uui-box`. With `Body`
  (`AdminBoxBody.Rows`, `Padded` or `Flush`) it is the one editor surface's card (UI-UX guide §6.14, RV-223): no
  padding on the card, its head (the headline, `HeadlineAfter` inside the heading such as a badge, a line under it in
  `Text` or as markup in `TextContent`, then `HeaderActions`) over a hairline, then the body: rows of `EditorRow`
  (`Rows`), text or terms (`Padded`) or a list to the card's edges (`Flush`). `HeadlineId` names the card for an
  `aria-labelledby`. Every card has its 1px divider edge (ZA-891). The content workspace's Info view and Your account
  are built of it.
- **A heading anywhere else** is `<AdminHeading Role="AdminHeadingRole.Group">`: the **role** is how it looks, the
  **level** (`Level`, 1–6; by default a page 1, a box 2, a group 3) is its place in the outline (WCAG 1.3.1, D150).
  Never a raw `<h1>`–`<h6>`, Radzen's `TextStyle.H1`–`H6` or `DisplayH*` (Material display sizes that follow the
  window's width), a Tailwind `text-2xl font-bold` or a bold `div`.
- **A side panel's** title is the title it is opened with (`OpenSidePanel("…")`): the dialog's `<h2 class="bm-title
  zauber-page-title">` (D362), under the page's h1. Its groups are `AdminHeading Role="Group"` (h3). Never a heading of
  page or box size inside a panel. The panel has its own surfaces (R3.1): the header and footer `color-surface`, the
  body `color-canvas`, in both themes (not the dialogs' `color-surface-raised`).
- **A field** is an `EditorRow` with a `PropertyInfo` (label, alias, description: the label, meta and help roles;
  `Required` adds the drawn star and ", required" for screen readers). `EditorRow` is the property row of the one
  editor surface (UI-UX guide §6.14, R3.5): the label in the 240px column (`size-label-column`), the editor beside it,
  the row's actions (`RightColumn`) at the end, a hairline between rows (`.zauber-prop`). Its outer element is a
  container, so a row narrower than 700px stacks the label above the editor (RV-19), and every row does at 768px and
  below; `FullWidth` puts the label above and the editor across, SEO's row too (Umbraco's label on top: no editor
  hides its label, RV-256). The old column sizes (`LeftColumnSize`,
  `CentreColumnSize`, `RightColumnSize`) are obsolete and ignored.
- **A property editor** is drawn inside that field, so it uses the same roles: a hint under its input in the help
  role, a fact in the meta role, its own dialogs with the panel title and `AdminFooterActions`; its settings panel
  is a form ending with `<AdminFooterActions SaveSubmitsForm="true" Cancel="…"/>` ([Editors.md](Editors.md)
  "Settings round-trip", D380, D465).
- **Save and Cancel** go at the bottom in `<AdminFooterActions Save="…" Cancel="…">`: Save is the primary button
  (`ButtonStyle.Primary`, `Variant.Filled`) with `general_save` and no icon (the mock-ups' Save, RV-111), Cancel the secondary one
  (`ButtonStyle.Base`, `Variant.Outlined`) with `general_cancel` (UI guide §6.1, R1.4: `ButtonStyle.Success` is only
  the content editor's Save and publish); other
  buttons go in its content, before them, and a `Breadcrumb` at the start (Umbraco's workspace footer: the content
  editor's pages above, the media item's folders above, ZP-211). Its last crumb, the item open, is a
  `RadzenBreadCrumbItem` with `Text` (and the full name as its `title`): Radzen marks that label as the current page
  (`aria-current="page"`), which the theme draws in the title colour at 500, as the mock-ups draw it; a crumb that is
  not a page and not the last (the type page's tree caption) is the item's content, never its `Text`, which Radzen
  would mark as a second current page (ZA-1341). At 768px and below a `RadzenBreadCrumb` there is
  not shown, so the footer is its buttons (UI guide §7.3); anything else in that slot (a block's Published switch)
  stays. The footer is sticky at `z-sticky`, over the page's own sticky parts (a grid's header). Save shows its own
  work (`AdminStateButton`, R3.3, mock-up `s12-g`): "Saving…" at once, `aria-busy` and `aria-disabled` but never
  `disabled`, so the focus stays on it, with Cancel disabled; given `SaveAsync` (a `Func<Task<bool>>`, true when it
  saved) it then shows "Saved" for 2 s, while `Save` (no outcome, a panel that closes on save) goes straight back to
  idle, as a refused or failed `SaveAsync` does. A form's submit Save shows busy through `IsBusy`. A form whose
  Save is its submit button (`OnValidSubmit`) gives `SaveSubmitsForm` (the content type, role and user pages): the
  footer's Save is then the form's submit button. **Ctrl S** (R3.7; RV-163): a page's footer (not a side panel's)
  with a Save shows "Ctrl S to save" before its buttons and Ctrl S (⌘ S) presses that Save, as Umbraco's workspaces
  do (`AdminFooterActions.razor.js`): the focused field's value is sent first, and the focus is kept through the
  reload of an editor that draws its fields again (ZA-821); a key held down saves once. Never while a side panel or
  a dialog is open over the page, and not from a field in its own frame (a TinyMCE box keeps the browser's Ctrl S). A
  footer whose Save is in its content (the content workspace's, beside Save and publish) marks that button
  `data-zauber-save` and sets `SaveShortcut="true"`; one whose Save is not its page's save (the upload box) sets
  `SaveShortcut="false"`.
- **A side panel that edits something is a form** (D443, ZP-231; Umbraco's sidebar modals end with Close and
  Submit): `<form @onsubmit="Save" @onsubmit:preventDefault>` round its fields, ending in
  `<AdminFooterActions SaveSubmitsForm="true" Cancel="@(() => BlazoredModal.RequestCloseAsync())"/>`: Save is the
  form's submit button, so Enter in a box saves, and Cancel goes through the panel's "Discard unsaved changes?". No other
  button in it is `ButtonType.Submit` (it would save the panel), and a panel that saves through a service saves once
  at a time (a `_saving` flag). Enter in a Radzen list box's filter box filters and sends no form
  (`wwwroot/js/admin-accessibility.js`, for every admin form: an editor page's `EditForm` too). Something a panel
  deletes at once, not on Save (Culture and hostnames' stored domain), asks first, by its name, with the admin's confirm and a red Delete (ZA-596, R3.16). Every editing panel of Structure, Users, Settings, SEO, Content's dialogs and the
  shared ones is (Sort, Change alias, Validation, Create language, Dictionary item, Add tab, Move, Change password,
  Update roles, Copy, Culture and hostnames, Public access, Add redirect, New sitemap), and those of Editors and Media
  (D465): every property editor's settings panel, the link panel (`ContentLinkDialog`, its two tabs), the navigation
  editor's item and Sort panels, Move media and Create folder (R6.4). Upload media is no form since R6.2: it uploads on
  drop and its panel has Close only (`MultipleMediaUpload.ShowClose`, "Media" above). Not forms: the panels that change nothing on Save (a media pick's
  crops, which apply as they are made and close with Done; the tag manager, which saves each change at once; the
  choosers).
- **A message** is a `TailwindAlert` (the name is kept; its colours are the theme's, `.zauber-alert`; its icon the
  tone's Material Symbols glyph, `error`, `check_circle`, `warning` or `info`, ZA-1010), or Radzen's notifications.
- **Colours** are the theme's: `--rz-*` tokens, Radzen's `rz-color-*` and `rz-background-color-*` classes, never
  Tailwind's palette (`text-gray-500`, `bg-red-50`) or a hex, `rgb()` or named colour, so the dark theme works. A
  `var(--rz-…, #fallback)` is allowed. Links are the accent's text colour (`--rz-link-color` from
  `--zauber-color-accent-text` in `zauber-theme.css`, D506): one accent. The admin and the account pages load Radzen's Standard theme, without its WCAG file (D505).
- **Only class names that exist:** Radzen's utilities (`standard-base.css`: `rz-p-2`, `rz-color-success`,
  `rz-text-align-center`) or `zauber-*`; Tailwind's utilities are gone (R1.6). Bootstrap names (`text-muted`,
  `d-flex`) and invented `rz-*` ones do nothing here.
- **Buttons** (D372): Save and Cancel as above. On a content page, Save (a draft, outlined, Base) sits beside
  Save and publish (Success); Unpublish is that button's menu, not a button of its own. A page's main action (Create)
  is `ButtonStyle.Primary`, filled, at the end of its header; every other action of a page or a box (Actions, Edit,
  Refresh, Add …) is `Variant.Outlined` with `ButtonStyle.Base`, the Actions button's look; a grid row's actions and a
  property row's move, settings and delete are `Variant.Text`, small; Close is Cancel's look. No colour for an
  action's kind (Secondary, Info, Warning, Danger): it reads as a status.
- **An editor that also opens in a side panel** (the content editor, the media form; D370) gives the page its header
  and its box itself (the content editor its workspace, below); in a panel it draws no box, no h1 and no Actions, the panel's title being its heading (the
  content editor keeps its name box at the top, the media form starts with its tabs). It tells by the cascading
  `BlazoredModalInstance`, which only a panel gives. A site page that shows either one outside a panel gets that
  header and box too.

**The content and content-type workspaces.** A content page is the workspace of UI-UX guide §6.14 and §7.3 (R3.4,
R3.5; `.zauber-ws`): it fills the page's body, which neither pads nor scrolls it. The **header band** is one 64px row:
Back (to the parent page, to the Content section's start for a page at the top level, or to the recycle bin's page for
a page in the bin; "Back to {name}", RV-100, RV-247), the type's icon on its tile, the name (borderless, `type-display`; a long name ends in an
ellipsis and its box's tooltip is the whole name), the status (a badge: Published, Published, with changes, or Not
published; then "Unsaved changes" while there are edits, RV-102), then Content | Info as a select bar (radios, not
tabs) and the page's `EntityActionsMenu`. The content type's tabs are underline tabs inside the band, under that row,
each with its error count; Info has none. The **canvas** under the band scrolls: the summary and a binned page's notice,
then one card per tab (`.zauber-tabcard`, its rows `EditorRow`s; groups are visual only, L-2), the selected tab's shown
and labelled by its tab (RV-101). A row shows the property's name, a star when it is required, and its description;
not its alias (RV-103). **Info** (`ContentInfoView`; R3.10, R3.11, R3.20; mock-ups `04`, `c06`, `c07`) is two columns,
Umbraco's `1fr 350px` (one column when the view is narrower than 700px, in reading order, RV-215, RV-221): on the left
**Links** (each address the live page has, as the front end finds it, its URL below the path base: on each domain of the nearest page at or above it
with domains, else on the site itself, with its language and Copy link; "This page is not published" when it is not
on the site; then each redirect whose To URL is the page, its code and date, with a "…" of Edit and Delete for users
who may open Settings, RV-216, RV-217) and the **version history** (`ContentVersions`: ten a page, newest first;
avatar, who, Draft or Published, "Version N · comment", the date; the newest is Current, the others have a "…" of
Compare and Restore; it reloads once when the page is saved or changed, on `AppState.OnContentChanged`, which a save
raises too, RV-218, ZA-973); on the right **General** (Status, Created
… by, Last updated … by, the content type as a link for users who may open Structure, Template when the type allows
views, the ID with Copy ID, RV-222) and **Page** (URL, Hide from navigation, Internal redirect), whose fields edit the
page the workspace saves. Compare opens the **version comparison** (`VersionComparison`, C07) in a side panel, which
loads there (skeleton, or the error with Retry): the two versions' cards, the field and property changes side by side,
a block list's changes by block, "No changes found between versions" when nothing differs, and Close with "Restore
version N" (RV-220). Restore, from the row or the panel, asks "Discard unsaved changes?" when the page has edits and
saves the version as the page's draft; it never publishes (RV-26). The edits go only once the restore (or Clear
changes) has worked (`ContentVersions.RestoredAsync`, before the editors reload): one that is refused or fails leaves
them on screen, still unsaved (ZA-974). At 768px and below the band wraps (Back and the
name, the status, then the views and Actions), the icon hides, the tabs scroll in their own box and every target is
44px. While the page loads (`c02-b`) the band keeps Back (to the Content section's start until the parent is read) and
the rest is skeleton bars, 300 ms into the load and for at least 300 ms: the cards are in an `AdminLoadRegion` and the
band's and footer's bars follow its `SkeletonChanged` (RV-160). A load that fails (the database down) shows the inline
error, "Content could not be loaded" with Retry, in that region, the band keeping Back and no footer; a block's panel
the same (ZA-971, RV-272). Only the cards and Info are the `EditForm`, inside that
region, so the band and the footer stay through a reload (a button's "Saved" keeps its 2 s). An address with no page
says so in place (`c02-c`, R3.4): `AdminPageState`, "Content not found" with "Go to Content", no band, no footer, no
toast and no redirect (RV-161). The **footer** (R3.6; `03`, `02d`, `c02-a`) is a 64px bar under the canvas: the
breadcrumb (the Content section, the ancestors as links, then the name as it is typed, ending in an ellipsis; RV-164),
"Ctrl S to save", Save (secondary) and Save and publish (the publish role), each an `AdminStateButton` ("Saving…",
then "Saved"; "Publishing…", then "Published"; the others disabled while one runs). Its ▾ holds only real items,
Clear changes when a saved draft sits over the published page (R3.21) and Unpublish last when the page is published,
and is left out when it has none (a new page, or one never published with no draft); the menu opens upward at the
end of the button, and is a menu button by keyboard: Alt+Down on Save and publish or Down/Up on the ▾ open it, Down
and Up move, Escape closes it and gives the focus back to the ▾ (`ContentEditor.razor.js`; RV-162). Save and preview
(R3.12, `c17-a`) is the first action, tertiary, with its tooltip and Ctrl Shift P: the click opens the page's named
preview tab in the browser at once (`ContentEditor.razor.js`, so a popup blocker allows it), the save then shows the
draft there, and a refused save closes the tab while it is still empty (RV-228). Ctrl Shift P typed in a field keeps
the focus there through the save, as Ctrl S does (`keepFocus`, ZA-968). In a side panel (the list view's Edit) the
keys do nothing, so the button neither says them (`aria-keyshortcuts`) nor shows them in its tooltip (ZA-967). Publish with descendants… (R3.13) is
the ▾'s first item, so the ▾ shows on every saved page; it opens our confirm, kept open for the progress and the
summary (RV-227). A refused save shows the summary of its problems and no toast (R3.8); a Save and publish refused
because a page above isn't published says so in the "Not saved" toast (RV-225). At 768px and below the footer is
Save and preview (an icon), Save and a full-width Save and publish. A block's side panel (P4, [BlockListEditor.md](BlockListEditor.md) §3) has no name box: its header holds the breadcrumb (page › block › block) and level chip, the block's label ("Add {type}" when new), the Content | Settings view bar when its type has a settings type (R4.10d), and the element type's tabs in the header band; its footer holds Published, "Kept until you save the page", Cancel and Done (primary). A content type's name field holds the alias at its end (a lock and the alias). Design,
Structure, Templates and Settings, then Actions, are the end of that row. Design is the property tabs: each property
is a row of its name and alias, the editor, and its move, settings and delete; the description and switches sit
under the name. Structure is allow at root, allowed children and list view. Templates is the allowed views.
Settings is compositions, whether it is an element type, and for an element type the preview image and block label,
then created and last updated. A folder has Settings only. The same publish state is a mark on a content-tree row
and a column on a list view.

**A plugin page** uses the same parts and classes: it references `ZauberCMS.Components`, gets `zauber-theme.css` and
`zauber-components.css` with the admin's layout, and needs no Tailwind build. A plugin with a layout of its own links
`_content/ZauberCMS.Components/css/zauber-theme.css` and `zauber-components.css` itself, after `RadzenTheme`.

**The account pages and the installer** follow the same look (D364, D365, D507; R8.4, R8.5): the default account layout
(`Pages/BlankLayout`) loads Radzen's Standard theme (`RadzenTheme`, D505; light, or dark when the admin was last left
dark in that browser: `App.razor` writes `data-zauber-theme="dark"` on `<html>` then), `zauber-theme.css`,
`zauber-components.css`, `account.css`, `ZauberCMS.Components.bundle.scp.css`, and the progressive-enhancement
Show password script (`js/account-password.js`), nothing from a CDN. It draws a two-column split layout — the bundled
decorative `img/hat.jpg` (`alt=""`, hidden at `≤768px`) in `.zauber-account-art` on the left beside the 560px
`.zauber-account-card` on the right, with the Zauber mark, labels above each box, and Radzen's text boxes and buttons.
ZauberCMS's own fallback views (`NotFound404`, `MissingView`, `NewSite`) and the static IP allow-list refusal page
(`AdminAddressRefused`, R8.6) use the same layout. The installer (R8.5, [Installer.md](Installer.md)) writes the same
design tokens and font family into its inline stylesheet, serves Inter Variable itself, and uses a rail-and-sheet layout
whose dark mode follows `ZauberAdminTheme` or `prefers-color-scheme: dark`.

**A site's own account layout** (`Zauber:Identity:AccountLayout`, an `IAccountLayout`) is its own: the account pages'
markup has no Bootstrap classes since Phase 10ui-1 (`rz-textbox`, `rz-button rz-primary`, `zauber-label`,
`zauber-alert`, `zauber-account-*`). To give them the default split look, link the stylesheets (including
`ZauberCMS.Components.bundle.scp.css` for scoped account page styles such as `AdminAddressRefused.razor.css`) and
`js/account-password.js` (for the Show password toggle), and wrap the body as `BlankLayout` does; `zauber-theme.css`
and `account.css` set the page's `body` (type, colours; `account.css` also its margin), and most of `account.css`
applies inside `.zauber-account`:

```razor
<HeadContent>
    <RadzenTheme Theme="standard"/>
    <link rel="stylesheet" href="@Assets["_content/ZauberCMS.Components/css/zauber-theme.css"]"/>
    <link rel="stylesheet" href="@Assets["_content/ZauberCMS.Components/css/zauber-components.css"]"/>
    <link rel="stylesheet" href="@Assets["_content/ZauberCMS.Components/css/account.css"]"/>
    <link rel="stylesheet" href="@Assets["_content/ZauberCMS.Components/ZauberCMS.Components.bundle.scp.css"]"/>
    <script src="@Assets["_content/ZauberCMS.Components/js/account-password.js"]" defer></script>
</HeadContent>
<main class="zauber-account">
    <div class="zauber-account-art" aria-hidden="true">
        <img src="/images/sign-in.jpg" alt=""/>
    </div>
    <div class="zauber-account-card">@Body</div>
</main>
```

A site can replace the art image, override `.zauber-account` to drop the split, or style those classes in its own
stylesheet. A status message says its kind ("Error:") in words hidden by its own style, so it stays hidden without
Radzen's theme.

**The guard** (D366, D406): `tests/ZauberCMS.Components.Tests/Admin/TypographyGuardTests` scans the admin's `.razor` and
`.razor.css` files (`Admin`, `Editors`, `Seo`, `Shared`, `ContextMenus`, `Trees`, `Modal`; the account pages for the
rules that fit them) for an inline font style, a raw heading, Radzen's `TextStyle.H*`/`DisplayH*`, a Tailwind type or
colour utility, a hard-coded colour and a class nothing defines (in a stylesheet the page's layout loads: the admin's
`wwwroot/css` but `account.css`, the account layout's all three; a `.razor.css`, a `.razor`'s `<style>`, Radzen's
theme, or a name a script uses), and checks that `App.razor` links `zauber-theme.css` and `zauber-components.css` and
the account layout loads nothing from a CDN. `No_font_size_outside_type_tokens` (D507) reads every stylesheet of
ZauberCMS's (`wwwroot/css`, every `.razor.css`, a `.razor`'s `<style>`): a `font` only from a `var(--zauber-type-*)`, a
`font-size` only from a `var(--zauber-*)` token, a component's size property that falls back to one
(`var(--zc-picker-item-icon-size, var(--zauber-space-6))`) or `inherit`, no `line-height` in a length.
`ThemeGuardTests` (D506) keeps `zauber-theme.css` and `zauber-components.css` free of `!important` and raw values.
The design system's rules are part of the same guard (`TypographyGuardTests.DesignSystem.cs`, UI redesign R1.7, the
UI-UX guide §2 rule 6, §5.4, §6.1), over the admin's `.razor`, `.cs`, `.razor.css`, `.razor.js`, `wwwroot/css` and
`wwwroot/js`, the account pages, the site fallback pages and the installer's pages: no `!important`; no inline style
(`style`, `Style`, a builder's or an attribute dictionary's `"style"`, a dialog's or notification's `Style`, a
`<style>` element) but one that only sets component custom properties, each declaration written out in the attribute
(`style="--zc-code-editor-height: @(Height)px"`, RV-52; never `style="@SomeStyle"`, which the guard cannot read; a
value a page may leave out is `initial`, which leaves the property unset so the stylesheet's `var()` fallback
applies); no `IconStyle.Light` (ZA-670: an icon that steps back is `zauber-icon-muted`); no Tailwind utility and no `rz-p-*`/`rz-m-*` in a class (markup,
a C# class string, a script's `classList`/`className`, a stylesheet's `@apply`, and no `@tailwind` or `theme()`
in a stylesheet); a `RadzenStack`'s or `RadzenRow`'s
`Gap` a space token; no raw hex or `rgb()`/`hsl()` colour, a `var()` fallback included, outside `zauber-theme.css`'s
token block; every button a role of the vocabulary (Primary+Filled; Success+Filled for Save and publish only;
Base+Outlined; Base+Text; Danger+Filled or Danger+Flat+Lighter), Medium or Small, written with enum values the
guard can read, and an icon-only one named (`aria-label`, or `IconButton`'s `Label`); every `--zauber-*` a token of
`Docs/ui-ux/tokens/tokens.json`; every `var(--zc-*)` set (`--zc-…:`) in the same component's `.razor`, `.razor.cs`,
`.razor.css` or `.razor.js`, or, used in a shared stylesheet, there or inline in an admin component. A front-end
part a site renders (`Shared/BootstrapPagination.razor`) is not read. The few exceptions are the test's `Exemptions`,
each with its reason (the anti-spam field's and the status message's own hidden styles, which must work without a
stylesheet; the installer's stylesheet, written into its page before any static file exists; `IconButton`, which
passes on the role it is given; `ZauberLogo`'s public `Styles`), and
each must still allow something. `TypographyKnownOffenders.txt`
beside it stays empty (comments only): any offence fails, and so does an offence line in that file. A class that
styles nothing on purpose (a hook a script, a test or a site's stylesheet uses) goes in the test's short
`HookClasses` list with its reason. Set `ZAUBER_TYPOGRAPHY_ACTUAL` to a file's path to have the test write what it
finds there.

## Localisation (Roadmap D37, D90–D97, D170–D173)

Every text ZauberCMS shows (the admin, the installer, the account pages and its fallback site pages) comes from
`IStringLocalizer<ZauberText>` (`ZauberCMS.Core.Localization`), and ZauberCMS ships English. It is .NET
localisation, so it follows `CultureInfo.CurrentUICulture`: in the admin the signed-in user's admin language, else
`Zauber:AdminDefaultLanguage` (D180), on the account and site pages the request's culture. A site's own text (its
views, its dictionary items: `LanguageDictionary`, `EntryModel.LanguageKeys`) is content, not this.

**Each user's admin language (D180–D185).** Every back-office user picks one in "Your account" (and whoever may
change a user, on their page in Users; "Access" above). `IAdminLanguageService` (`ZauberCMS.Core.Languages.Interfaces`,
scoped, replaceable; the default is `AdminLanguageService`) lists them (`GetLanguages`): `Zauber:AdminDefaultLanguage`, ZauberCMS's English (`en`; not
apart from an English default), and every culture a scanned assembly has `ZauberText` translations for (its
satellite, `fr/MySite.resources.dll`, beside it; found once per server, so a new language pack shows after a
restart), each by its native name; a culture whose text the default already shows (its parent: `fr` under `fr-CA`,
an `en` that only rewords the English under `en-US`) is not listed apart. The choice is a culture name in the user's
`ExtendedData` (`AdminCulture.GetAdminLanguage`/`SetAdminLanguage`); `GetLanguageAsync(user)` gives it while it is
listed, else the default, through the cache (`User` prefix, cleared by every user save), and `CultureMiddleware`
(admin requests) and `AdminCultureCircuitHandler` (once per circuit) apply it, the culture as well as the UI
culture. A circuit keeps its language until the next full load. A plugin or language pack ships its translations
and nothing else; a site whose text is not in these files (its own localiser, step 6 below) overrides
`AdminLanguageService.TranslatedCultures` or registers its own `IAdminLanguageService` after `AddZauberCms`. Not
affected: the front end, the account pages, the installer (`Zauber:AdminDefaultLanguage`), and emails, written in the
sender's culture (D132, D184).

**How it works.** The texts are `.resx` files in a folder named `ZauberText`, one file per area. ZauberCMS's own are
`ZauberCMS.Components/Resources/ZauberText/<Area>.resx` (the admin's text) and
`ZauberCMS.Core/Resources/ZauberText/<Area>.resx` (Core's messages, the installer); they are the neutral (English)
files, embedded in the assemblies, so they ship in the packages. A key is looked up in the most specific culture
first (`fr-CA`, then `fr`, then the neutral files), and at each step in the site's entry assembly first, then in the
plugins in the order passed to `AddZauberCms(...)`, then in ZauberCMS's (`ZauberTextCatalog`, internal; every file is
read once). A key nobody has shows as the key itself and is logged once as a warning. Radzen's own text (a grid's
"No records to display.", its filter and pager, date pickers) comes through the same files: Radzen's key `X` is
`radzen_X` (`DataGrid_EmptyText` → `radzen_DataGrid_EmptyText`, Radzen's keys are in its `RadzenStrings`
resource); ZauberCMS ships no Radzen file, so a key nobody translated is Radzen's built-in English (D93).

**A site or a translator adds a language (D90).**

1. In the site project, or a plugin or language-pack class library that the site passes to
   `builder.AddZauberCms(typeof(SomeTypeInIt).Assembly)`, make a folder named `ZauberText` (`Resources/ZauberText/`).
2. Add a file per area with the culture in its name: `General.fr.resx`, `ContextMenus.fr.resx`, … holding the keys
   it translates, named as in ZauberCMS's English files (copy the file, translate the values, keep the `{0}`s). A
   key it leaves out stays English. The SDK builds them into a satellite assembly (`fr/MySite.resources.dll`),
   which a NuGet package ships too: no build chain beyond `dotnet build`. Name the file with a culture .NET knows
   (`da`, not `dk`; `en-GB`, not `en-UK`): the SDK builds a file named for any other into the assembly itself, and
   ZauberCMS does not use it and logs a warning naming it, so it never replaces the English (D162).
3. French is now in every back-office user's "Admin language" list (after a restart); set
   `Zauber:AdminDefaultLanguage` to `fr` to make it the default. The account pages use the request's culture, so they show French to a
   request in a culture the site has (`UseRequestLocalization`: the site's languages as they are now, so a language
   added in Settings > Languages is one without a restart, D161).
4. To change ZauberCMS's English wording, `General.en.resx` with the keys to change. A file with no culture
   (`General.resx`) changes a key in every language that has no translation of it.
5. Radzen: `Radzen.fr.resx` with `radzen_DataGrid_EmptyText` and the other keys it translates.
6. Texts kept elsewhere (a database, JSON): register an `IStringLocalizer<ZauberText>` of your own, as a singleton
   (Radzen's bridge holds it), after `AddZauberCms` (it replaces ZauberCMS's; registered before, ZauberCMS's is not
   added), and a Radzen `ILocalizer` if Radzen's text comes from there too. Radzen's bridge reads the `radzen_*`
   texts through its `GetAllStrings(true)`, once per culture: one that throws leaves Radzen its own English (a
   warning is logged), and the first of a name given twice wins.

A plugin with admin text of its own does the same with its own area: `ZauberText/MyPlugin.resx` (English) with keys
`myPlugin_*`, read with `IStringLocalizer<ZauberText>`, and a site or translator adds `MyPlugin.fr.resx`. (A plain
`IStringLocalizer<T>` of its own also works, but is not part of these layers.)

**Plural forms: a sentence with a count (D170–D172).** Such a sentence is a key per form, the form's name after an
underscore: the Unicode CLDR's plural categories `zero`, `one`, `two`, `few`, `many`, `other`. ZauberCMS's English
has `_one` and `_other` (`contextMenus_recycleBinItemsDeleted_one` "Successfully deleted one item from the recycle
bin.", `…_other` "Successfully deleted {0} items from the recycle bin."); its comment says "Plural form". `{0}` is
the count in every form, the sentence's other placeholders are `{1}`, `{2}`, … (a form may leave one out).

- **A translator** writes the forms the language has, which are CLDR's
  (https://www.unicode.org/cldr/charts/latest/supplemental/language_plural_rules.html): French `_one` (0 and 1),
  `_many` (a million) and `_other`; Polish `_one` (1), `_few` (2–4, 22–24, …), `_many` (0, 5–21, 25–31, …) and
  `_other` (fractions); Russian `_one` (1, 21, 31, …), `_few` (2–4, 22–24, …), `_many` (0, 5–20, 25–30, …) and
  `_other`; Arabic all six, `_zero` for 0; Japanese and Chinese only `_other`. English's `_one` is only 1, so it may
  leave the number out; where the language's one has other numbers too (0 in French, 21 in Russian), write `{0}`.
  `_zero` is CLDR's zero, not "a count of 0" in every language: Latvian's is 0, 10–20, 30, …, and English has none
  (0 is `_other`, "0 items"). A form the language does not have (`_few` in `ContextMenus.fr.resx`: French has
  none) is never shown, so when ZauberCMS reads the file it logs a warning naming the form's key, the file, the
  assembly and the culture, with the forms the language has (once per start, category
  `ZauberCMS.Core.Localization.ZauberTextCatalog`, D190). A file with no culture is English, so there only `_one`
  and `_other` are shown. A key that ends in `_zero`, `_one`, `_two`, `_few` or `_many` is a plural form.
- **Which text a count shows**: at each culture, most specific first (`fr-CA`, `fr`, then the files with no
  culture), the form of the count's category in that culture's language, then `_other`, then the key without a form
  (from a localiser or a file that has no forms for it; it is formatted as the forms are, the count `{0}`). Each is
  looked up through the layers in their order, so a site's `ContextMenus.en.resx` with only
  `contextMenus_recycleBinItemsDeleted_one` changes that one form and the other stays ZauberCMS's. The files with no
  culture are English, so English's rule chooses their form: a language with no translation shows English that reads
  right.
- **The rules**: `IPluralRules` (`ZauberCMS.Core.Localization`, `GetCategory(culture, number)`); the default,
  `CldrPluralRules`, reads the CLDR's `plurals.xml` (CLDR 49, every language CLDR has), which ships in ZauberCMS.Core
  as Unicode published it, under the Unicode License v3 (`LICENSE-Unicode.txt` in the package, whose licence is
  `MIT AND Unicode-3.0`). A culture is looked up by its name, then by cutting it short (`pt-AO` takes `pt`'s rule,
  `pt-PT` its own, as CLDR's plural data says), then `other`. A site with other rules registers its own as a
  singleton after `AddZauberCms`; to change one language, ask a `new CldrPluralRules()` for the others. The
  warning above takes a language's forms from the rules' `GetCategories(culture)`; rules that do not implement it
  (its default is every category) warn about nothing.
- **A localiser of a site's own** (step 6) implements `IPluralStringLocalizer` to choose the forms itself (one that
  wraps ZauberCMS's passes the call on to it); without it, `Plural` reads the forms through its indexer, by CLDR's
  rules for the current UI culture.
- **A plugin**: `L.Plural("myPlugin_filesImported", count, folder.Name)` with `myPlugin_filesImported_one`
  (`{0} file imported into {1}`) and `myPlugin_filesImported_other` (`{0} files imported into {1}`) in its English
  file.

Umbraco writes a count as a function in its language file (`numberOfItems: (count) => …`,
https://docs.umbraco.com/umbraco-cms/customizing/foundation/localization, "Using arguments"); a `.resx` file holds
text only, so the language's rule comes from CLDR and the translator writes one text per form, as i18next and ICU's
message format do.

**A status message on an account page** (the site's own pages too) carries its type, so a translated error still
shows as an error: `RedirectManager.RedirectToWithStatus(uri, message, ResultMessageType.Error, HttpContext)`, or
`RedirectToCurrentPageWithStatus(message, ResultMessageType.Error, HttpContext)` for the page itself (D173). The
overloads without a type stay, with ASP.NET's Identity template's rule: an error when the message starts with
"Error", which a translation breaks.

**Rules for ZauberCMS's code (D91, D92, D97).** Phase 10h's parts follow these literally.

1. **Key**: `area_name`. `area` is the file name with a lower-case first letter (`ContextMenus.resx` → `contextMenus_`),
   `name` is camelCase and says what the text means (`contextMenus_moveToRecycleBin`, `general_save`), not where it
   is. The `.resx` entry's name is the whole key. Keep today's English as the value, trimmed, without markup (split
   `<strong>Term</strong> - text` into two keys); fix an obvious typo.
2. **File**: the table below says which file a folder's text goes in. A key is in one file only. A part adds keys
   only to its own area files (it may create a new file for a folder it owns); `General.resx` is the shared
   vocabulary (buttons, labels, notification summaries): use its keys when the English is exactly the same, and
   put a missing word in your own area, not in General.
3. **Write the key as a string literal at the indexer**: `L["general_save"]`, never from a variable or constant;
   the guard test reads the literals.
4. **Placeholders**: one key per sentence, `L["contextMenus_deleteConfirm", page.Name]` with the value `Delete {0}?`
   and a `<comment>` naming each placeholder (`{0} = the page name`); numbered from `{0}`; never concatenate
   localised fragments or wrap localised text in `$"..."`. A comment that says where a text is shown helps the
   translator. **A sentence with a count** (a word in it agrees with the number: "1 folder was", "2 folders were")
   is read with `Plural`, the key a literal: `L.Plural("contextMenus_recycleBinItemsDeleted", count)`,
   `text.Plural("contextMenus_emptyMediaRecycleBinConfirm", count, usage)`. Its English is a key per form (below):
   always `…_other`, and `…_one` where English's one-item sentence differs (it may leave the number out); the count
   is `{0}`, the other placeholders `{1}`, `{2}`, …; the key itself has no text. A sentence with two counts takes
   its form from one and the other as a counted phrase of its own, a placeholder
   (`text.Plural("audit_oldRecordsDeleted", rows, text.Plural("audit_daysKept", days).Value)`), as the media-usage
   sentences do. A count of a total ("4 of 13 pages", a counter's "46 of 70 characters") takes its form from the
   total, which the noun follows: the total is the count, `{0}`, the other number `{1}`
   (`L.Plural("editors_characterCountLabel", max, typed)` with "{1} of {0} characters"); the guard refuses an English
   "{0} of {1} pages" that has no forms (ZA-986). Never "item(s)" (the guard refuses it) and never a key chosen in
   code by `count == 1` (D170, D172; D160's `…One` keys are the `_one` forms now). A number that is not a count of
   things (a version, a size in px) is a plain placeholder.
5. **Razor**: every component in ZauberCMS.Components has `L` (`@inject IStringLocalizer<ZauberText> L` in
   `ZauberCMS.Components/_Imports.razor`): `Text="@L["general_save"]"`, `@L["dashboards_recentActivity"]`, and
   `L["..."]` in `@code`. `L[...]` is a `LocalizedString`, which converts to `string`; write `.Value` where the target
   is `object` or a `var` that must be a string. Core's installer components add the same line to their own
   `_Imports.razor`.
6. **A type discovery builds** (`ExtensionManager.GetInstances`), whose text is read from that instance, gets the
   localiser **by constructor**: such an instance has no `[Inject]` properties. That is `ISection.Name`,
   `ISectionDashboard.TabName`, `ISectionNavGroup.Heading`, `ITreeContextMenu.Text`, `ISectionNavGroupAction.Text`,
   `IDataListSource.Name`/`Description`, `IContentProperty.Name`/`Description`, an SEO check's text. In a `.cs`
   class: `IStringLocalizer<ZauberText> text` as the last parameter of the primary constructor,
   `public string Heading => text["sections_contentGroup"];`. In a `.razor` component: a constructor in `@code`
   (Blazor builds components with constructor injection too), the markup still uses `L`:
   ```razor
   @code {
       private readonly IStringLocalizer<ZauberText> _text;
       public MainContentDashboard(IStringLocalizer<ZauberText> text) => _text = text;
       public string TabName => _text["dashboards_latestContent"];
   }
   ```

   A built-in property editor also keeps its parameterless constructor (an RTE toolbar item its `(IModalService)`
   one), for code that reads only its alias or type (`new TextProperty().Alias`): it passes `EditorText.English`
   (ZauberCMS's English) to the localising one, which is marked `[ActivatorUtilitiesConstructor]` so discovery and
   Blazor choose it; an editor's `Name` and `Description` keep their setters, and a value set wins (D120).
7. **Toasts**: `NotificationService.ToastMessages(result.Messages, L)` (the title is the message's type in the
   admin's language); a toast of your own: `ToastSuccess(L["..."])` and the other kinds ("Dialogs, confirms,
   notifications" above); Radzen confirms:
   `new ConfirmOptions { OkButtonText = L["general_yes"], CancelButtonText = L["general_no"] }`.
8. **Core messages (D92)**: a Core service, validator or check that builds text shown to a person injects
   `IStringLocalizer<ZauberText>` (the last constructor parameter: a constructor change for the v5 release notes)
   and writes the text there, `result.AddMessage(text["content_saved"], ResultMessageType.Success)`. Its keys are in
   Core's file of the area (`ZauberCMS.Core/Resources/ZauberText/<Area>.resx`): Core's code uses Core's keys only (it
   runs without Components' files). `HandlerResult` and `ResultMessage` carry the text, already in the caller's
   culture, as before: no keys, no API change. An `IValidate<T>` takes it by constructor (rule 6); FluentValidation:
   `.WithMessage(_ => text["…"])`, so each call reads the current culture. Static helpers take it as a parameter;
   `SaveChangesAndLog`'s messages come from the `ExtensionManager` it is given (`ExtensionManager.Text`, internal),
   so its callers do not change (D122). A message that travels in an exception because it is written for the person
   at a form is localised too (`DatabaseSetupParameters.BuildConnectionString(text)`, D121).
   DataAnnotations (only on the account parameter classes and `NavigationItem`; Blazor shows an attribute's message
   as written): the `Zauber*` attributes of `Membership/Validation` (`[ZauberRequired]`, `[ZauberEmailAddress]`,
   `[ZauberStringLength]`, `[ZauberComparePassword]`) keep the base attribute's rule and read the localiser from
   `ValidationContext.GetService`, which Blazor's `DataAnnotationsValidator` fills from the page's services; without
   services they give the base attribute's English (D130); a field's name in the message is a key of its own
   (`AccountValidationText.FieldName`). ASP.NET Identity's own messages go through
   `ZauberIdentityErrorDescriber` (`membership_identity*`, D131). An email's paragraph is
   `EmailHtml.Paragraph(text["email_…"], openTag, closeTag)`: the sentence HTML-encoded, the link's tags as
   `{0}`/`{1}` (D132); a translation whose placeholders do not match is logged and Core's English is used, so the
   link is never lost. The one account-page message with a link (`membership_passwordResetDone`, shown as markup by
   `StatusMessage`) is built the same way (ZA-304).
9. **Not text**: log messages and exception messages (English, for whoever reads the log); aliases, icon names, CSS,
   URLs; values that are stored and shown later as data (an audit row's description stays English, as Umbraco's
   audit comments do; the `"Unknown"` user name passed to `AppState` events; `CountriesDataSource`'s country names,
   which are the stored values). A guard-test exception (`NotText`) names anything else that only looks like text.

| Area (file) | Prefix | Text of | Files | Part |
| --- | --- | --- | --- | --- |
| General | `general_` | shared words: buttons, labels, notification summaries | Components | 10h-1 (filled; the others read it) |
| Sections | `sections_` | section names, nav group headings (the Users ones are there for 10h-4) | Components | 10h-1 |
| Dashboards | `dashboards_` | `Admin/Dashboards` | Components | 10h-1 |
| Shared | `shared_` | `Shared`, `Admin/Shared`, `Modal`, `DataSources`, `Core` (Components'), `ContentComponents`, `Startup` | Components | 10h-1 |
| Trees | `trees_` | `Trees` | Components | 10h-1 |
| ContextMenus | `contextMenus_` | `ContextMenus` (tree menus, nav group actions) | Components | 10h-1 |
| Content | `content_` | `Admin/ContentSection`; Core `Content` (services, validators) | Components, Core | 10h-2 |
| Media | `media_` | `Admin/MediaSection`; Core `Media`, `Providers` (storage) | Components, Core | 10h-2 |
| EditorDialogs | `editorDialogs_` | `Editors/Dialogs` | Components | 10h-2 |
| Seo | `seo_` | `Seo`; Core `Seo` (checks, messages) | Components, Core | 10h-2 |
| Editors | `editors_` | `Editors` (root, `Settings`, `Components`, `Models`, `ToolbarItems`, `Interfaces`), the API Key Picker included (its keys moved from Settings at the 10h merge: `EditorText` reads only this file, D120) | Components | 10h-3 |
| Installer | `installer_` | Core `Installer` (its components and messages) | Core | 10h-3 |
| Shared (Core) | `shared_` | Core `Shared`, `Extensions` (the save messages), `Data` | Core | 10h-3 |
| Structure | `structure_` | `Admin/StructureSection` | Components | 10h-4 |
| Settings | `settings_` | `Admin/SettingsSection` | Components | 10h-4 |
| Users | `users_` | `Admin/UsersSection` | Components | 10h-4 |
| Layout | `layout_` | `Admin/Layout`, `Admin/AdminIndex.razor`, `Admin/DynamicContentProperty.razor` (an editor's boundary name), the admin boundary in `ZauberCMS/Components/Routes.razor` | Components | 10h-4 |
| Account | `account_` | `Account/*`, `Pages` (the fallback site pages), `Controllers` (the sign-out page) | Components | 10h-4 |
| Languages | `languages_` | Core `Languages` | Core | 10h-4 |
| Membership | `membership_` | Core `Membership`, `Security` (users, roles, sign-in, registration, the account forms' validation, ASP.NET Identity's messages) | Core | 10h-4 |
| Sections (Core) | `sections_` | Core `Sections` (`BackOfficeAccessService`'s reasons) | Core | 10h-4 |
| Audit, Tags, Email | `audit_`, `tags_`, `email_` | Core `Audit`, `Tags`, `Email` (the emails' text) | Core | 10h-4 |
| Radzen | `radzen_` | Radzen's own text: no ZauberCMS file, only sites' and language packs' | — | — |

An area with files in both projects is one area (a translator writes one `Content.fr.resx`); a key is in one of
them. Each part converts only its own folders and files; `Admin/Layout`, `Admin/UsersSection`, `Account/*`, the
API-key picker editor and `ZauberCMS/Components/Routes.razor` (left out of 10h-1 while 10g-2 edited them) are
10h-4's.

**The guard (D94)**, `tests/ZauberCMS.Core.Tests/Localization/ZauberTextResourceTests.cs`: every key is named after
its file and is in one file once; texts are trimmed and their placeholders numbered from `{0}`, and the English
writes SEO and URL in capitals; a translation has only keys of the English with the same placeholders; every literal
key the code of Core, Components and `ZauberCMS` asks for is in the English files (Core's in Core's), every
non-General key is used; every literal key is read with one argument per placeholder (the arguments of
`EmailHtml.Paragraph` and `InstallerMarkup.WithCode` count for the key they wrap; `FormattedByCaller` lists the
others) and every text with placeholders formats with that many (ZA-303); a sentence with a count (D170) is read
with `Plural` only, with the count and one argument per further placeholder of its English forms, has `_other` in
English and no text of its own, each form uses no placeholder past its English forms' (together they use them all)
and is a form its language has, a sentence's English forms are in one file, no English text writes "(s)" and no
code chooses a text by `count == 1`; every English text is in the built
assemblies; and the folders listed in
`ConvertedFolders` keep no hard-coded text (markup text, text attributes, literals given to UI members and calls,
sentences). A part adds its folders to its own block of `ConvertedFolders` (and `NotText`), so the parts merge
cleanly. `ZauberTextTests` covers the lookup order and the bootstrap, `PluralTests` the plural rules (against
CLDR's own samples), the forms' lookup and the warning for a site's form its language lacks (D190: the guard checks
ZauberCMS's own files when the tests run, the warning a site's and a plugin's when they are read). A component test that renders with its own
`ServiceCollection` registers the text too (every component has `L`): `AdminRenderer.AddImportedServices` in
`tests/ZauberCMS.Components.Tests/Shared` does it, with the Core services `_Imports.razor` injects.

## Accessibility (Roadmap D150–D156, D508)

The admin, the installer, the account pages and the site fallback views meet **WCAG 2.2 AA** (D150, D508): every
control is reached and used with the keyboard, says what it is and what it is called to a screen reader, and shows a
2px focus ring (`--zauber-focus-width`, `--zauber-color-focus`) that is never obscured by sticky headers or footers
(WCAG 2.4.11; `scroll-padding-*` on scroll containers). Interactive targets are at least 24×24 CSS px at desktop and
44×44 CSS px at `max-width: 768px` (WCAG 2.5.8), screens reflow at 320 CSS px without horizontal page overflow
(WCAG 1.4.10; grids and tab bars scroll inside their own boxes), dragging actions have keyboard and single-pointer
alternatives (WCAG 2.5.7), and `prefers-reduced-motion: reduce` zeros every transition and animation and turns off
skeleton shimmer (`zauber-theme.css`, `zauber-components.css`, `BlazoredModalInstance.razor.css`, `InstallerAssets.cs`,
and SortableJS instances). Radzen's own keyboard and screen-reader support is used where it exists (trees, menus, the
context menu, tabs, grids, drop-downs, Radzen's dialogs); the rules below cover what ZauberCMS and plugins build
round it. All the text they add (`aria-label`, `title`, captions) is localised like any other (`L["…"]`). Checked end
to end by `Wcag22SweepTests`, `DarkThemeSweepTests`, `MotionTests` and `KeyboardJourneyTests` (zero axe-core WCAG 2.2 AA violations).

- **Icon-only buttons have a name (D151).** Use `<IconButton Icon="delete" Label="@L["general_delete"]" Click="…"/>`
  (`Shared/IconButton.razor`): the label is the button's `aria-label` and its tooltip. It takes RadzenButton's
  `ButtonStyle`, `Variant`, `Size`, `Shade`, `ButtonType`, `Disabled`, `IsBusy`, and is the tertiary button by default
  (`ButtonStyle.Base`, `Variant.Text`; UI guide §6.1, R1.4); other attributes (`class`, `id`) go to the button. A `RadzenButton` with `Text` needs nothing more; one with only an `Icon`, or a `<button>` with
  only an icon, carries `aria-label` and `title` itself. Say what the button does to what ("Remove Home", "Actions for
  Content"), not the icon's name. Radzen hides its icons from screen readers, so an icon button without a label has
  no name at all. A guard test (`AccessibilityGuardTests`) fails on an icon-only button without a name.
- **Clickable things are buttons or links (D153).** Never `<div @onclick>`: a `<button type="button">` (it does
  something) or an `<a href>` (it goes somewhere) is reached with Tab and pressed with Enter (and Space for a
  button). The class `zauber-plain-button` makes either look like the content it holds (rows, cards, swatches); it
  shows a focus ring when the keyboard reaches it. `TreeButton` is a link when it has a `Url` and a button when it
  has `OnClick`. The guard test fails on `@onclick` on a `div`, `span`, `li`, `td`, `tr`, `i` or `img`.
- **Every input has a name (D152).** In an `EditorRow`, give the input a `Name` that is unique on the page (a side
  panel opens over the page: prefix it with the screen, `Name="globalSettingsSiteName"`) and the row's
  `<PropertyInfo Name="…" For="globalSettingsSiteName"/>`: the name becomes the input's `<label for>`, and clicking
  it focuses the input. That names a text box, text area, password box, switch, check box and date picker. Radzen
  13 needs more for the others: a **drop-down** is named by its chosen text unless it gets `aria-label` (the label's
  `for` reaches only its hidden input); a **numeric** takes its `Name` as its name unless it gets `AriaLabel`; a
  **check box list** or **radio list** does the same with `Name`, so leave `Name` off and put it in
  `<div role="group" aria-labelledby="…">` (or a `<fieldset>` with a `<legend>`); a **colour picker** and a **list
  box** take `aria-label`. `PropertyInfo`'s `DescriptionId` gives the description an id for the input's
  `aria-describedby`, and a caption that explains a disabled or limited control is tied to it the same way (the role
  page's sections). An input without a visible label (a search box, a value in a list) gets
  `aria-label="@L["…"]"`; a placeholder is not a name. A property editor is named by the page: `ContentEditor` and
  `UserEditor` pass the property's name to `DynamicContentProperty` (`PropertyName`), which wraps the editor in a
  group of that name; an editor whose control is a single input names it too, with
  `[CascadingParameter] public DynamicContentProperty? Host { get; set; }` and `aria-label="@Host?.PropertyName"`.
- **Split buttons** (`RadzenSplitButton`) name both parts: `ButtonAriaLabel` for the main part and `OpenAriaLabel`
  for the arrow; Radzen's own are "Button" and "Open". The content footer's Save and publish is not one: its ▾
  ("More publishing options") is a menu button of our own (R3.6, RV-162).
- **Menu buttons** (a page's "Actions", D224, WAI-ARIA's menu button pattern): `aria-haspopup="menu"` and
  `aria-expanded` while its menu shows; Enter, Space and the arrow keys down and up open the menu (Radzen's context
  menu, opened below the button through `ContextMenuService`, focused on its first item; a key's click has no
  position, so the button's is read); the arrows, Enter and Escape run the menu, and Escape gives the focus back to
  the button. A side panel an item opens gives it back there when it closes (D154); after an action whose confirm or
  reload left the focus on the page, `EntityActionsMenu` puts it on the button again (the page's new one when the
  action reloaded the part of the page that held it). The keys work from the first render (ZA-747): the arrow keys
  are `admin-accessibility.js`'s, which is in the page before any of the admin is drawn, and a menu opened before the
  button's own script (where the menu goes) has loaded waits for it rather than opening in the window's corner. Clicking
  any open Radzen context-menu trigger (`EntityActionsMenu`, tree row `…`/`+`, nav group `…`/`+`, row menus, account
  menu, or `TreeEmptyState`) toggles the menu closed rather than closing on `mousedown` and reopening on `click`
  (`admin-accessibility.js` §8g + C# toggle guards, `ZA-1570`); clicking a different trigger switches directly to the
  new menu.
- **Pages and images**: every routable page has a `<PageTitle>`; a page that edits an item names it, "{name} -
  {section}" ("Home - Content", "red.png - Media", "Blog Post - Structure", "Editors - Users"; ZP-024, D208), with
  the page's own title while it loads or creates one; an image says what it shows (`alt`), and one next to the same
  text (a thumbnail beside its name) has `alt=""`.
- **Side panel titles** name what they edit (ZP-022, D207): a block's label ("Add {type}" for a new one, R4.4), "Add block" (the catalogue), "Settings: {property}",
  "Validation: {property}", "Add tab", "Edit tab: {name}", "Culture and hostnames" with the page under it (R3.16), "Edit sitemap: {name}",
  "Edit redirect: {from}"; give `OpenSidePanel` a title of the same kind. The title is the panel's `<h2>` (D362), so a
  heading inside the panel is an `AdminHeading` at level 3.
- **Side panels keep the focus (D154).** `OpenSidePanel` (the vendored modal) moves the focus into the panel when it
  opens (the panel is a dialog named by its title), keeps Tab and Shift+Tab inside the top panel, closes the top
  panel on Escape as its close button does, and puts the focus back on what opened it when it closes. Escape is the
  control's first: an open drop-down, date picker or menu closes; an editable field being typed in (a text box, text
  area, editable text, a code or rich-text editor) keeps it, so typing is never dropped by one key (most panels have no
  unsaved-changes guard to ask first, D201; a read-only input or textarea cannot be typed in, so Escape still closes
  the panel, ZA-1509); a panel that hides its close button is not closed by Escape. Closing a
  panel whose editor has an `UnsavedChangesGuard` with changes asks "Discard unsaved changes?" first ("Unsaved changes"
  above). This works from the moment the panel is drawn (ZA-740): the script takes the panel as it appears (its id and
  keys are on its dialog), keeps the focus a closing menu gives back to its button meanwhile, closes it on an Escape
  pressed before the server has handed it over once it has, and gives a panel opened before the script had loaded all
  of it once it has. A panel needs nothing for this; one that wants the focus on its first field calls `FocusAsync()`
  on it in `OnAfterRenderAsync(firstRender)`. `admin-accessibility.js` §9 also guards Radzen's `restoreContextMenuFocus`
  (suppressing late focus restoration to an opener behind an arriving or open side panel/dialog) and `openDialog` /
  `restoreDialogInvokerFocus` (retaining the last pre-overlay focus when a confirm dialog's child `OnAfterRenderAsync`
  focuses Cancel/Stay before `openDialog` runs). When the panel's content changes under the focus (a chooser answered and
  replaced by the editor in the same panel) the focus goes to the panel itself rather than falling to the page (ZA-360,
  D263; `BlazoredModal.razor.js`), and the content may move it on: on a page the content editor puts it on its name once
  a type is chosen; in a block panel (which has no name box) a new block puts it on its first field (R4.3, R4.4). `RemovalFocus` and a tree rebuilt in a panel take the panel's own focus as
  lost, so they still move it to their next control. With panels stacked (R3.1) the ones under the top panel are
  `inert`, so nothing in them takes the focus or a click; the top panel's breadcrumb and Back are the keyboard's way
  down a level, and the peeks (`tabindex="-1"`) are the pointer's. Checked by `tests/ZauberCMS.Admin.E2E/SidePanelTests`
  (`Stacked_panels_trap_and_return_focus`, and the `ZA740_*` tests there, in `AccountMenuTests` and `TreeActionsTests`).
- **Trees (D155).** Each tree is named (`BaseTree`'s `AriaLabel`; the built-in trees name themselves, and a tree in a
  nav group that has no name of its own takes the group's heading, which `SectionTrees` cascades). Radzen moves
  through a tree with the arrow keys, Enter or Space chooses a node; the **Menu key or Shift+F10** opens the focused
  node's "…" menu (where a right-click or the row's "…" opens it), which Radzen's menu runs with the arrow keys, Enter
  and Escape; a node with no item opens nothing. The row's "…" and "+" are out of the Tab order (`tabindex="-1"`), so
  the tree stays one Tab stop. Tab and Shift+Tab leave the tree after its arrow keys too: Radzen's tree prevents the
  next key's default after an arrow key, and `admin-accessibility.js` moves the focus on as it does for a data grid
  (ZA-651, ZA-652). A tree built on `BaseTree` gets this, a plugin's `ITreeContextMenu` too. The Menu key and Shift+F10
  are `admin-accessibility.js`'s, so they work from the first render, and a row's "…" or "+" pressed before the tree's
  script has loaded opens its menu below the button once it has (ZA-747). `BaseTree.razor.js` also takes Radzen's
  `aria-hidden="false"` (the attribute's default) off the presentational wrapper of an open node's children, which
  axe reported as a tree child that is neither a group nor a tree item (ZA-311, D205).
- **The focus never falls to the page (D216, ZA-318).** After a context-menu item has run (its menu and any confirm
  it opened are gone), a tree whose focus was lost takes it back; a side panel the item opened keeps it (D154). A
  tree whose top level is rebuilt with new items (a save reloads it) is a new `RadzenTree` (Radzen kept the removed
  nodes and its `aria-activedescendant` pointed at one), and it takes the focus back when it had it; its items, a
  folder's children too, are selected by type and id, not by reference, so the item that is open stays selected. A list whose
  items are removed one by one marks the removing control `data-zauber-remove="kind"`, the list `data-zauber-list`
  and its add control `data-zauber-list-add="kind"`, and calls `RemovalFocus.RememberAsync` before the removal and
  `RestoreAsync` after it (`Shared/RemovalFocus.cs`, internal; `wwwroot/js/admin-accessibility.js`, which App.razor
  loads for the admin): when the focus went with the item it goes to the next item's same control, else the
  previous one's, else the add control. `PickerItem`, `ListEditor`, `TagEditor`, `SortableList`,
  `MultipleMediaUpload`, the content type and role pages' property rows, the Image Cropper's crops and the list pages' rows (Grids, below) do; a plugin's list uses the same
  attributes and calls `window.zauberRemovalFocus.remember()` before the removal and `.restore()` after it
  (`IJSRuntime.InvokeVoidAsync`; it waits while a Radzen confirm closes). The Block List moves the focus itself
  ([BlockListEditor.md](BlockListEditor.md) §10).
- **Up and Down keep the focus (D300).** A property row's Up or Down (`PropertyEditor`: the content type and role
  pages) puts the focus back on the button pressed once the row is in its new place (`IconButton.FocusAsync`, which
  a plugin's list can call after its own render), and the content type and role pages say where the row went in a
  polite status region ("Intro moved to position 2 of 5", `TabPropertyOrder.MovedAnnouncement`). The Sort panel (a
  page's or folder's children, the root pages; D440) has an Up and a Down on every row, named with the item ("Move
  Blog up"), beside the drag: the same focus and status ("Blog moved to position 2 of 4"); its moves write only the
  sort orders they have to, as the content type page's (D350), Save numbers the rows that still share a sort order in
  the order shown (the tree breaks a tie by date created, so a tie left would show another order), and gives back the
  items whose sort order changed. A page's Sort lists every child, the unpublished ones too, and is offered on an
  unpublished page; the root pages' Sort lists every root page (ZA-594). At the top or the
  bottom nothing moves. "Sort by" buttons above the rows put every row in one order at once (Name, A to Z or Z to A;
  Date created, oldest or newest first; ZP-281, D464), as Umbraco's Sort dialog sorts by a column: the focus stays
  on the button, the status says "Rows sorted: Name, A to Z", and Save stores it as any move (the sort orders the
  rows had, handed out in the new order). The rows are `SortRows<TItem>` (`Shared`, public), which the navigation
  editor's Sort panel uses too (ZA-571, D463: Up, Down and the name sort) and a plugin's Sort panel can: give it the
  rows in the order shown, their names, `Move` and `MoveTo` (each says whether anything moved) and `Changed`. The tag
  editor uses it too (ZA-611, D490): Up and Down named with the tag, the same focus and status, and `ItemContent` for
  the name box and remove; a move is saved at once, as a drag already was (the tag editor is not a form, D465). The content type page's Reorder (D330) does the same for its rows' Up, Down and sort order
  boxes: the control last used in it gets the focus back when its row is put in its new place, and its own status
  region says where a property, a tab ("The Form tab moved to position 1 of 3") or a composition went.
- **Rows that repeat say which row they are (D216).** A property row's controls are named with the property's name
  ("Delete Title", "Value Required for Title"), as a block's are with its label; a list's "Remove …" with its item.
- **Kinds and states in words (D216).** `TailwindAlert` says its kind ("Warning:") as visually hidden text before
  its title (Radzen's `rz-sr-only`); its icon is hidden. A block that is not published says "Unpublished".
- **Select-all boxes (D216).** A `RadzenListBox` with `Multiple` shows a select-all check box whose focusable part
  Radzen 13 leaves unnamed (it puts `SelectAllText` on a hidden input): give it
  `SelectAllText="@L["shared_selectAll"]"`, and the admin's script names the box with it.
- **Choosers** (pick one of a list: Add Property, the element types): `ItemChooser<TItem>` (`Shared`), a search box
  over a list of buttons. Typing only filters (anywhere in the name, ignoring case; the count is said as it
  changes); a click, Enter or Space on an item chooses it (ZA-316, D200). With `Group` the items are in sections under
  plain h3 headings, groups in name order, a group with no match hidden (the editor picker, R5.4, R5.14);
  `FocusSearch` puts the focus in the search box as the chooser first shows. Not a `RadzenListBox`, whose type-ahead and
  arrow keys raise `Change` and would choose while the person is still typing.
- **Colour pickers**: `RadzenColorPicker` with `ShowArrow="false"`: its arrow is a button inside the picker's own
  `role="button"` (nested-interactive); the swatch opens it with a click, Enter or Space (ZA-311).
- **Radzen's HTML editor (D282, D287)**: its table tools title their buttons from the editor's `TableStrings` only
  (Radzen 13.3 and 13.4 leave them empty, so the buttons had no name): an editor with Radzen's default tools, or with
  `RadzenHtmlEditorTableTools`, passes `TableStrings="@HtmlEditorTableTitles.Create(L, radzenLocalizer)"`
  (`ZauberCMS.Components.Editors.Models`, public, for a site's or plugin's editor; the Editor Notes settings did until
  P5g gave the note six tools, `f10-f`). The admin's script
  (`admin-accessibility.js`) does the rest for any editor: the colour tools' pickers take their tool's title as their
  name, and the toolbar is a WAI-ARIA toolbar (Radzen gives every tool `tabindex="-1"`, so the keyboard never reached
  it, ZA-438): one tool is in the Tab order (Shift+Tab from the text reaches it), the arrow keys, Home and End move
  between the tools, Enter or Space uses one on the selected text.
- **Menu buttons (D224, D283)**: the page's Actions and the header's account menu are buttons
  (`aria-haspopup="menu"`, `aria-expanded`) that open Radzen's context menu below them with a click, Enter, Space or
  the arrow keys, and Escape gives the focus back; a click on the button while its menu is open closes it, and a
  navigation that closes the menu sets `aria-expanded` back (Radzen raises `OnNavigate`, not `OnClose`, then). Not
  `RadzenProfileMenu`, whose focusable list is `role="presentation"` (ZA-350).
- **Pages not published as they are (D284)**: the content tree shows the name of a page with no published version, a
  draft or in the recycle bin in italics at full contrast, its icon dimmed (the name dimmed was 3.3:1, ZA-432), and
  says the state in visually hidden words after the name (", unpublished", ", has unpublished changes").
- **Forms**: fields that are sent together (a password change) are in a `<form>` (`EditForm`, or a `<form>` whose
  submit button is `ButtonType.Submit`), so Enter sends them, and password boxes carry `autocomplete`
  (`current-password`, `new-password`); a side panel that edits something is a form with Cancel beside its submit
  Save (D443). A message after an action is `role="status"` (it worked) or `role="alert"` (it did not); the toasts
  are read from such regions (`AdminToastHost`: errors assertively). Work that ends without a toast says so in a polite status region: the SEO
  checker says when its checks start and how many are done (D445, WCAG 4.1.3). A validation message is under its field and the focus goes to the
  first one ("Validation next to the field", WCAG 3.3.1 and 3.3.3).
- **Grids (D432, ZP-232).** A grid whose row opens an item names itself with the page's title (a dashboard's with its
  tab or part heading): `AriaLabel="@L["…"]"` on the `RadzenDataGrid`, which Radzen (13.4) writes on the grid's
  `role="grid"` part, the one the keyboard reaches (or `AriaLabelledBy` with a heading's id). Every admin grid is
  named, a grid whose rows open nothing too (ZA-685). The row's name is the control that opens it, as Umbraco's collection views make the name a
  link: `<GridRowName Name="@data.Name" Url="@(…)"/>` (`Shared/GridRowName.razor`, public) is a link to the item's
  page (under the path base), `OnClick="…"` makes it a button that opens a side panel; it looks like the text it
  replaces, shows a focus ring, and stops its click and keys so the row and the grid's Enter do not open it again.
  `RowSelect` stays for the mouse. Give the button an `Id` unique on the page (`languageOpen-{id}`) when the grid draws
  its rows again after the panel (a reload): the focus comes back to it (`zauberRemovalFocus.keep`). A row's Delete
  carries `data-zauber-remove="kind"` and an id from the item (`languageDelete-{id}`), the page's Create
  `data-zauber-list-add="kind"`, and calls `RemovalFocus` round the question and the delete: the focus goes to the
  next row's Delete once the rows are drawn again, else the previous one's, else Create; the script
  stops looking as soon as the person presses a key or the pointer. A grid's own Tab stop (its
  header cells) comes first, then each row's name and Delete in turn. Tab and Shift+Tab leave a grid (ZA-652): Radzen's
  grid prevents a key's default before the server sees it (a flag that starts set, and is set again by the arrows,
  Page, Home, End, Enter and Space), so a Tab on the grid or on a control in its cells did nothing; the admin's script
  moves the focus to the next Tab stop (Shift: the previous) when a Tab in a grid was prevented and nothing else moved
  it. While the grid has the keyboard's focus, Radzen's theme rings its table (`--rz-grid-focus-outline`: the focus
  ring's width and colour tokens). `Keyboard/DataGridKeyboardTests` (E2E) tabs into and out of each admin grid.
- **Checking**: keyboard only (Tab, Shift+Tab, Enter, Space, the arrows, Escape) and the browser's accessibility tree
  (Playwright's snapshot); axe-core finds most of the rest.

## Rules

- An admin page outside the section folders of `Components/Admin/` declares its access itself (`[AuthorizeSection]`,
  `[Authorize]`), unless its address is under its section's `IndexUrl` ("Access"). The page is the check: the
  services don't decide who may write ([Services.md](Services.md) "Callers and access"), so a page or menu opened to
  a section's users can do whatever the services it calls can do; a change that could widen someone's access asks
  `IBackOfficeAccessService` first.
- Addresses are site paths: an `ISection.IndexUrl`, a nav item's or tree item's `Url` and a `TreeButton`'s `Url`
  start with `/` and are read from the site's root, so they keep a path base (`UsePathBase`, D101). A plugin's own
  `NavigateTo`, `href`, `src` or Radzen `Path` to one goes through `NavigationManager.ToSiteUrl(...)`
  (`ZauberCMS.Core.Extensions`); a `returnUrl`/`redirectUrl` it passes is `NavigationManager.GetReturnUrl()`.
  `NavigateTo("/admin/…")` and `href="/admin/…"` leave the path base.
- Never call EF directly from components — use services.
- Every service save result goes to the user through the toast helper (`AdminToast`) or the form's messages; never
  show raw exception text.
