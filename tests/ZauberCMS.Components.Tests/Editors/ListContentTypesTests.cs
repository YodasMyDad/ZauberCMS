using Bunit;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Editors.Dialogs;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Shared.Models;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// The block catalogue (UI redesign R4.3; guide §8.5; mock-ups blocklist/bl-02, bl-14, bl-15; RV-35): one card layout,
/// each card the type's cover image or, without one, its icon in the cover area; group headings (the element type's
/// folder) only when a listed type sits in a folder, the types in no folder under "Other", last; else one grid.
/// </summary>
public class ListContentTypesTests
{
    private static ContentType Type(string name, string? description = null, Guid? folder = null, Guid? cover = null,
        string icon = "widgets") => new()
    {
        Id = Guid.NewGuid(), Name = name, Alias = name.Replace(" ", string.Empty), Description = description,
        IsElementType = true, ParentId = folder, MediaId = cover, Icon = icon
    };

    private static ContentType Folder(string name) => new()
    {
        Id = Guid.NewGuid(), Name = name, Alias = name, IsElementType = true, IsFolder = true
    };

    private static IRenderedComponent<ListContentTypes> Catalogue(AdminTestContext context, ContentType[] types,
        ContentType[] folders, params MediaItem[] covers)
    {
        context.Services.AddSingleton(Fake<IContentService>.Create((method, args) => method.Name switch
        {
            // The types in name order, as the service gives them; the folders asked for apart
            nameof(IContentService.QueryContentTypesAsync) => Task.FromResult(new PaginatedList<ContentType>
            {
                Items = ((QueryContentTypesParameters)args![0]!).OnlyFolders
                    ? folders.ToList()
                    : types.OrderBy(t => t.Name, StringComparer.Ordinal).ToList()
            }),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        context.Services.AddSingleton(Fake<IMediaService>.Create((method, args) => method.Name switch
        {
            nameof(IMediaService.QueryMediaAsync) => Task.FromResult(new PaginatedList<MediaItem>
            {
                Items = covers.Where(c => ((QueryMediaParameters)args![0]!).Ids.Contains(c.Id)).ToList()
            }),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var catalogue = context.Render<ListContentTypes>(p => p
            .Add(x => x.ElementTypesOnly, true)
            .Add(x => x.ListName, "Page sections"));
        catalogue.WaitForAssertion(() => Assert.NotEmpty(catalogue.FindAll(".zauber-catalogue-card")));
        return catalogue;
    }

    private static List<string> Headings(IRenderedComponent<ListContentTypes> catalogue) =>
        catalogue.FindAll(".zauber-catalogue-group h3").Select(h => h.TextContent.Trim()).ToList();

    private static List<string> CardsIn(AngleSharp.Dom.IElement group) =>
        group.QuerySelectorAll(".zauber-catalogue-name").Select(n => n.TextContent.Trim()).ToList();

    [Fact]
    public void Groups_by_folder_without_covers()
    {
        using var context = new AdminTestContext();
        var layout = Folder("Layout");
        var content = Folder("Content");
        var empty = Folder("Promotion");
        var catalogue = Catalogue(context,
            [Type("Hero", "Heading, image and button", layout.Id), Type("Tabs", folder: layout.Id),
             Type("Text", "Heading and rich text", content.Id), Type("Quote")],
            [content, layout, empty]);

        // One heading per folder that holds a listed type, in the folders' name order, and "Other" last for the types
        // in no folder; a folder with none listed has no heading (h3: the catalogue is in a side panel)
        Assert.Equal(["Content", "Layout", "Other"], Headings(catalogue));
        var groups = catalogue.FindAll(".zauber-catalogue-group");
        Assert.Equal(["Text"], CardsIn(groups[0]));
        Assert.Equal(["Hero", "Tabs"], CardsIn(groups[1]));
        Assert.Equal(["Quote"], CardsIn(groups[2]));

        // Each group is named by its heading; with no cover a card's cover area holds the type's icon
        Assert.Equal(groups[1].QuerySelector("h3")!.Id, groups[1].GetAttribute("aria-labelledby"));
        Assert.Equal(4, catalogue.FindAll(".zauber-catalogue-cover.is-icon").Count);
        Assert.Empty(catalogue.FindAll(".zauber-catalogue-cover img"));
    }

    [Fact]
    public void Cards_show_icon_without_cover()
    {
        using var context = new AdminTestContext();
        var cover = new MediaItem { Id = Guid.NewGuid(), Name = "Hero cover", Url = "/media/hero.png" };
        var hero = Type("Hero", "Heading, image and button", cover: cover.Id, icon: "panorama");
        var office = Type("Office", "Address with a map link", icon: "apartment");
        var catalogue = Catalogue(context, [hero, office], [], cover);

        var cards = catalogue.FindAll(".zauber-catalogue-card");
        Assert.Equal(2, cards.Count);

        // A cover: the image fills the cover area, decorative (the card's name says what it is)
        var heroCard = cards[0];
        Assert.Equal("Hero", heroCard.QuerySelector(".zauber-catalogue-name")!.TextContent.Trim());
        var image = heroCard.QuerySelector(".zauber-catalogue-cover img")!;
        Assert.Equal("/media/hero.png", image.GetAttribute("src"));
        Assert.Equal(string.Empty, image.GetAttribute("alt"));
        Assert.DoesNotContain("is-icon", heroCard.QuerySelector(".zauber-catalogue-cover")!.ClassName);

        // No cover: the type's icon in the cover area, and before its name; the description read after the name
        var officeCard = cards[1];
        var area = officeCard.QuerySelector(".zauber-catalogue-cover")!;
        Assert.Contains("is-icon", area.ClassName);
        Assert.Equal("true", area.GetAttribute("aria-hidden"));
        Assert.Equal("apartment", area.TextContent.Trim());
        Assert.Equal("apartment", officeCard.QuerySelector(".zauber-catalogue-cap .rzi")!.TextContent.Trim());
        var description = officeCard.QuerySelector(".zauber-catalogue-description")!;
        Assert.Equal("Address with a map link", description.TextContent.Trim());
        Assert.Equal(description.Id, officeCard.GetAttribute("aria-describedby"));

        // The search says how many types it searches, and is named for screen readers
        var search = catalogue.Find("input[type=search]");
        Assert.Equal("Search 2 block types", search.GetAttribute("placeholder"));
        Assert.Equal("Search block types", search.GetAttribute("aria-label"));
    }

    [Fact]
    public void No_group_headings_without_folders()
    {
        using var context = new AdminTestContext();
        var catalogue = Catalogue(context,
            [Type("Office"), Type("Phone number", "A number with a label"), Type("Email address")],
            [Folder("Layout")]);

        // bl-14: no type in a folder, so one grid with no heading, even though the site has element type folders
        Assert.Empty(Headings(catalogue));
        var group = Assert.Single(catalogue.FindAll(".zauber-catalogue-group"));
        Assert.Null(group.GetAttribute("aria-labelledby"));
        Assert.Equal(["Email address", "Office", "Phone number"], CardsIn(group));
    }

    [Fact]
    public void Search_looks_at_names_and_descriptions_and_says_when_nothing_matches()
    {
        using var context = new AdminTestContext();
        var catalogue = Catalogue(context,
            [Type("Office", "Address with a map link"), Type("Phone number", "A number with a label")], []);

        // A description's word finds its type
        catalogue.Find("input[type=search]").Input("map");
        Assert.Equal(["Office"], CardsIn(catalogue.Find(".zauber-catalogue-group")));

        // Nothing (bl-15): the results region is a status saying so, how the search works, and Clear search
        catalogue.Find("input[type=search]").Input("video");
        var results = catalogue.Find(".zauber-catalogue-results");
        Assert.Equal("status", results.GetAttribute("role"));
        Assert.Equal("No block types match “video”", results.QuerySelector("h3")!.TextContent.Trim());
        Assert.Contains("Only the block types allowed in Page sections are listed.", results.TextContent);
        Assert.Empty(catalogue.FindAll(".zauber-catalogue-card"));

        catalogue.FindAll("button").Single(b => b.TextContent.Trim() == "Clear search").Click();
        Assert.Equal(2, catalogue.FindAll(".zauber-catalogue-card").Count);
        Assert.Equal("group", catalogue.Find(".zauber-catalogue-results").GetAttribute("role"));
    }

    [Fact]
    public void Covers_load_in_one_batched_query_and_placeholder_does_not_flash_zero_before_load()
    {
        using var context = new AdminTestContext();
        var cover1 = new MediaItem { Id = Guid.NewGuid(), Name = "Hero cover", Url = "/media/hero.png" };
        var cover2 = new MediaItem { Id = Guid.NewGuid(), Name = "Quote cover", Url = "/media/quote.png" };
        var hero = Type("Hero", cover: cover1.Id, icon: "panorama");
        var quote = Type("Quote", cover: cover2.Id, icon: "format_quote");
        var plain = Type("Plain", icon: "notes");

        var mediaGate = new TaskCompletionSource<PaginatedList<MediaItem>>();
        var queryCalls = 0;
        List<Guid>? queriedIds = null;
        int queriedAmount = 0;

        context.Services.AddSingleton(Fake<IContentService>.Create((method, args) => method.Name switch
        {
            nameof(IContentService.QueryContentTypesAsync) => Task.FromResult(new PaginatedList<ContentType>
            {
                Items = ((QueryContentTypesParameters)args![0]!).OnlyFolders ? [] : [hero, plain, quote]
            }),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        context.Services.AddSingleton(Fake<IMediaService>.Create((method, args) => method.Name switch
        {
            nameof(IMediaService.QueryMediaAsync) => RecordQuery((QueryMediaParameters)args![0]!),
            nameof(IMediaService.GetMediaAsync) => throw new InvalidOperationException("Covers must be batched with QueryMediaAsync, not N+1 GetMediaAsync"),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        Task<PaginatedList<MediaItem>> RecordQuery(QueryMediaParameters p)
        {
            queryCalls++;
            queriedIds = p.Ids.ToList();
            queriedAmount = p.AmountPerPage;
            return mediaGate.Task;
        }

        var catalogue = context.Render<ListContentTypes>(p => p
            .Add(x => x.ElementTypesOnly, true)
            .Add(x => x.ListName, "Page sections"));

        // While loading, the placeholder must not flash "Search 0 block types"
        var loadingPlaceholder = catalogue.Find("input[type=search]").GetAttribute("placeholder") ?? string.Empty;
        Assert.DoesNotContain("0", loadingPlaceholder, StringComparison.Ordinal);

        mediaGate.SetResult(new PaginatedList<MediaItem> { Items = [cover1, cover2] });
        catalogue.WaitForAssertion(() => Assert.Equal(2, catalogue.FindAll(".zauber-catalogue-cover img").Count));

        Assert.Equal(1, queryCalls);
        Assert.Equal(2, queriedAmount);
        Assert.Equal(new HashSet<Guid> { cover1.Id, cover2.Id }, queriedIds!.ToHashSet());
        Assert.Equal("Search 3 block types", catalogue.Find("input[type=search]").GetAttribute("placeholder"));
    }
}
