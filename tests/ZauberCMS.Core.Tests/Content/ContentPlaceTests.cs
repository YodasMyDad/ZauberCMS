using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// ZA-842 (RV-240): a page goes only where its type is allowed, whoever moves or copies it (the admin's picker greys
/// the other places out, R3.16; a plugin, an API or a panel opened before a type changed reaches the service): under a
/// page whose type allows its type (a type that names no allowed child types takes every type), at the top level only
/// for a type allowed at the root. The move is the save the admin's Move makes (<c>MoveContent</c>: the stored page,
/// its new parent, saved without property data), a restore to another place the bin's (<c>RecycleBinRestore</c>).
/// ZA-915 (RV-246): a new page keeps the same rule, as Umbraco's create refuses it; a block is not in the tree.
/// ZA-921 (RV-250): no page goes under a page in the recycle bin, new, moved or copied, as Umbraco's <c>InTrash</c>;
/// the bin's own restore and permanent delete are not this rule's.
/// </summary>
public class ContentPlaceTests : IAsyncLifetime
{
    /// <summary>Overridden by the PostgreSQL and SQL Server copies of this class at the end of the file.</summary>
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private TestSite _site = null!;

    // Allows only articles under it
    private ContentType _sectionType = null!;

    // Not allowed at the top level
    private ContentType _articleType = null!;

    // Names no allowed child types, so it takes every type; allowed at the top level
    private ContentType _pageType = null!;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);
        _sectionType = await _site.CreateContentTypeAsync("section");
        _articleType = await _site.CreateContentTypeAsync("article");
        _pageType = await _site.CreateContentTypeAsync("page");
        await SetTypeAsync(_sectionType.Id, t => t.AllowedChildContentTypes = [_articleType.Id]);
        await SetTypeAsync(_articleType.Id, t => t.AllowAtRoot = false);
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // ---- Move ----

    [Fact]
    public async Task ZA842_a_move_under_a_page_whose_type_does_not_allow_the_page_is_refused()
    {
        var news = await _site.CreateContentAsync(_sectionType, "News");
        var about = await _site.CreateContentAsync(_pageType, "About");
        var before = await StoredAsync(about.Id);

        var result = await MoveAsync(about.Id, news.Id);

        Assert.False(result.Success);
        Assert.Contains(result.Messages, m => m.MessageType == ResultMessageType.Error &&
                                              m.Message == "About can't go under News, because the content type of News doesn't allow it");
        // Nothing saved
        var stored = await StoredAsync(about.Id);
        Assert.Null(stored.ParentId);
        Assert.True(stored.IsRootContent);
        Assert.Equal([about.Id], stored.Path);
        Assert.Equal(before.DateUpdated, stored.DateUpdated);
    }

    [Fact]
    public async Task ZA842_a_move_to_the_top_level_for_a_type_not_allowed_there_is_refused()
    {
        var news = await _site.CreateContentAsync(_sectionType, "News");
        var story = await _site.CreateContentAsync(_articleType, "Story", news.Id);

        var result = await MoveAsync(story.Id, null);

        Assert.False(result.Success);
        Assert.Contains(result.Messages, m => m.MessageType == ResultMessageType.Error &&
                                              m.Message == "Story can't go to the top level, because its content type isn't allowed there");
        var stored = await StoredAsync(story.Id);
        Assert.Equal(news.Id, stored.ParentId);
        Assert.False(stored.IsRootContent);
        Assert.Equal([news.Id, story.Id], stored.Path);
    }

    [Fact]
    public async Task ZA842_a_move_under_a_page_whose_type_allows_the_page_is_saved()
    {
        var news = await _site.CreateContentAsync(_sectionType, "News");
        var blog = await _site.CreateContentAsync(_sectionType, "Blog");
        var story = await _site.CreateContentAsync(_articleType, "Story", news.Id);

        var result = await MoveAsync(story.Id, blog.Id);

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        var stored = await StoredAsync(story.Id);
        Assert.Equal(blog.Id, stored.ParentId);
        Assert.Equal([blog.Id, story.Id], stored.Path);
    }

    [Fact]
    public async Task ZA842_a_type_that_names_no_allowed_child_types_takes_every_type()
    {
        var other = await _site.CreateContentAsync(_pageType, "Other");
        var news = await _site.CreateContentAsync(_sectionType, "News");
        var story = await _site.CreateContentAsync(_articleType, "Story", news.Id);

        // A section and an article under a page whose type names none, as Create offers every type there
        var section = await MoveAsync(news.Id, other.Id);
        var article = await MoveAsync(story.Id, other.Id);

        Assert.True(section.Success, TestSite.Describe(section.Messages));
        Assert.True(article.Success, TestSite.Describe(article.Messages));
        Assert.Equal(other.Id, (await StoredAsync(news.Id)).ParentId);
        Assert.Equal([other.Id, story.Id], (await StoredAsync(story.Id)).Path);
    }

    [Fact]
    public async Task ZA842_a_move_to_the_top_level_for_a_type_allowed_there_is_saved()
    {
        var other = await _site.CreateContentAsync(_pageType, "Other");
        var about = await _site.CreateContentAsync(_pageType, "About", other.Id);

        var result = await MoveAsync(about.Id, null);

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        var stored = await StoredAsync(about.Id);
        Assert.Null(stored.ParentId);
        Assert.True(stored.IsRootContent);
        Assert.Equal([about.Id], stored.Path);
    }

    [Fact]
    public async Task ZA842_a_save_that_does_not_move_the_page_is_not_checked()
    {
        // Pages where their types are no longer allowed (the rules changed after they were made): still saved, renamed
        var other = await _site.CreateContentAsync(_pageType, "Other");
        var story = await _site.CreateContentAsync(_articleType, "Story", other.Id);
        await SetTypeAsync(_articleType.Id, t => t.AllowAtRoot = true);
        var loose = await _site.CreateContentAsync(_articleType, "Loose");
        await SetTypeAsync(_articleType.Id, t => t.AllowAtRoot = false);
        await SetTypeAsync(_pageType.Id, t => t.AllowedChildContentTypes = [_sectionType.Id]);

        var underOther = await RenameAsync(story.Id, "Story renamed");
        var atTop = await RenameAsync(loose.Id, "Loose renamed");

        Assert.True(underOther.Success, TestSite.Describe(underOther.Messages));
        Assert.True(atTop.Success, TestSite.Describe(atTop.Messages));
        Assert.Equal("Story renamed", (await StoredAsync(story.Id)).Name);
        Assert.Equal("Loose renamed", (await StoredAsync(loose.Id)).Name);
    }

    [Fact]
    public async Task ZA842_a_copy_opened_before_someone_else_moved_the_page_is_refused_as_outdated_not_by_the_place()
    {
        // The editor's copy still has the parent the page had; someone else moved it since, then the old parent's type
        // stopped allowing it. The save is refused as changed by someone else, the reason that holds
        var other = await _site.CreateContentAsync(_pageType, "Other");
        var news = await _site.CreateContentAsync(_sectionType, "News");
        var story = await _site.CreateContentAsync(_articleType, "Story", other.Id);
        ContentItem opened;
        using (var scope = _site.CreateScope())
        {
            opened = (await scope.ServiceProvider.GetRequiredService<IContentService>().GetContentAsync(
                new GetContentParameters { Id = story.Id, IncludeUnpublished = true, Cached = false }, Ct))!;
        }

        Assert.True((await MoveAsync(story.Id, news.Id)).Success);
        await SetTypeAsync(_pageType.Id, t => t.AllowedChildContentTypes = [_sectionType.Id]);
        opened.Name = "Story renamed";
        HandlerResult<ContentItem> result;
        using (var scope = _site.CreateScope())
        {
            result = await scope.ServiceProvider.GetRequiredService<IContentService>().SaveContentAsync(
                new SaveContentParameters { Content = opened }, Ct);
        }

        Assert.False(result.Success);
        Assert.DoesNotContain(result.Messages, m => m.Message.Contains("can't go", StringComparison.Ordinal));
        var stored = await StoredAsync(story.Id);
        Assert.Equal(news.Id, stored.ParentId);
        Assert.Equal("Story", stored.Name);
    }

    [Fact]
    public async Task ZA842_a_restore_to_a_place_that_refuses_the_page_is_refused()
    {
        // The bin's Restore to another place is a move too (Umbraco's restore is its move)
        var news = await _site.CreateContentAsync(_sectionType, "News");
        var old = await _site.CreateContentAsync(_pageType, "Old section");
        var about = await _site.CreateContentAsync(_pageType, "About", old.Id);
        Assert.True((await RecycleAsync(old.Id)).Success);

        var result = await RestoreToAsync(about.Id, news.Id);

        Assert.False(result.Success);
        Assert.Contains(result.Messages, m => m.MessageType == ResultMessageType.Error &&
                                              m.Message == "About can't go under News, because the content type of News doesn't allow it");
        var stored = await StoredAsync(about.Id);
        Assert.True(stored.Deleted);
        Assert.Equal(old.Id, stored.ParentId);
    }

    // ---- Copy ----

    [Fact]
    public async Task ZA842_a_copy_under_a_page_whose_type_does_not_allow_the_page_is_refused()
    {
        var news = await _site.CreateContentAsync(_sectionType, "News");
        var about = await _site.CreateContentAsync(_pageType, "About");
        var count = await CountAsync();

        var result = await CopyAsync(new CopyContentParameters { ContentToCopy = about.Id, CopyTo = news.Id });

        Assert.False(result.Success);
        Assert.Contains(result.Messages, m => m.MessageType == ResultMessageType.Error &&
                                              m.Message == "About can't go under News, because the content type of News doesn't allow it");
        Assert.Equal(count, await CountAsync());
    }

    [Fact]
    public async Task ZA842_a_copy_to_the_top_level_for_a_type_not_allowed_there_is_refused()
    {
        var news = await _site.CreateContentAsync(_sectionType, "News");
        var story = await _site.CreateContentAsync(_articleType, "Story", news.Id);
        var count = await CountAsync();

        var result = await CopyAsync(new CopyContentParameters { ContentToCopy = story.Id, CopyToTopLevel = true });

        Assert.False(result.Success);
        Assert.Contains(result.Messages, m => m.MessageType == ResultMessageType.Error &&
                                              m.Message == "Story can't go to the top level, because its content type isn't allowed there");
        Assert.Equal(count, await CountAsync());
    }

    [Fact]
    public async Task ZA842_a_copy_in_place_is_checked_too()
    {
        // A copy with no place goes under the original's parent, which no longer allows its type: refused, as Umbraco's
        // duplicate checks the parent it is given
        var other = await _site.CreateContentAsync(_pageType, "Other");
        var story = await _site.CreateContentAsync(_articleType, "Story", other.Id);
        await SetTypeAsync(_pageType.Id, t => t.AllowedChildContentTypes = [_sectionType.Id]);
        var count = await CountAsync();

        var result = await CopyAsync(new CopyContentParameters { ContentToCopy = story.Id });

        Assert.False(result.Success);
        Assert.Contains(result.Messages, m => m.MessageType == ResultMessageType.Error &&
                                              m.Message == "Story can't go under Other, because the content type of Other doesn't allow it");
        Assert.Equal(count, await CountAsync());
    }

    [Fact]
    public async Task ZA842_a_copy_where_the_type_is_allowed_is_saved()
    {
        var other = await _site.CreateContentAsync(_pageType, "Other");
        var news = await _site.CreateContentAsync(_sectionType, "News");
        var blog = await _site.CreateContentAsync(_sectionType, "Blog");
        var story = await _site.CreateContentAsync(_articleType, "Story", news.Id);

        // Under a type that allows it, under one that names none, and a type allowed at the root to the top level
        var underBlog = await CopyAsync(new CopyContentParameters { ContentToCopy = story.Id, CopyTo = blog.Id });
        var underOther = await CopyAsync(new CopyContentParameters { ContentToCopy = story.Id, CopyTo = other.Id });
        var atTop = await CopyAsync(new CopyContentParameters { ContentToCopy = news.Id, CopyToTopLevel = true });

        Assert.True(underBlog.Success, TestSite.Describe(underBlog.Messages));
        Assert.True(underOther.Success, TestSite.Describe(underOther.Messages));
        Assert.True(atTop.Success, TestSite.Describe(atTop.Messages));
        var copies = await _site.QueryDatabaseAsync(db => db.Contents.AsNoTracking()
            .Where(c => c.Name!.EndsWith(" (Copy)")).ToListAsync(Ct));
        Assert.Equal(new Guid?[] { blog.Id, other.Id }.Order(),
            copies.Where(c => c.Name == "Story (Copy)").Select(c => c.ParentId).Order());
        Assert.Null(Assert.Single(copies, c => c.Name == "News (Copy)").ParentId);
    }

    // ---- New page (ZA-915) ----

    [Fact]
    public async Task ZA915_a_new_page_under_a_page_whose_type_does_not_allow_it_is_refused()
    {
        var news = await _site.CreateContentAsync(_sectionType, "News");
        var count = await CountAsync();
        var versions = await VersionCountAsync();

        var result = await CreateAsync(_pageType, "About", news.Id);

        Assert.False(result.Success);
        Assert.Contains(result.Messages, m => m.MessageType == ResultMessageType.Error &&
                                              m.Message == "About can't go under News, because the content type of News doesn't allow it");
        // Nothing saved: no page, no version
        Assert.Equal(count, await CountAsync());
        Assert.Equal(versions, await VersionCountAsync());
    }

    [Fact]
    public async Task ZA915_a_new_page_at_the_top_level_for_a_type_not_allowed_there_is_refused()
    {
        var count = await CountAsync();

        var result = await CreateAsync(_articleType, "Story", null);

        Assert.False(result.Success);
        Assert.Contains(result.Messages, m => m.MessageType == ResultMessageType.Error &&
                                              m.Message == "Story can't go to the top level, because its content type isn't allowed there");
        Assert.Equal(count, await CountAsync());
    }

    [Fact]
    public async Task ZA915_a_new_page_where_its_type_is_allowed_is_saved()
    {
        var news = await _site.CreateContentAsync(_sectionType, "News");

        // Under a type that allows it, under one that names none (it takes every type), and a type allowed at the root
        // at the top level
        var story = await CreateAsync(_articleType, "Story", news.Id);
        var other = await CreateAsync(_pageType, "Other", null);
        var section = await CreateAsync(_sectionType, "Blog", other.Entity?.Id);

        Assert.True(story.Success, TestSite.Describe(story.Messages));
        Assert.True(other.Success, TestSite.Describe(other.Messages));
        Assert.True(section.Success, TestSite.Describe(section.Messages));
        Assert.Equal([news.Id, story.Entity!.Id], (await StoredAsync(story.Entity.Id)).Path);
        Assert.True((await StoredAsync(other.Entity!.Id)).IsRootContent);
        Assert.Equal(other.Entity.Id, (await StoredAsync(section.Entity!.Id)).ParentId);
    }

    [Fact]
    public async Task ZA915_a_new_block_is_not_checked()
    {
        // A block is not in the tree: its element type is not allowed at the root and no page type names it, and it is
        // saved with its page
        var build = new ContentBuilder(_site);
        var card = await build.TypeAsync("card", isElementType: true, properties: [ContentBuilder.TextBox("title")]);
        var landing = await build.TypeAsync("landing", properties: [ContentBuilder.BlockList("blocks")]);
        var block = await build.NewAsync(card, "Card", ("title", "A card"));
        var page = await build.NewAsync(landing, "Landing", ("blocks", ContentBuilder.Ids(block)));

        var result = await build.SaveTreeAsync(page, [block]);

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        Assert.True((await StoredAsync(block.Id)).IsNestedContent);
    }

    // ---- A parent in the recycle bin (ZA-921) ----

    private const string UnderBinnedOldSection =
        "About can't go under Old section, because Old section is in the recycle bin: restore it first";

    [Fact]
    public async Task ZA921_a_new_page_under_a_page_in_the_recycle_bin_is_refused()
    {
        // Its type allows the page (it names none), so only the bin refuses it: a draft (saved before) and a published
        // page (refused before as a publish under a page not published, RV-140) get the bin's reason
        var old = await _site.CreateContentAsync(_pageType, "Old section");
        Assert.True((await RecycleAsync(old.Id)).Success);
        var count = await CountAsync();
        var versions = await VersionCountAsync();
        var audits = await AuditCountAsync();

        var draft = await CreateAsync(_pageType, "About", old.Id, published: false);
        var published = await CreateAsync(_pageType, "About", old.Id);

        Assert.False(draft.Success);
        Assert.Contains(draft.Messages, m => m.MessageType == ResultMessageType.Error && m.Message == UnderBinnedOldSection);
        Assert.False(published.Success);
        Assert.Contains(published.Messages, m => m.MessageType == ResultMessageType.Error && m.Message == UnderBinnedOldSection);
        // Nothing saved: no page, version or audit row
        Assert.Equal(count, await CountAsync());
        Assert.Equal(versions, await VersionCountAsync());
        Assert.Equal(audits, await AuditCountAsync());
    }

    [Fact]
    public async Task ZA921_a_move_under_a_page_in_the_recycle_bin_is_refused()
    {
        var old = await _site.CreateContentAsync(_pageType, "Old section");
        var about = await _site.CreateContentAsync(_pageType, "About");
        Assert.True((await RecycleAsync(old.Id)).Success);
        var before = await StoredAsync(about.Id);
        var audits = await AuditCountAsync();

        var result = await MoveAsync(about.Id, old.Id);

        Assert.False(result.Success);
        Assert.Contains(result.Messages, m => m.MessageType == ResultMessageType.Error && m.Message == UnderBinnedOldSection);
        var stored = await StoredAsync(about.Id);
        Assert.Null(stored.ParentId);
        Assert.True(stored.IsRootContent);
        Assert.False(stored.Deleted);
        Assert.Equal([about.Id], stored.Path);
        Assert.Equal(before.DateUpdated, stored.DateUpdated);
        Assert.Equal(audits, await AuditCountAsync());
    }

    [Fact]
    public async Task ZA921_a_copy_under_a_page_in_the_recycle_bin_is_refused_to_it_and_in_place()
    {
        // To the binned page, and in place for a page binned with its parent (the copy goes under the original's parent)
        var old = await _site.CreateContentAsync(_pageType, "Old section");
        var about = await _site.CreateContentAsync(_pageType, "About");
        var binnedAbout = await _site.CreateContentAsync(_pageType, "About", old.Id);
        Assert.True((await RecycleAsync(old.Id)).Success);
        var count = await CountAsync();

        var toIt = await CopyAsync(new CopyContentParameters { ContentToCopy = about.Id, CopyTo = old.Id });
        var inPlace = await CopyAsync(new CopyContentParameters { ContentToCopy = binnedAbout.Id });

        Assert.False(toIt.Success);
        Assert.Contains(toIt.Messages, m => m.MessageType == ResultMessageType.Error && m.Message == UnderBinnedOldSection);
        Assert.False(inPlace.Success);
        Assert.Contains(inPlace.Messages, m => m.MessageType == ResultMessageType.Error && m.Message == UnderBinnedOldSection);
        Assert.Equal(count, await CountAsync());
    }

    [Fact]
    public async Task ZA921_the_bins_restore_and_permanent_delete_still_work()
    {
        // The bin's ways out are not this rule's: a page binned with its parent is refused back under it with the
        // restore's own message (ZA-048), comes back under a live page, the parent comes back in place with the page
        // binned with it, and a binned page is deleted permanently with the page below it
        var home = await _site.CreateContentAsync(_pageType, "Home");
        var old = await _site.CreateContentAsync(_pageType, "Old section");
        var about = await _site.CreateContentAsync(_pageType, "About", old.Id);
        var team = await _site.CreateContentAsync(_pageType, "Team", old.Id);
        var gone = await _site.CreateContentAsync(_pageType, "Gone");
        var below = await _site.CreateContentAsync(_pageType, "Below", gone.Id);
        Assert.True((await RecycleAsync(old.Id)).Success);
        Assert.True((await RecycleAsync(gone.Id)).Success);

        var backUnderBinned = await RestoreToAsync(about.Id, old.Id);
        var underHome = await RestoreToAsync(about.Id, home.Id);
        var parentInPlace = await RestoreToAsync(old.Id, null);
        var purge = await DeleteAsync(gone.Id);

        Assert.False(backUnderBinned.Success);
        Assert.Contains(backUnderBinned.Messages, m => m.MessageType == ResultMessageType.Error &&
                                                       m.Message == "Restore the parent page first: it is still in the recycle bin");
        Assert.DoesNotContain(backUnderBinned.Messages, m => m.Message.Contains("can't go", StringComparison.Ordinal));
        Assert.True(underHome.Success, TestSite.Describe(underHome.Messages));
        Assert.True(parentInPlace.Success, TestSite.Describe(parentInPlace.Messages));
        Assert.True(purge.Success, TestSite.Describe(purge.Messages));
        var restored = await StoredAsync(about.Id);
        Assert.False(restored.Deleted);
        Assert.Equal([home.Id, about.Id], restored.Path);
        Assert.False((await StoredAsync(old.Id)).Deleted);
        var teamStored = await StoredAsync(team.Id);
        Assert.False(teamStored.Deleted);
        Assert.Equal(old.Id, teamStored.ParentId);
        Assert.False(await _site.QueryDatabaseAsync(db =>
            db.Contents.AsNoTracking().AnyAsync(x => x.Id == gone.Id || x.Id == below.Id, Ct)));
    }

    [Fact]
    public async Task ZA921_a_new_block_of_a_page_in_the_recycle_bin_is_not_checked()
    {
        // A block is not in the tree: its parent is the page that lists it, binned or not, and it is saved with its page
        var build = new ContentBuilder(_site);
        var card = await build.TypeAsync("card", isElementType: true, properties: [ContentBuilder.TextBox("title")]);
        var landing = await build.TypeAsync("landing", properties: [ContentBuilder.BlockList("blocks")]);
        var page = await build.NewAsync(landing, "Landing", ("blocks", "[]"));
        await build.SaveTreeOkAsync(page);
        Assert.True((await RecycleAsync(page.Id)).Success);
        var binned = await build.LoadAsync(page.Id);
        var block = await build.NewAsync(card, "Card", ("title", "A card"));
        block.ParentId = page.Id;
        ContentBuilder.SetValue(binned, "blocks", ContentBuilder.Ids(block));

        var result = await build.SaveTreeAsync(binned, [block]);

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        var stored = await StoredAsync(block.Id);
        Assert.True(stored.IsNestedContent);
        Assert.Equal(page.Id, stored.ParentId);
    }

    // ---- helpers ----

    // A new page, saved through the service as the admin's Create saves it (or a plugin, a starter kit, an import)
    private async Task<HandlerResult<ContentItem>> CreateAsync(ContentType type, string name, Guid? parentId,
        bool published = true)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IContentService>().SaveContentAsync(new SaveContentParameters
        {
            Content = new ContentItem
            {
                Name = name, ContentTypeId = type.Id, ContentTypeAlias = type.Alias, ParentId = parentId,
                IsRootContent = parentId == null, Published = published
            }
        }, Ct);
    }

    private Task<int> VersionCountAsync() => _site.QueryDatabaseAsync(db => db.ContentVersions.CountAsync(Ct));

    private Task<int> AuditCountAsync() => _site.QueryDatabaseAsync(db => db.Audits.CountAsync(Ct));

    // What the admin's Move does: the stored page, its new place, saved without property data
    private async Task<HandlerResult<ContentItem>> MoveAsync(Guid id, Guid? parentId)
    {
        using var scope = _site.CreateScope();
        var contentService = scope.ServiceProvider.GetRequiredService<IContentService>();
        var page = (await contentService.GetContentAsync(new GetContentParameters
            { Id = id, IncludeUnpublished = true, Cached = false }, Ct))!;
        page.ParentId = parentId;
        page.IsRootContent = parentId == null;
        return await contentService.SaveContentAsync(new SaveContentParameters { Content = page, ExcludePropertyData = true }, Ct);
    }

    private async Task<HandlerResult<ContentItem>> RenameAsync(Guid id, string name)
    {
        using var scope = _site.CreateScope();
        var contentService = scope.ServiceProvider.GetRequiredService<IContentService>();
        var page = (await contentService.GetContentAsync(new GetContentParameters
            { Id = id, IncludeUnpublished = true, Cached = false }, Ct))!;
        page.Name = name;
        return await contentService.SaveContentAsync(new SaveContentParameters { Content = page }, Ct);
    }

    // What the bin's Restore to another place does (RecycleBinRestore.RestoreContentAsync)
    private async Task<HandlerResult<ContentItem>> RestoreToAsync(Guid id, Guid? parentId)
    {
        using var scope = _site.CreateScope();
        var contentService = scope.ServiceProvider.GetRequiredService<IContentService>();
        var page = (await contentService.GetContentAsync(new GetContentParameters
            { Id = id, IncludeChildren = true, IncludeUnpublished = true, IncludeDeleted = true }, Ct))!;
        page.Deleted = false;
        page.ParentId = parentId;
        page.IsRootContent = parentId == null;
        return await contentService.SaveContentAsync(new SaveContentParameters { Content = page, ExcludePropertyData = true }, Ct);
    }

    private async Task<HandlerResult<ContentItem>> RecycleAsync(Guid id)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IContentService>().DeleteContentAsync(
            new DeleteContentParameters { ContentId = id, MoveToRecycleBin = true }, Ct);
    }

    // What the bin's Delete permanently does
    private async Task<HandlerResult<ContentItem>> DeleteAsync(Guid id)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IContentService>().DeleteContentAsync(
            new DeleteContentParameters { ContentId = id, MoveToRecycleBin = false }, Ct);
    }

    private async Task<HandlerResult<ContentItem>> CopyAsync(CopyContentParameters parameters)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IContentService>().CopyContentAsync(parameters, Ct);
    }

    private Task<ContentItem> StoredAsync(Guid id) =>
        _site.QueryDatabaseAsync(db => db.Contents.AsNoTracking().SingleAsync(x => x.Id == id, Ct));

    private Task<int> CountAsync() => _site.QueryDatabaseAsync(db => db.Contents.CountAsync(Ct));

    /// <summary>Changes a stored content type's rules directly.</summary>
    private Task SetTypeAsync(Guid id, Action<ContentType> change) =>
        _site.QueryDatabaseAsync(async db =>
        {
            var type = await db.ContentTypes.SingleAsync(x => x.Id == id, Ct);
            change(type);
            return await db.SaveChangesAsync(Ct);
        });
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class ContentPlaceTestsOnPostgreSql : ContentPlaceTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class ContentPlaceTestsOnSqlServer : ContentPlaceTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
