using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;
using ContentItem = ZauberCMS.Core.Content.Models.Content;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Core.Tests.Shared;

/// <summary>
/// ZA-417 (Roadmap D320): a tree level's page around an item (Umbraco's tree "siblings"), so a tree can show and
/// select an item past its level's "Show more" (the 101st child) without loading every page before it. The item's
/// position is the one the level's pages give it: in the tree's order with its ties, without binned items or blocks,
/// in the recycle bin's order there.
/// </summary>
public class TreeLevelTargetTests : IAsyncLifetime
{
    /// <summary>Overridden by the PostgreSQL and SQL Server copies of this class at the end of the file.</summary>
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private TestSite _site = null!;
    private ContentType _pageType = null!;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);
        _pageType = await _site.CreateContentTypeAsync("page");
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ZA417_the_101st_child_is_found_at_its_position_and_the_page_around_it_is_the_tree_s_pages()
    {
        var parent = await _site.CreateContentAsync(_pageType, "News");
        var children = await AddChildrenAsync(parent.Id, 250);
        var hundredAndFirst = children[100];
        var target = children[150];

        var at = await ContentLevelAsync(new ContentTreeLevelParameters { ParentId = parent.Id, TargetId = hundredAndFirst.Id });
        var around = await ContentLevelAsync(new ContentTreeLevelParameters
        {
            ParentId = parent.Id, TargetId = target.Id, Before = 50, After = 49
        });
        var pages = await ContentLevelAsync(new ContentTreeLevelParameters { ParentId = parent.Id, Take = 1000 });

        // Just the item, and how many come before it
        Assert.Equal((100, 250), (at.Skip, at.TotalItems));
        Assert.Equal([hundredAndFirst.Id], at.Items.Select(x => x.Id));
        // The page from 50 before it to 49 after it, as the tree's pages have them
        Assert.Equal((100, 250, true), (around.Skip, around.TotalItems, around.HasMore));
        Assert.Equal(pages.Items.Skip(100).Take(100).Select(x => x.Id), around.Items.Select(x => x.Id));
        Assert.Equal(target.Id, around.Items[50].Id);
        Assert.All(around.Items, x => Assert.NotNull(x.ContentType));
        Assert.Equal((100, true), (TreeLoadMore.Before(around, parent.Id)!.Skip, TreeLoadMore.Before(around, parent.Id)!.Previous));
        Assert.Equal(200, TreeLoadMore.After(around, parent.Id)!.Skip);
    }

    [Fact]
    public async Task ZA417_the_page_around_an_item_stops_at_the_ends_of_its_level()
    {
        var parent = await _site.CreateContentAsync(_pageType, "News");
        var children = await AddChildrenAsync(parent.Id, 120);

        var nearStart = await ContentLevelAsync(new ContentTreeLevelParameters
        {
            ParentId = parent.Id, TargetId = children[10].Id, Before = 50, After = 49
        });
        var nearEnd = await ContentLevelAsync(new ContentTreeLevelParameters
        {
            ParentId = parent.Id, TargetId = children[115].Id, Before = 50, After = 49
        });

        Assert.Equal((0, 60, true), (nearStart.Skip, nearStart.Items.Count, nearStart.HasMore));
        Assert.Equal(children.Take(60).Select(x => x.Id), nearStart.Items.Select(x => x.Id));
        Assert.Null(TreeLoadMore.Before(nearStart, parent.Id));
        Assert.Equal((65, 55, false, 120), (nearEnd.Skip, nearEnd.Items.Count, nearEnd.HasMore, nearEnd.TotalItems));
        Assert.Equal(children.Skip(65).Select(x => x.Id), nearEnd.Items.Select(x => x.Id));
        Assert.Null(TreeLoadMore.After(nearEnd, parent.Id));
    }

    [Fact]
    public async Task ZA417_ties_in_the_sort_order_give_each_item_the_position_the_pages_give_it()
    {
        // Every child with one sort order and one creation time: the tree orders them by id, as each database does
        var parent = await _site.CreateContentAsync(_pageType, "News");
        var created = DateTime.UtcNow.AddDays(-1);
        await AddChildrenAsync(parent.Id, 30, sortOrder: _ => 7, created: _ => created);
        await AddChildrenAsync(parent.Id, 30, sortOrder: i => i % 3, created: i => created.AddMinutes(i % 2));

        var pages = await ContentLevelAsync(new ContentTreeLevelParameters { ParentId = parent.Id, Take = 1000 });
        var positions = new List<int>();
        foreach (var item in pages.Items)
        {
            positions.Add((await ContentLevelAsync(new ContentTreeLevelParameters { ParentId = parent.Id, TargetId = item.Id })).Skip);
        }

        Assert.Equal(60, pages.Items.Count);
        Assert.Equal(Enumerable.Range(0, 60), positions);
    }

    [Fact]
    public async Task ZA417_binned_pages_and_blocks_are_not_counted_and_a_binned_page_is_found_in_the_bin()
    {
        var parent = await _site.CreateContentAsync(_pageType, "News");
        var children = await AddChildrenAsync(parent.Id, 130);
        // Ten binned before it and a block among them: the item is the 111th of what the tree shows
        var binned = children.Take(10).Select(x => x.Id).ToList();
        await _site.QueryDatabaseAsync(async db =>
        {
            foreach (var row in await db.Contents.Where(x => binned.Contains(x.Id)).ToListAsync(Ct))
            {
                row.Deleted = true;
                row.DateUpdated = DateTime.UtcNow;
            }

            db.Contents.Add(new ContentItem
            {
                Name = "Block", ContentTypeId = _pageType.Id, ContentTypeAlias = _pageType.Alias, ParentId = parent.Id,
                IsNestedContent = true, SortOrder = 5, Published = true
            });
            return await db.SaveChangesAsync(Ct);
        });
        var target = children[120];

        var live = await ContentLevelAsync(new ContentTreeLevelParameters { ParentId = parent.Id, TargetId = target.Id });
        var binnedInLive = await ContentLevelAsync(new ContentTreeLevelParameters { ParentId = parent.Id, TargetId = binned[3], Before = 5, After = 5 });
        // A page binned from a live parent is at the top of the bin
        var inBin = await ContentLevelAsync(new ContentTreeLevelParameters { InRecycleBin = true, TargetId = binned[3] });
        var bin = await ContentLevelAsync(new ContentTreeLevelParameters { InRecycleBin = true, Take = 1000 });

        Assert.Equal((110, 120), (live.Skip, live.TotalItems));
        Assert.Equal([target.Id], live.Items.Select(x => x.Id));
        Assert.Empty(binnedInLive.Items);
        Assert.Equal(120, binnedInLive.TotalItems);
        Assert.Equal([binned[3]], inBin.Items.Select(x => x.Id));
        Assert.Equal(bin.Items.FindIndex(x => x.Id == binned[3]), inBin.Skip);
        Assert.Equal(10, inBin.TotalItems);
    }

    [Fact]
    public async Task ZA417_an_item_of_another_level_gives_no_items_and_a_list_of_ids_is_not_paged_around_one()
    {
        var parent = await _site.CreateContentAsync(_pageType, "News");
        var other = await _site.CreateContentAsync(_pageType, "Events");
        var children = await AddChildrenAsync(parent.Id, 5);

        var elsewhere = await ContentLevelAsync(new ContentTreeLevelParameters { ParentId = other.Id, TargetId = children[2].Id });
        var roots = await ContentLevelAsync(new ContentTreeLevelParameters { TargetId = parent.Id, Before = 1, After = 1 });
        var given = await ContentLevelAsync(new ContentTreeLevelParameters
        {
            Ids = [children[1].Id, children[3].Id], Take = 2, TargetId = children[3].Id
        });

        Assert.Empty(elsewhere.Items);
        Assert.Equal(0, elsewhere.TotalItems);
        // The root pages are a level too
        Assert.Equal(0, roots.Skip);
        Assert.Equal([parent.Id, other.Id], roots.Items.Select(x => x.Id));
        Assert.Equal([children[1].Id, children[3].Id], given.Items.Select(x => x.Id));
        Assert.Equal(0, given.Skip);
    }

    [Fact]
    public async Task ZA417_a_media_item_is_found_in_its_folder_s_name_order_with_names_that_sort_alike_and_the_type_filter()
    {
        var folder = new MediaItem { Name = "Photos", MediaType = MediaType.Folder };
        var items = new List<MediaItem>();
        for (var i = 0; i < 140; i++)
        {
            // Each name three times, once in another case: ties of the name are in the id's order
            var name = i % 3 == 2 ? $"photo {i / 3:000}" : $"Photo {i / 3:000}";
            items.Add(new MediaItem { Name = name, MediaType = i % 10 == 0 ? MediaType.Document : MediaType.Image, ParentId = folder.Id });
        }

        items.Add(new MediaItem { Name = "Photo 001", MediaType = MediaType.Image, ParentId = folder.Id, Deleted = true });
        await _site.QueryDatabaseAsync(async db =>
        {
            db.Medias.Add(folder);
            db.Medias.AddRange(items);
            return await db.SaveChangesAsync(Ct);
        });

        var pages = await MediaLevelAsync(new MediaTreeLevelParameters { ParentId = folder.Id, Take = 1000 });
        var images = await MediaLevelAsync(new MediaTreeLevelParameters { ParentId = folder.Id, Take = 1000, MediaTypes = [MediaType.Image] });
        var positions = new List<int>();
        foreach (var item in pages.Items)
        {
            positions.Add((await MediaLevelAsync(new MediaTreeLevelParameters { ParentId = folder.Id, TargetId = item.Id })).Skip);
        }

        var image = images.Items[110];
        var imageAt = await MediaLevelAsync(new MediaTreeLevelParameters
        {
            ParentId = folder.Id, TargetId = image.Id, MediaTypes = [MediaType.Image], Before = 2, After = 2
        });
        var document = items.First(x => x.MediaType == MediaType.Document);
        var documentInImages = await MediaLevelAsync(new MediaTreeLevelParameters
        {
            ParentId = folder.Id, TargetId = document.Id, MediaTypes = [MediaType.Image]
        });
        var binned = await MediaLevelAsync(new MediaTreeLevelParameters { ParentId = folder.Id, TargetId = items[^1].Id });

        Assert.Equal(140, pages.Items.Count);
        Assert.Equal(Enumerable.Range(0, 140), positions);
        Assert.Equal((108, 126), (imageAt.Skip, imageAt.TotalItems));
        Assert.Equal(images.Items.Skip(108).Take(5).Select(x => x.Id), imageAt.Items.Select(x => x.Id));
        Assert.Empty(documentInImages.Items);
        Assert.Empty(binned.Items);
    }

    [Fact]
    public async Task ZA417_the_media_bin_s_top_is_in_its_newest_first_order()
    {
        var now = DateTime.UtcNow;
        var binned = Enumerable.Range(0, 12).Select(i => new MediaItem
        {
            Name = $"Binned {i}", MediaType = MediaType.Image, Deleted = true, DateUpdated = now.AddMinutes(-(i % 4))
        }).ToList();
        await _site.QueryDatabaseAsync(async db =>
        {
            db.Medias.AddRange(binned);
            return await db.SaveChangesAsync(Ct);
        });

        var bin = await MediaLevelAsync(new MediaTreeLevelParameters { InRecycleBin = true, Take = 1000 });
        var positions = new List<int>();
        foreach (var item in bin.Items)
        {
            positions.Add((await MediaLevelAsync(new MediaTreeLevelParameters { InRecycleBin = true, TargetId = item.Id })).Skip);
        }

        Assert.Equal(Enumerable.Range(0, 12), positions);
    }

    // ZP-181 (Roadmap D411): a plugin's own EF Core query on its own table answers the tree's TargetId with the public
    // TreeLevelTarget, so each product is at the position the query's pages give it, with names that tie (in all but
    // case, or outright) left to the database's collation and GUID order
    [Fact]
    public async Task ZP181_a_plugin_query_finds_each_product_at_the_position_its_pages_give_it()
    {
        var factory = await CreateProductsFactoryAsync();
        await using var db = await factory.CreateDbContextAsync(Ct);
        var rows = Enumerable.Range(0, 60).Select(i => new PluginProduct
        {
            Name = (i % 4) switch { 0 => $"apple {i / 8}", 1 => $"Apple {i / 8}", 2 => "Pear", _ => $"fig {i % 3}" },
            Archived = i % 10 == 9
        }).ToList();
        db.Products.AddRange(rows);
        await db.SaveChangesAsync(Ct);
        var query = new ExampleProductQuery(factory);

        var pages = await query.GetPageAsync(0, 1000, null);
        var positions = new List<int>();
        foreach (var product in pages.Items)
        {
            var found = await query.GetPageAsync(0, 0, product.Id);
            Assert.Equal([product.Id], found.Items.Select(p => p.Id));
            Assert.Equal(54, found.Total);
            positions.Add(found.Skip);
            // The page of one at that position is the product, as "Show more" and a page around it read it
            Assert.Equal(product.Id, Assert.Single((await query.GetPageAsync(found.Skip, 1, null)).Items).Id);
        }

        Assert.Equal(54, pages.Items.Count);
        Assert.Equal(Enumerable.Range(0, 54), positions);
        // An archived product is not in the level
        var archived = await query.GetPageAsync(0, 0, rows[9].Id);
        Assert.Equal((0, 0, 54), (archived.Items.Count, archived.Skip, archived.Total));
        Assert.Equal(-1, await TreeLevelTarget.IndexOfAsync(db.Products.OrderBy(p => p.Name).ThenBy(p => p.Id)
            .Where(p => !p.Archived).Select(p => p.Id), rows[9].Id, Ct));
    }

    // The example tree asks its query again before an answer is in (its first follow while the first page loads, "Show
    // more" during a follow): the query takes a context per call, as a DbContext runs one query at a time
    [Fact]
    public async Task ZP181_the_plugin_query_answers_calls_made_at_once()
    {
        var factory = await CreateProductsFactoryAsync();
        await using (var db = await factory.CreateDbContextAsync(Ct))
        {
            db.Products.AddRange(Enumerable.Range(0, 300).Select(i => new PluginProduct { Name = $"Product {i:000}" }));
            await db.SaveChangesAsync(Ct);
        }

        var query = new ExampleProductQuery(factory);
        var target = (await query.GetPageAsync(250, 1, null)).Items[0];

        var answers = await Task.WhenAll(query.GetPageAsync(0, 100, null), query.GetPageAsync(0, 0, target.Id),
            query.GetPageAsync(100, 100, null), query.GetPageAsync(200, 100, null));

        Assert.Equal([100, 1, 100, 100], answers.Select(a => a.Items.Count));
        Assert.Equal(250, answers[1].Skip);
    }

    // ---- helpers ----

    // A plugin's DbContext factory on the test site's database, with its table made there (a plugin makes its own
    // with its own migrations)
    private async Task<IDbContextFactory<ProductsDbContext>> CreateProductsFactoryAsync()
    {
        var connectionString = await _site.QueryDatabaseAsync(db => Task.FromResult(db.Database.GetConnectionString()!));
        var options = new DbContextOptionsBuilder<ProductsDbContext>();
        _ = DatabaseProvider switch
        {
            TestSite.PostgreSqlProvider => options.UseNpgsql(connectionString),
            TestSite.SqlServerProvider => options.UseSqlServer(connectionString),
            _ => options.UseSqlite(connectionString)
        };
        var factory = new PooledDbContextFactory<ProductsDbContext>(options.Options);
        await using var products = await factory.CreateDbContextAsync(Ct);
        await products.GetService<IRelationalDatabaseCreator>().CreateTablesAsync(Ct);
        return factory;
    }

    // Children added straight to the database, in sort order unless told otherwise (the save service would take a
    // second for each of hundreds)
    private async Task<List<ContentItem>> AddChildrenAsync(Guid parentId, int count, Func<int, int>? sortOrder = null,
        Func<int, DateTime>? created = null)
    {
        var start = DateTime.UtcNow.AddDays(-2);
        var rows = Enumerable.Range(0, count).Select(i => new ContentItem
        {
            Name = $"Item {i:000}",
            ContentTypeId = _pageType.Id,
            ContentTypeAlias = _pageType.Alias,
            ParentId = parentId,
            SortOrder = sortOrder?.Invoke(i) ?? i,
            DateCreated = created?.Invoke(i) ?? start.AddSeconds(i),
            Published = true
        }).ToList();
        await _site.QueryDatabaseAsync(async db =>
        {
            db.Contents.AddRange(rows);
            return await db.SaveChangesAsync(Ct);
        });
        return rows;
    }

    private async Task<TreeLevel<ContentItem>> ContentLevelAsync(ContentTreeLevelParameters parameters)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IContentService>().GetContentTreeLevelAsync(parameters, Ct);
    }

    private async Task<TreeLevel<MediaItem>> MediaLevelAsync(MediaTreeLevelParameters parameters)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IMediaService>().GetMediaTreeLevelAsync(parameters, Ct);
    }
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class TreeLevelTargetTestsOnPostgreSql : TreeLevelTargetTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class TreeLevelTargetTestsOnSqlServer : TreeLevelTargetTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}

/// <summary>ZP-181 (Roadmap D411): the position read's contract as a public helper, and the docs' example query.</summary>
public class TreeLevelTargetContractTests
{
    [Fact]
    public async Task ZP181_the_position_read_refuses_no_query_and_a_query_ef_core_does_not_run()
    {
        var ct = TestContext.Current.CancellationToken;

        await Assert.ThrowsAsync<ArgumentNullException>(() => TreeLevelTarget.IndexOfAsync(null!, Guid.NewGuid(), ct));
        // An in-memory list is no level query: EF Core says so rather than the tree reading it on the circuit's thread
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            TreeLevelTarget.IndexOfAsync(new[] { Guid.NewGuid() }.AsQueryable(), Guid.NewGuid(), ct));
    }

    // The query in Docs/AdminUI.md "Tree data" is the code the tests above run on each database, line for line
    [Fact]
    public void ZP181_the_docs_query_is_the_tested_one()
    {
        var root = RepositoryRoot();
        var docs = File.ReadAllLines(Path.Combine(root, "Docs", "AdminUI.md"));
        var example = Array.FindIndex(docs, l => l.Contains("TreeLevelTarget.IndexOfAsync(ordered.Select(", StringComparison.Ordinal));
        var start = Array.FindLastIndex(docs, example, l => l == "```csharp");
        var end = Array.FindIndex(docs, example, l => l == "```");
        var source = File.ReadAllLines(Path.Combine(root, "tests", "ZauberCMS.Core.Tests", "Shared", "ExampleProductQuery.cs"));
        var from = Array.FindIndex(source, l => l.Contains("// ---- the docs' query ----", StringComparison.Ordinal));

        Assert.True(example > 0 && start > 0 && end > example && from > 0);
        Assert.Equal(source[(from + 2)..^1].Select(Unindent), docs[(start + 1)..end]);

        static string Unindent(string line) => line.StartsWith("    ", StringComparison.Ordinal) ? line[4..] : line;
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ZauberCMS.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("ZauberCMS.sln not found above the test output.");
    }
}
