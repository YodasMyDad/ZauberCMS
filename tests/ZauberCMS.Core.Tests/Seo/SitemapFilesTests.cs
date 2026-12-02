using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Data.Parameters;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Tests.Infrastructure;

namespace ZauberCMS.Core.Tests.Seo;

/// <summary>
/// ZA-586 (Roadmap D451): a deleted or renamed sitemap's file stayed in the web root and kept being served with the
/// addresses it had. The generator records the files it wrote, per server and web root, and removes the ones no
/// sitemap names any more, on its next run and at once when the Sitemaps page changes the list (its
/// <c>RequestRun</c>); a file it did not write is never removed. ZA-602: a page restricted to members, or under one,
/// is left out. ZP-290 (D484): a change of the stored list is noticed from its <c>DateUpdated</c>, without
/// <c>RequestRun</c>.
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
        // Each on its own website root: a list has one sitemap a root, and a repeat is left out of every read (ZA-1216)
        var other = await _site.CreateContentAsync(type, "Other");
        // A list written by other code than the admin, whose slug never makes one
        await SaveSitemapsAsync(Sitemap("Outside", "../outside", home.Id, type.Id), Sitemap("Inside", "inside", other.Id, type.Id));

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
        var other = await _site.CreateContentAsync(type, "Other"); // a second website root (ZA-1216)
        await File.WriteAllTextAsync(WebRootFile("feed"), "<rss/>", Ct); // the site's own, a sitemap's name by chance
        await File.WriteAllTextAsync(WebRootFile("blog"), // written by the generator before it kept the record
            "<?xml version=\"1.0\" encoding=\"utf-8\"?><urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\" />", Ct);
        await SaveSitemapsAsync(Sitemap("Feed", "feed", home.Id, type.Id), Sitemap("Blog", "blog", other.Id, type.Id));

        var job = Generator();
        await job.StartAsync(Ct);
        try
        {
            await WaitUntilAsync(async () => await RecordAsync() == "[\"blog\"]" &&
                                             (await ReadUnlessBusyAsync(WebRootFile("blog"))).Contains("<loc>"));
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

    /// <summary>
    /// ZA-731: on Windows a file that is open cannot be replaced, and a run that found the sitemap open (a crawler
    /// downloading it, or the test above reading it) gave that sitemap up until the next run, six hours later. The
    /// move is now tried again for a few seconds. (On Linux the move never fails, so there this passes either way.)
    /// </summary>
    [Fact]
    public async Task ZA731_a_sitemap_file_open_for_a_download_is_written_over_once_it_is_closed()
    {
        var type = await _site.CreateContentTypeAsync("page");
        var home = await _site.CreateContentAsync(type, "Home");
        await File.WriteAllTextAsync(WebRootFile("blog"),
            "<?xml version=\"1.0\" encoding=\"utf-8\"?><urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\" />", Ct);
        await SaveSitemapsAsync(Sitemap("Blog", "blog", home.Id, type.Id));

        var job = Generator();
        try
        {
            // Held open the way the static file middleware reads a file it sends
            await using (new FileStream(WebRootFile("blog"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                await job.StartAsync(Ct);
                // Recorded just before the write, which then finds the file open
                await WaitUntilAsync(async () => await RecordAsync() == "[\"blog\"]");
                await Task.Delay(TimeSpan.FromSeconds(1), Ct);
            }

            await WaitUntilAsync(async () => (await ReadUnlessBusyAsync(WebRootFile("blog"))).Contains("<loc>"));
        }
        finally
        {
            await job.StopAsync(Ct);
        }
    }

    [Fact]
    public async Task ZA602_a_page_restricted_to_members_or_under_one_is_left_out_of_the_sitemap()
    {
        var type = await _site.CreateContentTypeAsync("page");
        var home = await _site.CreateContentAsync(type, "Home");
        var open = await _site.CreateContentAsync(type, "Open", home.Id);
        var members = await _site.CreateContentAsync(type, "Members", home.Id);
        var secret = await _site.CreateContentAsync(type, "Secret", members.Id);
        Guid roleId;
        using (var scope = _site.CreateScope())
        {
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<Role>>();
            Assert.True((await roleManager.CreateAsync(new Role { Name = "Members" })).Succeeded);
            roleId = (await roleManager.FindByNameAsync("Members"))!.Id;
            var set = await scope.ServiceProvider.GetRequiredService<IContentService>().SetContentRolesAsync(
                new SetContentRolesParameters { ContentId = members.Id, RoleIds = [roleId] }, Ct);
            Assert.True(set.Success, TestSite.Describe(set.Messages));
        }

        // Made after the restriction, so it has no roles of its own; its path still has the restricted ancestor
        var later = await _site.CreateContentAsync(type, "Later", members.Id);
        var laterRoles = await _site.QueryDatabaseAsync(db => db.ContentRoles.CountAsync(r => r.ContentId == later.Id, Ct));
        Assert.Equal(0, laterRoles);

        await SaveSitemapsAsync(Sitemap("Site", "site", home.Id, type.Id));
        var job = Generator();
        await job.StartAsync(Ct);
        try
        {
            await WaitUntilAsync(() => Task.FromResult(File.Exists(WebRootFile("site"))));
            var xml = await File.ReadAllTextAsync(WebRootFile("site"), Ct);
            Assert.Contains($"https://example.com/{open.Url}", xml, StringComparison.Ordinal);
            Assert.DoesNotContain($"/{members.Url}", xml, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain($"/{secret.Url}", xml, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain($"/{later.Url}", xml, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            await job.StopAsync(Ct);
        }
    }

    // ZA-960: the front end doesn't serve a page under an unpublished page, so the sitemap doesn't list it
    [Fact]
    public async Task ZA960_a_page_under_an_unpublished_page_is_left_out_of_the_sitemap()
    {
        var type = await _site.CreateContentTypeAsync("page");
        var home = await _site.CreateContentAsync(type, "Home");
        var open = await _site.CreateContentAsync(type, "Open", home.Id);
        var journal = await _site.CreateContentAsync(type, "Journal", home.Id);
        var essay = await _site.CreateContentAsync(type, "Essay", journal.Id);
        var note = await _site.CreateContentAsync(type, "Note", essay.Id);
        using (var scope = _site.CreateScope())
        {
            var unpublished = await scope.ServiceProvider.GetRequiredService<IContentPublishingService>()
                .UnpublishContentAsync(new UnpublishContentParameters { ContentId = journal.Id }, Ct);
            Assert.True(unpublished.Success, TestSite.Describe(unpublished.Messages));
        }

        await SaveSitemapsAsync(Sitemap("Site", "site", home.Id, type.Id));
        var job = Generator();
        await job.StartAsync(Ct);
        try
        {
            await WaitUntilAsync(() => Task.FromResult(File.Exists(WebRootFile("site"))));
            var xml = await File.ReadAllTextAsync(WebRootFile("site"), Ct);
            Assert.Contains($"https://example.com/{open.Url}<", xml, StringComparison.Ordinal);
            Assert.DoesNotContain($"/{journal.Url}<", xml, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain($"/{essay.Url}<", xml, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain($"/{note.Url}<", xml, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            await job.StopAsync(Ct);
        }
    }

    [Fact]
    public async Task ZP290_a_sitemap_saved_on_another_server_is_written_when_its_date_changes()
    {
        var type = await _site.CreateContentTypeAsync("page");
        var home = await _site.CreateContentAsync(type, "Home");
        await SaveSitemapsAsync(Sitemap("Blog", "blog", home.Id, type.Id));
        var job = Generator();
        job.GetType().GetProperty("ChangeCheckInterval", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!
            .SetValue(job, TimeSpan.FromMilliseconds(200));
        await job.StartAsync(Ct);
        try
        {
            await WaitUntilAsync(() => Task.FromResult(File.Exists(WebRootFile("blog"))));

            // No RequestRun: this is what another server's save looks like on this one
            await SaveSitemapsAsync(Sitemap("News", "news", home.Id, type.Id));
            await WaitUntilAsync(async () => File.Exists(WebRootFile("news")) && !File.Exists(WebRootFile("blog")) &&
                                             await RecordAsync() == "[\"news\"]");
        }
        finally
        {
            await job.StopAsync(Ct);
        }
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

    // A read that meets the generator moving the new file into place counts as not there yet
    private static async Task<string> ReadUnlessBusyAsync(string path)
    {
        try
        {
            return await File.ReadAllTextAsync(path, Ct);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return "";
        }
    }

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
