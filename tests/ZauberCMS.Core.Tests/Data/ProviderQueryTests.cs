using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Parameters;
using ZauberCMS.Core.Seo.Interfaces;
using ZauberCMS.Core.Seo.Models;
using ZauberCMS.Core.Seo.Parameters;
using ZauberCMS.Core.Tests.Infrastructure;

namespace ZauberCMS.Core.Tests.Data;

/// <summary>
/// Queries whose SQL depends on the provider: raw SQL (ZA-007) and case-insensitive search (ZA-017).
/// Runs on SQLite here and on PostgreSQL in <see cref="ProviderQueryTestsOnPostgreSql"/>.
/// </summary>
public class ProviderQueryTests : IAsyncLifetime
{
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private TestSite _site = null!;

    public async ValueTask InitializeAsync() =>
        _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ZA189_the_redirect_middlewares_query_for_every_redirect_runs_on_the_provider()
    {
        await _site.QueryDatabaseAsync(async db =>
        {
            db.Redirects.AddRange(
                new SeoRedirect { FromUrl = "/a", ToUrl = "/b" },
                new SeoRedirect { FromUrl = "/c", ToUrl = "/d" },
                new SeoRedirect { FromUrl = "/e", ToUrl = "/f" });
            return await db.SaveChangesAsync(Ct);
        });

        using var scope = _site.CreateScope();
        // What RedirectMiddleware asks for: no cap (ZA-189)
        var all = await scope.ServiceProvider.GetRequiredService<ISeoService>().QueryRedirectsAsync(
            new QueryRedirectsParameters { Cached = false, Amount = int.MaxValue }, Ct);

        Assert.Equal(3, all.Count);
    }

    [Fact]
    public async Task ZA007_WherePathLike_finds_the_page_and_everything_below_it()
    {
        var pageType = await _site.CreateContentTypeAsync("page");
        var parent = await _site.CreateContentAsync(pageType, "Parent");
        var child = await _site.CreateContentAsync(pageType, "Child", parent.Id);
        var grandchild = await _site.CreateContentAsync(pageType, "Grandchild", child.Id);
        await _site.CreateContentAsync(pageType, "Elsewhere");

        var found = await _site.QueryDatabaseAsync(db =>
            db.Contents.WherePathLike(parent.Id).Select(c => c.Id).ToListAsync(Ct));

        Assert.Equal(new[] { parent.Id, child.Id, grandchild.Id }.Order(), found.Order());
    }

    [Fact]
    public async Task ZA007_WhereHasCompositionsUsing_finds_the_types_that_use_a_composition()
    {
        var composition = await _site.CreateContentTypeAsync("seo");
        var user = await _site.CreateContentTypeAsync("article");
        await _site.CreateContentTypeAsync("other");
        await _site.QueryDatabaseAsync(async db =>
        {
            var stored = await db.ContentTypes.SingleAsync(t => t.Id == user.Id, Ct);
            stored.CompositionIds = [composition.Id];
            return await db.SaveChangesAsync(Ct);
        });

        var found = await _site.QueryDatabaseAsync(db =>
            db.ContentTypes.WhereHasCompositionsUsing(composition.Id).Select(t => t.Id).ToListAsync(Ct));

        Assert.Equal([user.Id], found);
    }

    [Fact]
    public async Task ZA050_A_page_cannot_have_two_current_published_versions()
    {
        var pageType = await _site.CreateContentTypeAsync("page");
        var page = await _site.CreateContentAsync(pageType, "Home");
        Assert.Equal(1, await _site.QueryDatabaseAsync(db =>
            db.ContentVersions.CountAsync(v => v.ContentId == page.Id && v.IsCurrentPublished, Ct)));

        // The unique index existed on no provider: three unnamed ContentId indexes had collapsed into one
        await Assert.ThrowsAsync<DbUpdateException>(() => _site.QueryDatabaseAsync(db =>
        {
            db.ContentVersions.Add(new ContentVersion
            {
                ContentId = page.Id,
                VersionNumber = 99,
                Status = ContentVersionStatus.Published,
                IsCurrentPublished = true,
                DateCreated = DateTime.UtcNow
            });
            return db.SaveChangesAsync(Ct);
        }));
    }

    [Fact]
    public async Task ZA050_New_published_and_draft_versions_take_the_flags_over()
    {
        var pageType = await _site.CreateContentTypeAsync("page");
        var page = await _site.CreateContentAsync(pageType, "Home");

        using (var scope = _site.CreateScope())
        {
            var versioning = scope.ServiceProvider.GetRequiredService<IContentVersioningService>();
            foreach (var status in new[] { ContentVersionStatus.Published, ContentVersionStatus.Draft,
                         ContentVersionStatus.Published, ContentVersionStatus.Draft })
            {
                var result = await versioning.CreateVersionAsync(
                    new CreateContentVersionParameters { Content = page, Status = status }, Ct);
                Assert.True(result.Success, TestSite.Describe(result.Messages));
            }
        }

        var versions = await _site.QueryDatabaseAsync(db =>
            db.ContentVersions.Where(v => v.ContentId == page.Id).OrderBy(v => v.VersionNumber).ToListAsync(Ct));
        Assert.Equal(5, versions.Count);
        Assert.Equal(4, Assert.Single(versions, v => v.IsCurrentPublished).VersionNumber);
        Assert.Equal(5, Assert.Single(versions, v => v.IsLatestDraft).VersionNumber);
    }

    [Fact]
    public async Task ZA050_Upgrading_a_site_with_duplicate_published_flags_keeps_the_one_published_last()
    {
        var pageType = await _site.CreateContentTypeAsync("page");
        var page = await _site.CreateContentAsync(pageType, "Home");

        // Back to the schema before the index, where duplicates could be stored, and store one
        using (var scope = _site.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Core.Data.IZauberDbContext>();
            await db.Database.GetService<IMigrator>().MigrateAsync("AddUserDeletedFlag", Ct);
            var first = await db.ContentVersions.SingleAsync(v => v.ContentId == page.Id, Ct);
            // Version 2 was published, then version 1 restored (published again, later): 1 is live
            first.DatePublished = DateTime.UtcNow;
            db.ContentVersions.Add(new ContentVersion
            {
                ContentId = page.Id,
                VersionNumber = 2,
                Status = ContentVersionStatus.Published,
                IsCurrentPublished = true,
                DateCreated = DateTime.UtcNow.AddHours(-1),
                DatePublished = DateTime.UtcNow.AddHours(-1)
            });
            // And a version 3 that never had a publish date loses to both
            db.ContentVersions.Add(new ContentVersion
            {
                ContentId = page.Id,
                VersionNumber = 3,
                Status = ContentVersionStatus.Published,
                IsCurrentPublished = true,
                DateCreated = DateTime.UtcNow
            });
            await db.SaveChangesAsync(Ct);

            await db.Database.MigrateAsync(Ct);
        }

        var flagged = await _site.QueryDatabaseAsync(db => db.ContentVersions
            .Where(v => v.ContentId == page.Id && v.IsCurrentPublished).Select(v => v.VersionNumber).ToListAsync(Ct));
        Assert.Equal([1], flagged);
    }

    [Fact]
    public async Task ZA017_Search_ignores_case_also_when_the_server_runs_in_Turkish()
    {
        var pageType = await _site.CreateContentTypeAsync("Title page");
        await _site.CreateContentAsync(pageType, "Title page");
        await _site.CreateUserAsync("ILKER");

        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        try
        {
            // In Turkish "TITLE".ToLower() is "tıtle" (dotless ı), which matched nothing
            using var scope = _site.CreateScope();
            var contentService = scope.ServiceProvider.GetRequiredService<IContentService>();
            var membershipService = scope.ServiceProvider.GetRequiredService<IMembershipService>();

            var content = await contentService.QueryContentAsync(
                new QueryContentParameters { SearchTerm = "TITLE", Cached = false }, Ct);
            var types = await contentService.QueryContentTypesAsync(
                new QueryContentTypesParameters { SearchTerm = "TITLE" }, Ct);
            var users = await membershipService.QueryUsersAsync(
                new QueryUsersParameters { SearchTerm = "ILKER", Cached = false }, Ct);

            Assert.Single(content.Items);
            Assert.Single(types.Items);
            Assert.Single(users.Items);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Fact]
    public async Task R7_6_users_are_found_by_username_or_email_and_paged_in_one_order()
    {
        // A user found by an address that is not in their name, and one by their name (UI redesign R7.6, RV-42)
        string[] emails = ["owner@fenwick.test", "jonah@elsewhere.test", "amara@elsewhere.test", "tom@elsewhere.test"];
        using (var scope = _site.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<ZauberCMS.Core.Membership.Models.User>>();
            foreach (var (name, email) in new[] { ("Priya Shah", emails[0]), ("Jonah Reyes", emails[1]),
                         ("Amara Okafor", emails[2]), ("Tom Ellery", emails[3]) })
            {
                var created = await users.CreateAsync(new ZauberCMS.Core.Membership.Models.User { UserName = name, Email = email });
                Assert.True(created.Succeeded, string.Join("; ", created.Errors.Select(e => e.Description)));
            }
        }

        using var queryScope = _site.CreateScope();
        var membership = queryScope.ServiceProvider.GetRequiredService<IMembershipService>();
        var byEmail = await membership.QueryUsersAsync(new QueryUsersParameters { SearchTerm = "FENWICK", Cached = false }, Ct);
        var byName = await membership.QueryUsersAsync(new QueryUsersParameters { SearchTerm = " jonah ", Cached = false }, Ct);
        Assert.Equal(["Priya Shah"], byEmail.Items.Select(u => u.UserName));
        Assert.Equal(["Jonah Reyes"], byName.Items.Select(u => u.UserName));

        // The four saved again in the reverse of the order the database gives their ids, so that the rows as stored are
        // not in id order (ZA-1214: compared as sets, the pages passed without the order by id they cover)
        var made = await _site.QueryDatabaseAsync(db => db.Users
            .Where(u => emails.Contains(u.Email!))
            .OrderBy(u => u.Id)
            .Select(u => new { u.Id, u.UserName, u.Email })
            .ToListAsync(Ct));
        Assert.Equal(4, made.Count);
        await _site.QueryDatabaseAsync(db => db.Users.Where(u => emails.Contains(u.Email!)).ExecuteDeleteAsync(Ct));
        using (var scope = _site.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<ZauberCMS.Core.Membership.Models.User>>();
            foreach (var user in Enumerable.Reverse(made))
            {
                var created = await users.CreateAsync(new ZauberCMS.Core.Membership.Models.User { Id = user.Id, UserName = user.UserName, Email = user.Email });
                Assert.True(created.Succeeded, string.Join("; ", created.Errors.Select(e => e.Description)));
            }
        }

        // Saved in the same instant: the pages hold every user once, in the order of their ids (the order by id after
        // the date), one page as the next
        var when = new DateTime(2026, 11, 2, 9, 12, 0, DateTimeKind.Utc);
        await _site.QueryDatabaseAsync(db => db.Users.ExecuteUpdateAsync(s => s.SetProperty(u => u.DateUpdated, when), Ct));
        var byId = await _site.QueryDatabaseAsync(db => db.Users.Where(u => !u.Deleted).OrderBy(u => u.Id).Select(u => u.Id).ToListAsync(Ct));
        var all = await membership.QueryUsersAsync(new QueryUsersParameters { AmountPerPage = 100, Cached = false }, Ct);
        var paged = new List<Guid>();
        for (var page = 1; page <= all.TotalItems; page++)
        {
            paged.AddRange((await membership.QueryUsersAsync(new QueryUsersParameters
            {
                PageIndex = page, AmountPerPage = 1, OrderBy = GetUsersOrderBy.DateUpdatedDescending, Cached = false
            }, Ct)).Items.Select(u => u.Id));
        }

        Assert.True(all.TotalItems >= 4);
        Assert.Equal(byId, all.Items.Select(u => u.Id));
        Assert.Equal(byId, paged);

        // A site's own query (QueryUsersParameters.Query) with no roles included: the default query's include, split,
        // makes EF order by the id after the date anyway, so only here does the service's own order by id decide
        using var ownScope = _site.CreateScope();
        var own = ownScope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        var ownPaged = new List<Guid>();
        for (var page = 1; page <= all.TotalItems; page++)
        {
            ownPaged.AddRange((await membership.QueryUsersAsync(new QueryUsersParameters
            {
                Query = () => own.Users.AsNoTracking().Where(u => !u.Deleted),
                PageIndex = page, AmountPerPage = 1, OrderBy = GetUsersOrderBy.DateUpdatedDescending, Cached = false
            }, Ct)).Items.Select(u => u.Id));
        }

        Assert.Equal(byId, ownPaged);
    }
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class ProviderQueryTestsOnPostgreSql : ProviderQueryTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class ProviderQueryTestsOnSqlServer : ProviderQueryTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
