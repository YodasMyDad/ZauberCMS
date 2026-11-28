using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Shared.Models;
using StructureTabs = ZauberCMS.Components.Admin.StructureSection.ContentTypeTabs;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// ZP-140 and ZP-141 (Roadmap D330, D331): the content type page's Reorder mode moves the type's own tabs and
/// properties (a drag, Up/Down, a sort order) through <see cref="TabPropertyOrder"/>, the compositions' shown and never
/// written; the type's compositions are put in the order that decides a tie between two of theirs; the content page,
/// loading what was saved, shows the order Reorder showed; and every move is an unsaved change to the page.
/// </summary>
public class ContentTypeReorderTests
{
    // Article: its own Content tab (shared with Hero's and Seo's) and Settings tab. Hero: Title (1), Body (2) on
    // Content, a Media tab (2). Seo: Keywords (1) on Content, a Seo tab (2). Hero and Seo tie at 1 on Content and at 2
    // with their own tabs: the type's order of them decides
    private static Page Article()
    {
        var hero = Composition("Hero", [Tab("Content", 1), Tab("Media", 2)],
            [Inherited("Title", 1, "content"), Inherited("Body", 2, "content")]);
        var seo = Composition("Seo", [Tab("Content", 1), Tab("Seo", 2)], [Inherited("Keywords", 1, "content")]);
        var article = new ContentType
        {
            Name = "Article", Alias = "article", CompositionIds = [hero.Id, seo.Id],
            ContentProperties = [Own("Intro", 1, "content"), Own("Footer", 1, "settings")]
        };
        article.Tabs.AddRange([Tab("Content", 1), Tab("Settings", 4)]);
        return Page.Load(article, [seo, hero]);
    }

    [Fact]
    public void ZP140_a_dragged_property_goes_where_it_is_dropped_and_only_its_own_sort_order_changes()
    {
        var page = Article();
        Assert.Equal(["Intro", "Title", "Keywords", "Body"], page.Tab("content"));
        var intro = page.Property("Intro");

        // Dropped last: Sortable gives the place in the order shown
        Assert.True(TabPropertyOrder.MoveTo(page.Properties, intro, 3, page.IsOwn));

        Assert.Equal(["Title", "Keywords", "Body", "Intro"], page.Tab("content"));
        Assert.Equal((1, 1, 2), (page.Property("Title").SortOrder, page.Property("Keywords").SortOrder, page.Property("Body").SortOrder));
        Assert.Equal(["Title", "Keywords", "Body", "Intro"], page.Reloaded().Tab("content"));
    }

    [Fact]
    public void ZP140_a_drop_between_two_of_the_compositions_that_share_a_sort_order_goes_on_past_both()
    {
        var page = Article();
        var intro = page.Property("Intro");

        // Between Title and Keywords (both 1): no number puts it there, so it goes on in the direction of the drag
        Assert.True(TabPropertyOrder.MoveTo(page.Properties, intro, 1, page.IsOwn));
        Assert.Equal(["Title", "Keywords", "Intro", "Body"], page.Tab("content"));

        // Up from the end to the same place: past both the other way
        Assert.True(TabPropertyOrder.MoveTo(page.Properties, intro, 3, page.IsOwn));
        Assert.True(TabPropertyOrder.MoveTo(page.Properties, intro, 1, page.IsOwn));
        Assert.Equal(["Intro", "Title", "Keywords", "Body"], page.Tab("content"));
        Assert.Equal(["Intro", "Title", "Keywords", "Body"], page.Reloaded().Tab("content"));
    }

    [Fact]
    public void ZP140_a_drop_outside_the_tab_is_its_first_or_last_place_and_a_drop_where_it_is_moves_nothing()
    {
        var page = Article();
        var intro = page.Property("Intro");

        Assert.False(TabPropertyOrder.MoveTo(page.Properties, intro, 0, page.IsOwn));
        Assert.False(TabPropertyOrder.MoveTo(page.Properties, intro, -3, page.IsOwn));
        Assert.True(TabPropertyOrder.MoveTo(page.Properties, intro, 99, page.IsOwn));
        Assert.Equal("Intro", page.Tab("content")[^1]);
    }

    [Fact]
    public void ZP140_a_compositions_tab_and_property_are_shown_but_not_moved_from_the_type()
    {
        var page = Article();
        var before = page.Snapshot();

        Assert.False(TabPropertyOrder.MoveTo(page.Properties, page.Property("Title"), 3, page.IsOwn));
        Assert.False(TabPropertyOrder.MoveTabTo(page.Type, page.Compositions, page.TabNamed("Media"), 0));
        Assert.False(TabPropertyOrder.MoveTabTo(page.Type, page.Compositions, page.Type.Tabs.Single(t => t.IsSystemTab), 0));

        Assert.Equal(before, page.Snapshot());
        Assert.False(TabPropertyOrder.IsOwnTab(page.Type, page.TabNamed("Media")));
        Assert.True(TabPropertyOrder.IsOwnTab(page.Type, page.TabNamed("Content")));
    }

    [Fact]
    public void ZP140_the_tabs_keep_the_order_both_pages_gave_them_the_own_first_at_a_tie_then_the_types_order()
    {
        var page = Article();

        // The pages' order before Reorder: the type's own by sort order, then each composition's not of an alias
        // already there, sorted again (a stable sort: the type's own first at a tie, then the compositions')
        var before = page.Type.Tabs.OrderBy(t => t.SortOrder).ToList();
        foreach (var composition in page.Compositions)
        {
            foreach (var tab in composition.Tabs.Where(t => !t.IsSystemTab).OrderBy(t => t.SortOrder))
            {
                if (before.All(t => t.Alias != tab.Alias))
                {
                    before.Add(tab);
                }
            }
        }

        Assert.Equal(before.OrderBy(t => t.SortOrder).Select(t => t.Name),
            TabPropertyOrder.MergedTabs(page.Type, page.Compositions).Select(t => t.Name));
        Assert.Equal(["Content", "Media", "Seo", "Settings"], page.Tabs());
        // A composition's tab the type has a tab of the same name of is the type's: it is shown once
        Assert.True(page.TabNamed("Media").IsCompositionTab);
    }

    [Fact]
    public void ZP140_a_tab_moves_past_a_compositions_tabs_whose_sort_orders_stay_the_compositions()
    {
        var page = Article();
        var settings = page.TabNamed("Settings");

        // Up twice: past Seo, then past Media (both 2, so one move passes both)
        Assert.True(TabPropertyOrder.MoveTabTo(page.Type, page.Compositions, settings, 2));
        Assert.Equal(["Content", "Settings", "Media", "Seo"], page.Tabs());
        Assert.Equal((2, 2), (page.TabNamed("Media").SortOrder, page.TabNamed("Seo").SortOrder));
        Assert.Equal(100, page.Type.Tabs.Single(t => t.IsSystemTab).SortOrder);
        Assert.Equal(["Content", "Settings", "Media", "Seo"], page.Reloaded().Tabs());

        Assert.True(TabPropertyOrder.MoveTabTo(page.Type, page.Compositions, settings, 0));
        Assert.Equal(["Settings", "Content", "Media", "Seo"], page.Tabs());
        Assert.Equal(["Settings", "Content", "Media", "Seo"], page.Reloaded().Tabs());
    }

    [Fact]
    public void ZP140_a_sort_order_typed_in_puts_the_tab_or_property_where_the_number_says()
    {
        var page = Article();

        page.TabNamed("Settings").SortOrder = 0;
        page.Property("Intro").SortOrder = 2;

        Assert.Equal(["Settings", "Content", "Media", "Seo"], page.Tabs());
        // At Body's 2 the type's own comes first
        Assert.Equal(["Title", "Keywords", "Intro", "Body"], page.Tab("content"));
        Assert.Equal(["Title", "Keywords", "Intro", "Body"], page.Reloaded().Tab("content"));
    }

    [Fact]
    public void ZP141_the_compositions_box_keeps_the_types_order_and_puts_a_new_one_last()
    {
        Guid hero = Guid.NewGuid(), seo = Guid.NewGuid(), gallery = Guid.NewGuid(), meta = Guid.NewGuid();

        // The box gives its list's order (by date): the type had Seo before Hero
        var kept = TabPropertyOrder.KeepCompositionOrder([seo, hero, meta], [gallery, hero, seo]);

        Assert.Equal([seo, hero, gallery], kept);
    }

    [Fact]
    public void ZP141_the_compositions_order_decides_a_tie_on_a_tab_and_between_tabs_on_both_pages()
    {
        var page = Article();
        Assert.Equal(["Hero", "Seo"], page.Compositions.Select(c => c.Name));
        Assert.Equal(["Intro", "Title", "Keywords", "Body"], page.Tab("content"));
        var seo = page.Compositions[1];

        Assert.True(TabPropertyOrder.MoveCompositionTo(page.Type, page.Compositions, seo, 0));
        TabPropertyOrder.TakeCompositions(page.Properties, page.Compositions, page.IsOwn);

        Assert.Equal([seo.Id, page.Compositions[1].Id], page.Type.CompositionIds);
        Assert.Equal(["Intro", "Keywords", "Title", "Body"], page.Tab("content"));
        Assert.Equal(["Content", "Seo", "Media", "Settings"], page.Tabs());
        // Nothing of either composition was written
        Assert.Equal((1, 1, 2), (page.Property("Title").SortOrder, page.Property("Keywords").SortOrder, page.Property("Body").SortOrder));

        var reloaded = page.Reloaded();
        Assert.Equal(["Seo", "Hero"], reloaded.Compositions.Select(c => c.Name));
        Assert.Equal(["Intro", "Keywords", "Title", "Body"], reloaded.Tab("content"));
        Assert.Equal(["Content", "Seo", "Media", "Settings"], reloaded.Tabs());
    }

    [Fact]
    public void ZP141_a_gone_compositions_id_keeps_its_place_when_the_others_are_put_in_another_order()
    {
        var page = Article();
        var (hero, seo) = (page.Compositions[0], page.Compositions[1]);
        var gone = Guid.NewGuid();
        page.Type.CompositionIds = [hero.Id, gone, seo.Id];

        Assert.True(TabPropertyOrder.MoveCompositionTo(page.Type, page.Compositions, seo, 0));
        Assert.Equal([seo.Id, gone, hero.Id], page.Type.CompositionIds);

        Assert.False(TabPropertyOrder.MoveCompositionTo(page.Type, page.Compositions, seo, -1));
        Assert.Equal([seo.Id, gone, hero.Id], page.Type.CompositionIds);
    }

    [Fact]
    public void ZA480_compositions_chosen_again_bring_their_properties_and_take_a_removed_ones_away()
    {
        var page = Article();
        var gallery = Composition("Gallery", [Tab("Content", 1)], [Inherited("Images", 3, "content")]);
        var hero = page.Compositions[0];

        // Seo taken off, Gallery chosen: as the page does when the box changes
        page.Type.CompositionIds = TabPropertyOrder.KeepCompositionOrder(page.Type.CompositionIds, [gallery.Id, hero.Id]);
        var selected = TabPropertyOrder.InTypeOrder([gallery, page.Compositions[1], hero], page.Type);
        TabPropertyOrder.TakeCompositions(page.Properties, selected, page.IsOwn);

        Assert.Equal(["Hero", "Gallery"], selected.Select(c => c.Name));
        Assert.Equal(["Intro", "Footer", "Title", "Body", "Images"], page.Properties.Select(p => p.Name));
        Assert.Equal(["Intro", "Title", "Body", "Images"], TabPropertyOrder.Order(page.Properties, "content", page.IsOwn).Select(p => p.Name));
    }

    // Before the fix the property vanished with Seo's tab, and an unnamed one refused the save from no tab
    [Fact]
    public void ZA480_a_property_put_on_the_tab_of_a_composition_taken_off_keeps_that_tab_as_the_types_own()
    {
        var page = Article();
        var note = Own("Note", 1, "seo");
        page.Properties.Insert(2, note);
        var before = page.Compositions;

        page.Type.CompositionIds = TabPropertyOrder.KeepCompositionOrder(page.Type.CompositionIds, [before[0].Id]);
        var now = TabPropertyOrder.InTypeOrder(before, page.Type);
        TabPropertyOrder.TakeCompositions(page.Properties, now, page.IsOwn);
        StructureTabs.KeepTabsOfRemovedCompositions(page.Type, page.Properties.Where(page.IsOwn).ToList(), before, now);

        var after = new Page { Type = page.Type, Compositions = now, Properties = page.Properties };
        Assert.Equal(["Content", "Media", "Seo", "Settings"], after.Tabs());
        Assert.True(TabPropertyOrder.IsOwnTab(page.Type, after.TabNamed("Seo")));
        Assert.Equal(["Note"], after.Tab("seo"));
        Assert.DoesNotContain("Keywords", page.Properties.Select(p => p.Name));
    }

    // AssignTabs gives a property on a composition's tab a tab of the type's own at the save (D275), with that tab's
    // number: at a tie the type's own comes first, so it jumped ahead of Hero's Media tab on both pages
    [Fact]
    public void ZA481_a_tab_made_the_types_own_at_the_save_stays_where_the_compositions_tab_was()
    {
        var page = Article();
        page.Properties.Insert(2, Own("Note", 3, "seo"));
        Assert.Equal(["Content", "Media", "Seo", "Settings"], page.Tabs());
        var shownBefore = TabPropertyOrder.MergedTabs(page.Type, page.Compositions).Where(t => !t.IsSystemTab).ToList();
        var ownBefore = page.Type.Tabs.ToList();

        StructureTabs.AssignTabs(page.Type, page.Properties.Where(page.IsOwn).ToList(), page.Compositions.SelectMany(c => c.Tabs));
        Assert.Equal(["Content", "Seo", "Media", "Settings"], page.Tabs());

        StructureTabs.KeepPlaces(page.Type, page.Compositions, shownBefore, ownBefore);

        Assert.Equal(["Content", "Media", "Seo", "Settings"], page.Tabs());
        Assert.True(TabPropertyOrder.IsOwnTab(page.Type, page.TabNamed("Seo")));
        Assert.Equal((2, 2), (page.Compositions[0].Tabs.Single(t => t.Name == "Media").SortOrder,
            page.Compositions[1].Tabs.Single(t => t.Name == "Seo").SortOrder));
        Assert.Equal(["Content", "Media", "Seo", "Settings"], page.Reloaded().Tabs());
    }

    [Fact]
    public void ZA484_a_new_tab_goes_after_every_tab_shown_the_compositions_too()
    {
        var page = Article();

        // The type's own tabs + 1 was 3: between the compositions' tabs (2) and Settings (4)
        Assert.Equal(5, TabPropertyOrder.NextTabSortOrder(page.Type, page.Compositions));
        page.TabNamed("Settings").SortOrder = 1;
        Assert.Equal(3, TabPropertyOrder.NextTabSortOrder(page.Type, page.Compositions));
        Assert.Equal(1, TabPropertyOrder.NextTabSortOrder(new ContentType { IsComposition = true }, []));
    }

    // The content type page's "Discard changes?" (D260) compares what it edits: the moves of Reorder are changes to it
    [Fact]
    public void ZP140_every_move_in_reorder_is_an_unsaved_change_to_the_content_type_page()
    {
        foreach (var move in new Action<Page>[]
                 {
                     p => Assert.True(TabPropertyOrder.MoveTo(p.Properties, p.Property("Intro"), 3, p.IsOwn)),
                     p => Assert.True(TabPropertyOrder.Move(p.Properties, p.Property("Intro"), down: true, p.IsOwn)),
                     p => p.Property("Footer").SortOrder = 7,
                     p => Assert.True(TabPropertyOrder.MoveTabTo(p.Type, p.Compositions, p.TabNamed("Settings"), 0)),
                     p => p.TabNamed("Settings").SortOrder = 9,
                     p =>
                     {
                         Assert.True(TabPropertyOrder.MoveCompositionTo(p.Type, p.Compositions, p.Compositions[1], 0));
                         TabPropertyOrder.TakeCompositions(p.Properties, p.Compositions, p.IsOwn);
                     }
                 })
        {
            var page = Article();
            var edited = new EditedValues();
            edited.Remember(page.Edited());
            Assert.False(edited.Differ(page.Edited()));

            move(page);

            Assert.True(edited.Differ(page.Edited()));
        }
    }

    private static Tab Tab(string name, int sortOrder) => new() { Name = name, SortOrder = sortOrder };

    private static PropertyType Own(string name, int sortOrder, string tab) =>
        new() { Name = name, Alias = name.ToLowerInvariant(), SortOrder = sortOrder, TabAlias = tab };

    private static PropertyType Inherited(string name, int sortOrder, string tab) =>
        new() { Name = name, Alias = name.ToLowerInvariant(), SortOrder = sortOrder, TabAlias = tab, IsFromComposition = true };

    private static ContentType Composition(string name, List<Tab> tabs, List<PropertyType> properties)
    {
        var composition = new ContentType { Name = name, Alias = name.ToLowerInvariant(), IsComposition = true, ContentProperties = properties };
        composition.Tabs.AddRange(tabs);
        return composition;
    }

    // The content type page's state as it loads a type (ContentTypeEditor.CompositionsInit): its own properties in its
    // list, each composition's after them in the type's order; the query gives the compositions in another order
    private sealed class Page
    {
        public required ContentType Type { get; init; }
        public required List<ContentType> Compositions { get; init; }
        public required List<PropertyType> Properties { get; init; }

        public static Page Load(ContentType type, IEnumerable<ContentType> queried)
        {
            var compositions = TabPropertyOrder.InTypeOrder(queried, type);
            var properties = type.ContentProperties;
            foreach (var composition in compositions)
            {
                properties.AddRange(composition.ContentProperties);
            }

            // The page orders its tabs as it loads (SortTabsInOrder), which marks the compositions' tabs as theirs
            _ = TabPropertyOrder.MergedTabs(type, compositions);
            return new Page { Type = type, Compositions = compositions, Properties = properties };
        }

        public bool IsOwn(PropertyType property) => TabPropertyOrder.IsOwnProperty(Type, property);

        public PropertyType Property(string name) => Properties.Single(p => p.Name == name);

        public Tab TabNamed(string name) => TabPropertyOrder.MergedTabs(Type, Compositions).Single(t => t.Name == name);

        public string[] Tab(string alias) => TabPropertyOrder.Order(Properties, alias, IsOwn).Select(p => p.Name!).ToArray();

        public string[] Tabs() => TabPropertyOrder.MergedTabs(Type, Compositions)
            .Where(t => !t.IsSystemTab).Select(t => t.Name).ToArray();

        // What the page's unsaved-changes guard compares (ContentTypeEditor.EditedNow): these, among the type's fields
        public object Edited() => new { Type.CompositionIds, Type.Tabs, Properties };

        public string Snapshot() => EditedValues.Snapshot(new { Edited = Edited(), CompositionTabs = Compositions.SelectMany(c => c.Tabs) });

        // What the content page shows after the save (ContentEditor): the type as saved, its own properties in the
        // page's order, and each composition as it saved itself, read again (new objects, the query's own order)
        public Page Reloaded()
        {
            var saved = new ContentType
            {
                Name = Type.Name, Alias = Type.Alias, CompositionIds = [.. Type.CompositionIds],
                ContentProperties = Properties.Where(IsOwn).Select(Copy).ToList(),
                Tabs = Type.Tabs.Select(CopyTab).ToList()
            };
            var compositions = Compositions.Select(c =>
            {
                var copy = new ContentType
                {
                    Id = c.Id, Name = c.Name, Alias = c.Alias, IsComposition = true,
                    ContentProperties = c.ContentProperties.Select(Copy).ToList(), Tabs = c.Tabs.Select(CopyTab).ToList()
                };
                return copy;
            }).Reverse().ToList();
            return Load(saved, compositions);
        }

        private static PropertyType Copy(PropertyType p) => new()
        {
            Id = p.Id, Name = p.Name, Alias = p.Alias, SortOrder = p.SortOrder, TabAlias = p.TabAlias,
            IsFromComposition = p.IsFromComposition
        };

        private static Tab CopyTab(Tab t) => new() { Id = t.Id, Name = t.Name, SortOrder = t.SortOrder, IsSystemTab = t.IsSystemTab };
    }
}
