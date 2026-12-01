using Microsoft.EntityFrameworkCore;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Tests.Infrastructure;
using static ZauberCMS.Core.Tests.Infrastructure.ContentBuilder;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// Roadmap RB.1 (COMP-1, COMP-2, COMP-11; GitHub #86): an element type delete decides by reachability. Blocks a page
/// reaches (live, through its draft, or from the recycle bin) refuse it and are named with their page's state; blocks
/// nothing reaches go with the type. Runs on SQLite here and on PostgreSQL and SQL Server in the classes at the end.
/// </summary>
public class ElementTypeDeleteTests : IAsyncLifetime
{
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestSite _site = null!;
    private ContentBuilder _build = null!;
    private ContentType _card = null!;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);
        _build = new ContentBuilder(_site);
        _card = await _build.TypeAsync("card", isElementType: true, properties: [TextBox("title")]);
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task Blocks_only_a_removed_composition_reached_do_not_block_the_delete()
    {
        var hero = await _build.TypeAsync("hero", isComposition: true, properties: [BlockList("heroBlocks")]);
        var pageType = await _build.TypeAsync("page", compositions: [hero]);
        var block = await _build.NewAsync(_card, "Card", ("title", "In the hero"));
        var page = await _build.NewAsync(pageType, "Home", ("heroBlocks", Ids(block)));
        await _build.SaveTreeOkAsync(page, block);
        // The composition taken off the type by a save from before RB.5: the page's value stays, nothing reaches it
        await _site.QueryDatabaseAsync(async db =>
        {
            var stored = await db.ContentTypes.SingleAsync(x => x.Id == pageType.Id, Ct);
            stored.CompositionIds = [];
            return await db.SaveChangesAsync(Ct);
        });

        var deleted = await _build.DeleteTypeAsync(_card.Id);

        Assert.True(deleted.Success, TestSite.Describe(deleted.Messages));
        Assert.False(await _build.ExistsAsync(block.Id));
        Assert.Empty(await _build.StoredValuesAsync(block.Id));
        Assert.True(await _build.ExistsAsync(page.Id));
    }

    [Fact]
    public async Task A_block_only_a_page_draft_reaches_blocks_the_delete()
    {
        var pageType = await _build.TypeAsync("page", properties: [BlockList("blocks")]);
        var page = await _build.NewAsync(pageType, "Home", ("blocks", "[]"));
        await _build.SaveTreeOkAsync(page);
        var block = await _build.NewAsync(_card, "Card", ("title", "Draft only"));
        var draft = await _build.LoadAsync(page.Id);
        SetValue(draft, "blocks", Ids(block));
        var saved = await _build.SaveTreeAsync(draft, [block], draftOnly: true);
        Assert.True(saved.Success, TestSite.Describe(saved.Messages));

        var deleted = await _build.DeleteTypeAsync(_card.Id);

        Assert.False(deleted.Success);
        Assert.Contains("Home (draft)", Assert.Single(deleted.Messages).Message, StringComparison.Ordinal);
        Assert.True(await _build.ExistsAsync(block.Id));
        Assert.NotNull(await _build.StoredTypeAsync(_card.Id));
    }

    [Fact]
    public async Task A_block_inside_an_unreachable_block_is_purged()
    {
        var section = await _build.TypeAsync("section", isElementType: true, properties: [BlockList("items")]);
        var pageType = await _build.TypeAsync("page", properties: [BlockList("blocks")]);
        var inner = await _build.NewAsync(_card, "Card", ("title", "Inside"));
        var outer = await _build.NewAsync(section, "Section", ("items", Ids(inner)));
        var page = await _build.NewAsync(pageType, "Home", ("blocks", Ids(outer)));
        await _build.SaveTreeOkAsync(page, outer, inner);
        // The section left unreached (its list's value emptied outside the editor): its value still names the card
        await _site.QueryDatabaseAsync(async db =>
        {
            var value = await db.ContentPropertyValues.SingleAsync(v => v.ContentId == page.Id, Ct);
            value.Value = "[]";
            return await db.SaveChangesAsync(Ct);
        });

        var deleted = await _build.DeleteTypeAsync(_card.Id);

        Assert.True(deleted.Success, TestSite.Describe(deleted.Messages));
        Assert.False(await _build.ExistsAsync(inner.Id));
        Assert.Empty(await _build.StoredValuesAsync(inner.Id));
    }

    [Fact]
    public async Task A_recycled_pages_block_blocks_the_delete_and_says_recycle_bin()
    {
        var (page, block) = await PageWithCardAsync("Old page");
        var recycled = await _build.WithContentService(s => s.DeleteContentAsync(
            new DeleteContentParameters { ContentId = page.Id, MoveToRecycleBin = true }, Ct));
        Assert.True(recycled.Success, TestSite.Describe(recycled.Messages));

        var deleted = await _build.DeleteTypeAsync(_card.Id);

        Assert.False(deleted.Success);
        Assert.Contains("Old page (recycle bin)", Assert.Single(deleted.Messages).Message, StringComparison.Ordinal);
        Assert.True(await _build.ExistsAsync(block.Id));
    }

    [Fact]
    public async Task Live_blocks_on_many_pages_name_the_first_five_and_count_the_rest()
    {
        for (var i = 1; i <= 7; i++)
        {
            await PageWithCardAsync($"Page {i}");
        }

        var deleted = await _build.DeleteTypeAsync(_card.Id);

        Assert.False(deleted.Success);
        var message = Assert.Single(deleted.Messages).Message;
        Assert.Contains("7 pages", message, StringComparison.Ordinal);
        Assert.Contains("Page 1 (live)", message, StringComparison.Ordinal);
        Assert.Contains("and 2 more", message, StringComparison.Ordinal);
    }

    // Found in the PB review: a page whose stored tree is deeper than the walk goes (data saved before the limits) had
    // its blocks past the limit taken for unreached, and the delete deleted them
    [Fact]
    public async Task ZA664_a_block_past_the_nesting_limit_counts_as_reached()
    {
        var section = await _build.TypeAsync("section", isElementType: true, properties: [BlockList("items")]);
        var pageType = await _build.TypeAsync("page", properties: [BlockList("blocks")]);
        // As deep as a save allows, then one level more written straight to the database
        var sections = new List<ContentItem>();
        ContentItem? below = null;
        for (var level = NestedContentTreeMaxDepth - 1; level >= 0; level--)
        {
            below = await _build.NewAsync(section, $"Level {level}", ("items", below == null ? "[]" : Ids(below)));
            sections.Insert(0, below);
        }

        var page = await _build.NewAsync(pageType, "Deep", ("blocks", Ids(sections[0])));
        await _build.SaveTreeOkAsync(page, [.. sections]);
        var deepest = sections[^1];
        var card = await _build.NewAsync(_card, "Past the limit", ("title", "Deep"));
        card.RelatedContentId = deepest.Id;
        await _site.QueryDatabaseAsync(async db =>
        {
            db.Contents.Add(card);
            (await db.ContentPropertyValues.SingleAsync(v => v.ContentId == deepest.Id, Ct)).Value = Ids(card);
            return await db.SaveChangesAsync(Ct);
        });

        var deleted = await _build.DeleteTypeAsync(_card.Id);

        Assert.False(deleted.Success);
        Assert.Contains("Deep (live)", Assert.Single(deleted.Messages).Message, StringComparison.Ordinal);
        Assert.True(await _build.ExistsAsync(card.Id));
    }

    // Found in review: the climb from a block to its page stopped two levels past the limit, so a block deeper than
    // that found no page, counted as unreached and was deleted
    [Fact]
    public async Task ZA672_a_block_far_past_the_nesting_limit_counts_as_reached()
    {
        var section = await _build.TypeAsync("section", isElementType: true, properties: [BlockList("items")]);
        var pageType = await _build.TypeAsync("page", properties: [BlockList("blocks")]);
        var sections = new List<ContentItem>();
        ContentItem? below = null;
        for (var level = NestedContentTreeMaxDepth - 1; level >= 0; level--)
        {
            below = await _build.NewAsync(section, $"Level {level}", ("items", below == null ? "[]" : Ids(below)));
            sections.Insert(0, below);
        }

        await _build.SaveTreeOkAsync(await _build.NewAsync(pageType, "Deep", ("blocks", Ids(sections[0]))),
            [.. sections]);
        // Two more sections and a card below them, written straight to the database
        var extra = new[]
        {
            await _build.NewAsync(section, "Level 20", ("items", "[]")),
            await _build.NewAsync(section, "Level 21", ("items", "[]"))
        };
        var card = await _build.NewAsync(_card, "Far past the limit", ("title", "Deep"));
        var chain = new List<ContentItem>([sections[^1], .. extra, card]);
        await _site.QueryDatabaseAsync(async db =>
        {
            for (var i = 1; i < chain.Count; i++)
            {
                chain[i].RelatedContentId = chain[i - 1].Id;
                db.Contents.Add(chain[i]);
            }

            for (var i = 0; i < chain.Count - 1; i++)
            {
                var parentId = chain[i].Id;
                var items = chain[i].PropertyData.Single(v => v.Alias == "items");
                var stored = await db.ContentPropertyValues.SingleOrDefaultAsync(v => v.Id == items.Id, Ct);
                if (stored != null)
                {
                    stored.Value = Ids(chain[i + 1]);
                }
                else
                {
                    items.Value = Ids(chain[i + 1]);
                }
            }

            return await db.SaveChangesAsync(Ct);
        });

        var deleted = await _build.DeleteTypeAsync(_card.Id);

        Assert.False(deleted.Success);
        Assert.True(await _build.ExistsAsync(card.Id));
    }

    // Found in review: the values naming a block were matched case-sensitively in memory (and in SQL on PostgreSQL and
    // SQLite), so a value holding the block's id in upper case was not taken for its holder, and the block was purged
    [Fact]
    public async Task ZA681_a_value_holding_a_blocks_id_in_upper_case_still_holds_it()
    {
        var (page, block) = await PageWithCardAsync("Home");
        // Stored by older code: the id in upper case, and no parent on the block to climb from
        await _site.QueryDatabaseAsync(async db =>
        {
            (await db.ContentPropertyValues.SingleAsync(v => v.ContentId == page.Id, Ct)).Value =
                $"[\"{block.Id.ToString().ToUpperInvariant()}\"]";
            (await db.Contents.SingleAsync(c => c.Id == block.Id, Ct)).RelatedContentId = null;
            return await db.SaveChangesAsync(Ct);
        });

        var deleted = await _build.DeleteTypeAsync(_card.Id);

        Assert.False(deleted.Success);
        Assert.True(await _build.ExistsAsync(block.Id));
    }

    // The climb counts its steps instead of keeping the items each block passed (ZA-682): a chain that comes back on
    // itself still ends, and its blocks, which no page reaches, go with the type
    [Fact]
    public async Task ZA682_blocks_whose_parents_form_a_loop_are_purged()
    {
        var first = await _build.NewAsync(_card, "First", ("title", "A"));
        var second = await _build.NewAsync(_card, "Second", ("title", "B"));
        first.RelatedContentId = second.Id;
        second.RelatedContentId = first.Id;
        await _site.QueryDatabaseAsync(async db =>
        {
            db.Contents.AddRange(first, second);
            return await db.SaveChangesAsync(Ct);
        });

        var deleted = await _build.DeleteTypeAsync(_card.Id);

        Assert.True(deleted.Success, TestSite.Describe(deleted.Messages));
        Assert.False(await _build.ExistsAsync(first.Id));
        Assert.False(await _build.ExistsAsync(second.Id));
    }

    // ZA-691: the lookup of the values naming an unreached block wrapped the value in LOWER() in each of its chunk's
    // terms; it looks for the id as written lower and upper case instead
    [Fact]
    public async Task ZA691_the_lookup_of_values_naming_a_block_runs_no_lower()
    {
        var (page, block) = await PageWithCardAsync("Home");
        await _site.QueryDatabaseAsync(async db =>
        {
            (await db.ContentPropertyValues.SingleAsync(v => v.ContentId == page.Id, Ct)).Value =
                $"[\"{block.Id.ToString().ToUpperInvariant()}\"]";
            (await db.Contents.SingleAsync(c => c.Id == block.Id, Ct)).RelatedContentId = null;
            return await db.SaveChangesAsync(Ct);
        });

        using var lowered = new CommandCounter(_site, command =>
            command.CommandText.Contains("lower(", StringComparison.OrdinalIgnoreCase));
        var deleted = await _build.DeleteTypeAsync(_card.Id);

        Assert.False(deleted.Success);
        Assert.True(lowered.Seen > 0, "The counter saw none of the site's commands (ZA-701)");
        Assert.Equal(0, lowered.Count);
    }

    private const int NestedContentTreeMaxDepth = 20;

    private async Task<(ContentItem Page, ContentItem Block)> PageWithCardAsync(string name)
    {
        var pageType = await _site.QueryDatabaseAsync(db => db.ContentTypes.AsNoTracking()
                           .FirstOrDefaultAsync(x => x.Alias == "page", Ct))
                       ?? await _build.TypeAsync("page", properties: [BlockList("blocks")]);
        var block = await _build.NewAsync(_card, "Card", ("title", name));
        var page = await _build.NewAsync(pageType, name, ("blocks", Ids(block)));
        await _build.SaveTreeOkAsync(page, block);
        return (page, block);
    }
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class ElementTypeDeleteTestsOnPostgreSql : ElementTypeDeleteTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class ElementTypeDeleteTestsOnSqlServer : ElementTypeDeleteTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
