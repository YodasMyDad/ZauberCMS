using Microsoft.EntityFrameworkCore;
using ZauberCMS.Core.Content.Parameters;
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
}
