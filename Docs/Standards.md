# Engineering Standards

The bar for every change. **New and touched code meets the target; untouched legacy code is fixed in its own scoped
change, not drive-by.** Where the codebase currently differs, the "Known deviations" list says so — don't copy those
patterns into new code.

## 1. Compatibility first (this is a NuGet product)

- Every public type in Core/Components/Routing/ZauberCMS is consumed by sites we can't see. Semantic versioning:
  breaking a public signature, parameter class, discovery interface, config key or persisted format = **major**.
- Deprecate before removing: `[Obsolete("Use X. Removed in vN.")]`, keep the old path working for one major.
- Persisted identifiers are data: `Type.FullName` of views/editors, property aliases, `GlobalData` aliases, JSON value
  shapes of editors, cache-prefix names. Changing any needs a migration/compat path.
- New behaviour is opt-in or backwards compatible by default (settings default to current behaviour).
- New config goes under `Zauber:*`, bound to `ZauberSettings` (or a sub-options class), with a safe default added to
  **all three** `appsettings.json` files (`ZauberCMS/`, `ZauberCMS.Web/`, template site).

### What is public (Roadmap D53, ZA-092)

A public type is frozen from its first release, so a type is public only when a site or plugin needs it. Like
Umbraco, ZauberCMS keeps what a site builds on public, service implementations included, so a site can subclass or
decorate them; what only ZauberCMS's own start-up and EF use is `internal`.

**Public:**

- Every discovery interface and every type discovery finds, the built-in ones too (`ExtensionManager` sees exported
  types only, rule 3): views, blocks, editors and their settings, sections, nav groups, context menus, data sources,
  SEO checks, providers, seeders, validators, reference providers, save hooks.
- Every type whose full name a database or setting holds (rule 2).
- Service interfaces and their default implementations, and every type `AddZauberCms` registers that a site
  resolves, replaces or decorates (`ExtensionManager`, `AppState`, `TreeState`, `ProviderService`,
  `LayoutResolverService`, `ServerCache`, the Identity managers and factories, `IdentityRedirectManager`).
- Parameter classes, models and entities, results, enums, settings, `Constants`, the DbContexts and `IZauberDbContext`.
- Extension methods (`ZauberCMS.Core.Extensions`, the `MapTo` copiers) and helpers a plugin author is told to use
  (`ContentUrl`, `SvgSanitizer`, `UploadContentCheck`, `RedirectTarget`, `SeoHttp`, `AdminAccess`, `Urls`).
- Razor components (the Razor compiler makes them public) and anything in a public signature.
- A type another ZauberCMS package uses (`CultureMiddleware`, whose `GetEntryModel` EntryPage calls): the packages
  use each other through public API only, so a site that updates one package does not meet a missing internal.
  `InternalsVisibleTo` is for the test projects only.

**Internal:** EF entity mappings (`*DbMapping`), migrations (`migrations.ps1` makes new ones internal) and the
design-time factories; middleware `AddZauberCms` wires (the order is fixed there); hosted services, circuit handlers
and start-up plugins ZauberCMS adds for itself; endpoint mapping called by the bootstrap; plumbing such as
`AssemblyManager`. A public type nothing uses any more is `[Obsolete]` for a later major (D50), not removed.

`PublicApiTests` pins the public types of Core, Components and Routing in
`tests/ZauberCMS.Core.Tests/Bootstrap/Snapshots/PublicTypes.txt`: a new public type is added there on purpose, and a
removed line is a breaking change for the release notes.

## 2. C# and project conventions

- Nullable reference types on; no `!` suppression without a one-line reason. No `#pragma warning disable` without a
  justification comment and the narrowest scope.
- File-scoped namespaces, primary constructors for DI, collection expressions (`[]`), `var` when the type is obvious,
  pattern matching over casts. PascalCase for constants. One public type per file; models in `<Feature>/Models/`.
- Mapping is hand-written (`XMappingExtensions.MapTo`) — no AutoMapper. **Adding a property means updating `MapTo`**
  or updates are silently dropped.
- Strings: `StringComparison.Ordinal`/`OrdinalIgnoreCase` explicitly; never `ToLower()` for comparisons. In queries,
  use `EF.Functions.Like`/collation-aware comparisons that work on all three providers.
- Time: `DateTime.UtcNow` everywhere persisted; PostgreSQL rejects non-UTC `DateTimeKind`.
- No new dependency without a reason in the PR; prefer the BCL and what's already referenced. No MediatR. Its version
  goes in `Directory.Packages.props` (§10).
- Culture: text ZauberCMS writes or parses for itself (keys, attributes, numbers in URLs or files) uses
  `CultureInfo.InvariantCulture`; the analysers flag the overloads that would use the server's culture.

## 3. Async, lifetimes, DI

- Async all the way. No `.Result`, `.Wait()`, `GetAwaiter().GetResult()` (two documented exceptions in `ZauberSetup`, both at start-up: the database initialise and the culture query).
  No sync EF calls (`ToList`, `FirstOrDefault`, `Count`) inside async methods — use the `…Async` overloads, and load
  a query before giving it where a list is taken (`RemoveRange(await query.ToListAsync(ct))`, not
  `RemoveRange(query)`). `Data/AsyncQueryGuardTests` compiles the packages with Roslyn and fails on a query run
  synchronously in an async method, async lambda or the plain lambdas inside them (ZA-387, Roadmap D285); an operator
  inside an expression lambda is the query's SQL and passes.
- Every public async method takes `CancellationToken cancellationToken = default` **last** and forwards it to EF,
  HTTP and I/O (the two exceptions are in §11). Components pass a token tied to their lifetime where the work can outlive the component.
- `async void` only for event handlers, and then wrapped in `try/catch` with logging (an escaped exception kills the
  Blazor circuit).
- No fire-and-forget on request/circuit paths; background work belongs in a hosted service / `Channel`.
- Lifetimes: services Scoped (per request / per circuit), `AppState` Singleton, `TreeState` Scoped. Never capture a
  scoped service in a singleton. `HttpClient` only via `IHttpClientFactory`.
- DbContext: obtained per operation from a scope of its own (`using var scope = serviceScopeFactory.CreateScope()` →
  `IZauberDbContext`; [Services.md](Services.md) "DbContext per operation"). This is the pattern, not a stop-gap
  for `IDbContextFactory<T>` (Roadmap D59). Never inject a DbContext into a component; never share one across
  `Task.WhenAll`.

## 4. Data access (EF Core, three providers)

- Reads: `AsNoTracking()` (applied before filters), project to what you need, paginate (`Skip/Take` with a stable
  `OrderBy`), `Any()` not `Count() > 0`, no N+1 — batch with `Contains` or `Include`. Split queries are the default.
- Soft delete filter on Content/Media/User **in every query** (no global filters exist).
- Writes: `SaveChangesAndLog`; multi-step writes in `BeginTransactionAsync`; respect the `Content.DateUpdated`
  concurrency token.
- Raw SQL only when unavoidable, parameterised, using `Zauber*` table names, and valid on SQL Server, SQLite **and**
  PostgreSQL (quote identifiers). Dynamic LINQ strings from the browser must pass an allow-list.
- Schema: see [Data.md](Data.md). Three migrations, always via `migrations.ps1`.

## 5. Blazor

- **Render modes**: front-end views are static SSR. Interactivity is opted into per child component
  (`@rendermode InteractiveServer`). No Radzen, Blazored.Modal or admin JS on the front-end.
- SSR forms: `[SupplyParameterFromForm]`, `<AntiforgeryToken />`/`EditForm` with `FormName`, enhanced navigation aware.
- Components that prerender run `OnInitializedAsync` twice — make it idempotent and cheap, or persist state
  (`[PersistentState]` in .NET 10). The admin is not prerendered (ZA-101); a front-end component with
  `@rendermode InteractiveServer` is.
- A part of an admin page that runs code it does not own (an editor, a dashboard, a plugin's component) goes inside an
  `AdminErrorBoundary` ([AdminUI.md](AdminUI.md) "Errors in the admin").
- Scripts and stylesheets are served by the site through `@Assets[...]` (fingerprinted); no CDN without `integrity`.
- Subscriptions (`AppState`, `TreeState`, `NavigationManager.LocationChanged`) are made in `OnInitialized` and
  removed in `Dispose`/`DisposeAsync`. Event callbacks from other threads → `InvokeAsync(StateHasChanged)`.
- JS interop only in `OnAfterRenderAsync(firstRender)`; dispose `IJSObjectReference` / `DotNetObjectReference`;
  catch `JSDisconnectedException` on dispose.
- Lists: `@key` on repeated components; `Virtualize` for large sets. Don't call `StateHasChanged` in loops.
- Don't put logic in markup; keep components thin and push work into services. No EF in components.
- Admin UI: Radzen components + the shared building blocks (`EditorRow`, `PropertyInfo`, `TreeButton`, `IconButton`,
  `ItemChooser`, `UnsavedChangesGuard`, `OpenSidePanel`, the toast helper `AdminToast`; `AdminPageHeader`, `AdminBox`,
  `AdminHeading`, `AdminFooterActions` and the type roles of `zauber-components.css` (D507), never an inline style, a raw heading, a
  Tailwind utility, `!important` or a hard-coded colour, and buttons from the vocabulary: `TypographyGuardTests`). See [AdminUI.md](AdminUI.md). The admin, the installer, the account
  pages and the site fallback views meet WCAG 2.2 AA (Roadmap D150, D508): every control is named and reached with the keyboard, as
  [AdminUI.md](AdminUI.md) "Accessibility" says; `AccessibilityGuardTests` checks icon buttons and click handlers, and `Wcag22SweepTests`, `DarkThemeSweepTests`, `MotionTests` and `KeyboardJourneyTests` verify WCAG 2.2 AA end to end.
- Text a person reads (admin, installer, account pages, Core messages shown to them) is never a literal: it is
  `L["area_name"]` / `IStringLocalizer<ZauberText>` with the English in the area's `.resx` (D37, D90–D97; the rules
  and area table are [AdminUI.md](AdminUI.md) "Localisation"; a guard test checks the converted folders).

## 6. Errors, logging, results

- Service writes return `HandlerResult<T>` with `ResultMessage`s; reads return `T?` / `PaginatedList<T>`.
  Don't throw for expected outcomes (validation, not found, concurrency); do throw for programmer errors.
- Never show `ex.Message` to end users; log the exception, return a generic message.
- `ILogger<T>` with message templates (`logger.LogWarning("Content {ContentId} missing", id)`) — no string
  interpolation in log calls, no PII/secrets in logs. Use `[LoggerMessage]` source-gen on hot paths. Don't add new
  static `Serilog.Log.*` calls.
- Don't swallow exceptions: every `catch` logs or rethrows.
- Settings (D48): a `Zauber` setting whose wrong value would only fail at the first request that needs it is checked
  in `ZauberSettingsValidator.Validate` (the start fails, naming the setting and what would be valid); one whose wrong
  value only does nothing (a view name, a URL that is ignored) is a warning in `FindWarnings`. The shipped defaults and
  the three `appsettings.json` files must pass with no warning (`StartupDiagnosticsTests`). A list setting with a
  default is replaced, not lengthened, by configuration (`ZauberSettingsBinding`, ZA-167); a test checks every one.
  But .NET configuration merges a list across sources by index: a shorter list in `appsettings.{Environment}.json`
  or environment variables keeps the higher indexes of `appsettings.json` (`["uploads"]` over
  `["img", "images", "media"]` gives `uploads, images, media`), so tell site builders to set a whole list in one
  place, or remove it from the earlier file. A blank `Zauber:Plugins:StorageProvider` or `EmailProvider` passes the
  check and means no provider (D83): a blank storage provider is a start-up warning, and an upload or a permanent
  delete of a file is refused with `media_noStorageProvider` (Core's text, D92; its English is the constant
  `ProviderService.NoStorageProviderMessage`); a blank email provider is a site that
  sends no email (no warning, as Umbraco runs without SMTP), and a send throws `InvalidOperationException` with
  `NoEmailProviderMessage`. Code that needs a provider calls `ProviderService.GetRequiredStorageProvider()` /
  `GetRequiredEmailProvider()` or checks the nullable property, never `StorageProvider!` (a test looks for it).
- Settings set in code (D81): a site may change `ZauberSettings` with `Configure<ZauberSettings>`/`PostConfigure`,
  so code reads them from `IOptions<ZauberSettings>` where they are used, including the options of another library
  that the bootstrap sets from them (an `IConfigureOptions<T>` in `Settings/OptionsFromZauberSettings.cs`, never a
  lambda over the bootstrap's copy). Only a setting that decides which services `AddZauberCms(builder)` registers is
  read from configuration (`DatabaseProvider` and `ConnectionString`, which the DbContexts read live, and
  `RedisConnectionString` set or not, decided while registering); it gets a check in
  `ZauberSettingsValidator.FindChangesThatDoNotApply` / `ChangeThatCannotWork`, so a change made in code, or Redis
  changed by a configuration source added after `builder.AddZauberCms()` (ZA-231), is a start-up warning (or stops
  the start when it cannot work). Tell site builders to add configuration sources before `builder.AddZauberCms()`.
- Code that runs in `AddZauberCms(builder)` has no logger yet: add to `StartupMessages`, which `AddZauberCms(app)`
  writes to the log (category `ZauberCMS.Startup`). It writes them before it reads the settings, and logs a
  setting that fails as critical in the same category before the start stops (ZA-176).
- A scanned site or plugin assembly whose public types cannot load (built against another ZauberCMS version) stops
  the start in `AddZauberCms(builder)`, naming the assembly and the missing type: discovery and Blazor's router read
  an assembly's public types all at once, so it could not work. A non-public type that cannot load is a start-up
  warning, and discovery skips it (ZA-176).

## 7. Security baseline

- Admin pages/components: `[AuthorizeSection(alias)]` for the section's users (automatic inside each
  `ZauberCMS.Components/Admin/<Section>/` folder), `[Authorize(Roles = Constants.Roles.AdminRoleName)]` for
  administrators only; elsewhere under `/admin` a page without its own attribute is for the users of the section its
  address is under, else admin-only, by fallback — still write the attribute, the fallback is a safety net (Roadmap
  D38, D67; [AdminUI.md](AdminUI.md) "Access"). A change that could give someone more access (users, roles, sections)
  asks `IBackOfficeAccessService` first (D68). Controllers/endpoints authorise explicitly; state-changing endpoints
  are POST + antiforgery.
- Output: never render user/content HTML via `MarkupString` without `IHtmlSanitizerService`.
- Uploads: extension allow-list + content check (`UploadContentCheck`) + the size limit (`GlobalSettings.MaxUploadFileSizeInBytes`); never trust client paths.
  SVG is off by default; when allowed it is stored through `SvgSanitizer`. A new `IStorageProvider` must do both,
  and implements `OpenFileAsync` (a stored file by its `Url`, `null` when missing, nothing outside its store) so the
  one-off checks after an update can read its files back ([Services.md](Services.md) "Background jobs", D290).
- Grid filter/sort strings go through `GridQueryGuard`, never straight into `Where(string)` / `OrderBy(string)`.
- Redirects: local URLs only (`returnUrl` validated); SEO redirect targets pass `RedirectTarget.IsValid`.
- Content URLs: compare and store through `ContentUrl.Normalize`; build links with `ContentUrl.SiteRelative`
  (never a script address or another host), in a component's `href` through `NavigationManager.ToSiteUrl(content)`
  (D140). Don't hand-roll `"/" + url` or `ToLower()` on URLs.
  Absolute links in emails come from `ToAbsoluteUrl` (uses `Zauber:SiteUrl`, its path kept, else the request's path
  base), never from the `Host` header directly.
- Path base (`UsePathBase`, D101): a site path (`/admin/…`, the `Urls` constants, an `IndexUrl`, a tree item's or
  media item's address) goes through `NavigationManager.ToSiteUrl` for `NavigateTo`, `href`, `src` and Radzen
  `Path`; a return address (`returnUrl`, `redirectUrl`) is `NavigationManager.GetReturnUrl()` (the path from the
  host's root, path base included); server code prefixes `Request.PathBase`. The front end too: a page's link is
  `ToSiteUrl(content)`, rich-text page links and SEO redirect targets get the path base when they are sent
  (D140–D142). `NavigateTo("/admin")` and `href="/admin"` leave the path base; `Security/PathBaseNavigationTests`
  fails on them in the packages, the template's site and the sample site.
- Cookies ZauberCMS writes itself are built with ASP.NET Core's `RequestPathBaseCookieBuilder`, so they are at the
  site's path base as the framework's own are (ZA-290); under a path base the first cookie of a name is the one read
  (`PathBaseCookiesMiddleware`, D143).
- Secrets never in committed `appsettings*.json`; use user-secrets / environment / vault.
- Outbound HTTP to user-supplied URLs uses the `SeoHttp` client (refuses private addresses, has timeouts), or a
  client built the same way. Never `new HttpClient()` / `HtmlWeb.Load` on such a URL.
- Hosting notes for site owners: behind a proxy enable `Zauber:ForwardedHeaders`; on more than one node persist the
  data-protection keys to shared storage (cookies and refresh tickets are protected with them).

## 8. Performance

- Front-end hot path: `CatchAll` → `EntryPage` (reuses `CultureMiddleware.GetEntryModel`, no second lookup) → view.
  Every query on that path is cached (`Cached = true`) or justified.
- Don't call `ExtensionManager.GetInstances<T>()` per item in a loop; resolve once.
- `[GeneratedRegex]` for regexes; avoid allocations in loops; stream large files.

## 9. Testing

Run: `dotnet test --solution ZauberCMS.sln -c Release` (repo root). CI runs it on every PR and before publishing.
`global.json` pins the SDK band and selects the Microsoft.Testing.Platform runner, which xUnit v3 needs on the .NET
10 SDK.

- `tests/ZauberCMS.Core.Tests` — service tests. `Infrastructure/TestSite` builds the **real** DI graph with
  `AddZauberCms`, a private in-memory SQLite database created by the real migrations, the seeders, and a signed-in
  user (`TestSite.SignIn`). The web server is not started. Create a `TestSite` per test class (`IAsyncLifetime`),
  call services through a scope, and assert on what is stored with `QueryDatabaseAsync` (fresh DbContext).
  A test that builds a class needing ZauberCMS's text itself (an SEO check, `RedirectRules`) passes
  `TestText.Localizer`, Core's English (Docs/AdminUI.md "Localisation").
- `tests/ZauberCMS.Components.Tests` — plain unit tests of component-side models (`BlockListState`) and the
  snapshot of shipped property-editor type names (`Discovery/Snapshots/PropertyEditors.txt`: adding an editor means
  adding a line; a line may never be removed or renamed — the names are stored in site databases). Source guards:
  `TypographyGuardTests`, one guard with no list of known offenders (D406, UI redesign R1.7): the type rules, and
  in `TypographyGuardTests.DesignSystem.cs` the design system's (Docs/ui-ux/UI-UX-GUIDE.md §2, §5.4, §6.1), each its
  own test that fails naming the file and line: no `!important`, no inline style (an inline style may only set
  component custom properties, each written out: `style="--zc-<component>-<name>: @value"`, RV-52), no
  `IconStyle.Light` (ZA-670), no Tailwind utility (in any class
  attribute, a C# class string, a script's or an `@apply`; no `@tailwind`), no `rz-p-*`/`rz-m-*`, a `RadzenStack`/`RadzenRow`
  `Gap` only a space token, no raw hex or `rgb()` colour, buttons in the vocabulary (`Buttons_use_the_vocabulary`),
  every `--zauber-*` a token of `Docs/ui-ux/tokens/tokens.json` and every `var(--zc-*)` set by its own component.
  It reads the admin's `.razor`, `.cs`, `.razor.css`, `.razor.js`, `wwwroot/css` and `wwwroot/js`, the account
  pages and the installer's pages. Its few exceptions are the `Exemptions` list, each with its reason, and each
  must still allow something. Every pattern has a sample the rule must flag and one it must pass
  (`The_rules_flag`, `The_rules_pass`): a new pattern gets both. Run only the guard: `dotnet test --project
  tests/ZauberCMS.Components.Tests -c Release -- --filter-class "*TypographyGuardTests"`. Component tests that
  render and click use bUnit (`Shared/AdminTestContext`: the package's text and Core services, and Radzen's).
- `tests/ZauberCMS.Admin.E2E` — the admin end to end, in a browser (Playwright for .NET, headless Chromium).
  `Infrastructure/AdminSite` is an assembly fixture: one site per run, built as a site's `Program.cs` builds it and
  served by Kestrel on a free local port, Development environment, configuration only from the fixture (a new
  SQLite file in a temp folder, the fake `FakeEmailProvider`, background jobs off). `SampleSite` installs it with
  `IInstallService.InstallAsync` and fills it through the services: about 40 pages (blocks nested three deep, a block
  with a property from a composition, a draft, unpublished changes, a protected branch, two in the recycle bin),
  media folders with images and files, two languages and dictionary items, users in the Admin, Editor and Member
  roles, redirects and a sitemap. `AdminSite.NewContextAsync` gives a browser signed in as the administrator (one
  sign-in through the form per run), at a width and in the light or dark theme. Once per machine, and after a
  Playwright update, install its Chromium: `pwsh tests/ZauberCMS.Admin.E2E/bin/Release/<tfm>/playwright.ps1 install
  chromium` (Windows PowerShell: `powershell -File …`). Run only these: `dotnet test --project
  tests/ZauberCMS.Admin.E2E -c Release`. The site and its sample data are shared by every test in the run: an E2E
  test creates the items it changes (its own page, user, media) and never changes the seeded ones or a shared cookie,
  and makes its own browser context with `AdminSite.NewContextAsync`, disposed at its end. The snapshot suite runs
  alone, after the rest (`SnapshotCollection`, no parallel classes). Wait for an address with
  `AdminPage.WaitForUrlAsync`, not `IPage.WaitForURLAsync`: Playwright's reads the address, then listens for the next
  navigation, and misses one that lands in between, as one the server makes after a click does (ZA-739).
- Admin snapshots (UI redesign, Docs/ui-ux/UI-UX-GUIDE.md §14): `Snapshots/BaselineSnapshotTests` shoots every
  screen in `Snapshots/Screens.cs` at 390, 768, 1280, 1440 and 1920 px in the light and dark theme (the window, moving
  data masked), with an axe-core WCAG 2.2 AA report at 390 and 1440 and a keyboard (Tab order) baseline at 1440. It
  compares nothing: it writes artefacts for before/after pairs, never committed. Gated like the SQL Server tests:
  it skips unless `ZAUBER_E2E_SNAPSHOTS=1`. `ZAUBER_E2E_ARTIFACTS` is the folder (relative: from the repository
  root); it must be new or empty, so a run never writes over another set, unless `ZAUBER_E2E_ARTIFACTS_OVERWRITE=1`
  (the suite's own output there is deleted first). Unset: a new `artifacts/e2e/<yyyyMMdd-HHmmss>-<commit>` per run
  (gitignored). Only this suite: add `-- --filter-class "*BaselineSnapshotTests"`.
- Settings shared by every test project live in `tests/Directory.Build.props`, which imports the root one (warnings
  are errors in every project).
- **Every bug fix has a regression test.** A test that describes the correct behaviour of a bug that is still open
  is committed with `Skip = "ZA-NNN (open): …"` after it has been seen to fail; the fix removes the skip. Never
  write a test that asserts the buggy behaviour.
- Test the behaviour through the public service or type, not private details. One behaviour per test, named as a
  sentence. No shared mutable state between tests; no sleeps; no network.
- PostgreSQL and Redis run in Docker containers (Testcontainers, `Infrastructure/TestContainers.cs`), one of each
  for the whole run. `TestSite.CreateAsync(databaseProvider: TestSite.PostgreSqlProvider)` gives a fresh PostgreSQL
  database; a test class whose behaviour depends on the provider gets an `…OnPostgreSql` subclass at the end of its
  file that overrides `DatabaseProvider`. Redis: pass `Zauber:RedisConnectionString` from
  `TestContainers.RedisConnectionStringAsync()`. Without Docker these tests are skipped with a message; on CI (the
  `CI` variable is set) they fail instead.
- SQL Server is not in a container: set `ZAUBER_TEST_SQLSERVER` to a connection string without a database (for
  example `Server=myserver;Integrated Security=true;TrustServerCertificate=true`, or on Windows the per-user LocalDB
  `Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true`; the login needs CREATE DATABASE)
  and the `…OnSqlServer` classes run, each site on its own database, dropped afterwards. Unset (also on CI) they
  are skipped.
- Template smoke test: `tests/template-smoke.ps1` builds the packages, creates a site with `dotnet new zaubercms`,
  publishes and runs it, goes through the installer and checks the pages and their scripts
  ([Releasing.md](Releasing.md)). It needs nuget.org, so it is a script, not part of `dotnet test`; CI runs it on
  every push. Run it after changing a csproj, the packaging, the template or start-up.
- Commit-back step test: `bash tests/commit-back-test.sh` runs CI's stamp and commit-back steps, as written,
  against a scratch bare origin ([Releasing.md](Releasing.md)); CI runs it on every push. Run it after changing
  either step.
- Not built yet: bUnit component tests. UI behaviour without a test still needs its manual verification written
  down.

## 10. Repo hygiene

In place since Roadmap Phase 11b (D43):

- `Directory.Build.props` (root): target framework, nullable, implicit usings, the analysers, warnings as errors,
  NuGet audit, and the four packages' one `Version` and shared metadata. A setting every project shares goes here,
  not in a csproj. `tests/Directory.Build.props` imports it.
- `Directory.Packages.props`: central package management. A new or updated dependency gets its version there; a
  csproj's `PackageReference` has no `Version`. The four packages depend on each other by `ProjectReference` only.
- `ZauberCMS.Template/` has its own `Directory.Build.props` and `Directory.Packages.props` that stop the root ones:
  the template site is copied to consumers by `dotnet new` and keeps explicit versions in its csproj.
- Analysers: `AnalysisLevel` pinned to the .NET version, Recommended rules for Globalization, Performance,
  Reliability, Security and Usage as warnings, and every warning an error (vulnerability advisories excepted: CI's
  scan fails on them). Fix a hit; don't silence it. When a rule really doesn't fit, suppress it at the site with
  `#pragma warning disable … // reason` (narrowest scope), or turn it down in `.editorconfig` with the reason
  written above it.
- `.editorconfig`: indentation as the files are, the §2 code style as IDE suggestions; `.gitattributes`: text
  stored as LF, binary types marked; `global.json`: the SDK band (`rollForward: latestFeature`) and the test runner.
- CI (`.github/workflows/ci.yml`): build, tests, a vulnerability scan of direct and transitive packages, and the
  template smoke test.
- Packages (Phase 11c): a csproj lists only the packages its project references do not already bring; no
  project-wide `NoWarn` for a compiler warning (suppress at the site with the reason); the packages carry the
  readme, icon, Source Link and a symbol package from `Directory.Build.props`.

## 11. API conventions (Roadmap D54, ZA-124)

`ApiConventionTests` checks these over the public types.

- **Recycle-bin flags.** `IncludeDeleted` (also items in the recycle bin) and, where a bin-only list is needed,
  `OnlyDeleted` (only those; wins over `IncludeDeleted`), both `bool` and `false` by default. Never a `bool?`
  tri-state and never `IsDeleted` on a parameter class (`QueryContentParameters.IsDeleted` is the obsolete v4 alias).
  The same shape as `IncludeUnpublished` / `OnlyUnpublished`. A default may never start returning recycled items
  (AGENTS.md rule 4).
- **`Cached` defaults.** `false` on the Get and Query parameters of entities (content, media, users, tags): the
  caller opts in, and the admin and every write path read fresh rows. `true` only on small lookups ZauberCMS reads
  on every request or tree render and clears on every write of their type: `GetGlobalDataParameters`,
  `GetRestrictedMediaUrlsParameters`, `QueryRedirectsParameters`, `HasChildContentParameters`,
  `HasChildContentTypeParameters`. The defaults are pinned by a test: changing one changes what callers get (stale
  rows or extra queries), so it is a breaking change. A new parameter class with `Cached` follows the rule and is
  added to the test.
- **Cancellation tokens.** A public method that takes a token takes it last as
  `CancellationToken cancellationToken = default`; never `CancellationToken?`. Every async method of a service
  interface takes one (`ICacheService` excepted: its load function closes over the caller's token, and one load
  serves every waiter). Two exceptions keep their shape: a method whose signature a framework type fixes (an Identity
  store, a hosted service), and an extension point that keeps a token-less overload for implementations written
  before the token (`ISeoCheck.Check`), where the token overload has no default.
- **Discovery interfaces by feature.** A new extension point goes in `ZauberCMS.Core.<Feature>.Interfaces` (or
  `ZauberCMS.Components.<Feature>` when it takes a UI type, D51), next to the feature it extends, as Umbraco keeps
  its by feature. The existing ones are not moved (a moved interface breaks every plugin's `using` and buys only
  neatness): `ISeoCheck` stays in `ZauberCMS.Core.Seo.Models`, `IStorageProvider` in `ZauberCMS.Core.Providers`,
  `IEmailProvider`, `IStartupPlugin` and `IExternalAuthenticationProvider` in `ZauberCMS.Core.Plugins.Interfaces`,
  `ITreeContextMenu` in `ZauberCMS.Components.ContextMenus`. A new one is added to
  `ExtensionManager.DiscoveryInterfaces` and to the extension table in AGENTS.md.
- **Names (new code).** Parameter classes are `<Verb><Entity>Parameters` (Get, Query, Save, Delete, …) in
  `<Feature>/Parameters`; order enums `Get<Entity>OrderBy`; a service method is `<Verb><Entity>Async` and returns
  `HandlerResult<T>` for writes (§6).

## Known deviations (exist today — do not copy)

| Pattern in code | Target | Example |
| --- | --- | --- |
| `SaveChangesAndLog` swallows exceptions into UI message text | log + generic message | `Extensions/DbContextExtensions.cs` |
| Static `Serilog.Log.*` alongside `ILogger<T>` | `ILogger<T>` only | `DbContextExtensions.cs`, `ZauberSetup.cs` |
| `ToLower()` search comparisons | provider-safe comparisons | `ContentService`, `MembershipService` |
| `ISeedData.Initialise` is synchronous | async seeding | `Data/Interfaces/ISeedData.cs` |
| `PendingModelChangesWarning` suppressed | detect drift in CI | the three DbContexts |
