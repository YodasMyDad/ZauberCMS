using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Radzen;
using ZauberCMS.Components.ContextMenus;
using ZauberCMS.Components.Tests.Accessibility;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Components.Trees;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Sections.Interfaces;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// Roadmap R2.5 (guide §7.2 state 7, §7.9): a section tree with nothing in it shows the compact empty state, its one
/// action the header's or caption's own Create (a discovered <c>ISectionNavGroupAction</c>), and no button when there
/// is no such action. These tests set the assemblies discovery scans (a static list), so they run on their own.
/// </summary>
[Collection(ScannedAssembliesCollection.Name)]
public class TreeEmptyStateTests
{
    [Fact]
    public async Task R2_5_an_empty_section_tree_says_so_with_its_own_create_action()
    {
        var previous = AssemblyManager.Assemblies.ToArray();
        AssemblyManager.SetAssemblies([typeof(TreeEmptyState).Assembly]);
        try
        {
            var html = await RenderAsync(ZauberCMS.Core.Constants.Sections.SectionNavGroups.ContentNavGroup);
            Assert.Contains("<span class=\"zauber-tree-empty-title\">No pages yet</span>", html, StringComparison.Ordinal);
            Assert.Contains("Create the home page to start this site.", html, StringComparison.Ordinal);
            // One real action: the header's own Create, a primary button
            Assert.True(System.Text.RegularExpressions.Regex.IsMatch(html, "(?s)<button[^>]*rz-primary[^>]*>.*Create page"), html);

            // A group with no Create action (a site took it away): no button, never a fake one
            Assert.DoesNotContain("<button", await RenderAsync("no-such-group"), StringComparison.Ordinal);
        }
        finally
        {
            AssemblyManager.SetAssemblies(previous);
        }
    }

    [Fact]
    public async Task ZA724_the_button_runs_its_group_s_own_create_action_a_site_s_too()
    {
        // The trees named a built-in action's type (CreateContentNavMenu): a site's own Create action in the group
        // was not the button's. Only the site's actions are discovered here
        var previous = AssemblyManager.Assemblies.ToArray();
        AssemblyManager.SetAssemblies([typeof(TreeEmptyStateTests).Assembly]);
        SiteAction.Ran.Clear();
        try
        {
            await using var provider = AdminRenderer.CreateServices(AdminRenderer.AddActionsMenuServices);
            var renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
            await renderer.RenderAsync<TreeEmptyState>(Parameters(SiteCreateProduct.GroupAliasOfIt));

            // The group's one Create action runs at once, as its "+" runs it; its other action is not the button's
            var button = Assert.Single(renderer.Elements(), e => e.Name == "button");
            Assert.Null(button["aria-haspopup"]);
            await renderer.RaiseAsync(button, "onclick", new MouseEventArgs());

            Assert.Equal(["Create product"], SiteAction.Ran);
            Assert.Empty(renderer.Errors);
            await renderer.DisposeAsync();
        }
        finally
        {
            AssemblyManager.SetAssemblies(previous);
        }
    }

    [Fact]
    public async Task ZA724_a_group_with_several_create_actions_opens_the_menu_of_them_as_its_plus_does()
    {
        var previous = AssemblyManager.Assemblies.ToArray();
        AssemblyManager.SetAssemblies([typeof(TreeEmptyStateTests).Assembly]);
        SiteAction.Ran.Clear();
        try
        {
            await using var provider = AdminRenderer.CreateServices(services =>
            {
                AdminRenderer.AddActionsMenuServices(services);
                // The menu goes below the button: the script's module answers with no place
                services.AddSingleton(Fake<IJSRuntime>.Create((method, _) => method.ReturnType == typeof(ValueTask<IJSObjectReference>)
                    ? new ValueTask<IJSObjectReference>(Fake<IJSObjectReference>.Create((call, _) => Activator.CreateInstance(call.ReturnType)))
                    : Activator.CreateInstance(method.ReturnType)));
            });
            var opened = 0;
            provider.GetRequiredService<ContextMenuService>().OnOpen += (_, _) => opened++;
            var renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
            await renderer.RenderAsync<TreeEmptyState>(Parameters(SiteCreateShop.GroupAliasOfIt));

            var button = Assert.Single(renderer.Elements(), e => e.Name == "button");
            Assert.Equal("menu", button["aria-haspopup"]);
            await renderer.RaiseAsync(button, "onclick", new MouseEventArgs());

            Assert.Equal(1, opened);
            Assert.Empty(SiteAction.Ran);
            Assert.Empty(renderer.Errors);
            await renderer.DisposeAsync();
        }
        finally
        {
            AssemblyManager.SetAssemblies(previous);
        }
    }

    private static Dictionary<string, object?> Parameters(string groupAlias) => new()
    {
        [nameof(TreeEmptyState.Title)] = "No products yet",
        [nameof(TreeEmptyState.Help)] = "Create a product to start the shop.",
        [nameof(TreeEmptyState.ActionText)] = "Create product",
        // By name: the parameter is the fix's (ZA-724)
        ["GroupAlias"] = groupAlias
    };

    /// <summary>A site's nav group action that records that it ran.</summary>
    public abstract class SiteAction(string text, string groupAlias, ContextMenuGroup group) : ISectionNavGroupAction
    {
        public static readonly List<string> Ran = [];

        public string Text => text;
        public string Icon => "add";
        public string IconColor => string.Empty;
        public string SectionNavGroupAlias => groupAlias;
        public int SortOrder => 0;
        public ContextMenuGroup Group => group;

        public Task ContextMenuAction(MenuItemEventArgs e, NavigationManager navigationManager,
            ContextMenuService contextMenuService, IModalService modalService)
        {
            Ran.Add(text);
            return Task.CompletedTask;
        }
    }

    public sealed class SiteCreateProduct() : SiteAction("Create product", GroupAliasOfIt, ContextMenuGroup.Create)
    {
        public const string GroupAliasOfIt = "za724-products";
    }

    public sealed class SiteSortProducts() : SiteAction("Sort products", SiteCreateProduct.GroupAliasOfIt, ContextMenuGroup.General);

    public sealed class SiteCreateShop() : SiteAction("Create shop", GroupAliasOfIt, ContextMenuGroup.Create)
    {
        public const string GroupAliasOfIt = "za724-shops";
    }

    public sealed class SiteCreateShopFolder() : SiteAction("Create folder", SiteCreateShop.GroupAliasOfIt, ContextMenuGroup.Create);

    private static Task<string> RenderAsync(string groupAlias) =>
        AdminRenderer.RenderAsync<TreeEmptyState>(services =>
        {
            AdminRenderer.AddActionsMenuServices(services);
            // What the discovered nav group actions are built with (none is run here)
            services.AddSingleton(Fake<IContentService>.Create((method, _) => throw new InvalidOperationException(method.Name)));
            services.AddSingleton(Fake<IMembershipService>.Create((method, _) => throw new InvalidOperationException(method.Name)));
        }, new Dictionary<string, object?>
        {
            [nameof(TreeEmptyState.Title)] = "No pages yet",
            [nameof(TreeEmptyState.Help)] = "Create the home page to start this site.",
            [nameof(TreeEmptyState.ActionText)] = "Create page",
            ["GroupAlias"] = groupAlias
        });
}
