using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Content.Services;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Tests.Infrastructure;
using static ZauberCMS.Core.Tests.Infrastructure.ContentBuilder;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>Roadmap RB.7: what uses an element type, its blocks counted by where they are.</summary>
public class ContentTypeUsageTests : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestSite _site = null!;
    private ContentBuilder _build = null!;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync();
        _build = new ContentBuilder(_site);
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task Element_type_usage_counts_live_draft_and_recycled_blocks()
    {
        var card = await _build.TypeAsync("card", isElementType: true, properties: [TextBox("title")]);
        var pageType = await _build.TypeAsync("page", properties: [BlockList("blocks")]);

        // Live: a page's saved values hold it
        var live = await _build.NewAsync(card, "Live");
        await _build.SaveTreeOkAsync(await _build.NewAsync(pageType, "Home", ("blocks", Ids(live))), live);

        // Draft only: a "Save only" added it
        var draftPage = await _build.NewAsync(pageType, "About", ("blocks", "[]"));
        await _build.SaveTreeOkAsync(draftPage);
        var draftBlock = await _build.NewAsync(card, "Draft");
        var draft = await _build.LoadAsync(draftPage.Id);
        SetValue(draft, "blocks", Ids(draftBlock));
        Assert.True((await _build.SaveTreeAsync(draft, [draftBlock], draftOnly: true)).Success);

        // Recycled: its page is in the recycle bin
        var recycledBlock = await _build.NewAsync(card, "Recycled");
        var recycledPage = await _build.NewAsync(pageType, "Old", ("blocks", Ids(recycledBlock)));
        await _build.SaveTreeOkAsync(recycledPage, recycledBlock);
        Assert.True((await _build.WithContentService(s => s.DeleteContentAsync(
            new DeleteContentParameters { ContentId = recycledPage.Id, MoveToRecycleBin = true }, Ct))).Success);

        // Unreached: its page's value no longer holds it
        var orphan = await _build.NewAsync(card, "Orphan");
        var orphanPage = await _build.NewAsync(pageType, "Emptied", ("blocks", Ids(orphan)));
        await _build.SaveTreeOkAsync(orphanPage, orphan);
        await _site.QueryDatabaseAsync(async db =>
        {
            (await db.ContentPropertyValues.SingleAsync(v => v.ContentId == orphanPage.Id, Ct)).Value = "[]";
            return await db.SaveChangesAsync(Ct);
        });

        var result = await _build.WithContentService(s => s.QueryContentTypesAsync(new QueryContentTypesParameters
        {
            Ids = [card.Id, pageType.Id], IncludeElementTypes = true, IncludeUsage = true
        }, Ct));

        var usage = result.Items.Single(t => t.Id == card.Id).Usage!;
        Assert.Equal((1, 1, 1, 1), (usage.LiveBlocks, usage.DraftBlocks, usage.RecycledBlocks, usage.UnreachedBlocks));
        Assert.Equal(0, usage.Pages);
        var pages = result.Items.Single(t => t.Id == pageType.Id).Usage!;
        Assert.Equal((4, 1), (pages.Pages, pages.RecycledPages));
    }

    // Found in review: the usage (and the element-type delete) ran one full scan of the stored values per unreached
    // block, and one load per nesting level per page
    [Fact]
    public async Task ZA_TBD_element_type_usage_reads_in_batches()
    {
        const int pageCount = 40;
        var card = await _build.TypeAsync("card", isElementType: true, properties: [TextBox("title")]);
        var pageType = await _build.TypeAsync("page", properties: [BlockList("blocks")]);
        var emptied = new List<Guid>();
        for (var i = 0; i < pageCount; i++)
        {
            var block = await _build.NewAsync(card, $"Card {i}");
            var page = await _build.NewAsync(pageType, $"Page {i}", ("blocks", Ids(block)));
            await _build.SaveTreeOkAsync(page, block);
            if (i % 2 == 0)
            {
                emptied.Add(page.Id);
            }
        }

        // Half of the blocks left unreached
        await _site.QueryDatabaseAsync(async db =>
        {
            foreach (var value in await db.ContentPropertyValues.Where(v => emptied.Contains(v.ContentId)).ToListAsync(Ct))
            {
                value.Value = "[]";
            }

            return await db.SaveChangesAsync(Ct);
        });

        using var commands = new CommandCounter(_site);
        var result = await _build.WithContentService(s => s.QueryContentTypesAsync(new QueryContentTypesParameters
        {
            Ids = [card.Id], OnlyElementTypes = true, IncludeUsage = true
        }, Ct));

        var usage = Assert.Single(result.Items).Usage!;
        Assert.Equal((pageCount / 2, pageCount / 2), (usage.LiveBlocks, usage.UnreachedBlocks));
        Assert.InRange(commands.Count, 1, 40);
    }

    // Found in review: walking a hundred pages at once kept every block's node with its values, live and draft, though
    // only the ids are used
    [Fact]
    public async Task ZA_TBD_walking_many_pages_keeps_only_the_ids()
    {
        var card = await _build.TypeAsync("card", isElementType: true, properties: [TextBox("title")]);
        var pageType = await _build.TypeAsync("page", properties: [BlockList("blocks")]);
        var block = await _build.NewAsync(card, "Card");
        var page = await _build.NewAsync(pageType, "Home", ("blocks", Ids(block)));
        await _build.SaveTreeOkAsync(page, block);

        using var scope = _site.CreateScope();
        var tree = new NestedContentTree(scope.ServiceProvider.GetRequiredService<IZauberDbContext>(),
            scope.ServiceProvider.GetRequiredService<ExtensionManager>(),
            Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance);
        var stored = await tree.LoadAsync([page.Id], Ct);
        var walk = (await tree.WalkManyAsync(stored.Values.ToList(), useStoredDrafts: false, Ct))[page.Id];

        Assert.Equal([block.Id], walk.Ids);
        Assert.Empty(walk.Nodes);
    }

    /// <summary>Counts the database commands the site's DbContexts run while it is alive.</summary>
    private sealed class CommandCounter : IObserver<System.Diagnostics.DiagnosticListener>,
        IObserver<KeyValuePair<string, object?>>, IDisposable
    {
        private readonly string? _connectionString;
        private readonly List<IDisposable> _subscriptions = [];
        private int _count;

        public CommandCounter(TestSite site)
        {
            _connectionString = site.Services.GetRequiredService<IConfiguration>()["Zauber:ConnectionString"];
            _subscriptions.Add(System.Diagnostics.DiagnosticListener.AllListeners.Subscribe(this));
        }

        public int Count => _count;

        public void OnNext(System.Diagnostics.DiagnosticListener value)
        {
            if (value.Name == DbLoggerCategory.Name)
            {
                lock (_subscriptions)
                {
                    _subscriptions.Add(value.Subscribe(this));
                }
            }
        }

        public void OnNext(KeyValuePair<string, object?> value)
        {
            if (value.Key == RelationalEventId.CommandExecuting.Name && value.Value is CommandEventData data &&
                data.Context?.Database.GetConnectionString() == _connectionString)
            {
                Interlocked.Increment(ref _count);
            }
        }

        public void OnError(Exception error)
        {
        }

        public void OnCompleted()
        {
        }

        public void Dispose()
        {
            lock (_subscriptions)
            {
                _subscriptions.ForEach(s => s.Dispose());
            }
        }
    }
}
