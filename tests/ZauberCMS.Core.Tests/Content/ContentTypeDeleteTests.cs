using System.Text.Json;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;
using static ZauberCMS.Core.Tests.Infrastructure.ContentBuilder;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// Roadmap RB.6 (COMP-9): deleting a type takes it out of what other types allow, in the same change, as Umbraco's
/// delete removes its allowed-child rows.
/// </summary>
public class ContentTypeDeleteTests : IAsyncLifetime
{
    private TestSite _site = null!;
    private ContentBuilder _build = null!;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync();
        _build = new ContentBuilder(_site);
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task Deleting_a_type_removes_it_from_allowed_children_and_block_list_settings()
    {
        var card = await _build.TypeAsync("card", isElementType: true, properties: [TextBox("title")]);
        var quote = await _build.TypeAsync("quote", isElementType: true, properties: [TextBox("text")]);
        var article = await _build.TypeAsync("article");
        var event_ = await _build.TypeAsync("event");
        var picker = new PropertyType
        {
            Alias = "related", Name = "related", ComponentAlias = "ZauberCMS.ContentPicker",
            Component = "ZauberCMS.Components.Editors.ContentPicker",
            Settings = JsonSerializer.Serialize(new
            {
                MaxAllowed = 3, AllowedContentTypes = new[] { article.Id, event_.Id }, OnlyRootContent = false
            })
        };
        var home = await _build.StoredTypeAsync((await _build.TypeAsync("home",
            properties: [BlockList("blocks", card.Id, quote.Id), picker])).Id);
        home.AllowedChildContentTypes = [article.Id, event_.Id];
        Assert.True((await _build.SaveTypeAsync(home)).Success);

        var deletedCard = await _build.DeleteTypeAsync(card.Id);
        var deletedArticle = await _build.DeleteTypeAsync(article.Id);

        Assert.True(deletedCard.Success, TestSite.Describe(deletedCard.Messages));
        Assert.True(deletedArticle.Success, TestSite.Describe(deletedArticle.Messages));
        var stored = await _build.StoredTypeAsync(home.Id);
        Assert.Equal([event_.Id], stored.AllowedChildContentTypes);
        Assert.Equal([quote.Id], Ids(stored, "blocks", "AllowedElementTypeIds"));
        Assert.Equal([event_.Id], Ids(stored, "related", "AllowedContentTypes"));
        // The rest of the settings stay as they were
        using var related = JsonDocument.Parse(stored.ContentProperties.Single(p => p.Alias == "related").Settings!);
        Assert.Equal(3, related.RootElement.GetProperty("MaxAllowed").GetInt32());
    }

    // R4.10c: the Block List's Blocks rows (an element type and its settings type each)
    [Fact]
    public async Task Deleting_a_type_removes_its_block_list_blocks_row_and_clears_it_as_a_settings_type()
    {
        var card = await _build.TypeAsync("card", isElementType: true, properties: [TextBox("title")]);
        var quote = await _build.TypeAsync("quote", isElementType: true, properties: [TextBox("text")]);
        var look = await _build.TypeAsync("look", isElementType: true, properties: [TextBox("colour")]);
        var list = BlockList("blocks");
        list.Settings = JsonSerializer.Serialize(new
        {
            Blocks = new object[]
            {
                new { ElementTypeId = card.Id, SettingsElementTypeId = (Guid?)look.Id },
                new { ElementTypeId = quote.Id, SettingsElementTypeId = (Guid?)look.Id }
            },
            MaxBlocks = 4
        });
        var home = await _build.TypeAsync("home", properties: [list]);

        Assert.True((await _build.DeleteTypeAsync(card.Id)).Success);
        Assert.True((await _build.DeleteTypeAsync(look.Id)).Success);

        var stored = await _build.StoredTypeAsync(home.Id);
        using var settings = JsonDocument.Parse(stored.ContentProperties.Single(p => p.Alias == "blocks").Settings!);
        var row = Assert.Single(settings.RootElement.GetProperty("Blocks").EnumerateArray());
        Assert.Equal(quote.Id, row.GetProperty("ElementTypeId").GetGuid());
        Assert.Equal(JsonValueKind.Null, row.GetProperty("SettingsElementTypeId").ValueKind);
        Assert.Equal(4, settings.RootElement.GetProperty("MaxBlocks").GetInt32());
    }

    [Fact]
    public async Task A_vetoed_type_delete_leaves_the_other_types_as_they_were()
    {
        var article = await _build.TypeAsync("article");
        var home = await _build.StoredTypeAsync((await _build.TypeAsync("home")).Id);
        home.AllowedChildContentTypes = [article.Id];
        Assert.True((await _build.SaveTypeAsync(home)).Success);
        // A page of the type: the delete is refused before anything is staged
        await _build.SaveTreeOkAsync(await _build.NewAsync(article, "News"));

        var deleted = await _build.DeleteTypeAsync(article.Id);

        Assert.False(deleted.Success);
        Assert.Equal([article.Id], (await _build.StoredTypeAsync(home.Id)).AllowedChildContentTypes);
    }

    private static List<Guid> Ids(ContentType type, string alias, string setting)
    {
        using var settings = JsonDocument.Parse(type.ContentProperties.Single(p => p.Alias == alias).Settings!);
        return settings.RootElement.GetProperty(setting).EnumerateArray().Select(e => e.GetGuid()).ToList();
    }
}
