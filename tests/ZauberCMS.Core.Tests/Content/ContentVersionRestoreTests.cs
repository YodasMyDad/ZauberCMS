using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Tests.Infrastructure;
using static ZauberCMS.Core.Tests.Infrastructure.ContentBuilder;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>Roadmap RB.4 (COMP-6): restoring a version brings back every value a block has, its compositions' too.</summary>
public class ContentVersionRestoreTests : IAsyncLifetime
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
    public async Task Restoring_keeps_a_blocks_composition_values()
    {
        var seo = await _build.TypeAsync("seo", isComposition: true, properties: [TextBox("subtitle")]);
        var card = await _build.TypeAsync("card", isElementType: true, compositions: [seo], properties: [TextBox("title")]);
        var pageType = await _build.TypeAsync("page", properties: [BlockList("blocks")]);
        var block = await _build.NewAsync(card, "Card", ("title", "first title"), ("subtitle", "first subtitle"));
        var page = await _build.NewAsync(pageType, "Home", ("blocks", Ids(block)));
        await _build.SaveTreeOkAsync(page, block);
        var firstVersion = (await VersionsAsync(page.Id)).MinBy(v => v.VersionNumber)!;

        var edited = await _build.LoadAsync(block.Id);
        SetValue(edited, "title", "second title");
        SetValue(edited, "subtitle", "second subtitle");
        await _build.SaveTreeOkAsync(await _build.LoadAsync(page.Id), edited);

        var restore = await _build.WithVersioningService(s => s.PublishVersionAsync(
            new PublishContentVersionParameters { VersionId = firstVersion.Id }, Ct));

        Assert.True(restore.Success, TestSite.Describe(restore.Messages));
        var values = (await _build.StoredValuesAsync(block.Id)).ToDictionary(v => v.Alias, v => v.Value);
        Assert.Equal("first title", values["title"]);
        Assert.Equal("first subtitle", values["subtitle"]);
    }

    private async Task<List<ContentVersion>> VersionsAsync(Guid contentId) =>
        (await _build.WithVersioningService(s => s.GetContentVersionsAsync(
            new QueryContentVersionsParameters { ContentId = contentId }, Ct))).Items.ToList();
}
