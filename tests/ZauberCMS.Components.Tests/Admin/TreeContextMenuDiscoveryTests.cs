using System.Security.Claims;
using Blazored.Modal.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Radzen;
using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Components.ContextMenus;
using ZauberCMS.Components.Tests.Accessibility;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core;
using ZauberCMS.Core.Plugins;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// ZA-374: a discovered tree context menu that cannot be built (a service nobody registered) or whose access check
/// throws (a policy nobody added) is left out and logged, so it takes neither the tree nor every content and media
/// page (their Actions menu, Roadmap D220) with it.
/// </summary>
[Collection(ScannedAssembliesCollection.Name)]
public class TreeContextMenuDiscoveryTests
{
    [Fact]
    public async Task ZA374_an_item_that_cannot_be_built_or_checked_is_left_out_and_logged()
    {
        var log = new RecordingLoggerProvider();
        var previous = AssemblyManager.Assemblies.ToArray();
        AssemblyManager.SetAssemblies([typeof(TreeContextMenuDiscoveryTests).Assembly]);
        try
        {
            await using var services = AdminRenderer.CreateServices(s =>
            {
                AdminRenderer.AddActionsMenuServices(s);
                s.AddSingleton<ILoggerProvider>(log);
            });
            var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "admin")], "Test"));

            var usable = await TreeContextMenuSource.GetUsableAsync(services.GetRequiredService<ExtensionManager>(),
                services, services.GetRequiredService<ILoggerFactory>().CreateLogger("Test"), user,
                services.GetRequiredService<IAuthorizationService>(),
                services.GetRequiredService<IAuthorizationPolicyProvider>());

            Assert.IsType<WorkingItem>(Assert.Single(usable));
            Assert.Contains(log.Entries, e => e.Level == LogLevel.Warning && e.Message.Contains(typeof(NeedsAMissingService).FullName!));
            Assert.Contains(log.Entries, e => e.Level == LogLevel.Warning && e.Message.Contains(typeof(NamesAnUnknownPolicy).FullName!));

            // The page's Actions button is still there (it was the page's error box)
            var html = await AdminRenderer.RenderAsync<EntityActionsMenu>(AdminRenderer.AddActionsMenuServices,
                new Dictionary<string, object?> { [nameof(EntityActionsMenu.ContentId)] = Guid.NewGuid() });
            Assert.Contains("aria-haspopup=\"menu\"", html);
        }
        finally
        {
            AssemblyManager.SetAssemblies(previous);
        }
    }

    /// <summary>A service the site did not register.</summary>
    public interface IUnregisteredService;

    public sealed class WorkingItem : TestItem;

    public sealed class NeedsAMissingService(IUnregisteredService service) : TestItem
    {
        public IUnregisteredService Service => service;
    }

    [Authorize(Policy = "NoSuchPolicy")]
    public sealed class NamesAnUnknownPolicy : TestItem;

    public abstract class TestItem : ITreeContextMenu
    {
        public List<string> Sections => [Constants.Sections.ContentSection];
        public List<string> TreeAlias => [];
        public string Text(TreeItemContextMenuEventArgs args) => GetType().Name;
        public string Icon(TreeItemContextMenuEventArgs args) => "bolt";
        public string IconColor(TreeItemContextMenuEventArgs args) => string.Empty;
        public bool CanShowContextMenu(TreeItemContextMenuEventArgs args) => true;

        public Task ContextMenuAction(TreeItemContextMenuEventArgs args, MenuItemEventArgs e,
            NavigationManager navigationManager, ContextMenuService contextMenuService, IModalService modalService) =>
            Task.CompletedTask;

        public int SortOrder => 0;
    }
}
