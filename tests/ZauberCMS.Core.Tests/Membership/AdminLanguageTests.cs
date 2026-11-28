using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Languages;
using ZauberCMS.Core.Languages.Interfaces;
using ZauberCMS.Core.Languages.Services;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Membership.Parameters;
using ZauberCMS.Core.Membership.Services;
using ZauberCMS.Core.Middleware;
using ZauberCMS.Core.Sections.Interfaces;
using ZauberCMS.Core.Settings;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Services;
using ZauberCMS.Core.Tests.Infrastructure;

namespace ZauberCMS.Core.Tests.Membership;

/// <summary>
/// Each back-office user's admin language (Roadmap Phase 10k, ZP-010, D180–D185): the languages the admin has text
/// in, the choice stored on the user, applied to the user's admin requests and circuits, the default for everyone
/// else, and who may change it.
/// </summary>
public class AdminLanguageTests : IAsyncLifetime
{
    /// <summary>Overridden by the PostgreSQL and SQL Server copies of this class at the end of the file.</summary>
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    // A French site: ZauberCMS's English is then a language of its own, whatever the scanned assemblies translate
    private TestSite _site = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync(
        new Dictionary<string, string?> { ["Zauber:AdminDefaultLanguage"] = "fr" }, DatabaseProvider);

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    // ---- The languages (no database) ----

    [Fact]
    public async Task D181_the_languages_are_the_default_ZauberCMS_English_and_each_culture_a_ZauberText_file_has()
    {
        // This assembly, passed as a site's plugin, has General.fr.resx and General.fr-CA.resx (satellites fr/, fr-CA/),
        // and ContextMenus.pl.resx (pl/, Phase 10j's plural forms): a translation of one area is a language too
        var english = await LanguagesOfAsync("en-US");
        Assert.Equal(["en-US", "fr", "fr-CA", "pl"], english.Select(x => x.Name));

        // French by default: ZauberCMS's English is listed, by its native name, in native-name order
        var french = await LanguagesOfAsync("fr");
        Assert.Equal(["en", "fr", "fr-CA", "pl"], french.Select(x => x.Name));

        // A culture whose text the default already shows (its parent: fr for fr-CA) is not listed apart from it
        var canadian = await LanguagesOfAsync("fr-CA");
        Assert.Equal(["en", "fr-CA", "pl"], canadian.Select(x => x.Name));
    }

    [Fact]
    public async Task D181_without_the_translations_the_list_is_the_default_and_English()
    {
        // Only ZauberCMS's own assemblies (and the test host): ZauberCMS ships English only
        var languages = await LanguagesOfAsync("de", withThisAssembly: false,
            withoutTestAssemblyTranslations: true);

        Assert.Equal(["de", "en"], languages.Select(x => x.Name));
    }

    [Fact]
    public async Task D185_a_site_with_its_own_localiser_lists_the_default_and_English_unless_it_says_more()
    {
        var languages = await LanguagesOfAsync("fr", ownLocalizer: true);

        Assert.Equal(["en", "fr"], languages.Select(x => x.Name));
    }

    // ---- The choice ----

    [Fact]
    public async Task D180_the_choice_is_stored_on_the_user_and_changes_nothing_else()
    {
        var user = await _site.CreateUserAsync("chooser");
        _site.SignIn(user);
        await WithUserManagerAsync(async manager =>
        {
            var stored = (await manager.FindByIdAsync(user.Id.ToString()))!;
            stored.ExtendedData["Other"] = "kept";
            Assert.True((await manager.UpdateAsync(stored)).Succeeded);
        });
        var before = await StoredAsync(user.Id);

        var result = await ChangeAsync(user.Id, " EN ");

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        var after = await StoredAsync(user.Id);
        Assert.Equal("en", after.GetAdminLanguage());
        Assert.Equal("kept", after.ExtendedData["Other"].ToString());
        Assert.Equal(before.SecurityStamp, after.SecurityStamp);
        Assert.Equal(before.UserName, after.UserName);
        Assert.True(await AuditedAsync("chooser changed their admin language to en"));

        // None: the key goes, and the user follows Zauber:AdminDefaultLanguage again
        Assert.True((await ChangeAsync(user.Id, null)).Success);
        Assert.Null((await StoredAsync(user.Id)).GetAdminLanguage());
        Assert.False((await StoredAsync(user.Id)).ExtendedData.ContainsKey(Constants.ExtendedDataKeys.AdminLanguage));
        Assert.True(await AuditedAsync("chooser changed their admin language to the default"));
    }

    [Fact]
    public async Task D181_a_language_the_admin_has_no_text_in_is_refused()
    {
        var user = await _site.CreateUserAsync("chooser");

        var result = await ChangeAsync(user.Id, "de");

        Assert.False(result.Success);
        Assert.Contains(result.Messages, m => m.Message == "de is not one of the admin's languages.");
        Assert.Null((await StoredAsync(user.Id)).GetAdminLanguage());
    }

    [Fact]
    public async Task D181_a_stored_language_that_is_no_longer_listed_gives_the_default()
    {
        var user = await _site.CreateUserAsync("pack-removed");
        // Stored when a German language pack was installed, since removed
        await WithUserManagerAsync(async manager =>
        {
            var stored = (await manager.FindByIdAsync(user.Id.ToString()))!;
            stored.SetAdminLanguage("de");
            Assert.True((await manager.UpdateAsync(stored)).Succeeded);
        });

        Assert.Equal("fr", (await LanguageOfAsync(await PrincipalOfAsync(user))).Name);
    }

    [Fact]
    public async Task D182_nobody_signed_in_and_a_user_with_no_choice_get_the_default()
    {
        var user = await _site.CreateUserAsync("no-choice");

        Assert.Equal("fr", (await LanguageOfAsync(new ClaimsPrincipal(new ClaimsIdentity()))).Name);
        Assert.Equal("fr", (await LanguageOfAsync(await PrincipalOfAsync(user))).Name);
        // Signed in by another scheme, with an id that is not one of ours
        Assert.Equal("fr", (await LanguageOfAsync(new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "not-a-guid")], "Bearer")))).Name);
    }

    // ---- Applied ----

    [Fact]
    public async Task D182_an_admin_request_runs_in_the_signed_in_user_s_language_and_another_user_s_in_the_default()
    {
        var chooser = await _site.CreateUserAsync("chooser");
        var other = await _site.CreateUserAsync("other");
        Assert.True((await ChangeAsync(chooser.Id, "en")).Success);

        Assert.Equal("en", await AdminRequestCultureAsync(await PrincipalOfAsync(chooser)));
        Assert.Equal("fr", await AdminRequestCultureAsync(await PrincipalOfAsync(other)));
        Assert.Equal("fr", await AdminRequestCultureAsync(new ClaimsPrincipal(new ClaimsIdentity())));
    }

    [Fact]
    public async Task D182_the_choice_is_read_once_into_the_cache_and_a_change_clears_it()
    {
        var user = await _site.CreateUserAsync("cached");
        var principal = await PrincipalOfAsync(user);
        Assert.Equal("fr", (await LanguageOfAsync(principal)).Name);
        Assert.True(_site.Services.GetRequiredService<ServerCache>()
            .TryGet(AdminLanguageService.LanguageCacheKey(user.Id), out string? cached));
        Assert.Equal(string.Empty, cached);

        Assert.True((await ChangeAsync(user.Id, "en")).Success);

        Assert.Equal("en", (await LanguageOfAsync(principal)).Name);
    }

    [Fact]
    public async Task D182_an_admin_circuit_runs_in_its_user_s_language_and_keeps_it_until_the_next_full_load()
    {
        var previous = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            var user = await _site.CreateUserAsync("circuit-user");
            Assert.True((await ChangeAsync(user.Id, "en")).Success);
            _site.SignIn(user);
            // What the circuit took from the request that opened the connection
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("es-ES");

            using var scope = _site.CreateScope();
            var circuit = AdminCircuitHandler(scope);
            Assert.Equal("en", await CultureOfActivityAsync(circuit));

            // Changed (in another tab, say): this circuit keeps its language, the next one has the new one
            Assert.True((await ChangeAsync(user.Id, null)).Success);
            Assert.Equal("en", await CultureOfActivityAsync(circuit));
            using var reloaded = _site.CreateScope();
            Assert.Equal("fr", await CultureOfActivityAsync(AdminCircuitHandler(reloaded)));
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = previous;
        }
    }

    [Fact]
    public async Task D182_a_circuit_whose_user_is_not_known_yet_asks_again_at_its_next_activity()
    {
        var previous = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            var user = await _site.CreateUserAsync("late-sign-in");
            Assert.True((await ChangeAsync(user.Id, "en")).Success);
            _site.SignIn(null);

            using var scope = _site.CreateScope();
            var circuit = AdminCircuitHandler(scope);
            Assert.Equal("fr", await CultureOfActivityAsync(circuit));

            _site.SignIn(user);
            Assert.Equal("en", await CultureOfActivityAsync(circuit));
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = previous;
        }
    }

    // ---- Who may change it (the user page: D68) ----

    [Fact]
    public async Task D183_the_user_page_s_check_lets_a_Users_manager_set_the_language_only_of_users_D68_lets_them_change()
    {
        var managers = new Role { Name = "Managers" };
        managers.SetAllowedSections([Constants.Sections.ContentSection, Constants.Sections.UsersSection]);
        var writers = new Role { Name = "Writers" };
        writers.SetAllowedSections([Constants.Sections.ContentSection]);
        await SaveRoleAsync(managers);
        await SaveRoleAsync(writers);
        await EnsureRoleAsync(Constants.Roles.AdminRoleName);
        var manager = await _site.CreateUserAsync("manager");
        var writer = await _site.CreateUserAsync("writer");
        var admin = await _site.CreateUserAsync("an-admin");
        await AddToRoleAsync(manager, "Managers");
        await AddToRoleAsync(writer, "Writers");
        await AddToRoleAsync(admin, Constants.Roles.AdminRoleName);
        var managerPrincipal = await PrincipalOfAsync(manager);
        _site.SignIn(manager);

        using var scope = _site.CreateScope();
        var access = scope.ServiceProvider.GetRequiredService<IBackOfficeAccessService>();
        // The page asks before each save (UserEditor.MayChangeAsync): an administrator is not the manager's to change
        Assert.False((await access.CanEditUserAsync(managerPrincipal, admin.Id, Ct)).Allowed);
        Assert.True((await access.CanEditUserAsync(managerPrincipal, writer.Id, Ct)).Allowed);

        // Saved with the page, as the picker on it sets it
        var page = (await StoredAsync(writer.Id));
        var writerStamp = page.SecurityStamp;
        Assert.Equal("fr", (await LanguageOfAsync(await PrincipalOfAsync(writer))).Name); // cached now
        page.SetAdminLanguage("en");
        var saved = await scope.ServiceProvider.GetRequiredService<IMembershipService>()
            .SaveUserAsync(new SaveUserParameters { User = page }, Ct);

        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
        Assert.Equal("en", (await LanguageOfAsync(await PrincipalOfAsync(writer))).Name);
        // The writer's sessions go on: a language is not part of their sign-in (ZA-330)
        Assert.Equal(writerStamp, (await StoredAsync(writer.Id)).SecurityStamp);
        Assert.Equal("fr", (await LanguageOfAsync(await PrincipalOfAsync(admin))).Name);
    }

    [Fact]
    public async Task ZA330_saving_a_user_s_page_ends_their_sessions_only_when_their_roles_change()
    {
        await EnsureRoleAsync("Writers");
        var self = await _site.CreateUserAsync("self");
        var other = await _site.CreateUserAsync("other");
        using var scope = _site.CreateScope();
        var membership = scope.ServiceProvider.GetRequiredService<IMembershipService>();

        // Your own page, saved without a new name, address or roles: your session goes on (it used to end within
        // five minutes, the new stamp failing the next check)
        _site.SignIn(self);
        var mine = await StoredAsync(self.Id);
        mine.PhoneNumber = "0123";
        var savedMine = await membership.SaveUserAsync(new SaveUserParameters { User = mine }, Ct);
        Assert.True(savedMine.Success, TestSite.Describe(savedMine.Messages));
        Assert.Equal(mine.SecurityStamp, (await StoredAsync(self.Id)).SecurityStamp);
        Assert.False(savedMine.RefreshSignIn);

        // Another user's profile: their sessions go on too
        var theirs = await StoredAsync(other.Id);
        theirs.PhoneNumber = "0456";
        Assert.True((await membership.SaveUserAsync(new SaveUserParameters { User = theirs }, Ct)).Success);
        Assert.Equal(theirs.SecurityStamp, (await StoredAsync(other.Id)).SecurityStamp);

        // Another user's new roles end their sessions, so an open tab does not keep a role taken away
        var withRole = await StoredAsync(other.Id);
        Assert.True((await membership.SaveUserAsync(new SaveUserParameters { User = withRole, Roles = ["Writers"] }, Ct)).Success);
        Assert.NotEqual(withRole.SecurityStamp, (await StoredAsync(other.Id)).SecurityStamp);
        var withoutRole = await StoredAsync(other.Id);
        Assert.True((await membership.SaveUserAsync(new SaveUserParameters { User = withoutRole, Roles = [] }, Ct)).Success);
        Assert.NotEqual(withoutRole.SecurityStamp, (await StoredAsync(other.Id)).SecurityStamp);

        // A new name: UserManager replaces the stamp itself
        var renamed = await StoredAsync(other.Id);
        renamed.UserName = "other-renamed";
        Assert.True((await membership.SaveUserAsync(new SaveUserParameters { User = renamed }, Ct)).Success);
        Assert.NotEqual(renamed.SecurityStamp, (await StoredAsync(other.Id)).SecurityStamp);
    }

    [Fact]
    public async Task ZA332_a_user_save_a_save_hook_refuses_says_so_and_the_language_it_stored_still_applies()
    {
        var user = await _site.CreateUserAsync("refused");
        var principal = await PrincipalOfAsync(user);
        Assert.Equal("fr", (await LanguageOfAsync(principal)).Name); // cached now
        var page = await StoredAsync(user.Id);
        page.SetAdminLanguage("en");

        HandlerResult<User> saved;
        using (var recorder = SaveHookRecorder.Start())
        {
            recorder.Veto = (row, _) => row is User;
            using var scope = _site.CreateScope();
            saved = await scope.ServiceProvider.GetRequiredService<IMembershipService>()
                .SaveUserAsync(new SaveUserParameters { User = page }, Ct);
        }

        // It said "saved" before
        Assert.False(saved.Success);
        Assert.Contains(saved.Messages, m => m.MessageType == ResultMessageType.Error);
        // UserManager stored the profile before the hooks ran (Docs/Services.md): the cache does not hide it
        Assert.Equal("en", (await LanguageOfAsync(principal)).Name);
    }

    [Fact]
    public async Task ZA331_a_copy_of_the_user_loaded_earlier_neither_drops_nor_reverts_the_pending_email_change()
    {
        var user = await _site.CreateUserAsync("mover");
        _site.SignIn(user);
        // The page was opened before the user asked for the new address in "Your account"
        var pageWithout = await StoredAsync(user.Id);
        await SetPendingEmailAsync(user.Id, "typo@example.test");
        var pageWithTypo = await StoredAsync(user.Id);
        await SetPendingEmailAsync(user.Id, "right@example.test");

        using var scope = _site.CreateScope();
        var membership = scope.ServiceProvider.GetRequiredService<IMembershipService>();
        pageWithout.SetAdminLanguage("en");
        Assert.True((await membership.SaveUserAsync(new SaveUserParameters { User = pageWithout }, Ct)).Success);
        Assert.Equal("right@example.test", PendingEmailOf(await StoredAsync(user.Id)));
        Assert.Equal("en", (await StoredAsync(user.Id)).GetAdminLanguage());

        Assert.True((await membership.SaveUserAsync(new SaveUserParameters { User = pageWithTypo }, Ct)).Success);
        Assert.Equal("right@example.test", PendingEmailOf(await StoredAsync(user.Id)));
        // The page's own copy is not changed by the save
        Assert.Equal("typo@example.test", PendingEmailOf(pageWithTypo));
    }

    // ---- Helpers ----

    private static async Task<IReadOnlyList<CultureInfo>> LanguagesOfAsync(string defaultLanguage, bool withThisAssembly = true,
        bool ownLocalizer = false, bool withoutTestAssemblyTranslations = false)
    {
        var contentRoot = TestSite.CreateContentRoot();
        try
        {
            await using var app = TestSite.BuildApp("", "", contentRoot, validateContainer: true,
                new Dictionary<string, string?> { ["Zauber:AdminDefaultLanguage"] = defaultLanguage },
                additionalAssemblies: withThisAssembly ? [typeof(AdminLanguageTests).Assembly] : [],
                afterAddZauberCms: builder =>
                {
                    if (ownLocalizer)
                    {
                        builder.Services.AddSingleton<IStringLocalizer<ZauberText>, OwnLocalizer>();
                    }

                    if (withoutTestAssemblyTranslations)
                    {
                        // The test host is the entry assembly, so it is scanned anyway: a catalog of ZauberCMS's own
                        builder.Services.AddSingleton(_ => ZauberTextCatalog.FromAssemblies([],
                            [typeof(ZauberText).Assembly, typeof(global::ZauberCMS.Components.Shared.AdminErrorBoundary).Assembly],
                            NullLoggerFactory.Instance));
                    }
                });
            using var scope = app.Services.CreateScope();
            return scope.ServiceProvider.GetRequiredService<IAdminLanguageService>().GetLanguages();
        }
        finally
        {
            Directory.Delete(contentRoot, recursive: true);
        }
    }

    private async Task<CultureInfo> LanguageOfAsync(ClaimsPrincipal principal)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IAdminLanguageService>().GetLanguageAsync(principal, Ct);
    }

    private async Task<string?> AdminRequestCultureAsync(ClaimsPrincipal user)
    {
        var previous = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("es-ES");
            using var scope = _site.CreateScope();
            string? seen = null;
            var middleware = new CultureMiddleware(_ =>
                {
                    seen = CultureInfo.CurrentUICulture.Name;
                    return Task.CompletedTask;
                },
                scope.ServiceProvider.GetRequiredService<IOptions<ZauberSettings>>(),
                NullLogger<CultureMiddleware>.Instance);
            var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider, User = user };
            context.Request.Path = "/admin/content";

            await middleware.InvokeAsync(context, scope.ServiceProvider.GetRequiredService<IContentService>());

            Assert.Equal(seen, context.Features.Get<IRequestCultureFeature>()?.RequestCulture.UICulture.Name);
            return seen;
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = previous;
        }
    }

    private static AdminCultureCircuitHandler AdminCircuitHandler(IServiceScope scope) =>
        new(new AdminNavigation(), scope.ServiceProvider.GetRequiredService<IAdminLanguageService>(),
            scope.ServiceProvider.GetRequiredService<ICurrentUserAccessor>(),
            NullLogger<AdminCultureCircuitHandler>.Instance);

    private static async Task<string?> CultureOfActivityAsync(AdminCultureCircuitHandler circuit)
    {
        string? seen = null;
        await circuit.CreateInboundActivityHandler(_ =>
        {
            seen = CultureInfo.CurrentUICulture.Name;
            return Task.CompletedTask;
        })(null!);
        return seen;
    }

    private async Task<HandlerResult<User>> ChangeAsync(Guid userId, string? language)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IMembershipService>().ChangeAdminLanguageAsync(
            new ChangeAdminLanguageParameters { UserId = userId, Language = language }, Ct);
    }

    private async Task SaveRoleAsync(Role role)
    {
        using var scope = _site.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<IMembershipService>()
            .SaveRoleAsync(new SaveRoleParameters { Role = role }, Ct);
        Assert.True(result.Success, TestSite.Describe(result.Messages));
    }

    private async Task EnsureRoleAsync(string name)
    {
        using var scope = _site.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<Role>>();
        if (!await roleManager.RoleExistsAsync(name))
        {
            Assert.True((await roleManager.CreateAsync(new Role { Name = name })).Succeeded);
        }
    }

    private Task AddToRoleAsync(User user, string role) => WithUserManagerAsync(async manager =>
        Assert.True((await manager.AddToRoleAsync((await manager.FindByIdAsync(user.Id.ToString()))!, role)).Succeeded));

    private async Task<ClaimsPrincipal> PrincipalOfAsync(User user)
    {
        using var scope = _site.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var factory = scope.ServiceProvider.GetRequiredService<IUserClaimsPrincipalFactory<User>>();
        return await factory.CreateAsync((await userManager.FindByIdAsync(user.Id.ToString()))!);
    }

    private Task<User> StoredAsync(Guid userId) =>
        _site.QueryDatabaseAsync(db => db.Users.AsNoTracking().SingleAsync(x => x.Id == userId, Ct));

    private Task SetPendingEmailAsync(Guid userId, string address) => WithUserManagerAsync(async manager =>
    {
        // What RequestEmailChangeAsync stores for its newest link
        var stored = (await manager.FindByIdAsync(userId.ToString()))!;
        stored.ExtendedData[MembershipService.PendingEmailKey] = address;
        Assert.True((await manager.UpdateAsync(stored)).Succeeded);
    });

    private static string? PendingEmailOf(User user) =>
        user.ExtendedData.TryGetValue(MembershipService.PendingEmailKey, out var value) ? value.ToString() : null;

    private Task<bool> AuditedAsync(string description) =>
        _site.QueryDatabaseAsync(db => db.Audits.AnyAsync(x => x.Description == description, Ct));

    private async Task WithUserManagerAsync(Func<UserManager<User>, Task> action)
    {
        using var scope = _site.CreateScope();
        await action(scope.ServiceProvider.GetRequiredService<UserManager<User>>());
    }

    private sealed class AdminNavigation : NavigationManager
    {
        public AdminNavigation() => Initialize("https://site.test/", "https://site.test/admin/content");
    }

    // A site's own text (kept in a database, say): ZauberCMS cannot tell which languages it has
    private sealed class OwnLocalizer : IStringLocalizer<ZauberText>
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, name);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class AdminLanguageTestsOnPostgreSql : AdminLanguageTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class AdminLanguageTestsOnSqlServer : AdminLanguageTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
