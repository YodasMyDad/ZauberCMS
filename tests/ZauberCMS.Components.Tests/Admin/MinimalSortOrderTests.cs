using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// ZP-170 (Roadmap D350): a move on the content type page (Up/Down, a drag or a typed number in Reorder) writes only
/// the sort orders it has to, as Umbraco's sorter does: the moved row its previous neighbour's + 1 (0 when first), the
/// type's own after it one more while they tie with it or fall below it, until a gap; a composition's never. A move
/// gave the whole run it landed in new numbers (D300), so a move and its reverse left numbers changed and the page asked
/// "Discard changes?" while it looked as loaded, and one Up on a composition's own page numbered its tabs 1, 2, 3, which
/// moved them on every type that uses it. A move undone gives the numbers the page loaded back.
/// </summary>
public class MinimalSortOrderTests
{
    private const string Tab = "content";

    private static PropertyType Own(string name, int sortOrder, string tab = Tab) =>
        new() { Name = name, Alias = name.ToLowerInvariant(), SortOrder = sortOrder, TabAlias = tab };

    private static PropertyType Inherited(string name, int sortOrder, string tab = Tab) =>
        new() { Name = name, Alias = name.ToLowerInvariant(), SortOrder = sortOrder, TabAlias = tab, IsFromComposition = true };

    private static bool IsOwn(PropertyType property) => !property.IsFromComposition;

    private static string[] Shown(IReadOnlyList<PropertyType> properties) =>
        TabPropertyOrder.Order(properties, Tab, IsOwn).Select(p => p.Name!).ToArray();

    private static int[] Numbers(IEnumerable<PropertyType> properties) => properties.Select(p => p.SortOrder).ToArray();

    // The page remembers what it loaded for "Discard changes?" (D260) and the sort orders a move undone gives back
    private static (EditedValues Edited, RememberedSortOrders Remembered) Loaded(ContentType type, List<PropertyType> properties)
    {
        var edited = new EditedValues();
        edited.Remember(Edited(type, properties));
        var remembered = new RememberedSortOrders();
        remembered.Remember(type, properties);
        return (edited, remembered);
    }

    // What ContentTypeEditor.EditedNow compares, of these
    private static object Edited(ContentType type, List<PropertyType> properties) => new { type.Tabs, Properties = properties };

    // The content page: the type's own as saved (in the page's list order), then the composition's as it saved them
    private static string[] OnTheContentPage(IEnumerable<PropertyType> page) =>
        Shown(page.Where(IsOwn).Concat(page.Where(p => !IsOwn(p)))
            .Select(p => new PropertyType
            {
                Name = p.Name, SortOrder = p.SortOrder, TabAlias = p.TabAlias, IsFromComposition = p.IsFromComposition
            })
            .ToList());

    [Fact]
    public void ZP170_Up_and_Down_write_only_the_moved_property_where_there_is_a_gap()
    {
        var (a, b, c) = (Own("A", 10), Own("B", 20), Own("C", 30));
        List<PropertyType> properties = [a, b, c];

        Assert.True(TabPropertyOrder.Move(properties, c, down: false, IsOwn));
        Assert.Equal(["A", "C", "B"], Shown(properties));
        Assert.Equal([10, 20, 11], Numbers(properties));

        Assert.True(TabPropertyOrder.Move(properties, a, down: true, IsOwn));
        Assert.Equal(["C", "A", "B"], Shown(properties));
        Assert.Equal([12, 20, 11], Numbers(properties));
        Assert.Equal(["A", "B", "C"], properties.Select(p => p.Name));
    }

    [Fact]
    public void ZP170_the_ones_after_are_numbered_again_only_while_they_tie_or_fall_below()
    {
        // 1, 2, 3, 4 with no gap: all after the moved one follow it
        var (a, b, c, d, e) = (Own("A", 1), Own("B", 2), Own("C", 3), Own("D", 4), Own("E", 10));
        List<PropertyType> properties = [a, b, c, d, e];
        Assert.True(TabPropertyOrder.MoveTo(properties, e, 1, IsOwn));
        Assert.Equal(["A", "E", "B", "C", "D"], Shown(properties));
        Assert.Equal([1, 3, 4, 5, 2], Numbers(properties));

        // Until a gap: C at 5 stays
        (a, b, c, d) = (Own("A", 1), Own("B", 2), Own("C", 5), Own("D", 9));
        properties = [a, b, c, d];
        Assert.True(TabPropertyOrder.MoveTo(properties, d, 1, IsOwn));
        Assert.Equal(["A", "D", "B", "C"], Shown(properties));
        Assert.Equal([1, 3, 5, 2], Numbers(properties));
    }

    [Fact]
    public void ZP170_a_drag_writes_only_what_it_has_to_in_either_direction()
    {
        var (a, b, c, d, e) = (Own("A", 1), Own("B", 2), Own("C", 3), Own("D", 4), Own("E", 5));
        List<PropertyType> properties = [a, b, c, d, e];

        // A dropped after D: A takes D's + 1, E (which it then ties with) one more; B, C, D keep theirs
        Assert.True(TabPropertyOrder.MoveTo(properties, a, 3, IsOwn));
        Assert.Equal(["B", "C", "D", "A", "E"], Shown(properties));
        Assert.Equal([5, 2, 3, 4, 6], Numbers(properties));

        // E dropped first: 0, nothing after it ties
        Assert.True(TabPropertyOrder.MoveTo(properties, e, 0, IsOwn));
        Assert.Equal(["E", "B", "C", "D", "A"], Shown(properties));
        Assert.Equal([5, 2, 3, 4, 0], Numbers(properties));
    }

    [Fact]
    public void ZP170_a_number_typed_in_writes_only_its_row_and_a_move_undone_keeps_it()
    {
        var type = new ContentType();
        var (a, b, c) = (Own("A", 1), Own("B", 2), Own("C", 3));
        List<PropertyType> properties = [a, b, c];
        var (edited, remembered) = Loaded(type, properties);

        // Reorder's box: the sort order itself, as Umbraco's (ContentTypeReorder.SetPropertySortOrderAsync)
        c.SortOrder = 7;
        Assert.Equal([1, 2, 7], Numbers(properties));

        // B down past C and back: B's number comes back, C keeps the one typed in
        Assert.True(TabPropertyOrder.Move(properties, b, down: true, IsOwn, remembered));
        Assert.Equal([1, 8, 7], Numbers(properties));
        Assert.True(TabPropertyOrder.Move(properties, b, down: false, IsOwn, remembered));
        Assert.Equal([1, 2, 7], Numbers(properties));
        Assert.True(edited.Differ(Edited(type, properties)));

        // Typed back: no change
        c.SortOrder = 3;
        Assert.False(edited.Differ(Edited(type, properties)));
    }

    [Fact]
    public void ZP170_a_move_undone_gives_back_a_typed_number_it_had_passed_and_the_loaded_ones_when_back_as_loaded()
    {
        // A move after a number set by hand (in any box: Reorder's, the design view's on a composition's page, Edit
        // Tab) writes that row (A passes B, then ties with C): undone, C's typed number comes back, not the loaded one
        var type = new ContentType();
        var (a, b, c) = (Own("A", 1), Own("B", 2), Own("C", 5));
        List<PropertyType> properties = [a, b, c];
        var (_, remembered) = Loaded(type, properties);
        c.SortOrder = 3;
        Assert.True(TabPropertyOrder.MoveTo(properties, a, 1, IsOwn, remembered));
        Assert.Equal([3, 2, 4], Numbers(properties));
        Assert.True(TabPropertyOrder.MoveTo(properties, a, 0, IsOwn, remembered));
        Assert.Equal([1, 2, 3], Numbers(properties));

        // A number typed in that moved the row, then moves that put it back where it was loaded: as loaded, no change
        (a, b, c) = (Own("A", 1), Own("B", 2), Own("C", 3));
        properties = [a, b, c];
        (var edited, remembered) = Loaded(type, properties);
        c.SortOrder = 0;
        Assert.Equal(["C", "A", "B"], Shown(properties));
        Assert.True(TabPropertyOrder.Move(properties, c, down: true, IsOwn, remembered));
        Assert.True(TabPropertyOrder.Move(properties, c, down: true, IsOwn, remembered));
        Assert.Equal([1, 2, 3], Numbers(properties));
        Assert.False(edited.Differ(Edited(type, properties)));
    }

    // The audit of Phase 10z-2: a move back to the loaded order gave every row its loaded number, so D's typed 5,
    // which no move wrote, went back to 10
    [Fact]
    public void ZP170_a_move_back_to_the_loaded_order_keeps_a_typed_number_no_move_wrote()
    {
        var type = new ContentType();
        var (a, b, c, d) = (Own("A", 1), Own("B", 2), Own("C", 3), Own("D", 10));
        List<PropertyType> properties = [a, b, c, d];
        var (_, remembered) = Loaded(type, properties);
        d.SortOrder = 5;
        a.SortOrder = 4;
        Assert.Equal(["B", "C", "A", "D"], Shown(properties));

        Assert.True(TabPropertyOrder.Move(properties, a, down: false, IsOwn, remembered));
        Assert.True(TabPropertyOrder.Move(properties, a, down: false, IsOwn, remembered));

        Assert.Equal(["A", "B", "C", "D"], Shown(properties));
        Assert.Equal([1, 2, 3, 5], Numbers(properties));
    }

    // The audit of Phase 10z-2: Edit Tab puts its panel's copy of the tab in the tab's place (AddTab), so a tab moved
    // and back after an edit asked "Discard changes?": tabs are known by their id
    [Fact]
    public void ZP170_a_tab_edited_in_its_panel_moved_and_back_is_no_change()
    {
        var type = new ContentType();
        type.Tabs.AddRange([new Tab { Name = "One", SortOrder = 1 }, new Tab { Name = "Two", SortOrder = 2 },
            new Tab { Name = "Three", SortOrder = 3 }]);
        List<PropertyType> properties = [];
        var (edited, remembered) = Loaded(type, properties);
        var two = type.Tabs.Single(t => t.Name == "Two");
        var copy = new Tab { Id = two.Id, Name = two.Name, SortOrder = two.SortOrder };
        type.Tabs[type.Tabs.IndexOf(two)] = copy;

        Assert.True(TabPropertyOrder.MoveTabTo(type, [], copy, 2, remembered));
        Assert.Equal(["One", "Three", "Two"], Tabs(type));
        Assert.True(TabPropertyOrder.MoveTabTo(type, [], copy, 1, remembered));

        Assert.False(edited.Differ(Edited(type, properties)));
    }

    [Fact]
    public void ZP170_a_move_and_its_reverse_is_no_change_to_the_page()
    {
        // Every own property of a tab of the type's own, moved to every place and back, by Up/Down and by a drag
        for (var count = 2; count <= 5; count++)
        {
            for (var row = 0; row < count; row++)
            {
                for (var to = 0; to < count; to++)
                {
                    if (to == row)
                    {
                        continue;
                    }

                    var type = new ContentType();
                    var properties = Enumerable.Range(1, count).Select(i => Own($"P{i}", i)).ToList();
                    var (edited, remembered) = Loaded(type, properties);
                    var property = properties[row];

                    Assert.True(TabPropertyOrder.MoveTo(properties, property, to, IsOwn, remembered));
                    Assert.True(edited.Differ(Edited(type, properties)));
                    Assert.True(TabPropertyOrder.MoveTo(properties, property, row, IsOwn, remembered));

                    Assert.False(edited.Differ(Edited(type, properties)), $"{count} rows, {row} to {to} and back");
                }
            }
        }
    }

    [Fact]
    public void ZP170_without_what_the_page_remembered_a_move_undone_leaves_a_number_changed()
    {
        // Why the page remembers: Umbraco's numbering alone puts the row passed one higher, and nothing lowers it
        var type = new ContentType();
        var (a, b, c) = (Own("A", 1), Own("B", 2), Own("C", 3));
        List<PropertyType> properties = [a, b, c];
        var (edited, _) = Loaded(type, properties);

        Assert.True(TabPropertyOrder.Move(properties, c, down: false, IsOwn));
        Assert.True(TabPropertyOrder.Move(properties, c, down: true, IsOwn));

        Assert.Equal(["A", "B", "C"], Shown(properties));
        Assert.Equal([1, 3, 4], Numbers(properties));
        Assert.True(edited.Differ(Edited(type, properties)));
    }

    [Fact]
    public void ZP170_a_move_undone_past_a_compositions_properties_is_no_change_its_list_order_too()
    {
        // Between the composition's 1 and 2 there is no number: Intro, brought in from the end, shares 2 with Summary,
        // and the type's own list orders them (D300); undone, both its number and the list's order come back
        var type = new ContentType();
        var (title, body) = (Inherited("Title", 1), Inherited("Body", 2));
        var (summary, intro) = (Own("Summary", 2), Own("Intro", 5));
        List<PropertyType> properties = [summary, intro, title, body];
        var (edited, remembered) = Loaded(type, properties);
        Assert.Equal(["Title", "Summary", "Body", "Intro"], Shown(properties));

        Assert.True(TabPropertyOrder.MoveTo(properties, intro, 1, IsOwn, remembered));
        Assert.Equal(["Title", "Intro", "Summary", "Body"], Shown(properties));
        Assert.Equal((2, 2), (intro.SortOrder, summary.SortOrder));
        Assert.Equal(["Intro", "Summary", "Title", "Body"], properties.Select(p => p.Name));
        Assert.Equal(Shown(properties), OnTheContentPage(properties));

        Assert.True(TabPropertyOrder.MoveTo(properties, intro, 3, IsOwn, remembered));

        Assert.Equal(["Title", "Summary", "Body", "Intro"], Shown(properties));
        Assert.False(edited.Differ(Edited(type, properties)));
        Assert.Equal((1, 2), (title.SortOrder, body.SortOrder));
    }

    [Fact]
    public void ZP170_a_tab_moved_and_back_is_no_change_and_one_Up_writes_one_tab()
    {
        var type = new ContentType();
        type.Tabs.AddRange([new Tab { Name = "One", SortOrder = 1 }, new Tab { Name = "Two", SortOrder = 2 },
            new Tab { Name = "Three", SortOrder = 3 }]);
        var three = type.Tabs.Single(t => t.Name == "Three");
        List<PropertyType> properties = [];
        var (edited, remembered) = Loaded(type, properties);

        Assert.True(TabPropertyOrder.MoveTabTo(type, [], three, 0, remembered));
        Assert.Equal(["Three", "One", "Two"], Tabs(type));
        Assert.Equal([100, 1, 2, 0], type.Tabs.Select(t => t.SortOrder));
        Assert.True(TabPropertyOrder.MoveTabTo(type, [], three, 2, remembered));

        Assert.False(edited.Differ(Edited(type, properties)));
    }

    [Fact]
    public void ZP170_a_compositions_own_page_keeps_its_gaps()
    {
        // The composition's own page: every tab and property is its own. Types that use it sit their own between its
        // numbers, so one Up writes the one moved and leaves every gap
        var composition = new ContentType { IsComposition = true };
        composition.Tabs.AddRange([new Tab { Name = "Hero", SortOrder = 10 }, new Tab { Name = "Media", SortOrder = 20 },
            new Tab { Name = "Seo", SortOrder = 30 }]);
        var seo = composition.Tabs.Single(t => t.Name == "Seo");
        var (title, body, image) = (Own("Title", 10), Own("Body", 20), Own("Image", 30));
        List<PropertyType> properties = [title, body, image];

        Assert.True(TabPropertyOrder.MoveTabTo(composition, [], seo, 1));
        Assert.Equal(["Hero", "Seo", "Media"], Tabs(composition));
        Assert.Equal([100, 10, 20, 11], composition.Tabs.Select(t => t.SortOrder));

        Assert.True(TabPropertyOrder.Move(properties, image, down: false, p => TabPropertyOrder.IsOwnProperty(composition, p)));
        Assert.Equal([10, 20, 11], Numbers(properties));

        // On a type that uses it, its own Caption at 15 stays between Title and Body (numbered 1, 2, 3 it went last)
        var caption = Own("Caption", 15);
        List<PropertyType> onType = [caption, .. properties.Select(p => Inherited(p.Name!, p.SortOrder))];
        Assert.Equal(["Title", "Image", "Caption", "Body"], Shown(onType));
    }

    // Random tabs of the type's own and a composition's properties, ties and gaps, and random moves: a composition's
    // numbers are never written, the others keep their order, only the moved one and those right after it that it
    // meets are written, the content page shows what the type page showed, and every move undone is no change
    [Fact]
    public void ZP170_random_moves_write_only_what_they_have_to_and_undone_are_no_change()
    {
        for (var seed = 1; seed <= 400; seed++)
        {
            var random = new Random(seed);
            var own = Enumerable.Range(0, random.Next(1, 6)).Select(i => Own($"O{i}", random.Next(0, 7))).ToList();
            var inherited = Enumerable.Range(0, random.Next(0, 5)).Select(i => Inherited($"C{i}", random.Next(0, 7))).ToList();
            List<PropertyType> properties = [.. own, .. inherited];
            var inheritedNumbers = Numbers(inherited);

            for (var step = 0; step < 4; step++)
            {
                var property = own[random.Next(own.Count)];
                var before = TabPropertyOrder.Order(properties, Tab, IsOwn);
                var from = before.IndexOf(property);
                var to = random.Next(-1, before.Count + 1);
                var numbers = properties.ToDictionary(p => p, p => p.SortOrder);

                if (!TabPropertyOrder.MoveTo(properties, property, to, IsOwn))
                {
                    continue;
                }

                var after = TabPropertyOrder.Order(properties, Tab, IsOwn);
                var at = after.IndexOf(property);
                var context = $"seed {seed}, step {step}";
                Assert.True(Landing(before, property, to) == at, context);
                Assert.Equal(before.Where(p => p != property), after.Where(p => p != property));
                Assert.Equal(inheritedNumbers, Numbers(inherited));
                // Written: the moved one, and only a run of the type's own straight after it
                var written = properties.Where(p => p != property && p.SortOrder != numbers[p]).ToList();
                Assert.All(written, p => Assert.True(IsOwn(p) && after.Skip(at + 1).TakeWhile(IsOwn).Contains(p), context));
                Assert.Equal(after.Select(p => p.Name!), OnTheContentPage(properties));
            }

            MovedAndUndone(seed);
        }
    }

    // Moves with what the page remembered (after a number typed in, sometimes), then each undone in turn (the row put
    // back where it was): as before the moves, its numbers and the list's order too
    private static void MovedAndUndone(int seed)
    {
        var random = new Random(seed * 7919);
        var type = new ContentType();
        var own = Enumerable.Range(0, random.Next(1, 6)).Select(i => Own($"O{i}", random.Next(0, 7))).ToList();
        var inherited = Enumerable.Range(0, random.Next(0, 5)).Select(i => Inherited($"C{i}", random.Next(0, 7))).ToList();
        // The page's list: the type's own in their stored order (not always the order shown), then the composition's
        var shuffled = own.OrderBy(_ => random.Next()).ToList();
        List<PropertyType> properties = [.. shuffled, .. inherited];
        var (edited, remembered) = Loaded(type, properties);
        if (random.Next(2) == 0)
        {
            // A number set by hand before the moves
            own[random.Next(own.Count)].SortOrder = random.Next(0, 8);
            edited.Remember(Edited(type, properties));
        }

        var undo = new Stack<(PropertyType Property, int From)>();
        var steps = random.Next(1, 6);
        for (var step = 0; step < steps; step++)
        {
            var property = own[random.Next(own.Count)];
            var from = TabPropertyOrder.Order(properties, Tab, IsOwn).IndexOf(property);
            if (TabPropertyOrder.MoveTo(properties, property, random.Next(-1, properties.Count + 1), IsOwn, remembered))
            {
                undo.Push((property, from));
            }
        }

        while (undo.TryPop(out var move))
        {
            Assert.True(TabPropertyOrder.MoveTo(properties, move.Property, move.From, IsOwn, remembered), $"seed {seed}");
        }

        Assert.False(edited.Differ(Edited(type, properties)), $"seed {seed}");
    }

    // Where a move to place "to" puts a row: there, or on past the composition rows that share a number (no number
    // puts it between them), in the direction of the move
    private static int Landing(List<PropertyType> order, PropertyType row, int to)
    {
        var from = order.IndexOf(row);
        to = Math.Clamp(to, 0, order.Count - 1);
        var step = to > from ? 1 : -1;
        for (; to >= 0 && to < order.Count; to += step)
        {
            List<PropertyType> moved = [.. order.Where(p => p != row)];
            moved.Insert(to, row);
            var before = moved.Take(to).LastOrDefault(p => !IsOwn(p));
            var after = moved.Skip(to + 1).FirstOrDefault(p => !IsOwn(p));
            if (before is null || after is null || before.SortOrder < after.SortOrder)
            {
                return to;
            }
        }

        return from;
    }

    private static string[] Tabs(ContentType type) =>
        TabPropertyOrder.MergedTabs(type, []).Where(t => !t.IsSystemTab).Select(t => t.Name).ToArray();
}
