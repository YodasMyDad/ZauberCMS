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
        Assert.Equal([new TreeLevelRequest(0, 0, level.Items[150].Id), new TreeLevelRequest(100, 100)], level.Asked);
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
        Assert.Equal([new TreeLevelRequest(0, 0, target.Id), new TreeLevelRequest(1450, 100)], level.Asked);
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
        var rows = TreeLevelPages.Rows(await level.LoadAsync(new TreeLevelRequest(0, 0, level.Items[1500].Id, 50, 49)),
            level.ParentId);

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
        var rows = TreeLevelPages.Rows(await level.LoadAsync(new TreeLevelRequest(0, 0, level.Items[1500].Id, 50, 49)),
            level.ParentId);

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
        var rows = TreeLevelPages.Rows(await level.LoadAsync(new TreeLevelRequest(0, 0, level.Items[1500].Id, 50, 49)),
            level.ParentId);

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

    // ---- helpers ----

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
            return Task.FromResult(Page(Items, i => i.Id, request.Skip, request.Take, request.TargetId, request.Before,
                request.After));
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

        public async Task<RenderedTree<TTree>> RenderAsync<TTree>() where TTree : IComponent
        {
            var js = new RecordingJs();
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<IJSRuntime>(js);
            services.AddSingleton<NavigationManager, LockableNavigationManager>();
            AdminRenderer.AddImportedServices(services);
            AddServices(services);
            var provider = services.BuildServiceProvider();
            var renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
            var tree = await renderer.RenderAsync<TTree>();
            var rendered = new RenderedTree<TTree>(provider, renderer, tree, js, Children.Select(c => c.Id).ToHashSet());
            await rendered.SettleAsync();
            return rendered;
        }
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

        public async Task SetValueAsync(object value)
        {
            await renderer.Dispatcher.InvokeAsync(() => tree.SetParametersAsync(ParameterView.FromDictionary(
                new Dictionary<string, object?> { ["Value"] = value })));
            await SettleAsync();
        }

        public async Task ClickAsync(Node row)
        {
            await renderer.RaiseAsync(row.Button!, "onclick", new MouseEventArgs());
            await SettleAsync();
        }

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
