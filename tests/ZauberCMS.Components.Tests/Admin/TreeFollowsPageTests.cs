using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ZauberCMS.Components.Admin.StructureSection.Navigation;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Components.Trees;
using ZauberCMS.Core;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// ZA-369: a section tree kept the node clicked last when its page was reached another way (Back, a link, the
/// address bar), and that node could not be clicked again. The trees now follow the address shown, on every
/// navigation and after an editor kept one (Stay, ZP-040).
/// </summary>
public class TreeFollowsPageTests
{
    private static readonly Guid PageId = Guid.Parse("5d9fa4df-a3d4-46da-8186-b37100fc994a");

    [Theory]
    [InlineData("/admin/content/updatecontent/5d9fa4df-a3d4-46da-8186-b37100fc994a")]
    [InlineData("/ADMIN/Content/UpdateContent/5D9FA4DF-A3D4-46DA-8186-B37100FC994A")]
    [InlineData("/admin/content/updatecontent/5d9fa4df-a3d4-46da-8186-b37100fc994a/more")]
    public void ZA369_the_item_id_is_read_from_its_page_address(string path) =>
        Assert.Equal(PageId, TreeAddressFollower.IdAfter(path, Urls.AdminUpdateContent));

    [Theory]
    [InlineData("/admin/content")]
    [InlineData("/admin/content/updatecontent/")]
    [InlineData("/admin/content/updatecontent/not-an-id")]
    [InlineData("/admin/content/updatecontentx/5d9fa4df-a3d4-46da-8186-b37100fc994a")]
    [InlineData("/admin/content/createcontent/5d9fa4df-a3d4-46da-8186-b37100fc994a")]
    public void ZA369_another_address_has_no_item(string path) =>
        Assert.Null(TreeAddressFollower.IdAfter(path, Urls.AdminUpdateContent));

    [Fact]
    public void ZA369_one_of_several_pages_of_an_item_gives_its_id()
    {
        // A media folder has two pages: its list and its edit form
        Assert.Equal(PageId, TreeAddressFollower.IdAfter($"{Urls.AdminMediaFolder}/{PageId}", Urls.AdminUpdateMedia, Urls.AdminMediaFolder));
        Assert.Equal(PageId, TreeAddressFollower.IdAfter($"{Urls.AdminUpdateMedia}/{PageId}", Urls.AdminUpdateMedia, Urls.AdminMediaFolder));
    }

    [Theory]
    [InlineData("/admin/settings/languages", "/admin/settings/languages", true)]
    [InlineData("/admin/settings/languages/", "/admin/settings/languages", true)]
    [InlineData("/Admin/Settings/Languages", "admin/settings/languages", true)]
    [InlineData("/admin/settings/languagedictionaries", "/admin/settings/languages", false)]
    [InlineData("/admin/settings/languages", null, false)]
    public void ZA369_a_node_with_an_address_is_the_page_at_it(string path, string? url, bool expected) =>
        Assert.Equal(expected, TreeAddressFollower.IsPage(path, url));

    [Fact]
    public async Task ZA369_the_tree_is_given_the_address_of_each_navigation_and_of_a_kept_one()
    {
        var navigation = new LockableNavigationManager();
        var treeState = new TreeState();
        var followed = new List<string>();
        using var follower = new TreeAddressFollower(navigation, treeState,
            (path, _) => { followed.Add(path); return Task.CompletedTask; }, NullLogger.Instance);

        await follower.FollowShownAsync();
        await navigation.NavigateAsync($"/admin/content/updatecontent/{PageId}?culture=de#top");
        // Back, a link or the address bar: the same event
        await navigation.NavigateAsync("/admin/content");
        // An editor kept a navigation (Stay): the address shown again
        treeState.NavigationKept();

        Assert.Equal(["/admin/content", $"/admin/content/updatecontent/{PageId}", "/admin/content", "/admin/content"], followed);
    }

    [Fact]
    public async Task ZA369_the_address_is_the_one_below_the_path_base()
    {
        var navigation = new PathBaseNavigationManager();
        var followed = new List<string>();
        using var follower = new TreeAddressFollower(navigation, new TreeState(),
            (path, _) => { followed.Add(path); return Task.CompletedTask; }, NullLogger.Instance);

        await follower.FollowShownAsync();

        Assert.Equal($"/admin/content/updatecontent/{PageId}", Assert.Single(followed));
        Assert.Equal(PageId, TreeAddressFollower.IdAfter(follower.ShownPath, Urls.AdminUpdateContent));
    }

    [Fact]
    public async Task ZA369_a_navigation_since_wins_over_a_follow_still_loading_its_item()
    {
        var navigation = new LockableNavigationManager();
        var slow = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var slowDone = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var shown = new List<string>();
        using var follower = new TreeAddressFollower(navigation, new TreeState(), async (path, isCurrent) =>
        {
            if (path == "/admin/content/updatecontent/" + PageId)
            {
                await slow.Task;
                if (isCurrent())
                {
                    shown.Add(path);
                }

                // ZA-562: the test waits for the slow follow itself, not for a time that a busy runner can outlast
                slowDone.SetResult();
                return;
            }

            if (isCurrent())
            {
                shown.Add(path);
            }
        }, NullLogger.Instance);

        var first = navigation.NavigateAsync($"/admin/content/updatecontent/{PageId}");
        await navigation.NavigateAsync("/admin/content");
        slow.SetResult();
        await first;
        await slowDone.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Equal(["/admin/content"], shown);
    }

    [Fact]
    public async Task ZA369_a_follow_that_fails_is_logged_and_the_page_is_shown_all_the_same()
    {
        var navigation = new LockableNavigationManager();
        using var logs = new RecordingLoggerProvider();
        using var follower = new TreeAddressFollower(navigation, new TreeState(),
            (_, _) => throw new InvalidOperationException("The store is gone"), logs.CreateLogger("Tree"));

        Assert.True(await navigation.NavigateAsync("/admin/media"));
        await follower.FollowShownAsync();

        // ZA-562: each follow's failure is logged as a warning (a navigation's and the first draw's)
        Assert.Equal(2, logs.Entries.Count(e => e.Level == LogLevel.Warning && e.Exception is InvalidOperationException));
    }

    // ZP-180: the public contract says a follow that throws is logged; a cancellation (a query's timeout) too, at the
    // debug level, and it does not escape to the tree's first render
    [Fact]
    public async Task ZP180_a_follow_that_is_canceled_is_logged_at_the_debug_level()
    {
        var navigation = new LockableNavigationManager();
        using var logs = new RecordingLoggerProvider();
        using var follower = new TreeAddressFollower(navigation, new TreeState(),
            (_, _) => throw new TaskCanceledException("The query timed out"), logs.CreateLogger("Tree"));

        await follower.FollowShownAsync();

        Assert.Equal(LogLevel.Debug, Assert.Single(logs.Entries).Level);
    }

    // ZP-180: the address is given unescaped, as the address bar shows it, and a node's address matches it escaped or
    // not and with a query of its own
    [Fact]
    public async Task ZP180_the_address_is_given_unescaped_and_a_node_s_address_matches_it_escaped_or_with_a_query()
    {
        var navigation = new LockableNavigationManager();
        var followed = new List<string>();
        using var follower = new TreeAddressFollower(navigation, new TreeState(),
            (path, _) => { followed.Add(path); return Task.CompletedTask; }, NullLogger.Instance);

        await navigation.NavigateAsync("/admin/my%20plugin/caf%C3%A9?tab=2");

        Assert.Equal(["/admin/my plugin/café"], followed);
        Assert.Equal("/admin/my plugin/café", follower.ShownPath);
        Assert.True(TreeAddressFollower.IsPage(follower.ShownPath, "/admin/my plugin/café"));
        Assert.True(TreeAddressFollower.IsPage(follower.ShownPath, "/admin/my%20plugin/caf%C3%A9/"));
        Assert.True(TreeAddressFollower.IsPage(follower.ShownPath, "admin/my plugin/café?view=list#top"));
        Assert.False(TreeAddressFollower.IsPage(follower.ShownPath, "/admin/my plugin"));
        Assert.Equal(PageId, TreeAddressFollower.IdAfter($"/admin/my plugin/{PageId}", "/admin/my%20plugin"));
    }

    [Fact]
    public void ZA369_a_disposed_follower_follows_nothing()
    {
        var navigation = new LockableNavigationManager();
        var treeState = new TreeState();
        var followed = 0;
        var follower = new TreeAddressFollower(navigation, treeState, (_, _) => { followed++; return Task.CompletedTask; },
            NullLogger.Instance);
        follower.Dispose();

        treeState.NavigationKept();

        Assert.Equal(0, followed);
    }

    // ZP-180 (Roadmap D410): public for a plugin's tree, so its edges are part of the contract

    [Fact]
    public async Task ZP180_a_follow_still_loading_when_the_tree_is_disposed_is_told_it_is_no_longer_the_latest()
    {
        var navigation = new LockableNavigationManager();
        var slow = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        bool? latest = null;
        var followed = 0;
        var follower = new TreeAddressFollower(navigation, new TreeState(), async (_, isCurrent) =>
        {
            followed++;
            await slow.Task;
            latest = isCurrent();
        }, NullLogger.Instance);

        var following = follower.FollowShownAsync();
        follower.Dispose();
        slow.SetResult();
        await following;

        Assert.False(latest);
        // Nothing more is followed, asked for or navigated to
        await follower.FollowShownAsync();
        await navigation.NavigateAsync("/admin/media");
        Assert.Equal(1, followed);
    }

    [Theory]
    [InlineData("/admin/products")]
    [InlineData("/admin/products/")]
    [InlineData("admin/products")]
    [InlineData("/ADMIN/Products")]
    public void ZP180_a_prefix_with_or_without_its_slashes_gives_the_id(string prefix)
    {
        Assert.Equal(PageId, TreeAddressFollower.IdAfter($"/admin/products/{PageId}", prefix));
        Assert.Equal(PageId, TreeAddressFollower.IdAfter($"/admin/products/{PageId}/variants", prefix));
        Assert.Null(TreeAddressFollower.IdAfter("/admin/products", prefix));
        Assert.Null(TreeAddressFollower.IdAfter($"/admin/productsx/{PageId}", prefix));
    }

    [Fact]
    public void ZP180_the_follower_refuses_what_it_cannot_follow()
    {
        var navigation = new LockableNavigationManager();
        var treeState = new TreeState();
        Func<string, Func<bool>, Task> follow = (_, _) => Task.CompletedTask;

        Assert.Throws<ArgumentNullException>(() => new TreeAddressFollower(null!, treeState, follow, NullLogger.Instance));
        Assert.Throws<ArgumentNullException>(() => new TreeAddressFollower(navigation, null!, follow, NullLogger.Instance));
        Assert.Throws<ArgumentNullException>(() => new TreeAddressFollower(navigation, treeState, null!, NullLogger.Instance));
        Assert.Throws<ArgumentNullException>(() => new TreeAddressFollower(navigation, treeState, follow, null!));
        Assert.Throws<ArgumentNullException>(() => TreeAddressFollower.IdAfter(null!, "/admin/products"));
        Assert.Throws<ArgumentNullException>(() => TreeAddressFollower.IdAfter("/admin/products", null!));
        Assert.Throws<ArgumentException>(() => TreeAddressFollower.IdAfter("/admin/products", [null!]));
        Assert.Throws<ArgumentNullException>(() => TreeAddressFollower.IsPage(null!, "/admin/products"));
    }

    [Fact]
    public void ZA369_two_branches_with_one_id_that_open_different_pages_are_two_nodes()
    {
        // A role under Users lists its users; under Roles it opens the role: selecting one no longer marks both
        var roleId = Guid.NewGuid();
        var users = new TreeBranch { Id = roleId, Url = $"{Urls.AdminUsersList}/{roleId}" };
        var role = new TreeBranch { Id = roleId, Url = $"{Urls.AdminUsersEditRole}/{roleId}" };
        var sameRole = new TreeBranch { Id = roleId, Url = $"{Urls.AdminUsersEditRole}/{roleId}" };

        Assert.False(BaseTree<object>.IsSameItem(users, role));
        Assert.True(BaseTree<object>.IsSameItem(role, sameRole));
        // Items that are not branches are still matched by their type and id (a reload's copy)
        var content = new Content { Id = roleId };
        Assert.True(BaseTree<object>.IsSameItem(content, new Content { Id = roleId }));
    }

    [Fact]
    public void ZA369_each_structure_tree_selects_the_types_it_lists()
    {
        var contentType = new ContentType();
        var elementType = new ContentType { IsElementType = true };
        var composition = new ContentType { IsComposition = true };

        Assert.True(StructureTreeAddress.IsContentType(contentType));
        Assert.False(StructureTreeAddress.IsContentType(elementType));
        Assert.False(StructureTreeAddress.IsContentType(composition));
        Assert.True(StructureTreeAddress.IsElementType(elementType));
        Assert.False(StructureTreeAddress.IsElementType(composition));
        Assert.True(StructureTreeAddress.IsComposition(composition));
        Assert.False(StructureTreeAddress.IsComposition(elementType));
    }

    // A site under a path base (/site/), on a page of its admin
    private sealed class PathBaseNavigationManager : NavigationManager
    {
        public PathBaseNavigationManager() =>
            Initialize("https://localhost/site/", $"https://localhost/site/admin/content/updatecontent/{PageId}");

        protected override void NavigateToCore(string uri, NavigationOptions options)
        {
        }
    }
}
