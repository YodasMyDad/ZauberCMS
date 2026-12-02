using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Content.Services;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// The limits of a page's blocks (UI redesign R4.13; <see cref="BlockLimits"/>): a save over either is refused, and each
/// says its own. The depth message is the Block List editor's own where it adds no more ("Blocks can't be nested deeper
/// than 20 levels."); the size one names the page-wide cap. Before, one sentence named both limits whichever was hit.
/// </summary>
public class NestedContentTreeTests : IAsyncLifetime
{
    /// <summary>Overridden by the PostgreSQL and SQL Server copies of this class at the end of the file.</summary>
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestSite _site = null!;
    private ContentType _pageType = null!;
    private ContentType _blockType = null!;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);
        _pageType = await CreateTypeAsync("limitsPage", isElementType: false, BlockList("blocks"));
        _blockType = await CreateTypeAsync("limitsBlock", isElementType: true, BlockList("children"));
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task Depth_and_size_refusals_have_own_messages()
    {
        // The limits the tree walks are the public ones
        Assert.Equal(20, BlockLimits.MaxDepth);
        Assert.Equal(5000, BlockLimits.MaxBlocks);
        Assert.Equal(BlockLimits.MaxDepth, NestedContentTree.MaxDepth);
        Assert.Equal(BlockLimits.MaxBlocks, NestedContentTree.MaxBlocks);

        // One level too deep: 21 blocks, each inside the one before
        var chain = new List<ContentItem>();
        ContentItem? below = null;
        for (var level = BlockLimits.MaxDepth + 1; level >= 1; level--)
        {
            below = below == null ? NewBlock() : NewBlock(below);
            chain.Add(below);
        }

        var deep = await SaveTreeAsync(NewPage(below!), chain);
        Assert.False(deep.Success);
        Assert.Equal("Blocks can't be nested deeper than 20 levels.", Assert.Single(deep.Messages).Message);

        // One block too many, all on the page: the size message, which says nothing about levels
        var many = Enumerable.Range(0, BlockLimits.MaxBlocks + 1).Select(_ => NewBlock()).ToArray();
        var large = await SaveTreeAsync(NewPage(many), [.. many]);
        Assert.False(large.Success);
        var message = Assert.Single(large.Messages).Message;
        Assert.Equal("This page has more blocks than can be saved: at most 5000", message);
        Assert.DoesNotContain("level", message, StringComparison.OrdinalIgnoreCase);

        // At the limits it saves: 20 levels
        var fits = new List<ContentItem>();
        below = null;
        for (var level = BlockLimits.MaxDepth; level >= 1; level--)
        {
            below = below == null ? NewBlock() : NewBlock(below);
            fits.Add(below);
        }

        var saved = await SaveTreeAsync(NewPage(below!), fits);
        Assert.True(saved.Success, TestSite.Describe(saved.Messages));

        // At the size limit it passes: exactly 5,000 blocks on the page
        var exactMax = Enumerable.Range(0, BlockLimits.MaxBlocks).Select(_ => NewBlock()).ToArray();
        var atLimit = await WithContentService(s => s.SaveContentAsync(new SaveContentParameters
        {
            Content = NewPage(exactMax), Blocks = [.. exactMax], CheckBlocksOnly = true
        }, Ct));
        Assert.True(atLimit.Success, TestSite.Describe(atLimit.Messages));
    }

    private static PropertyType BlockList(string alias) => new()
    {
        Alias = alias, Name = alias,
        ComponentAlias = BlockListNestedContentReferenceProvider.BlockListEditorAlias,
        Component = "ZauberCMS.Components.Editors.BlockListEditorProperty"
    };

    private async Task<ContentType> CreateTypeAsync(string alias, bool isElementType, params PropertyType[] properties)
    {
        var result = await WithContentService(s => s.SaveContentTypeAsync(new SaveContentTypeParameters
        {
            ContentType = new ContentType
            {
                Name = alias, Alias = alias, AllowAtRoot = !isElementType, IsElementType = isElementType,
                ContentProperties = [.. properties]
            }
        }));
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        return result.Entity!;
    }

    private ContentItem NewPage(params ContentItem[] blocks)
    {
        var page = new ContentItem
        {
            Name = "Limits " + Guid.NewGuid().ToString("N")[..6], ContentTypeId = _pageType.Id,
            ContentTypeAlias = _pageType.Alias, IsRootContent = true, Published = true
        };
        AddValue(page, _pageType, "blocks", blocks);
        return page;
    }

    private ContentItem NewBlock(params ContentItem[] children)
    {
        var block = new ContentItem
        {
            Name = "Block", ContentTypeId = _blockType.Id, ContentTypeAlias = _blockType.Alias, IsNestedContent = true,
            Published = true
        };
        AddValue(block, _blockType, "children", children);
        return block;
    }

    private static void AddValue(ContentItem content, ContentType type, string alias, ContentItem[] items) =>
        content.PropertyData.Add(new ContentPropertyValue
        {
            ContentId = content.Id, Alias = alias,
            Value = JsonSerializer.Serialize(items.Select(x => x.Id).ToList()),
            ContentTypePropertyId = type.ContentProperties.Single(p => p.Alias == alias).Id
        });

    private Task<HandlerResult<ContentItem>> SaveTreeAsync(ContentItem root, List<ContentItem> blocks) =>
        WithContentService(s => s.SaveContentAsync(new SaveContentParameters { Content = root, Blocks = blocks }, Ct));

    private async Task<T> WithContentService<T>(Func<IContentService, Task<T>> call)
    {
        using var scope = _site.CreateScope();
        return await call(scope.ServiceProvider.GetRequiredService<IContentService>());
    }
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class NestedContentTreeTestsOnPostgreSql : NestedContentTreeTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class NestedContentTreeTestsOnSqlServer : NestedContentTreeTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
