using System.Text;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ZauberCMS.Core.Installer;
using ZauberCMS.Core.Installer.Components;
using ZauberCMS.Core.Installer.Middleware;
using ZauberCMS.Core.Installer.Models;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Tests.Infrastructure;

namespace ZauberCMS.Core.Tests.Installer;

/// <summary>
/// Roadmap D20/D21: while a site is not installed every request goes to the installer; once it is, the installer
/// is gone and its address is an ordinary one again.
/// </summary>
public class InstallerMiddlewareTests : IAsyncLifetime
{
    private TestSite _site = null!;
    private InstallerMiddleware _middleware = null!;
    private bool _nextCalled;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync(createUser: false);
        // What start-up does for a site that has a database
        _site.Services.GetRequiredService<InstallState>().MarkDatabaseInitialised();
        _middleware = new InstallerMiddleware(_ =>
        {
            _nextCalled = true;
            return Task.CompletedTask;
        }, _site.Services.GetRequiredService<InstallState>(), _site.Services.GetRequiredService<ILoggerFactory>());
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<(HttpContext Context, string Body)> SendAsync(string method, string path,
        Dictionary<string, string>? form = null, string? cookie = null, string? address = "203.0.113.7", string? pathBase = null)
    {
        using var scope = _site.CreateScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Request.Method = method;
        context.Request.Scheme = "https";
        context.Request.Host = new HostString("site.test");
        context.Request.PathBase = pathBase;
        context.Request.Path = path;
        context.Connection.RemoteIpAddress = address == null ? null : System.Net.IPAddress.Parse(address);
        context.Response.Body = new MemoryStream();
        if (cookie != null)
        {
            context.Request.Headers.Cookie = cookie;
        }

        if (form != null)
        {
            var encoded = await new FormUrlEncodedContent(form).ReadAsByteArrayAsync(Ct);
            context.Request.ContentType = "application/x-www-form-urlencoded";
            context.Request.ContentLength = encoded.Length;
            context.Request.Body = new MemoryStream(encoded);
        }

        // SignInManager reads the request from the accessor
        scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext = context;
        _nextCalled = false;
        await _middleware.InvokeAsync(context);

        context.Response.Body.Position = 0;
        return (context, await new StreamReader(context.Response.Body, Encoding.UTF8).ReadToEndAsync(Ct));
    }

    // The installer page with its antiforgery cookie and token, as a browser has them after a GET
    private async Task<(string Cookie, string Field, string Token)> OpenInstallerAsync()
    {
        var (context, body) = await SendAsync("GET", "/install");
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        var cookie = context.Response.Headers.SetCookie.ToString().Split(';')[0];
        var field = _site.Services.GetRequiredService<IOptions<AntiforgeryOptions>>().Value.FormFieldName;
        var marker = $"name=\"{field}\" value=\"";
        var start = body.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
        return (cookie, field, body[start..body.IndexOf('"', start)]);
    }

    private static Dictionary<string, string> SetupForm(string field, string token) => new()
    {
        [field] = token,
        ["step"] = "setup",
        ["adminName"] = "Ada Admin",
        ["adminEmail"] = "ada@example.test",
        ["adminPassword"] = "Passw0rd-For-Tests",
        ["siteName"] = "Wand & Hat",
        ["language"] = "en-GB",
        ["starterKit"] = ""
    };

    [Theory]
    [InlineData("/")]
    [InlineData("/admin")]
    [InlineData("/Account/Register")]
    [InlineData("/media/picture.jpg")]
    public async Task Before_the_install_every_page_leads_to_the_installer(string path)
    {
        var (context, _) = await SendAsync("GET", path);

        Assert.False(_nextCalled);
        Assert.Equal(StatusCodes.Status302Found, context.Response.StatusCode);
        Assert.Equal("/install", context.Response.Headers.Location.ToString());
    }

    [Fact]
    public async Task Before_the_install_a_post_to_the_site_is_refused()
    {
        var (context, _) = await SendAsync("POST", "/Account/Login", new Dictionary<string, string> { ["x"] = "y" });

        Assert.False(_nextCalled);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, context.Response.StatusCode);
    }

    [Fact]
    public async Task The_installer_page_is_locked_down_and_never_cached()
    {
        var (context, body) = await SendAsync("GET", "/install");

        Assert.False(_nextCalled);
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Contains("Create the administrator", body);
        Assert.Contains("no-store", context.Response.Headers.CacheControl.ToString());
        Assert.Equal("DENY", context.Response.Headers.XFrameOptions.ToString());
        var policy = context.Response.Headers.ContentSecurityPolicy.ToString();
        Assert.Contains("default-src 'none'", policy);
        Assert.Contains("frame-ancestors 'none'", policy);
        // The only style and script allowed are the page's own, by a nonce that is new for each response
        var nonce = policy.Split("'nonce-")[1].Split('\'')[0];
        Assert.Contains($"<style nonce=\"{nonce}\">", body);
        Assert.Contains($"<script nonce=\"{nonce}\">", body);
        var (second, _) = await SendAsync("GET", "/install");
        Assert.DoesNotContain(nonce, second.Response.Headers.ContentSecurityPolicy.ToString());
    }

    [Fact]
    public async Task An_existing_site_asks_only_for_the_administrator()
    {
        await _site.QueryDatabaseAsync(async db =>
        {
            var type = new ZauberCMS.Core.Content.Models.ContentType { Name = "Page", Alias = "page" };
            var root = new ZauberCMS.Core.Content.Models.Content
            {
                Name = "Website", Url = "website", ContentType = type, IsRootContent = true, Published = true
            };
            db.ContentTypes.Add(type);
            db.Contents.Add(root);
            db.Contents.Add(new ZauberCMS.Core.Content.Models.Content
            {
                Name = "About", Url = "about", ContentType = type, Parent = root, Published = true
            });
            return await db.SaveChangesAsync(Ct);
        });

        var (_, body) = await SendAsync("GET", "/install");

        Assert.Contains("This database already has the site Website, with 2 pages.", body);
        Assert.Contains("Already in this database. Not changed.", body);
        Assert.DoesNotContain("Start with some content?", body);
        Assert.DoesNotContain("Name your site", body);
        Assert.DoesNotContain("name=\"siteName\"", body);
        Assert.DoesNotContain("data-pane=\"starter\"", body);
        Assert.DoesNotContain("data-rail=\"site\"", body);
    }

    [Fact]
    public async Task D365_the_installer_page_is_in_the_admin_s_font_which_its_policy_lets_it_load_from_the_site()
    {
        var (context, body) = await SendAsync("GET", "/install", pathBase: "/site");

        Assert.Contains("font-src 'self'", context.Response.Headers.ContentSecurityPolicy.ToString());
        // Inter, from Radzen's fonts folder, at the address the admin's theme loads it from, below the path base (D507)
        Assert.Contains("@font-face { font-family: \"Inter\"; src: url(\"/site/_content/Radzen.Blazor/fonts/InterVariable.woff2\")", body);
        Assert.Contains("--zauber-font-sans: \"Inter\",", body);
        Assert.DoesNotContain("Palatino", body);
    }

    [Theory]
    [InlineData(false, 2)]
    [InlineData(true, 1)]
    public async Task ZA514_the_manual_step_s_settings_are_in_boxes_the_keyboard_can_scroll(bool fileWritten, int boxes)
    {
        await using var renderer = new HtmlRenderer(_site.Services, _site.Services.GetRequiredService<ILoggerFactory>());
        var model = new InstallerPageModel
        {
            Step = InstallerStep.ManualConfiguration,
            ManualConfiguration = new DatabaseSetupResult
            {
                ManualConfigurationRequired = true, SettingsFileWritten = fileWritten, DatabaseProvider = "Sqlite",
                ConnectionString = "DataSource=" + new string('x', 200) + ".db"
            }
        };

        var html = await renderer.Dispatcher.InvokeAsync(async () =>
            (await renderer.RenderComponentAsync<InstallerManualStep>(ParameterView.FromDictionary(
                new Dictionary<string, object?> { [nameof(InstallerManualStep.Model)] = model }))).ToHtmlString());

        // A long line scrolls the box sideways: a box the keyboard cannot reach cannot be scrolled with it (WCAG 2.1.1)
        Assert.Equal(boxes, System.Text.RegularExpressions.Regex.Count(html, "<pre tabindex=\"0\">"));
        Assert.DoesNotContain("<pre>", html);
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("HEAD")]
    public async Task D365_before_the_install_the_installer_serves_the_admin_s_font_itself(string method)
    {
        var webRoot = Directory.CreateTempSubdirectory("zauber-installer-font-");
        try
        {
            var fonts = Directory.CreateDirectory(Path.Combine(webRoot.FullName, "_content", "Radzen.Blazor", "fonts"));
            await File.WriteAllBytesAsync(Path.Combine(fonts.FullName, "InterVariable.woff2"), [1, 2, 3], Ct);
            using var files = new PhysicalFileProvider(webRoot.FullName);

            var (context, body) = await SendFontRequestAsync(method, files);

            Assert.False(_nextCalled);
            Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
            Assert.Equal("font/woff2", context.Response.ContentType);
            Assert.Equal(3, context.Response.ContentLength);
            byte[] expected = method == "GET" ? [1, 2, 3] : [];
            Assert.Equal(expected, body);
        }
        finally
        {
            webRoot.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task D365_without_the_font_file_the_installer_answers_not_found_and_nothing_else_runs()
    {
        var (context, body) = await SendFontRequestAsync("GET", new NullFileProvider());

        Assert.False(_nextCalled);
        Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
        Assert.Empty(body);
    }

    // The font's request, with only the web root to read it from: the installer needs nothing else for it
    private async Task<(HttpContext Context, byte[] Body)> SendFontRequestAsync(string method, IFileProvider webRoot)
    {
        await using var services = new ServiceCollection()
            .AddSingleton<IWebHostEnvironment>(new WebRootOnly(webRoot))
            .BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = services };
        context.Request.Method = method;
        context.Request.Path = "/_content/Radzen.Blazor/fonts/InterVariable.woff2";
        var body = new MemoryStream();
        context.Response.Body = body;
        _nextCalled = false;
        await _middleware.InvokeAsync(context);
        return (context, body.ToArray());
    }

    private sealed class WebRootOnly(IFileProvider webRoot) : IWebHostEnvironment
    {
        public IFileProvider WebRootFileProvider { get; set; } = webRoot;
        public string WebRootPath { get; set; } = string.Empty;
        public string ApplicationName { get; set; } = "Tests";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string ContentRootPath { get; set; } = string.Empty;
        public string EnvironmentName { get; set; } = "Development";
    }

    [Fact]
    public async Task A_post_without_the_antiforgery_token_installs_nothing()
    {
        var (context, body) = await SendAsync("POST", "/install", SetupForm("__RequestVerificationToken", "forged"));

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.Contains("open for too long", body);
        Assert.False(await _site.QueryDatabaseAsync(db => db.Users.AnyAsync(Ct)));
    }

    [Fact]
    public async Task Posting_the_form_installs_the_site_signs_the_administrator_in_and_closes_the_installer()
    {
        var (cookie, field, token) = await OpenInstallerAsync();

        var (context, _) = await SendAsync("POST", "/install", SetupForm(field, token), cookie);

        Assert.Equal(StatusCodes.Status303SeeOther, context.Response.StatusCode);
        Assert.Equal("/admin", context.Response.Headers.Location.ToString());
        Assert.Contains(IdentityConstants.ApplicationScheme, context.Response.Headers.SetCookie.ToString());
        Assert.True(_site.Services.GetRequiredService<InstallState>().IsInstalled);
        using (var scope = _site.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            var admin = await userManager.FindByEmailAsync("ada@example.test");
            Assert.NotNull(admin);
            Assert.True(await userManager.IsInRoleAsync(admin, Constants.Roles.AdminRoleName));
        }

        // From now on the middleware is out of the way, for its own address too
        var (page, _) = await SendAsync("GET", "/about");
        Assert.True(_nextCalled);
        Assert.Equal(StatusCodes.Status200OK, page.Response.StatusCode);
        await SendAsync("GET", "/install");
        Assert.True(_nextCalled);
        await SendAsync("POST", "/install", SetupForm(field, token), cookie);
        Assert.True(_nextCalled);
        Assert.Equal(1, await _site.QueryDatabaseAsync(db => db.Users.CountAsync(Ct)));
    }

    [Fact]
    public async Task A_refused_install_shows_the_form_again_with_what_was_typed_except_the_password()
    {
        var (cookie, field, token) = await OpenInstallerAsync();
        var form = SetupForm(field, token);
        form["adminPassword"] = "weak";

        var (context, body) = await SendAsync("POST", "/install", form, cookie);

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.Contains("value=\"Ada Admin\"", body);
        Assert.Contains("value=\"Wand &amp; Hat\"", body);
        Assert.Contains("data-start=\"admin\"", body);
        Assert.DoesNotContain("value=\"weak\"", body);
        Assert.False(_site.Services.GetRequiredService<InstallState>().IsInstalled);
    }

    [Fact]
    public async Task A_site_another_server_installed_lets_requests_through()
    {
        // The flag appears in the database without this process having written it
        await _site.QueryDatabaseAsync(async db =>
        {
            db.GlobalDatas.Add(new ZauberCMS.Core.Data.Models.GlobalData
            {
                Alias = ZauberCMS.Core.Installer.Models.InstallFlag.Alias, Data = "{}"
            });
            return await db.SaveChangesAsync(Ct);
        });

        var (context, _) = await SendAsync("GET", "/install");

        Assert.False(_nextCalled);
        Assert.Equal(StatusCodes.Status303SeeOther, context.Response.StatusCode);
        Assert.Equal("/", context.Response.Headers.Location.ToString());
        await SendAsync("GET", "/");
        Assert.True(_nextCalled);
    }

    // A database that was configured after start-up: nothing has prepared it yet
    [Fact]
    public async Task The_first_request_prepares_a_database_that_start_up_did_not()
    {
        await using var site = await TestSite.CreateAsync(createUser: false);
        var state = site.Services.GetRequiredService<InstallState>();
        Assert.False(state.IsDatabaseInitialised);
        var middleware = new InstallerMiddleware(_ => Task.CompletedTask, state,
            site.Services.GetRequiredService<ILoggerFactory>());

        using var scope = site.CreateScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Request.Method = "GET";
        context.Request.Path = "/install";
        context.Response.Body = new MemoryStream();
        await middleware.InvokeAsync(context);

        Assert.True(state.IsDatabaseInitialised);
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
    }

    [Fact]
    public async Task A_configured_database_that_cannot_be_opened_is_reported_on_the_installer_page()
    {
        var contentRoot = TestSite.CreateContentRoot();
        // A file in a folder that does not exist: the connection cannot be opened
        var missing = Path.Combine(contentRoot, "no-such-folder", "site.db");
        await using var app = TestSite.BuildApp(TestSite.SqliteProvider, $"DataSource={missing}", contentRoot,
            validateContainer: false);
        var state = app.Services.GetRequiredService<InstallState>();
        var called = false;
        var middleware = new InstallerMiddleware(_ =>
        {
            called = true;
            return Task.CompletedTask;
        }, state, app.Services.GetRequiredService<ILoggerFactory>());

        async Task<(DefaultHttpContext Context, string Body)> GetAsync(string path)
        {
            using var scope = app.Services.CreateScope();
            var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
            context.Request.Method = "GET";
            context.Request.Path = path;
            context.Response.Body = new MemoryStream();
            await middleware.InvokeAsync(context);
            context.Response.Body.Position = 0;
            return (context, await new StreamReader(context.Response.Body).ReadToEndAsync(Ct));
        }

        var (page, _) = await GetAsync("/");
        var (installer, body) = await GetAsync("/install");

        Assert.False(called);
        Assert.Equal(StatusCodes.Status302Found, page.Response.StatusCode);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, installer.Response.StatusCode);
        Assert.Contains("The database cannot be used", body);
        Assert.False(state.IsDatabaseInitialised);
        Directory.Delete(contentRoot, recursive: true);
    }

    [Fact]
    public async Task Posts_to_the_installer_are_limited_per_address()
    {
        var form = new Dictionary<string, string> { ["step"] = "setup" };
        var statuses = new List<int>();
        for (var i = 0; i < 22; i++)
        {
            statuses.Add((await SendAsync("POST", "/install", form, address: "198.51.100.9")).Context.Response.StatusCode);
        }

        Assert.Equal(20, statuses.Count(s => s == StatusCodes.Status400BadRequest));
        Assert.Equal(2, statuses.Count(s => s == StatusCodes.Status429TooManyRequests));
        // Somebody else is not affected
        var (other, _) = await SendAsync("POST", "/install", form, address: "198.51.100.10");
        Assert.Equal(StatusCodes.Status400BadRequest, other.Response.StatusCode);
    }

    [Fact]
    public async Task The_database_step_of_a_site_that_has_a_database_is_not_run()
    {
        var (cookie, field, token) = await OpenInstallerAsync();

        var (context, _) = await SendAsync("POST", "/install", new Dictionary<string, string>
        {
            [field] = token,
            ["step"] = "database",
            ["provider"] = "Sqlite",
            ["sqliteFile"] = Path.Combine(Path.GetTempPath(), $"zauber-must-not-exist-{Guid.NewGuid():N}.db"),
            ["action"] = "save"
        }, cookie);

        Assert.Equal(StatusCodes.Status303SeeOther, context.Response.StatusCode);
        Assert.Equal("/install", context.Response.Headers.Location.ToString());
    }

    // Roadmap Phase 10h-3 (D95): the installer's text is ZauberCMS's text, in Zauber:AdminDefaultLanguage whatever
    // the browser asks for; a key the site has not translated stays English. This test assembly plays the site
    // (Localization/ZauberText/Installer.fr.resx), on a site that has no database yet.
    [Fact]
    public async Task D95_the_installer_is_in_the_admin_language_from_the_site_s_translation()
    {
        var contentRoot = TestSite.CreateContentRoot();
        try
        {
            await using var app = TestSite.BuildApp("", "", contentRoot, validateContainer: false,
                extraSettings: new Dictionary<string, string?> { ["Zauber:AdminDefaultLanguage"] = "fr" },
                additionalAssemblies: [typeof(InstallerMiddlewareTests).Assembly]);
            var middleware = new InstallerMiddleware(_ => Task.CompletedTask,
                app.Services.GetRequiredService<InstallState>(), app.Services.GetRequiredService<ILoggerFactory>());

            using var scope = app.Services.CreateScope();
            var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
            context.Request.Method = "GET";
            context.Request.Path = "/install";
            context.Request.Headers.AcceptLanguage = "en-US";
            context.Response.Body = new MemoryStream();
            await middleware.InvokeAsync(context);
            context.Response.Body.Position = 0;
            var body = await new StreamReader(context.Response.Body, Encoding.UTF8).ReadToEndAsync(Ct);

            Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
            Assert.Contains("<html lang=\"fr\">", body);
            Assert.Contains(">Tester la connexion</button>", body);
            // The script swaps the reveal button's accessible label from the page, so it is translated too
            Assert.Contains("aria-label=\"Afficher le mot de passe\"", body);
            Assert.Contains("data-show=\"Afficher le mot de passe\" data-hide=\"Masquer le mot de passe\"", body);
            Assert.Contains(">Set up the database</button>", body);
        }
        finally
        {
            Directory.Delete(contentRoot, recursive: true);
        }
    }

    // ZA-1400: password rules are checked on the Administrator step before Continue advances to the next step,
    // using the site's configured Identity PasswordOptions and localised messages (server validation stays backstop).
    [Fact]
    public async Task ZA1400_administrator_step_emits_password_rules_and_inline_error_slot()
    {
        var (context, body) = await SendAsync("GET", "/install");

        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Contains("id=\"admin-password-error\"", body);
        Assert.Contains("aria-describedby=\"admin-password-error admin-password-rules\"", body);
        Assert.Contains("data-pw-min=\"8\"", body);
        Assert.Contains("data-pw-digit=\"1\"", body);
        Assert.Contains("data-pw-lower=\"1\"", body);
        Assert.Contains("data-pw-upper=\"1\"", body);
        Assert.Contains("data-pw-upper-msg=\"Passwords must have at least one uppercase (&#x27;A&#x27;-&#x27;Z&#x27;).\"", body);
        Assert.DoesNotContain("data-pw-symbol=\"1\"", body);
        Assert.Contains("validatePassword", body);
    }

    [Fact]
    public async Task ZA1400_administrator_step_reflects_custom_identity_password_rules()
    {
        await using var site = await TestSite.CreateAsync(
            createUser: false,
            extraSettings: new Dictionary<string, string?>
            {
                ["Zauber:Identity:PasswordRequiredLength"] = "12",
                ["Zauber:Identity:PasswordRequireNonAlphanumeric"] = "true",
                ["Zauber:Identity:PasswordRequiredUniqueChars"] = "4"
            });
        site.Services.GetRequiredService<InstallState>().MarkDatabaseInitialised();
        var middleware = new InstallerMiddleware(_ => Task.CompletedTask,
            site.Services.GetRequiredService<InstallState>(), site.Services.GetRequiredService<ILoggerFactory>());
        using var scope = site.CreateScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Request.Method = "GET";
        context.Request.Path = "/install";
        context.Response.Body = new MemoryStream();
        await middleware.InvokeAsync(context);
        context.Response.Body.Position = 0;
        var body = await new StreamReader(context.Response.Body, Encoding.UTF8).ReadToEndAsync(Ct);

        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Contains("data-pw-min=\"12\"", body);
        Assert.Contains("data-pw-symbol=\"1\"", body);
        Assert.Contains("data-pw-unique=\"4\"", body);
        Assert.Contains("Passwords must be at least 12 characters.", body);
        Assert.Contains("Passwords must use at least 4 different characters.", body);
        // ZA-1483: visible rules hint under the Password label must also disclose RequiredUniqueChars > 1
        Assert.Contains("At least 4 different characters.", body);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("ZauberAdminTheme=standard-dark", "dark")]
    [InlineData("ZauberAdminTheme=material-dark", "dark")]
    [InlineData("ZauberAdminTheme=standard", "light")]
    [InlineData("ZauberAdminTheme=material", "light")]
    public async Task R85_installer_honours_admin_theme_cookie_and_falls_back_to_system_scheme(string? cookie, string? expectedAttr)
    {
        var (context, body) = await SendAsync("GET", "/install", cookie: cookie);

        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Contains("@media (prefers-color-scheme: dark)", body);
        if (expectedAttr == null)
        {
            Assert.Contains("<html lang=\"en-US\">", body);
        }
        else
        {
            Assert.Contains($"<html lang=\"en-US\" data-zauber-theme=\"{expectedAttr}\">", body);
        }
    }

    [Fact]
    public async Task R85_too_many_attempts_with_configured_database_keeps_setup_steps_todo()
    {
        var form = new Dictionary<string, string> { ["step"] = "setup" };
        for (var i = 0; i < 20; i++)
        {
            await SendAsync("POST", "/install", form, address: "198.51.100.77");
        }

        var (context, body) = await SendAsync("POST", "/install", form, address: "198.51.100.77");

        Assert.Equal(StatusCodes.Status429TooManyRequests, context.Response.StatusCode);
        Assert.Contains("Too many attempts", body);
        Assert.Contains("data-state=\"done\"", body);
        Assert.Contains("data-rail=\"admin\" data-state=\"todo\"", body);
        Assert.Contains("data-rail=\"review\" data-state=\"todo\"", body);
    }
}
