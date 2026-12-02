using Microsoft.AspNetCore.Builder;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Playwright;
using ZauberCMS.Components;
using ZauberCMS.Core;

[assembly: AssemblyFixture(typeof(ZauberCMS.Admin.E2E.Infrastructure.AdminSite))]

namespace ZauberCMS.Admin.E2E.Infrastructure;

/// <summary>
/// One running ZauberCMS site for the whole test run (an xUnit assembly fixture), and one headless Chromium.
/// <list type="bullet">
/// <item>The site is built as a site's <c>Program.cs</c> builds it (<c>AddZauberCms</c>, <c>AddZauberCms&lt;App&gt;</c>)
/// and served by Kestrel on a free local port, so the browser gets the real pipeline, static assets and circuits.</item>
/// <item>Its database is a new SQLite file in a temp folder, made by the real migrations at start-up; never
/// <c>ZauberCMS.Web/app.db</c> or a live database. Configuration comes only from the settings below.</item>
/// <item><see cref="SampleSite"/> installs it the way the installer does and fills it through the services.</item>
/// <item>Disposing stops the site and deletes the folder.</item>
/// </list>
/// </summary>
public sealed class AdminSite : IAsyncLifetime
{
    private WebApplication? _app;
    private IPlaywright? _playwright;
    private string? _signedInState;
    private readonly SemaphoreSlim _signInLock = new(1, 1);

    /// <summary>The temp folder: content root, web root (<c>wwwroot</c>), database (<c>site.db</c>) and log (<c>logs/</c>).</summary>
    public string Root { get; } = Path.Combine(Path.GetTempPath(), "zauber-e2e", Guid.NewGuid().ToString("N"));

    /// <summary>The site's address, such as <c>http://127.0.0.1:52345</c> (no trailing slash).</summary>
    public string BaseUrl { get; private set; } = "";

    public SampleSite Data { get; private set; } = null!;

    public IBrowser Browser { get; private set; } = null!;

    public IServiceProvider Services => _app?.Services ?? throw new InvalidOperationException("The site is not running.");

    public async ValueTask InitializeAsync()
    {
        Directory.CreateDirectory(Path.Combine(Root, "wwwroot"));
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            // Development, as a developer runs ZauberCMS.Web: static web assets from the build, the developer error page
            EnvironmentName = "Development",
            ContentRootPath = Root,
            WebRootPath = Path.Combine(Root, "wwwroot"),
            // The static web assets manifests the build wrote for this project (ZauberCMS.Admin.E2E.staticwebassets.*.json)
            ApplicationName = typeof(AdminSite).Assembly.GetName().Name
        });

        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(Settings(Root));
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.AddZauberCms();
        // The media service as it is, but a test can make one folder's items fail to load (R6.1, R6.6)
        builder.Services.AddScoped<ZauberCMS.Core.Media.Services.MediaService>();
        builder.Services.AddScoped<ZauberCMS.Core.Media.Interfaces.IMediaService>(sp =>
            new FailableMediaService(sp.GetRequiredService<ZauberCMS.Core.Media.Services.MediaService>()));

        _app = builder.Build();
        _app.AddZauberCms<App>();
        await _app.StartAsync(TestContext.Current.CancellationToken);
        BaseUrl = _app.Urls.First().TrimEnd('/');

        Data = await SampleSite.CreateAsync(_app.Services, TestContext.Current.CancellationToken);

        _playwright = await Playwright.CreateAsync();
        Browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
    }

    /// <summary>
    /// The site's configuration, all of it: a site with this database, the fake email provider, no background jobs
    /// (nothing changes under a test), a sign-in rate limit that a run of screenshots does not reach, and its log
    /// (warnings and up) in a file and in <see cref="SiteLog"/>.
    /// </summary>
    private static Dictionary<string, string?> Settings(string root) => new()
    {
        ["Zauber:DatabaseProvider"] = "Sqlite",
        ["Zauber:ConnectionString"] = $"DataSource={Path.Combine(root, "site.db")}",
        ["Zauber:AdminDefaultLanguage"] = "en-US",
        ["Zauber:UploadFolderName"] = "media",
        ["Zauber:NewUserStartingRole"] = "Member",
        ["Zauber:Plugins:StorageProvider"] = "ZauberCMS.Core.Providers.DiskStorageProvider",
        ["Zauber:Plugins:EmailProvider"] = typeof(FakeEmailProvider).FullName,
        ["Zauber:Jobs:DailyCleanup"] = "false",
        ["Zauber:Jobs:SitemapGenerator"] = "false",
        ["Zauber:Identity:LoginRateLimit:PermitLimit"] = "1000",
        ["Zauber:Identity:LoginRateLimit:WindowMinutes"] = "5",
        ["Serilog:Using:0"] = "Serilog.Sinks.File",
        ["Serilog:MinimumLevel:Default"] = "Warning",
        ["Serilog:WriteTo:0:Name"] = "File",
        ["Serilog:WriteTo:0:Args:path"] = Path.Combine(root, "logs", "log.txt"),
        // And in memory, for a test to fail on an error logged while it ran (SiteLog)
        ["Serilog:Using:1"] = typeof(SiteLog).Assembly.GetName().Name,
        ["Serilog:WriteTo:1:Name"] = nameof(SiteLogSinkExtensions.CaptureSiteLog)
    };

    /// <summary>
    /// A new browser context (its own cookies and storage) at <paramref name="width"/>×<paramref name="height"/>:
    /// every test makes its own and disposes it, never sharing one, so a cookie a test sets (the theme) cannot reach
    /// another test. Signed in as the administrator unless <paramref name="signedIn"/> is false, in the dark theme
    /// when <paramref name="dark"/>. Requests to other hosts (the user menu's Gravatar picture) get a blank image, so
    /// nothing leaves the machine.
    /// </summary>
    public async Task<IBrowserContext> NewContextAsync(int width = 1280, int height = 800, bool signedIn = true,
        bool dark = false)
    {
        var options = new BrowserNewContextOptions
        {
            BaseURL = BaseUrl,
            ViewportSize = new ViewportSize { Width = width, Height = height },
            DeviceScaleFactor = 1,
            Locale = "en-US",
            TimezoneId = "Europe/London",
            ColorScheme = dark ? ColorScheme.Dark : ColorScheme.Light,
            ReducedMotion = ReducedMotion.Reduce
        };
        if (signedIn)
        {
            options.StorageState = await SignedInStateAsync();
        }

        var context = await Browser.NewContextAsync(options);
        context.SetDefaultTimeout(20_000);
        await context.RouteAsync(url => !url.StartsWith(BaseUrl, StringComparison.Ordinal), route =>
            route.FulfillAsync(new RouteFulfillOptions { Status = 200, ContentType = "image/gif", BodyBytes = BlankGif }));
        if (dark)
        {
            await context.AddCookiesAsync([AdminThemes.DarkCookie(BaseUrl)]);
        }

        return context;
    }

    private static readonly byte[] BlankGif = Convert.FromBase64String("R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7");

    /// <summary>Signs in through the sign-in page and returns the browser's storage state (the auth cookie).</summary>
    public async Task<string> SignedInStateAsync()
    {
        await _signInLock.WaitAsync();
        try
        {
            if (_signedInState == null)
            {
                await using var context = await NewContextAsync(signedIn: false);
                var page = await context.NewPageAsync();
                await AdminPage.SignInAsync(page, SampleSite.AdminEmail, SampleSite.Password);
                _signedInState = await context.StorageStateAsync();
            }

            return _signedInState;
        }
        finally
        {
            _signInLock.Release();
        }
    }

    /// <summary>The end of the site's log (warnings and errors), for a failure message.</summary>
    public string LogTail(int lines = 40)
    {
        var folder = Path.Combine(Root, "logs");
        var file = Directory.Exists(folder) ? Directory.GetFiles(folder).OrderBy(f => f, StringComparer.Ordinal).LastOrDefault() : null;
        if (file == null)
        {
            return "(no log)";
        }

        using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream);
        var all = reader.ReadToEnd().Split('\n');
        return string.Join('\n', all.TakeLast(lines));
    }

    public async ValueTask DisposeAsync()
    {
        if (Browser != null)
        {
            await Browser.CloseAsync();
        }

        _playwright?.Dispose();
        if (_app != null)
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
        }

        SqliteConnection.ClearAllPools();
        _signInLock.Dispose();
        try
        {
            Directory.Delete(Root, recursive: true);
        }
        catch (IOException)
        {
            // A leftover temp folder is harmless; never fail the run over it
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
