using Bunit;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Shared;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// R3.17, E04 (mock-up editors/e04-a): the content picker's picks as the one picked-item card (PickedItemCard,
/// RV-33): the type's icon, the name with "Draft" on a page that isn't published, its address, Move up, Move down,
/// Open and Remove named with it; Add as the dashed placeholder, Replace for a picker of one, disabled with its reason
/// at the maximum, its danger edge in error; read-only the cards to read only.
/// </summary>
public class ContentPickerPropertyVisualStateTests
{
    private static readonly ContentType Project = new() { Name = "Project", Alias = "project", Icon = "home_work" };
    private static readonly ContentType Article = new() { Name = "Article", Alias = "article", Icon = "article" };

    private static readonly Content Navarino = new()
    {
        Name = "Navarino Road: whole-house retrofit", Url = "projects/navarino-road", Published = true,
        ContentType = Project, ContentTypeId = Project.Id
    };

    private static readonly Content Stirling = new()
    {
        Name = "Notes from the Stirling Prize shortlist", Url = "journal/notes-from-the-stirling-prize-shortlist",
        Published = false, ContentType = Article, ContentTypeId = Article.Id
    };

    private static AdminTestContext Context()
    {
        var context = new AdminTestContext();
        var pages = new[] { Navarino, Stirling };
        context.Services.AddSingleton(Fake<IContentService>.Create((method, args) => method.Name switch
        {
            nameof(IContentService.QueryContentAsync) => Task.FromResult(new PaginatedList<Content>
            {
                Items = pages.Where(p => ((QueryContentParameters)args![0]!).Ids.Contains(p.Id)).ToList(), TotalItems = 2,
                TotalPages = 1
            }),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        return context;
    }

    // A button's text without what is hidden from screen readers (the icon's ligature)
    private static string Name(AngleSharp.Dom.IElement button) => string.Concat(button.ChildNodes
        .Where(n => n is not AngleSharp.Dom.IElement e || e.GetAttribute("aria-hidden") != "true")
        .Select(n => n.TextContent)).Trim();

    private static string Value(params Content[] pages) => System.Text.Json.JsonSerializer.Serialize(pages.Select(p => p.Id));

    [Fact]
    public void Default_shows_each_pick_as_a_card_and_Add_as_the_placeholder()
    {
        using var context = Context();
        var cut = new EditorHost("Related projects").Render<ContentPickerProperty>(context, Value(Navarino, Stirling),
            "{\"MaxAllowed\":3}");

        var cards = cut.FindAll(".zauber-picked");
        Assert.Equal(2, cards.Count);
        Assert.Equal(Navarino.Name, cards[0].QuerySelector(".zauber-picked-name")!.TextContent);
        Assert.Equal("/projects/navarino-road", cards[0].QuerySelector(".zauber-picked-meta")!.TextContent);
        Assert.NotNull(cards[0].QuerySelector(".zauber-picked-handle"));
        Assert.Null(cards[0].QuerySelector(".rz-badge"));
        // A page that isn't published: "Draft" after its name (RV-33)
        Assert.Equal("Draft", cards[1].QuerySelector(".rz-badge")!.TextContent.Trim());

        string[] actions = [$"Move {Navarino.Name} up", $"Move {Navarino.Name} down", $"Open {Navarino.Name}", $"Remove {Navarino.Name}"];
        Assert.Equal(actions, cards[0].QuerySelectorAll(".zauber-picked-actions button").Select(b => b.GetAttribute("aria-label")));

        var add = cut.Find("button.zauber-picker-add");
        Assert.Equal("Add content", Name(add));
        Assert.False(add.HasAttribute("disabled"));
    }

    [Fact]
    public void At_the_maximum_Add_is_disabled_and_says_why()
    {
        using var context = Context();
        var cut = new EditorHost("Related projects").Render<ContentPickerProperty>(context, Value(Navarino, Stirling),
            "{\"MaxAllowed\":2}");
        var add = cut.Find("button.zauber-picker-add");
        Assert.True(add.HasAttribute("disabled"));
        var hint = cut.Find(".zauber-editor-hint");
        Assert.Equal("You can pick up to 2 items: remove one to pick another.", hint.TextContent);
        Assert.Contains(hint.Id!, add.GetAttribute("aria-describedby")!.Split(' '));
    }

    [Fact]
    public void A_picker_of_one_has_Replace_and_nothing_to_reorder()
    {
        using var context = Context();
        var cut = new EditorHost("Author").Render<ContentPickerProperty>(context, Value(Navarino), "{\"MaxAllowed\":1}");
        Assert.Empty(cut.FindAll(".zauber-picked-handle"));
        Assert.Equal([$"Open {Navarino.Name}", $"Remove {Navarino.Name}"],
            cut.FindAll(".zauber-picked-actions button").Select(b => b.GetAttribute("aria-label")));
        Assert.Equal("Replace content", Name(cut.Find("button.zauber-picker-add")));
    }

    [Fact]
    public void Error_draws_the_danger_edge_on_Add_and_it_is_described_by_the_message()
    {
        using var context = Context();
        var host = new EditorHost("Related projects");
        host.Refuse("Related projects is required");
        var cut = host.Render<ContentPickerProperty>(context, string.Empty, "{\"MaxAllowed\":3}");
        var add = cut.Find("button.zauber-picker-add");
        Assert.Contains("is-invalid", add.ClassList);
        Assert.Contains(cut.Find(".zauber-field-message").Id!, add.GetAttribute("aria-describedby")!.Split(' '));
    }

    [Fact]
    public void Read_only_shows_the_cards_to_read_with_no_actions_or_Add()
    {
        using var context = Context();
        var cut = new EditorHost("Related projects").Render<ContentPickerProperty>(context, Value(Navarino, Stirling),
            "{\"MaxAllowed\":3}", readOnly: true);
        var cards = cut.FindAll(".zauber-picked");
        Assert.Equal(2, cards.Count);
        Assert.All(cards, card => Assert.Contains("zauber-card-ro", card.ClassList));
        Assert.Empty(cut.FindAll("button"));
        Assert.Empty(cut.FindAll(".zauber-picked-handle"));
        Assert.Equal("Draft", cards[1].QuerySelector(".rz-badge")!.TextContent.Trim());
    }

    [Fact]
    public void Move_down_and_Remove_write_the_value_and_a_move_is_said()
    {
        using var context = Context();
        var host = new EditorHost("Related projects");
        var cut = host.Render<ContentPickerProperty>(context, Value(Navarino, Stirling), "{\"MaxAllowed\":3}");

        cut.Find($"button[aria-label='Move {Navarino.Name} down']").Click();
        Assert.Equal(Value(Stirling, Navarino), host.Values.Last());
        Assert.Equal(Stirling.Name, cut.FindAll(".zauber-picked-name")[0].TextContent);
        Assert.Equal($"{Navarino.Name} moved to position 2 of 2", cut.Find("[role=status]").TextContent.Trim());

        cut.Find($"button[aria-label='Remove {Stirling.Name}']").Click();
        Assert.Equal(Value(Navarino), host.Values.Last());
        Assert.Single(cut.FindAll(".zauber-picked"));
    }
}

/// <summary>The picked-item card on its own (PickedItemCard), as a block card or a plugin's picker would use it.</summary>
public class PickedItemCardTests
{
    [Fact]
    public void A_card_with_a_thumbnail_shows_it_in_place_of_the_icon_and_its_own_actions_come_first()
    {
        using var context = new AdminTestContext();
        var cut = context.Render<PickedItemCard>(p => p
            .Add(c => c.Name, "kitchen-extension.jpg")
            .Add(c => c.Meta, "1536 × 1024 · JPG · 412 KB")
            .Add(c => c.Icon, "image")
            .Add(c => c.ImageUrl, "/media/kitchen-extension.jpg?width=192&height=128")
            .Add(c => c.Actions, "<button type=\"button\" aria-label=\"Crop\">crop</button>")
            .Add(c => c.Remove, () => { }));

        Assert.Equal("", cut.Find("img.zauber-picked-thumb").GetAttribute("alt"));
        Assert.Empty(cut.FindAll(".zauber-picked-icon"));
        Assert.Equal(["Crop", "Remove kitchen-extension.jpg"],
            cut.FindAll(".zauber-picked-actions button").Select(b => b.GetAttribute("aria-label")));
        Assert.Equal("kitchen-extension.jpg", cut.Find(".zauber-picked-name").GetAttribute("title"));
    }
}

/// <summary>The panel's search marks the part of a name that matches, however long the culture's match is.</summary>
public class ContentPickerPanelSearchTests
{
    [Fact]
    public void The_match_is_marked_with_its_own_length()
    {
        Assert.Equal(("Planning in a ", "conservation", " area"),
            ZauberCMS.Components.Editors.Dialogs.ContentPickerPanel.MatchOf("Planning in a conservation area", " Conservation "));
        Assert.Null(ZauberCMS.Components.Editors.Dialogs.ContentPickerPanel.MatchOf("Planning", "zzz"));
        Assert.Null(ZauberCMS.Components.Editors.Dialogs.ContentPickerPanel.MatchOf("Planning", " "));

        var culture = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
            // A match longer or shorter than the term never cuts past the name (it threw before)
            var parts = ZauberCMS.Components.Editors.Dialogs.ContentPickerPanel.MatchOf("Hauptstraße", "strasse");
            if (parts is { } found)
            {
                Assert.Equal("Hauptstraße", found.Before + found.Match + found.After);
            }
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = culture;
        }
    }
}
