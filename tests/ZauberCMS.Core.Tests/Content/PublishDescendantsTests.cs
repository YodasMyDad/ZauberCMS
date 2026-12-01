using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;
using static ZauberCMS.Core.Tests.Infrastructure.ContentBuilder;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// Roadmap R3.13 (SB2, RV-143–RV-145): publishing a page with the pages under it publishes their saved versions
/// top-down, as Umbraco's <c>ContentService.PublishBranch</c> does: drafts and the pages under them are left as they
/// are unless included, nothing is published when the top page can't be, and each page that fails validation or a
/// save hook is given with its reason. Runs on SQLite here and on PostgreSQL and SQL Server in the classes at the end.
/// </summary>
public class PublishDescendantsTests : IAsyncLifetime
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
        _pageType = await _build.TypeAsync("page", properties: [TextBox("heading"), TextBox("summary")]);
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task Publishes_the_saved_versions_of_the_page_and_the_pages_under_it()
    {
        var journal = await PageAsync("Journal", published: true);
        var first = await PageAsync("First", published: true, journal.Id);
        var second = await PageAsync("Second", published: true, journal.Id);
        var nested = await PageAsync("Nested", published: true, first.Id);
        await SaveDraftAsync(journal.Id, "journal draft");
        await SaveDraftAsync(first.Id, "first draft");
        await SaveDraftAsync(nested.Id, "nested draft");

        var result = await PublishAsync(journal.Id);

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        var summary = result.Entity!;
        Assert.Equal(4, summary.Total);
        Assert.Equal(["Journal", "First", "Nested"], summary.Published.Select(p => p.Name));
        Assert.Equal(["Second"], summary.AlreadyPublished.Select(p => p.Name));
        Assert.Empty(summary.NotPublished);
        Assert.Empty(summary.Skipped);
        foreach (var (id, heading) in new[]
                 {
                     (journal.Id, "journal draft"), (first.Id, "first draft"), (nested.Id, "nested draft"),
                     (second.Id, "Second")
                 })
        {
            var live = await _build.LoadAsync(id);
            Assert.True(live.Published);
            Assert.Null(live.UnpublishedContentId);
            Assert.Equal(heading, live.GetValue<string>("heading"));
        }
    }

    [Fact]
    public async Task Drafts_and_their_pages_are_skipped_unless_included()
    {
        var journal = await PageAsync("Journal", published: true);
        var notes = await PageAsync("Notes", published: false, journal.Id);
        var shortlist = await PageAsync("Shortlist", published: false, notes.Id);
        var retrofit = await PageAsync("Retrofit", published: true, journal.Id);
        await SaveDraftAsync(retrofit.Id, "retrofit draft");

        var result = await PublishAsync(journal.Id);

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        Assert.Equal(["Notes", "Shortlist"], result.Entity!.Skipped.Select(p => p.Name));
        Assert.Equal(["Retrofit"], result.Entity.Published.Select(p => p.Name));
        Assert.Equal(["Journal"], result.Entity.AlreadyPublished.Select(p => p.Name));
        Assert.False((await _build.LoadAsync(notes.Id)).Published);
        Assert.False((await _build.LoadAsync(shortlist.Id)).Published);
        Assert.Equal("retrofit draft", (await _build.LoadAsync(retrofit.Id)).GetValue<string>("heading"));

        var included = await PublishAsync(journal.Id, includeUnpublished: true);

        Assert.True(included.Success, TestSite.Describe(included.Messages));
        Assert.Equal(["Notes", "Shortlist"], included.Entity!.Published.Select(p => p.Name));
        Assert.Empty(included.Entity.Skipped);
        Assert.True((await _build.LoadAsync(notes.Id)).Published);
        Assert.True((await _build.LoadAsync(shortlist.Id)).Published);
    }

    [Fact]
    public async Task Unpublished_parent_publishes_nothing()
    {
        var notes = await PageAsync("Notes from the Stirling Prize shortlist", published: false);
        var shortlist = await PageAsync("Shortlist", published: false, notes.Id);
        var ranked = await PageAsync("Ranked", published: false, shortlist.Id);

        var result = await PublishAsync(shortlist.Id, includeUnpublished: true);

        Assert.False(result.Success);
        var message = "Shortlist can't be published because its parent page, Notes from the Stirling Prize shortlist, " +
                      "isn't published. Publish that page first.";
        Assert.Equal(message, Assert.Single(result.Messages).Message);
        var refused = Assert.Single(result.Entity!.NotPublished);
        Assert.Equal(shortlist.Id, refused.ContentId);
        Assert.Equal(message, refused.Reason);
        Assert.Empty(result.Entity.Published);
        Assert.False((await _build.LoadAsync(shortlist.Id)).Published);
        Assert.False((await _build.LoadAsync(ranked.Id)).Published);
    }

    [Fact]
    public async Task The_top_page_is_published_even_when_it_is_a_draft()
    {
        var journal = await PageAsync("Journal", published: false);
        var post = await PageAsync("Post", published: false, journal.Id);

        var result = await PublishAsync(journal.Id);

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        Assert.Equal(["Journal"], result.Entity!.Published.Select(p => p.Name));
        Assert.Equal(["Post"], result.Entity.Skipped.Select(p => p.Name));
        Assert.True((await _build.LoadAsync(journal.Id)).Published);
        Assert.False((await _build.LoadAsync(post.Id)).Published);
    }

    [Fact]
    public async Task A_page_that_fails_validation_is_not_published_and_neither_are_the_pages_under_it()
    {
        await RequireSummaryAsync();
        var journal = await PageAsync("Journal", published: true, summary: "Studio notes");
        var planning = await PageAsync("Planning", published: false, journal.Id, summary: string.Empty);
        var interview = await PageAsync("Interview", published: false, planning.Id, summary: "Judges");
        var live = await PageAsync("Live", published: true, journal.Id, summary: "Live page");
        await SaveDraftAsync(live.Id, "live draft", summary: string.Empty);
        var under = await PageAsync("Under live", published: true, live.Id, summary: "Below");
        await SaveDraftAsync(under.Id, "under draft");

        var result = await PublishAsync(journal.Id, includeUnpublished: true);

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        var notPublished = result.Entity!.NotPublished.ToDictionary(p => p.Name!, p => p.Reason);
        Assert.Equal(["Planning", "Interview", "Live", "Under live"], result.Entity.NotPublished.Select(p => p.Name));
        Assert.Contains("summary", notPublished["Planning"], StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Its parent page isn't published", notPublished["Interview"]);
        Assert.Contains("summary", notPublished["Live"], StringComparison.OrdinalIgnoreCase);
        // Under a live page whose changes failed, as Umbraco leaves that branch
        Assert.Equal("A page above it couldn't be published", notPublished["Under live"]);
        Assert.False((await _build.LoadAsync(planning.Id)).Published);
        Assert.False((await _build.LoadAsync(interview.Id)).Published);
        Assert.Equal("Live", (await _build.LoadAsync(live.Id)).GetValue<string>("heading"));
        Assert.Equal("Under live", (await _build.LoadAsync(under.Id)).GetValue<string>("heading"));
    }

    [Fact]
    public async Task A_save_hook_veto_is_the_page_s_reason()
    {
        var journal = await PageAsync("Journal", published: true);
        var vetoed = await PageAsync("Vetoed", published: false, journal.Id);
        var other = await PageAsync("Other", published: false, journal.Id);

        HandlerResult<PublishWithDescendantsResult> result;
        using (var recorder = SaveHookRecorder.Start())
        {
            recorder.Veto = (row, _) => row is ContentItem content && content.Id == vetoed.Id;
            result = await PublishAsync(journal.Id, includeUnpublished: true);
        }

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        var refused = Assert.Single(result.Entity!.NotPublished);
        Assert.Equal(vetoed.Id, refused.ContentId);
        Assert.Equal("Save was purposely abandoned", refused.Reason);
        Assert.Equal(["Other"], result.Entity.Published.Select(p => p.Name));
        Assert.False((await _build.LoadAsync(vetoed.Id)).Published);
    }

    [Fact]
    public async Task The_top_page_failing_publishes_nothing()
    {
        await RequireSummaryAsync();
        var journal = await PageAsync("Journal", published: false, summary: string.Empty);
        var post = await PageAsync("Post", published: false, journal.Id, summary: "Post");

        var result = await PublishAsync(journal.Id, includeUnpublished: true);

        Assert.False(result.Success);
        Assert.Contains("summary", Assert.Single(result.Messages).Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal([journal.Id], result.Entity!.NotPublished.Select(p => p.ContentId));
        Assert.Empty(result.Entity.Published);
        Assert.False((await _build.LoadAsync(post.Id)).Published);
    }

    [Fact]
    public async Task Recycled_pages_are_never_published()
    {
        var journal = await PageAsync("Journal", published: true);
        var binned = await PageAsync("Binned", published: false, journal.Id);
        var binnedChild = await PageAsync("Binned child", published: false, binned.Id);
        var deleted = await _build.WithContentService(s => s.DeleteContentAsync(
            new DeleteContentParameters { ContentId = binned.Id, MoveToRecycleBin = true }, Ct));
        Assert.True(deleted.Success, TestSite.Describe(deleted.Messages));

        var result = await PublishAsync(journal.Id, includeUnpublished: true);

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        Assert.Equal(1, result.Entity!.Total);
        Assert.False((await _build.LoadAsync(binned.Id)).Published);
        Assert.False((await _build.LoadAsync(binnedChild.Id)).Published);

        // A page in the recycle bin is refused at the top
        var top = await PublishAsync(binned.Id, includeUnpublished: true);
        Assert.False(top.Success);
        Assert.Equal("Binned is in the recycle bin, so it can't be published", Assert.Single(top.Messages).Message);
        Assert.False((await _build.LoadAsync(binned.Id)).Published);
    }

    [Fact]
    public async Task One_audit_entry_and_one_version_per_page_published()
    {
        var journal = await PageAsync("Journal", published: true);
        var second = await PageAsync("Second", published: true, journal.Id);
        var first = await PageAsync("First", published: false, journal.Id);
        var unpublished = await _build.LoadAsync(journal.Id);
        unpublished.Published = false;
        Assert.True((await _build.WithContentService(s => s.SaveContentAsync(
            new SaveContentParameters { Content = unpublished }, Ct))).Success);
        var auditsBefore = await _site.QueryDatabaseAsync(db => db.Audits.CountAsync(Ct));
        var versionsBefore = await _site.QueryDatabaseAsync(db => db.ContentVersions.CountAsync(Ct));

        var result = await PublishAsync(journal.Id, includeUnpublished: true);

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        Assert.Equal(["Journal", "First"], result.Entity!.Published.Select(p => p.Name));
        Assert.Equal(["Second"], result.Entity.AlreadyPublished.Select(p => p.Name));
        Assert.Equal(auditsBefore + 2, await _site.QueryDatabaseAsync(db => db.Audits.CountAsync(Ct)));
        Assert.Equal(versionsBefore + 2, await _site.QueryDatabaseAsync(db => db.ContentVersions.CountAsync(Ct)));
        Assert.True(await _site.QueryDatabaseAsync(db =>
            db.Audits.AnyAsync(a => a.Description!.EndsWith("Updated First"), Ct)));
        Assert.False(await _site.QueryDatabaseAsync(db =>
            db.Audits.AnyAsync(a => a.Description!.EndsWith("Updated " + second.Name), Ct)));
    }

    [Fact]
    public async Task Progress_is_reported_for_each_page_in_tree_order()
    {
        var journal = await PageAsync("Journal", published: true);
        var b = await PageAsync("B", published: false, journal.Id);
        var a = await PageAsync("A", published: false, journal.Id);
        await PageAsync("B1", published: false, b.Id);
        await PageAsync("A1", published: false, a.Id);
        await SortAsync(a.Id, 1);
        await SortAsync(b.Id, 2);
        var reports = new List<PublishWithDescendantsProgress>();

        var result = await PublishAsync(journal.Id, progress: new Recorder(reports));

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        Assert.Equal(["Journal", "A", "A1", "B", "B1"], reports.Select(r => r.Name));
        Assert.Equal([1, 2, 3, 4, 5], reports.Select(r => r.Current));
        Assert.All(reports, r => Assert.Equal(5, r.Total));
        Assert.Equal(["A", "A1", "B", "B1"], result.Entity!.Skipped.Select(p => p.Name));
    }

    private async Task SortAsync(Guid id, int sortOrder)
    {
        var stored = await _build.LoadAsync(id);
        stored.SortOrder = sortOrder;
        var saved = await _build.WithContentService(s => s.SaveContentAsync(
            new SaveContentParameters { Content = stored, ExcludePropertyData = true }, Ct));
        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
    }

    private async Task RequireSummaryAsync()
    {
        var type = await _build.StoredTypeAsync(_pageType.Id);
        type.ContentProperties.Single(p => p.Alias == "summary").IsRequired = true;
        var saved = await _build.SaveTypeAsync(type);
        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
    }

    private async Task<ContentItem> PageAsync(string name, bool published, Guid? parentId = null,
        string summary = "A summary")
    {
        var page = await _build.NewAsync(_pageType, name, ("heading", name), ("summary", summary));
        page.Published = published;
        page.ParentId = parentId;
        page.IsRootContent = parentId == null;
        var result = await _build.WithContentService(s => s.SaveContentAsync(
            new SaveContentParameters { Content = page }, Ct));
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        return result.Entity!;
    }

    private async Task SaveDraftAsync(Guid id, string heading, string? summary = null)
    {
        var draft = await _build.LoadAsync(id);
        SetValue(draft, "heading", heading);
        if (summary != null)
        {
            SetValue(draft, "summary", summary);
        }

        var result = await _build.SaveTreeAsync(draft, [], draftOnly: true);
        Assert.True(result.Success, TestSite.Describe(result.Messages));
    }

    private async Task<HandlerResult<PublishWithDescendantsResult>> PublishAsync(Guid id,
        bool includeUnpublished = false, IProgress<PublishWithDescendantsProgress>? progress = null)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IContentPublishingService>()
            .PublishContentWithDescendantsAsync(new PublishContentWithDescendantsParameters
            {
                ContentId = id, IncludeUnpublished = includeUnpublished, Progress = progress
            }, Ct);
    }

    /// <summary>Records each report as it is made (a <see cref="Progress{T}"/> would post it later).</summary>
    private sealed class Recorder(List<PublishWithDescendantsProgress> reports) : IProgress<PublishWithDescendantsProgress>
    {
        public void Report(PublishWithDescendantsProgress value) => reports.Add(value);
    }
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class PublishDescendantsTestsOnPostgreSql : PublishDescendantsTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class PublishDescendantsTestsOnSqlServer : PublishDescendantsTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
