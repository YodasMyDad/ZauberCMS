# Installer, first administrator & registration

How a site gets its database and its first administrator, what "installed" means, and the rules for public
registration. Code: `ZauberCMS.Core/Installer/`, `ZauberCMS.Core/Security/`, `ZauberCMS.Core/Extensions/RoleExtensions.cs`,
`ZauberCMS.Components/Account/Pages/Register.razor`. Owner decisions: Roadmap D2, D19–D24.

## The two states before a site is installed

| State | Meaning | What the site does |
| --- | --- | --- |
| No database | `Zauber:DatabaseProvider` or `Zauber:ConnectionString` is empty (`InstallState.IsDatabaseConfigured`) | Starts without touching a database; every request goes to `/install`, database step |
| Not installed | Database is there (migrated at start-up), no installed flag | Every request goes to `/install`, set-up form |

- A new site from the template (and the packaged `appsettings.json`) ships both keys **empty**. A missing
  `DatabaseProvider` key still means SQLite, as before; an unknown provider name is still a start-up error.
- **Installed** is a `GlobalData` row with alias `ZauberInstalled` (`InstallFlag`). It is written once and never
  removed; `InstallState.IsInstalled` latches for the life of the process. The installer does not reopen, even
  when every user is deleted.
- **Upgrade:** a database that has any user row (deleted ones count) and no flag gets the flag at start-up
  (`Source: "Upgrade"`). An existing site never sees the installer. The same rule is the route for an automated
  set-up: an `ISeedData` that creates a user makes the site count as installed (see "Recovery" for making that
  user an administrator).
- **The installer is open to whoever reaches it first** (D20, as in Umbraco and WordPress). Install a site before
  it is public.
- **There is no switch to turn the installer off (D24).** Empty database settings always mean "show the
  installer". So a live site that **loses** its database settings shows the installer to the public, and the first
  visitor to finish it runs an empty site on that address (the real database is not touched). The usual way to
  lose them: the installer wrote them into `appsettings.json` on the server, and the next publish overwrote that
  file with the project's copy. **After installing on a server, put the two settings into the project's
  `appsettings.json` or into environment variables before publishing again.** A start without a database is
  logged as an error for this reason.
- Before a site is installed, the database step lets a visitor make the server try database connections and
  check file paths (20 posts per address per 5 minutes; a SQLite file on a network share is refused). One more
  reason to install before the site is public.

## Migrations and seed data: who runs them, when

Start-up used to be the only place the schema was created. With a site that can start without a connection
string there are three places, all through `IInstallService.InitialiseDatabaseAsync` (pending migrations → every
`ISeedData` → installed check → `RecoverAdminUser`; the first two run once per process, behind a lock), so the
result is the same whichever one runs:

| Situation | Migrations and seed data run |
| --- | --- |
| Connection string present at start-up (every existing site; a new site configured by environment variables) | At start-up, before the pipeline is built, exactly as before. A failed migration stops the host. |
| No connection string at start-up, database chosen in the installer | In the database step: the migrations on the installer's own context **before** `appsettings.json` is written (a failure is shown on the page and nothing has been written), then seed data on the site's context. |
| No connection string at start-up, set by hand later while the site runs | On the first request after configuration shows it (`InstallerMiddleware`). A failure shows "The database cannot be used" and is tried again on the next request. |

- A failing seeder is logged and skipped in all three, as it always was.
- `SeedEditorRole` (Roadmap D69) creates the back-office role `Editor`, with the Content and Media sections, once per
  database: a `GlobalData` row `ZauberEditorRoleSeeded` records that it ran, so a deleted or renamed `Editor` does not
  come back, and a role of that name the site already has (perhaps for front-end members) is left as it is. So a new
  site has `Editor` before the installer creates `Admin` and the starting role, and an upgraded one gets it at its
  first start, with nobody in it.
- EF creates the database itself when it is missing (SQLite file; `CREATE DATABASE` on SQL Server and
  PostgreSQL, when the login may). `DatabaseSetupOnServerTests` runs this against real servers.
- What a site without a database skips at start-up, and what happens instead: the language list for request
  localisation starts as just the admin language, and takes the site's languages from its first request once the
  installer has made the database (`SiteLanguagesRequestCultureProvider`, ZA-307; a language added later in
  Settings > Languages is taken the same way, so the account, fallback and sign-out pages need no restart for it);
  `DailyJob` (first run five minutes after start-up) and the sitemap generator do nothing
  on their first run and work from their next one (24 and 6 hours later), unless `Zauber:Jobs` turns them off. Nothing else at start-up touches the database.
- **Plugins:** asking for `IZauberDbContext` while there is no database throws `InvalidOperationException` naming
  `/install`. The installer middleware keeps every request away, so only code that runs outside a request can
  meet it. A hosted service that uses the database when it starts must check
  `InstallState.IsDatabaseConfigured` first (inject `InstallState`), or it stops the host of a new site. An
  `IStartupPlugin` runs before the container exists: `new InstallState(configuration).IsDatabaseConfigured`.
- The provider is fixed for the process once a database has been prepared (`InstallState.DatabaseProvider`);
  until then it follows configuration, so a wrong value typed by hand can be corrected without a restart.
- The design-time factories (`migrations.ps1`) read `ZauberCMS/appsettings.json`, whose connection string is now
  empty. They never connect, so adding migrations works as before (checked with
  `dotnet ef migrations has-pending-model-changes` for all three contexts).
- Two servers: each has its own `appsettings.json`, so the second one shows the database step too. Pointing it
  at the same database finds the installed flag and the site is simply up. Two people finishing the set-up form
  on two servers in the same instant would both create an administrator; within one server it is serialised.

## Request flow

`InstallerMiddleware` (after forwarded headers and HTTPS redirect, **before authentication**):

- Installed → passes everything through. `/install` is then an ordinary address (content or 404).
- Not installed → answers `/install` itself, and a GET or HEAD of the admin's font
  (`/_content/Radzen.Blazor/fonts/InterVariable.woff2`, read from the web root; D365); any other GET is redirected to
  `/install`, any other method gets 503. Nothing else in the pipeline runs (a site's own endpoints and static files
  included), so nothing needs a database or a signed-in user.
- While not installed it looks for the flag in the database on every installer request and every few seconds
  otherwise, so a second server notices that the first one finished.

The pages are Razor components rendered to a string with `HtmlRenderer` (`Installer/Components/`), not routable
pages: no router, no layout, no static files, no interactivity. Style and script are inline and allowed by a
per-response CSP nonce (and the font by `font-src 'self'`). Forms carry an antiforgery token; POSTs are limited to 20 per address per 5 minutes.
They are in the admin's design system and look (Roadmap D365, D506, D507; UI redesign R8.5, `account/j05-a`–`j05-o`): a
left rail on the header tokens (`color-header-bg`, `color-header-text`, `color-header-text-active`, and the `color-spark`
wand mark and current-step star; done steps show a filled dot and a visually hidden `, done` suffix, collapsing to a
top band of dots with only the current step named at `≤768px`) beside a centred 560px sheet on `color-surface`. The
inline stylesheet (`InstallerAssets`) carries the installer's token subset (Inter Variable, which Radzen.Blazor ships
and the middleware serves itself from the web root at `/_content/Radzen.Blazor/fonts/InterVariable.woff2` — the one
file it serves, falling back to system sans-serif without it; the type tokens, 44px fields with help under the label,
choice cards with visible radios, inline SVG notice, password eye and select chevron icons, and sentence-case buttons
with Back on the left and the secondary and primary actions on the right, stacking primary-first at `≤768px`). Dark mode
follows `prefers-color-scheme: dark` when no theme cookie is present, and honours the admin's `ZauberAdminTheme` cookie
(`standard-dark` or `material-dark` → dark, any other value → light) when set. On the **Create the administrator** step,
the inline script validates all configured `Zauber:Identity:Password*` rules on Continue and Enter (showing localised
errors inline under `#admin-password` with `role="alert"` and `aria-invalid="true"`, keeping focus on the input and
re-checking live on input, while keeping server-side Identity validation as the backstop; ZA-1400), and the final
Install button switches to an `"Installing…"` busy state without setting `disabled`. Without JavaScript, every setup
part renders on one page and the database provider fields still toggle via CSS `:has()`.
The components and `InstallerPageModel` are public only because Razor components are; they are not an
extension point. Their text, and the installer's messages (`InstallService`, `DatabaseSetupParameters`), are
ZauberCMS's text (area `Installer`, `ZauberCMS.Core/Resources/ZauberText/Installer.resx`; Roadmap D95, D121), in
`Zauber:AdminDefaultLanguage`: the middleware sets that culture for every installer request, whatever the browser
asks for, so a site translates the installer with an `Installer.<culture>.resx` of its own ([AdminUI.md](AdminUI.md)
"Localisation"). What comes from the database or the system (a connection error, a file error) stays as it comes. The pages cannot be restyled or extended from a site today (open question in the roadmap);
`IInstallService` can be replaced, and `InstallService`'s methods are virtual.

## Steps

1. **Database** (only in the "no database" state). SQLite / SQL Server / PostgreSQL, from fields or a typed
   connection string (`DatabaseSetupParameters.BuildConnectionString`, built by the provider's own builder).
   "Test the connection" changes nothing that stays. "Set up the database" (`IInstallService.SetUpDatabaseAsync`):
   test → run the migrations on a context of its own → write the two keys into `appsettings.json` in the content
   root (`AppSettingsWriter`: other keys kept, atomic replace, the file's permissions kept; on Windows a file another
   process holds open is tried again for about a second, ZA-441) →
   `IConfigurationRoot.Reload()` → seed data.
   - **No restart.** The DbContexts read the connection string from configuration, and the provider is resolved
     per scope (private `ZauberSetup.ActiveContextType`). A site that starts without a database registers all
     three DbContexts; a site that starts with one registers only its own, as before. (D19 said "writes
     appsettings.json and restarts"; the restart turned out not to be needed.)
   - **Cannot write `appsettings.json`, or another configuration source overrides it:** the database is still
     prepared, and the page shows the two values to set (JSON and `Zauber__DatabaseProvider` /
     `Zauber__ConnectionString`), once. When the site sees them, the installer continues.
2. **Administrator, site, starter content, review**: one form, one POST (`IInstallService.InstallAsync`). Nothing
   is saved before the last button. Order: check the form and the password rules → create the `Admin` and
   starting roles → save `GlobalSettings` (`SiteName`, `DefaultLanguage`, `AllowRegistration`) → create the
   administrator, email confirmed (Identity's own user checks run here; a refusal leaves only the roles and the
   settings behind) → add the role → write the flag. From the account onwards the request's cancellation is
   ignored, and an account that could not be finished is removed. Then the site is installed; the language and
   the starter kit follow, and a failure in those is logged and shown once, not rolled back.
   - **The database already has pages** (`FindExistingSiteAsync`, Roadmap D500): a page is content that is not a
     block and not in the recycle bin. The form is then administrator and review only. The posted site name,
     language, registration switch and starter kit are ignored, and no kit runs. A `SiteName` already stored is
     kept, and so are `DefaultLanguage` and `AllowRegistration`. When no name is stored, the root page's name is
     saved as `SiteName` (the first root by sort order, then name). A site with pages but no name on the root and
     none stored gets no settings row from this step. This is the clone of `ZauberCMS.Web`: the sample database
     has pages and no administrator, so the installer asks for the account and leaves the pages.
3. The administrator is signed in and sent to `/admin`.

No unattended install (D19).

## Recovery: no administrator left

Set `Zauber:Identity:RecoverAdminUser` to the email address or the user name of an **existing** user and restart
(a value with an `@` is matched as an email address only). That user is unlocked, marked as confirmed, and added
to `Admin`; one deleted before v5 is restored. A user deleted since then cannot be: deleting erases the account
(Roadmap D35), and the key logs an error instead. Remove the key afterwards: while it is set, every start logs a warning and
re-applies it, and if it names nobody, whoever later creates an account with that name is promoted at the next
start. It does not create accounts.

## Starter kits (`IStarterKit`)

Discovered (public class in a scanned assembly, constructor injection). On an empty database the installer lists
every kit plus "An empty site"; a kit that cannot be created is logged and left out. A database that already has
pages is not offered a kit, and a kit posted anyway does not run (D500). `InstallAsync(StarterKitContext)` runs after
the flag is written, inside `ICurrentUserAccessor.RunAs` for the new administrator, so the saves of the services
injected into the kit are attributed to them. Nobody is signed in to the request: read the user through
`ICurrentUserAccessor` (or `StarterKitContext.Administrator`), not `AuthenticationStateProvider`, which has no
state here and throws.

The template project ships one (`Starter/StarterSite.cs`: Home Page and Text Page types, two pages, views in
`Views/`, layout in `Layouts/`). ZauberCMS packages ship none: a kit needs views, and views belong to the site.
Take view and editor names from the types (`typeof(HomeView).FullName`, `new TextProperty().Alias`), never as
literals.

## Who becomes an administrator

- The installer's account. Nobody else by being first: `AssignStartingRoleAsync` gives `Zauber:NewUserStartingRole`.
- `GlobalSettings.AdminEmailAddresses` (compared without case): an account with a listed address gets `Admin`
  only when **the person holding the account has proven the address is theirs**:
  - a first sign-in through an external provider that states the address is verified; or
  - setting the account's password from an emailed link (`ResetPasswordAsync`, which also marks the address
    confirmed). Someone who registers with a password and a listed address gets the starting role and is
    emailed that link ("Finish setting up your account"); "Forgot your password" sends it again.

  **Opening a confirmation link does not promote.** The password of a registered account was chosen by whoever
  registered it, who need not be the owner of the address; a link that the owner (or a mail scanner) opens
  would hand that person an administrator account. The registration page says nothing different for a listed
  address. A session that is already signed in gets the new role when its sign-in is next refreshed.
- `RecoverAdminUser` (above), and an administrator editing a user's roles.

Everyone else who works in the admin gets there through a role with sections (Roadmap D38, D66): the seeded
`Editor` (Content and Media) or any role an administrator ticks sections for on its page in Users
([AdminUI.md](AdminUI.md) "Access"). They open only those sections; one who may open Users still cannot change an
administrator or give the `Admin` role, or any role or section they do not have themselves (D68). The starting role
(`Zauber:NewUserStartingRole`, `Member` by default) opens no section whatever is stored on it, and its page refuses
sections (D71): whoever registers gets it.

## Public registration

`GlobalSettings.AllowRegistration` (admin: Settings → Global Settings → Identity). One switch for the one
registration page (`/Account/Register`): the accounts are the same ones that sign in to the admin, and a new
account gets the starting role, which opens no section. A site that existed before the setting: on. An empty
database is asked, and the installer suggests off. A database that already has pages is not asked, and the
stored value stays (D500).

- Off: `GET /Account/Register` answers 404 (the site's `NotFoundComponent`; a POST is refused with 400), the link
  on the login page is hidden, and a first sign-in through an external provider creates no account
  (`ZauberSignInManager.CreateExternalUserAsync` and `IMembershipService.ExternalLoginAsync`).
  `IMembershipService.RegisterUserAsync` itself does not check the switch: a site's own registration form
  decides for itself (open question in the roadmap).
- On, the registration page applies, in this order:
  1. Rate limit policy `ZauberSetup.RegisterRateLimitPolicy` (`"register"`): 5 POSTs per address per 10 minutes
     by default; GETs are free. (It no longer shares `"login"`.) Set in `Zauber:Identity:RegisterRateLimit`
     (`PermitLimit`, `WindowMinutes`; a `PermitLimit` of 0 turns it off); the login pages' `"login"` policy is
     `Zauber:Identity:LoginRateLimit` (10 per 5 minutes). Both count per visitor address, so behind a proxy set
     `Zauber:ForwardedHeaders`. Either policy is replaceable (D104): each is the keyed
     `IRateLimiterPolicy<string>` of its name (`ZauberSetup.LoginRateLimitPolicy`, `RegisterRateLimitPolicy`), by
     default `LoginRateLimiterPolicy` / `RegisterRateLimiterPolicy` (`ZauberCMS.Core.Security.Services`, public, so
     a site can subclass one). A site with its own limiter (another partition key such as a CDN's client-address
     header or the account, another algorithm, a store shared by a farm) registers it under the name, before or
     after `builder.AddZauberCms()`:
     `builder.Services.AddKeyedSingleton<IRateLimiterPolicy<string>, MyLoginPolicy>(ZauberSetup.LoginRateLimitPolicy);`
     (a singleton: the rate limiter builds its policies once). The settings then do nothing unless the site's
     policy reads them. Adding a policy of either name to `RateLimiterOptions` itself still fails with its
     duplicate-name error; the page attributes name the policies, so a plugin page can name one too.
  2. `IFormProtectionService` (replaceable singleton): a honeypot field and a signed timestamp. A filled
     honeypot, a form back in under `Zauber:FormProtection:MinimumFillSeconds` (default 3, 0 = off) or a token
     older than 12 hours is refused. `<FormProtectionFields />` (`ZauberCMS.Components.Shared`) renders the two
     fields; a site can use both on its own static forms. These checks stop scripts that post blindly. A token
     sends one form (ZA-150): once the checks pass, the page calls `TryUseToken`, and the token is refused
     (`AlreadyUsed`) for the rest of its 12 hours; `Validate` alone does not use it up, so a form shown again after
     a refused post keeps its timing. Used tokens are remembered in each server's memory: behind a load balancer a
     token could be used once per server. A site's own form calls `TryUseToken` the same way; a replacement
     service that does not implement it (the default interface method) remembers nothing.
  3. `ICaptchaProvider`, when the site has one.

### CAPTCHA providers (`ICaptchaProvider`)

ZauberCMS ships none (no new dependency, D23). A site adds a public class; with several,
`Zauber:Plugins:CaptchaProvider` names the one to use (a wrong name stops the site at start-up, naming the
setting and the providers found; it never means "no CAPTCHA").

```csharp
public class TurnstileCaptcha(IHttpClientFactory http, IConfiguration config) : ICaptchaProvider
{
    public Type Component => typeof(TurnstileWidget);   // static markup: the widget div + its <script>

    public async Task<bool> VerifyAsync(HttpContext context, CancellationToken ct = default)
    {
        var response = await http.CreateClient().PostAsync(
            "https://challenges.cloudflare.com/turnstile/v0/siteverify",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["secret"] = config["Turnstile:Secret"]!,
                ["response"] = context.Request.Form["cf-turnstile-response"].ToString()
            }), ct);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
        return result.GetProperty("success").GetBoolean();
    }
}
```

The widget component is rendered inside the static form above the submit button; it must not need interactivity.
`VerifyAsync` returning false or throwing refuses the registration.

## Rules for changes here

- The installer must keep working with **no database, no static files and no network**: no CDN assets (the font is
  the one file it serves itself, and the page works without it), no
  `IZauberDbContext` before the database step has succeeded, no service that reads the signed-in user before the
  administrator exists.
- Never add a way back from installed to not installed, and never promote an account because a link was opened.
- A new installer question that is stored goes into `InstallParameters` + `GlobalSettings` (with a default that
  keeps existing sites unchanged), not into a new table.
- `IInstallService` returns its own result types (`InstallResult`, `DatabaseSetupResult`), not `HandlerResult<T>`:
  they carry warnings and a "set it by hand" outcome that `HandlerResult<T>` has no place for.
- Tests: `tests/ZauberCMS.Core.Tests/Installer/`, `Membership/StartingRoleTests.cs`, `Security/FormProtectionTests.cs`.
  `TestSite.CreateAsync(createUser: false)` gives a site that is not installed.
