using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Tests.Infrastructure;
using static ZauberCMS.Core.Tests.Infrastructure.ContentBuilder;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// ZA-960 (RV-265): a page is served only when every page above it is published and not in the recycle bin, as
/// Umbraco's published cache returns no document whose ancestor path isn't published
/// (<c>DocumentCacheService.GetContentCacheNodeFromRepo</c>, <c>PublishStatusService.HasPublishedAncestorPath</c>).
/// Unpublishing a page leaves the pages under it published, so republishing it brings them back. The URL lookup, an
/// internal redirect's target, a content finder's page and the content picker helpers follow it; the preview shows
/// drafts and does not. Runs on SQLite here and on PostgreSQL and SQL Server in the classes at the end.
/// </summary>
public class LivePathTests : IAsyncLifetime
{
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestSite _site = null!;
    private ContentBuilder _build = null!;
    private ContentType _pageType = null!;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);
        _build = new ContentBuilder(_site);
        _pageType = await _build.TypeAsync("page", properties: [TextBox("picked")]);
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task ZA960_a_child_of_an_unpublished_page_is_not_served_until_the_parent_is_published_again()
    {
        var journal = await _site.CreateContentAsync(_pageType, "Journal");
        var essay = await _site.CreateContentAsync(_pageType, "Essay", journal.Id);
        Assert.Equal(essay.Id, (await GetEntryAsync(essay.Url!)).Content?.Id);

        await UnpublishOkAsync(journal.Id);

        Assert.Null((await GetEntryAsync(journal.Url!)).Content);
        Assert.Null((await GetEntryAsync(essay.Url!)).Content);
        // It keeps its own published state, as Umbraco's pages under an unpublished one do
        Assert.True((await _build.LoadAsync(essay.Id)).Published);

        await _site.PublishSavedAsync(journal.Id);

        Assert.Equal(essay.Id, (await GetEntryAsync(essay.Url!)).Content?.Id);
    }

    [Fact]
    public async Task ZA960_a_grandchild_is_not_served_while_a_page_above_it_is_unpublished()
    {
        var journal = await _site.CreateContentAsync(_pageType, "Journal");
        var issue = await _site.CreateContentAsync(_pageType, "Issue", journal.Id);
        var essay = await _site.CreateContentAsync(_pageType, "Essay", issue.Id);

        await UnpublishOkAsync(journal.Id);

        Assert.Null((await GetEntryAsync(issue.Url!)).Content);
        Assert.Null((await GetEntryAsync(essay.Url!)).Content);

        await _site.PublishSavedAsync(journal.Id);
        await UnpublishOkAsync(issue.Id);

        // The parent in between counts as much as the top page
        Assert.Equal(journal.Id, (await GetEntryAsync(journal.Url!)).Content?.Id);
        Assert.Null((await GetEntryAsync(essay.Url!)).Content);
    }

    [Fact]
    public async Task ZA960_a_cached_entry_is_cleared_by_the_parent_s_unpublish()
    {
        var journal = await _site.CreateContentAsync(_pageType, "Journal");
        var essay = await _site.CreateContentAsync(_pageType, "Essay", journal.Id);
        Assert.Equal("Essay", (await GetEntryAsync(essay.Url!)).Content?.Name);

        // The entry is cached: a change the cache isn't told about doesn't show
        await SetAsync(essay.Id, c => c.Name = "Essay, renamed in the database");
        Assert.Equal("Essay", (await GetEntryAsync(essay.Url!)).Content?.Name);

        await UnpublishOkAsync(journal.Id);

        Assert.Null((await GetEntryAsync(essay.Url!)).Content);
    }

    [Fact]
    public async Task ZA960_a_page_under_one_in_the_recycle_bin_is_not_served()
    {
        // Only a row whose parent alone is binned: the bin's recycle takes the pages under it too
        var journal = await _site.CreateContentAsync(_pageType, "Journal");
        var essay = await _site.CreateContentAsync(_pageType, "Essay", journal.Id);
        await SetAsync(journal.Id, c => c.Deleted = true);

        Assert.Null((await GetEntryAsync(essay.Url!)).Content);
    }

    [Fact]
    public async Task ZA960_an_internal_redirect_to_a_page_under_an_unpublished_page_is_not_followed()
    {
        var journal = await _site.CreateContentAsync(_pageType, "Journal");
        var essay = await _site.CreateContentAsync(_pageType, "Essay", journal.Id);
        var latest = await _site.CreateContentAsync(_pageType, "Latest");
        await SetAsync(latest.Id, c => c.InternalRedirectId = essay.Id);
        Assert.Equal(essay.Id, (await GetEntryAsync(latest.Url!)).Content?.Id);

        await UnpublishOkAsync(journal.Id);

        Assert.Null((await GetEntryAsync(latest.Url!)).Content);
        Assert.Equal(latest.Id, (await GetEntryAsync(latest.Url!, ignoreInternalRedirect: true)).Content?.Id);
    }

    [Fact]
    public async Task ZA960_a_content_finder_s_page_under_an_unpublished_page_is_not_served()
    {
        var journal = await _site.CreateContentAsync(_pageType, "Journal");
        var essay = await _site.CreateContentAsync(_pageType, "Essay", journal.Id);
        using var script = ContentFinderScript.Start();
        script.First = _ => new ContentFinderSearch(essay.Id);
        Assert.Equal(essay.Id, (await GetEntryAsync("essays/by-code/e1")).Content?.Id);

        await UnpublishOkAsync(journal.Id);
        var entry = await GetEntryAsync("essays/by-code/e1");

        Assert.Null(entry.Content);
        Assert.Equal(2, script.Contexts.Count);
    }

    [Fact]
    public async Task ZA960_an_address_two_pages_have_is_served_by_the_one_on_a_live_path()
    {
        var journal = await _site.CreateContentAsync(_pageType, "Journal");
        var hidden = await _site.CreateContentAsync(_pageType, "Essay", journal.Id);
        var shown = await _site.CreateContentAsync(_pageType, "Essay elsewhere");
        // Two pages with one URL, the one under the unpublished page first in tree order
        await SetAsync(hidden.Id, c => c.SortOrder = 0);
        await SetAsync(shown.Id, c => { c.Url = hidden.Url; c.SortOrder = 5; });
        await UnpublishOkAsync(journal.Id);

        Assert.Equal(shown.Id, (await GetEntryAsync(hidden.Url!)).Content?.Id);
    }

    [Fact]
    public async Task ZA960_the_preview_still_shows_a_page_under_an_unpublished_page()
    {
        var journal = await _site.CreateContentAsync(_pageType, "Journal");
        var essay = await _site.CreateContentAsync(_pageType, "Essay", journal.Id);
        await UnpublishOkAsync(journal.Id);

        var preview = await _build.WithContentService(s => s.GetContentPreviewAsync(
            new GetContentPreviewParameters { ContentId = essay.Id }, Ct));

        Assert.Equal(essay.Id, preview.Content?.Id);
    }

    [Fact]
    public async Task ZA960_the_content_picker_helpers_leave_out_a_page_under_an_unpublished_page()
    {
        var journal = await _site.CreateContentAsync(_pageType, "Journal");
        var essay = await _site.CreateContentAsync(_pageType, "Essay", journal.Id);
        var about = await _site.CreateContentAsync(_pageType, "About");
        var holder = await _build.NewAsync(_pageType, "Holder", ("picked", Ids(essay, journal, about)));

        Assert.Equal([essay.Id, journal.Id, about.Id], (await PickedAsync(holder)).Select(c => c.Id));

        await UnpublishOkAsync(journal.Id);

        // The unpublished page itself was left out before; the page under it is now too
        Assert.Equal([about.Id], (await PickedAsync(holder)).Select(c => c.Id));
    }

    private async Task<List<ContentItem>> PickedAsync(ContentItem holder)
    {
        using var scope = _site.CreateScope();
        return await holder.GetContentItems("picked", scope.ServiceProvider.GetRequiredService<IContentService>());
    }

    private async Task UnpublishOkAsync(Guid id)
    {
        using var scope = _site.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<IContentPublishingService>()
            .UnpublishContentAsync(new UnpublishContentParameters { ContentId = id }, Ct);
        Assert.True(result.Success, TestSite.Describe(result.Messages));
    }

    /// <summary>Changes the stored row directly, as other code might, without telling the cache.</summary>
    private async Task SetAsync(Guid id, Action<ContentItem> change)
    {
        using var scope = _site.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
        var row = await db.Contents.SingleAsync(c => c.Id == id, Ct);
        change(row);
        await db.SaveChangesAsync(Ct);
    }

    private async Task<EntryModel> GetEntryAsync(string path, bool ignoreInternalRedirect = false)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IContentService>().GetContentFromRequestAsync(
            new GetContentFromRequestParameters
            {
                Slug = path, Url = $"http://localhost/{path}", IgnoreInternalRedirect = ignoreInternalRedirect
            }, Ct);
    }
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class LivePathTestsOnPostgreSql : LivePathTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class LivePathTestsOnSqlServer : LivePathTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
