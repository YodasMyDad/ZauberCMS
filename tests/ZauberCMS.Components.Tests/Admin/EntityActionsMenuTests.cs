using System.Runtime.CompilerServices;
using Blazored.Modal.Services;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Radzen;
using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Components.ContextMenus;
using ZauberCMS.Components.ContextMenus.ContentMenus;
using ZauberCMS.Components.ContextMenus.MediaMenus;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// Roadmap Phase 10o (ZP-021, D220–D224): the content and media pages have an "Actions" menu with the tree's context
/// menus for the page's item, from the same discovery and checks as the tree; an item can opt out of the page's
/// menu; the menu acts on the stored item; a page whose item went to the recycle bin goes to its parent.
/// </summary>
[Collection(ZauberCMS.Components.Tests.Accessibility.ScannedAssembliesCollection.Name)]
public class EntityActionsMenuTests
{
    private const string Section = Constants.Sections.ContentSection;
    private const string Tree = Constants.Sections.Trees.ContentTree;

    [Fact]
    public void D220_the_section_items_come_first_then_the_trees_each_in_its_order_and_an_item_for_both_once()
    {
        var second = new TestMenu("Second", 2, sections: [Section]);
        var first = new TestMenu("First", 1, sections: [Section]);
        var both = new TestMenu("Both", 3, sections: [Section], trees: [Tree]);
        var treeOnly = new TestMenu("Tree", 0, trees: [Tree]);
        var otherSection = new TestMenu("Media", 0, sections: [Constants.Sections.MediaSection]);
        var otherTree = new TestMenu("Bin", 0, trees: [Constants.Sections.Trees.RecycleBinTree]);
        ITreeContextMenu[] usable = [second, first, both, treeOnly, otherSection, otherTree];

        foreach (var actionsMenu in new[] { false, true })
        {
            var menus = TreeContextMenuSource.Select(usable, Section, Tree, actionsMenu);
            Assert.Equal(["First", "Second", "Both", "Tree"], menus.Select(m => ((TestMenu)m).Name));
        }
    }

    [Fact]
    public void D220_without_a_section_only_the_trees_items_are_offered_as_a_recycle_bin_has_them()
    {
        var sectionItem = new TestMenu("Delete", 0, sections: [Section]);
        var binItem = new TestMenu("Restore", 0, trees: [Constants.Sections.Trees.RecycleBinTree]);

        var menus = TreeContextMenuSource.Select([sectionItem, binItem], null, Constants.Sections.Trees.RecycleBinTree,
            actionsMenu: true);

        Assert.Equal([binItem], menus);
    }

    [Fact]
    public void D221_an_item_that_opts_out_is_in_the_tree_and_not_in_the_pages_menu()
    {
        var treeOnly = new TestMenu("Reload", 0, sections: [Section], inActionsMenu: false);
        var both = new TestMenu("Move", 1, sections: [Section]);

        Assert.Equal([treeOnly, both], TreeContextMenuSource.Select([treeOnly, both], Section, Tree, actionsMenu: false));
        Assert.Equal([both], TreeContextMenuSource.Select([treeOnly, both], Section, Tree, actionsMenu: true));
    }

    [Fact]
    public void D221_an_item_is_in_the_pages_menu_by_default_and_only_the_built_in_refresh_and_empty_items_opt_out()
    {
        // The default interface member keeps every existing item, a plugin's included, in both places
        Assert.True(((ITreeContextMenu)new DefaultMenu()).ShowInActionsMenu);

        var optedOut = typeof(ITreeContextMenu).Assembly.GetExportedTypes()
            .Where(t => typeof(ITreeContextMenu).IsAssignableFrom(t) && t is { IsClass: true, IsAbstract: false })
            .Where(t => !((ITreeContextMenu)RuntimeHelpers.GetUninitializedObject(t)).ShowInActionsMenu)
            .Select(t => t.Name)
            .Order(StringComparer.Ordinal);

        // Refresh only makes sense in a tree; Empty recycle bin is a button on the bin's page (R3.22, RV-201)
        Assert.Equal([
            nameof(ZauberCMS.Components.ContextMenus.RecycleBinMenus.DeleteAllContentContextMenu),
            nameof(ZauberCMS.Components.ContextMenus.MediaRecycleBinMenus.EmptyMediaRecycleBinContextMenu),
            nameof(RefreshContentContextMenu), nameof(RefreshMediaContextMenu)], optedOut);
    }

    [Fact]
    public void D220_the_menu_lists_the_items_that_can_show_for_the_item_each_by_its_place_in_the_list()
    {
        var page = new Content { Name = "Home", Published = true };
        var menus = new ITreeContextMenu[]
        {
            new TestMenu("Create", 0, canShow: v => v is Content { Published: true }),
            new TestMenu("Media only", 1, canShow: v => v is Media),
            new TestMenu("Delete", 2)
        };

        var items = TreeContextMenuSource.Items(menus, TreeContextMenuSource.ArgsFor(page, page.Name, 10, 20));

        Assert.Equal(["Create", "Delete"], items.Select(i => i.Text));
        Assert.Equal([0, 2], items.Select(i => (int)i.Value!));
    }

    [Fact]
    public void D220_a_pages_menu_gives_the_items_the_arguments_a_tree_gives_them()
    {
        // Radzen builds these for its tree's nodes only (their setters are internal): this fails if Radzen changes them
        var page = new Content { Name = "Home" };

        var args = TreeContextMenuSource.ArgsFor(page, "Home", 12.5, 40);

        Assert.Same(page, args.Value);
        Assert.Equal("Home", args.Text);
        Assert.Equal(12.5, args.ClientX);
        Assert.Equal(40, args.ClientY);
    }

    [Fact]
    public async Task D220_the_chosen_item_runs_with_the_item_and_the_pages_services()
    {
        await using var services = MenuServices();
        var page = new Content { Name = "Home" };
        object? ranWith = null;
        var move = new TestMenu("Move", 0, run: args => ranWith = args.Value);
        var args = TreeContextMenuSource.ArgsFor(page, page.Name, 0, 0);

        var ran = await RunAsync(services, [new TestMenu("Copy", 0), move], args, 1);

        Assert.True(ran);
        Assert.Same(page, ranWith);
        Assert.False(await RunAsync(services, [move], args, 5));
    }

    [Fact]
    public async Task ZA081_an_item_that_fails_is_logged_and_said_and_the_menu_closed()
    {
        var log = new RecordingLoggerProvider();
        await using var services = MenuServices(s => s.AddSingleton<ILoggerProvider>(log));
        var failing = new TestMenu("Move", 0, run: _ => throw new InvalidOperationException("Database is down"));
        var closed = false;
        services.GetRequiredService<ContextMenuService>().OnClose += () => closed = true;

        var ran = await RunAsync(services, [failing], TreeContextMenuSource.ArgsFor(new Content(), null, 0, 0), 0);

        Assert.False(ran);
        Assert.True(closed);
        var shown = Assert.Single(services.GetRequiredService<NotificationService>().Messages);
        Assert.Equal(NotificationSeverity.Error, shown.Severity);
        Assert.Equal("Action failed", shown.Summary);
        Assert.Contains(log.Entries, e => e.Level == LogLevel.Error && e.Exception?.Message == "Database is down");
    }

    [Fact]
    public async Task D220_a_live_pages_menu_has_the_trees_built_in_items_for_it_except_refresh()
    {
        await using var services = MenuServices();
        var builtIn = BuiltInMenus(services);
        var page = new Content
        {
            Id = Guid.NewGuid(), Name = "Home", Published = true, IsRootContent = true, ViewComponent = "Site.Views.Home"
        };
        var args = TreeContextMenuSource.ArgsFor(page, page.Name, 0, 0);

        var tree = Texts(TreeContextMenuSource.Select(builtIn, Section, Tree, actionsMenu: false), args);
        var actions = Texts(TreeContextMenuSource.Select(builtIn, Section, Tree, actionsMenu: true), args);

        Assert.Contains("Refresh", tree);
        Assert.Equal(tree.Where(t => t != "Refresh"), actions);
        // In their parts (R2.6): Create; Copy, Move, Sort children; the rest; Move to recycle bin last
        Assert.Equal(["Create…", "Copy…", "Move…", "Sort children…", "Unpublish", "Public access…",
            "Culture and hostnames…", "SEO checker", "Move to recycle bin"], actions);
        // Nothing ran while the menu was built: the items read only the item they were given
        Assert.Empty(services.GetRequiredService<NotificationService>().Messages);
    }

    [Fact]
    public async Task D222_a_page_in_the_recycle_bin_has_the_bins_items_only()
    {
        await using var services = MenuServices();
        var page = new Content { Id = Guid.NewGuid(), Name = "Old", Published = true, Deleted = true };
        var target = await EntityActionsMenu.ResolveTargetAsync(page.Id, null, null, null, null,
            ContentReturning(page), MediaReturning(null));

        Assert.NotNull(target);
        var actions = Texts(TreeContextMenuSource.Select(BuiltInMenus(services), target.Section, target.TreeAlias,
            actionsMenu: true), TreeContextMenuSource.ArgsFor(target.Item, target.Name, 0, 0));

        Assert.Equal(["Restore", "Delete"], actions);
    }

    [Fact]
    public async Task D220_a_media_folders_menu_has_the_media_trees_built_in_items_except_refresh()
    {
        await using var services = MenuServices();
        var folder = new Media { Id = Guid.NewGuid(), Name = "Images", MediaType = MediaType.Folder };
        var target = await EntityActionsMenu.ResolveTargetAsync(null, folder.Id, null, null, null,
            ContentReturning(null), MediaReturning(folder));

        Assert.NotNull(target);
        var actions = Texts(TreeContextMenuSource.Select(BuiltInMenus(services), target.Section, target.TreeAlias,
            actionsMenu: true), TreeContextMenuSource.ArgsFor(target.Item, target.Name, 0, 0));

        Assert.Equal(["Create folder…", "Upload media…", "Move…", "Sort children…", "Move to recycle bin"], actions);
    }

    [Fact]
    public async Task D222_the_menu_acts_on_the_stored_page_as_the_content_tree_gives_it()
    {
        var stored = new Content { Id = Guid.NewGuid(), Name = "Home", Published = true };
        var reads = new List<GetContentParameters>();

        var target = await EntityActionsMenu.ResolveTargetAsync(stored.Id, null, null, null, null,
            ContentReturning(stored, reads), MediaReturning(null));

        Assert.NotNull(target);
        Assert.Same(stored, target.Item);
        Assert.Equal("Home", target.Name);
        Assert.Equal(Section, target.Section);
        Assert.Equal(Tree, target.TreeAlias);
        // Read from the store, unpublished and binned pages included: not the page's unsaved copy, not the cache
        var read = Assert.Single(reads);
        Assert.Equal(stored.Id, read.Id);
        Assert.True(read.IncludeUnpublished);
        Assert.True(read.IncludeDeleted);
        Assert.False(read.Cached);
    }

    [Fact]
    public async Task D222_a_page_in_the_recycle_bin_is_given_as_the_bins_tree_gives_it()
    {
        var stored = new Content { Id = Guid.NewGuid(), Name = "Old", Deleted = true };

        var target = await EntityActionsMenu.ResolveTargetAsync(stored.Id, null, null, null, null,
            ContentReturning(stored), MediaReturning(null));

        Assert.NotNull(target);
        var branch = Assert.IsType<TreeBranch>(target.Item);
        Assert.Equal(stored.Id, branch.Id);
        Assert.Equal(typeof(Content), branch.BranchType);
        Assert.Equal($"{Urls.AdminUpdateContent}/{stored.Id}", branch.Url);
        Assert.Null(target.Section);
        Assert.Equal(Constants.Sections.Trees.RecycleBinTree, target.TreeAlias);
    }

    [Fact]
    public async Task D222_media_is_given_with_the_media_trees_and_a_missing_item_gives_no_menu()
    {
        var live = new Media { Id = Guid.NewGuid(), Name = "Logo" };
        var binned = new Media { Id = Guid.NewGuid(), Name = "Old", Deleted = true };
        var reads = new List<GetMediaParameters>();

        var liveTarget = await EntityActionsMenu.ResolveTargetAsync(null, live.Id, null, null, null,
            ContentReturning(null), MediaReturning(live, reads));
        var binnedTarget = await EntityActionsMenu.ResolveTargetAsync(null, binned.Id, null, null, null,
            ContentReturning(null), MediaReturning(binned));
        var missing = await EntityActionsMenu.ResolveTargetAsync(Guid.NewGuid(), null, null, null, null,
            ContentReturning(null), MediaReturning(null));

        Assert.NotNull(liveTarget);
        Assert.Same(live, liveTarget.Item);
        Assert.Equal(Constants.Sections.MediaSection, liveTarget.Section);
        Assert.Equal(Constants.Sections.Trees.MediaTree, liveTarget.TreeAlias);
        Assert.True(Assert.Single(reads).IncludeDeleted);
        Assert.NotNull(binnedTarget);
        Assert.Same(binned, binnedTarget.Item);
        Assert.Null(binnedTarget.Section);
        Assert.Equal(Constants.Sections.Trees.MediaRecycleBinTree, binnedTarget.TreeAlias);
        Assert.Null(missing);
    }

    [Fact]
    public async Task D220_a_plugins_page_gives_its_own_item_tree_and_section()
    {
        var item = new TreeBranch { Name = "Order 42" };

        var target = await EntityActionsMenu.ResolveTargetAsync(null, null, item, "OrdersTree", "Shop",
            ContentReturning(null), MediaReturning(null));

        Assert.NotNull(target);
        Assert.Same(item, target.Item);
        Assert.Equal("Order 42", target.Name);
        Assert.Equal("Shop", target.Section);
        Assert.Equal("OrdersTree", target.TreeAlias);
    }

    [Fact]
    public async Task D223_a_page_whose_item_went_to_the_bin_goes_to_its_live_parent_else_to_the_section()
    {
        var parent = new Content { Id = Guid.NewGuid(), Name = "Home" };
        var contentReads = new List<GetContentParameters>();
        var mediaReads = new List<GetMediaParameters>();

        Assert.Equal($"{Urls.AdminUpdateContent}/{parent.Id}",
            await EntityPages.ContentPageAfterDeleteAsync(ContentReturning(parent, contentReads), parent.Id));
        // The parent went to the bin too (GetContentAsync leaves binned pages out), or there is none
        Assert.Equal(Urls.AdminContentBaseUrl, await EntityPages.ContentPageAfterDeleteAsync(ContentReturning(null), parent.Id));
        Assert.Equal(Urls.AdminContentBaseUrl, await EntityPages.ContentPageAfterDeleteAsync(ContentReturning(parent), null));

        var folder = new Media { Id = Guid.NewGuid(), Name = "Images", MediaType = MediaType.Folder };
        Assert.Equal($"{Urls.AdminMediaFolder}/{folder.Id}",
            await EntityPages.MediaPageAfterDeleteAsync(MediaReturning(folder, mediaReads), folder.Id));
        Assert.Equal(Urls.AdminMediaBaseUrl, await EntityPages.MediaPageAfterDeleteAsync(MediaReturning(null), folder.Id));

        // A parent in the bin is not a page to go to: the reads leave binned items out
        Assert.False(Assert.Single(contentReads).IncludeDeleted);
        Assert.False(Assert.Single(mediaReads).IncludeDeleted);
    }

    [Fact]
    public void ZA376_a_page_in_the_bin_stays_when_a_page_above_it_goes_to_the_bin_later()
    {
        var parent = new Content { Id = Guid.NewGuid(), Deleted = true, DateUpdated = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc) };
        var page = new Content { Id = Guid.NewGuid(), ParentId = parent.Id, Deleted = true };
        page.Path.AddRange([parent.Id, page.Id]);

        // Binned on its own an hour before: it stays
        page.DateUpdated = parent.DateUpdated.AddHours(-1);
        Assert.False(EntityPages.ContentPageLeaves(page.Id, page, parent));

        // Binned with the parent (one stamp for the group), read back as PostgreSQL keeps it (to the microsecond)
        page.DateUpdated = parent.DateUpdated.AddTicks(-7);
        Assert.True(EntityPages.ContentPageLeaves(page.Id, page, parent));
    }

    [Fact]
    public void ZA379_only_a_delete_that_can_concern_the_page_makes_it_read_its_item_again()
    {
        var page = Guid.NewGuid();
        var above = Guid.NewGuid();
        List<Guid> path = [above, page];

        Assert.True(EntityPages.DeleteConcerns(page, path, new Content { Id = page }));
        Assert.True(EntityPages.DeleteConcerns(page, path, new Content { Id = above }));
        Assert.True(EntityPages.DeleteConcerns(page, path, null));
        // Not loaded yet: read
        Assert.True(EntityPages.DeleteConcerns(page, null, new Content { Id = Guid.NewGuid() }));
        Assert.False(EntityPages.DeleteConcerns(page, path, new Content { Id = Guid.NewGuid() }));
    }

    [Theory]
    [InlineData("editor@example.com", "admin@example.com", true)]
    [InlineData("Admin@Example.com", "admin@example.com", false)]
    [InlineData("", "admin@example.com", false)]
    [InlineData(null, "admin@example.com", false)]
    public void ZA375_a_page_says_why_it_went_only_when_another_user_deleted_it(string? by, string me, bool says) =>
        Assert.Equal(says, EntityPages.ByAnotherUser(by, me));

    [Fact]
    public void ZA377_the_list_view_reloads_for_a_change_of_its_page_or_a_child()
    {
        var page = Guid.NewGuid();

        Assert.True(ZauberCMS.Components.Admin.ContentSection.ContentListView.ListChangedBy(page, new Content { Id = page }));
        Assert.True(ZauberCMS.Components.Admin.ContentSection.ContentListView.ListChangedBy(page,
            new Content { Id = Guid.NewGuid(), ParentId = page }));
        Assert.True(ZauberCMS.Components.Admin.ContentSection.ContentListView.ListChangedBy(page, null));
        Assert.False(ZauberCMS.Components.Admin.ContentSection.ContentListView.ListChangedBy(page,
            new Content { Id = Guid.NewGuid(), ParentId = Guid.NewGuid() }));
        Assert.False(ZauberCMS.Components.Admin.ContentSection.ContentListView.ListChangedBy(null, null));
    }

    [Fact]
    public async Task ZA373_a_permanent_delete_does_not_reload_the_admin()
    {
        var navigation = new RecordingNavigationManager();
        await using var services = MenuServices(s =>
        {
            s.AddSingleton<NavigationManager>(navigation);
            s.AddSingleton<DialogService, AnsweringDialogService>();
        });
        var binned = new Content { Id = Guid.NewGuid(), Name = "Old", Deleted = true };
        var deletes = new List<DeleteContentParameters>();
        var content = Fake<IContentService>.Create((method, args) => method.Name switch
        {
            nameof(IContentService.GetContentAsync) => Task.FromResult<Content?>(binned),
            nameof(IContentService.DeleteContentAsync) => Delete(deletes, args![0]!),
            // Whether pages below it go too: the confirm's text (C15)
            nameof(IContentService.GetContentTreeLevelAsync) => Task.FromResult(new TreeLevel<Content>()),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        });
        var menu = ActivatorUtilities.CreateInstance<ZauberCMS.Components.ContextMenus.RecycleBinMenus.FinalDeleteContentContextMenu>(
            services, content);
        var args = TreeContextMenuSource.ArgsFor(new TreeBranch { Id = binned.Id, BranchType = typeof(Content) }, "Old", 0, 0);

        await menu.ContextMenuAction(args, ChosenItem(0), navigation, services.GetRequiredService<ContextMenuService>(),
            Fake<IModalService>.Create((m, _) => throw new InvalidOperationException($"{m.Name} was not expected")));

        Assert.Equal(binned.Id, Assert.Single(deletes).ContentId);
        // The page that showed the item goes to its parent by itself (D223); the admin is not reloaded
        Assert.Empty(navigation.Navigations);
    }

    private static Task<HandlerResult<Content>> Delete(List<DeleteContentParameters> deletes, object parameters)
    {
        deletes.Add((DeleteContentParameters)parameters);
        return Task.FromResult(new HandlerResult<Content> { Success = true });
    }

    [Fact]
    public void D223_a_content_page_leaves_when_this_delete_took_its_item_and_stays_for_another_items()
    {
        var parent = new Content { Id = Guid.NewGuid() };
        var page = new Content { Id = Guid.NewGuid(), ParentId = parent.Id, Path = [parent.Id] };
        page.Path.Add(page.Id);
        var binnedPage = new Content { Id = page.Id, ParentId = parent.Id, Path = page.Path, Deleted = true };
        var other = new Content { Id = Guid.NewGuid() };

        // Binned itself, or with the page above it; deleted for good
        Assert.True(EntityPages.ContentPageLeaves(page.Id, binnedPage, page));
        Assert.True(EntityPages.ContentPageLeaves(page.Id, binnedPage, parent));
        Assert.True(EntityPages.ContentPageLeaves(page.Id, null, page));
        Assert.True(EntityPages.ContentPageLeaves(page.Id, null, null));
        // Another page binned; the page is live; a page in the bin (opened from the bin's tree) and the bin emptied of others
        Assert.False(EntityPages.ContentPageLeaves(page.Id, page, other));
        Assert.False(EntityPages.ContentPageLeaves(page.Id, binnedPage, other));
        Assert.False(EntityPages.ContentPageLeaves(page.Id, binnedPage, null));
    }

    [Fact]
    public void D223_a_media_page_leaves_when_its_item_is_gone_or_in_the_bin()
    {
        Assert.True(EntityPages.MediaPageLeaves(null));
        Assert.True(EntityPages.MediaPageLeaves(new Media { Deleted = true }));
        Assert.False(EntityPages.MediaPageLeaves(new Media()));
    }

    [Fact]
    public async Task ZA370_saving_the_media_page_keeps_the_folder_and_order_a_move_or_sort_gave_the_item()
    {
        var newFolder = Guid.NewGuid();
        var stored = new Media { Id = Guid.NewGuid(), Name = "Logo", ParentId = newFolder, SortOrder = 4 };
        // The page's copy, loaded before the item was moved and sorted, with an edited name
        var form = new Media { Id = stored.Id, Name = "Logo (new)", ParentId = Guid.NewGuid(), SortOrder = 0 };

        await ZauberCMS.Components.Admin.MediaSection.Dialogs.UpdateMediaForm.KeepStoredPlaceAsync(
            MediaReturning(stored), form);

        Assert.Equal(newFolder, form.ParentId);
        Assert.Equal(4, form.SortOrder);
        Assert.Equal("Logo (new)", form.Name);
    }

    [Fact]
    public async Task D224_the_button_says_it_opens_a_menu_and_a_page_without_an_item_has_none()
    {
        var html = await AdminRenderer.RenderAsync<EntityActionsMenu>(AdminRenderer.AddActionsMenuServices,
            new Dictionary<string, object?>
            {
                [nameof(EntityActionsMenu.ContentId)] = Guid.NewGuid(),
                ["class"] = "rz-ms-auto"
            });
        var none = await AdminRenderer.RenderAsync<EntityActionsMenu>(AdminRenderer.AddActionsMenuServices);

        Assert.Contains("aria-haspopup=\"menu\"", html);
        Assert.Contains("aria-expanded=\"false\"", html);
        Assert.Contains(">Actions", html);
        Assert.Contains("class=\"rz-ms-auto\"", html);
        Assert.DoesNotContain("<button", none);
    }

    [Fact]
    public void ZA1570_clicking_an_expanded_actions_menu_closes_it_instead_of_reopening()
    {
        var previous = AssemblyManager.Assemblies.ToArray();
        AssemblyManager.SetAssemblies([typeof(EntityActionsMenu).Assembly]);
        try
        {
            using var context = new AdminTestContext();
            AdminRenderer.AddActionsMenuServices(context.Services);
            var page = new Content { Id = Guid.NewGuid(), Name = "Home", Published = true };
            context.Services.AddSingleton(ContentReturning(page));
            context.Services.AddSingleton(MediaReturning(null));

            var menus = context.Services.GetRequiredService<ContextMenuService>();
            var opened = 0;
            var closed = 0;
            menus.OnOpen += (_, _) => opened++;
            menus.OnClose += () => closed++;

            var cut = context.Render<EntityActionsMenu>(p => p.Add(x => x.ContentId, page.Id));
            var button = cut.Find("[data-zauber-actions]");

            // First click opens
            button.Click();
            cut.WaitForAssertion(() =>
            {
                Assert.Equal(1, opened);
                Assert.Equal("true", cut.Find("[data-zauber-actions]").GetAttribute("aria-expanded"));
            });

            // Second click while expanded closes instead of reopening
            cut.Find("[data-zauber-actions]").Click();
            cut.WaitForAssertion(() =>
            {
                Assert.Equal(1, opened);
                Assert.Equal(1, closed);
                Assert.Equal("false", cut.Find("[data-zauber-actions]").GetAttribute("aria-expanded"));
            });

            // Third click reopens cleanly
            cut.Find("[data-zauber-actions]").Click();
            cut.WaitForAssertion(() =>
            {
                Assert.Equal(2, opened);
                Assert.Equal("true", cut.Find("[data-zauber-actions]").GetAttribute("aria-expanded"));
            });
        }
        finally
        {
            AssemblyManager.SetAssemblies(previous);
        }
    }

    private static ServiceProvider MenuServices(Action<IServiceCollection>? add = null) =>
        AdminRenderer.CreateServices(services =>
        {
            AdminRenderer.AddActionsMenuServices(services);
            add?.Invoke(services);
        });

    private static Task<bool> RunAsync(IServiceProvider services, IReadOnlyList<ITreeContextMenu> menus,
        TreeItemContextMenuEventArgs args, int chosen) =>
        TreeContextMenuSource.RunAsync(menus, args, ChosenItem(chosen),
            services.GetRequiredService<NavigationManager>(), services.GetRequiredService<ContextMenuService>(),
            Fake<IModalService>.Create((method, _) => throw new InvalidOperationException($"{method.Name} was not expected")),
            services.GetRequiredService<NotificationService>(),
            services.GetRequiredService<ILoggerFactory>().CreateLogger("Test"),
            services.GetRequiredService<IStringLocalizer<ZauberText>>());

    /// <summary>The built-in tree context menus, built as discovery builds them.</summary>
    private static List<ITreeContextMenu> BuiltInMenus(IServiceProvider services) =>
        typeof(ITreeContextMenu).Assembly.GetExportedTypes()
            .Where(t => typeof(ITreeContextMenu).IsAssignableFrom(t) && t is { IsClass: true, IsAbstract: false })
            .Select(t => (ITreeContextMenu)ActivatorUtilities.CreateInstance(services, t))
            .ToList();

    private static List<string> Texts(IReadOnlyList<ITreeContextMenu> menus, TreeItemContextMenuEventArgs args) =>
        TreeContextMenuSource.Items(menus, args).Select(i => i.Text ?? string.Empty).ToList();

    private static IContentService ContentReturning(Content? content, List<GetContentParameters>? reads = null) =>
        Fake<IContentService>.Create((method, args) =>
        {
            if (method.Name != nameof(IContentService.GetContentAsync))
            {
                throw new InvalidOperationException($"{method.Name} was not expected");
            }

            reads?.Add((GetContentParameters)args![0]!);
            return Task.FromResult(content);
        });

    private static IMediaService MediaReturning(Media? media, List<GetMediaParameters>? reads = null) =>
        Fake<IMediaService>.Create((method, args) =>
        {
            if (method.Name != nameof(IMediaService.GetMediaAsync))
            {
                throw new InvalidOperationException($"{method.Name} was not expected");
            }

            reads?.Add((GetMediaParameters)args![0]!);
            return Task.FromResult(media);
        });

    /// <summary>What Radzen's menu gives the callback for the item chosen: its <c>Value</c>, which Radzen sets.</summary>
    private static MenuItemEventArgs ChosenItem(int value)
    {
        var chosen = new MenuItemEventArgs();
        typeof(MenuItemEventArgs).GetProperty(nameof(MenuItemEventArgs.Value))!.SetValue(chosen, value);
        return chosen;
    }

    private sealed class TestMenu(
        string name,
        int sortOrder,
        string[]? sections = null,
        string[]? trees = null,
        bool inActionsMenu = true,
        Func<object?, bool>? canShow = null,
        Action<TreeItemContextMenuEventArgs>? run = null) : ITreeContextMenu
    {
        public string Name => name;
        public List<string> Sections => [.. sections ?? []];
        public List<string> TreeAlias => [.. trees ?? []];
        public string Text(TreeItemContextMenuEventArgs args) => name;
        public string Icon(TreeItemContextMenuEventArgs args) => "bolt";
        public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;
        public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) => canShow?.Invoke(args.Value) ?? true;

        public Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e,
            NavigationManager navigationManager, ContextMenuService contextMenuService, IModalService modalService)
        {
            run?.Invoke(args);
            return Task.CompletedTask;
        }

        public int SortOrder => sortOrder;
        public bool ShowInActionsMenu => inActionsMenu;
    }

    private sealed class RecordingNavigationManager : NavigationManager
    {
        public RecordingNavigationManager() => Initialize("https://localhost/", "https://localhost/admin");

        public List<(string Uri, bool ForceLoad)> Navigations { get; } = [];

        protected override void NavigateToCore(string uri, NavigationOptions options) =>
            Navigations.Add((uri, options.ForceLoad));
    }

    /// <summary>A confirm the editor answers "Yes".</summary>
    private sealed class AnsweringDialogService(NavigationManager navigation, Microsoft.JSInterop.IJSRuntime js)
        : DialogService(navigation, js)
    {
        public override Task<bool?> Confirm(string? message = "Confirm?", string? title = "Confirm",
            ConfirmOptions? options = null, CancellationToken? cancellationToken = null) => Task.FromResult<bool?>(true);

        // Our confirm (AdminConfirm, through ConfirmAsync): the verb pressed
        public override Task<dynamic?> OpenAsync<T>(string title, Dictionary<string, object?>? parameters = null,
            DialogOptions? options = null) => Task.FromResult<dynamic?>(true);
    }

    /// <summary>An item written before D221: it does not say, so it is in both places.</summary>
    private sealed class DefaultMenu : ITreeContextMenu
    {
        public List<string> Sections => [];
        public List<string> TreeAlias => [];
        public string Text(TreeItemContextMenuEventArgs args) => string.Empty;
        public string Icon(TreeItemContextMenuEventArgs args) => string.Empty;
        public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;
        public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) => true;

        public Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e,
            NavigationManager navigationManager, ContextMenuService contextMenuService, IModalService modalService) =>
            Task.CompletedTask;

        public int SortOrder => 0;
    }
}
