using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Data.Parameters;
using ZauberCMS.Core.Tests.Infrastructure;

namespace ZauberCMS.Core.Tests.Seo;

/// <summary>
/// ZA-586 (Roadmap D451): a deleted or renamed sitemap's file stayed in the web root and kept being served with the
/// addresses it had. The generator records the files it wrote, per server and web root, and removes the ones no
/// sitemap names any more, on its next run and at once when the Sitemaps page changes the list (its
/// <c>RequestRun</c>); a file it did not write is never removed.
/// </summary>
public class SitemapFilesTests : IAsyncLifetime
{
    /// <summary>Overridden by the PostgreSQL and SQL Server copies of this class at the end of the file.</summary>
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private const string SitemapGenerator = "ZauberCMS.Components.Seo.Startup.SitemapGeneratorService";
    private const string SitemapsAlias = "SeoSitemap";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestSite _site = null!;
    private string _webRoot = null!;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);
        _webRoot = _site.Services.GetRequiredService<IWebHostEnvironment>().WebRootPath;
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task ZA586_a_renamed_or_deleted_sitemap_s_file_is_removed_and_a_file_it_did_not_write_stays()
    {
        var type = await _site.CreateContentTypeAsync("page");
        var home = await _site.CreateContentAsync(type, "Home");
        await File.WriteAllTextAsync(WebRootFile("own"), "<own/>", Ct); // the site's own file
        await File.WriteAllTextAsync(WebRootFile("legacy"), "<urlset/>", Ct); // written before the record was kept
        await SaveSitemapsAsync(Sitemap("Blog", "blog", home.Id, type.Id));

        var job = Generator();
        await job.StartAsync(Ct);
        try
        {
            // The run at start-up writes it and records it
            await WaitUntilAsync(async () => File.Exists(WebRootFile("blog")) && await RecordAsync() == "[\"blog\"]");
            Assert.Contains("<loc>https://example.com</loc>", await File.ReadAllTextAsync(WebRootFile("blog"), Ct));

            // Renamed: the new file is written and the old one removed, at once when asked
            await SaveSitemapsAsync(Sitemap("News", "news", home.Id, type.Id));
            RequestRun(job);
            await WaitUntilAsync(async () => File.Exists(WebRootFile("news")) && !File.Exists(WebRootFile("blog")) &&
                                             await RecordAsync() == "[\"news\"]");

            // Deleted
            await SaveSitemapsAsync();
            RequestRun(job);
            await WaitUntilAsync(async () => !File.Exists(WebRootFile("news")) && await RecordAsync() == "[]");
        }
        finally
        {
            await job.StopAsync(Ct);
        }

        // Only files it wrote went
        Assert.Equal("<own/>", await File.ReadAllTextAsync(WebRootFile("own"), Ct));
        Assert.True(File.Exists(WebRootFile("legacy")));
    }

    [Fact]
    public async Task ZA586_the_next_run_removes_a_file_whose_sitemap_was_deleted_while_the_site_was_stopped()
    {
        var type = await _site.CreateContentTypeAsync("page");
        var home = await _site.CreateContentAsync(type, "Home");
        await SaveSitemapsAsync(Sitemap("Blog", "blog", home.Id, type.Id));
        var job = Generator();
        await job.StartAsync(Ct);
        try
        {
            await WaitUntilAsync(async () => await RecordAsync() == "[\"blog\"]");
        }
        finally
        {
            await job.StopAsync(Ct);
        }

        // Deleted by another server, or while this one was down: its next run (here, the one at the next start) cleans up
        await SaveSitemapsAsync();
        await job.StartAsync(Ct);
        try
        {
            await WaitUntilAsync(async () => !File.Exists(WebRootFile("blog")) && await RecordAsync() == "[]");
        }
        finally
        {
            await job.StopAsync(Ct);
        }
    }

    [Fact]
    public async Task ZA586_a_file_name_that_is_not_a_plain_name_is_neither_written_nor_recorded()
    {
        var type = await _site.CreateContentTypeAsync("page");
        var home = await _site.CreateContentAsync(type, "Home");
        // A list written by other code than the admin, whose slug never makes one
        await SaveSitemapsAsync(Sitemap("Outside", "../outside", home.Id, type.Id), Sitemap("Inside", "inside", home.Id, type.Id));

        var job = Generator();
        await job.StartAsync(Ct);
        try
        {
            await WaitUntilAsync(async () => await RecordAsync() == "[\"inside\"]");
        }
        finally
        {
            await job.StopAsync(Ct);
        }

        Assert.False(File.Exists(Path.Combine(Path.GetDirectoryName(_webRoot)!, "outside.xml")));
    }

    [Fact]
    public async Task ZA586_a_file_of_the_site_s_own_is_never_written_over_and_a_sitemap_from_before_the_record_is_taken_on()
    {
        var type = await _site.CreateContentTypeAsync("page");
        var home = await _site.CreateContentAsync(type, "Home");
        await File.WriteAllTextAsync(WebRootFile("feed"), "<rss/>", Ct); // the site's own, a sitemap's name by chance
        await File.WriteAllTextAsync(WebRootFile("blog"), // written by the generator before it kept the record
            "<?xml version=\"1.0\" encoding=\"utf-8\"?><urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\" />", Ct);
        await SaveSitemapsAsync(Sitemap("Feed", "feed", home.Id, type.Id), Sitemap("Blog", "blog", home.Id, type.Id));

        var job = Generator();
        await job.StartAsync(Ct);
        try
        {
            await WaitUntilAsync(async () => await RecordAsync() == "[\"blog\"]" &&
                                             (await File.ReadAllTextAsync(WebRootFile("blog"), Ct)).Contains("<loc>"));
            Assert.Equal("<rss/>", await File.ReadAllTextAsync(WebRootFile("feed"), Ct));

            // Deleting the sitemaps removes the one it took on and keeps the site's own
            await SaveSitemapsAsync();
            RequestRun(job);
            await WaitUntilAsync(async () => !File.Exists(WebRootFile("blog")) && await RecordAsync() == "[]");
        }
        finally
        {
            await job.StopAsync(Ct);
        }

        Assert.Equal("<rss/>", await File.ReadAllTextAsync(WebRootFile("feed"), Ct));
    }

    [Fact]
    public async Task ZA586_a_stored_list_that_cannot_be_read_removes_nothing()
    {
        var type = await _site.CreateContentTypeAsync("page");
        var home = await _site.CreateContentAsync(type, "Home");
        await SaveSitemapsAsync(Sitemap("Blog", "blog", home.Id, type.Id));
        var job = Generator();
        await job.StartAsync(Ct);
        try
        {
            await WaitUntilAsync(async () => await RecordAsync() == "[\"blog\"]");

            // Not taken for an empty list: every file it wrote would go
            using (var scope = _site.CreateScope())
            {
                var saved = await scope.ServiceProvider.GetRequiredService<IDataService>().SaveGlobalDataAsync(
                    new SaveGlobalDataParameters { Alias = SitemapsAlias, Data = "{ not a list" }, Ct);
                Assert.True(saved.Success, TestSite.Describe(saved.Messages));
            }

            RequestRun(job);
            // A run that removed it would do so within the wait; a run that did nothing leaves the record as it is
            await Task.Delay(1500, Ct);
            Assert.True(File.Exists(WebRootFile("blog")));
            Assert.Equal("[\"blog\"]", await RecordAsync());
        }
        finally
        {
            await job.StopAsync(Ct);
        }
    }

    private string WebRootFile(string name) => Path.Combine(_webRoot, name + ".xml");

    private static object Sitemap(string name, string fileName, Guid rootId, Guid contentTypeId) => new
    {
        Name = name, Domain = "https://example.com", FileName = fileName, RootContentId = rootId,
        ContentTypeIds = new[] { contentTypeId }
    };

    private async Task SaveSitemapsAsync(params object[] sitemaps)
    {
        using var scope = _site.CreateScope();
        var saved = await scope.ServiceProvider.GetRequiredService<IDataService>().SaveGlobalDataAsync(
            new SaveGlobalDataParameters { Alias = SitemapsAlias, Data = JsonSerializer.Serialize(sitemaps) }, Ct);
        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
    }

    // This server's record of the files it wrote (one server here)
    private Task<string?> RecordAsync() => _site.QueryDatabaseAsync(db => db.GlobalDatas.AsNoTracking()
        .Where(g => g.Alias != null && g.Alias.StartsWith("SeoSitemapFiles:"))
        .Select(g => g.Data)
        .SingleOrDefaultAsync(Ct));

    private BackgroundService Generator() => Assert.IsAssignableFrom<BackgroundService>(
        _site.Services.GetServices<IHostedService>().Single(s => s.GetType().FullName == SitemapGenerator));

    // What the Sitemaps page calls after a change (internal to ZauberCMS.Components)
    private static void RequestRun(BackgroundService job) =>
        job.GetType().GetMethod("RequestRun", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(job, null);

    private static async Task WaitUntilAsync(Func<Task<bool>> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (!await condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "The sitemap generator did not get there within 30 seconds");
            await Task.Delay(50, Ct);
        }
    }
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class SitemapFilesTestsOnPostgreSql : SitemapFilesTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class SitemapFilesTestsOnSqlServer : SitemapFilesTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
