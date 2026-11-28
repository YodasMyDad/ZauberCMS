using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Radzen;
using ZauberCMS.Components.Trees;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Shared;

namespace ZauberCMS.Components.Tests.Shared;

/// <summary>
/// ZA-318 (Roadmap D216): a save reloads a tree with new objects, and the item that was open stays selected. The
/// tree's value is matched with its items by type and id, not by reference, so the item the editor shows keeps
/// <c>aria-selected="true"</c> after the reload (it lost it with the new tree that a rebuilt top level now gets).
/// </summary>
public class TreeSelectionTests
{
    private static Task<string> RenderTreeAsync(IEnumerable<object> data, object? value, Action? changed = null) =>
        AdminRenderer.RenderAsync<BaseTree<object>>(services =>
        {
            services.AddSingleton<TreeState>();
            services.AddSingleton<ExtensionManager>();
            services.AddSingleton<ContextMenuService>();
            services.AddSingleton<NotificationService>();
            services.AddAuthorizationCore();
            services.AddSingleton<AuthenticationStateProvider>(new SignedIn());
        }, new Dictionary<string, object?>
        {
            [nameof(BaseTree<object>.Data)] = data,
            [nameof(BaseTree<object>.Value)] = value,
            [nameof(BaseTree<object>.HasChildren)] = (Func<object, bool>)(_ => false),
            [nameof(BaseTree<object>.ShouldBeExpanded)] = (Func<object, bool>)(_ => false),
            [nameof(BaseTree<object>.AriaLabel)] = "Media",
            [nameof(BaseTree<object>.DisableContextMenu)] = true,
            [nameof(BaseTree<object>.Change)] = new Microsoft.AspNetCore.Components.EventCallback(null, changed ?? (() => { })),
            [nameof(BaseTree<object>.ValueChanged)] = new Microsoft.AspNetCore.Components.EventCallback<object>(null,
                (Action<object>)(_ => changed?.Invoke()))
        });

    private static int SelectedCount(string html) => Regex.Count(html, "aria-selected=\"true\"");

    [Fact]
    public async Task ZA318_the_open_item_stays_selected_when_the_tree_is_reloaded_with_new_objects()
    {
        var id = Guid.NewGuid();
        var opened = new Media { Id = id, Name = "epsilon.png" };
        var reloaded = new object[] { new Media { Id = Guid.NewGuid(), Name = "alpha.png" }, new Media { Id = id, Name = "epsilon.png" } };

        var html = await RenderTreeAsync(reloaded, opened);

        // The nodes in order (alpha.png, epsilon.png): the second is the selected one
        var states = Regex.Matches(html, "aria-selected=\"(?<state>true|false)\"").Select(m => m.Groups["state"].Value).ToList();
        Assert.Equal(["false", "true"], states);
    }

    [Fact]
    public async Task ZA318_selecting_the_reloaded_copy_of_the_chosen_item_is_not_passed_on_as_a_choice()
    {
        // A section opens the item the tree passes on: a reload must not open the chosen item again
        var id = Guid.NewGuid();
        var changes = 0;
        await RenderTreeAsync([new Media { Id = id, Name = "epsilon.png" }], new Media { Id = id, Name = "epsilon.png" },
            () => changes++);
        Assert.Equal(0, changes);

        // The tree's first render, with the chosen item itself in its data, selects it without passing it on either
        var chosen = new Media { Id = id, Name = "epsilon.png" };
        await RenderTreeAsync([chosen], chosen, () => changes++);
        Assert.Equal(0, changes);
    }

    [Fact]
    public async Task ZA318_an_item_with_the_same_id_of_another_type_is_not_selected()
    {
        var id = Guid.NewGuid();
        var html = await RenderTreeAsync([new Media { Id = id, Name = "epsilon.png" }],
            new ZauberCMS.Core.Content.Models.Content { Id = id, Name = "A page" });

        Assert.Equal(0, SelectedCount(html));
    }

    private sealed class SignedIn : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.Name, "admin"), new Claim(ClaimTypes.Role, "Admin")], "Test"))));
    }
}
