using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.ContextMenus.SectionNavGroups;
using ZauberCMS.Components.Tests.Accessibility;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Components.Trees;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Plugins;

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
            var html = await RenderAsync(typeof(CreateContentNavMenu));
            Assert.Contains("<span class=\"zauber-tree-empty-title\">No pages yet</span>", html, StringComparison.Ordinal);
            Assert.Contains("Create the home page to start this site.", html, StringComparison.Ordinal);
            // One real action: the header's own Create, a primary button
            Assert.True(System.Text.RegularExpressions.Regex.IsMatch(html, "(?s)<button[^>]*rz-primary[^>]*>.*Create page"), html);

            // An action nobody discovered (a site took it away): no button, never a fake one
            Assert.DoesNotContain("<button", await RenderAsync(typeof(TreeEmptyStateTests)), StringComparison.Ordinal);
        }
        finally
        {
            AssemblyManager.SetAssemblies(previous);
        }
    }

    private static Task<string> RenderAsync(Type action) =>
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
            [nameof(TreeEmptyState.Action)] = action
        });
}
