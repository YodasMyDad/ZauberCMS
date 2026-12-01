using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// ZA-429: on a tab a document type shares with a composition (D275), Up/Down moved the type's own property only among
/// its own, so it could not be put before or after one of the composition's. The tab's properties are ordered together,
/// the type's own sort orders placing them between the composition's, which keep the sort orders the composition saved
/// (Roadmap D300). The content type page and the content page order a tab with <see cref="TabPropertyOrder"/>.
/// </summary>
public class TabPropertyOrderTests
{
    private const string Tab = "content";

    private static PropertyType Own(string name, int sortOrder, string tab = Tab) =>
        new() { Name = name, Alias = name.ToLowerInvariant(), SortOrder = sortOrder, TabAlias = tab };

    // Compositions are only taken from types that are compositions (ContentTypeCompositions, COMP-8)
    private static ContentType Composition(string name) => new() { Name = name, IsComposition = true };

    private static PropertyType Inherited(string name, int sortOrder, string tab = Tab) =>
        new() { Name = name, Alias = name.ToLowerInvariant(), SortOrder = sortOrder, TabAlias = tab, IsFromComposition = true };

    // A document type's own properties are the ones not from a composition (a composition's page: all of them)
    private static bool IsOwn(PropertyType property) => !property.IsFromComposition;

    private static string[] Shown(IReadOnlyList<PropertyType> properties, string tab = Tab) =>
        TabPropertyOrder.Order(properties, tab, IsOwn).Select(p => p.Name!).ToArray();

    // The content page loads the saved type: its own properties as the type lists them, then each composition's as
    // the composition saved them (ContentEditor.CompositionsInit)
    private static List<PropertyType> AsTheContentPageLoadsIt(IEnumerable<PropertyType> typeEditorList,
        IEnumerable<PropertyType> savedCompositionProperties) =>
        typeEditorList.Where(IsOwn)
            .Select(p => new PropertyType { Id = p.Id, Name = p.Name, SortOrder = p.SortOrder, TabAlias = p.TabAlias })
            .Concat(savedCompositionProperties.Select(p => new PropertyType
            {
                Id = p.Id, Name = p.Name, SortOrder = p.SortOrder, TabAlias = p.TabAlias, IsFromComposition = true
            }))
            .ToList();

    // The content type page's "Discard changes?" (ZP-040, D260: EditedValues over its properties) counts a move past a
    // composition's property as an unsaved change (Phases 10s and 10w merged)
    [Fact]
    public void ZA429_a_move_is_an_unsaved_change_to_the_content_type_page()
    {
        var intro = Own("Intro", 1);
        List<PropertyType> properties = [intro, Inherited("Title", 1), Inherited("Body", 2)];
        var edited = new ZauberCMS.Components.Shared.EditedValues();
        edited.Remember(new { Properties = properties });
        Assert.False(edited.Differ(new { Properties = properties }));

        Assert.True(TabPropertyOrder.Move(properties, intro, down: true, IsOwn));

        Assert.True(edited.Differ(new { Properties = properties }));
    }

    [Fact]
    public void ZA429_the_types_own_property_moves_down_past_the_compositions_properties()
    {
        var intro = Own("Intro", 1);
        var (title, body) = (Inherited("Title", 1), Inherited("Body", 2));
        // The content type page's list: the type's own properties, then the composition's
        List<PropertyType> properties = [intro, title, body];
        Assert.Equal(["Intro", "Title", "Body"], Shown(properties));

        Assert.True(TabPropertyOrder.Move(properties, intro, down: true, IsOwn));
        Assert.Equal(["Title", "Intro", "Body"], Shown(properties));

        Assert.True(TabPropertyOrder.Move(properties, intro, down: true, IsOwn));
        Assert.Equal(["Title", "Body", "Intro"], Shown(properties));

        // The composition's order is the composition's
        Assert.Equal((1, 2), (title.SortOrder, body.SortOrder));
    }

    [Fact]
    public void ZA429_the_types_own_property_moves_up_past_the_compositions_properties()
    {
        var outro = Own("Outro", 3);
        var (title, body) = (Inherited("Title", 1), Inherited("Body", 2));
        List<PropertyType> properties = [outro, title, body];
        Assert.Equal(["Title", "Body", "Outro"], Shown(properties));

        Assert.True(TabPropertyOrder.Move(properties, outro, down: false, IsOwn));
        Assert.Equal(["Title", "Outro", "Body"], Shown(properties));

        Assert.True(TabPropertyOrder.Move(properties, outro, down: false, IsOwn));
        Assert.Equal(["Outro", "Title", "Body"], Shown(properties));
        Assert.Equal((1, 2), (title.SortOrder, body.SortOrder));
    }

    [Fact]
    public void ZA429_the_content_page_shows_the_order_the_content_type_page_showed()
    {
        // As saved: the type's Intro and Summary, the composition's Title and Body, all on Content
        var savedComposition = new[] { Inherited("Title", 1), Inherited("Body", 2) };
        var composition = savedComposition.Select(p => Inherited(p.Name!, p.SortOrder)).ToArray();
        var (intro, summary) = (Own("Intro", 1), Own("Summary", 2));
        List<PropertyType> properties = [intro, summary, .. composition];

        // Opened: nothing is numbered (D350)
        var opened = Shown(properties);
        // A property added on the tab goes at its end (the page's list has it after the composition's)
        var added = Own("Added", TabPropertyOrder.NextSortOrder(properties, Tab));
        properties.Add(added);
        Assert.Equal([.. opened, "Added"], Shown(properties));

        TabPropertyOrder.Move(properties, added, down: false, IsOwn);
        TabPropertyOrder.Move(properties, added, down: false, IsOwn);
        TabPropertyOrder.Move(properties, intro, down: true, IsOwn);
        var shown = Shown(properties);

        Assert.Equal(shown, Shown(AsTheContentPageLoadsIt(properties, savedComposition)));
        // The composition's properties were never given the type's numbers
        Assert.Equal(savedComposition.Select(p => p.SortOrder), composition.Select(p => p.SortOrder));
    }

    [Fact]
    public void ZA429_at_an_equal_sort_order_the_types_own_property_comes_first_wherever_the_list_has_it()
    {
        // A property added on the page is after the composition's in its list, on the content page before them
        var (title, body) = (Inherited("Title", 1), Inherited("Body", 2));
        var added = Own("Added", 2);
        List<PropertyType> properties = [title, body, added];

        Assert.Equal(["Title", "Added", "Body"], Shown(properties));
        Assert.Equal(["Title", "Added", "Body"], Shown(AsTheContentPageLoadsIt(properties, [title, body])));
    }

    [Fact]
    public void ZA429_two_own_properties_fit_between_two_of_the_compositions_with_no_number_between_them()
    {
        var (title, body) = (Inherited("Title", 1), Inherited("Body", 2));
        var (intro, summary) = (Own("Intro", 1), Own("Summary", 2));
        List<PropertyType> properties = [intro, summary, title, body];
        Assert.Equal(["Intro", "Title", "Summary", "Body"], Shown(properties));

        TabPropertyOrder.Move(properties, intro, down: true, IsOwn);
        Assert.Equal(["Title", "Intro", "Summary", "Body"], Shown(properties));

        // Both sit between 1 and 2: the type's own order decides, and it follows the move
        TabPropertyOrder.Move(properties, summary, down: false, IsOwn);
        Assert.Equal(["Title", "Summary", "Intro", "Body"], Shown(properties));
        Assert.Equal(Shown(properties), Shown(AsTheContentPageLoadsIt(properties, [Inherited("Title", 1), Inherited("Body", 2)])));
        Assert.Equal((1, 2), (title.SortOrder, body.SortOrder));
    }

    [Fact]
    public void ZA429_composition_properties_with_one_sort_order_are_passed_together()
    {
        // Nothing can be put between two of the composition's that share a number: a move goes past both
        var (title, body) = (Inherited("Title", 1), Inherited("Body", 1));
        var intro = Own("Intro", 1);
        List<PropertyType> properties = [intro, title, body];
        Assert.Equal(["Intro", "Title", "Body"], Shown(properties));

        Assert.True(TabPropertyOrder.Move(properties, intro, down: true, IsOwn));
        Assert.Equal(["Title", "Body", "Intro"], Shown(properties));

        Assert.True(TabPropertyOrder.Move(properties, intro, down: false, IsOwn));
        Assert.Equal(["Intro", "Title", "Body"], Shown(properties));
        Assert.Equal((1, 1), (title.SortOrder, body.SortOrder));
    }

    [Fact]
    public void At_the_top_or_the_bottom_of_the_tab_nothing_moves()
    {
        var (intro, title, outro) = (Own("Intro", 1), Inherited("Title", 1), Own("Outro", 2));
        List<PropertyType> properties = [intro, outro, title];

        Assert.False(TabPropertyOrder.Move(properties, intro, down: false, IsOwn));
        Assert.False(TabPropertyOrder.Move(properties, outro, down: true, IsOwn));
        Assert.Equal(["Intro", "Title", "Outro"], Shown(properties));
        Assert.Equal((1, 1, 2), (intro.SortOrder, title.SortOrder, outro.SortOrder));
    }

    [Fact]
    public void A_compositions_property_is_not_moved_from_the_type()
    {
        var (intro, title) = (Own("Intro", 2), Inherited("Title", 1));
        List<PropertyType> properties = [intro, title];

        Assert.False(TabPropertyOrder.Move(properties, title, down: true, IsOwn));
        Assert.Equal(["Title", "Intro"], Shown(properties));
        Assert.Equal(1, title.SortOrder);
    }

    // Opening the type numbered the type's own properties again (D300); now nothing is (D350), and a move writes only
    // the numbers it has to
    [Fact]
    public void ZP170_a_move_keeps_the_gaps_and_the_compositions_and_other_tabs_sort_orders()
    {
        // Gaps, an own property between two of the composition's, one after them, and another tab
        var (title, body) = (Inherited("Title", 10), Inherited("Body", 20));
        var (intro, middle, outro) = (Own("Intro", 3), Own("Middle", 15), Own("Outro", 40));
        var elsewhere = Own("Elsewhere", 7, tab: "seo");
        List<PropertyType> properties = [outro, intro, elsewhere, middle, title, body];
        Assert.Equal(["Intro", "Title", "Middle", "Body", "Outro"], Shown(properties));

        Assert.True(TabPropertyOrder.Move(properties, outro, down: false, IsOwn));

        Assert.Equal(["Intro", "Title", "Middle", "Outro", "Body"], Shown(properties));
        Assert.Equal((3, 15, 16), (intro.SortOrder, middle.SortOrder, outro.SortOrder));
        Assert.Equal((10, 20), (title.SortOrder, body.SortOrder));
        Assert.Equal(7, elsewhere.SortOrder);
        // Nothing else moved in the list
        Assert.Equal(["Outro", "Intro", "Elsewhere", "Middle", "Title", "Body"], properties.Select(p => p.Name));
    }

    [Fact]
    public void ZP170_Up_on_a_tab_of_the_types_own_writes_the_moved_property_and_those_it_then_ties_with()
    {
        // A gap above: only the moved one
        var (first, second, third) = (Own("First", 5), Own("Second", 9), Own("Third", 9));
        List<PropertyType> properties = [first, second, third];
        Assert.True(TabPropertyOrder.Move(properties, third, down: false, IsOwn));
        Assert.Equal(["First", "Third", "Second"], Shown(properties));
        Assert.Equal((5, 6, 9), (first.SortOrder, third.SortOrder, second.SortOrder));

        // No gap: the one it passed is put after it, as Umbraco's sorter does
        var (a, b, c) = (Own("A", 1), Own("B", 2), Own("C", 3));
        properties = [a, b, c];
        Assert.True(TabPropertyOrder.Move(properties, c, down: false, IsOwn));
        Assert.Equal(["A", "C", "B"], Shown(properties));
        Assert.Equal((1, 2, 3), (a.SortOrder, c.SortOrder, b.SortOrder));
    }

    [Fact]
    public void On_a_compositions_own_page_every_property_is_its_own()
    {
        var (title, body) = (Inherited("Title", 1), Inherited("Body", 2));
        List<PropertyType> properties = [title, body];

        Assert.True(TabPropertyOrder.Move(properties, body, down: false, _ => true));
        Assert.Equal(["Body", "Title"], TabPropertyOrder.Order(properties, Tab, _ => true).Select(p => p.Name));
        // First: 0, as Umbraco's sorter; Title keeps its number (D350)
        Assert.Equal((0, 1), (body.SortOrder, title.SortOrder));
    }

    // Found in review: the type page decided which properties are a composition's by the flag stored with them, so a
    // composition saved before PB without it had its properties taken for the type's own
    [Fact]
    public void ZA_TBD_properties_are_a_compositions_by_where_they_are_not_by_the_stored_flag()
    {
        var unflagged = new PropertyType { Name = "Hero title", Alias = "heroTitle", IsFromComposition = false };
        var hero = new ContentType { Name = "Hero", IsComposition = true, ContentProperties = [unflagged] };
        var own = new PropertyType { Name = "Title", Alias = "title", IsFromComposition = true };
        var type = new ContentType { Name = "Page", CompositionIds = [hero.Id], ContentProperties = [own] };

        TabPropertyOrder.TakeEffectiveProperties(type, [hero]);

        Assert.True(unflagged.IsFromComposition);
        Assert.False(own.IsFromComposition);

        var added = new PropertyType { Name = "Seo", Alias = "seo", IsFromComposition = false };
        var seo = new ContentType { Name = "SEO", IsComposition = true, ContentProperties = [added] };
        TabPropertyOrder.TakeCompositions(type.ContentProperties, [hero, seo], p => !p.IsFromComposition);

        Assert.True(added.IsFromComposition);
        Assert.Equal(["title", "heroTitle", "seo"], type.ContentProperties.Select(p => p.Alias));
    }

    [Fact]
    public void Compositions_are_taken_in_the_order_the_type_lists_them_not_the_querys()
    {
        var (seo, hero, other) = (Composition("SEO"), Composition("Hero"), Composition("Other"));
        var type = new ContentType { CompositionIds = [hero.Id, seo.Id] };

        // The query returns them updated last first
        var inOrder = TabPropertyOrder.InTypeOrder([seo, other, hero], type);

        Assert.Equal(["Hero", "SEO"], inOrder.Select(c => c.Name));
    }

    [Fact]
    public void Between_two_compositions_properties_with_one_sort_order_the_first_composition_comes_first()
    {
        var hero = Inherited("Hero title", 1);
        var seo = Inherited("Meta title", 1);
        // The type's own, then the first composition's, then the second's (both editors build the list so)
        Assert.Equal(["Hero title", "Meta title"], Shown([hero, seo]));
        Assert.Equal(["Meta title", "Hero title"], Shown([seo, hero]));
    }

    [Fact]
    public void ZA455_a_compositions_own_page_keeps_the_gaps_its_numbers_have()
    {
        // A type's own property sits at 15, between the composition's 10 and 20: opening the composition's page, or a
        // delete there, numbered them 1, 2, 3 and moved it after both. Neither numbers anything now (D350), and a move
        // writes only the moved one where there is a gap
        var (first, second, third) = (Own("First", 10), Own("Second", 20), Own("Third", 30));
        List<PropertyType> properties = [first, second, third];

        Assert.True(TabPropertyOrder.Move(properties, third, down: false, _ => true));
        Assert.Equal((10, 11, 20), (first.SortOrder, third.SortOrder, second.SortOrder));

        properties.Remove(second);
        Assert.True(TabPropertyOrder.Move(properties, third, down: false, _ => true));
        Assert.Equal((0, 10), (third.SortOrder, first.SortOrder));
    }

    [Fact]
    public void ZA450_the_pages_ask_for_every_composition_not_the_first_100()
    {
        var type = new ContentType { CompositionIds = [Guid.NewGuid(), Guid.NewGuid()] };

        var ofType = TabPropertyOrder.CompositionsOf(type);
        var all = TabPropertyOrder.AllCompositions();

        Assert.Equal(type.CompositionIds, ofType.Ids);
        Assert.True(ofType.OnlyCompositions);
        Assert.Equal(int.MaxValue, ofType.AmountPerPage);
        Assert.True(all.OnlyCompositions);
        Assert.Empty(all.Ids);
        Assert.Equal(int.MaxValue, all.AmountPerPage);
    }

    [Fact]
    public void A_move_is_said_with_the_rows_new_place_and_again_when_it_is_the_same()
    {
        using var services = AdminRenderer.CreateServices(_ => { });
        var text = services.GetRequiredService<IStringLocalizer<ZauberText>>();
        var (intro, title, unnamed) = (Own("Intro", 1), Inherited("Title", 1), Own(" ", 2));
        var shown = new List<PropertyType> { title, intro, unnamed };

        var first = TabPropertyOrder.MovedAnnouncement(text, intro, shown, string.Empty);
        var again = TabPropertyOrder.MovedAnnouncement(text, intro, shown, first);

        Assert.Equal("Intro moved to position 2 of 3", first);
        Assert.Equal(first + "\u00A0", again);
        Assert.Equal("Property moved to position 3 of 3", TabPropertyOrder.MovedAnnouncement(text, unnamed, shown, again));
    }

    [Fact]
    public void A_new_property_goes_at_the_end_of_its_tab()
    {
        List<PropertyType> properties = [Own("Intro", 1), Inherited("Title", 30), Own("Elsewhere", 50, tab: "seo")];

        Assert.Equal(31, TabPropertyOrder.NextSortOrder(properties, Tab));
        Assert.Equal(1, TabPropertyOrder.NextSortOrder(properties, "empty"));
    }
}
