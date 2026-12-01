using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tags.Interfaces;
using ZauberCMS.Core.Tags.Parameters;
using ZauberCMS.Core.Tests.Infrastructure;
using static ZauberCMS.Core.Tests.Infrastructure.ContentBuilder;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// Roadmap RB.5 (COMP-3, the Umbraco way): a type save that takes off a composition, a property or a tab deletes
/// their values, the blocks they held and their tag links, in the same save; a dry run counts it first.
/// </summary>
public class CompositionRemovalTests : IAsyncLifetime
{
    /// <summary>Overridden by the PostgreSQL and SQL Server copies of this class at the end of the file.</summary>
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestSite _site = null!;
    private ContentBuilder _build = null!;
    private ContentType _card = null!;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);
        _build = new ContentBuilder(_site);
        _card = await _build.TypeAsync("card", isElementType: true,
            properties: [TextBox("title"), BlockList("children")]);
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task Removing_a_composition_deletes_its_values_and_blocks()
    {
        var tagId = await TagAsync("News");
        var hero = await _build.TypeAsync("hero", isComposition: true,
            properties: [TextBox("heroTitle"), BlockList("heroBlocks"), ContentBuilder.Tags("heroTags")]);
        var pageType = await _build.TypeAsync("page", compositions: [hero], properties: [TextBox("title")]);
        var block = await _build.NewAsync(_card, "Card", ("title", "In the hero"), ("children", "[]"));
        var page = await _build.NewAsync(pageType, "Home", ("title", "Home"), ("heroTitle", "Hero"),
            ("heroBlocks", Ids(block)), ("heroTags", JsonSerializer.Serialize(new[] { tagId })));
        await _build.SaveTreeOkAsync(page, block);
        Assert.Single(await TagLinksAsync(page.Id));

        var type = await _build.StoredTypeAsync(pageType.Id);
        type.CompositionIds = [];
        var parameters = new SaveContentTypeParameters { ContentType = type };
        var saved = await _build.SaveTypeAsync(parameters);

        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
        Assert.Equal(["title"], (await _build.StoredValuesAsync(page.Id)).Select(v => v.Alias));
        Assert.False(await _build.ExistsAsync(block.Id));
        Assert.Empty(await _build.StoredValuesAsync(block.Id));
        Assert.Empty(await TagLinksAsync(page.Id));
        Assert.Equal((1, 3, 1), (parameters.RemovalImpact!.Pages, parameters.RemovalImpact.Values,
            parameters.RemovalImpact.DeletedBlocks));
    }

    [Fact]
    public async Task Removing_a_composition_property_deletes_it_on_every_type_using_it()
    {
        var seo = await _build.TypeAsync("seo", isComposition: true,
            properties: [TextBox("metaTitle"), TextBox("metaDescription")]);
        var news = await _build.TypeAsync("news", compositions: [seo]);
        var article = await _build.TypeAsync("article", compositions: [seo]);
        var first = await _build.NewAsync(news, "First", ("metaTitle", "T1"), ("metaDescription", "D1"));
        var second = await _build.NewAsync(article, "Second", ("metaTitle", "T2"), ("metaDescription", "D2"));
        await _build.SaveTreeOkAsync(first);
        await _build.SaveTreeOkAsync(second);
        // A pending draft holds the property too
        var draft = await _build.LoadAsync(second.Id);
        SetValue(draft, "metaTitle", "T2 draft");
        Assert.True((await _build.SaveTreeAsync(draft, [], draftOnly: true)).Success);

        var composition = await _build.StoredTypeAsync(seo.Id);
        composition.ContentProperties.RemoveAll(p => p.Alias == "metaTitle");
        var saved = await _build.SaveTypeAsync(composition);

        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
        Assert.Equal(["metaDescription"], (await _build.StoredValuesAsync(first.Id)).Select(v => v.Alias));
        Assert.Equal(["metaDescription"], (await _build.StoredValuesAsync(second.Id)).Select(v => v.Alias));
        var storedDraft = await _site.QueryDatabaseAsync(async db =>
        {
            var row = await db.Contents.AsNoTracking().SingleAsync(x => x.Id == second.Id, Ct);
            return await db.UnpublishedContent.AsNoTracking().SingleAsync(x => x.Id == row.UnpublishedContentId, Ct);
        });
        Assert.Equal(["metaDescription"], storedDraft.JsonContent.PropertyData.Select(v => v.Alias));
    }

    [Fact]
    public async Task Removal_impact_counts_pages_and_blocks()
    {
        var pageType = await _build.TypeAsync("page", properties: [TextBox("title"), BlockList("blocks")]);
        var child = await _build.NewAsync(_card, "Child", ("title", "Child"), ("children", "[]"));
        var first = await _build.NewAsync(_card, "First", ("title", "First"), ("children", Ids(child)));
        var second = await _build.NewAsync(_card, "Second", ("title", "Second"), ("children", "[]"));
        var third = await _build.NewAsync(_card, "Third", ("title", "Third"), ("children", "[]"));
        await _build.SaveTreeOkAsync(await _build.NewAsync(pageType, "One", ("title", "1"), ("blocks", Ids(first))),
            first, child);
        await _build.SaveTreeOkAsync(await _build.NewAsync(pageType, "Two", ("title", "2"), ("blocks", Ids(second))),
            second);
        var binned = await _build.NewAsync(pageType, "Three", ("title", "3"), ("blocks", Ids(third)));
        await _build.SaveTreeOkAsync(binned, third);
        Assert.True((await _build.WithContentService(s => s.DeleteContentAsync(
            new DeleteContentParameters { ContentId = binned.Id, MoveToRecycleBin = true }, Ct))).Success);

        // The dry run counts and stores nothing
        var withoutBlocks = await _build.StoredTypeAsync(pageType.Id);
        withoutBlocks.ContentProperties.RemoveAll(p => p.Alias == "blocks");
        var dryRun = new SaveContentTypeParameters { ContentType = withoutBlocks, ImpactOnly = true };
        var counted = await _build.SaveTypeAsync(dryRun);

        Assert.True(counted.Success, TestSite.Describe(counted.Messages));
        var impact = dryRun.RemovalImpact!;
        Assert.Equal((3, 0, 3, 4), (impact.Pages, impact.ChangedBlocks, impact.Values, impact.DeletedBlocks));
        Assert.True(await _build.ExistsAsync(child.Id));
        Assert.Contains((await _build.StoredTypeAsync(pageType.Id)).ContentProperties, p => p.Alias == "blocks");

        // The save deletes what it counted
        var save = new SaveContentTypeParameters { ContentType = await WithoutAsync(pageType.Id, "blocks") };
        Assert.True((await _build.SaveTypeAsync(save)).Success);
        Assert.Equal(4, save.RemovalImpact!.DeletedBlocks);
        foreach (var block in new[] { first, second, third, child })
        {
            Assert.False(await _build.ExistsAsync(block.Id));
        }
    }

    // RB.5: a tab taken off with its properties (R5.17 asks first) is a removal like any other. The dry run counts the
    // values of the type's own properties on it, and the save deletes them; a composition's property shown on a tab of
    // the same name is the composition's, so it is not counted and keeps its values.
    [Fact]
    public async Task Removal_impact_counts_a_tabs_own_properties()
    {
        var hero = await _build.TypeAsync("hero", isComposition: true, properties: [TextBox("heroTitle")]);
        var heroType = await _build.StoredTypeAsync(hero.Id);
        var heroTab = new Tab { Name = "Extra", SortOrder = 1 };
        heroType.Tabs.Add(heroTab);
        heroType.ContentProperties.Single().TabId = heroTab.Id;
        heroType.ContentProperties.Single().TabAlias = heroTab.Alias;
        Assert.True((await _build.SaveTypeAsync(heroType)).Success);

        var pageType = await _build.TypeAsync("page", compositions: [hero], properties: [TextBox("title")]);
        var stored = await _build.StoredTypeAsync(pageType.Id);
        var extra = new Tab { Name = "Extra", SortOrder = 1 };
        stored.Tabs.Add(extra);
        foreach (var property in new[] { TextBox("summary"), TextBox("author") })
        {
            property.TabId = extra.Id;
            property.TabAlias = extra.Alias;
            stored.ContentProperties.Add(property);
        }

        Assert.True((await _build.SaveTypeAsync(stored)).Success);
        var pages = new List<Guid>();
        foreach (var name in new[] { "One", "Two" })
        {
            var page = await _build.NewAsync(pageType, name, ("title", name), ("heroTitle", "Hero " + name),
                ("summary", "Summary " + name), ("author", "Author " + name));
            await _build.SaveTreeOkAsync(page);
            pages.Add(page.Id);
        }

        var withoutTab = await _build.StoredTypeAsync(pageType.Id);
        var tabId = withoutTab.Tabs.Single(t => t.Name == "Extra").Id;
        withoutTab.Tabs.RemoveAll(t => t.Id == tabId);
        withoutTab.ContentProperties.RemoveAll(p => p.TabId == tabId);
        var dryRun = new SaveContentTypeParameters { ContentType = withoutTab, ImpactOnly = true };
        Assert.True((await _build.SaveTypeAsync(dryRun)).Success);
        Assert.Equal((2, 4), (dryRun.RemovalImpact!.Pages, dryRun.RemovalImpact.Values));

        var save = new SaveContentTypeParameters { ContentType = await _build.StoredTypeAsync(pageType.Id) };
        save.ContentType.Tabs.RemoveAll(t => t.Id == tabId);
        save.ContentType.ContentProperties.RemoveAll(p => p.TabId == tabId);
        Assert.True((await _build.SaveTypeAsync(save)).Success);
        foreach (var page in pages)
        {
            Assert.Equal(["heroTitle", "title"],
                (await _build.StoredValuesAsync(page)).Select(v => v.Alias).Order(StringComparer.Ordinal));
        }
    }

    [Fact]
    public async Task Removing_an_element_type_property_changes_its_blocks()
    {
        var pageType = await _build.TypeAsync("page", properties: [BlockList("blocks")]);
        var block = await _build.NewAsync(_card, "Card", ("title", "Title"), ("children", "[]"));
        await _build.SaveTreeOkAsync(await _build.NewAsync(pageType, "Home", ("blocks", Ids(block))), block);

        var save = new SaveContentTypeParameters { ContentType = await WithoutAsync(_card.Id, "title") };
        Assert.True((await _build.SaveTypeAsync(save)).Success);

        Assert.Equal((0, 1, 1, 0), (save.RemovalImpact!.Pages, save.RemovalImpact.ChangedBlocks,
            save.RemovalImpact.Values, save.RemovalImpact.DeletedBlocks));
        Assert.Equal(["children"], (await _build.StoredValuesAsync(block.Id)).Select(v => v.Alias));
    }

    [Fact]
    public async Task A_page_opened_before_a_removal_does_not_store_the_removed_value_again()
    {
        var pageType = await _build.TypeAsync("page", properties: [TextBox("title"), TextBox("subtitle")]);
        var page = await _build.NewAsync(pageType, "Home", ("title", "Title"), ("subtitle", "Subtitle"));
        await _build.SaveTreeOkAsync(page);
        var openBefore = await _build.LoadAsync(page.Id);

        Assert.True((await _build.SaveTypeAsync(await WithoutAsync(pageType.Id, "subtitle"))).Success);
        SetValue(openBefore, "title", "Edited");
        await _build.SaveTreeOkAsync(openBefore);

        Assert.Equal([("title", "Edited")],
            (await _build.StoredValuesAsync(page.Id)).Select(v => (v.Alias, v.Value)));
    }

    // Found in the PB review: a type page opened before someone else added a property, saved after editors filled it
    // in, took the property off and, with RB.5, deleted every value of it
    [Fact]
    public async Task ZA662_an_outdated_copy_of_a_type_does_not_delete_content()
    {
        var pageType = await _build.TypeAsync("page", properties: [TextBox("title")]);
        var openedBefore = await _build.StoredTypeAsync(pageType.Id);
        var withSubtitle = await _build.StoredTypeAsync(pageType.Id);
        withSubtitle.ContentProperties.Add(TextBox("subtitle"));
        Assert.True((await _build.SaveTypeAsync(withSubtitle)).Success);
        var page = await _build.NewAsync(pageType, "Home", ("title", "Title"), ("subtitle", "Filled in"));
        await _build.SaveTreeOkAsync(page);

        openedBefore.Name = "Page";
        var outdated = await _build.SaveTypeAsync(openedBefore);

        Assert.False(outdated.Success);
        Assert.Contains(await _build.StoredValuesAsync(page.Id), v => v.Alias == "subtitle");

        // The page that saved goes on saving: its copy has the stored stamp after each save
        withSubtitle.ContentProperties.RemoveAll(p => p.Alias == "subtitle");
        Assert.True((await _build.SaveTypeAsync(withSubtitle)).Success);
        withSubtitle.ContentProperties.RemoveAll(p => p.Alias == "title");
        var again = await _build.SaveTypeAsync(withSubtitle);
        Assert.True(again.Success, TestSite.Describe(again.Messages));
        Assert.Empty(await _build.StoredValuesAsync(page.Id));
    }

    // Found in review: a composition stored before PB without IsFromComposition. The type page took its properties
    // for the type's own, so unticking it sent them as own properties: the save kept them as copies with their values,
    // and the dry run counted nothing
    [Fact]
    public async Task ZA675_unticking_a_composition_saved_without_the_flag_deletes_its_values()
    {
        var hero = await _build.TypeAsync("hero", isComposition: true, properties: [TextBox("heroTitle")]);
        var pageType = await _build.TypeAsync("page", compositions: [hero], properties: [TextBox("title")]);
        var page = await _build.NewAsync(pageType, "Home", ("title", "Title"), ("heroTitle", "Hero"));
        await _build.SaveTreeOkAsync(page);
        await _site.QueryDatabaseAsync(async db =>
        {
            var stored = await db.ContentTypes.SingleAsync(x => x.Id == hero.Id, Ct);
            stored.ContentProperties = [.. stored.ContentProperties.Select(p =>
            {
                p.IsFromComposition = false;
                return p;
            })];
            return await db.SaveChangesAsync(Ct);
        });

        // What the type page sends: the composition unticked, its property (flag not set) still among the "own" ones
        var unticked = await _build.StoredTypeAsync(pageType.Id);
        unticked.CompositionIds = [];
        unticked.ContentProperties.AddRange((await _build.StoredTypeAsync(hero.Id)).ContentProperties);
        var dryRun = new SaveContentTypeParameters { ContentType = unticked, ImpactOnly = true };
        Assert.True((await _build.SaveTypeAsync(dryRun)).Success);
        var save = new SaveContentTypeParameters { ContentType = unticked };
        Assert.True((await _build.SaveTypeAsync(save)).Success);

        Assert.Equal(1, dryRun.RemovalImpact!.Values);
        Assert.Equal(["title"], (await _build.StoredTypeAsync(pageType.Id)).ContentProperties.Select(p => p.Alias));
        Assert.Equal(["title"], (await _build.StoredValuesAsync(page.Id)).Select(v => v.Alias));
    }

    // Found in review: the walk of what the items' other values still reach used the old definition, so a block that
    // only a removed value held, below a block that stays, was kept as an orphan (and not counted)
    [Fact]
    public async Task ZA677_a_block_only_a_removed_value_holds_below_a_kept_block_is_deleted()
    {
        var section = await _build.TypeAsync("section", isElementType: true,
            properties: [BlockList("items"), BlockList("keep")]);
        var pageType = await _build.TypeAsync("page", properties: [BlockList("blocks")]);
        var deepest = await _build.NewAsync(section, "B4", ("items", "[]"), ("keep", "[]"));
        var kept = await _build.NewAsync(section, "B3", ("items", Ids(deepest)), ("keep", "[]"));
        var removed = await _build.NewAsync(section, "B2", ("items", "[]"), ("keep", "[]"));
        var top = await _build.NewAsync(section, "B1", ("items", Ids(removed)), ("keep", Ids(kept)));
        await _build.SaveTreeOkAsync(await _build.NewAsync(pageType, "Home", ("blocks", Ids(top))),
            top, removed, kept, deepest);

        var save = new SaveContentTypeParameters { ContentType = await WithoutAsync(section.Id, "items") };
        Assert.True((await _build.SaveTypeAsync(save)).Success);

        Assert.Equal(2, save.RemovalImpact!.DeletedBlocks);
        Assert.False(await _build.ExistsAsync(removed.Id));
        Assert.False(await _build.ExistsAsync(deepest.Id));
        Assert.True(await _build.ExistsAsync(kept.Id));
    }

    // Found in review: a Move from the tree saves the whole type and moved its stamp, so a type page left open through
    // it (which keeps the moved place, ZA-590) was refused as an outdated copy on its next removal
    [Fact]
    public async Task ZA678_a_move_does_not_make_an_open_copy_outdated()
    {
        var folder = (await _build.SaveTypeAsync(new ContentType { Name = "Folder", Alias = "folder", IsFolder = true })).Entity!;
        var pageType = await _build.TypeAsync("page", properties: [TextBox("title"), TextBox("subtitle")]);
        var page = await _build.NewAsync(pageType, "Home", ("title", "Title"), ("subtitle", "Subtitle"));
        await _build.SaveTreeOkAsync(page);
        var openBefore = await _build.StoredTypeAsync(pageType.Id);

        var moved = await _build.StoredTypeAsync(pageType.Id);
        moved.ParentId = folder.Id;
        Assert.True((await _build.SaveTypeAsync(moved)).Success);
        openBefore.ParentId = folder.Id;
        openBefore.ContentProperties.RemoveAll(p => p.Alias == "subtitle");
        var save = await _build.SaveTypeAsync(openBefore);

        Assert.True(save.Success, TestSite.Describe(save.Messages));
        Assert.Equal(["title"], (await _build.StoredValuesAsync(page.Id)).Select(v => v.Alias));
    }

    // Found in review: the dry run tidied the caller's type as a save does (compositions, flags), so the page that
    // asked first and saved after was no longer sending what the user edited
    [Fact]
    public async Task ZA679_a_dry_run_leaves_the_callers_type_as_it_was()
    {
        var hero = await _build.TypeAsync("hero", isComposition: true, properties: [TextBox("heroTitle")]);
        var pageType = await _build.TypeAsync("page", compositions: [hero], properties: [TextBox("title")]);
        var edited = await _build.StoredTypeAsync(pageType.Id);
        edited.CompositionIds = [hero.Id, hero.Id];
        edited.ContentProperties.Single().IsFromComposition = true;
        edited.ContentProperties.Add((await _build.StoredTypeAsync(hero.Id)).ContentProperties.Single());

        var dryRun = new SaveContentTypeParameters { ContentType = edited, ImpactOnly = true };
        var result = await _build.SaveTypeAsync(dryRun);

        Assert.True(result.Success, TestSite.Describe(result.Messages));
        Assert.Same(edited, dryRun.ContentType);
        Assert.Equal([hero.Id, hero.Id], edited.CompositionIds);
        Assert.Equal(2, edited.ContentProperties.Count);
        Assert.True(edited.ContentProperties[0].IsFromComposition);
    }

    // ZA-690: the type save staged the removals (read the values, drafts and blocks) before it opened its transaction,
    // so the read and the write were further apart than they need be
    [Fact]
    public async Task ZA690_a_type_save_reads_what_it_removes_inside_its_transaction()
    {
        var pageType = await _build.TypeAsync("page", properties: [TextBox("title"), TextBox("subtitle")]);
        await _build.SaveTreeOkAsync(await _build.NewAsync(pageType, "Home", ("title", "T"), ("subtitle", "S")));

        using var outside = new CommandCounter(_site, command =>
            command.CommandText.Contains("PropertyValues", StringComparison.OrdinalIgnoreCase) && command.Transaction == null);
        Assert.True((await _build.SaveTypeAsync(await WithoutAsync(pageType.Id, "subtitle"))).Success);

        Assert.True(outside.Seen > 0, "The counter saw none of the site's commands (ZA-701)");
        Assert.Equal(0, outside.Count);
    }

    private async Task<ContentType> WithoutAsync(Guid typeId, string alias)
    {
        var type = await _build.StoredTypeAsync(typeId);
        type.ContentProperties.RemoveAll(p => p.Alias == alias);
        return type;
    }

    private async Task<Guid> TagAsync(string name)
    {
        using var scope = _site.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<ITagService>()
            .SaveTagAsync(new SaveTagParameters { TagName = name }, Ct);
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        return result.Entity!.Id;
    }

    private Task<List<Guid>> TagLinksAsync(Guid itemId) =>
        _site.QueryDatabaseAsync(db => db.TagItems.AsNoTracking().Where(t => t.ItemId == itemId)
            .Select(t => t.TagId).ToListAsync(Ct));
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class CompositionRemovalTestsOnPostgreSql : CompositionRemovalTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class CompositionRemovalTestsOnSqlServer : CompositionRemovalTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
