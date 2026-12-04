# Upgrading ZauberCMS from v4 to v5

ZauberCMS v5 targets **.NET 11**, overhauls the admin UI and Block List editor, adds a web installer for fresh sites, and tightens security, validation, and data integrity across Core and Components.

> **Can I just install the v5 template (`dotnet new zaubercms`) over my v4 site?**
> **No.** `dotnet new zaubercms` scaffolds a brand-new starter project whose `appsettings.json` intentionally leaves `Zauber:DatabaseProvider` and `Zauber:ConnectionString` blank so new sites launch the web installer. To upgrade an existing v4 site (for example, `4.1.0`), **upgrade your existing project in place** using the steps below so you keep your database, `wwwroot/media/`, views, and configuration.

## Before you start

1. **Back up your database and `wwwroot/media/`.** Test the upgrade against a copy of your database first.
2. **Install the .NET 11 SDK.** v5 targets `net11.0`.
3. **Check your SQL Server compatibility level (SQL Server only).** v5 defaults `Zauber:SqlServerCompatibilityLevel` to `150` (SQL Server 2019+). If your database runs on an older compatibility level, set `Zauber:SqlServerCompatibilityLevel` in `appsettings.json` before starting the upgraded site.

---

## 1. Update your `.csproj`

Update your site project to `net11.0`, add `<BlazorDisableThrowNavigationException>true</BlazorDisableThrowNavigationException>`, remove legacy `<PreserveCompilationContext>true</PreserveCompilationContext>` and any 4.x `Microsoft.AspNetCore.App.Internal.Assets` or direct `Blazored.Modal` package references, and bump `ZauberCMS` to v5 (`ZauberCMS` v5 also ships `build/ZauberCMS.props` setting `<RequiresAspNetWebAssets>true</RequiresAspNetWebAssets>` automatically):

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">

    <PropertyGroup>
        <TargetFramework>net11.0</TargetFramework>
        <Nullable>enable</Nullable>
        <ImplicitUsings>enable</ImplicitUsings>
        <BlazorDisableThrowNavigationException>true</BlazorDisableThrowNavigationException>
        <RequiresAspNetWebAssets>true</RequiresAspNetWebAssets>
    </PropertyGroup>

    <ItemGroup>
        <!-- Bump to the latest v5 release on NuGet -->
        <PackageReference Include="ZauberCMS" Version="5.*" />
    </ItemGroup>

</Project>
```

Also check:
- If you reference individual packages (`ZauberCMS.Core`, `ZauberCMS.Components`, `ZauberCMS.Routing`) directly, update all of them to the same v5 version.
- Remove any manual `<link>` to `_content/ZauberCMS.Core/ZauberCMS.Core.bundle.scp.css` — `ZauberCMS.Core` no longer ships UI or scoped CSS.
- Rebuild any custom class-library plugins against the v5 packages (see [Code and plugin breaking changes](#4-code-and-plugin-breaking-changes)).

---

## 2. Check `Program.cs` and `appsettings.json`

### `Program.cs`

Keep `builder.AddZauberCms()` and `app.AddZauberCms<App>()`, with three things to check:

- Add any custom configuration sources (Key Vault, extra JSON files, environment overrides) **before** `builder.AddZauberCms()`, because v5 reads database and Redis settings while registering services.
- Both `AddZauberCms` methods now return Blazor's builders (`IRazorComponentsBuilder` and `RazorComponentsEndpointConventionBuilder`), so you can chain `.AddInteractiveWebAssemblyComponents()`, `.AddInteractiveWebAssemblyRenderMode()`, `.AddAdditionalAssemblies(...)`, or `.AddCircuitOptions(...)` directly when needed.
- If your site hosts custom MVC controllers that return `.cshtml` views, call `builder.Services.AddControllersWithViews()` explicitly (`AddZauberCms` registers controllers and antiforgery view features without the Razor view engine).

### `appsettings.json`

- **Keep your existing `Zauber:DatabaseProvider` and `Zauber:ConnectionString`.** Do not replace them with the empty values from the v5 template.
- **Startup validation (`ZauberSettingsValidator`):** v5 validates the `Zauber` section at startup and refuses to start if a setting would fail at first use (for example, an invalid `DatabaseProvider`, malformed `SiteUrl`, or incomplete SMTP config). If your 4.x `appsettings.json` still carries unused placeholder values from the old template (such as `smtp.sendgrid.net` / `mail_username` / `mail_password`), clear them to `""`.
- **Site URL and reverse proxy:** set `Zauber:SiteUrl` (including any path base) on any site that sends email, and configure `Zauber:ForwardedHeaders` if your site runs behind a reverse proxy.
- **Review new v5 defaults** (all optional — only add to `appsettings.json` if you want to override them):
  - `Zauber:ErrorPagePath`: defaults to `"/error"` outside Development.
  - `Zauber:ContentVersionsToKeep`: defaults to `50` (was unbounded).
  - `Zauber:ImageResize:AllowUpscale`: defaults to `false` (was `true`).
  - `Zauber:ImageResize:Cache:MaxCacheBytes`: defaults to `2147483648` (2 GB; was unbounded).
  - `Zauber:HtmlSanitizer:AllowedIframeHosts`: defaults to `["www.youtube.com", "www.youtube-nocookie.com", "player.vimeo.com"]`. Add any other embed hosts your editors use.
  - `Zauber:Jobs:DailyCleanup` and `Zauber:Jobs:SitemapGenerator`: both `true` by default.
  - `Zauber:Identity:LoginRateLimit` (10 requests / 5 min) and `RegisterRateLimit` (5 POSTs / 10 min); Identity account lockout is active (6 failed passwords lock an account for 5 minutes).
  - `Zauber:Identity:ExternalProviders:{Facebook,Microsoft}:TrustEmail`: defaults to `false`.

---

## 3. Database migrations and the web installer

On first startup, `app.AddZauberCms<App>()` automatically applies EF Core migrations across **SQLite**, **SQL Server**, and **PostgreSQL**.

- All v5 migrations on top of the v4 `Initial` baseline are **additive** (`AddDateUpdatedConcurrencyToken`, `AddUserDeletedFlag`, `ContentVersionIndexes`, `RedirectIsRegex`, `AddContentTypeBlockLabel`, `WidenRoleIconAndTypeLists`, `DropLanguageTextValueIndex`, `AddContentCreatedById`).
- **Existing sites with users skip the installer automatically.** When `InstallService` detects existing users in your database, it marks the site installed without showing the setup wizard.
- **Existing databases with content but no accounts** show a shortened 3-step installer to create the first administrator without touching your content or offering starter kits.
- **Existing sites keep registration enabled** until you change **Allow registration** in **Settings → Global settings → Identity**.
- **Admin recovery:** if a database ever has no administrator account, set `Zauber:Identity:RecoverAdminUser` to an existing user's email address temporarily to restore the `Admin` role on startup, then clear the setting.

---

## 4. Code and plugin breaking changes

| Area | What changed in v5 | What to update |
| --- | --- | --- |
| **Plugin assembly moves** | `IContentProperty`, `ISectionNavGroupAction`, `ValidateService<T>`, `DialogExtensions`, `NotificationServiceExtensions`, `TreeExtensions`, and vendored `Blazored.Modal` moved from `ZauberCMS.Core` into `ZauberCMS.Components` (keeping their `ZauberCMS.Core.*` namespaces). | Recompile any external plugin or class library against the v5 packages and remove any direct `Blazored.Modal` NuGet reference. |
| **Block views (`IContentBlockView`)** | `IContentBlockView.RenderMode` was removed. | Delete the `RenderMode` property from your block view classes; declare `@rendermode` directly on any interactive Razor component. |
| **Custom content components (`ICustomContentComponent`)** | `Content` parameter replaced by `Guid ContentId` so interactive components do not serialise the entire `Content` graph into SSR state. | Replace `[Parameter] public Content? Content` with `[Parameter] public Guid ContentId { get; set; }` and load the page via `IContentService.GetContentAsync(new GetContentParameters { Id = ContentId, Cached = true })`. |
| **Custom URL routing (`IContentFinder`)** | The unwired MVC rendering path was removed and `IContentFinder` was replaced. | Implement `SortOrder` and `Task<ContentFinderResult?> FindAsync(ContentFinderContext context, CancellationToken cancellationToken = default)`. |
| **Block List custom hosts & previews** | `ContentEditor` in block mode (`IsBlockList = true`) returns `BlockEditResult(Block, Settings)` in `ModalResult.Data` instead of `Content`. Obsolete `ISupportsBlockListChanges` / `BlockListChanges` / `ContentEditor.OnBlockListChanges` are no longer called. `BlockPreview` renders static HTML on the server and isolates custom `Stylesheets` in an open Shadow DOM (`block-preview.js`). | Update custom nested-content editors to read `BlockEditResult` and use `ContentEditScope` + `INestedContentReferenceProvider` (see [BlockListEditor.md](BlockListEditor.md)). For custom preview stylesheets, target block classes/elements or `:host` rather than `:root`/`body`. To open previews automatically on page load, enable **Expand previews by default** in the Block List property settings. |
| **Per-block settings (opt-in)** | Block List properties can assign a settings element type to each block type. | Use `Content.GetBlockItems(alias, contentService)` and implement `IContentBlockSettings` (`Content? Settings`) on `IContentBlockView` / `IContentBlockPreview` when you want per-block settings. `GetBlocks` keeps working unchanged for blocks without settings. |
| **Admin CSS and custom backoffice UI** | `/admin` moved from Radzen Material + Tailwind to Radzen Standard (`standard` / `standard-dark`) and `--zauber-*` design tokens (`zauber-theme.css` + `zauber-components.css`). Tailwind utilities are no longer loaded in `/admin`. | Replace Tailwind utility classes in custom admin pages/property editors with `--zauber-*` tokens and `zauber-*` classes, or ship your editor's CSS via `IContentProperty.Styles`. |
| **Admin section authorisation** | Backoffice access is per section and role (`IBackOfficeAccessService`). Pages under a custom `ISection.IndexUrl` automatically open to roles granted that section; other pages under `/admin` default to administrators only. | Add `[AuthorizeSection("MySection")]` to custom admin pages or controllers outside your section's `IndexUrl`. Assign non-admin editors to roles with the sections they need (the seeded `Editor` role has Content and Media; `NewUserStartingRole` opens no sections). |
| **Services, DI, and imports** | `IUserEmailStore<User>` was removed from DI; default `HttpClient` no longer pre-sets `BaseAddress`; `FluentValidationValidator.Validate()` is `[Obsolete]` (use `ValidateAsync()`); `ContentListView` uses `IAsyncDisposable` instead of `Dispose()`; unused `EntryPage.ApplicationState` was removed; `AddZauberCms` now returns `IRazorComponentsBuilder` / `RazorComponentsEndpointConventionBuilder` instead of `void`; EF mappings, migrations, middlewares, and `AssemblyManager` are now `internal`; `ImportContentTypeAsync` refuses existing aliases unless `UpdateExisting = true` and omits content unless `IncludeContent = true`. | Use `UserManager<User>`, `IHttpClientFactory` or explicit URIs, `ValidateAsync()`, and explicit `ImportContentTypeParameters` flags where needed. Recompile any library calling `AddZauberCms` directly. If you mock or subclass `ILanguageService` or `IMediaService`, implement the newly added interface members. |

---

## 5. Behavioural changes to watch for

- **Parent visibility on the front end:** a page is only served when every ancestor above it is published and not in the recycle bin. Unpublishing a parent page takes its descendant pages offline until the parent is republished.
- **Block List validation on save/publish:** saving or publishing a page in the admin validates every block on the page (including unopened blocks) and enforces configured minimum/maximum counts and allowed block types whenever a list is modified. Unmodified lists that pre-date a rule only show a warning so existing pages are never locked out.
- **Navigation item URLs:** page links stored by the Navigation editor now use leading slashes (for example, `/about-us`) and follow renames/moves dynamically.
- **Admin email auto-promotion:** `GlobalSettings.AdminEmailAddresses` promotes an account only after the user proves ownership of the address (via external sign-in or setting a password from an emailed link), not merely opening a confirmation link.
- **Media folder default sort:** Media folders now default to **Last updated, newest first**.
- **Image dimension backfill:** the daily cleanup job automatically runs a one-off `MediaSizeCheck` per site to backfill missing width/height metadata on existing image media without slowing down startup.
- **Modern .NET 11 Blazor shell and reconnection:** `App.razor` now emits `<BasePath />`, `<ResourcePreloader />`, `<ImportMap />` ahead of `<HeadOutlet />`, admin viewport/charset meta tags, `{EntryAssembly}.styles.css` in `/admin` (when present), and a token-styled, localised `<AdminReconnectModal />` for automatic SignalR reconnection and mobile resume. `Routes.razor` uses `NotFoundPage` (`ZauberNotFound`) so `NavigationManager.NotFound()` renders your site's `NotFoundComponent` with HTTP 404. For interactive front-end pages, add a `ReconnectModal` (as shipped in the v5 starter template's `Layouts/ReconnectModal.razor`) and `{SiteName}.Site.styles.css` in your front-end layout.

---

## 6. Upgrading existing sites and reusable theme packages

If you maintain an existing ZauberCMS site (such as a personal blog) or a reusable front-end theme Razor Class Library (RCL), use this quick guide to separate what works automatically from what needs updating.

### What works automatically (no changes needed)

- **Root HTML shell (`App.razor`, `Routes.razor`, `blazor.web.js`):** shipped by the `ZauberCMS` package. Upgrading to v5 automatically gives your site `<BasePath />`, `<ResourcePreloader />`, `<ImportMap />` ahead of `<HeadOutlet />`, filtered front-end import maps, and the token-styled `<AdminReconnectModal />` in `/admin`.
- **Front-end `<head>` and viewport tags:** the new admin `<meta charset>` and `<meta name="viewport">` tags only render under `/admin`, so your theme's `MainLayout.razor` `<HeadContent>` stays untouched with no duplicate meta tags.
- **Static SSR views & layouts:** `IContentView` pages, `@layout MainLayout`, and standard `builder.AddZauberCms()` / `app.AddZauberCms<App>()` calls keep working unchanged.

### Required updates in existing sites & theme RCLs

1. **Target `net11.0` and recompile against v5:** update the site to `ZauberCMS` `5.*` and any theme/plugin RCL to `ZauberCMS.Core` / `ZauberCMS.Components` `5.*`. Remove any `Microsoft.AspNetCore.App.Internal.Assets`, direct `Blazored.Modal`, or `_content/ZauberCMS.Core/ZauberCMS.Core.bundle.scp.css` references.
2. **Ensure all theme extension types are `public`:** views (`IContentView`), block views/previews (`IContentBlockView`, `IContentBlockPreview`), custom components (`ICustomContentComponent`), and starter kits (`IStarterKit`) must be `public`. Pass any external theme RCL assembly to `builder.AddZauberCms(typeof(MyThemeAssemblyMarker).Assembly)` in the host site's `Program.cs`.
3. **Update block and component contracts:**
   - Remove `RenderMode` from any `IContentBlockView` class; use `@rendermode` directly on interactive components instead.
   - Change any `ICustomContentComponent` parameter from `[Parameter] public Content? Content` to `[Parameter] public Guid ContentId { get; set; }` and load the page with `ContentService.GetContentAsync(new GetContentParameters { Id = ContentId, Cached = true })`.
   - Replace `content.GetValue<List<Guid>>(blockListAlias)` with `BlockListValue.Parse(content.GetValue<string>(blockListAlias)).ContentIds` (or `await content.GetBlocks(...)` / `await content.GetBlockItems(...)`).
   - Update any `IContentBlockPreview` custom preview CSS for Shadow DOM isolation (target block classes or `:host` rather than `:root` or `body`).
   - Replace obsolete `content.Url()` calls with `NavigationManager.ToSiteUrl(content)` (which also preserves `UsePathBase`).

### Recommended `.NET 11` best-practice updates for themes & sites

- **`.csproj` cleanup:** remove `<PreserveCompilationContext>true</PreserveCompilationContext>` and add `<BlazorDisableThrowNavigationException>true</BlazorDisableThrowNavigationException>` to the host site project.
- **Front-end reconnection & error UI (for sites/themes with interactive components):** if your front end uses `@rendermode InteractiveServer` components (contact forms, live search, comments, etc.), add a `ReconnectModal` (copy `Layouts/ReconnectModal.razor`, `.razor.css`, and `.razor.js` from `ZauberCMS.Template` and style to match your theme) and `#blazor-error-ui` (with `<a href="." class="reload">Reload</a>`) to your front-end `MainLayout.razor`, plus `<link rel="stylesheet" href="@Assets["YourSite.styles.css"]" />` in `<HeadContent>`. Static-only pages hold no circuit, so the modal stays closed and inert unless an interactive component is present.
- **Keep global theme CSS out of `.razor.css`:** because `App.razor` loads `{EntryAssembly}.styles.css` in `/admin` (so custom admin pages and Blazor plugins can use CSS isolation), keep global front-end styles (`body`, `a`, `:root` resets) in `wwwroot/css/*.css` linked from your front-end `MainLayout.razor` — never write unscoped `::deep body` or `::deep a` rules in a `.razor.css` file.
- **Adopt modern Blazor features where helpful:** use `[PersistentState]` on prerendered interactive components to prevent double-fetching, `[StreamRendering]` on slow static SSR views, and `NavigationManager.NotFound()` on custom `@page` routes to return HTTP 404 with your site's `Zauber:NotFoundComponent`.

---

## 7. Post-upgrade checklist

1. Build your site in `Release` (`dotnet build -c Release`) and resolve any compiler errors or `[Obsolete]` warnings.
2. Start the site against a copy of your database and check `Logs/` for any `ZauberCMS.Startup` warnings (such as non-public extension types or configuration warnings).
3. Browse your front-end pages, check image resizing/crops, custom views, and SEO redirects.
4. Sign in to `/admin`:
   - Check **Users → Roles** and confirm non-admin roles have the sections they need.
   - Open and save a page with Block Lists (and verify any custom preview stylesheets and **Expand previews by default**).
   - Check **Settings → Global settings** (including **Allow registration** and **Allowed admin IP addresses**).
   - Test uploading and viewing media in the **Media** section.

For the full list of v5 changes, public API additions, and `.resx` resource updates, see the release notes in [Docs/Roadmap.md](Roadmap.md).
