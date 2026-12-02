using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using ZauberCMS.Components.Trees;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Shared;

/// <summary>
/// ZA-417 (Roadmap D320, D321): the trees follow the page shown by opening the levels above it, but an item past its
/// level's "Show more" (the 101st child) was not loaded, so nothing was selected. The content and media trees now
/// bring the level to the item they show: the pages up to its own (at most ten), else a page around it with "Show
/// previous" above, drawn again so Radzen has the items in order; then they select it and scroll to it.
/// </summary>
public class TreeRevealTests
{
    private static readonly ContentType PageType = new() { Name = "Page", Alias = "page" };

    // ---- the level's rows (TreeLevelPages) ----

    [Fact]
    public async Task ZA417_an_item_past_show_more_is_reached_by_loading_the_pages_up_to_its_own()
    {
        var level = new FakeLevel(250);
        var rows = TreeLevelPages.Rows(await level.LoadAsync(new TreeLevelRequest(0, 100)), level.ParentId);
        level.Asked.Clear();

        var change = await TreeLevelPages.RevealAsync<Item>(rows, level.ParentId, level.Items[150].Id, i => i.Id, level.LoadAsync);

        Assert.Equal(TreeLevelChange.Added, change);
        Assert.Equal(level.Items.Take(200), rows.OfType<Item>());
        var more = Assert.IsType<TreeLoadMore>(rows[^1]);
        Assert.Equal((200, 250, false), (more.Skip, more.TotalItems, more.Previous));
        // Where the item is, then the one page after the rows
        Assert.Equal([new TreeLevelRequest(0, 0) { TargetId = level.Items[150].Id }, new TreeLevelRequest(100, 100)], level.Asked);
    }

    [Theory]
    [InlineData(1099, true)]
    [InlineData(1100, false)]
    public async Task ZA417_an_item_up_to_ten_pages_on_is_loaded_up_to_and_one_further_has_a_page_around_it(int index,
        bool loadedUpTo)
    {
        var level = new FakeLevel(2000);
        var rows = TreeLevelPages.Rows(await level.LoadAsync(new TreeLevelRequest(0, 100)), level.ParentId);

        var change = await TreeLevelPages.RevealAsync<Item>(rows, level.ParentId, level.Items[index].Id, i => i.Id, level.LoadAsync);

        Assert.Equal(loadedUpTo ? TreeLevelChange.Added : TreeLevelChange.Reordered, change);
        Assert.Contains(level.Items[index], rows);
        Assert.Equal(loadedUpTo ? 1100 : 100, rows.OfType<Item>().Count());
    }

    [Fact]
    public async Task ZA417_an_item_far_down_is_shown_with_a_page_around_it_between_show_previous_and_show_more()
    {
        var level = new FakeLevel(2000);
        var rows = TreeLevelPages.Rows(await level.LoadAsync(new TreeLevelRequest(0, 100)), level.ParentId);
        var target = level.Items[1500];
        level.Asked.Clear();

        var change = await TreeLevelPages.RevealAsync<Item>(rows, level.ParentId, target.Id, i => i.Id, level.LoadAsync);

        Assert.Equal(TreeLevelChange.Reordered, change);
        // The level is searched for the item once; the page around it is read from the position found
        Assert.Equal([new TreeLevelRequest(0, 0) { TargetId = target.Id }, new TreeLevelRequest(1450, 100)], level.Asked);
        var previous = Assert.IsType<TreeLoadMore>(rows[0]);
        Assert.Equal((1450, true, 100, 1450), (previous.Skip, previous.Previous, previous.NextCount, previous.NotShownCount));
        Assert.Equal(level.Items.Skip(1450).Take(100), rows.OfType<Item>());
        Assert.Equal(target, rows[51]);
        var more = Assert.IsType<TreeLoadMore>(rows[^1]);
        Assert.Equal((1550, false, 450), (more.Skip, more.Previous, more.NotShownCount));
    }

    [Fact]
    public async Task ZA417_show_previous_and_show_more_page_on_from_a_page_around_an_item()
    {
        var level = new FakeLevel(2000);
        // The page around the 1,501st item
        var rows = TreeLevelPages.Rows(await level.LoadAsync(new TreeLevelRequest(1450, 100)), level.ParentId);

        var before = await TreeLevelPages.LoadPageAsync<Item>(rows, (TreeLoadMore)rows[0], level.LoadAsync);
        var after = await TreeLevelPages.LoadPageAsync<Item>(rows, (TreeLoadMore)rows[^1], level.LoadAsync);

        // Items put before the drawn ones: the tree is drawn again; after them: not
        Assert.Equal((TreeLevelChange.Reordered, TreeLevelChange.Added), (before, after));
        Assert.Equal(level.Items.Skip(1350).Take(300), rows.OfType<Item>());
        Assert.Equal(1350, ((TreeLoadMore)rows[0]).Skip);
        Assert.Equal(1650, ((TreeLoadMore)rows[^1]).Skip);
    }

    [Fact]
    public async Task ZA417_an_item_before_a_page_around_another_is_reached_by_the_pages_down_to_its_own()
    {
        var level = new FakeLevel(2000);
        var rows = TreeLevelPages.Rows(await level.LoadAsync(new TreeLevelRequest(1450, 100)), level.ParentId);

        var change = await TreeLevelPages.RevealAsync<Item>(rows, level.ParentId, level.Items[1300].Id, i => i.Id, level.LoadAsync);

        Assert.Equal(TreeLevelChange.Reordered, change);
        Assert.Equal(level.Items.Skip(1250).Take(300), rows.OfType<Item>());
        Assert.Equal(1250, ((TreeLoadMore)rows[0]).Skip);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(75)]
    [InlineData(99)]
    public async Task ZA417_an_item_on_the_first_page_far_before_a_page_around_another_is_shown_with_the_first_page(
        int index)
    {
        var level = new FakeLevel(2000);
        var rows = TreeLevelPages.Rows(await level.LoadAsync(new TreeLevelRequest(1450, 100)), level.ParentId);

        var change = await TreeLevelPages.RevealAsync<Item>(rows, level.ParentId, level.Items[index].Id, i => i.Id,
            level.LoadAsync);

        // Back to an early page: the level as it opens, not a shorter page from its start
        Assert.Equal(TreeLevelChange.Reordered, change);
        Assert.Equal(level.Items.Take(100), rows.OfType<Item>());
        Assert.IsNotType<TreeLoadMore>(rows[0]);
        Assert.Equal(100, ((TreeLoadMore)rows[^1]).Skip);
    }

    [Theory]
    [InlineData(150)]
    [InlineData(1500)]
    public async Task ZA417_a_reveal_for_an_item_no_longer_shown_leaves_the_level_as_it_is(int index)
    {
        var level = new FakeLevel(2000);
        var rows = TreeLevelPages.Rows(await level.LoadAsync(new TreeLevelRequest(0, 100)), level.ParentId);
        var shown = rows.ToList();
        var current = true;

        // A navigation since, while the level was read
        var change = await TreeLevelPages.RevealAsync<Item>(rows, level.ParentId, level.Items[index].Id, i => i.Id,
            async request =>
            {
                var page = await level.LoadAsync(request);
                current = false;
                return page;
            }, () => current);

        Assert.Equal(TreeLevelChange.None, change);
        Assert.Equal(shown, rows);
    }

    [Theory]
    [InlineData(150)]
    [InlineData(1500)]
    public async Task ZA417_a_reveal_cut_short_after_it_read_the_pages_leaves_the_level_as_it_is(int index)
    {
        var level = new FakeLevel(2000);
        var rows = TreeLevelPages.Rows(await level.LoadAsync(new TreeLevelRequest(0, 100)), level.ParentId);
        var shown = rows.ToList();

        // A navigation since, while the pages up to the item (150) or around it (1500) were read
        var change = await TreeLevelPages.RevealAsync<Item>(rows, level.ParentId, level.Items[index].Id, i => i.Id,
            level.LoadAsync, () => level.Asked.Count < 3);

        Assert.Equal(TreeLevelChange.None, change);
        Assert.Equal(shown, rows);
    }

    [Theory]
    [InlineData(450, 450)]
    [InlineData(449, 399)]
    public async Task ZA417_an_item_up_to_ten_pages_before_the_rows_is_loaded_down_to_and_one_further_has_a_page_around_it(
        int index, int firstShown)
    {
        var level = new FakeLevel(2000);
        // The page around the 1,501st item
        var rows = TreeLevelPages.Rows(await level.LoadAsync(new TreeLevelRequest(1450, 100)), level.ParentId);

        var change = await TreeLevelPages.RevealAsync<Item>(rows, level.ParentId, level.Items[index].Id, i => i.Id, level.LoadAsync);

        Assert.Equal(TreeLevelChange.Reordered, change);
        Assert.Equal(level.Items[firstShown], rows.OfType<Item>().First());
        Assert.Equal(firstShown, ((TreeLoadMore)rows[0]).Skip);
        Assert.Contains(level.Items[index], rows);
    }

    // ZA-491: a load meanwhile (the editor's "Show more") brought the item into the rows while the reveal read where
    // it is; the reveal then put a page around the item in place of the rows the editor had loaded
    [Fact]
    public async Task ZA491_a_reveal_leaves_the_rows_alone_when_a_load_meanwhile_brought_the_item_into_them()
    {
        var level = new FakeLevel(300);
        var rows = TreeLevelPages.Rows(await level.LoadAsync(new TreeLevelRequest(0, 100)), level.ParentId);
        var more = (TreeLoadMore)rows[^1];

        var change = await TreeLevelPages.RevealAsync<Item>(rows, level.ParentId, level.Items[150].Id, i => i.Id,
            async request =>
            {
                if (request.TargetId != null)
                {
                    // "Show more" chosen while the reveal reads where the item is
                    await TreeLevelPages.LoadPageAsync<Item>(rows, more, level.LoadAsync);
                }

                return await level.LoadAsync(request);
            });

        Assert.Equal(TreeLevelChange.None, change);
        Assert.Equal(level.Items.Take(200), rows.OfType<Item>());
        Assert.Equal(200, ((TreeLoadMore)rows[^1]).Skip);
    }

    // ZA-491: the editor's "Show more" took the row a reveal was filling with the pages up to its item; the reveal then
    // gave up, and the item further down was not brought in
    [Fact]
    public async Task ZA491_a_reveal_whose_row_a_load_meanwhile_took_looks_at_the_rows_again()
    {
        var level = new FakeLevel(600);
        var rows = TreeLevelPages.Rows(await level.LoadAsync(new TreeLevelRequest(0, 100)), level.ParentId);
        var more = (TreeLoadMore)rows[^1];
        var clicked = false;

        var change = await TreeLevelPages.RevealAsync<Item>(rows, level.ParentId, level.Items[450].Id, i => i.Id,
            async request =>
            {
                if (request.TargetId == null && !clicked)
                {
                    // "Show more" chosen while the reveal reads the pages up to its item
                    clicked = true;
                    await TreeLevelPages.LoadPageAsync<Item>(rows, more, level.LoadAsync);
                }

                return await level.LoadAsync(request);
            });

        Assert.Equal(TreeLevelChange.Added, change);
        Assert.Equal(level.Items.Take(500), rows.OfType<Item>());
        Assert.Equal(500, ((TreeLoadMore)rows[^1]).Skip);
    }

    [Fact]
    public async Task ZP160_the_public_helper_refuses_null_arguments()
    {
        var level = new FakeLevel(10);
        var rows = TreeLevelPages.Rows(await level.LoadAsync(new TreeLevelRequest(0, 100)), level.ParentId);
        var row = new TreeLoadMore { Skip = 5, TotalItems = 10 };

        Assert.Throws<ArgumentNullException>(() => TreeLevelPages.Rows<Item>(null!, null));
        Assert.Throws<ArgumentNullException>(() => TreeLevelPages.LevelsTo(Guid.NewGuid(), null, null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() => TreeLevelPages.LoadPageAsync<Item>(null!, row, level.LoadAsync));
        await Assert.ThrowsAsync<ArgumentNullException>(() => TreeLevelPages.LoadPageAsync<Item>(rows, null!, level.LoadAsync));
        await Assert.ThrowsAsync<ArgumentNullException>(() => TreeLevelPages.LoadPageAsync<Item>(rows, row, null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            TreeLevelPages.RevealAsync<Item>(null!, null, Guid.NewGuid(), i => i.Id, level.LoadAsync));
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            TreeLevelPages.RevealAsync<Item>(rows, null, Guid.NewGuid(), null!, level.LoadAsync));
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            TreeLevelPages.RevealAsync<Item>(rows, null, Guid.NewGuid(), i => i.Id, null!));
    }

    [Fact]
    public void ZA417_the_levels_to_an_item_are_its_ancestors_then_its_own()
    {
        var (root, parent, item) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        Assert.Equal(new (Guid?, Guid)[] { (null, root), (root, parent), (parent, item) },
            TreeLevelPages.LevelsTo(item, parent, [root, parent, item]));
        // An item whose path is not known: its own level only
        Assert.Equal(new (Guid?, Guid)[] { (parent, item) }, TreeLevelPages.LevelsTo(item, parent, []));
        Assert.Equal(new (Guid?, Guid)[] { (null, root) }, TreeLevelPages.LevelsTo(root, null, [root]));
    }

    [Fact]
    public async Task ZA417_an_item_already_shown_or_not_in_the_level_loads_nothing_more()
    {
        var level = new FakeLevel(250);
        var rows = TreeLevelPages.Rows(await level.LoadAsync(new TreeLevelRequest(0, 100)), level.ParentId);
        var shown = rows.ToList();
        level.Asked.Clear();

        var already = await TreeLevelPages.RevealAsync<Item>(rows, level.ParentId, level.Items[99].Id, i => i.Id, level.LoadAsync);
        Assert.Empty(level.Asked);
        var elsewhere = await TreeLevelPages.RevealAsync<Item>(rows, level.ParentId, Guid.NewGuid(), i => i.Id, level.LoadAsync);

        Assert.Equal((TreeLevelChange.None, TreeLevelChange.None), (already, elsewhere));
        Assert.Single(level.Asked);
        Assert.Equal(shown, rows);
    }

    [Fact]
    public async Task ZA417_a_row_no_longer_in_its_level_loads_nothing_into_it()
    {
        var level = new FakeLevel(250);
        var rows = TreeLevelPages.Rows(await level.LoadAsync(new TreeLevelRequest(0, 100)), level.ParentId);
        var gone = new TreeLoadMore { ParentId = level.ParentId, Skip = 100, TotalItems = 250 };

        var change = await TreeLevelPages.LoadPageAsync<Item>(rows, gone, level.LoadAsync);

        Assert.Equal(TreeLevelChange.None, change);
        Assert.Equal(101, rows.Count);
    }

    // ---- the content and media trees ----

    [Fact]
    public async Task ZA417_the_content_tree_selects_the_101st_child_shown_when_its_level_opens()
    {
        var site = ContentSite(250);
        var target = site.Shown(100);

        var html = await AdminRenderer.RenderAsync<ContentTree>(site.AddServices, new Dictionary<string, object?>
        {
            [nameof(ContentTree.Value)] = target
        });

        Assert.Equal([target.Id.ToString("D")], SelectedItems(html));
        Assert.Equal(201, Regex.Count(html, $"{TreeExtensions.TreeItemAttribute}=\"")); // the root page, 200 children
        Assert.Contains("Show 50 more (50 not shown)", html);
    }

    [Fact]
    public async Task ZA417_the_content_tree_selects_and_scrolls_to_the_101st_child_shown_after_its_level_was_drawn()
    {
        var site = ContentSite(250);
        await using var rendered = await site.RenderAsync<ContentTree>();
        Assert.Equal(100, rendered.Nodes().Count(n => n.Child));

        var target = site.Shown(150);
        await rendered.SetValueAsync(target);

        var nodes = rendered.Nodes();
        Assert.Equal(target.Id, Assert.Single(nodes, n => n.Selected).Id);
        Assert.Equal(200, nodes.Count(n => n.Child));
        Assert.Contains(target.Id.ToString("D"), rendered.Js.Calls("scrollToItem"));
        // Added after the drawn ones: not drawn again
        Assert.Empty(rendered.Js.Calls("focusTreeIfLost"));
    }

    [Fact]
    public async Task ZA417_a_page_far_down_its_level_is_shown_in_order_with_show_previous_above_it()
    {
        var site = ContentSite(2000);
        await using var rendered = await site.RenderAsync<ContentTree>();
        site.Asked.Clear();

        var target = site.Shown(1500);
        await rendered.SetValueAsync(target);

        var nodes = rendered.Nodes();
        Assert.Equal(target.Id, Assert.Single(nodes, n => n.Selected).Id);
        Assert.Equal(site.Children.Skip(1450).Take(100).Select(c => (Guid?)c.Id), nodes.Where(n => n.Child).Select(n => n.Id));
        Assert.Contains(nodes, n => n.Text.StartsWith("Show 100 previous", StringComparison.Ordinal));
        // Drawn again as a new tree (which gets the focus back if it had it), each item in its place for the arrow
        // keys and the screen reader's count: the "Show previous" row first, then the page
        Assert.NotEmpty(rendered.Js.Calls("focusTreeIfLost"));
        Assert.Equal(Enumerable.Range(2, 100), nodes.Where(n => n.Child).Select(n => n.PosInSet));
        // Where it is and the page around it; the tree drawn again opens the level it has
        Assert.Equal(2, site.Asked.Count);

        await rendered.ClickAsync(nodes.Single(n => n.Text.StartsWith("Show 100 previous", StringComparison.Ordinal)));

        nodes = rendered.Nodes();
        // The item that was first stays where it was on the screen as the page above it is drawn
        Assert.Equal([site.Children[1450].Id.ToString("D")], rendered.Js.Calls("rememberPlace"));
        Assert.Single(rendered.Js.Calls("restorePlace"));
        Assert.Equal(site.Children.Skip(1350).Take(200).Select(c => (Guid?)c.Id), nodes.Where(n => n.Child).Select(n => n.Id));
        Assert.Equal(Enumerable.Range(2, 200), nodes.Where(n => n.Child).Select(n => n.PosInSet));
        Assert.Equal(target.Id, Assert.Single(nodes, n => n.Selected).Id);
        Assert.Empty(rendered.Errors);
    }

    [Fact]
    public async Task ZA417_the_media_tree_selects_the_101st_item_of_an_open_folder()
    {
        var folder = new Media { Id = Guid.NewGuid(), Name = "Photos", MediaType = MediaType.Folder };
        var items = Enumerable.Range(0, 250).Select(i => new Media
        {
            Id = Guid.NewGuid(), Name = $"Photo {i:000}", MediaType = MediaType.Document, ParentId = folder.Id
        }).ToList();
        var target = new Media { Id = items[120].Id, Name = items[120].Name, MediaType = MediaType.Document, ParentId = folder.Id };
        var treeState = new TreeState();
        treeState.NodeExpanded(folder.Id);

        var html = await AdminRenderer.RenderAsync<MediaTree>(services =>
        {
            AdminRenderer.AddActionsMenuServices(services);
            services.AddSingleton(treeState);
            services.AddSingleton(Fake<IMediaService>.Create((method, args) => method.Name switch
            {
                nameof(IMediaService.GetMediaTreeLevelAsync) => Task.FromResult(MediaLevel((MediaTreeLevelParameters)args![0]!,
                    folder, items)),
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            }));
        }, new Dictionary<string, object?> { [nameof(MediaTree.Value)] = target });

        Assert.Equal([target.Id.ToString("D")], SelectedItems(html));
        Assert.Contains("Show 50 more (50 not shown)", html);
    }

    [Fact]
    public async Task ZA417_a_page_whose_parent_is_past_its_level_s_show_more_is_selected()
    {
        // The 151st child of the root page has the page shown: the follow opens the root and that child
        var site = ContentSite(250);
        var parent = site.Children[150];
        var grandchildren = Enumerable.Range(0, 3).Select(i => new Content
        {
            Id = Guid.NewGuid(), Name = $"Below {i}", ParentId = parent.Id, ContentType = PageType, Published = true
        }).ToList();
        site.Below[parent.Id] = grandchildren;
        var target = new Content
        {
            Id = grandchildren[2].Id, Name = grandchildren[2].Name, ParentId = parent.Id, ContentType = PageType,
            Published = true, Path = [site.Root.Id, parent.Id, grandchildren[2].Id]
        };
        var treeState = new TreeState();
        treeState.NodeExpanded(site.Root.Id);
        treeState.NodeExpanded(parent.Id);

        var html = await AdminRenderer.RenderAsync<ContentTree>(services =>
        {
            site.AddServices(services);
            services.AddSingleton(treeState);
        }, new Dictionary<string, object?> { [nameof(ContentTree.Value)] = target });

        Assert.Equal([target.Id.ToString("D")], SelectedItems(html));
        // The root's level brought to the parent (its pages up to the parent's), then the parent's level
        Assert.Contains(parent.Id.ToString("D"), html);
        Assert.Contains("Show 50 more (50 not shown)", html);
    }

    // A level that finished loading after the tree was reloaded was kept over the reload's: "Show more" on the level
    // shown then did nothing (its list was not the one kept)
    [Fact]
    public async Task ZA417_a_level_read_before_a_reload_is_not_kept_over_it()
    {
        var site = ContentSite(250);
        await using var rendered = await site.RenderAsync<ContentTree>();
        var held = new TaskCompletionSource();
        site.Hold = held.Task;

        // A reload whose level is still loading, then another one, whose level is read at once
        await rendered.RefreshAsync();
        site.Hold = null;
        await rendered.RefreshAsync();
        held.SetResult();
        await rendered.SettleAsync();
        await rendered.ClickAsync(rendered.Nodes().Single(n => n.Text.StartsWith("Show 100 more", StringComparison.Ordinal)));

        Assert.Equal(200, rendered.Nodes().Count(n => n.Child));
        Assert.Empty(rendered.Errors);
    }

    // ZA-491: the top level is drawn from a copy made after each load; a load that ended after another one changed the
    // level went into the list the copy was made from, and its page was not drawn
    [Fact]
    public async Task ZA491_show_previous_and_show_more_on_the_root_pages_at_once_both_load()
    {
        var roots = Enumerable.Range(0, 1500).Select(i => new Content
        {
            Id = Guid.NewGuid(), Name = $"Root {i:0000}", IsRootContent = true, ContentType = PageType, Published = true
        }).ToList();
        var held = new TaskCompletionSource();
        var shown = new Content
        {
            Id = roots[1300].Id, Name = roots[1300].Name, IsRootContent = true, ContentType = PageType, Published = true
        };
        await using var rendered = await RenderTreeAsync<ContentTree>(services =>
        {
            AdminRenderer.AddActionsMenuServices(services);
            services.AddSingleton(Fake<IContentService>.Create((_, args) => RootLevelAsync((ContentTreeLevelParameters)args![0]!)));
        }, roots.Select(r => r.Id).ToHashSet(), new Dictionary<string, object?> { [nameof(ContentTree.Value)] = shown });

        // A page around the 1,301st root page; "Show previous" waits for its page while "Show more" loads its own
        var nodes = rendered.Nodes();
        Assert.Equal(roots.Skip(1250).Take(100).Select(r => (Guid?)r.Id), nodes.Where(n => n.Child).Select(n => n.Id));
        var previous = rendered.BeginClick(nodes.Single(n => n.Text.StartsWith("Show 100 previous", StringComparison.Ordinal)));
        await rendered.SettleAsync();
        nodes = rendered.Nodes();
        await rendered.ClickAsync(nodes.Single(n => n.Text.StartsWith("Show 100 more", StringComparison.Ordinal)));
        held.SetResult();
        await previous;
        await rendered.SettleAsync();

        Assert.Equal(roots.Skip(1150).Take(300).Select(r => (Guid?)r.Id), rendered.Nodes().Where(n => n.Child).Select(n => n.Id));
        Assert.Empty(rendered.Errors);
        return;

        async Task<TreeLevel<Content>> RootLevelAsync(ContentTreeLevelParameters parameters)
        {
            if (parameters is { Skip: 1150, TargetId: null })
            {
                await held.Task;
            }

            return Page(roots, c => c.Id, parameters.Skip, parameters.Take, parameters.TargetId, parameters.Before,
                parameters.After);
        }
    }

    // ZA-492: a tree given its top level by its caller reloaded only that level's flags on a change: the same objects
    // kept Radzen's open nodes with their old levels, which the tree no longer held, so "Show more" in one did nothing
    [Fact]
    public async Task ZA492_show_more_in_an_open_node_of_a_tree_given_its_top_level_works_after_a_reload()
    {
        var site = ContentSite(250);
        IEnumerable<Content> given = [site.Root];
        await using var rendered = await RenderTreeAsync<ContentTree>(site.AddServices, site.Children.Select(c => c.Id).ToHashSet(),
            new Dictionary<string, object?> { [nameof(ContentTree.Data)] = given });
        Assert.Equal(100, rendered.Nodes().Count(n => n.Child));

        // A change to content reloads the tree
        await rendered.RefreshAsync();
        await rendered.ClickAsync(rendered.Nodes().Single(n => n.Text.StartsWith("Show 100 more", StringComparison.Ordinal)));

        Assert.Equal(200, rendered.Nodes().Count(n => n.Child));
        Assert.Empty(rendered.Errors);
    }

    // ZA-490: a level was marked as brought to the item shown before its queries ran; a navigation that cut the reveal
    // short left the mark, so going back to that item loaded nothing and selected nothing
    [Fact]
    public async Task ZA490_an_item_whose_reveal_a_navigation_cut_short_is_brought_into_its_level_when_shown_again()
    {
        var site = ContentSite(250);
        await using var rendered = await site.RenderAsync<ContentTree>();
        var target = site.Shown(150);
        var held = new TaskCompletionSource();
        site.Hold = held.Task;

        // The 151st child shown; while its level is still asked where it is, a page with no node here is shown
        var reveal = rendered.BeginSetParameter(nameof(ContentTree.Value), target);
        await rendered.SetParameterAsync(nameof(ContentTree.Value), null);
        site.Hold = null;
        held.SetResult();
        await reveal;
        await rendered.SettleAsync();
        Assert.Equal(100, rendered.Nodes().Count(n => n.Child));

        // Back to the 151st
        await rendered.SetValueAsync(site.Shown(150));

        var nodes = rendered.Nodes();
        Assert.Equal(target.Id, Assert.Single(nodes, n => n.Selected).Id);
        Assert.Equal(200, nodes.Count(n => n.Child));
        Assert.Empty(rendered.Errors);
    }

    // ZA-490: a reveal went on only while the page it started for was shown; a navigation to another page under the
    // same node (past its level's "Show more") cut it short, and the new page's own pass had skipped the level its
    // mark said was on the way: nothing brought the level to the node
    [Fact]
    public async Task ZA490_a_page_under_the_same_node_shown_while_its_level_loads_is_selected()
    {
        var site = ContentSite(250);
        var parent = site.Children[150];
        var below = Enumerable.Range(0, 3).Select(i => new Content
        {
            Id = Guid.NewGuid(), Name = $"Below {i}", ParentId = parent.Id, ContentType = PageType, Published = true
        }).ToList();
        site.Below[parent.Id] = below;
        await using var rendered = await site.RenderAsync<ContentTree>();
        // What the follow does for a page under the 151st child
        rendered.Services.GetRequiredService<TreeState>().NodeExpanded(parent.Id);
        var held = new TaskCompletionSource();
        site.Hold = held.Task;

        var first = rendered.BeginSetParameter(nameof(ContentTree.Value), Under(0));
        await rendered.SetValueAsync(Under(2));
        site.Hold = null;
        held.SetResult();
        await first;
        await rendered.SettleAsync();

        Assert.Equal(below[2].Id, Assert.Single(rendered.Nodes(), n => n.Selected).Id);
        Assert.Empty(rendered.Errors);
        return;

        Content Under(int index) => new()
        {
            Id = below[index].Id, Name = below[index].Name, ParentId = parent.Id, ContentType = PageType, Published = true,
            Path = [site.Root.Id, parent.Id, below[index].Id]
        };
    }

    // ZA-473: a root page with pages opened by itself whatever TreeState said: once the editor closed it with its
    // arrow, the follow could not open it again for a page under it (Radzen opens a node when Expanded changes)
    [Fact]
    public async Task ZA473_a_root_page_closed_by_its_arrow_is_opened_again_for_a_page_under_it()
    {
        var site = ContentSite(20);
        await using var rendered = await site.RenderAsync<ContentTree>();
        Assert.Equal(20, rendered.Nodes().Count(n => n.Child));

        await rendered.ToggleAsync(site.Root.Id);
        Assert.Equal(0, rendered.Nodes().Count(n => n.Child));

        // What the follow does for a page under it
        rendered.Services.GetRequiredService<TreeState>().NodeExpanded(site.Root.Id);
        var target = site.Shown(7);
        await rendered.SetValueAsync(target);

        var nodes = rendered.Nodes();
        Assert.Equal(20, nodes.Count(n => n.Child));
        Assert.Equal(target.Id, Assert.Single(nodes, n => n.Selected).Id);
        Assert.Empty(rendered.Errors);
    }

    // ZA-471: the keyboard chooses "Show more" by selecting its row (Enter); Radzen unselected the page's node, and the
    // value the tree put back did not reach it, so the page shown lost its highlight
    [Fact]
    public async Task ZA471_show_more_chosen_with_the_keyboard_keeps_the_page_shown_selected()
    {
        var site = ContentSite(250);
        await using var rendered = await site.RenderAsync<ContentTree>();
        var target = site.Shown(5);
        await rendered.SetValueAsync(target);
        Assert.Equal(target.Id, Assert.Single(rendered.Nodes(), n => n.Selected).Id);

        // The last node is the level's "Show more" row
        await rendered.KeyAsync("End");
        await rendered.KeyAsync("Enter");

        var nodes = rendered.Nodes();
        Assert.Equal(200, nodes.Count(n => n.Child));
        Assert.Equal(target.Id, Assert.Single(nodes, n => n.Selected).Id);
        Assert.Empty(rendered.Errors);
    }

    // ZA-470: the section tree follows a page by opening the levels above it, and a page under a list view (a blog's
    // post) opened the list view in the tree, which then showed its pages (loaded up to the one shown since ZA-417)
    [Fact]
    public async Task ZA470_a_list_view_is_not_opened_in_the_tree_for_a_page_in_its_list()
    {
        var listType = new ContentType { Name = "Blog", Alias = "blog", EnableListView = true };
        var blog = new Content { Id = Guid.NewGuid(), Name = "Blog", IsRootContent = true, ContentType = listType, Published = true };
        var post = new Content { Id = Guid.NewGuid(), Name = "A post", ParentId = blog.Id, ContentType = PageType, Published = true };
        var treeState = new TreeState();
        // What the follow does for the post's page
        treeState.NodeExpanded(blog.Id);
        var asked = new List<ContentTreeLevelParameters>();

        var html = await AdminRenderer.RenderAsync<ContentTree>(services =>
        {
            AdminRenderer.AddActionsMenuServices(services);
            services.AddSingleton(treeState);
            services.AddSingleton(Fake<IContentService>.Create((method, args) =>
            {
                var parameters = (ContentTreeLevelParameters)args![0]!;
                asked.Add(parameters);
                return Task.FromResult(parameters.ParentId == null
                    ? new TreeLevel<Content> { Items = [blog], TotalItems = 1, IdsWithChildren = [blog.Id] }
                    : new TreeLevel<Content> { Items = [post], TotalItems = 1 });
            }));
        }, new Dictionary<string, object?> { [nameof(ContentTree.Value)] = post });

        Assert.Contains(blog.Id.ToString("D"), html);
        Assert.DoesNotContain(post.Id.ToString("D"), html);
        Assert.Empty(SelectedItems(html));
        Assert.All(asked, x => Assert.Null(x.ParentId));
    }

    // ---- a plugin's own tree on BaseTree: the example in Docs/AdminUI.md "Tree data" (ZP-160, Roadmap D340) ----

    [Fact]
    public async Task ZP160_a_plugin_tree_selects_and_scrolls_to_the_product_shown_past_show_more()
    {
        var products = new ProductFixture(2000);
        await using var rendered = await products.RenderAsync(shown: products.Items[150].Id);

        var nodes = rendered.Nodes();
        Assert.Equal(products.Items[150].Id, Assert.Single(nodes, n => n.Selected).Id);
        // The pages up to its own, as "Show more" loads them, and the row after them
        Assert.Equal(products.Items.Take(200).Select(p => (Guid?)p.Id), nodes.Where(n => n.Child).Select(n => n.Id));
        Assert.StartsWith("Show 100 more", nodes[^1].Text, StringComparison.Ordinal);
        Assert.Contains(products.Items[150].Id.ToString("D"), rendered.Js.Calls("scrollToItem"));
        Assert.Empty(rendered.Errors);
    }

    [Fact]
    public async Task ZP160_a_plugin_tree_shows_a_product_far_down_its_level_in_order_with_show_previous_above_it()
    {
        var products = new ProductFixture(2000);
        await using var rendered = await products.RenderAsync();

        await rendered.NavigateAsync(ProductFixture.PageOf(products.Items[1500].Id));

        var nodes = rendered.Nodes();
        Assert.Equal(products.Items[1500].Id, Assert.Single(nodes, n => n.Selected).Id);
        Assert.Equal(products.Items.Skip(1450).Take(100).Select(p => (Guid?)p.Id), nodes.Where(n => n.Child).Select(n => n.Id));
        Assert.StartsWith("Show 100 previous", nodes[0].Text, StringComparison.Ordinal);
        Assert.Contains(products.Items[1500].Id.ToString("D"), rendered.Js.Calls("scrollToItem"));
        // Drawn again as a new tree: each product in its place for the arrow keys and the screen reader's count
        Assert.NotEmpty(rendered.Js.Calls("focusTreeIfLost"));
        Assert.Equal(Enumerable.Range(2, 100), nodes.Where(n => n.Child).Select(n => n.PosInSet));

        await rendered.ClickAsync(nodes[0]);

        nodes = rendered.Nodes();
        Assert.Equal(products.Items.Skip(1350).Take(200).Select(p => (Guid?)p.Id), nodes.Where(n => n.Child).Select(n => n.Id));
        Assert.Equal(Enumerable.Range(2, 200), nodes.Where(n => n.Child).Select(n => n.PosInSet));
        // The product that was first stays where it was on the screen
        Assert.Equal([products.Items[1450].Id.ToString("D")], rendered.Js.Calls("rememberPlace"));
        Assert.Equal(products.Items[1500].Id, Assert.Single(nodes, n => n.Selected).Id);
        Assert.Empty(rendered.Errors);
    }

    [Fact]
    public async Task ZP160_show_more_chosen_with_the_keyboard_in_a_plugin_tree_keeps_the_product_shown_selected()
    {
        var products = new ProductFixture(250);
        await using var rendered = await products.RenderAsync(shown: products.Items[5].Id);

        // The last node is the level's "Show more" row
        await rendered.KeyAsync("End");
        await rendered.KeyAsync("Enter");

        var nodes = rendered.Nodes();
        Assert.Equal(200, nodes.Count(n => n.Child));
        Assert.Equal(products.Items[5].Id, Assert.Single(nodes, n => n.Selected).Id);
        Assert.Empty(rendered.Errors);
    }

    [Fact]
    public async Task ZP160_a_plugin_tree_leaves_nothing_selected_on_a_page_with_no_product()
    {
        var products = new ProductFixture(250);
        await using var rendered = await products.RenderAsync(shown: products.Items[5].Id);
        Assert.Equal(products.Items[5].Id, Assert.Single(rendered.Nodes(), n => n.Selected).Id);

        await rendered.NavigateAsync("/admin/products");

        Assert.DoesNotContain(rendered.Nodes(), n => n.Selected);
        Assert.Empty(rendered.Errors);
    }

    // The first follow runs once the tree is first drawn, while its first page may still be loading: it waits for that
    // page, so a product within ten pages is shown in the pages up to it (D321), not in a page around it, whichever
    // query a database answers first
    [Fact]
    public async Task ZP180_a_plugin_tree_first_drawn_on_a_product_past_show_more_waits_for_its_first_page()
    {
        var products = new ProductFixture(2000) { FirstPageLate = true };
        await using var rendered = await products.RenderAsync(shown: products.Items[150].Id);

        var nodes = rendered.Nodes();
        Assert.Equal(products.Items[150].Id, Assert.Single(nodes, n => n.Selected).Id);
        Assert.Equal(products.Items.Take(200).Select(p => (Guid?)p.Id), nodes.Where(n => n.Child).Select(n => n.Id));
        Assert.StartsWith("Show 100 more", nodes[^1].Text, StringComparison.Ordinal);
        Assert.Empty(rendered.Errors);
    }

    // ZP-180 (Roadmap D410): the plugin tree follows the page shown through the public TreeAddressFollower, so an
    // editor who chose another product and kept the page ("Discard changes?", Stay) sees the product still open
    // selected again, as in the built-in section trees
    [Fact]
    public async Task ZP180_a_plugin_tree_selects_the_product_still_shown_when_an_editor_stays_on_its_page()
    {
        var products = new ProductFixture(250);
        await using var rendered = await products.RenderAsync(shown: products.Items[5].Id);
        var navigation = rendered.Services.GetRequiredService<NavigationManager>();
        var treeState = rendered.Services.GetRequiredService<TreeState>();
        // The product page's unsaved-changes guard: it asks "Discard changes?", and the editor answers Stay
        var stay = new TaskCompletionSource();
        using var guard = navigation.RegisterLocationChangingHandler(async context =>
        {
            await stay.Task;
            context.PreventNavigation();
            treeState.NavigationKept();
        });

        // Another product chosen with the keyboard: the tree selects it while the question is asked
        await rendered.KeyAsync("Home");
        await rendered.KeyAsync("Enter");
        Assert.Equal(products.Items[0].Id, Assert.Single(rendered.Nodes(), n => n.Selected).Id);
        await rendered.InvokeAsync(stay.SetResult);

        Assert.EndsWith(ProductFixture.PageOf(products.Items[5].Id), navigation.Uri, StringComparison.Ordinal);
        Assert.Equal(products.Items[5].Id, Assert.Single(rendered.Nodes(), n => n.Selected).Id);
        Assert.Empty(rendered.Errors);
    }

    [Fact]
    public async Task ZP180_another_product_chosen_in_a_plugin_tree_opens_its_page_and_stays_selected()
    {
        var products = new ProductFixture(250);
        await using var rendered = await products.RenderAsync(shown: products.Items[5].Id);
        var navigation = rendered.Services.GetRequiredService<NavigationManager>();

        await rendered.KeyAsync("Home");
        await rendered.KeyAsync("Enter");

        Assert.EndsWith(ProductFixture.PageOf(products.Items[0].Id), navigation.Uri, StringComparison.Ordinal);
        Assert.Equal(products.Items[0].Id, Assert.Single(rendered.Nodes(), n => n.Selected).Id);
        Assert.Empty(rendered.Errors);
    }

    // The follower's "still the latest" check, handed to RevealAsync: a product reached by a link while a far one is
    // still loading its page is the one selected, and the far one's page does not replace the level
    [Fact]
    public async Task ZP180_a_navigation_since_wins_over_a_plugin_tree_still_loading_the_product_before()
    {
        var products = new ProductFixture(2000) { HoldSkip = 1450 };
        await using var rendered = await products.RenderAsync(shown: products.Items[5].Id);

        var far = rendered.NavigateAsync(ProductFixture.PageOf(products.Items[1500].Id));
        await rendered.SettleAsync();
        await rendered.NavigateAsync(ProductFixture.PageOf(products.Items[7].Id));
        products.Held.SetResult();
        await far;
        // The tree drawn again (a key moves its focus) from its level as it is now: the far page was not put in it
        await rendered.KeyAsync("Home");

        var nodes = rendered.Nodes();
        Assert.Equal(products.Items[7].Id, Assert.Single(nodes, n => n.Selected).Id);
        Assert.Equal(products.Items.Take(100).Select(p => (Guid?)p.Id), nodes.Where(n => n.Child).Select(n => n.Id));
        Assert.Empty(rendered.Errors);
    }

    // Two loads on the plugin tree's level at once: the level is one list the helper changes in place and the tree
    // draws, so neither load is lost (ZA-491)
    [Fact]
    public async Task ZP160_show_previous_and_show_more_at_once_in_a_plugin_tree_both_load()
    {
        var products = new ProductFixture(2000) { HoldSkip = 1350 };
        await using var rendered = await products.RenderAsync(shown: products.Items[1500].Id);
        var nodes = rendered.Nodes();

        var previous = rendered.BeginClick(nodes.Single(n => n.Text.StartsWith("Show 100 previous", StringComparison.Ordinal)));
        await rendered.SettleAsync();
        nodes = rendered.Nodes();
        await rendered.ClickAsync(nodes.Single(n => n.Text.StartsWith("Show 100 more", StringComparison.Ordinal)));
        products.Held.SetResult();
        await previous;
        await rendered.SettleAsync();

        Assert.Equal(products.Items.Skip(1350).Take(300).Select(p => (Guid?)p.Id),
            rendered.Nodes().Where(n => n.Child).Select(n => n.Id));
        Assert.Empty(rendered.Errors);
    }

    // The standard template marks a TreeStub's and a TreeBranch's node with its id, so a tree of them scrolls to one
    // (BaseTree.ScrollToItemAsync, D340)
    [Fact]
    public async Task ZP160_the_standard_template_marks_a_stub_and_a_branch_with_their_ids()
    {
        var stub = new TreeStub { Name = "Products", Icon = "inventory_2" };
        var branch = new TreeBranch { Name = "Archive", Icon = "folder" };
        var template = TreeExtensions.CreateStandardTreeTemplate<object>();

        foreach (var (item, id) in new (object Item, Guid Id)[] { (stub, stub.Id), (branch, branch.Id) })
        {
#pragma warning disable BL0005 // Radzen sets it when it renders the tree; the test gives the template the same context
            var context = new Radzen.Blazor.RadzenTreeItem { Value = item };
#pragma warning restore BL0005
            var html = await AdminRenderer.RenderAsync<Accessibility.SharedAccessibilityTests.FragmentHost>(_ => { },
                new Dictionary<string, object?>
                {
                    [nameof(Accessibility.SharedAccessibilityTests.FragmentHost.Content)] = template(context)
                });

            Assert.Contains($"{TreeExtensions.TreeItemAttribute}=\"{id:D}\"", html, StringComparison.Ordinal);
        }
    }

    // The example in Docs/AdminUI.md "Tree data" is the code these tests run: its @code block and ExampleProductTree's
    // agree line for line
    [Fact]
    public void ZP160_the_docs_example_is_the_tested_component()
    {
        var root = RepositoryRoot();
        var docs = File.ReadAllLines(Path.Combine(root, "Docs", "AdminUI.md"));
        var example = Array.FindIndex(docs, l => l.Contains("TreeLevelPages.RevealAsync<TreeStub>", StringComparison.Ordinal));
        var start = Array.FindLastIndex(docs, example, l => l == "@code {");
        var end = Array.FindIndex(docs, example, l => l == "```");
        var source = File.ReadAllLines(Path.Combine(root, "tests", "ZauberCMS.Components.Tests", "Shared",
            "ExampleProductTree.cs"));
        var from = Array.FindIndex(source, l => l.Contains("// ---- the docs' @code block ----", StringComparison.Ordinal));

        Assert.True(example > 0 && start > 0 && end > example && from > 0);
        Assert.Equal(source[(from + 2)..^1].Select(Unindent), docs[(start + 1)..(end - 1)].Select(Unindent));

        static string Unindent(string line) => line.StartsWith("    ", StringComparison.Ordinal) ? line[4..] : line;
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ZauberCMS.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("ZauberCMS.sln not found above the test output.");
    }

    // ---- the recycle bins: they match the binned page shown against the items they have loaded ----
    // The bin trees are obsolete since R3.22 (the bins are pages, RV-205); they still work for a site that places one,
    // so these keep testing them
#pragma warning disable CS0618

    // ZA-560: the first draw's follow came before the bin's items when the database answered after the first render,
    // so a full page load of a binned page left its node unselected; the bin follows the address again once they are in
    [Fact]
    public async Task ZA560_the_recycle_bin_selects_the_binned_page_shown_once_its_items_are_in()
    {
        var binned = new Content { Id = Guid.NewGuid(), Name = "Binned", ContentType = PageType, Deleted = true };
        await using var rendered = await RenderTreeAsync<ZauberCMS.Components.Admin.ContentSection.Navigation.RecycleBinTree>(
            services =>
            {
                AdminRenderer.AddActionsMenuServices(services);
                services.AddSingleton(Fake<IContentService>.Create((method, args) => method.Name switch
                {
                    nameof(IContentService.GetContentTreeLevelAsync) => BinAsync((ContentTreeLevelParameters)args![0]!),
                    _ => throw new InvalidOperationException($"{method.Name} was not expected")
                }));
            }, [binned.Id], address: $"{ZauberCMS.Core.Urls.AdminUpdateContent}/{binned.Id}");

        Assert.Equal(binned.Id, Assert.Single(rendered.Nodes(), n => n.Selected).Id);
        Assert.Empty(rendered.Errors);

        // The database answers after the bin is first drawn
        async Task<TreeLevel<Content>> BinAsync(ContentTreeLevelParameters parameters)
        {
            await Task.Yield();
            return parameters.ParentId == null
                ? new TreeLevel<Content> { Items = [binned], TotalItems = 1 }
                : new TreeLevel<Content>();
        }
    }

    // ZA-560: a GenericTree whose caller gives it its nodes after the first draw (loaded by the caller) matched the page
    // shown only on the first draw and on navigations, so the node of the page open stayed unselected
    [Fact]
    public async Task ZA560_a_generic_tree_given_its_nodes_after_its_first_draw_selects_the_page_shown()
    {
        var page = new TreeStub { Name = "Products", Icon = "inventory_2", Url = "/admin/settings/products" };
        await using var rendered = await RenderTreeAsync<GenericTree>(AdminRenderer.AddActionsMenuServices, [],
            address: "/admin/settings/products");
        Assert.Empty(rendered.Nodes());

        await rendered.SetParameterAsync(nameof(GenericTree.InitialData), new List<TreeStub> { new() { Name = "Other", Url = "/admin/other" }, page });

        Assert.Equal(page.Id, Assert.Single(rendered.Nodes(), n => n.Selected).Id);
        Assert.Empty(rendered.Errors);
    }

    // ZA-561: the bin subscribed to content changes after its first load, so one disposed while that load ran (a quick
    // switch of section) kept reloading its level on every content change for as long as the circuit lived
    [Fact]
    public async Task ZA561_a_recycle_bin_disposed_while_it_first_loads_does_not_reload_on_a_content_change()
    {
        var first = new TaskCompletionSource<TreeLevel<Content>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var asked = 0;
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IJSRuntime>(new RecordingJs());
        services.AddSingleton<NavigationManager, LockableNavigationManager>();
        AdminRenderer.AddImportedServices(services);
        AdminRenderer.AddActionsMenuServices(services);
        services.AddSingleton(Fake<IContentService>.Create((method, _) => method.Name switch
        {
            nameof(IContentService.GetContentTreeLevelAsync) =>
                ++asked == 1 ? first.Task : Task.FromResult(new TreeLevel<Content>()),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        await using var provider = services.BuildServiceProvider();
        var renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        _ = renderer.RenderAsync<ZauberCMS.Components.Admin.ContentSection.Navigation.RecycleBinTree>();
        await renderer.Dispatcher.InvokeAsync(() => { });

        // Disposed while its first load runs, which then ends
        await renderer.DisposeAsync();
        first.SetResult(new TreeLevel<Content>());
        for (var i = 0; i < 10; i++)
        {
            await renderer.Dispatcher.InvokeAsync(() => { });
        }

        await provider.GetRequiredService<AppState>().NotifyContentChanged(null, "editor");
        for (var i = 0; i < 10; i++)
        {
            await renderer.Dispatcher.InvokeAsync(() => { });
        }

        Assert.Equal(1, asked);
    }
#pragma warning restore CS0618

    // ---- ZA-472 (open, Radzen; Roadmap D341): what the arrow keys should do, seen failing on Radzen 13.3.0 / 13.4.0 ----

    // A tree drawn again (a save's reload, "Show previous", a page around an item) is a new RadzenTree, whose arrow
    // keys start at its first node: Radzen gives no way to set its focused node
    [Fact(Skip = "ZA-472 (open): Radzen's RadzenTree starts a new tree's focused node at 0 and has no way to set it; still present on Radzen 13.4.0 — un-skip with a Radzen that has one (Roadmap D341)")]
    public async Task ZA472_a_tree_drawn_again_keeps_the_arrow_keys_on_the_node_they_were_on()
    {
        var site = ContentSite(20);
        await using var rendered = await site.RenderAsync<ContentTree>();
        await rendered.KeyAsync("Home");
        await rendered.KeyAsync("ArrowDown");
        await rendered.KeyAsync("ArrowDown");
        await rendered.KeyAsync("ArrowDown");
        Assert.Equal(site.Children[2].Id, rendered.Focused()?.Id);

        // A save reloads the tree with new objects: it is drawn as a new tree (ZA-318)
        await rendered.RefreshAsync();

        Assert.Equal(site.Children[2].Id, rendered.Focused()?.Id);
    }

    // "Show more" in an opened node: Radzen keeps the removed row in its keyboard list (a child's Dispose leaves only
    // its parent's list), so the arrow keys stop on a node that is not drawn
    [Fact(Skip = "ZA-472 (open): Radzen's RadzenTreeItem.Dispose leaves a child in the tree's keyboard list; still present on Radzen 13.4.0 — un-skip with a Radzen that drops it (Roadmap D341)")]
    public async Task ZA472_show_more_chosen_with_the_keyboard_leaves_the_arrow_keys_on_the_first_item_it_loaded()
    {
        var site = ContentSite(250);
        await using var rendered = await site.RenderAsync<ContentTree>();

        // The last node is the root page's "Show more" row
        await rendered.KeyAsync("End");
        await rendered.KeyAsync("Enter");

        Assert.Equal(site.Children[100].Id, rendered.Focused()?.Id);
    }

    // ---- helpers ----

    /// <summary>A plugin's products, answered by a fake of its paged query (the example tree's service).</summary>
    private sealed class ProductFixture(int count)
    {
        public List<Product> Items { get; } =
            Enumerable.Range(0, count).Select(i => new Product(Guid.NewGuid(), $"Product {i:0000}")).ToList();

        /// <summary>A page from this many products on waits for <see cref="Held"/>.</summary>
        public int? HoldSkip { get; init; }

        public TaskCompletionSource Held { get; } = new();

        /// <summary>The first page answers after the queries asked after it, as a database may (the others answer at
        /// once).</summary>
        public bool FirstPageLate { get; init; }

        private bool _firstPageAnswered;

        /// <summary>The address of a product's page, as the example tree's nodes open it.</summary>
        public static string PageOf(Guid id) => $"/admin/products/{id}";

        // The tree drawn on the page of the product shown, or on another page of the admin
        public Task<RenderedTree<ExampleProductTree>> RenderAsync(Guid? shown = null) =>
            RenderTreeAsync<ExampleProductTree>(services =>
                {
                    AdminRenderer.AddActionsMenuServices(services);
                    services.AddSingleton(Fake<IProductTreeService>.Create((_, args) =>
                        PageAsync((int)args![0]!, (int)args[1]!, (Guid?)args[2])));
                }, Items.Select(p => p.Id).ToHashSet(), address: shown == null ? null : PageOf(shown.Value));

        private async Task<ProductPage> PageAsync(int skip, int take, Guid? targetId)
        {
            if (FirstPageLate && !_firstPageAnswered && skip == 0 && targetId == null)
            {
                _firstPageAnswered = true;
                await Task.Yield();
            }

            if (skip == HoldSkip && targetId == null)
            {
                await Held.Task;
            }

            var level = Page(Items, p => p.Id, skip, take, targetId, 0, 0);
            return new ProductPage(level.Items, level.Skip, level.TotalItems);
        }
    }

    // The item ids of the selected nodes, from each node's marker
    private static List<string> SelectedItems(string html) =>
        Regex.Matches(html, $"aria-selected=\"true\".*?{TreeExtensions.TreeItemAttribute}=\"(?<id>[^\"]+)\"",
            RegexOptions.Singleline).Select(m => m.Groups["id"].Value).ToList();

    private static TreeLevel<T> Page<T>(List<T> items, Func<T, Guid> idOf, int skip, int take, Guid? target, int before,
        int after)
    {
        if (target != null)
        {
            var index = items.FindIndex(x => idOf(x) == target);
            if (index < 0)
            {
                return new TreeLevel<T> { TotalItems = items.Count };
            }

            skip = Math.Max(0, index - before);
            take = index - skip + 1 + after;
        }

        return new TreeLevel<T> { Items = items.Skip(skip).Take(take).ToList(), Skip = skip, TotalItems = items.Count };
    }

    private static TreeLevel<Media> MediaLevel(MediaTreeLevelParameters parameters, Media folder, List<Media> items)
    {
        if (parameters.ParentId == null)
        {
            return new TreeLevel<Media> { Items = [folder], TotalItems = 1, IdsWithChildren = [folder.Id] };
        }

        return Page(items, m => m.Id, parameters.Skip, parameters.Take, parameters.TargetId, parameters.Before,
            parameters.After);
    }

    private static ContentSiteFixture ContentSite(int children) => new(children);

    public sealed record Item(Guid Id);

    /// <summary>A level of items answered as the tree-level queries answer (D320).</summary>
    private sealed class FakeLevel(int count)
    {
        public Guid ParentId { get; } = Guid.NewGuid();
        public List<Item> Items { get; } = Enumerable.Range(0, count).Select(_ => new Item(Guid.NewGuid())).ToList();
        public List<TreeLevelRequest> Asked { get; } = [];

        public Task<TreeLevel<Item>> LoadAsync(TreeLevelRequest request)
        {
            Asked.Add(request);
            // TreeLevelPages asks where an item is with nothing before or after it
            return Task.FromResult(Page(Items, i => i.Id, request.Skip, request.Take, request.TargetId, 0, 0));
        }
    }

    /// <summary>A root page with children, answered by a fake content service.</summary>
    private sealed class ContentSiteFixture
    {
        public ContentSiteFixture(int children)
        {
            Children = Enumerable.Range(0, children).Select(i => new Content
            {
                Id = Guid.NewGuid(), Name = $"Item {i:0000}", ParentId = Root.Id, ContentType = PageType, Published = true
            }).ToList();
        }

        public Content Root { get; } = new()
        {
            Id = Guid.NewGuid(), Name = "News", IsRootContent = true, ContentType = PageType, Published = true
        };

        public List<Content> Children { get; }
        public List<ContentTreeLevelParameters> Asked { get; } = [];

        /// <summary>The pages below a child, by the child's id.</summary>
        public Dictionary<Guid, List<Content>> Below { get; } = [];

        /// <summary>While set, the root page's children are answered once it completes.</summary>
        public Task? Hold { get; set; }

        /// <summary>The page shown, as the section tree reads it: another object with the child's id.</summary>
        public Content Shown(int index) => new()
        {
            Id = Children[index].Id, Name = Children[index].Name, ParentId = Root.Id, ContentType = PageType, Published = true
        };

        public void AddServices(IServiceCollection services)
        {
            AdminRenderer.AddActionsMenuServices(services);
            services.AddSingleton(Fake<IContentService>.Create((method, args) => method.Name switch
            {
                nameof(IContentService.GetContentTreeLevelAsync) => LevelAsync((ContentTreeLevelParameters)args![0]!),
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            }));
        }

        private async Task<TreeLevel<Content>> LevelAsync(ContentTreeLevelParameters parameters)
        {
            if (parameters.ParentId == null)
            {
                // A new object for each read, as the database gives
                return new TreeLevel<Content>
                {
                    Items = [new Content { Id = Root.Id, Name = Root.Name, IsRootContent = true, ContentType = PageType, Published = true }],
                    TotalItems = 1, IdsWithChildren = [Root.Id]
                };
            }

            if (Below.TryGetValue(parameters.ParentId.Value, out var below))
            {
                return Page(below, c => c.Id, parameters.Skip, parameters.Take, parameters.TargetId, parameters.Before,
                    parameters.After);
            }

            Asked.Add(parameters);
            if (Hold is { } hold)
            {
                await hold;
            }

            var level = Page(Children, c => c.Id, parameters.Skip, parameters.Take, parameters.TargetId,
                parameters.Before, parameters.After);
            level.IdsWithChildren = level.Items.Where(c => Below.ContainsKey(c.Id)).Select(c => c.Id).ToHashSet();
            return level;
        }

        public Task<RenderedTree<TTree>> RenderAsync<TTree>() where TTree : IComponent =>
            RenderTreeAsync<TTree>(AddServices, Children.Select(c => c.Id).ToHashSet());
    }

    // A tree rendered interactively, its script recorded; the nodes of these ids are a level's children
    private static async Task<RenderedTree<TTree>> RenderTreeAsync<TTree>(Action<IServiceCollection> addServices,
        HashSet<Guid> children, IDictionary<string, object?>? parameters = null, string? address = null)
        where TTree : IComponent
    {
        var js = new RecordingJs();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IJSRuntime>(js);
        services.AddSingleton<NavigationManager, LockableNavigationManager>();
        AdminRenderer.AddImportedServices(services);
        addServices(services);
        var provider = services.BuildServiceProvider();
        if (address != null)
        {
            // The page the tree is drawn on (nothing follows the navigation yet)
            await ((LockableNavigationManager)provider.GetRequiredService<NavigationManager>()).NavigateAsync(address);
        }

        var renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        var tree = await renderer.RenderAsync<TTree>(parameters);
        var rendered = new RenderedTree<TTree>(provider, renderer, tree, js, children);
        await rendered.SettleAsync();
        return rendered;
    }

    private sealed record Node(Guid? Id, bool Child, bool Selected, int PosInSet, string Text, RenderedElement? Button);

    private sealed class RenderedTree<TTree>(ServiceProvider provider, InteractiveRenderer renderer, TTree tree,
        RecordingJs js, HashSet<Guid> children) : IAsyncDisposable where TTree : IComponent
    {
        public RecordingJs Js { get; } = js;
        public List<Exception> Errors => renderer.Errors;
        public IServiceProvider Services => provider;

        public async Task RefreshAsync()
        {
            await renderer.Dispatcher.InvokeAsync(() => ((ContentTree)(object)tree).RefreshAsync());
            await SettleAsync();
        }

        // A click on the arrow of the node of the item with this id
        public async Task ToggleAsync(Guid id)
        {
            var elements = renderer.Elements().ToList();
            var marker = elements.FindIndex(e => e[TreeExtensions.TreeItemAttribute] == id.ToString("D"));
            var item = elements.FindLastIndex(marker, e => e["role"] == "treeitem");
            var arrow = elements.Skip(item).First(e => e["class"]?.Contains("rz-tree-toggler", StringComparison.Ordinal) == true);
            await renderer.RaiseAsync(arrow, "onclick", new MouseEventArgs());
            await SettleAsync();
        }

        public Task SetValueAsync(object value) => SetParameterAsync("Value", value);

        // Something the circuit does (an answer to a question it asked), on its dispatcher
        public async Task InvokeAsync(Action action)
        {
            await renderer.Dispatcher.InvokeAsync(action);
            await SettleAsync();
        }

        // A navigation in the circuit (a link, Back, the address bar), raised on its dispatcher as the browser's are
        public async Task NavigateAsync(string address)
        {
            var navigation = (LockableNavigationManager)provider.GetRequiredService<NavigationManager>();
            await renderer.Dispatcher.InvokeAsync(() => navigation.NavigateAsync(address));
            await SettleAsync();
        }

        public async Task SetParameterAsync(string name, object? value)
        {
            await BeginSetParameter(name, value);
            await SettleAsync();
        }

        // The parameter given; the task ends when the tree has handled it (a query held may keep it waiting)
        public Task BeginSetParameter(string name, object? value) =>
            renderer.Dispatcher.InvokeAsync(() => tree.SetParametersAsync(ParameterView.FromDictionary(
                new Dictionary<string, object?> { [name] = value })));

        // The node the arrow keys are on (the tree's aria-activedescendant); null when it names no node drawn
        public Node? Focused()
        {
            var elements = renderer.Elements().ToList();
            var id = elements.Single(e => e["role"] == "tree")["aria-activedescendant"];
            var at = elements.FindIndex(e => e["role"] == "treeitem" && e["id"] == id);
            return at < 0 ? null : Nodes()[elements.Take(at).Count(e => e["role"] == "treeitem")];
        }

        public async Task ClickAsync(Node row)
        {
            await BeginClick(row);
            await SettleAsync();
        }

        // A row's button clicked; the task ends when its page is loaded (a query held may keep it waiting)
        public Task BeginClick(Node row) => renderer.RaiseAsync(row.Button!, "onclick", new MouseEventArgs());

        // A key pressed in the tree (Radzen moves through it and chooses with its own keys)
        public async Task KeyAsync(string key)
        {
            var tree = renderer.Elements().Single(e => e["role"] == "tree");
            await renderer.RaiseAsync(tree, "onkeydown", new KeyboardEventArgs { Key = key, Code = key });
            await SettleAsync();
        }

        // What Radzen and the tree post to the dispatcher (a tree's first item, the scripts) runs before the test looks
        public async Task SettleAsync()
        {
            for (var i = 0; i < 10; i++)
            {
                await renderer.Dispatcher.InvokeAsync(() => { });
            }
        }

        // Each tree node drawn: its item (by the template's marker), whether it is selected, its place among its siblings
        public List<Node> Nodes()
        {
            var nodes = new List<Node>();
            var elements = renderer.Elements().ToList();
            for (var i = 0; i < elements.Count; i++)
            {
                if (elements[i]["role"] != "treeitem")
                {
                    continue;
                }

                Guid? id = null;
                RenderedElement? button = null;
                var text = "";
                for (var j = i + 1; j < elements.Count && elements[j]["role"] != "treeitem"; j++)
                {
                    if (elements[j][TreeExtensions.TreeItemAttribute] is { } marker && id == null)
                    {
                        id = Guid.Parse(marker);
                        text = elements[j].Text;
                    }
                    else if (elements[j].Name == "button" && elements[j]["class"] == "zauber-tree-load-more")
                    {
                        button = elements[j];
                        text = elements[j].Text;
                    }
                }

                nodes.Add(new Node(id, id != null && children.Contains(id.Value), elements[i]["aria-selected"] == "true",
                    int.Parse(elements[i]["aria-posinset"] ?? "0", System.Globalization.CultureInfo.InvariantCulture),
                    text, button));
            }

            return nodes;
        }

        public async ValueTask DisposeAsync()
        {
            await renderer.DisposeAsync();
            await provider.DisposeAsync();
        }
    }

    /// <summary>The browser's side: the tree's script, imported once per tree drawn, with the calls made to it.</summary>
    private sealed class RecordingJs : IJSRuntime, IJSObjectReference
    {
        private readonly List<(string Identifier, object?[]? Args)> _calls = [];

        public int Imports { get; private set; }

        public IEnumerable<string> Calls(string identifier) =>
            _calls.Where(c => c.Identifier == identifier).Select(c => c.Args?.LastOrDefault()?.ToString() ?? "");

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            if (identifier == "import")
            {
                Imports++;
                return ValueTask.FromResult((TValue)(object)this);
            }

            _calls.Add((identifier, args));
            return default;
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            InvokeAsync<TValue>(identifier, args);

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
